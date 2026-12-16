using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Requerimientos;

/// <inheritdoc />
public sealed class RfqPortalService : IRfqPortalService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IApplicationDbContext _db;
    private readonly INotifyLinkBuilder _link;
    private readonly IRequerimientoService _req;
    private readonly IRequerimientoConfigService _config;
    private readonly ITaskBroadcaster _broadcaster;

    public RfqPortalService(IApplicationDbContext db, INotifyLinkBuilder link, IRequerimientoService req,
        IRequerimientoConfigService config, ITaskBroadcaster broadcaster)
    {
        _config = config;
        _broadcaster = broadcaster;
        _db = db;
        _link = link;
        _req = req;
    }

    public async Task<string?> AsegurarEnlaceAsync(Guid taskItemId, Guid tenantId, CancellationToken ct = default)
    {
        if (tenantId == Guid.Empty) { return null; }
        var tid = tenantId;
        var now = DateTimeOffset.UtcNow;
        // Reusa el enlace vigente de la tarea: reenviar el aviso no crea otro. Acotado EXPLICITO al tenant de la
        // tarea (el aviso puede correr sin tenant en contexto, ver el contrato).
        var vivo = await _db.RequerimientoRfqTokens.IgnoreQueryFilters()
            .Where(t => t.TenantId == tid && t.TaskItemId == taskItemId && t.RevokedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.ExpiresAt).Select(t => t.Token).FirstOrDefaultAsync(ct);
        if (vivo is not null) { return _link.BuildRfqLink(vivo); }
        var secreto = NuevoSecreto();
        _db.RequerimientoRfqTokens.Add(new RequerimientoRfqToken
        {
            TenantId = tid,
            Token = secreto,
            TaskItemId = taskItemId,
            ExpiresAt = now.AddDays(RfqPortal.DiasVigenciaEnlace),
        });
        await _db.SaveChangesAsync(ct);
        return _link.BuildRfqLink(secreto);
    }

    public async Task<RfqPortalAcceso> ValidarAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 80) { return new RfqPortalAcceso(false); }
        // UNICO punto cross-tenant del portal: por el token exacto, sin tenant en contexto.
        var t = await _db.RequerimientoRfqTokens.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Token == token, ct);
        if (t is null || t.RevokedAt != null || t.ExpiresAt <= DateTimeOffset.UtcNow) { return new RfqPortalAcceso(false); }
        // La RFQ debe existir y no estar cerrada/cancelada.
        var estado = await _db.RequerimientoRfqs.IgnoreQueryFilters().AsNoTracking()
            .Where(r => r.TaskItemId == t.TaskItemId && r.TenantId == t.TenantId)
            .Select(r => (RfqEstado?)r.Estado).FirstOrDefaultAsync(ct);
        if (estado is null or RfqEstado.Cerrada or RfqEstado.Cancelada or RfqEstado.Adjudicada) { return new RfqPortalAcceso(false); }
        return new RfqPortalAcceso(true, t.TenantId, t.TaskItemId);
    }

    public async Task<RfqPortalVista?> CargarAsync(string token, CancellationToken ct = default)
    {
        // Corre con el tenant del token como ambient (la pagina lo fija): consultas tenant-scoped normales.
        var tk = await _db.RequerimientoRfqTokens.FirstOrDefaultAsync(x => x.Token == token, ct);
        if (tk is null) { return null; }
        var rfq = await _db.RequerimientoRfqs.AsNoTracking().Include(r => r.Lineas)
            .FirstOrDefaultAsync(r => r.TaskItemId == tk.TaskItemId, ct);
        if (rfq is null) { return null; }

        tk.LastOpenedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        // Empresa = el tenant (razon social de quien compra); direccion de entrega = la de la Entidad PRINCIPAL
        // (las demas entidades son areas como "COMERCIAL", no la empresa).
        var tenantNombre = await _db.Tenants.AsNoTracking().Where(t => t.Id == tk.TenantId).Select(t => t.Name).FirstOrDefaultAsync(ct);
        var empresa = await _db.Entidades.AsNoTracking()
            .Where(e => e.IsActive && !e.IsArchived && e.IsPrincipal)
            .Select(e => new { e.Nombre, e.Direccion, e.Ciudad }).FirstOrDefaultAsync(ct);
        var proveedor = await _db.Terceros.AsNoTracking().Where(t => t.Id == rfq.ProveedorId).Select(t => t.Nombre).FirstOrDefaultAsync(ct);
        // Contacto de Compras: quien tiene el paso vigente del flujo de cotizacion (el que gestiona la RFQ); si el
        // paso no tiene dueno unico, el encargado de la tarea portadora.
        var compraUserId = await (from s in _db.WorkflowStepHistories.AsNoTracking()
                                  join i in _db.WorkflowInstances.AsNoTracking() on s.InstanceId equals i.Id
                                  where i.TaskItemId == tk.TaskItemId && s.IsCurrent && s.AssignedToTenantUserId != null
                                  select s.AssignedToTenantUserId).FirstOrDefaultAsync(ct)
            ?? await _db.TaskItems.AsNoTracking().Where(t => t.Id == tk.TaskItemId).Select(t => t.AssigneeTenantUserId).FirstOrDefaultAsync(ct);
        var compras = compraUserId is Guid cu
            ? await _db.TenantUsers.AsNoTracking().Where(u => u.Id == cu).Select(u => new
            {
                Nombre = u.PlatformUser != null && u.PlatformUser.DisplayName != null ? u.PlatformUser.DisplayName : u.Email,
                u.Phone
            }).FirstOrDefaultAsync(ct)
            : null;

        // Comparativo ANONIMO: precios sin IVA de OTROS proveedores para el mismo producto (ofertas vigentes).
        var claves = rfq.Lineas.Select(l => l.ClaveProducto).Distinct().ToList();
        var now = DateTimeOffset.UtcNow;
        var otras = (await _db.RequerimientoCotizaciones.AsNoTracking()
                .Where(c => claves.Contains(c.ClaveProducto) && c.ProveedorId != rfq.ProveedorId && c.PrecioUnitario > 0m
                    && (c.VigenciaHasta == null || c.VigenciaHasta >= now))
                .Select(c => new { c.ClaveProducto, c.PrecioUnitario }).ToListAsync(ct))
            .GroupBy(c => c.ClaveProducto).ToDictionary(g => g.Key, g => (IReadOnlyList<decimal>)g.Select(x => x.PrecioUnitario).ToList());

        var cond = LeerCondiciones(rfq.CondicionesJson);
        var lineas = rfq.Lineas.OrderBy(l => l.CreatedAt).Select(l => new RfqPortalLinea(
            l.Id, l.Descripcion, l.Cantidad, l.UnidadMedida, l.FechaRequerida,
            otras.TryGetValue(l.ClaveProducto, out var o) ? o : Array.Empty<decimal>(),
            l.Disponibilidad, l.CantidadOfrecida, l.PrecioUnitario, l.IvaPct, l.FechaEntrega, l.ModoEntrega,
            cond.FleteScope == RfqPortal.FleteGlobal ? null : l.FleteMonto, l.Marca, l.Nota)).ToList();

        var dir = empresa is null ? null
            : string.Join(", ", new[] { empresa.Direccion, empresa.Ciudad }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return new RfqPortalVista(
            rfq.Numero,
            tenantNombre ?? empresa?.Nombre ?? "",
            proveedor ?? "Proveedor",
            compras?.Nombre, compras?.Phone,
            string.IsNullOrWhiteSpace(dir) ? null : dir,
            tk.ExpiresAt,
            rfq.Estado == RfqEstado.Respondida, rfq.FechaRespuesta,
            cond, lineas);
    }

    public async Task<RfqPortalResultado> EnviarAsync(string token, RfqPortalEnvio envio, CancellationToken ct = default)
    {
        var tk = await _db.RequerimientoRfqTokens.AsNoTracking().FirstOrDefaultAsync(x => x.Token == token, ct);
        if (tk is null || tk.RevokedAt != null || tk.ExpiresAt <= DateTimeOffset.UtcNow)
        { return new RfqPortalResultado(false, "Este enlace ya no esta disponible."); }
        var rfq = await _db.RequerimientoRfqs.Include(r => r.Lineas).FirstOrDefaultAsync(r => r.TaskItemId == tk.TaskItemId, ct);
        if (rfq is null) { return new RfqPortalResultado(false, "La solicitud de cotizacion no existe."); }
        if (rfq.Estado is RfqEstado.Cerrada or RfqEstado.Cancelada or RfqEstado.Adjudicada)
        { return new RfqPortalResultado(false, "Esta solicitud ya fue cerrada."); }

        var cond = Sanear(envio.Condiciones);
        var porId = (envio.Lineas ?? Array.Empty<RfqPortalRespuestaLinea>()).GroupBy(r => r.LineaId).ToDictionary(g => g.Key, g => g.Last());
        if (porId.Count == 0) { return new RfqPortalResultado(false, "No hay productos cotizados."); }
        if (porId.Keys.Any(id => rfq.Lineas.All(l => l.Id != id))) { return new RfqPortalResultado(false, "La cotizacion no corresponde a esta solicitud."); }
        if (string.IsNullOrWhiteSpace(cond.Pago)) { return new RfqPortalResultado(false, "Elige la forma de pago."); }

        var global = cond.FleteScope == RfqPortal.FleteGlobal;
        var lineas = rfq.Lineas.OrderBy(l => l.CreatedAt).ToList();
        var subtotales = new List<decimal>();
        foreach (var l in lineas)
        {
            if (!porId.TryGetValue(l.Id, out var r)) { subtotales.Add(0m); continue; }
            var disp = r.Disponibilidad is RfqPortal.DispCompleto or RfqPortal.DispParcial or RfqPortal.DispNo ? r.Disponibilidad : null;
            if (disp is null) { subtotales.Add(0m); continue; }
            var precio = disp == RfqPortal.DispNo ? 0m : Math.Max(0m, r.PrecioUnitario ?? 0m);
            if (disp != RfqPortal.DispNo && (precio <= 0m || r.FechaEntrega is null))
            { return new RfqPortalResultado(false, $"Falta el precio o la fecha de entrega de \"{l.Descripcion}\"."); }
            var cant = RfqPortalCalc.CantidadOfrecida(disp, l.Cantidad, r.CantidadOfrecida);
            if (disp == RfqPortal.DispParcial && (cant <= 0m || cant >= l.Cantidad))
            { return new RfqPortalResultado(false, $"La cantidad parcial de \"{l.Descripcion}\" debe ser mayor a 0 y menor a {l.Cantidad:0.##}."); }

            l.Disponibilidad = disp;
            l.CantidadOfrecida = cant;
            l.PrecioUnitario = disp == RfqPortal.DispNo ? null : precio;
            l.IvaPct = disp == RfqPortal.DispNo ? null : Math.Clamp(r.IvaPct, 0m, 100m);
            // Toda fecha se guarda en UTC (regla 9; Npgsql no acepta offsets distintos de 0). La pagina la arma en hora Bogota.
            l.FechaEntrega = disp == RfqPortal.DispNo ? null : r.FechaEntrega?.ToUniversalTime();
            l.LeadTime = l.FechaEntrega is { } fe ? fe.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
            l.ModoEntrega = disp == RfqPortal.DispNo ? null : (global ? cond.GlobalModo : (r.ModoEntrega == RfqPortal.EntregaRecoge ? RfqPortal.EntregaRecoge : RfqPortal.EntregaPlanta));
            l.FleteMonto = (disp == RfqPortal.DispNo || global || l.ModoEntrega == RfqPortal.EntregaRecoge) ? 0m : Math.Max(0m, r.FleteMonto ?? 0m);
            l.Marca = Recorta(r.Marca, 160);
            l.Nota = Recorta(r.Nota, 1000);
            l.VigenciaDias = cond.VigenciaDias;
            subtotales.Add((l.PrecioUnitario ?? 0m) * cant);
        }
        if (lineas.All(l => l.Disponibilidad is null)) { return new RfqPortalResultado(false, "No hay productos cotizados."); }

        // Flete GLOBAL: se prorratea por subtotal en cada linea (landed cost en el comparador).
        if (global)
        {
            var fleteGlobal = cond.GlobalModo == RfqPortal.EntregaPlanta && !cond.GlobalFleteIncluido ? (cond.GlobalFleteValor ?? 0m) : 0m;
            var reparto = RfqPortalCalc.ProrratearFlete(fleteGlobal, subtotales);
            for (var i = 0; i < lineas.Count; i++) { if (lineas[i].Disponibilidad is not null) { lineas[i].FleteMonto = reparto[i]; } }
        }

        var now = DateTimeOffset.UtcNow;
        rfq.CondicionesJson = JsonSerializer.Serialize(cond, Json);
        rfq.Estado = RfqEstado.Respondida;
        rfq.FechaRespuesta = now;
        rfq.VigenciaHasta = cond.VigenciaDias is > 0 ? now.AddDays(cond.VigenciaDias.Value) : null;

        // Multi-tabla (RFQ + lineas + ofertas del comparador): todo o nada.
        await using var tx = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);
        var pagoTxt = RfqPortalCalc.CondicionesPagoTexto(cond);
        var total = 0m;
        foreach (var l in lineas.Where(l => l.Disponibilidad is RfqPortal.DispCompleto or RfqPortal.DispParcial))
        {
            var cant = l.CantidadOfrecida ?? 0m;
            var flete = l.FleteMonto ?? 0m;
            total += (l.PrecioUnitario ?? 0m) * cant * (1m + (l.IvaPct ?? 0m) / 100m) + flete * 1.19m;
            var despacho = RfqPortalCalc.EntregaTexto(l.ModoEntrega, flete, global)
                + (l.Disponibilidad == RfqPortal.DispParcial ? $" - PARCIAL: {cant:0.##} de {l.Cantidad:0.##} {l.UnidadMedida}" : "")
                + (string.IsNullOrWhiteSpace(l.Marca) ? "" : $" - Marca: {l.Marca}");
            var notas = string.Join(" | ", new[] { l.Nota, cond.Observaciones }.Where(s => !string.IsNullOrWhiteSpace(s)));
            await _req.GuardarCotizacionAsync(new SaveCotizacionRequest(
                Id: null, ItemId: l.ItemId, Descripcion: l.Descripcion, ProveedorId: rfq.ProveedorId,
                PrecioUnitario: l.PrecioUnitario ?? 0m,
                TiempoEntrega: l.FechaEntrega is { } fe ? "Entrega " + fe.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : null,
                CaracteristicasDespacho: despacho,
                CondicionesPago: pagoTxt,
                VigenciaHasta: rfq.VigenciaHasta,
                Notas: string.IsNullOrWhiteSpace(notas) ? null : notas,
                ProveedorContactoId: rfq.ProveedorContactoId,
                FechaCotizacion: now,
                Fuente: RequerimientoCotizacionFuente.Rfq,
                FleteMonto: flete, FleteEsPorUnidad: false,
                IvaPct: l.IvaPct), cant, ct);
        }
        var estadoTarea = await MoverTarjetaRespondidaAsync(rfq, now, ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        // Refresco en vivo del tablero, ya confirmado.
        if (estadoTarea is TaskItemStatus estado && rfq.TaskItemId is Guid tareaId)
        {
            await _broadcaster.TaskChangedAsync(rfq.TenantId, tareaId, estado, ct);
        }
        return new RfqPortalResultado(true, null, Math.Round(total, 0));
    }

    /// <summary>El proveedor respondio: la tarjeta pasa a la columna configurada
    /// (<see cref="RfqFormMapDto.ColumnaRespondidaId"/>). El paso del flujo sigue abierto: Compras revisa y lo cierra.
    /// Solo AVANZA dentro del MISMO tablero: si la tarea ya termino, esta en una columna de cierre, en otro tablero o
    /// mas adelante, no se toca (p.ej. el proveedor corrige su cotizacion despues). La actualizacion va condicionada a
    /// la columna leida: si alguien la mueve a la vez gana esa persona y la respuesta del proveedor no se pierde.
    /// Devuelve el estado de la tarea si la movio.</summary>
    private async Task<TaskItemStatus?> MoverTarjetaRespondidaAsync(RequerimientoRfq rfq, DateTimeOffset now, CancellationToken ct)
    {
        if (rfq.TaskItemId is not Guid taskId) { return null; }
        if ((await _config.GetRfqFormMapAsync(ct)).ColumnaRespondidaId is not Guid destinoId) { return null; }
        var destino = await _db.TaskBoardColumns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == destinoId, ct);
        if (destino is null || destino.IsDone) { return null; }
        var tarea = await _db.TaskItems.AsNoTracking().Where(t => t.Id == taskId)
            .Select(t => new { t.BoardId, t.ColumnId, t.Status, t.IsArchived }).FirstOrDefaultAsync(ct);
        if (tarea is null || tarea.IsArchived || tarea.BoardId != destino.BoardId || tarea.ColumnId is not Guid origenId
            || tarea.Status is TaskItemStatus.Done or TaskItemStatus.Closed)
        { return null; }
        var origen = await _db.TaskBoardColumns.AsNoTracking().FirstOrDefaultAsync(c => c.Id == origenId, ct);
        if (origen is null || origen.IsDone || origen.SortOrder >= destino.SortOrder) { return null; }

        var orden = (await _db.TaskItems.Where(t => t.ColumnId == destinoId && !t.IsArchived)
            .MaxAsync(t => (int?)t.BoardSortOrder, ct) ?? -1) + 1;
        var movidas = await _db.TaskItems
            .Where(t => t.Id == taskId && t.ColumnId == origenId && t.Status == tarea.Status)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.ColumnId, (Guid?)destinoId)
                // ExecuteUpdate no pasa por el interceptor que la sella (ADR-0244).
                .SetProperty(t => t.PreviousColumnId, (Guid?)origenId)
                .SetProperty(t => t.ColumnEnteredAt, (DateTimeOffset?)now)
                .SetProperty(t => t.BoardSortOrder, orden)
                .SetProperty(t => t.Version, t => t.Version + 1), ct);
        if (movidas == 0) { return null; }
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = rfq.TenantId,
            TaskItemId = taskId,
            Type = TaskActivityType.Action,
            ActorName = "Sistema",
            Text = $"movio la tarea a la columna '{destino.Name}': el proveedor respondio la cotizacion {rfq.Numero}"
        });
        await _db.SaveChangesAsync(ct);
        return tarea.Status;
    }

    private static RfqCondiciones LeerCondiciones(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return new RfqCondiciones(); }
        try { return JsonSerializer.Deserialize<RfqCondiciones>(json, Json) ?? new RfqCondiciones(); }
        catch (JsonException) { return new RfqCondiciones(); }
    }

    private static RfqCondiciones Sanear(RfqCondiciones? c)
    {
        c ??= new RfqCondiciones();
        return c with
        {
            FleteScope = c.FleteScope == RfqPortal.FleteGlobal ? RfqPortal.FleteGlobal : RfqPortal.FletePorProducto,
            GlobalModo = c.GlobalModo == RfqPortal.EntregaRecoge ? RfqPortal.EntregaRecoge : RfqPortal.EntregaPlanta,
            GlobalFleteValor = c.GlobalFleteValor is > 0m ? c.GlobalFleteValor : null,
            Pago = Recorta(c.Pago, 40),
            ProntoPagoPct = c.ProntoPagoPct is > 0m ? Math.Min(c.ProntoPagoPct.Value, 100m) : null,
            ProntoPagoDias = c.ProntoPagoDias is > 0 ? c.ProntoPagoDias : null,
            VigenciaDias = c.VigenciaDias is > 0 ? Math.Min(c.VigenciaDias.Value, 365) : null,
            Observaciones = Recorta(c.Observaciones, 1000),
        };
    }

    private static string? Recorta(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        var t = s.Trim();
        return t.Length <= max ? t : t[..max];
    }

    private static string NuevoSecreto()
    {
        Span<byte> b = stackalloc byte[32];
        RandomNumberGenerator.Fill(b);
        return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
