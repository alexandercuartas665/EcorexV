using System.Text;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Requerimientos;

public sealed class RequerimientoService : IRequerimientoService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ITaskItemService _tasks;
    private readonly IRequerimientoConfigService _config;
    private readonly IAiInferenceService _ai;
    private readonly ISequenceService _seq;

    public RequerimientoService(IApplicationDbContext db, ITenantContext tenant, ITaskItemService tasks,
        IRequerimientoConfigService config, IAiInferenceService ai, ISequenceService seq, IServiceProvider? services = null)
    {
        _db = db;
        _tenant = tenant;
        _tasks = tasks;
        _config = config;
        _ai = ai;
        _seq = seq;
        _services = services;
    }

    // Resolucion PEREZOSA del motor de flujos (Gestionar compra retiene el aviso del primer paso hasta sembrar el
    // formulario de la OC): inyectarlo directo crearia un ciclo (motor -> reglas -> verbos -> este servicio).
    private readonly IServiceProvider? _services;

    public async Task<IReadOnlyList<RequerimientoDto>> ListAsync(RequerimientoFiltro filtro, CancellationToken ct = default)
    {
        var q = _db.RequerimientosCompra.AsNoTracking().AsQueryable();
        if (filtro.Estado is { } est) { q = q.Where(r => r.Estado == est); }
        if (filtro.OrigenId is { } oid) { q = q.Where(r => r.OrigenId == oid); }
        if (!string.IsNullOrWhiteSpace(filtro.Texto))
        {
            var t = filtro.Texto.Trim();
            q = q.Where(r => r.Descripcion.Contains(t) || r.Area.Contains(t));
        }
        var rows = await q.OrderByDescending(r => r.FechaNecesidad).ThenBy(r => r.Descripcion).ToListAsync(ct);

        // Nombres de origen e item (resueltos en memoria para evitar joins con filtros globales distintos).
        var origenIds = rows.Where(r => r.OrigenId != null).Select(r => r.OrigenId!.Value).Distinct().ToList();
        var itemIds = rows.Where(r => r.ItemId != null).Select(r => r.ItemId!.Value).Distinct().ToList();
        var origenes = await _db.RequerimientoOrigenes.AsNoTracking()
            .Where(o => origenIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);
        var items = await _db.Items.AsNoTracking()
            .Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => new { i.Name, i.Sku }, ct);
        var reqIds = rows.Select(r => r.Id).ToList();
        // Numero de la actividad origen (para mostrar/linkear "de que actividad vino la solicitud").
        var taskIds = rows.Where(r => r.SourceTaskItemId != null).Select(r => r.SourceTaskItemId!.Value).Distinct().ToList();
        var taskNums = taskIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.TaskItems.AsNoTracking().Where(t => taskIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Number, ct);
        // Carga TODOS los hijos (no solo el agregado): los necesita la grilla para las filas hijas expandibles
        // y el export. Resuelve el nombre del proveedor en memoria.
        var hijosRows = await _db.RequerimientoCompraHijos.AsNoTracking()
            .Where(h => reqIds.Contains(h.RequerimientoId))
            .OrderBy(h => h.FechaProgramadaCompra).ToListAsync(ct);
        var provIds = hijosRows.Where(h => h.ProveedorId != null).Select(h => h.ProveedorId!.Value).Distinct().ToList();
        var provs = provIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        var hijosPorReq = hijosRows
            .GroupBy(h => h.RequerimientoId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<RequerimientoHijoDto>)g.Select(h => new RequerimientoHijoDto(
                h.Id, h.Cantidad, h.FechaProgramadaCompra, h.CaracteristicasDespacho, h.TiempoEntrega,
                h.ProveedorId,
                h.ProveedorId is Guid p && provs.TryGetValue(p, out var pn) ? pn : null,
                h.Estado, h.TaskItemId, h.PrecioUnitario, h.CotizacionTaskItemId, h.ProveedorContactoId,
                h.IvaPct ?? ComprasFiscal.IvaDefault, h.DescuentoPct, h.DescuentoValor, h.CreditoDias)).ToList());
        var emptyHijos = (IReadOnlyList<RequerimientoHijoDto>)Array.Empty<RequerimientoHijoDto>();

        return rows.Select(r =>
        {
            var hl = hijosPorReq.TryGetValue(r.Id, out var hs) ? hs : emptyHijos;
            return new RequerimientoDto(
                r.Id, r.OrigenId,
                r.OrigenId is Guid oi && origenes.TryGetValue(oi, out var on) ? on : null,
                r.Area, r.ItemId,
                r.ItemId is Guid ii && items.TryGetValue(ii, out var it) ? it.Name : null,
                r.ItemId is Guid ii2 && items.TryGetValue(ii2, out var it2) ? it2.Sku : null,
                r.Descripcion, r.Cantidad, r.UnidadMedida, r.FechaNecesidad, r.Estado, r.ClaveAgrupacion,
                hl.Count,
                hl.Sum(x => x.Cantidad),
                hl.Sum(x => x.Total),
                hl,
                r.SolicitanteUserId, r.SolicitanteNombre, r.SourceTaskItemId,
                r.SourceTaskItemId is Guid st && taskNums.TryGetValue(st, out var tn) ? tn : null,
                r.ForzarDividir);
        }).ToList();
    }

    public async Task<RequerimientoDto?> CrearAsync(CrearRequerimientoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return null; }
        var desc = (req.Descripcion ?? "").Trim();
        // Si hay item y no descripcion, usa el nombre del item como descripcion.
        if (string.IsNullOrWhiteSpace(desc) && req.ItemId is Guid iid)
        {
            desc = (await _db.Items.AsNoTracking().Where(i => i.Id == iid).Select(i => i.Name).FirstOrDefaultAsync(ct)) ?? "";
        }
        if (string.IsNullOrWhiteSpace(desc)) { throw new InvalidOperationException("Indica un item o una descripcion del producto."); }
        if (req.Cantidad <= 0) { throw new InvalidOperationException("La cantidad debe ser mayor que cero."); }

        var area = (req.Area ?? "").Trim();
        if (area.Length == 0 && req.OrigenId is Guid origenArea)
        {
            area = (await _db.RequerimientoOrigenes.AsNoTracking().Where(o => o.Id == origenArea).Select(o => o.Area).FirstOrDefaultAsync(ct) ?? "").Trim();
        }
        if (req.AltaManual && RequerimientoLista.Faltantes(area, req.UnidadMedida, req.FechaNecesidad) is { Count: > 0 } faltan)
        {
            throw new InvalidOperationException($"Para crear la necesidad falta: {string.Join(", ", faltan)}.");
        }

        // La clave de agrupacion une pedidos del MISMO producto: el item si existe, si no el texto normalizado.
        var clave = req.ItemId is Guid ci ? ci.ToString() : desc.ToUpperInvariant();

        // Solicitante: snapshot del nombre/correo si no viene dado (traza de quien pidio).
        var solicitanteNombre = req.SolicitanteNombre;
        if (string.IsNullOrWhiteSpace(solicitanteNombre) && req.SolicitanteUserId is Guid su)
        {
            // Nombre visible: DisplayName del PlatformUser, fallback al correo del TenantUser (mismo patron que
            // el campo de sistema "Usuario" en formularios). Se guarda como snapshot para no perderlo despues.
            solicitanteNombre = await _db.TenantUsers.AsNoTracking()
                .Where(u => u.Id == su)
                .Join(_db.PlatformUsers.AsNoTracking().IgnoreQueryFilters(), tu => tu.PlatformUserId, pu => pu.Id,
                    (tu, pu) => pu.DisplayName ?? tu.Email)
                .FirstOrDefaultAsync(ct);
        }

        var entity = new RequerimientoCompra
        {
            TenantId = tenantId,
            OrigenId = req.OrigenId,
            Area = area,
            ItemId = req.ItemId,
            Descripcion = desc,
            Cantidad = req.Cantidad,
            UnidadMedida = (req.UnidadMedida ?? "").Trim(),
            FechaNecesidad = req.FechaNecesidad,
            Estado = RequerimientoEstado.Recibido,
            ClaveAgrupacion = clave,
            SolicitanteUserId = req.SolicitanteUserId,
            SolicitanteNombre = string.IsNullOrWhiteSpace(solicitanteNombre) ? null : solicitanteNombre!.Trim(),
            SourceTaskItemId = req.SourceTaskItemId,
            Observaciones = string.IsNullOrWhiteSpace(req.Observaciones) ? null : req.Observaciones!.Trim(),
            ObservacionesDespacho = string.IsNullOrWhiteSpace(req.ObservacionesDespacho) ? null : req.ObservacionesDespacho!.Trim(),
        };
        _db.RequerimientosCompra.Add(entity);
        await _db.SaveChangesAsync(ct);

        var list = await ListAsync(new RequerimientoFiltro(), ct);
        return list.FirstOrDefault(r => r.Id == entity.Id);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var r = await _db.RequerimientosCompra.Include(x => x.Hijos).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) { return false; }
        if (r.Hijos.Count > 0) { throw new InvalidOperationException("No se puede eliminar: ya tiene compras planificadas o en orden."); }
        // Borrado logico: deja de verse en todo el modulo, pero la fila sigue en la base y se puede recuperar.
        r.IsDeleted = true;
        r.DeletedAt = DateTimeOffset.UtcNow;
        r.DeletedByTenantUserId = _tenant.UserId is Guid platformUserId
            ? await _db.TenantUsers.AsNoTracking().Where(u => u.PlatformUserId == platformUserId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct)
            : null;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<RequerimientoDto?> ActualizarDatosAsync(Guid id, string? area, string? unidad, DateTimeOffset? fechaNecesidad, CancellationToken ct = default)
    {
        var r = await _db.RequerimientosCompra.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) { return null; }
        if (!RequerimientoLista.Pendiente(r.Estado)) { throw new InvalidOperationException("Esta necesidad ya se compro: sus datos no se cambian."); }
        area = (area ?? "").Trim();
        unidad = (unidad ?? "").Trim();
        var seBorra = RequerimientoLista.Faltantes(area, unidad, fechaNecesidad)
            .Except(RequerimientoLista.Faltantes(r.Area, r.UnidadMedida, r.FechaNecesidad)).ToList();
        if (seBorra.Count > 0) { throw new InvalidOperationException($"No puede quedar sin: {string.Join(", ", seBorra)}."); }
        if (RequerimientoUnidades.Clave(unidad) != RequerimientoUnidades.Clave(r.UnidadMedida)
            && await _db.RequerimientoCompraHijos.AnyAsync(h => h.RequerimientoId == id
                && (h.TaskItemId != null || h.Estado == RequerimientoEstado.EnOrdenCompra), ct))
        {
            throw new InvalidOperationException("Ya va en una orden de compra: la unidad no se puede cambiar.");
        }
        r.Area = area;
        r.UnidadMedida = unidad;
        r.FechaNecesidad = fechaNecesidad;
        await _db.SaveChangesAsync(ct);
        return (await ListAsync(new RequerimientoFiltro(), ct)).FirstOrDefault(x => x.Id == id);
    }

    public async Task<RequerimientoDto?> CerrarAsync(Guid id, CancellationToken ct = default)
    {
        var r = await _db.RequerimientosCompra.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) { return null; }
        if (r.Estado != RequerimientoEstado.Ejecutado)
        {
            throw new InvalidOperationException("Solo se puede cerrar una necesidad Ejecutada.");
        }
        r.Estado = RequerimientoEstado.Cerrado;
        await _db.SaveChangesAsync(ct);
        return (await ListAsync(new RequerimientoFiltro(), ct)).FirstOrDefault(x => x.Id == id);
    }

    public async Task<RequerimientoDto?> ReabrirAsync(Guid id, CancellationToken ct = default)
    {
        var r = await _db.RequerimientosCompra.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) { return null; }
        if (r.Estado != RequerimientoEstado.Cerrado)
        {
            throw new InvalidOperationException("Solo se puede reabrir una necesidad Cerrada.");
        }
        r.Estado = RequerimientoEstado.Ejecutado;
        await _db.SaveChangesAsync(ct);
        return (await ListAsync(new RequerimientoFiltro(), ct)).FirstOrDefault(x => x.Id == id);
    }

    public async Task<RequerimientoDto?> SetForzarDividirAsync(Guid id, bool dividir, CancellationToken ct = default)
    {
        var r = await _db.RequerimientosCompra.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (r is null) { return null; }
        if (r.ForzarDividir != dividir)
        {
            r.ForzarDividir = dividir;
            await _db.SaveChangesAsync(ct);
        }
        return (await ListAsync(new RequerimientoFiltro(), ct)).FirstOrDefault(x => x.Id == id);
    }

    public async Task<PlanificacionDto?> GetPlanificacionAsync(Guid requerimientoId, CancellationToken ct = default)
    {
        var r = await _db.RequerimientosCompra.AsNoTracking().FirstOrDefaultAsync(x => x.Id == requerimientoId, ct);
        if (r is null) { return null; }
        var hijos = await _db.RequerimientoCompraHijos.AsNoTracking()
            .Where(h => h.RequerimientoId == requerimientoId)
            .OrderBy(h => h.FechaProgramadaCompra).ToListAsync(ct);
        var provIds = hijos.Where(h => h.ProveedorId != null).Select(h => h.ProveedorId!.Value).Distinct().ToList();
        var provs = await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        return BuildPlanificacion(r, hijos, provs);
    }

    public async Task<PlanificacionDto?> GuardarHijosAsync(GuardarHijosRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return null; }
        var padre = await _db.RequerimientosCompra.FirstOrDefaultAsync(x => x.Id == req.RequerimientoId, ct);
        if (padre is null) { return null; }

        // Ola A fiscal: IVA del item (Inventario) como default a snapshotear en cada hijo (editable por linea).
        var itemIva = padre.ItemId is Guid pIva
            ? await _db.Items.AsNoTracking().Where(i => i.Id == pIva).Select(i => i.IvaRate).FirstOrDefaultAsync(ct)
            : null;

        var inputs = req.Hijos ?? Array.Empty<HijoInput>();
        if (inputs.Any(h => h.Cantidad <= 0)) { throw new InvalidOperationException("Cada compra programada debe tener una cantidad mayor que cero."); }

        var existentes = await _db.RequerimientoCompraHijos
            .Where(h => h.RequerimientoId == req.RequerimientoId).ToListAsync(ct);
        // Bolsa del producto (Ola B): una linea COMPROMETIDA (enviada a orden de compra o ya gestionada) es
        // inmutable. Su cantidad queda reservada y no se puede liberar, re-pedir ni editar por esta via; solo se
        // libera con LiberarOrdenCompra (si aun no se gestiono). Defensa en profundidad: la UI ya la bloquea.
        static bool EsComprometido(RequerimientoCompraHijo e) =>
            e.TaskItemId is not null || e.Estado == RequerimientoEstado.EnOrdenCompra;
        var comprometidos = existentes.Where(EsComprometido).ToDictionary(e => e.Id, e => e.Cantidad);

        // La suma efectiva usa la cantidad REAL de las lineas comprometidas (no la que llegue en el input, por si
        // viniera manipulada): asi lo comprometido no puede duplicarse contra el tope del padre.
        var suma = inputs.Sum(h => h.Id is Guid iq && comprometidos.TryGetValue(iq, out var cq) ? cq : h.Cantidad);
        // Decision: la suma de los hijos NO puede exceder al padre (se permite dejar restante).
        if (suma > padre.Cantidad)
        {
            throw new InvalidOperationException($"Planificaste {suma:#,##0.##} y solo se pidieron {padre.Cantidad:#,##0.##}. Baja la cantidad para poder guardar.");
        }

        var mantenidos = inputs.Where(i => i.Id is not null).Select(i => i.Id!.Value).ToHashSet();

        // Borra los que ya no estan (salvo comprometidos: ejecutados -TaskItemId- o en orden de compra).
        foreach (var ex in existentes)
        {
            if (!mantenidos.Contains(ex.Id))
            {
                if (ex.TaskItemId is not null) { throw new InvalidOperationException("No se puede quitar una compra que ya tiene orden emitida."); }
                if (ex.Estado == RequerimientoEstado.EnOrdenCompra) { throw new InvalidOperationException("No se puede quitar una compra que esta en orden de compra; liberala primero."); }
                _db.RequerimientoCompraHijos.Remove(ex);
            }
        }

        // Upsert de cada input.
        foreach (var inp in inputs)
        {
            RequerimientoCompraHijo h;
            if (inp.Id is Guid id && existentes.FirstOrDefault(e => e.Id == id) is { } found) { h = found; }
            else { h = new RequerimientoCompraHijo { TenantId = tenantId, RequerimientoId = padre.Id, Estado = RequerimientoEstado.Planificado }; _db.RequerimientoCompraHijos.Add(h); }
            // Linea comprometida: inmutable. Se conserva tal cual (cantidad/proveedor/precio/fiscal bloqueados).
            if (EsComprometido(h)) { continue; }
            h.Cantidad = inp.Cantidad;
            h.FechaProgramadaCompra = inp.FechaProgramadaCompra;
            h.CaracteristicasDespacho = (inp.CaracteristicasDespacho ?? "").Trim();
            h.TiempoEntrega = (inp.TiempoEntrega ?? "").Trim();
            h.ProveedorId = inp.ProveedorId;
            // El contacto elegido solo aplica si hay proveedor; si se quita el proveedor, se limpia.
            h.ProveedorContactoId = inp.ProveedorId is null ? null : inp.ProveedorContactoId;
            h.PrecioUnitario = inp.PrecioUnitario < 0 ? 0 : inp.PrecioUnitario;
            // Ola A fiscal: IVA snapshoteado (linea > item > 19%). Descuento por % o valor (saneados).
            h.IvaPct = ComprasFiscal.ResolverIva(inp.IvaPct, itemIva);
            h.DescuentoPct = inp.DescuentoPct is > 0m ? Math.Min(inp.DescuentoPct.Value, 100m) : null;
            h.DescuentoValor = inp.DescuentoValor is > 0m ? inp.DescuentoValor.Value : null;
            h.CreditoDias = inp.CreditoDias is int cd ? Math.Clamp(cd, 0, 3650) : null;
            // El hijo pasa a 'Con proveedor' si se le asigno uno (no se pisa si ya esta ejecutado).
            if (h.TaskItemId is null)
            {
                h.Estado = inp.ProveedorId is not null ? RequerimientoEstado.ConProveedor : RequerimientoEstado.Planificado;
            }
        }

        // El padre pasa a Planificado si queda con hijos; vuelve a Recibido si queda sin ninguno.
        // (No se pisa un estado mas avanzado como Ejecutado/Cerrado.)
        if (padre.Estado is RequerimientoEstado.Recibido or RequerimientoEstado.Agrupado or RequerimientoEstado.Planificado)
        {
            padre.Estado = inputs.Count > 0 ? RequerimientoEstado.Planificado : RequerimientoEstado.Recibido;
        }

        await _db.SaveChangesAsync(ct);
        return await GetPlanificacionAsync(padre.Id, ct);
    }

    public async Task<PlanificarGrupoResult> PlanificarGrupoAsync(PlanificarGrupoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return new PlanificarGrupoResult(false, "Sin tenant resuelto.", 0); }

        var lineas = (req.Lineas ?? Array.Empty<PlanificarGrupoLinea>()).Where(l => l.Cantidad > 0).ToList();
        if (lineas.Count == 0) { return new PlanificarGrupoResult(false, "No hay cantidades para planificar.", 0); }

        var ids = lineas.Select(l => l.RequerimientoId).Distinct().ToList();
        var padres = await _db.RequerimientosCompra.Where(x => ids.Contains(x.Id)).ToListAsync(ct);
        var existentes = (await _db.RequerimientoCompraHijos.Where(h => ids.Contains(h.RequerimientoId)).ToListAsync(ct))
            .GroupBy(h => h.RequerimientoId).ToDictionary(g => g.Key, g => g.Sum(h => h.Cantidad));

        // Ola A fiscal: IVA del item por necesidad (default a snapshotear en cada hijo del plan de grupo).
        var padreItemIds = padres.Where(p => p.ItemId != null).Select(p => p.ItemId!.Value).Distinct().ToList();
        var padreItemIva = padreItemIds.Count == 0
            ? new Dictionary<Guid, decimal?>()
            : await _db.Items.AsNoTracking().Where(i => padreItemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, i => i.IvaRate, ct);

        // 1) Validar TODO antes de tocar nada (transaccional: todo o nada).
        foreach (var l in lineas)
        {
            var padre = padres.FirstOrDefault(p => p.Id == l.RequerimientoId);
            if (padre is null) { return new PlanificarGrupoResult(false, "Una necesidad del grupo ya no existe.", 0); }
            var yaPlan = existentes.GetValueOrDefault(padre.Id);
            if (yaPlan + l.Cantidad > padre.Cantidad)
            {
                return new PlanificarGrupoResult(false,
                    $"En '{padre.Descripcion}' lo planificado ({yaPlan + l.Cantidad:#,##0.##}) excederia la necesidad ({padre.Cantidad:#,##0.##}).", 0);
            }
        }

        // 2) Agregar una distribucion a cada necesidad (sin tocar las existentes) + un solo SaveChanges.
        var precio = req.PrecioUnitario < 0 ? 0 : req.PrecioUnitario;
        var despacho = (req.CaracteristicasDespacho ?? "").Trim();
        var entrega = (req.TiempoEntrega ?? "").Trim();
        var creados = 0;
        foreach (var l in lineas)
        {
            var padre = padres.First(p => p.Id == l.RequerimientoId);
            _db.RequerimientoCompraHijos.Add(new RequerimientoCompraHijo
            {
                TenantId = tenantId,
                RequerimientoId = padre.Id,
                Cantidad = l.Cantidad,
                FechaProgramadaCompra = req.FechaProgramadaCompra,
                CaracteristicasDespacho = despacho,
                TiempoEntrega = entrega,
                ProveedorId = req.ProveedorId,
                ProveedorContactoId = req.ProveedorId is null ? null : req.ProveedorContactoId,
                PrecioUnitario = precio,
                IvaPct = ComprasFiscal.ResolverIva(req.IvaPct,
                    padre.ItemId is Guid pit && padreItemIva.TryGetValue(pit, out var iv) ? iv : null),
                DescuentoPct = req.DescuentoPct is > 0m ? Math.Min(req.DescuentoPct.Value, 100m) : null,
                DescuentoValor = req.DescuentoValor is > 0m ? req.DescuentoValor.Value : null,
                Estado = req.ProveedorId is not null ? RequerimientoEstado.ConProveedor : RequerimientoEstado.Planificado,
            });
            if (padre.Estado is RequerimientoEstado.Recibido or RequerimientoEstado.Agrupado or RequerimientoEstado.Planificado)
            {
                padre.Estado = RequerimientoEstado.Planificado;
            }
            creados++;
        }

        await _db.SaveChangesAsync(ct);
        return new PlanificarGrupoResult(true, null, creados);
    }

    private static PlanificacionDto BuildPlanificacion(RequerimientoCompra r, List<RequerimientoCompraHijo> hijos,
        IReadOnlyDictionary<Guid, string> proveedores)
    {
        var planificada = hijos.Sum(h => h.Cantidad);
        return new PlanificacionDto(
            r.Id,
            r.Descripcion,
            r.Cantidad,
            planificada,
            r.Cantidad - planificada,
            hijos.Select(h => new RequerimientoHijoDto(
                h.Id, h.Cantidad, h.FechaProgramadaCompra, h.CaracteristicasDespacho, h.TiempoEntrega,
                h.ProveedorId,
                h.ProveedorId is Guid p && proveedores.TryGetValue(p, out var pn) ? pn : null,
                h.Estado, h.TaskItemId, h.PrecioUnitario, h.CotizacionTaskItemId, h.ProveedorContactoId,
                h.IvaPct ?? ComprasFiscal.IvaDefault, h.DescuentoPct, h.DescuentoValor, h.CreditoDias)).ToList());
    }

    public async Task<CompromisosPagoDto> ListCompromisosPagoAsync(CancellationToken ct = default)
    {
        var hoy = await GetHoyAsync(ct);
        // Con orden emitida cuenta aunque la necesidad ya este cerrada (recibida a credito = se debe). Sin orden
        // emitida, una necesidad cerrada ya no se va a comprar.
        var rows = await (from h in _db.RequerimientoCompraHijos.AsNoTracking()
                          join r in _db.RequerimientosCompra.AsNoTracking() on h.RequerimientoId equals r.Id
                          where h.ProveedorId != null && h.FechaProgramadaCompra != null && h.PrecioUnitario > 0
                                && (h.Estado == RequerimientoEstado.Ejecutado || h.Estado == RequerimientoEstado.Cerrado
                                    || r.Estado != RequerimientoEstado.Cerrado)
                          select new { h, r.Descripcion, r.ItemId }).ToListAsync(ct);
        if (rows.Count == 0) { return new CompromisosPagoDto(hoy, Array.Empty<CompromisoPagoDto>()); }

        // Flete como en la orden: cada orden emitida reparte el suyo entre sus lineas; lo que aun no tiene orden va junto.
        var flete = new Dictionary<Guid, decimal>();
        var grupos = rows.GroupBy(x => x.h.TaskItemId).Select(g => g.ToList()).ToList();
        var fletes = await FletesPorGrupoAsync(grupos.Select(g => (IReadOnlyList<OcFleteLinea>)g.Select(x => new OcFleteLinea(
            ClaveProducto(x.ItemId, x.Descripcion), x.h.ProveedorId!.Value, x.h.PrecioUnitario, x.h.Cantidad)).ToList()).ToList(), ct);
        for (var g = 0; g < grupos.Count; g++)
        {
            for (var k = 0; k < grupos[g].Count; k++) { flete[grupos[g][k].h.Id] = fletes[g][k]; }
        }

        var provIds = rows.Select(x => x.h.ProveedorId!.Value).Distinct().ToList();
        var provs = await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        var lineas = rows.Select(x =>
        {
            var h = x.h;
            var compra = h.FechaProgramadaCompra!.Value;
            var total = ComprasFiscal.Calcular(h.PrecioUnitario, h.Cantidad, h.IvaPct ?? ComprasFiscal.IvaDefault,
                h.DescuentoPct, h.DescuentoValor, flete[h.Id]).Total;
            return new CompromisoPagoDto(h.Id, h.RequerimientoId, x.Descripcion, h.ProveedorId!.Value,
                provs.TryGetValue(h.ProveedorId!.Value, out var pn) ? pn : "(proveedor)",
                compra, h.CreditoDias, compra.AddDays(h.CreditoDias ?? 0), total, h.Estado);
        }).Where(c => ComprasPago.Situacion(c.Estado, c.FechaCompra.Date, c.FechaPago.Date, hoy) != CompromisoSituacion.Pagada)
          .OrderBy(c => c.FechaPago).ToList();
        return new CompromisosPagoDto(hoy, lineas);
    }

    public async Task<ReprogramarComprasResult> ReprogramarComprasAsync(IReadOnlyList<Guid> hijoIds, DateTime nuevaFecha, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return new ReprogramarComprasResult(false, "Sin tenant en contexto.", 0); }
        var ids = (hijoIds ?? Array.Empty<Guid>()).Distinct().ToList();
        if (ids.Count == 0) { return new ReprogramarComprasResult(false, "No hay compras para reprogramar.", 0); }
        var hoy = await GetHoyAsync(ct);
        if (nuevaFecha.Date < hoy) { return new ReprogramarComprasResult(false, "La nueva fecha de compra no puede ser anterior a hoy.", 0); }

        var hijos = await _db.RequerimientoCompraHijos.Where(h => ids.Contains(h.Id)).ToListAsync(ct);
        if (hijos.Count != ids.Count) { return new ReprogramarComprasResult(false, "Alguna de las compras ya no existe. Actualiza e intenta de nuevo.", 0); }
        if (hijos.Any(h => h.TaskItemId is not null || h.Estado is RequerimientoEstado.EnOrdenCompra
                or RequerimientoEstado.Ejecutado or RequerimientoEstado.Cerrado))
        {
            return new ReprogramarComprasResult(false, "Alguna de las compras ya esta en orden de compra: no se puede cambiar su fecha desde aqui.", 0);
        }
        var fecha = new DateTimeOffset(DateTime.SpecifyKind(nuevaFecha.Date, DateTimeKind.Unspecified), TimeSpan.Zero);
        foreach (var h in hijos) { h.FechaProgramadaCompra = fecha; }
        await _db.SaveChangesAsync(ct);
        return new ReprogramarComprasResult(true, null, hijos.Count);
    }

    public async Task<IReadOnlyList<RequerimientoOpcionDto>> ListProveedoresAsync(CancellationToken ct = default)
        => await _db.Terceros.AsNoTracking()
            .Where(t => (t.Perfiles & TerceroPerfil.Proveedor) == TerceroPerfil.Proveedor)
            .OrderBy(t => t.Nombre)
            .Select(t => new RequerimientoOpcionDto(t.Id, t.Nombre)).Take(2000).ToListAsync(ct);

    /// <summary>Valores de las dimensiones de un item (Guid como texto) para evaluar las reglas de la matriz.</summary>
    private async Task<Dictionary<Domain.Enums.RequerimientoDimension, string>?> ItemDimValuesAsync(Guid itemId, CancellationToken ct)
    {
        var item = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId, ct);
        if (item is null) { return null; }
        var map = new Dictionary<Domain.Enums.RequerimientoDimension, string>
        {
            [Domain.Enums.RequerimientoDimension.Referencia] = item.Id.ToString()
        };
        if (item.BrandId is Guid b) { map[Domain.Enums.RequerimientoDimension.Marca] = b.ToString(); }
        if (item.SubgroupId is Guid sg) { map[Domain.Enums.RequerimientoDimension.Subgrupo] = sg.ToString(); }
        if (item.GroupId is Guid gr) { map[Domain.Enums.RequerimientoDimension.Grupo] = gr.ToString(); }
        if (item.ItemTypeId is Guid it) { map[Domain.Enums.RequerimientoDimension.Categoria] = it.ToString(); }
        return map;
    }

    /// <summary>Dimensiones de una NECESIDAD para evaluar la matriz: las de su item del catalogo (si tiene) mas
    /// su Familia (campo propio "familia"). Asi una necesidad SIN item (p. ej. de una requisicion con articulos
    /// de un Contenedor) igual encuentra proveedor por familia. Null si no tiene ninguna dimension.</summary>
    private async Task<Dictionary<Domain.Enums.RequerimientoDimension, string>?> NeedDimValuesAsync(
        RequerimientoCompra padre, CancellationToken ct)
    {
        var map = padre.ItemId is Guid iid
            ? await ItemDimValuesAsync(iid, ct) ?? new Dictionary<Domain.Enums.RequerimientoDimension, string>()
            : new Dictionary<Domain.Enums.RequerimientoDimension, string>();
        // Familia > Grupo > Subgrupo: campos propios ABIERTOS (pueden venir vacios; entonces no aportan condicion).
        var propios = await _db.RequerimientoFieldValues.AsNoTracking()
            .Where(v => v.OwnerId == padre.Id && v.FieldDefinition!.Scope == "Padre"
                && (v.FieldDefinition.FieldKey == RequerimientoFamilia.FieldKey
                    || v.FieldDefinition.FieldKey == RequerimientoFamilia.GrupoFieldKey
                    || v.FieldDefinition.FieldKey == RequerimientoFamilia.SubgrupoFieldKey))
            .Select(v => new { v.FieldDefinition!.FieldKey, v.Value }).ToListAsync(ct);
        RequerimientoFamilia.AgregarDimensiones(map, propios.Select(p => (p.FieldKey, p.Value)));
        return map.Count == 0 ? null : map;
    }

    /// <summary>Una regla aplica si el item cumple TODAS sus condiciones (AND).</summary>
    internal static bool ReglaAplica(RequerimientoReglaDto r, IReadOnlyDictionary<Domain.Enums.RequerimientoDimension, string> itemDims)
        => r.Condiciones.Count > 0 && r.Condiciones.All(c => itemDims.TryGetValue(c.Dimension, out var v)
            && string.Equals(v.Trim(), (c.Valor ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Elige la regla ganadora para un item: mas condiciones (mas especifica) gana; a igualdad, menor
    /// Prioridad. Opcionalmente acota a un proveedor y a reglas con vigencia definida.</summary>
    internal static RequerimientoReglaDto? MejorRegla(IEnumerable<RequerimientoReglaDto> reglas,
        IReadOnlyDictionary<Domain.Enums.RequerimientoDimension, string> itemDims, Guid? proveedorId = null, bool soloConVigencia = false)
        => reglas.Where(r => r.Activo)
            .Where(r => proveedorId is null || r.ProveedorId == proveedorId)
            .Where(r => !soloConVigencia || r.VigenciaDias is not null)
            .Where(r => ReglaAplica(r, itemDims))
            .OrderByDescending(r => r.Condiciones.Count).ThenBy(r => r.Prioridad)
            .FirstOrDefault();

    public async Task<RequerimientoOpcionDto?> SugerirProveedorAsync(Guid itemId, CancellationToken ct = default)
        => await SugerirPorDimensionesAsync(await ItemDimValuesAsync(itemId, ct), ct);

    public async Task<RequerimientoOpcionDto?> SugerirProveedorParaRequerimientoAsync(Guid requerimientoId, CancellationToken ct = default)
    {
        var padre = await _db.RequerimientosCompra.AsNoTracking().FirstOrDefaultAsync(r => r.Id == requerimientoId, ct);
        return padre is null ? null : await SugerirPorDimensionesAsync(await NeedDimValuesAsync(padre, ct), ct);
    }

    private async Task<RequerimientoOpcionDto?> SugerirPorDimensionesAsync(
        IReadOnlyDictionary<Domain.Enums.RequerimientoDimension, string>? itemDims, CancellationToken ct)
    {
        if (itemDims is null) { return null; }
        var reglas = await _config.ListReglasAsync(ct);
        var ganadora = MejorRegla(reglas, itemDims);
        if (ganadora is null) { return null; }
        var nombre = await _db.Terceros.AsNoTracking().Where(t => t.Id == ganadora.ProveedorId)
            .Select(t => t.Nombre).FirstOrDefaultAsync(ct);
        return new RequerimientoOpcionDto(ganadora.ProveedorId, nombre ?? ganadora.ProveedorNombre ?? "(proveedor)");
    }

    /// <summary>Dias de vigencia resueltos para una oferta: la regla mas especifica (de ese proveedor) que
    /// aplique al item y tenga dias definidos GANA; si no hay, el default del proveedor; si no, null.</summary>
    private static int? ResolverVigenciaDias(IReadOnlyList<RequerimientoReglaDto> reglas,
        IReadOnlyDictionary<Guid, int> provMap, IReadOnlyDictionary<Domain.Enums.RequerimientoDimension, string>? itemDims, Guid proveedorId)
    {
        if (itemDims is not null)
        {
            var r = MejorRegla(reglas, itemDims, proveedorId, soloConVigencia: true);
            if (r?.VigenciaDias is int d) { return d; }
        }
        return provMap.TryGetValue(proveedorId, out var pv) ? pv : (int?)null;
    }

    // Desglose fiscal de una division (descuento + IVA) con la regla UNICA del modulo (ComprasFiscal), la misma
    // que usan la planificacion y la pestana Orden de compra.
    private static LineaFiscal FiscalDe(RequerimientoCompraHijo h)
        => ComprasFiscal.Calcular(h.PrecioUnitario, h.Cantidad, h.IvaPct ?? ComprasFiscal.IvaDefault, h.DescuentoPct, h.DescuentoValor);

    // Texto de una linea de la OC: " = subtotal [- desc] + IVA n% x = total".
    private static string LineaFiscalTexto(LineaFiscal f)
    {
        var s = $" = {f.Subtotal:#,##0.##}";
        if (f.DescuentoMonto > 0) { s += $" - desc {f.DescuentoMonto:#,##0.##}"; }
        s += $" + IVA {f.IvaPct:#,##0.##}% {f.IvaMonto:#,##0.##}";
        if (f.Flete > 0) { s += $" + flete {f.Flete:#,##0.##}"; }
        s += $" = {f.Total:#,##0.##}";
        return s;
    }

    // Tiempo de entrega legible (la columna guarda el numero de dias; 0 = inmediato). Tolera valores viejos ("4 dias").
    private static string EntregaTexto(string? raw)
    {
        var s = (raw ?? "").Trim();
        if (s.Length == 0) { return "-"; }
        if (s.StartsWith("inmediato", StringComparison.OrdinalIgnoreCase)) { return "inmediato"; }
        var digits = new string(s.TakeWhile(char.IsDigit).ToArray());
        if (int.TryParse(digits, out var n)) { return n == 0 ? "inmediato" : $"{n} dia{(n == 1 ? "" : "s")}"; }
        return s;
    }

    public async Task<EjecutarCompraResultado> EjecutarHijoAsync(Guid hijoId, Guid actorUserId, string actorName, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return new EjecutarCompraResultado(false, "Sin tenant en contexto.", null, null, null); }

        var hijo = await _db.RequerimientoCompraHijos.FirstOrDefaultAsync(h => h.Id == hijoId, ct);
        if (hijo is null) { return new EjecutarCompraResultado(false, "No se encontro el registro a ejecutar.", null, null, null); }
        // Idempotencia: si ya tiene actividad, no se crea otra.
        if (hijo.TaskItemId is not null)
        {
            return new EjecutarCompraResultado(false, "Esta compra ya fue ejecutada (ya tiene actividad).", hijo.TaskItemId, null, await GetPlanificacionAsync(hijo.RequerimientoId, ct));
        }
        // Gestionar (emitir la tarea de compra) solo procede desde la Orden de compra: la division debe haberse
        // enviado alli primero (queda bloqueada). Asi "Ejecutar" ya no vive en Planificacion.
        if (hijo.Estado != RequerimientoEstado.EnOrdenCompra)
        {
            return new EjecutarCompraResultado(false, "Envia la compra a Orden de compra antes de gestionarla.", null, null, await GetPlanificacionAsync(hijo.RequerimientoId, ct));
        }

        var padre = await _db.RequerimientosCompra.FirstOrDefaultAsync(r => r.Id == hijo.RequerimientoId, ct);
        if (padre is null) { return new EjecutarCompraResultado(false, "No se encontro la necesidad de esta compra.", null, null, null); }
        if (await FrenosOcAsync([hijo], ct) is { } freno) { return new EjecutarCompraResultado(false, freno, null, null, await GetPlanificacionAsync(padre.Id, ct)); }

        // Proceso de COMPRA (subcategoria/flujo que corre al Ejecutar). Cadena de precedencia:
        // 1. MATRIZ del proveedor (regla que aplica al producto, por el proveedor elegido en el hijo).
        // 2. ORIGEN de la necesidad (comportamiento previo).
        // 3. DEFAULT del modulo. Las capas 1 y 3 viven en TenantConfiguration (sin migracion).
        Guid? subcategoriaId = null;
        // 1. Matriz: la regla ganadora del producto puede fijar el proceso de compra del proveedor del hijo.
        if (hijo.ProveedorId is Guid provMatrizId)
        {
            var provsMatriz = await GetProveedoresMatrizParaProductoAsync(padre.Id, ct);
            subcategoriaId = provsMatriz.FirstOrDefault(p => p.ProveedorId == provMatrizId)?.SubcategoriaCompraId;
        }
        // 2. Origen de la necesidad.
        if (subcategoriaId is null && padre.OrigenId is Guid oid)
        {
            subcategoriaId = await _db.RequerimientoOrigenes.AsNoTracking()
                .Where(o => o.Id == oid).Select(o => o.SubcategoriaCompraId).FirstOrDefaultAsync(ct);
        }
        // 3. Default del modulo.
        if (subcategoriaId is null) { subcategoriaId = await _config.GetCompraDefaultAsync(ct); }
        if (subcategoriaId is null)
        {
            return new EjecutarCompraResultado(false,
                "No hay proceso de COMPRA para esta linea (ni en la matriz del proveedor, ni en el origen, ni el default del modulo). Asignalo en Configuracion de Requerimientos o en la matriz.",
                null, null, await GetPlanificacionAsync(padre.Id, ct));
        }

        // Datos del proveedor (para enlazar el Tercero y llevar el contacto elegido a la actividad).
        string? provNombre = null, provEmail = null, provTel = null;
        if (hijo.ProveedorId is Guid pid)
        {
            var c = await GetProveedorContactoAsync(pid, hijo.ProveedorContactoId, ct);
            provNombre = c?.Contacto ?? c?.Nombre; provEmail = c?.Email; provTel = c?.Telefono;
        }

        var titulo = $"Compra: {padre.Descripcion} x {hijo.Cantidad:#,##0.##}";
        titulo = SurrogateText.SafeTruncate(titulo, 200)!;
        var desc = new System.Text.StringBuilder();
        desc.Append("Compra programada generada desde Requerimientos de Compra.\n");
        desc.Append($"Producto: {padre.Descripcion}\n");
        desc.Append($"Cantidad: {hijo.Cantidad:#,##0.##} {padre.UnidadMedida}\n");
        if (hijo.FechaProgramadaCompra is { } fp) { desc.Append($"Fecha programada de compra: {fp:yyyy-MM-dd}\n"); }
        if (!string.IsNullOrWhiteSpace(hijo.TiempoEntrega)) { desc.Append($"Tiempo de entrega: {EntregaTexto(hijo.TiempoEntrega)}\n"); }
        if (!string.IsNullOrWhiteSpace(hijo.CaracteristicasDespacho)) { desc.Append($"Despacho: {hijo.CaracteristicasDespacho}\n"); }
        if (provNombre is not null) { desc.Append($"Proveedor: {provNombre}\n"); }
        if (hijo.PrecioUnitario > 0)
        {
            var f = FiscalDe(hijo);
            desc.Append($"Precio unitario: {hijo.PrecioUnitario:#,##0.##}\n");
            desc.Append($"Subtotal: {f.Subtotal:#,##0.##}\n");
            if (f.DescuentoMonto > 0) { desc.Append($"Descuento: -{f.DescuentoMonto:#,##0.##}\n"); }
            desc.Append($"IVA {f.IvaPct:#,##0.##}%: {f.IvaMonto:#,##0.##}\n");
            desc.Append($"Total estimado (con IVA): {f.Total:#,##0.##}\n");
        }

        var req = new CreateTaskItemRequest(
            Title: titulo,
            ActivityTypeId: null,
            SubcategoriaId: subcategoriaId,
            BoardId: null,
            Description: desc.ToString().TrimEnd(),
            RequesterName: provNombre,
            RequesterEmail: provEmail,
            RequesterPhone: provTel,
            TerceroId: hijo.ProveedorId,
            DueDate: hijo.FechaProgramadaCompra);

        var created = await _tasks.CreateAsync(req, actorUserId, actorName, ct);
        if (!created.IsOk || created.Value is null)
        {
            return new EjecutarCompraResultado(false, created.Error ?? "No se pudo crear la actividad de compra.", null, null, await GetPlanificacionAsync(padre.Id, ct));
        }
        var taskId = created.Value.Item.Id;
        var taskNumber = created.Value.Item.Number;

        // Enlaza y avanza el estado del hijo.
        hijo.TaskItemId = taskId;
        hijo.Estado = RequerimientoEstado.Ejecutado;

        // El padre pasa a Ejecutado cuando TODOS sus hijos estan ejecutados.
        var hermanos = await _db.RequerimientoCompraHijos.AsNoTracking()
            .Where(h => h.RequerimientoId == padre.Id && h.Id != hijo.Id)
            .Select(h => h.Estado).ToListAsync(ct);
        if (hermanos.All(e => e == RequerimientoEstado.Ejecutado))
        {
            padre.Estado = RequerimientoEstado.Ejecutado;
        }

        // Aprendizaje: graba/actualiza una regla Aprendida en la dimension MAS especifica del item -> proveedor.
        if (hijo.ProveedorId is Guid provId && padre.ItemId is Guid itemId)
        {
            await AprenderReglaAsync(itemId, provId, ct);
        }

        await _db.SaveChangesAsync(ct);
        return new EjecutarCompraResultado(true, null, taskId, taskNumber, await GetPlanificacionAsync(padre.Id, ct));
    }

    /// <summary>Contacto con el que sale la orden de un proveedor: el primero elegido en sus lineas (null = el del proveedor).</summary>
    private static Guid? ContactoDeOrden(IEnumerable<RequerimientoCompraHijo> lineas)
        => lineas.Select(h => h.ProveedorContactoId).FirstOrDefault(c => c is not null);

    /// <summary>Que le falta a estas compras para ordenarse (ver <see cref="OcFrenos"/>); null si estan completas.</summary>
    private async Task<string?> FrenosOcAsync(IReadOnlyList<RequerimientoCompraHijo> hijos, CancellationToken ct)
    {
        var faltas = new List<string>();
        foreach (var g in hijos.GroupBy(h => h.ProveedorId))
        {
            var contacto = g.Key is Guid pid ? await GetProveedorContactoAsync(pid, ContactoDeOrden(g), ct) : null;
            var sinContacto = false;
            foreach (var h in g)
            {
                var faltan = OcFrenos.Faltantes(g.Key is not null, h.PrecioUnitario, contacto?.Email, contacto?.Telefono);
                sinContacto |= faltan.Contains(OcFreno.SinContacto);
                if (!faltan.Contains(OcFreno.SinPrecio) && !faltan.Contains(OcFreno.SinProveedor)) { continue; }
                var producto = await _db.RequerimientosCompra.AsNoTracking().Where(r => r.Id == h.RequerimientoId)
                    .Select(r => r.Descripcion).FirstOrDefaultAsync(ct);
                faltas.Add($"{(string.IsNullOrWhiteSpace(producto) ? "Una compra" : producto)}: falta el "
                    + (faltan.Contains(OcFreno.SinProveedor) ? (faltan.Contains(OcFreno.SinPrecio) ? "proveedor y el precio" : "proveedor") : "precio") + ".");
            }
            if (sinContacto) { faltas.Add($"{contacto?.Nombre ?? "El proveedor"}: carga un telefono o un correo."); }
        }
        return faltas.Count == 0 ? null : "No se puede generar la orden. " + string.Join(" ", faltas);
    }

    public async Task<RequerimientoOpResult> EnviarAOrdenCompraAsync(Guid hijoId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return new RequerimientoOpResult(false, "Sin tenant en contexto."); }
        var hijo = await _db.RequerimientoCompraHijos.FirstOrDefaultAsync(h => h.Id == hijoId, ct);
        if (hijo is null) { return new RequerimientoOpResult(false, "No se encontro el registro."); }
        if (hijo.TaskItemId is not null) { return new RequerimientoOpResult(false, "Esta compra ya fue gestionada (tiene actividad)."); }
        if (hijo.ProveedorId is null) { return new RequerimientoOpResult(false, "Asigna un proveedor antes de enviar a orden de compra."); }
        if (hijo.Estado == RequerimientoEstado.EnOrdenCompra) { return new RequerimientoOpResult(true, null); }  // idempotente
        if (await FrenosOcAsync([hijo], ct) is { } freno) { return new RequerimientoOpResult(false, freno); }

        hijo.Estado = RequerimientoEstado.EnOrdenCompra;

        // Rollup del padre: si TODAS sus divisiones ya estan EnOrdenCompra (o Ejecutado), el padre tambien avanza.
        var padre = await _db.RequerimientosCompra.FirstOrDefaultAsync(r => r.Id == hijo.RequerimientoId, ct);
        if (padre is not null && padre.Estado is RequerimientoEstado.Recibido or RequerimientoEstado.Agrupado
                or RequerimientoEstado.Planificado or RequerimientoEstado.ConProveedor)
        {
            var hermanos = await _db.RequerimientoCompraHijos.AsNoTracking()
                .Where(h => h.RequerimientoId == padre.Id && h.Id != hijo.Id)
                .Select(h => h.Estado).ToListAsync(ct);
            if (hermanos.All(e => e is RequerimientoEstado.EnOrdenCompra or RequerimientoEstado.Ejecutado))
            {
                padre.Estado = RequerimientoEstado.EnOrdenCompra;
            }
        }
        await _db.SaveChangesAsync(ct);
        return new RequerimientoOpResult(true, null);
    }

    public async Task<RequerimientoOpResult> LiberarOrdenCompraAsync(Guid hijoId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return new RequerimientoOpResult(false, "Sin tenant en contexto."); }
        var hijo = await _db.RequerimientoCompraHijos.FirstOrDefaultAsync(h => h.Id == hijoId, ct);
        if (hijo is null) { return new RequerimientoOpResult(false, "No se encontro el registro."); }
        if (hijo.TaskItemId is not null) { return new RequerimientoOpResult(false, "Ya se emitio la tarea de gestionar la compra; no se puede liberar."); }
        if (hijo.Estado != RequerimientoEstado.EnOrdenCompra) { return new RequerimientoOpResult(false, "Este registro no esta en orden de compra."); }

        hijo.Estado = hijo.ProveedorId is not null ? RequerimientoEstado.ConProveedor : RequerimientoEstado.Planificado;

        // Si el padre habia avanzado a EnOrdenCompra, retrocede (hay una division editable de nuevo).
        var padre = await _db.RequerimientosCompra.FirstOrDefaultAsync(r => r.Id == hijo.RequerimientoId, ct);
        if (padre is not null && padre.Estado == RequerimientoEstado.EnOrdenCompra)
        {
            padre.Estado = RequerimientoEstado.Planificado;
        }
        await _db.SaveChangesAsync(ct);
        return new RequerimientoOpResult(true, null);
    }

    public async Task<OrdenCompraResultado> GestionarOrdenCompraAsync(IReadOnlyList<Guid> hijoIds, Guid actorUserId, string actorName, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return new OrdenCompraResultado(false, "Sin tenant en contexto.", 0, Array.Empty<string>()); }
        var ids = (hijoIds ?? Array.Empty<Guid>()).Distinct().ToList();
        if (ids.Count == 0) { return new OrdenCompraResultado(false, "No hay lineas para gestionar.", 0, Array.Empty<string>()); }

        var hijos = await _db.RequerimientoCompraHijos.Where(h => ids.Contains(h.Id)).ToListAsync(ct);
        // Solo las que esten enviadas a orden de compra y sin actividad (idempotente).
        hijos = hijos.Where(h => h.ProveedorId is not null && h.TaskItemId is null && h.Estado == RequerimientoEstado.EnOrdenCompra).ToList();
        if (hijos.Count == 0) { return new OrdenCompraResultado(false, "Las lineas ya fueron gestionadas o no estan en orden de compra.", 0, Array.Empty<string>()); }
        // Antes de tomar consecutivos o crear nada: puede haber lineas enviadas antes de que existieran los frenos.
        if (await FrenosOcAsync(hijos, ct) is { } freno) { return new OrdenCompraResultado(false, freno, 0, Array.Empty<string>()); }

        var reqIds = hijos.Select(h => h.RequerimientoId).Distinct().ToList();
        var padres = await _db.RequerimientosCompra.Where(r => reqIds.Contains(r.Id)).ToListAsync(ct);
        var padreMap = padres.ToDictionary(p => p.Id);

        var provIds = hijos.Select(h => h.ProveedorId!.Value).Distinct().ToList();
        var provRows = await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
            .Select(t => new { t.Id, t.Nombre, t.IdValor }).ToListAsync(ct);
        var provNames = provRows.ToDictionary(t => t.Id, t => t.Nombre);
        var provNits = provRows.ToDictionary(t => t.Id, t => t.IdValor);
        var compraDefault = await _config.GetCompraDefaultAsync(ct);

        // Orden de compra formal: consecutivo propio (OC-0001) + formularios sembrados (OC para el PDF que el paso
        // del flujo entrega al proveedor, y el borrador de recepcion). Ver OcFormMapDto.
        var ocMap = await _config.GetOcFormMapAsync(ct);
        var ocPref = string.IsNullOrWhiteSpace(ocMap.Prefijo) ? "OC" : ocMap.Prefijo!;
        await _seq.EnsureSequenceAsync(ocPref, ct);
        var hoyLocal = await HoyTenantAsync(ct);
        var engine = _services?.GetService(typeof(Workflows.IWorkflowEngine)) as Workflows.IWorkflowEngine;

        var numeros = new List<string>();
        // Una ORDEN DE COMPRA (actividad) por proveedor, con todos sus articulos.
        foreach (var g in hijos.GroupBy(h => h.ProveedorId!.Value))
        {
            var provId = g.Key;
            var lineas = g.ToList();
            var provNombre = provNames.TryGetValue(provId, out var pn) ? pn : "proveedor";
            var ocNumero = await _seq.NextAsync(ocPref, ocPref + "-", 4, ct);

            // Proceso de compra consolidado del proveedor: si TODAS sus lineas resuelven el MISMO (matriz->origen),
            // se usa ese; si difieren o alguna no resuelve, cae al default del modulo.
            var procesos = new HashSet<Guid>();
            var algunaSinProceso = false;
            foreach (var h in lineas)
            {
                Guid? sc = null;
                var provsMatriz = await GetProveedoresMatrizParaProductoAsync(h.RequerimientoId, ct);
                sc = provsMatriz.FirstOrDefault(p => p.ProveedorId == provId)?.SubcategoriaCompraId;
                if (sc is null && padreMap.TryGetValue(h.RequerimientoId, out var pad0) && pad0.OrigenId is Guid oid)
                {
                    sc = await _db.RequerimientoOrigenes.AsNoTracking().Where(o => o.Id == oid)
                        .Select(o => o.SubcategoriaCompraId).FirstOrDefaultAsync(ct);
                }
                if (sc is Guid scv) { procesos.Add(scv); } else { algunaSinProceso = true; }
            }
            Guid? subcat = (procesos.Count == 1 && !algunaSinProceso) ? procesos.First() : compraDefault;
            if (subcat is null)
            {
                return new OrdenCompraResultado(false,
                    $"{provNombre}: no hay proceso de COMPRA uniforme para sus lineas ni default del modulo. Asignalo en Configuracion de Requerimientos o en la matriz.",
                    numeros.Count, numeros);
            }

            var contacto = await GetProveedorContactoAsync(provId, ContactoDeOrden(lineas), ct);

            var desc = new System.Text.StringBuilder();
            desc.Append($"Orden de compra {ocNumero} generada desde Requerimientos de Compra.\n");
            desc.Append($"Proveedor: {provNombre}\n");
            if (contacto?.Contacto is { Length: > 0 } cn) { desc.Append($"Contacto: {cn}\n"); }
            if (contacto?.Email is { Length: > 0 } ce) { desc.Append($"Correo: {ce}\n"); }
            if (contacto?.Telefono is { Length: > 0 } ctel) { desc.Append($"Tel: {ctel}\n"); }
            desc.Append($"Articulos ({lineas.Count}):\n");
            // Totales con la MISMA regla fiscal de la pantalla (ComprasFiscal: descuento + IVA), para que la
            // tarea diga lo mismo que la pestana Orden de compra.
            // Punto #4: el flete que indico el proveedor (en su oferta) se suma por linea, igual que en la pestana.
            var fletesOc = await FletesDeLineasAsync(lineas.Select(h =>
            {
                var p0 = padreMap.TryGetValue(h.RequerimientoId, out var pp0) ? pp0 : null;
                return new OcFleteLinea(ClaveProducto(p0?.ItemId, p0?.Descripcion), provId, h.PrecioUnitario, h.Cantidad);
            }).ToList(), ct);
            decimal subtotal = 0m, descuento = 0m, iva = 0m, fleteTot = 0m, total = 0m;
            var iLinea = 0;
            var ocLineas = new List<OcLineaSemilla>(lineas.Count);
            foreach (var h in lineas)
            {
                var p = padreMap.TryGetValue(h.RequerimientoId, out var pp) ? pp : null;
                var f = ComprasFiscal.Calcular(h.PrecioUnitario, h.Cantidad, h.IvaPct ?? ComprasFiscal.IvaDefault,
                    h.DescuentoPct, h.DescuentoValor, fletesOc[iLinea++]);
                subtotal += f.Subtotal; descuento += f.DescuentoMonto; iva += f.IvaMonto; fleteTot += f.Flete; total += f.Total;
                ocLineas.Add(new OcLineaSemilla(ClaveProducto(p?.ItemId, p?.Descripcion), p?.Descripcion ?? "(producto)",
                    h.Cantidad, p?.UnidadMedida ?? string.Empty, h.PrecioUnitario, h.IvaPct ?? ComprasFiscal.IvaDefault,
                    f.DescuentoMonto, f.Flete, f.Total, h.FechaProgramadaCompra));
                desc.Append($"  - {p?.Descripcion ?? "(producto)"} x {h.Cantidad:#,##0.##} {p?.UnidadMedida}".TrimEnd());
                if (h.PrecioUnitario > 0) { desc.Append($" @ {h.PrecioUnitario:#,##0.##}{LineaFiscalTexto(f)}"); }
                if (h.FechaProgramadaCompra is { } fp) { desc.Append($" (compra {fp:yyyy-MM-dd})"); }
                if (!string.IsNullOrWhiteSpace(h.TiempoEntrega)) { desc.Append($" [entrega {EntregaTexto(h.TiempoEntrega)}]"); }
                if (!string.IsNullOrWhiteSpace(h.CaracteristicasDespacho)) { desc.Append($" [despacho: {h.CaracteristicasDespacho}]"); }
                desc.Append('\n');
            }
            if (total > 0)
            {
                desc.Append($"Subtotal: {subtotal:#,##0.##}\n");
                if (descuento > 0) { desc.Append($"Descuento: -{descuento:#,##0.##}\n"); }
                desc.Append($"IVA: {iva:#,##0.##}\n");
                if (fleteTot > 0) { desc.Append($"Fletes: {fleteTot:#,##0.##}\n"); }
                desc.Append($"Total OC (con IVA{(fleteTot > 0 ? " y fletes" : "")}): {total:#,##0.##}\n");
            }

            var titulo = $"{ocNumero} Orden de compra: {provNombre} ({lineas.Count} articulo{(lineas.Count == 1 ? "" : "s")})";
            if (titulo.Length > 200) { titulo = titulo[..200]; }

            var taskReq = new CreateTaskItemRequest(
                Title: titulo,
                ActivityTypeId: null,
                SubcategoriaId: subcat,
                BoardId: null,
                Description: desc.ToString().TrimEnd(),
                RequesterName: contacto?.Contacto ?? contacto?.Nombre ?? provNombre,
                RequesterEmail: contacto?.Email,
                RequesterPhone: contacto?.Telefono,
                TerceroId: provId,
                DueDate: lineas.Select(h => h.FechaProgramadaCompra).Where(f => f != null).OrderBy(f => f).FirstOrDefault());

            // El aviso del PRIMER paso del flujo (WhatsApp/correo al proveedor con el PDF de la OC) se RETIENE hasta
            // sembrar el formulario de la OC: sin el, el paso no tendria que adjuntar. Una retencion por proveedor.
            engine?.HoldNotifications();
            try
            {
                var created = await _tasks.CreateAsync(taskReq, actorUserId, actorName, ct);
                if (!created.IsOk || created.Value is null)
                {
                    return new OrdenCompraResultado(false, $"{provNombre}: no se pudo crear la orden de compra ({created.Error}).", numeros.Count, numeros);
                }
                var taskId = created.Value.Item.Id;
                var taskNumber = created.Value.Item.Number;
                numeros.Add($"{ocNumero} ({taskNumber})");

                // Enlaza la MISMA tarea a todas las lineas del proveedor y las pasa a Ejecutado.
                foreach (var h in lineas)
                {
                    h.TaskItemId = taskId;
                    h.Estado = RequerimientoEstado.Ejecutado;
                    var pad = padreMap[h.RequerimientoId];
                    if (h.ProveedorId is Guid pv && pad.ItemId is Guid itemId) { await AprenderReglaAsync(itemId, pv, ct); }
                }
                await _db.SaveChangesAsync(ct);

                var enc = new OcEncabezadoSemilla(ocNumero, hoyLocal, provNombre,
                    provNits.TryGetValue(provId, out var nit) ? nit : null,
                    contacto?.Contacto ?? contacto?.Nombre, subtotal, descuento, iva, fleteTot, total);
                await SeedOrdenCompraFormsAsync(ocMap, taskNumber, enc, ocLineas, ct);
            }
            finally
            {
                if (engine is not null) { await engine.ReleaseHeldNotificationsAsync(ct); }
            }
        }

        // Rollup de padres: el padre pasa a Ejecutado cuando TODAS sus divisiones lo estan.
        foreach (var rid in reqIds)
        {
            var estados = await _db.RequerimientoCompraHijos.AsNoTracking()
                .Where(h => h.RequerimientoId == rid).Select(h => h.Estado).ToListAsync(ct);
            if (estados.Count > 0 && estados.All(e => e == RequerimientoEstado.Ejecutado)
                && padreMap.TryGetValue(rid, out var pad) && pad.Estado is not RequerimientoEstado.Ejecutado and not RequerimientoEstado.Cerrado)
            {
                pad.Estado = RequerimientoEstado.Ejecutado;
            }
        }
        await _db.SaveChangesAsync(ct);

        return new OrdenCompraResultado(true, null, numeros.Count, numeros);
    }

    public async Task<EjecutarCompraResultado> CotizarHijoAsync(Guid hijoId, Guid actorUserId, string actorName, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return new EjecutarCompraResultado(false, "Sin tenant en contexto.", null, null, null); }

        var hijo = await _db.RequerimientoCompraHijos.FirstOrDefaultAsync(h => h.Id == hijoId, ct);
        if (hijo is null) { return new EjecutarCompraResultado(false, "No se encontro el registro a cotizar.", null, null, null); }
        // Idempotencia: si ya tiene actividad de cotizacion, no se crea otra.
        if (hijo.CotizacionTaskItemId is not null)
        {
            return new EjecutarCompraResultado(false, "Esta distribucion ya tiene una cotizacion (actividad creada).", hijo.CotizacionTaskItemId, null, await GetPlanificacionAsync(hijo.RequerimientoId, ct));
        }

        var padre = await _db.RequerimientosCompra.FirstOrDefaultAsync(r => r.Id == hijo.RequerimientoId, ct);
        if (padre is null) { return new EjecutarCompraResultado(false, "No se encontro la necesidad de esta compra.", null, null, null); }

        // El proceso de COTIZACION (subcategoria) lo define el ORIGEN de la necesidad.
        Guid? subcategoriaId = null;
        if (padre.OrigenId is Guid oid)
        {
            subcategoriaId = await _db.RequerimientoOrigenes.AsNoTracking()
                .Where(o => o.Id == oid).Select(o => o.SubcategoriaCotizacionId).FirstOrDefaultAsync(ct);
        }
        if (subcategoriaId is null)
        {
            return new EjecutarCompraResultado(false,
                "El origen de esta necesidad no tiene un proceso de COTIZACION (subcategoria) configurado. Asignalo en Configuracion de Requerimientos.",
                null, null, await GetPlanificacionAsync(padre.Id, ct));
        }

        // Datos del proveedor (para enlazar el Tercero y llevar su contacto/correo/telefono a la actividad).
        string? provNombre = null, provEmail = null, provTel = null;
        if (hijo.ProveedorId is Guid pid)
        {
            var c = await GetProveedorContactoAsync(pid, hijo.ProveedorContactoId, ct);
            provNombre = c?.Contacto ?? c?.Nombre; provEmail = c?.Email; provTel = c?.Telefono;
        }

        var titulo = $"Cotizacion: {padre.Descripcion} x {hijo.Cantidad:#,##0.##}";
        titulo = SurrogateText.SafeTruncate(titulo, 200)!;
        var desc = new System.Text.StringBuilder();
        desc.Append("Solicitud de cotizacion generada desde Requerimientos de Compra.\n");
        desc.Append($"Producto: {padre.Descripcion}\n");
        desc.Append($"Cantidad: {hijo.Cantidad:#,##0.##} {padre.UnidadMedida}\n");
        if (hijo.FechaProgramadaCompra is { } fp) { desc.Append($"Fecha programada de compra: {fp:yyyy-MM-dd}\n"); }
        if (!string.IsNullOrWhiteSpace(hijo.TiempoEntrega)) { desc.Append($"Tiempo de entrega esperado: {EntregaTexto(hijo.TiempoEntrega)}\n"); }
        if (!string.IsNullOrWhiteSpace(hijo.CaracteristicasDespacho)) { desc.Append($"Despacho: {hijo.CaracteristicasDespacho}\n"); }
        if (provNombre is not null) { desc.Append($"Proveedor/contacto: {provNombre}\n"); }

        var req = new CreateTaskItemRequest(
            Title: titulo,
            ActivityTypeId: null,
            SubcategoriaId: subcategoriaId,
            BoardId: null,
            Description: desc.ToString().TrimEnd(),
            RequesterName: provNombre,
            RequesterEmail: provEmail,
            RequesterPhone: provTel,
            TerceroId: hijo.ProveedorId,
            DueDate: hijo.FechaProgramadaCompra);

        var created = await _tasks.CreateAsync(req, actorUserId, actorName, ct);
        if (!created.IsOk || created.Value is null)
        {
            return new EjecutarCompraResultado(false, created.Error ?? "No se pudo crear la actividad de cotizacion.", null, null, await GetPlanificacionAsync(padre.Id, ct));
        }

        // Enlaza la actividad de cotizacion al hijo. NO cambia el estado de la compra.
        hijo.CotizacionTaskItemId = created.Value.Item.Id;
        await _db.SaveChangesAsync(ct);
        return new EjecutarCompraResultado(true, null, created.Value.Item.Id, created.Value.Item.Number, await GetPlanificacionAsync(padre.Id, ct));
    }

    // ---- Cotizacion gobernada por flujo (RFQ): Ola A ----
    // Estados de RFQ que cuentan como "abierta" (una linea ahi NO se vuelve a cotizar).
    private static readonly RfqEstado[] RfqAbiertas =
        { RfqEstado.Borrador, RfqEstado.Enviada, RfqEstado.Respondida, RfqEstado.Comparada, RfqEstado.Adjudicada };

    public async Task<CotizarPorProveedorResultado> CotizarPorProveedorAsync(
        CotizarPorProveedorRequest req, Guid actorUserId, string actorName, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid)
        {
            return new CotizarPorProveedorResultado(false, "Sin tenant en contexto.", 0, 0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }
        var ids = (req.HijoIds ?? Array.Empty<Guid>()).Distinct().ToList();
        if (ids.Count == 0)
        {
            return new CotizarPorProveedorResultado(false, "No hay distribuciones seleccionadas para cotizar.", 0, 0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }

        var hijos = await _db.RequerimientoCompraHijos.Where(h => ids.Contains(h.Id)).ToListAsync(ct);
        var avisos = new List<string>();
        var omitidas = 0;

        // Hijos que ya estan en una RFQ ABIERTA (idempotencia): no se vuelven a cotizar.
        var yaEnRfq = await (from l in _db.RequerimientoRfqLineas
                             join r in _db.RequerimientoRfqs on l.RfqId equals r.Id
                             where l.RequerimientoCompraHijoId != null
                                   && ids.Contains(l.RequerimientoCompraHijoId.Value) && RfqAbiertas.Contains(r.Estado)
                             select l.RequerimientoCompraHijoId!.Value).Distinct().ToListAsync(ct);

        // Candidatos: con proveedor y no en RFQ abierta.
        var candidatos = new List<RequerimientoCompraHijo>();
        foreach (var h in hijos)
        {
            if (h.ProveedorId is null) { omitidas++; avisos.Add("Una distribucion no tiene proveedor asignado; se omitio."); continue; }
            if (yaEnRfq.Contains(h.Id)) { omitidas++; avisos.Add("Una distribucion ya estaba en una RFQ abierta; se omitio."); continue; }
            candidatos.Add(h);
        }
        if (candidatos.Count == 0)
        {
            return new CotizarPorProveedorResultado(true, null, 0, 0, omitidas, avisos, Array.Empty<RfqDto>());
        }

        // Padres (descripcion/item/unidad/origen/fecha) de las distribuciones candidatas.
        var reqIds = candidatos.Select(h => h.RequerimientoId).Distinct().ToList();
        var padres = await _db.RequerimientosCompra.AsNoTracking()
            .Where(r => reqIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, ct);
        // Subcategoria de COTIZACION por origen (el proceso/flujo que corre la tarea portadora).
        var origenIds = padres.Values.Where(p => p.OrigenId != null).Select(p => p.OrigenId!.Value).Distinct().ToList();
        var subcatPorOrigen = await _db.RequerimientoOrigenes.AsNoTracking()
            .Where(o => origenIds.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, o => o.SubcategoriaCotizacionId, ct);
        // Nombres de proveedor.
        var provIds = candidatos.Select(h => h.ProveedorId!.Value).Distinct().ToList();
        var provNombres = await _db.Terceros.AsNoTracking()
            .Where(t => provIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);

        await _seq.EnsureSequenceAsync("RFQ", ct);

        // Ola B: mapeo del FORMULARIO de cotizacion (RFQ). Si esta configurado y la definicion esta activa, al
        // crear cada RFQ se SIEMBRA el borrador de su formulario con una fila por linea (la clave de producto
        // viaja en una columna OCULTA para empatar la respuesta del proveedor en la Ola C). Sin mapeo o con el
        // formulario inactivo, la RFQ se crea igual (sin inyeccion) y se avisa.
        var rfqMap = await _config.GetRfqFormMapAsync(ct);
        Guid? rfqFormDefId = null;
        if (rfqMap.FormDefinitionId is Guid fdid && !string.IsNullOrWhiteSpace(rfqMap.GridFieldCode)
            && !string.IsNullOrWhiteSpace(rfqMap.ColClave))
        {
            var activo = await _db.FormDefinitions.AsNoTracking()
                .AnyAsync(d => d.Id == fdid && d.Status == FormStatus.Active && !d.IsArchived, ct);
            if (activo) { rfqFormDefId = fdid; }
            else { avisos.Add("El formulario de cotizacion (RFQ) configurado no esta activo; las RFQ se crearon sin inyectar las lineas."); }
        }

        // Ola D: precedencia del PROCESO de cotizacion (subcategoria/flujo que corre la tarea portadora):
        // producto (en planificacion) > matriz del proveedor > origen de la linea (abajo) > default del modulo.
        var cotDefault = await _config.GetCotizacionDefaultAsync(ct);
        var provProceso = await _config.GetProveedorProcesoMapAsync(ct);
        var prodProceso = await _config.GetProductoProcesoMapAsync(ct);

        var creadas = new List<RfqDto>();
        var totalLineas = 0;

        foreach (var grupo in candidatos.GroupBy(h => h.ProveedorId!.Value))
        {
            var provId = grupo.Key;
            var provNombre = provNombres.TryGetValue(provId, out var pn) ? pn : null;
            var lineas = grupo.ToList();

            // Resolver la subcategoria de cotizacion con la cadena de precedencia de la Ola D.
            Guid? subcategoriaId = null;
            // 1. Producto en planificacion: la mas especifica (por clave de producto). Primera que aplique.
            foreach (var h in lineas)
            {
                var p = padres.TryGetValue(h.RequerimientoId, out var pp) ? pp : null;
                if (prodProceso.TryGetValue(ClaveProducto(p?.ItemId, p?.Descripcion), out var pc)) { subcategoriaId = pc; break; }
            }
            // 2. Matriz del proveedor.
            if (subcategoriaId is null && provProceso.TryGetValue(provId, out var mp)) { subcategoriaId = mp; }
            // 3. Origen de las lineas (comportamiento previo): el primer origen que tenga proceso de cotizacion.
            if (subcategoriaId is null)
            {
                foreach (var h in lineas)
                {
                    if (padres.TryGetValue(h.RequerimientoId, out var p) && p.OrigenId is Guid oid
                        && subcatPorOrigen.TryGetValue(oid, out var sc) && sc is Guid scId)
                    {
                        subcategoriaId = scId; break;
                    }
                }
            }
            // 4. Default del modulo.
            if (subcategoriaId is null && cotDefault is Guid dft) { subcategoriaId = dft; }
            if (subcategoriaId is null)
            {
                omitidas += lineas.Count;
                avisos.Add($"{provNombre ?? "Proveedor"}: no hay proceso de COTIZACION (ni por producto, ni por proveedor, ni en el origen, ni default del modulo); se omitio.");
                continue;
            }

            var contactoId = lineas.Select(h => h.ProveedorContactoId).FirstOrDefault(c => c is not null);
            var contacto = await GetProveedorContactoAsync(provId, contactoId, ct);
            var numero = await _seq.NextAsync("RFQ", "RFQ-", 4, ct);

            // Descripcion de la tarea portadora: el listado de lineas que se le piden al proveedor.
            var desc = new StringBuilder();
            desc.Append($"Solicitud de cotizacion {numero} generada desde Requerimientos de Compra.\n");
            desc.Append($"Proveedor: {provNombre ?? provId.ToString()}\n");
            if (contacto?.Contacto is { Length: > 0 } cn) { desc.Append($"Contacto: {cn}\n"); }
            desc.Append($"Lineas ({lineas.Count}):\n");
            foreach (var h in lineas)
            {
                var p = padres.TryGetValue(h.RequerimientoId, out var pp) ? pp : null;
                desc.Append($"  - {p?.Descripcion ?? "(producto)"} x {h.Cantidad:#,##0.##} {p?.UnidadMedida}");
                if (h.FechaProgramadaCompra is { } fp) { desc.Append($" (req. {fp:yyyy-MM-dd})"); }
                desc.Append('\n');
            }

            var titulo = $"{numero} Cotizacion a {provNombre ?? "proveedor"} ({lineas.Count} items)";
            titulo = SurrogateText.SafeTruncate(titulo, 200)!;

            var taskReq = new CreateTaskItemRequest(
                Title: titulo,
                ActivityTypeId: null,
                SubcategoriaId: subcategoriaId,
                BoardId: null,
                Description: desc.ToString().TrimEnd(),
                RequesterName: contacto?.Contacto ?? contacto?.Nombre ?? provNombre,
                RequesterEmail: contacto?.Email,
                RequesterPhone: contacto?.Telefono,
                TerceroId: provId,
                DueDate: lineas.Select(h => h.FechaProgramadaCompra).Where(f => f != null).OrderBy(f => f).FirstOrDefault());

            var created = await _tasks.CreateAsync(taskReq, actorUserId, actorName, ct);
            if (!created.IsOk || created.Value is null)
            {
                avisos.Add($"{provNombre ?? "Proveedor"}: no se pudo crear la tarea de cotizacion ({created.Error}).");
                continue;
            }

            var rfq = new RequerimientoRfq
            {
                TenantId = tid,
                Numero = numero,
                ProveedorId = provId,
                ProveedorContactoId = contactoId,
                TaskItemId = created.Value.Item.Id,
                Estado = RfqEstado.Enviada,
                FechaEnvio = DateTimeOffset.UtcNow,
                SolicitanteNombre = actorName,
            };
            _db.RequerimientoRfqs.Add(rfq);

            foreach (var h in lineas)
            {
                var p = padres.TryGetValue(h.RequerimientoId, out var pp) ? pp : null;
                _db.RequerimientoRfqLineas.Add(new RequerimientoRfqLinea
                {
                    TenantId = tid,
                    RfqId = rfq.Id,
                    RequerimientoCompraHijoId = h.Id,
                    RequerimientoId = h.RequerimientoId,
                    ClaveProducto = ClaveProducto(p?.ItemId, p?.Descripcion),
                    ItemId = p?.ItemId,
                    Descripcion = p?.Descripcion ?? string.Empty,
                    Cantidad = h.Cantidad,
                    UnidadMedida = p?.UnidadMedida ?? string.Empty,
                    FechaRequerida = h.FechaProgramadaCompra ?? p?.FechaNecesidad,
                });
                // La distribucion queda enlazada a la tarea de cotizacion (badge "Cotizada" + idempotencia).
                h.CotizacionTaskItemId = created.Value.Item.Id;
            }

            await _db.SaveChangesAsync(ct);

            // Ola B: sembrar el formulario del proveedor con las lineas (la "ida"). Idempotente por
            // (definicion, numero de tarea): si el paso del flujo ya materializo el borrador, se reusa.
            if (rfqFormDefId is Guid rdef)
            {
                await SeedRfqFormAsync(rfq, created.Value.Item.Number, lineas, padres, rfqMap, rdef, tid, ct);
            }

            totalLineas += lineas.Count;
            creadas.Add(new RfqDto(rfq.Id, rfq.Numero, provId, provNombre, rfq.Estado,
                rfq.TaskItemId, created.Value.Item.Number, rfq.FechaEnvio, rfq.CreatedAt, lineas.Count,
                Array.Empty<RfqLineaDto>()));
        }

        return new CotizarPorProveedorResultado(true, null, creadas.Count, totalLineas, omitidas, avisos, creadas);
    }

    public Task<CotizarCandidatosResultado> CotizarCandidatosAsync(
        CotizarCandidatosRequest req, Guid actorUserId, string actorName, CancellationToken ct = default)
        => CotizarCandidatosCoreAsync(req.RequerimientoId, req.ProveedorIds, req.Cantidad, null, actorUserId, actorName, ct);

    // Nucleo del multi-candidato (Ola E) con un override opcional de proceso de cotizacion POR PROVEEDOR
    // (Ola F / matriz): si procesoOverride trae una subcategoria para el proveedor, esa GANA sobre toda la
    // precedencia del modulo (producto > proveedor global > origen > default). Lo usa el fan-out de la matriz.
    private async Task<CotizarCandidatosResultado> CotizarCandidatosCoreAsync(
        Guid requerimientoId, IReadOnlyList<Guid> proveedorIds, decimal? cantidadReq,
        IReadOnlyDictionary<Guid, Guid>? procesoOverride, Guid actorUserId, string actorName, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid)
        {
            return new CotizarCandidatosResultado(false, "Sin tenant en contexto.", 0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }
        var provIds = (proveedorIds ?? Array.Empty<Guid>()).Where(p => p != Guid.Empty).Distinct().ToList();
        if (provIds.Count == 0)
        {
            return new CotizarCandidatosResultado(false, "Elige al menos un proveedor candidato.", 0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }

        var padre = await _db.RequerimientosCompra.AsNoTracking().FirstOrDefaultAsync(r => r.Id == requerimientoId, ct);
        if (padre is null)
        {
            return new CotizarCandidatosResultado(false, "La necesidad no existe.", 0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }

        var clave = ClaveProducto(padre.ItemId, padre.Descripcion);
        // Cantidad a cotizar: la indicada, o la pendiente (sin planificar); si ya esta todo planificado, la total.
        var planificado = await _db.RequerimientoCompraHijos.Where(h => h.RequerimientoId == padre.Id)
            .SumAsync(h => (decimal?)h.Cantidad, ct) ?? 0m;
        var pendiente = padre.Cantidad - planificado;
        var cantidad = cantidadReq is decimal c && c > 0 ? c : (pendiente > 0 ? pendiente : padre.Cantidad);

        // Proceso de cotizacion del ORIGEN de la necesidad (capa 3 de la precedencia de la Ola D).
        Guid? origenSubcat = null;
        if (padre.OrigenId is Guid oid)
        {
            origenSubcat = await _db.RequerimientoOrigenes.AsNoTracking()
                .Where(o => o.Id == oid).Select(o => o.SubcategoriaCotizacionId).FirstOrDefaultAsync(ct);
        }
        // Capas de precedencia (Ola D): producto > matriz(proveedor) > origen > default del modulo.
        var cotDefault = await _config.GetCotizacionDefaultAsync(ct);
        var provProceso = await _config.GetProveedorProcesoMapAsync(ct);
        var prodProceso = await _config.GetProductoProcesoMapAsync(ct);

        var avisos = new List<string>();
        var omitidas = 0;

        // Idempotencia: proveedores que ya tienen una RFQ ABIERTA (candidata o de distribucion) para esta
        // necesidad. No mandamos dos veces el mismo producto al mismo proveedor: si ya hay una RFQ viva
        // (candidato o hijo), se omite para no confundir al proveedor ni al comparador.
        var yaConRfq = await (from l in _db.RequerimientoRfqLineas
                              join r in _db.RequerimientoRfqs on l.RfqId equals r.Id
                              where l.RequerimientoId == padre.Id && RfqAbiertas.Contains(r.Estado)
                              select r.ProveedorId).Distinct().ToListAsync(ct);

        var provNombres = await _db.Terceros.AsNoTracking()
            .Where(t => provIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);

        // Ventana de tiempo (vigencia): el proveedor que ya tiene una oferta VIGENTE del mismo producto no se vuelve
        // a cotizar; su oferta ya aparece en el comparador del producto (las ofertas van por clave de producto).
        var vigentes = await OfertasVigentesAsync(padre, clave, provIds, ct);

        // Ola B: mapeo del formulario (si esta configurado y activo, se siembra el borrador por candidato).
        var rfqMap = await _config.GetRfqFormMapAsync(ct);
        Guid? rfqFormDefId = null;
        if (rfqMap.FormDefinitionId is Guid fdid && !string.IsNullOrWhiteSpace(rfqMap.GridFieldCode)
            && !string.IsNullOrWhiteSpace(rfqMap.ColClave))
        {
            var activo = await _db.FormDefinitions.AsNoTracking()
                .AnyAsync(d => d.Id == fdid && d.Status == FormStatus.Active && !d.IsArchived, ct);
            if (activo) { rfqFormDefId = fdid; }
            else { avisos.Add("El formulario de cotizacion (RFQ) configurado no esta activo; las RFQ se crearon sin inyectar las lineas."); }
        }

        await _seq.EnsureSequenceAsync("RFQ", ct);
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var creadas = new List<RfqDto>();

        foreach (var provId in provIds)
        {
            var provNombre = provNombres.TryGetValue(provId, out var pn) ? pn : null;
            if (yaConRfq.Contains(provId))
            {
                omitidas++;
                avisos.Add($"{provNombre ?? "Proveedor"}: ya tiene una RFQ abierta para este producto; se omitio.");
                continue;
            }
            if (vigentes.TryGetValue(provId, out var vig))
            {
                omitidas++;
                avisos.Add($"{provNombre ?? "Proveedor"}: tiene cotizacion vigente hasta {vig.Hasta:dd/MM/yyyy} " +
                    $"(precio unitario {vig.Precio.ToString("#,##0.##", inv)}); no se vuelve a cotizar.");
                continue;
            }

            // Precedencia: override de la regla-matriz (Ola F, por proveedor) > producto > proveedor global >
            // origen > default del modulo (Ola D).
            Guid? subcategoriaId =
                (procesoOverride is not null && procesoOverride.TryGetValue(provId, out var ov) ? (Guid?)ov : null)
                ?? (prodProceso.TryGetValue(clave, out var pc) ? pc : (Guid?)null)
                ?? (provProceso.TryGetValue(provId, out var mp) ? mp : (Guid?)null)
                ?? origenSubcat
                ?? cotDefault;
            if (subcategoriaId is null)
            {
                omitidas++;
                avisos.Add($"{provNombre ?? "Proveedor"}: no hay proceso de COTIZACION (ni por producto, ni por proveedor, ni en el origen, ni default del modulo); se omitio.");
                continue;
            }

            var contacto = await GetProveedorContactoAsync(provId, null, ct);
            var numero = await _seq.NextAsync("RFQ", "RFQ-", 4, ct);

            var desc = new StringBuilder();
            desc.Append($"Solicitud de cotizacion {numero} (candidato) generada desde Requerimientos de Compra.\n");
            desc.Append($"Proveedor: {provNombre ?? provId.ToString()}\n");
            if (contacto?.Contacto is { Length: > 0 } cn) { desc.Append($"Contacto: {cn}\n"); }
            desc.Append($"Producto: {padre.Descripcion} x {cantidad:#,##0.##} {padre.UnidadMedida}");
            if (padre.FechaNecesidad is { } fn) { desc.Append($" (req. {fn:yyyy-MM-dd})"); }

            var titulo = $"{numero} Cotizacion (candidato) a {provNombre ?? "proveedor"}: {padre.Descripcion}";
            titulo = SurrogateText.SafeTruncate(titulo, 200)!;

            var taskReq = new CreateTaskItemRequest(
                Title: titulo,
                ActivityTypeId: null,
                SubcategoriaId: subcategoriaId,
                BoardId: null,
                Description: desc.ToString().TrimEnd(),
                RequesterName: contacto?.Contacto ?? contacto?.Nombre ?? provNombre,
                RequesterEmail: contacto?.Email,
                RequesterPhone: contacto?.Telefono,
                TerceroId: provId,
                DueDate: padre.FechaNecesidad);

            var created = await _tasks.CreateAsync(taskReq, actorUserId, actorName, ct);
            if (!created.IsOk || created.Value is null)
            {
                avisos.Add($"{provNombre ?? "Proveedor"}: no se pudo crear la tarea de cotizacion ({created.Error}).");
                continue;
            }

            var rfq = new RequerimientoRfq
            {
                TenantId = tid,
                Numero = numero,
                ProveedorId = provId,
                ProveedorContactoId = null,            // candidato: contacto por defecto del proveedor
                TaskItemId = created.Value.Item.Id,
                Estado = RfqEstado.Enviada,
                FechaEnvio = DateTimeOffset.UtcNow,
                SolicitanteNombre = actorName,
            };
            _db.RequerimientoRfqs.Add(rfq);
            _db.RequerimientoRfqLineas.Add(new RequerimientoRfqLinea
            {
                TenantId = tid,
                RfqId = rfq.Id,
                RequerimientoCompraHijoId = null,      // candidato: sin distribucion comprometida
                RequerimientoId = padre.Id,
                ClaveProducto = clave,
                ItemId = padre.ItemId,
                Descripcion = padre.Descripcion,
                Cantidad = cantidad,
                UnidadMedida = padre.UnidadMedida,
                FechaRequerida = padre.FechaNecesidad,
            });
            await _db.SaveChangesAsync(ct);

            if (rfqFormDefId is Guid rdef)
            {
                var row = BuildRfqRow(rfqMap, padre.ItemId, padre.Descripcion, cantidad, padre.UnidadMedida, padre.FechaNecesidad, inv);
                await PersistRfqSeedAsync(rfq, created.Value.Item.Number, new List<Dictionary<string, string?>> { row }, rfqMap.GridFieldCode!, rdef, tid, ct);
            }

            creadas.Add(new RfqDto(rfq.Id, rfq.Numero, provId, provNombre, rfq.Estado,
                rfq.TaskItemId, created.Value.Item.Number, rfq.FechaEnvio, rfq.CreatedAt, 1, Array.Empty<RfqLineaDto>()));
        }

        return new CotizarCandidatosResultado(true, null, creadas.Count, omitidas, avisos, creadas);
    }

    public async Task<CotizarCandidatosResultado> CotizarSegunMatrizLoteAsync(
        IReadOnlyList<Guid> requerimientoIds, Guid actorUserId, string actorName, Guid? proveedorPruebaId = null,
        CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid)
        {
            return new CotizarCandidatosResultado(false, "Sin tenant en contexto.", 0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }
        // Modo prueba: el proveedor se valida ANTES de resolver la matriz. Ante la duda no se cotiza a nadie.
        string? nombrePrueba = null;
        if (proveedorPruebaId is Guid pruebaId)
        {
            nombrePrueba = await _db.Terceros.AsNoTracking()
                .Where(t => t.Id == pruebaId && (t.Perfiles & TerceroPerfil.Proveedor) == TerceroPerfil.Proveedor)
                .Select(t => t.Nombre).FirstOrDefaultAsync(ct);
            if (nombrePrueba is null)
            {
                return new CotizarCandidatosResultado(false,
                    "Modo prueba: el proveedor indicado no existe o no tiene el perfil Proveedor; no se cotizo a nadie.",
                    0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
            }
        }
        var ids = (requerimientoIds ?? Array.Empty<Guid>()).Where(i => i != Guid.Empty).Distinct().ToList();
        var padres = await _db.RequerimientosCompra.AsNoTracking()
            .Where(r => ids.Contains(r.Id)).OrderBy(r => r.CreatedAt).ToListAsync(ct);
        var avisos = new List<string>();
        var omitidas = 0;
        var inv = System.Globalization.CultureInfo.InvariantCulture;

        // 1) Por necesidad: proveedores de la matriz, menos los que ya tienen RFQ abierta o una oferta vigente.
        //    Se agrupan por proveedor -> lineas (necesidad, cantidad, proceso de la fila-regla).
        var porProveedor = new Dictionary<Guid, List<(RequerimientoCompra Padre, decimal Cantidad, Guid? Proceso)>>();
        var nombres = new Dictionary<Guid, string>();
        foreach (var padre in padres)
        {
            var provs = await GetProveedoresMatrizParaProductoAsync(padre.Id, ct);
            if (provs.Count == 0)
            {
                avisos.Add($"{padre.Descripcion}: ninguna regla de la matriz aplica; queda para cotizar a mano.");
                continue;
            }
            if (proveedorPruebaId is Guid soloPrueba)
            {
                // Se conserva el proceso de cotizacion de la regla para probar el mismo flujo que tendria el real.
                avisos.Add($"{padre.Descripcion}: MODO PRUEBA, se cotiza solo a {nombrePrueba} (la matriz tiene {provs.Count} proveedor(es)).");
                provs = [provs[0] with { ProveedorId = soloPrueba, ProveedorNombre = nombrePrueba! }];
            }
            var clave = ClaveProducto(padre.ItemId, padre.Descripcion);
            var planificado = await _db.RequerimientoCompraHijos.Where(h => h.RequerimientoId == padre.Id)
                .SumAsync(h => (decimal?)h.Cantidad, ct) ?? 0m;
            var pendiente = padre.Cantidad - planificado;
            var cantidad = pendiente > 0 ? pendiente : padre.Cantidad;
            var yaConRfq = await (from l in _db.RequerimientoRfqLineas
                                  join r in _db.RequerimientoRfqs on l.RfqId equals r.Id
                                  where l.RequerimientoId == padre.Id && RfqAbiertas.Contains(r.Estado)
                                  select r.ProveedorId).Distinct().ToListAsync(ct);
            var vigentes = await OfertasVigentesAsync(padre, clave, provs.Select(p => p.ProveedorId).ToList(), ct);
            foreach (var p in provs)
            {
                nombres[p.ProveedorId] = p.ProveedorNombre;
                if (yaConRfq.Contains(p.ProveedorId))
                {
                    omitidas++;
                    avisos.Add($"{p.ProveedorNombre} / {padre.Descripcion}: ya tiene una RFQ abierta; se omitio.");
                    continue;
                }
                if (vigentes.TryGetValue(p.ProveedorId, out var vig))
                {
                    omitidas++;
                    avisos.Add($"{p.ProveedorNombre} / {padre.Descripcion}: cotizacion vigente hasta {vig.Hasta:dd/MM/yyyy} " +
                        $"(precio unitario {vig.Precio.ToString("#,##0.##", inv)}); no se vuelve a cotizar.");
                    continue;
                }
                if (!porProveedor.TryGetValue(p.ProveedorId, out var lista)) { porProveedor[p.ProveedorId] = lista = new(); }
                lista.Add((padre, cantidad, p.SubcategoriaCotizacionId));
            }
        }
        if (porProveedor.Count == 0)
        {
            return new CotizarCandidatosResultado(true, null, 0, omitidas, avisos, Array.Empty<RfqDto>());
        }

        // 2) Configuracion comun (formulario RFQ y precedencia del proceso de cotizacion).
        var rfqMap = await _config.GetRfqFormMapAsync(ct);
        Guid? rfqFormDefId = null;
        if (rfqMap.FormDefinitionId is Guid fdid && !string.IsNullOrWhiteSpace(rfqMap.GridFieldCode)
            && !string.IsNullOrWhiteSpace(rfqMap.ColClave))
        {
            var activo = await _db.FormDefinitions.AsNoTracking()
                .AnyAsync(d => d.Id == fdid && d.Status == FormStatus.Active && !d.IsArchived, ct);
            if (activo) { rfqFormDefId = fdid; }
            else { avisos.Add("El formulario de cotizacion (RFQ) configurado no esta activo; las RFQ se crearon sin inyectar las lineas."); }
        }
        var cotDefault = await _config.GetCotizacionDefaultAsync(ct);
        var provProceso = await _config.GetProveedorProcesoMapAsync(ct);
        var prodProceso = await _config.GetProductoProcesoMapAsync(ct);
        var origenIds = padres.Where(p => p.OrigenId != null).Select(p => p.OrigenId!.Value).Distinct().ToList();
        var subcatPorOrigen = await _db.RequerimientoOrigenes.AsNoTracking()
            .Where(o => origenIds.Contains(o.Id)).ToDictionaryAsync(o => o.Id, o => o.SubcategoriaCotizacionId, ct);
        await _seq.EnsureSequenceAsync("RFQ", ct);

        // 3) UNA RFQ por proveedor con todas sus lineas.
        var creadas = new List<RfqDto>();
        foreach (var (provId, lineas) in porProveedor)
        {
            var provNombre = nombres.TryGetValue(provId, out var pn) ? pn : "Proveedor";
            // Precedencia: proceso de la fila-regla > producto > proveedor global > origen > default del modulo.
            Guid? subcategoriaId = lineas.Select(l => l.Proceso).FirstOrDefault(x => x is not null)
                ?? lineas.Select(l => prodProceso.TryGetValue(ClaveProducto(l.Padre.ItemId, l.Padre.Descripcion), out var pc) ? pc : (Guid?)null)
                    .FirstOrDefault(x => x is not null)
                ?? (provProceso.TryGetValue(provId, out var mp) ? mp : (Guid?)null)
                ?? lineas.Select(l => l.Padre.OrigenId is Guid o && subcatPorOrigen.TryGetValue(o, out var sc) ? sc : null)
                    .FirstOrDefault(x => x is not null)
                ?? cotDefault;
            if (subcategoriaId is null)
            {
                omitidas += lineas.Count;
                avisos.Add($"{provNombre}: no hay proceso de COTIZACION configurado (regla, producto, proveedor, origen ni default); se omitio.");
                continue;
            }

            var contacto = await GetProveedorContactoAsync(provId, null, ct);
            var numero = await _seq.NextAsync("RFQ", "RFQ-", 4, ct);
            var desc = new StringBuilder();
            desc.Append($"Solicitud de cotizacion {numero} generada automaticamente segun la matriz de proveedores.\n");
            desc.Append($"Proveedor: {provNombre}\n");
            if (contacto?.Contacto is { Length: > 0 } cn) { desc.Append($"Contacto: {cn}\n"); }
            desc.Append("Productos:\n");
            foreach (var l in lineas)
            {
                desc.Append($"- {l.Padre.Descripcion} x {l.Cantidad:#,##0.##} {l.Padre.UnidadMedida}");
                if (l.Padre.FechaNecesidad is { } fn) { desc.Append($" (req. {fn:yyyy-MM-dd})"); }
                desc.Append('\n');
            }
            var resumen = lineas.Count == 1 ? lineas[0].Padre.Descripcion : $"{lineas.Count} productos";
            var titulo = SurrogateText.SafeTruncate($"{numero} Cotizacion a {provNombre}: {resumen}", 200)!;
            var dueDate = lineas.Select(l => l.Padre.FechaNecesidad).Where(f => f is not null).Min();

            var created = await _tasks.CreateAsync(new CreateTaskItemRequest(
                Title: titulo,
                ActivityTypeId: null,
                SubcategoriaId: subcategoriaId,
                BoardId: null,
                Description: desc.ToString().TrimEnd(),
                RequesterName: contacto?.Contacto ?? contacto?.Nombre ?? provNombre,
                RequesterEmail: contacto?.Email,
                RequesterPhone: contacto?.Telefono,
                TerceroId: provId,
                DueDate: dueDate), actorUserId, actorName, ct);
            if (!created.IsOk || created.Value is null)
            {
                avisos.Add($"{provNombre}: no se pudo crear la tarea de cotizacion ({created.Error}).");
                continue;
            }

            var rfq = new RequerimientoRfq
            {
                TenantId = tid,
                Numero = numero,
                ProveedorId = provId,
                ProveedorContactoId = null,
                TaskItemId = created.Value.Item.Id,
                Estado = RfqEstado.Enviada,
                FechaEnvio = DateTimeOffset.UtcNow,
                SolicitanteNombre = actorName,
            };
            _db.RequerimientoRfqs.Add(rfq);
            var rows = new List<Dictionary<string, string?>>(lineas.Count);
            foreach (var l in lineas)
            {
                var clave = ClaveProducto(l.Padre.ItemId, l.Padre.Descripcion);
                _db.RequerimientoRfqLineas.Add(new RequerimientoRfqLinea
                {
                    TenantId = tid,
                    RfqId = rfq.Id,
                    RequerimientoCompraHijoId = null,
                    RequerimientoId = l.Padre.Id,
                    ClaveProducto = clave,
                    ItemId = l.Padre.ItemId,
                    Descripcion = l.Padre.Descripcion,
                    Cantidad = l.Cantidad,
                    UnidadMedida = l.Padre.UnidadMedida,
                    FechaRequerida = l.Padre.FechaNecesidad,
                });
                // Sin formulario RFQ configurado no hay columna clave: la solicitud se crea igual, sin sembrar lineas.
                if (rfqFormDefId is null) { continue; }
                rows.Add(BuildRfqRow(rfqMap, l.Padre.ItemId, l.Padre.Descripcion, l.Cantidad, l.Padre.UnidadMedida, l.Padre.FechaNecesidad, inv));
            }
            await _db.SaveChangesAsync(ct);
            if (rfqFormDefId is Guid rdef)
            {
                await PersistRfqSeedAsync(rfq, created.Value.Item.Number, rows, rfqMap.GridFieldCode!, rdef, tid, ct);
            }
            creadas.Add(new RfqDto(rfq.Id, rfq.Numero, provId, provNombre, rfq.Estado,
                rfq.TaskItemId, created.Value.Item.Number, rfq.FechaEnvio, rfq.CreatedAt, lineas.Count, Array.Empty<RfqLineaDto>()));
        }
        return new CotizarCandidatosResultado(true, null, creadas.Count, omitidas, avisos, creadas);
    }

    // Proveedores (de los pedidos) con una oferta VIGENTE del producto: proveedor -> (fin de la ventana, precio).
    // Por proveedor se toma su oferta mas reciente. La ventana se resuelve con RfqVigencia: "vigente hasta" de la
    // oferta, o los dias de vigencia de la matriz (regla del proveedor que aplique a la necesidad -incluye Familia-
    // o su default) desde la fecha de la cotizacion. Sin ventana = no cuenta como vigente.
    private async Task<Dictionary<Guid, (DateTimeOffset Hasta, decimal Precio)>> OfertasVigentesAsync(
        RequerimientoCompra padre, string clave, IReadOnlyList<Guid> provIds, CancellationToken ct)
    {
        var result = new Dictionary<Guid, (DateTimeOffset, decimal)>();
        var ofertas = await _db.RequerimientoCotizaciones.AsNoTracking()
            .Where(c => c.ClaveProducto == clave && provIds.Contains(c.ProveedorId))
            .Select(c => new { c.ProveedorId, c.PrecioUnitario, c.VigenciaHasta, c.FechaCotizacion, c.CreatedAt })
            .ToListAsync(ct);
        if (ofertas.Count == 0) { return result; }

        var reglas = await _config.ListReglasAsync(ct);
        var provVig = await _config.GetProveedorVigenciaMapAsync(ct);
        var dims = await NeedDimValuesAsync(padre, ct);
        var ahora = DateTimeOffset.UtcNow;
        foreach (var g in ofertas.GroupBy(o => o.ProveedorId))
        {
            var ult = g.OrderByDescending(o => o.FechaCotizacion ?? o.CreatedAt).First();
            var dias = ResolverVigenciaDias(reglas, provVig, dims, g.Key);
            var hasta = RfqVigencia.VigenteHasta(ult.VigenciaHasta, ult.FechaCotizacion, ult.CreatedAt, dias);
            if (hasta is DateTimeOffset h && RfqVigencia.EstaVigente(h, ahora)) { result[g.Key] = (h, ult.PrecioUnitario); }
        }
        return result;
    }

    // ==================== Ola F: fan-out desde la MATRIZ ====================
    // Resuelve los proveedores de la regla MAS ESPECIFICA que aplica al producto de la necesidad. Una regla
    // (mismo juego de condiciones) puede tener VARIAS filas, una por proveedor, cada una con su proceso de
    // cotizacion. Devuelve todos los proveedores de esa regla (deduplicados; si un proveedor aparece en 2 filas
    // del mismo juego, gana la de menor prioridad y conserva su proceso si lo tiene).
    public async Task<IReadOnlyList<ReglaProveedorResueltoDto>> GetProveedoresMatrizParaProductoAsync(
        Guid requerimientoId, CancellationToken ct = default)
    {
        var vacio = (IReadOnlyList<ReglaProveedorResueltoDto>)Array.Empty<ReglaProveedorResueltoDto>();
        var padre = await _db.RequerimientosCompra.AsNoTracking().FirstOrDefaultAsync(r => r.Id == requerimientoId, ct);
        if (padre is null) { return vacio; }
        // La matriz resuelve por las dimensiones del item del catalogo (si tiene) y por la Familia de la necesidad.
        var itemDims = await NeedDimValuesAsync(padre, ct);
        if (itemDims is null) { return vacio; }

        var reglas = await _config.ListReglasAsync(ct);
        var aplicables = reglas.Where(r => r.Activo && ReglaAplica(r, itemDims)).ToList();
        if (aplicables.Count == 0) { return vacio; }

        // Firma del juego de condiciones (para agrupar las filas de UNA misma regla).
        static string Sig(RequerimientoReglaDto r) => string.Join("|",
            r.Condiciones.OrderBy(c => c.Dimension).ThenBy(c => c.Valor, StringComparer.OrdinalIgnoreCase)
                .Select(c => $"{c.Dimension}:{c.Valor}"));
        // Regla ganadora = mas condiciones (mas especifica), a igualdad menor prioridad.
        var mejor = aplicables.OrderByDescending(r => r.Condiciones.Count).ThenBy(r => r.Prioridad).First();
        var sigGana = Sig(mejor);

        var result = new List<ReglaProveedorResueltoDto>();
        var vistos = new HashSet<Guid>();
        foreach (var r in aplicables.Where(r => Sig(r) == sigGana).OrderBy(r => r.Prioridad))
        {
            if (!vistos.Add(r.ProveedorId)) { continue; }
            result.Add(new ReglaProveedorResueltoDto(
                r.ProveedorId, r.ProveedorNombre ?? "(proveedor)", r.SubcategoriaCotizacionId, r.SubcategoriaNombre,
                r.SubcategoriaCompraId, r.SubcategoriaCompraNombre));
        }
        return result;
    }

    public async Task<CotizarCandidatosResultado> CotizarSegunMatrizAsync(
        Guid requerimientoId, Guid actorUserId, string actorName, CancellationToken ct = default)
    {
        var provs = await GetProveedoresMatrizParaProductoAsync(requerimientoId, ct);
        if (provs.Count == 0)
        {
            return new CotizarCandidatosResultado(false,
                "El producto no tiene una regla de la matriz con proveedores que aplique (requiere un item del catalogo con marca/grupo/etc. y una regla configurada).",
                0, 0, Array.Empty<string>(), Array.Empty<RfqDto>());
        }
        var procesoOverride = provs.Where(p => p.SubcategoriaCotizacionId is Guid)
            .ToDictionary(p => p.ProveedorId, p => p.SubcategoriaCotizacionId!.Value);
        return await CotizarCandidatosCoreAsync(requerimientoId, provs.Select(p => p.ProveedorId).ToList(),
            null, procesoOverride, actorUserId, actorName, ct);
    }

    // Ola B: siembra (o reusa) el borrador del formulario de cotizacion del proveedor, con una fila por linea.
    // La fila lleva la CLAVE de producto en la columna oculta configurada (para empatar la respuesta en la Ola C)
    // y el snapshot (descripcion/cantidad/unidad/fecha) en las columnas mapeadas. El documento se serializa con el
    // MISMO formato que FormResponseService ({ fieldCode: { value, type } }); el valor de la grilla es el arreglo
    // JSON de filas. No se usa IFormResponseService a proposito (evita un ciclo de dependencias con el motor de
    // reglas); se escribe el FormResponse por el contexto, tenant-scoped por el filtro global.
    private async Task SeedRfqFormAsync(RequerimientoRfq rfq, string taskNumber, List<RequerimientoCompraHijo> lineas,
        IReadOnlyDictionary<Guid, RequerimientoCompra> padres, RfqFormMapDto map, Guid defId, Guid tid, CancellationToken ct)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var rows = new List<Dictionary<string, string?>>(lineas.Count);
        foreach (var h in lineas)
        {
            var p = padres.TryGetValue(h.RequerimientoId, out var pp) ? pp : null;
            rows.Add(BuildRfqRow(map, p?.ItemId, p?.Descripcion, h.Cantidad, p?.UnidadMedida,
                h.FechaProgramadaCompra ?? p?.FechaNecesidad, inv));
        }
        await PersistRfqSeedAsync(rfq, taskNumber, rows, map.GridFieldCode!, defId, tid, ct);
    }

    // Arma una fila del formulario RFQ (clave oculta + snapshot segun el mapeo). Fuente unica para la "ida".
    private static Dictionary<string, string?> BuildRfqRow(RfqFormMapDto map, Guid? itemId, string? descripcion,
        decimal cantidad, string? unidad, DateTimeOffset? fecha, System.Globalization.CultureInfo inv)
    {
        var row = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [map.ColClave!] = ClaveProducto(itemId, descripcion),
        };
        if (!string.IsNullOrWhiteSpace(map.ColDescripcion)) { row[map.ColDescripcion!] = descripcion ?? string.Empty; }
        if (!string.IsNullOrWhiteSpace(map.ColCantidad)) { row[map.ColCantidad!] = cantidad.ToString(inv); }
        if (!string.IsNullOrWhiteSpace(map.ColUnidad)) { row[map.ColUnidad!] = unidad ?? string.Empty; }
        if (!string.IsNullOrWhiteSpace(map.ColFecha) && fecha is DateTimeOffset f) { row[map.ColFecha!] = f.ToString("yyyy-MM-dd", inv); }
        return row;
    }

    // Escribe (o reusa, por idempotencia) el borrador del formulario RFQ con las filas dadas. Comun a la
    // cotizacion por proveedor (Ola B) y a la multi-candidato (Ola E).
    private async Task PersistRfqSeedAsync(RequerimientoRfq rfq, string taskNumber,
        List<Dictionary<string, string?>> rows, string grid, Guid defId, Guid tid, CancellationToken ct)
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        // Idempotencia: si ya existe una respuesta para (definicion, numero de tarea) -- p.ej. el paso del flujo
        // ya la materializo, o una corrida previa la sembro -- se reusa en vez de duplicar.
        var existing = await _db.FormResponses.AsNoTracking()
            .Where(r => r.DefinitionId == defId && r.Reference == taskNumber)
            .OrderBy(r => r.CreatedAt)
            .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct);
        if (existing is Guid exId)
        {
            rfq.FormResponseId = exId;
            await _db.SaveChangesAsync(ct);
            return;
        }

        var rowsJson = JsonSerializer.Serialize(rows, web);
        var doc = new Dictionary<string, Ecorex.Application.Forms.FormFieldValue>(StringComparer.Ordinal)
        {
            [grid] = new(rowsJson, FormControlType.GridDetail.ToString()),
        };
        var response = new FormResponse
        {
            TenantId = tid,
            DefinitionId = defId,
            Reference = taskNumber,
            Status = FormResponseStatus.Draft,
            Data = JsonSerializer.Serialize(doc, web),
        };
        _db.FormResponses.Add(response);
        rfq.FormResponseId = response.Id;
        await _db.SaveChangesAsync(ct);
    }

    // ---- Orden de compra: siembra de formularios (OC + recepcion) ----

    private sealed record OcLineaSemilla(string Clave, string Descripcion, decimal Cantidad, string Unidad,
        decimal Precio, decimal IvaPct, decimal Descuento, decimal Flete, decimal Total, DateTimeOffset? FechaEntrega);

    private sealed record OcEncabezadoSemilla(string Numero, DateOnly Fecha, string Proveedor, string? Nit,
        string? Contacto, decimal Subtotal, decimal Descuento, decimal Iva, decimal Fletes, decimal Total);

    // Fecha "hoy" en la zona del tenant (regla 9: nada de fechas implicitas del servidor). Bogota por defecto.
    public async Task<DateTime> GetHoyAsync(CancellationToken ct = default)
        => (await HoyTenantAsync(ct)).ToDateTime(TimeOnly.MinValue);

    private async Task<DateOnly> HoyTenantAsync(CancellationToken ct)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, await TzTenantAsync(ct)).DateTime);

    private async Task<TimeZoneInfo> TzTenantAsync(CancellationToken ct)
    {
        var tzId = _tenant.TenantId is Guid t
            ? await _db.Tenants.AsNoTracking().Where(x => x.Id == t).Select(x => x.TimeZoneId).FirstOrDefaultAsync(ct)
            : null;
        TimeZoneInfo tz;
        try { tz = TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(tzId) ? "America/Bogota" : tzId); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            tz = TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "COT", "COT");
        }
        return tz;
    }

    // Siembra, anclados a la tarea de la OC (Reference = numero de tarea): (1) el formulario de la Orden de compra
    // (encabezado + grilla con las lineas y sus montos) -- de el sale el PDF que el paso del flujo adjunta al
    // WhatsApp y al correo del proveedor --, y (2) el borrador de la recepcion con lo PEDIDO por linea.
    private async Task SeedOrdenCompraFormsAsync(OcFormMapDto map, string taskNumber, OcEncabezadoSemilla enc,
        List<OcLineaSemilla> lineas, CancellationToken ct)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        static string Num(decimal v) => Math.Round(v, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

        if (map.FormDefinitionId is Guid ocDef)
        {
            var campos = new Dictionary<string, string?>(StringComparer.Ordinal);
            void Put(string? code, string? value) { if (!string.IsNullOrWhiteSpace(code)) { campos[code!] = value ?? string.Empty; } }
            Put(map.CampoNumero, enc.Numero);
            Put(map.CampoFecha, enc.Fecha.ToString("yyyy-MM-dd", inv));
            Put(map.CampoProveedor, enc.Proveedor);
            Put(map.CampoNit, enc.Nit);
            Put(map.CampoContacto, enc.Contacto);
            Put(map.CampoSubtotal, Num(enc.Subtotal));
            Put(map.CampoDescuento, Num(enc.Descuento));
            Put(map.CampoIva, Num(enc.Iva));
            Put(map.CampoFletes, Num(enc.Fletes));
            Put(map.CampoTotal, Num(enc.Total));

            List<Dictionary<string, string?>>? rows = null;
            if (!string.IsNullOrWhiteSpace(map.GridFieldCode))
            {
                rows = new List<Dictionary<string, string?>>(lineas.Count);
                foreach (var l in lineas)
                {
                    var row = new Dictionary<string, string?>(StringComparer.Ordinal);
                    void Col(string? col, string? value) { if (!string.IsNullOrWhiteSpace(col)) { row[col!] = value ?? string.Empty; } }
                    Col(map.ColClave, l.Clave);
                    Col(map.ColDescripcion, l.Descripcion);
                    Col(map.ColCantidad, Num(l.Cantidad));
                    Col(map.ColUnidad, l.Unidad);
                    Col(map.ColPrecio, Num(l.Precio));
                    Col(map.ColIva, Num(l.IvaPct));
                    Col(map.ColDescuento, Num(l.Descuento));
                    Col(map.ColFlete, Num(l.Flete));
                    Col(map.ColTotal, Num(l.Total));
                    if (l.FechaEntrega is DateTimeOffset fe) { Col(map.ColFechaEntrega, fe.ToString("yyyy-MM-dd", inv)); }
                    rows.Add(row);
                }
            }
            await PersistFormSeedAsync(ocDef, taskNumber, campos, map.GridFieldCode, rows, tid, ct);
        }

        if (map.RecepcionFormId is Guid recDef)
        {
            var campos = new Dictionary<string, string?>(StringComparer.Ordinal);
            if (!string.IsNullOrWhiteSpace(map.RecCampoNumero)) { campos[map.RecCampoNumero!] = enc.Numero; }
            if (!string.IsNullOrWhiteSpace(map.RecCampoProveedor)) { campos[map.RecCampoProveedor!] = enc.Proveedor; }
            List<Dictionary<string, string?>>? rows = null;
            if (!string.IsNullOrWhiteSpace(map.RecepcionGrid))
            {
                rows = new List<Dictionary<string, string?>>(lineas.Count);
                foreach (var l in lineas)
                {
                    var row = new Dictionary<string, string?>(StringComparer.Ordinal);
                    if (!string.IsNullOrWhiteSpace(map.RecColClave)) { row[map.RecColClave!] = l.Clave; }
                    if (!string.IsNullOrWhiteSpace(map.RecColDescripcion)) { row[map.RecColDescripcion!] = l.Descripcion; }
                    if (!string.IsNullOrWhiteSpace(map.RecColPedida)) { row[map.RecColPedida!] = Num(l.Cantidad); }
                    if (!string.IsNullOrWhiteSpace(map.RecColUnidad)) { row[map.RecColUnidad!] = l.Unidad; }
                    rows.Add(row);
                }
            }
            await PersistFormSeedAsync(recDef, taskNumber, campos, map.RecepcionGrid, rows, tid, ct);
        }
    }

    // Escribe la respuesta (borrador) de un formulario anclada a la tarea con campos simples + una grilla. Si ya
    // existe un BORRADOR para (definicion, numero de tarea) -- p.ej. el paso del flujo lo materializo vacio al
    // llegar --, se le FUSIONAN los valores (no se duplica); si ya fue enviado, no se toca. Mismo formato de
    // documento que FormResponseService ({ fieldCode: { value, type } }), con el tipo real de cada campo.
    private async Task PersistFormSeedAsync(Guid defId, string taskNumber, Dictionary<string, string?> campos,
        string? grid, List<Dictionary<string, string?>>? rows, Guid tid, CancellationToken ct)
    {
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var tipos = await _db.FormQuestions.AsNoTracking().Where(q => q.DefinitionId == defId)
            .Select(q => new { q.FieldCode, q.ControlType }).ToListAsync(ct);
        var tipoDe = tipos.GroupBy(t => t.FieldCode).ToDictionary(g => g.Key, g => g.First().ControlType.ToString(), StringComparer.Ordinal);

        var existing = await _db.FormResponses
            .Where(r => r.DefinitionId == defId && r.Reference == taskNumber)
            .OrderBy(r => r.CreatedAt).FirstOrDefaultAsync(ct);
        if (existing is not null && existing.Status != FormResponseStatus.Draft) { return; }

        Dictionary<string, Ecorex.Application.Forms.FormFieldValue> doc;
        try
        {
            doc = existing is not null && !string.IsNullOrWhiteSpace(existing.Data)
                ? JsonSerializer.Deserialize<Dictionary<string, Ecorex.Application.Forms.FormFieldValue>>(existing.Data, web)
                    ?? new(StringComparer.Ordinal)
                : new(StringComparer.Ordinal);
        }
        catch (JsonException) { doc = new(StringComparer.Ordinal); }

        foreach (var (code, value) in campos)
        {
            if (!tipoDe.TryGetValue(code, out var tipo)) { continue; }   // campo inexistente en el formulario: se ignora
            doc[code] = new(value ?? string.Empty, tipo);
        }
        if (!string.IsNullOrWhiteSpace(grid) && rows is not null)
        {
            doc[grid!] = new(JsonSerializer.Serialize(rows, web), FormControlType.GridDetail.ToString());
        }

        var data = JsonSerializer.Serialize(doc, web);
        if (existing is not null) { existing.Data = data; }
        else
        {
            _db.FormResponses.Add(new FormResponse
            {
                TenantId = tid,
                DefinitionId = defId,
                Reference = taskNumber,
                Status = FormResponseStatus.Draft,
                Data = data,
            });
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<RfqDto>> ListRfqAsync(int max = 100, CancellationToken ct = default)
    {
        if (max <= 0) { max = 100; }
        var rfqs = await _db.RequerimientoRfqs.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt).Take(max).ToListAsync(ct);
        return await MapRfqsAsync(rfqs, ct);
    }

    public async Task<IReadOnlyList<RfqDto>> ListRfqPorProductoAsync(Guid? itemId, string? descripcion, CancellationToken ct = default)
    {
        var clave = ClaveProducto(itemId, descripcion);
        var rfqIds = await _db.RequerimientoRfqLineas.AsNoTracking()
            .Where(l => l.ClaveProducto == clave).Select(l => l.RfqId).Distinct().ToListAsync(ct);
        if (rfqIds.Count == 0) { return Array.Empty<RfqDto>(); }
        var rfqs = await _db.RequerimientoRfqs.AsNoTracking()
            .Where(r => rfqIds.Contains(r.Id)).OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
        return await MapRfqsAsync(rfqs, ct);
    }

    // Proyecta RFQ -> RfqDto (lineas, nombre de proveedor, numero de la tarea portadora). Comun a los listados.
    private async Task<IReadOnlyList<RfqDto>> MapRfqsAsync(List<RequerimientoRfq> rfqs, CancellationToken ct)
    {
        if (rfqs.Count == 0) { return Array.Empty<RfqDto>(); }

        var rfqIds = rfqs.Select(r => r.Id).ToList();
        var lineas = await _db.RequerimientoRfqLineas.AsNoTracking()
            .Where(l => rfqIds.Contains(l.RfqId)).ToListAsync(ct);
        var lineasPorRfq = lineas.GroupBy(l => l.RfqId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<RfqLineaDto>)g.Select(l => new RfqLineaDto(
                l.Id, l.RequerimientoCompraHijoId, l.Descripcion, l.Cantidad, l.UnidadMedida, l.FechaRequerida,
                l.PrecioUnitario, l.VigenciaDias, l.LeadTime, l.Marca, l.Nota)).ToList());

        var provIds = rfqs.Select(r => r.ProveedorId).Distinct().ToList();
        var provNombres = await _db.Terceros.AsNoTracking()
            .Where(t => provIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        var taskIds = rfqs.Where(r => r.TaskItemId != null).Select(r => r.TaskItemId!.Value).Distinct().ToList();
        var taskNums = taskIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.TaskItems.AsNoTracking().Where(t => taskIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Number, ct);

        return rfqs.Select(r =>
        {
            var ls = lineasPorRfq.TryGetValue(r.Id, out var x) ? x : Array.Empty<RfqLineaDto>();
            return new RfqDto(r.Id, r.Numero, r.ProveedorId,
                provNombres.TryGetValue(r.ProveedorId, out var pn) ? pn : null,
                r.Estado, r.TaskItemId,
                r.TaskItemId is Guid tiid && taskNums.TryGetValue(tiid, out var tn) ? tn : null,
                r.FechaEnvio, r.CreatedAt, ls.Count, ls);
        }).ToList();
    }

    public Task<ProveedorContactoDto?> GetProveedorContactoAsync(Guid proveedorId, CancellationToken ct = default)
        => GetProveedorContactoAsync(proveedorId, null, ct);

    public async Task<ProveedorContactoDto?> GetProveedorContactoAsync(Guid proveedorId, Guid? contactoId, CancellationToken ct = default)
    {
        var t = await _db.Terceros.AsNoTracking()
            .Where(x => x.Id == proveedorId)
            .Select(x => new
            {
                x.Nombre,
                x.Email,
                x.Telefono,
                // Contacto especifico si se pidio; si no, el primero por nombre.
                Contacto = (contactoId == null
                        ? x.Contactos.OrderBy(c => c.Nombre)
                        : x.Contactos.Where(c => c.Id == contactoId).OrderBy(c => c.Nombre))
                    .Select(c => new { c.Nombre, c.Email, c.Telefono })
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(ct);
        if (t is null) { return null; }
        // Prefiere los datos del contacto embebido; cae a los del propio proveedor.
        var contactoNombre = t.Contacto?.Nombre;
        var email = !string.IsNullOrWhiteSpace(t.Contacto?.Email) ? t.Contacto!.Email : t.Email;
        var tel = !string.IsNullOrWhiteSpace(t.Contacto?.Telefono) ? t.Contacto!.Telefono : t.Telefono;
        // Sin contacto elegido y sin ningun dato: usa el primero que SI tenga correo o telefono.
        if (contactoId is null && string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(tel))
        {
            var otro = await _db.TerceroContactos.AsNoTracking()
                .Where(c => c.TerceroId == proveedorId && ((c.Email != null && c.Email != "") || (c.Telefono != null && c.Telefono != "")))
                .OrderBy(c => c.Nombre).Select(c => new { c.Nombre, c.Email, c.Telefono }).FirstOrDefaultAsync(ct);
            if (otro is not null) { return new ProveedorContactoDto(proveedorId, t.Nombre, otro.Nombre, otro.Email, otro.Telefono); }
        }
        return new ProveedorContactoDto(proveedorId, t.Nombre, contactoNombre, email, tel);
    }

    public async Task<IReadOnlyList<OcProveedorLineaDto>> GetPlanificadoPorProveedorAsync(CancellationToken ct = default)
    {
        // Todo lo que esta EN PLANIFICACION con proveedor (aun sin orden de compra emitida), de TODOS los
        // proveedores del tenant (el filtro global por tenant ya aplica). Lo ya gestionado no se repite aqui.
        var hijos = await _db.RequerimientoCompraHijos.AsNoTracking()
            .Where(h => h.ProveedorId != null && h.TaskItemId == null
                        && h.Estado != RequerimientoEstado.Ejecutado && h.Estado != RequerimientoEstado.Cerrado)
            .OrderBy(h => h.FechaProgramadaCompra).ToListAsync(ct);
        if (hijos.Count == 0) { return Array.Empty<OcProveedorLineaDto>(); }

        // Producto/unidad/actividad de origen por requerimiento (en memoria, como el resto del servicio).
        var reqIds = hijos.Select(h => h.RequerimientoId).Distinct().ToList();
        var reqs = await _db.RequerimientosCompra.AsNoTracking()
            .Where(r => reqIds.Contains(r.Id))
            .Select(r => new { r.Id, r.Descripcion, r.ItemId, r.UnidadMedida, r.SourceTaskItemId })
            .ToListAsync(ct);
        var reqMap = reqs.ToDictionary(x => x.Id);

        var itemIds = reqs.Where(x => x.ItemId != null).Select(x => x.ItemId!.Value).Distinct().ToList();
        var itemNames = itemIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Items.AsNoTracking().Where(i => itemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, i => i.Name, ct);

        var taskIds = reqs.Where(x => x.SourceTaskItemId != null).Select(x => x.SourceTaskItemId!.Value).Distinct().ToList();
        var taskNums = taskIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.TaskItems.AsNoTracking().Where(t => taskIds.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Number, ct);

        var provIds = hijos.Select(h => h.ProveedorId!.Value).Distinct().ToList();
        var provNames = await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);

        // Contacto por proveedor y contacto elegido en la linea: una resolucion por par distinto (no por linea).
        var contactos = new Dictionary<(Guid Prov, Guid? Contacto), ProveedorContactoDto?>();
        foreach (var par in hijos.Select(h => (h.ProveedorId!.Value, h.ProveedorContactoId)).Distinct())
        {
            contactos[par] = await GetProveedorContactoAsync(par.Value, par.ProveedorContactoId, ct);
        }

        // Punto #4: flete de cada linea desde la oferta del proveedor (reparto entre divisiones de la misma oferta).
        var fletesLinea = await FletesDeLineasAsync(hijos.Select(h =>
        {
            reqMap.TryGetValue(h.RequerimientoId, out var rq0);
            return new OcFleteLinea(ClaveProducto(rq0?.ItemId, rq0?.Descripcion), h.ProveedorId!.Value, h.PrecioUnitario, h.Cantidad);
        }).ToList(), ct);
        var idxLinea = 0;

        return hijos.Select(h =>
        {
            var fleteLinea = fletesLinea[idxLinea++];
            var pid = h.ProveedorId!.Value;
            reqMap.TryGetValue(h.RequerimientoId, out var rq);
            var producto = rq is null
                ? ""
                : (!string.IsNullOrWhiteSpace(rq.Descripcion) ? rq.Descripcion
                    : (rq.ItemId is Guid iid && itemNames.TryGetValue(iid, out var inm) ? inm : ""));
            contactos.TryGetValue((pid, h.ProveedorContactoId), out var c);
            return new OcProveedorLineaDto(
                pid,
                provNames.TryGetValue(pid, out var pn) ? pn : "(proveedor)",
                c?.Contacto, c?.Email, c?.Telefono,
                h.Id,
                h.RequerimientoId, producto,
                rq?.SourceTaskItemId is Guid st && taskNums.TryGetValue(st, out var tn) ? tn : null,
                rq?.UnidadMedida,
                h.Cantidad, h.PrecioUnitario, h.FechaProgramadaCompra,
                h.CaracteristicasDespacho, h.TiempoEntrega, h.Estado, h.TaskItemId, h.CotizacionTaskItemId,
                h.IvaPct ?? ComprasFiscal.IvaDefault, h.DescuentoPct, h.DescuentoValor, fleteLinea);
        }).ToList();
    }

    public async Task<IReadOnlyList<OcTramiteDto>> GetOrdenesEnTramiteAsync(IReadOnlyCollection<Guid>? requerimientoIds = null, CancellationToken ct = default)
    {
        // Una OC = la actividad que creo "Generar orden de compra" (hijo.TaskItemId). El filtro por tenant ya aplica.
        var gestionadas = _db.RequerimientoCompraHijos.AsNoTracking().Where(h => h.TaskItemId != null);
        List<Guid> taskIds;
        if (requerimientoIds is not null)
        {
            var rids = requerimientoIds.Distinct().ToList();
            if (rids.Count == 0) { return Array.Empty<OcTramiteDto>(); }
            taskIds = await gestionadas.Where(h => rids.Contains(h.RequerimientoId))
                .Select(h => h.TaskItemId!.Value).Distinct().ToListAsync(ct);
        }
        else
        {
            taskIds = await gestionadas.Select(h => h.TaskItemId!.Value).Distinct().ToListAsync(ct);
        }
        if (taskIds.Count == 0) { return Array.Empty<OcTramiteDto>(); }

        // Lineas COMPLETAS de cada OC (aunque el filtro venga de una sola necesidad).
        var hijos = await gestionadas.Where(h => taskIds.Contains(h.TaskItemId!.Value)).ToListAsync(ct);
        var tareas = await _db.TaskItems.AsNoTracking().Where(t => taskIds.Contains(t.Id))
            .Select(t => new { t.Id, t.Number, t.Title, t.Status, t.CreatedAt, t.BoardId, t.ColumnId })
            .ToListAsync(ct);
        if (tareas.Count == 0) { return Array.Empty<OcTramiteDto>(); }

        var colIds = tareas.Where(t => t.ColumnId != null).Select(t => t.ColumnId!.Value).Distinct().ToList();
        var cols = colIds.Count == 0
            ? new Dictionary<Guid, (string Name, string? Color, bool IsDone)>()
            : (await _db.TaskBoardColumns.AsNoTracking().Where(c => colIds.Contains(c.Id))
                .Select(c => new { c.Id, c.Name, c.Color, c.IsDone }).ToListAsync(ct))
                .ToDictionary(c => c.Id, c => (c.Name, c.Color, c.IsDone));
        var boardIds = tareas.Where(t => t.BoardId != null).Select(t => t.BoardId!.Value).Distinct().ToList();
        var boards = boardIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.TaskBoards.AsNoTracking().Where(b => boardIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, ct);

        var reqIds = hijos.Select(h => h.RequerimientoId).Distinct().ToList();
        var reqs = await _db.RequerimientosCompra.AsNoTracking().Where(r => reqIds.Contains(r.Id))
            .Select(r => new { r.Id, r.Descripcion, r.ItemId, r.UnidadMedida }).ToListAsync(ct);
        var reqMap = reqs.ToDictionary(x => x.Id);
        var itemIds = reqs.Where(x => x.ItemId != null).Select(x => x.ItemId!.Value).Distinct().ToList();
        var itemNames = itemIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Items.AsNoTracking().Where(i => itemIds.Contains(i.Id)).ToDictionaryAsync(i => i.Id, i => i.Name, ct);
        var provIds = hijos.Where(h => h.ProveedorId != null).Select(h => h.ProveedorId!.Value).Distinct().ToList();
        var provNames = provIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);

        // Total con la MISMA regla fiscal de la OC (descuento + IVA + flete de la oferta), como al generarla.
        var fletes = await FletesDeLineasAsync(hijos.Select(h =>
        {
            reqMap.TryGetValue(h.RequerimientoId, out var rq0);
            return new OcFleteLinea(ClaveProducto(rq0?.ItemId, rq0?.Descripcion), h.ProveedorId ?? Guid.Empty, h.PrecioUnitario, h.Cantidad);
        }).ToList(), ct);
        var lineas = hijos.Select((h, i) =>
        {
            reqMap.TryGetValue(h.RequerimientoId, out var rq);
            var producto = rq is null ? "(producto)"
                : (!string.IsNullOrWhiteSpace(rq.Descripcion) ? rq.Descripcion
                    : (rq.ItemId is Guid iid && itemNames.TryGetValue(iid, out var inm) ? inm : "(producto)"));
            var f = ComprasFiscal.Calcular(h.PrecioUnitario, h.Cantidad, h.IvaPct ?? ComprasFiscal.IvaDefault,
                h.DescuentoPct, h.DescuentoValor, fletes[i]);
            return (TaskId: h.TaskItemId!.Value, h.ProveedorId,
                Dto: new OcTramiteLineaDto(h.Id, h.RequerimientoId, producto, h.Cantidad, rq?.UnidadMedida, f.Total, h.Estado));
        }).ToList();

        var tz = await TzTenantAsync(ct);
        var res = new List<OcTramiteDto>(tareas.Count);
        foreach (var t in tareas)
        {
            var mias = lineas.Where(l => l.TaskId == t.Id).ToList();
            if (mias.Count == 0) { continue; }
            var provId = mias.Select(l => l.ProveedorId).FirstOrDefault(p => p != null);
            (string Name, string? Color, bool IsDone)? col = t.ColumnId is Guid cid && cols.TryGetValue(cid, out var cv) ? cv : null;
            var dtos = mias.Select(l => l.Dto).OrderBy(l => l.Producto, StringComparer.OrdinalIgnoreCase).ToList();
            var cerrada = t.Status is TaskItemStatus.Done or TaskItemStatus.Closed
                          || col?.IsDone == true
                          || dtos.All(l => l.Recibida);
            res.Add(new OcTramiteDto(t.Id, t.Number, OcNumeroDeTitulo(t.Title), t.Title,
                provId, provId is Guid pid && provNames.TryGetValue(pid, out var pn) ? pn : "(proveedor)",
                TimeZoneInfo.ConvertTime(t.CreatedAt, tz), dtos.Sum(l => l.Total),
                t.BoardId, t.BoardId is Guid bid && boards.TryGetValue(bid, out var bn) ? bn : null,
                col?.Name, col?.Color, cerrada, dtos));
        }
        return res.OrderByDescending(o => o.Creada).ToList();
    }

    /// <summary>El titulo de la actividad de OC empieza con su consecutivo ("OC-0001 Orden de compra: ...").</summary>
    internal static string? OcNumeroDeTitulo(string? titulo)
    {
        if (string.IsNullOrWhiteSpace(titulo)) { return null; }
        var i = titulo.IndexOf(" Orden de compra", StringComparison.OrdinalIgnoreCase);
        return i > 0 ? titulo[..i].Trim() : null;
    }

    public async Task<IReadOnlyList<decimal>> CalcularFletesOcAsync(IReadOnlyList<OcFleteConsulta> lineas, CancellationToken ct = default)
        => await FletesDeLineasAsync((lineas ?? Array.Empty<OcFleteConsulta>())
            .Select(l => new OcFleteLinea(ClaveProducto(l.ItemId, l.Descripcion), l.ProveedorId, l.Precio, l.Cantidad)).ToList(), ct);

    // Punto #4: flete por linea de la Orden de compra, resuelto desde las ofertas del proveedor (ver OcFletes).
    private async Task<IReadOnlyList<decimal>> FletesDeLineasAsync(IReadOnlyList<OcFleteLinea> lineas, CancellationToken ct)
        => lineas.Count == 0 ? Array.Empty<decimal>() : (await FletesPorGrupoAsync([lineas], ct))[0];

    // Igual, para varias ordenes a la vez (una sola lectura de ofertas): el flete global se reparte DENTRO de cada grupo.
    private async Task<IReadOnlyList<IReadOnlyList<decimal>>> FletesPorGrupoAsync(IReadOnlyList<IReadOnlyList<OcFleteLinea>> grupos, CancellationToken ct)
    {
        var fletes = await _config.GetCotizacionFletesAsync(ct);
        if (fletes.Count == 0) { return grupos.Select(g => (IReadOnlyList<decimal>)new decimal[g.Count]).ToList(); }
        var lineas = grupos.SelectMany(g => g).ToList();
        var claves = lineas.Select(l => l.Clave).Distinct().ToList();
        var provs = lineas.Select(l => l.ProveedorId).Distinct().ToList();
        var ofertas = (await _db.RequerimientoCotizaciones.AsNoTracking()
                .Where(c => claves.Contains(c.ClaveProducto) && provs.Contains(c.ProveedorId) && c.PrecioUnitario > 0m)
                .Select(c => new { c.Id, c.ClaveProducto, c.ProveedorId, c.PrecioUnitario, c.FechaCotizacion, c.CreatedAt })
                .ToListAsync(ct))
            .Select(c => new OcFleteOferta(c.Id, c.ClaveProducto, c.ProveedorId, c.PrecioUnitario, c.FechaCotizacion ?? c.CreatedAt))
            .ToList();
        return grupos.Select(g => OcFletes.Asignar(g, ofertas, fletes)).ToList();
    }

    public async Task<IReadOnlyList<ProveedorContactoItemDto>> ListContactosAsync(Guid proveedorId, CancellationToken ct = default)
        => await _db.TerceroContactos.AsNoTracking()
            .Where(c => c.TerceroId == proveedorId)
            .OrderBy(c => c.Nombre)
            .Select(c => new ProveedorContactoItemDto(c.Id, c.Nombre, c.Cargo, c.Email, c.Telefono))
            .ToListAsync(ct);

    public async Task<ProveedorContactoItemDto> GuardarContactoAsync(Guid proveedorId, ContactoInput input, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { throw new InvalidOperationException("Sin tenant en contexto."); }
        var nombre = (input.Nombre ?? "").Trim();
        if (nombre.Length == 0) { throw new InvalidOperationException("El contacto debe tener nombre."); }
        var prov = await _db.Terceros.AsNoTracking().FirstOrDefaultAsync(t => t.Id == proveedorId, ct);
        if (prov is null) { throw new InvalidOperationException("No se encontro el proveedor."); }

        TerceroContacto c;
        if (input.Id is Guid cid && await _db.TerceroContactos.FirstOrDefaultAsync(x => x.Id == cid && x.TerceroId == proveedorId, ct) is { } found)
        {
            c = found;
        }
        else
        {
            c = new TerceroContacto { TenantId = tenantId, TerceroId = proveedorId };
            _db.TerceroContactos.Add(c);
        }
        c.Nombre = nombre;
        c.Cargo = string.IsNullOrWhiteSpace(input.Cargo) ? null : input.Cargo!.Trim();
        c.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email!.Trim();
        c.Telefono = string.IsNullOrWhiteSpace(input.Telefono) ? null : input.Telefono!.Trim();
        await _db.SaveChangesAsync(ct);
        return new ProveedorContactoItemDto(c.Id, c.Nombre, c.Cargo, c.Email, c.Telefono);
    }

    public async Task EliminarContactoAsync(Guid contactoId, CancellationToken ct = default)
    {
        var c = await _db.TerceroContactos.FirstOrDefaultAsync(x => x.Id == contactoId, ct);
        if (c is null) { return; }
        _db.TerceroContactos.Remove(c);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<UltimoPrecioDto?> GetUltimoPrecioAsync(Guid? itemId, string descripcion, Guid proveedorId, Guid excluirRequerimientoId, CancellationToken ct = default)
    {
        if (proveedorId == Guid.Empty) { return null; }
        var q = _db.RequerimientoCompraHijos.AsNoTracking()
            .Where(h => h.ProveedorId == proveedorId && h.PrecioUnitario > 0m && h.RequerimientoId != excluirRequerimientoId);
        // Empareja por item cuando existe; si no, por la descripcion del padre.
        if (itemId is Guid iid)
        {
            q = q.Where(h => h.Requerimiento!.ItemId == iid);
        }
        else
        {
            var desc = (descripcion ?? string.Empty).Trim();
            if (desc.Length == 0) { return null; }
            q = q.Where(h => h.Requerimiento!.ItemId == null && h.Requerimiento!.Descripcion == desc);
        }
        // El mas reciente (Id es Guid v7 ordenable por tiempo, respaldado por CreatedAt).
        var hit = await q
            .OrderByDescending(h => h.CreatedAt)
            .Select(h => new { h.PrecioUnitario, h.FechaProgramadaCompra, h.CreatedAt })
            .FirstOrDefaultAsync(ct);
        return hit is null ? null : new UltimoPrecioDto(hit.PrecioUnitario, hit.FechaProgramadaCompra ?? hit.CreatedAt);
    }

    /// <summary>Memoria del ultimo ejercicio de compra: upsert de una regla Aprendida en la dimension MAS
    /// especifica que tenga el item (Referencia > Marca > Subgrupo > Grupo > Categoria).</summary>
    private async Task AprenderReglaAsync(Guid itemId, Guid proveedorId, CancellationToken ct)
    {
        if (_tenant.TenantId is not Guid tenantId) { return; }
        var item = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == itemId, ct);
        if (item is null) { return; }

        var orden = new (RequerimientoDimension Dim, Guid? Val)[]
        {
            (RequerimientoDimension.Referencia, item.Id),
            (RequerimientoDimension.Marca, item.BrandId),
            (RequerimientoDimension.Subgrupo, item.SubgroupId),
            (RequerimientoDimension.Grupo, item.GroupId),
            (RequerimientoDimension.Categoria, item.ItemTypeId),
        };
        var elegida = orden.FirstOrDefault(o => o.Val is not null);
        if (elegida.Val is not Guid dimVal) { return; }
        var valStr = dimVal.ToString();

        var existente = await _db.RequerimientoProveedorReglas
            .FirstOrDefaultAsync(x => x.Dimension == elegida.Dim && x.ValorDimension == valStr && x.ProveedorId == proveedorId, ct);
        if (existente is null)
        {
            _db.RequerimientoProveedorReglas.Add(new RequerimientoProveedorRegla
            {
                TenantId = tenantId,
                Dimension = elegida.Dim,
                ValorDimension = valStr,
                ProveedorId = proveedorId,
                Prioridad = 50, // aprendida: pisa por prioridad a reglas manuales mas altas (100 por defecto)
                Aprendida = true,
                Activo = true,
            });
        }
        else
        {
            existente.Aprendida = true;
            existente.Activo = true;
        }
    }

    public async Task<IReadOnlyList<ItemOpcionDto>> ListItemsAsync(CancellationToken ct = default)
        => await _db.Items.AsNoTracking().Where(i => i.IsActive)
            .OrderBy(i => i.Name)
            .Select(i => new ItemOpcionDto(i.Id, i.Name, i.Sku))
            .Take(1000)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<RequerimientoOpcionDto>> ListOrigenesActivosAsync(CancellationToken ct = default)
        => await _db.RequerimientoOrigenes.AsNoTracking().Where(o => o.Activo)
            .OrderBy(o => o.Nombre)
            .Select(o => new RequerimientoOpcionDto(o.Id, o.Nombre))
            .ToListAsync(ct);

    // =====================================================================================================
    // Ola 13: comparador de cotizaciones de proveedor (tarjetas + diferencias + evaluacion por IA)
    // =====================================================================================================

    /// <summary>Clave de agrupacion por producto, IGUAL que la de la grilla (ConsolKey): "i:{ItemId}" o
    /// "d:{descripcion en minusculas, recortada y con espacios colapsados}".</summary>
    // Delega en la fuente unica compartida (RequerimientoClave) para que la clave calce en todo el modulo.
    private static string ClaveProducto(Guid? itemId, string? descripcion)
        => RequerimientoClave.Of(itemId, descripcion);

    public async Task<IReadOnlyList<CotizacionDto>> ListCotizacionesAsync(Guid? itemId, string descripcion, decimal cantidad, CancellationToken ct = default)
    {
        var clave = ClaveProducto(itemId, descripcion);
        var rows = await _db.RequerimientoCotizaciones.AsNoTracking()
            .Where(c => c.ClaveProducto == clave).ToListAsync(ct);
        return await MapCotizacionesAsync(rows, itemId, descripcion, ct);
    }

    // ---- Ola 14: total por proveedor sobre la canasta (proyecto/origen) ----
    // Suma, por proveedor, precio*cantidad de los articulos de la canasta y expone cobertura + en cuantos gana.
    // La clave de producto se calcula en memoria (no es traducible a SQL), asi que se trae la proyeccion minima
    // de las necesidades (4 campos) y se agrupa en C#. Todo pasa por el filtro global de tenant.
    // Punto #3: scorecard de confiabilidad (delegado al config service, que lo guarda en TenantConfiguration).
    public Task<IReadOnlyDictionary<Guid, ProveedorScoreDto>> GetProveedorScoresAsync(CancellationToken ct = default)
        => _config.GetProveedorScoresAsync(ct);

    public Task<ProveedorScoreDto> RateProveedorAsync(ProveedorRatingInput input, CancellationToken ct = default)
        => _config.RateProveedorAsync(input, ct);

    public async Task<BasketResumenProveedorDto> ResumenProveedorCanastaAsync(
        IReadOnlyList<Guid> origenIds, CancellationToken ct = default)
    {
        var reqAll = await _db.RequerimientosCompra.AsNoTracking()
            .Select(r => new { r.OrigenId, r.ItemId, r.Descripcion, r.Cantidad })
            .ToListAsync(ct);

        // 1) Proyectos (origenes) elegibles para el filtro: los que tienen necesidades, con su # de articulos
        //    (claves distintas). Las necesidades sin origen no son una "tarea" filtrable (solo entran en "todas").
        var porOrigen = new Dictionary<Guid, HashSet<string>>();
        foreach (var r in reqAll)
        {
            if (r.OrigenId is not Guid oid) { continue; }
            if (!porOrigen.TryGetValue(oid, out var set)) { set = new(); porOrigen[oid] = set; }
            set.Add(ClaveProducto(r.ItemId, r.Descripcion));
        }
        var origenKeys = porOrigen.Keys.ToList();
        var origenNombres = await _db.RequerimientoOrigenes.AsNoTracking()
            .Where(o => origenKeys.Contains(o.Id))
            .ToDictionaryAsync(o => o.Id, o => o.Nombre, ct);
        var origenesOpc = porOrigen
            .Select(kv => new BasketOrigenOpcionDto(kv.Key,
                origenNombres.TryGetValue(kv.Key, out var n) ? n : "(origen)", kv.Value.Count))
            .OrderBy(o => o.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // 2) Canasta seleccionada: cantidad total por clave de producto (vacio = todas las tareas).
        var sel = origenIds is { Count: > 0 }
            ? reqAll.Where(r => r.OrigenId is Guid g && origenIds.Contains(g))
            : reqAll;
        var qtyPorClave = new Dictionary<string, decimal>();
        foreach (var r in sel)
        {
            var clave = ClaveProducto(r.ItemId, r.Descripcion);
            qtyPorClave[clave] = (qtyPorClave.TryGetValue(clave, out var q) ? q : 0m) + r.Cantidad;
        }
        var claves = qtyPorClave.Keys.ToList();
        if (claves.Count == 0)
        {
            return new BasketResumenProveedorDto(0, 0m, Array.Empty<BasketProveedorFilaDto>(), origenesOpc);
        }

        // 3) Cotizaciones de esos articulos (precio > 0). Si hubiera varias por (clave, proveedor), la mas barata.
        var cots = await _db.RequerimientoCotizaciones.AsNoTracking()
            .Where(c => claves.Contains(c.ClaveProducto) && c.PrecioUnitario > 0m)
            .Select(c => new { c.Id, c.ClaveProducto, c.ProveedorId, c.PrecioUnitario, c.IvaPct, c.DescuentoPct, c.DescuentoValor })
            .ToListAsync(ct);

        // Punto #4: flete por oferta, para plegar el landed cost al total por proveedor.
        var fletes = await _config.GetCotizacionFletesAsync(ct);

        var precio = new Dictionary<(string Clave, Guid Prov), decimal>();
        var ofertaMin = new Dictionary<(string Clave, Guid Prov), Guid>();  // id de la oferta mas barata (para su flete)
        // Ola A fiscal: oferta elegida (la mas barata por unidad) con sus datos de IVA/descuento, para totalizar con impuestos.
        var chosen = new Dictionary<(string Clave, Guid Prov), (decimal Precio, decimal? IvaPct, decimal? DescPct, decimal? DescVal)>();
        foreach (var c in cots)
        {
            var k = (c.ClaveProducto, c.ProveedorId);
            if (!precio.TryGetValue(k, out var p) || c.PrecioUnitario < p)
            {
                precio[k] = c.PrecioUnitario; ofertaMin[k] = c.Id;
                chosen[k] = (c.PrecioUnitario, c.IvaPct, c.DescuentoPct, c.DescuentoValor);
            }
        }
        // El mas barato por articulo (para "gana en" y la "mejor canasta posible").
        var minPorClave = new Dictionary<string, decimal>();
        foreach (var kv in precio)
        {
            if (!minPorClave.TryGetValue(kv.Key.Clave, out var m) || kv.Value < m) { minPorClave[kv.Key.Clave] = kv.Value; }
        }

        // Articulos que cotizaron dos o mas proveedores: solo en esos tiene sentido "ganar" o ser "mas barato".
        var conCompetencia = precio.Keys.GroupBy(k => k.Clave).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();

        // 4) Agregado por proveedor: cobertura, en cuantos gana, total de lo que cubre y suma del sobreprecio
        //    (cuanto por encima del mas barato esta en cada articulo comparado) para el % promedio.
        var acc = new Dictionary<Guid, (int Cubre, int Gana, decimal Total, decimal SumPrem, int Comparados)>();
        foreach (var kv in precio)
        {
            var (clave, prov) = kv.Key;
            var qty = qtyPorClave.TryGetValue(clave, out var q) ? q : 0m;
            var cur = acc.TryGetValue(prov, out var a) ? a : (Cubre: 0, Gana: 0, Total: 0m, SumPrem: 0m, Comparados: 0);
            cur.Cubre += 1;
            // Ola A fiscal: total de la linea con descuento + IVA + flete (misma formula que el comparador).
            var ch = chosen[kv.Key];
            decimal fMonto = 0m; bool fUnit = false;
            if (ofertaMin.TryGetValue(kv.Key, out var oid) && fletes.TryGetValue(oid, out var fs)) { fMonto = fs.Monto; fUnit = fs.PorUnidad; }
            cur.Total += ComprasFiscal.Calcular(ch.Precio, qty, ComprasFiscal.ResolverIva(ch.IvaPct, null),
                ch.DescPct, ch.DescVal, fMonto, fUnit).Total;
            if (conCompetencia.Contains(clave) && minPorClave.TryGetValue(clave, out var mn))
            {
                cur.Comparados += 1;
                if (kv.Value == mn) { cur.Gana += 1; }
                if (mn > 0m) { cur.SumPrem += (kv.Value - mn) / mn; }
            }
            acc[prov] = cur;
        }

        var provIds = acc.Keys.ToList();
        var provNom = await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);

        var n = claves.Count;
        var filas = ComparadorReglas.OrdenarCanasta(acc
            .Select(kv => new BasketProveedorFilaDto(
                kv.Key, provNom.TryGetValue(kv.Key, out var nm) ? nm : "(proveedor)",
                kv.Value.Cubre, kv.Value.Gana, kv.Value.Total, kv.Value.Cubre >= n,
                kv.Value.Comparados > 0 ? Math.Round(kv.Value.SumPrem / kv.Value.Comparados * 100m, 1) : 0m,
                kv.Value.Comparados)));

        // "Mejor canasta posible": por cada articulo, la oferta mas barata (por unidad) totalizada con su fiscal.
        decimal mejorCanasta = 0m;
        foreach (var clave in minPorClave.Keys)
        {
            var qty = qtyPorClave.TryGetValue(clave, out var q) ? q : 0m;
            var bestKey = chosen.Keys.Where(k => k.Clave == clave).OrderBy(k => chosen[k].Precio).FirstOrDefault();
            if (bestKey.Clave is null) { continue; }
            var ch = chosen[bestKey];
            decimal fMonto = 0m; bool fUnit = false;
            if (ofertaMin.TryGetValue(bestKey, out var oid) && fletes.TryGetValue(oid, out var fs)) { fMonto = fs.Monto; fUnit = fs.PorUnidad; }
            mejorCanasta += ComprasFiscal.Calcular(ch.Precio, qty, ComprasFiscal.ResolverIva(ch.IvaPct, null),
                ch.DescPct, ch.DescVal, fMonto, fUnit).Total;
        }
        return new BasketResumenProveedorDto(n, mejorCanasta, filas, origenesOpc);
    }

    private async Task<IReadOnlyList<CotizacionDto>> MapCotizacionesAsync(
        List<RequerimientoCotizacion> rows, Guid? itemId, string descripcion, CancellationToken ct)
    {
        if (rows.Count == 0) { return Array.Empty<CotizacionDto>(); }
        var provIds = rows.Select(r => r.ProveedorId).Distinct().ToList();
        var provs = await _db.Terceros.AsNoTracking().Where(t => provIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        // Vigencia (dias que sostiene la cotizacion): reglas + dimensiones del item + default por proveedor.
        var reglasVig = await _config.ListReglasAsync(ct);
        var provVig = await _config.GetProveedorVigenciaMapAsync(ct);
        var itemDims = itemId is Guid iid ? await ItemDimValuesAsync(iid, ct) : null;
        // Ola A fiscal: IVA del item (Inventario) como fallback cuando la oferta no lo trae snapshoteado.
        var itemIva = itemId is Guid iivId
            ? await _db.Items.AsNoTracking().Where(i => i.Id == iivId).Select(i => i.IvaRate).FirstOrDefaultAsync(ct)
            : null;
        // Punto #4: flete por oferta (landed cost), guardado aparte de la entidad.
        var fletes = await _config.GetCotizacionFletesAsync(ct);
        // Contacto (con quien se hablo) resuelto por lote desde el Directorio, para pintar nombre/tel/correo.
        var contIds = rows.Where(r => r.ProveedorContactoId is not null)
            .Select(r => r.ProveedorContactoId!.Value).Distinct().ToList();
        var conts = contIds.Count == 0
            ? new Dictionary<Guid, (string Nombre, string? Tel, string? Mail)>()
            : await _db.TerceroContactos.AsNoTracking().Where(c => contIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => (Nombre: c.Nombre, Tel: c.Telefono, Mail: c.Email), ct);
        var list = new List<CotizacionDto>();
        foreach (var c in rows)
        {
            // Variacion vs el ultimo precio del historico de ESE proveedor para el MISMO producto.
            var ult = await GetUltimoPrecioAsync(itemId, descripcion, c.ProveedorId, Guid.Empty, ct);
            decimal? varPct = (ult is { Precio: > 0m } && c.PrecioUnitario > 0m)
                ? Math.Round((c.PrecioUnitario - ult.Precio) / ult.Precio * 100m, 1)
                : null;
            string? cNom = null, cTel = null, cMail = null;
            if (c.ProveedorContactoId is Guid cid && conts.TryGetValue(cid, out var ci))
            {
                cNom = ci.Nombre; cTel = ci.Tel; cMail = ci.Mail;
            }
            var vigDias = ResolverVigenciaDias(reglasVig, provVig, itemDims, c.ProveedorId);
            var flete = fletes.TryGetValue(c.Id, out var fs) ? fs : null;
            list.Add(new CotizacionDto(
                c.Id, c.ProveedorId, provs.TryGetValue(c.ProveedorId, out var pn) ? pn : null,
                c.PrecioUnitario, c.TiempoEntrega, c.CaracteristicasDespacho, c.CondicionesPago,
                c.VigenciaHasta, c.Notas, c.Fuente, c.ProveedorContactoId, ult?.Precio, varPct,
                c.FechaCotizacion, cNom, cTel, cMail, vigDias,
                flete?.Monto ?? 0m, flete?.PorUnidad ?? false,
                ComprasFiscal.ResolverIva(c.IvaPct, itemIva), c.DescuentoPct, c.DescuentoValor));
        }
        // Mas barato primero (los de precio 0 = sin precio al final).
        return list
            .OrderBy(x => x.PrecioUnitario <= 0m ? decimal.MaxValue : x.PrecioUnitario)
            .ThenBy(x => x.ProveedorNombre)
            .ToList();
    }

    public async Task<IReadOnlyList<CotizacionDto>> GuardarCotizacionAsync(SaveCotizacionRequest req, decimal cantidad, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { throw new InvalidOperationException("Sin tenant."); }
        if (req.ProveedorId == Guid.Empty) { throw new InvalidOperationException("Elige un proveedor."); }
        var clave = ClaveProducto(req.ItemId, req.Descripcion);

        RequerimientoCotizacion entity;
        if (req.Id is Guid id)
        {
            var ex = await _db.RequerimientoCotizaciones.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (ex is null) { throw new InvalidOperationException("La oferta ya no existe."); }
            entity = ex;
        }
        else
        {
            // Upsert por (producto, proveedor): si ya hay oferta de ese proveedor, se edita (no se duplica).
            var ex = await _db.RequerimientoCotizaciones
                .FirstOrDefaultAsync(c => c.ClaveProducto == clave && c.ProveedorId == req.ProveedorId, ct);
            if (ex is not null) { entity = ex; }
            else
            {
                entity = new RequerimientoCotizacion { TenantId = tid, ClaveProducto = clave };
                _db.RequerimientoCotizaciones.Add(entity);
            }
        }
        // Ola A fiscal: IVA del item (Inventario) para snapshotear si el usuario no lo escribio.
        var itemIvaSave = req.ItemId is Guid iIva
            ? await _db.Items.AsNoTracking().Where(i => i.Id == iIva).Select(i => i.IvaRate).FirstOrDefaultAsync(ct)
            : null;

        entity.ClaveProducto = clave;
        entity.ItemId = req.ItemId;
        entity.ProveedorId = req.ProveedorId;
        entity.ProveedorContactoId = req.ProveedorContactoId;
        entity.PrecioUnitario = req.PrecioUnitario;
        // IVA snapshoteado (oferta > item > 19%). Descuento por % o valor (saneados; el valor gana al mostrar).
        entity.IvaPct = ComprasFiscal.ResolverIva(req.IvaPct, itemIvaSave);
        entity.DescuentoPct = req.DescuentoPct is > 0m ? Math.Min(req.DescuentoPct.Value, 100m) : null;
        entity.DescuentoValor = req.DescuentoValor is > 0m ? req.DescuentoValor.Value : null;
        entity.TiempoEntrega = (req.TiempoEntrega ?? "").Trim();
        entity.CaracteristicasDespacho = (req.CaracteristicasDespacho ?? "").Trim();
        entity.CondicionesPago = (req.CondicionesPago ?? "").Trim();
        entity.VigenciaHasta = req.VigenciaHasta;
        entity.Notas = string.IsNullOrWhiteSpace(req.Notas) ? null : req.Notas.Trim();
        // Fecha/hora en que se cotizo: la indicada; si no, conserva la previa; si es nueva, el momento de captura.
        entity.FechaCotizacion = req.FechaCotizacion ?? entity.FechaCotizacion ?? DateTimeOffset.UtcNow;
        // Procedencia: por defecto Manual (captura humana, aunque viniera sembrada el humano la pacto/ajusto);
        // la Ola C pasa Rfq cuando la oferta entra por la respuesta del proveedor al formulario de cotizacion.
        entity.Fuente = req.Fuente;
        await _db.SaveChangesAsync(ct);
        // Punto #4: flete (landed cost) guardado aparte, por id de cotizacion (sin migracion).
        await _config.SetCotizacionFleteAsync(entity.Id, req.FleteMonto, req.FleteEsPorUnidad, ct);
        return await ListCotizacionesAsync(req.ItemId, req.Descripcion, cantidad, ct);
    }

    public async Task<bool> EliminarCotizacionAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.RequerimientoCotizaciones.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return false; }
        _db.RequerimientoCotizaciones.Remove(c);
        await _db.SaveChangesAsync(ct);
        // Punto #4: limpia el flete asociado a la oferta eliminada.
        await _config.SetCotizacionFleteAsync(id, 0m, false, ct);
        return true;
    }

    public async Task<IReadOnlyList<CotizacionDto>> SembrarCotizacionesAsync(Guid? itemId, string descripcion, decimal cantidad, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { throw new InvalidOperationException("Sin tenant."); }
        var clave = ClaveProducto(itemId, descripcion);
        var yaProv = await _db.RequerimientoCotizaciones.AsNoTracking()
            .Where(c => c.ClaveProducto == clave).Select(c => c.ProveedorId).ToListAsync(ct);
        var yaSet = yaProv.ToHashSet();

        // Candidatos: proveedores de la matriz del item + proveedores con historico del producto.
        var candidatos = new HashSet<Guid>();
        if (itemId is Guid iid)
        {
            var item = await _db.Items.AsNoTracking().FirstOrDefaultAsync(i => i.Id == iid, ct);
            if (item is not null)
            {
                var dims = new (RequerimientoDimension Dim, Guid? Val)[]
                {
                    (RequerimientoDimension.Referencia, item.Id),
                    (RequerimientoDimension.Marca, item.BrandId),
                    (RequerimientoDimension.Subgrupo, item.SubgroupId),
                    (RequerimientoDimension.Grupo, item.GroupId),
                    (RequerimientoDimension.Categoria, item.ItemTypeId),
                };
                foreach (var (dim, val) in dims)
                {
                    if (val is not Guid v) { continue; }
                    var vs = v.ToString();
                    var provs = await _db.RequerimientoProveedorReglas.AsNoTracking()
                        .Where(r => r.Activo && r.Dimension == dim && r.ValorDimension == vs)
                        .Select(r => r.ProveedorId).ToListAsync(ct);
                    foreach (var p in provs) { candidatos.Add(p); }
                }
            }
        }
        // Historico: proveedores a los que ya se les compro este producto (con precio).
        var histQ = _db.RequerimientoCompraHijos.AsNoTracking()
            .Where(h => h.ProveedorId != null && h.PrecioUnitario > 0m);
        if (itemId is Guid hid) { histQ = histQ.Where(h => h.Requerimiento!.ItemId == hid); }
        else
        {
            var desc = (descripcion ?? "").Trim();
            histQ = histQ.Where(h => h.Requerimiento!.ItemId == null && h.Requerimiento!.Descripcion == desc);
        }
        foreach (var p in await histQ.Select(h => h.ProveedorId!.Value).Distinct().ToListAsync(ct)) { candidatos.Add(p); }

        var nuevos = 0;
        foreach (var provId in candidatos)
        {
            if (yaSet.Contains(provId)) { continue; }
            var ult = await GetUltimoPrecioAsync(itemId, descripcion, provId, Guid.Empty, ct);
            _db.RequerimientoCotizaciones.Add(new RequerimientoCotizacion
            {
                TenantId = tid,
                ClaveProducto = clave,
                ItemId = itemId,
                ProveedorId = provId,
                PrecioUnitario = ult?.Precio ?? 0m,
                TiempoEntrega = string.Empty,
                CaracteristicasDespacho = string.Empty,
                CondicionesPago = string.Empty,
                FechaCotizacion = DateTimeOffset.UtcNow,
                Fuente = ult is not null ? RequerimientoCotizacionFuente.Historico : RequerimientoCotizacionFuente.Matriz,
            });
            nuevos++;
        }
        if (nuevos > 0) { await _db.SaveChangesAsync(ct); }
        return await ListCotizacionesAsync(itemId, descripcion, cantidad, ct);
    }

    public async Task<EvaluacionCotizacionesDto> EvaluarCotizacionesAsync(Guid? itemId, string descripcion, decimal cantidad, CancellationToken ct = default)
    {
        var ofertas = await ListCotizacionesAsync(itemId, descripcion, cantidad, ct);
        if (ofertas.Count == 0)
        {
            return new EvaluacionCotizacionesDto(false, "No hay cotizaciones para evaluar.", null, string.Empty, Array.Empty<CotizacionRankItem>());
        }
        var agentId = await _config.GetAgenteCotizacionesAsync(ct);
        if (agentId is not Guid aid || aid == Guid.Empty)
        {
            return new EvaluacionCotizacionesDto(false, "Configura un agente evaluador en la Configuracion del modulo.", null, string.Empty, Array.Empty<CotizacionRankItem>());
        }

        var sb = new StringBuilder();
        sb.AppendLine($"Producto: {(string.IsNullOrWhiteSpace(descripcion) ? "(sin descripcion)" : descripcion)}. Cantidad a comprar: {cantidad}.");
        sb.AppendLine("Ofertas de proveedores (compara precio, tiempo de entrega, despacho, condiciones de pago, vigencia y variacion vs el ultimo precio historico):");
        foreach (var o in ofertas)
        {
            var total = o.PrecioUnitario * cantidad;
            sb.AppendLine($"- proveedor_id={o.ProveedorId}; proveedor=\"{o.ProveedorNombre}\"; precio_unitario={o.PrecioUnitario}; total={total}; entrega=\"{o.TiempoEntrega}\"; despacho=\"{o.CaracteristicasDespacho}\"; pago=\"{o.CondicionesPago}\"; vigencia={(o.VigenciaHasta?.ToString("yyyy-MM-dd") ?? "n/d")}; ultimo_precio={(o.UltimoPrecio?.ToString() ?? "n/d")}; variacion_pct={(o.VariacionPct?.ToString() ?? "n/d")}");
        }
        sb.AppendLine();
        sb.AppendLine("Evalua y elige la MEJOR opcion de compra considerando costo total, tiempo de entrega y condiciones. Responde UNICAMENTE un JSON valido, sin texto adicional ni markdown, con esta forma exacta:");
        sb.AppendLine("{\"ganador_proveedor_id\":\"<guid>\",\"resumen\":\"<por que gana, 1-2 frases>\",\"ranking\":[{\"proveedor_id\":\"<guid>\",\"posicion\":1,\"motivo\":\"<breve>\"}]}");

        const string sys = "Eres un analista de compras. Comparas cotizaciones de proveedores y eliges la mejor por costo total, tiempo de entrega y condiciones. Responde SIEMPRE y SOLO con el JSON pedido, sin explicaciones fuera del JSON.";

        AiChatResult res;
        try
        {
            res = await _ai.TestChatAsync(aid, new[] { new AiChatTurn("user", sb.ToString()) },
                systemPromptOverride: sys, actorUserId: _tenant.UserId, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            return new EvaluacionCotizacionesDto(false, "No se pudo invocar al agente: " + ex.Message, null, string.Empty, Array.Empty<CotizacionRankItem>());
        }
        if (!res.Ok || string.IsNullOrWhiteSpace(res.Text))
        {
            return new EvaluacionCotizacionesDto(false, res.Error ?? "El agente no devolvio respuesta.", null, string.Empty, Array.Empty<CotizacionRankItem>());
        }
        return ParseEvaluacion(res.Text!, ofertas);
    }

    private static EvaluacionCotizacionesDto ParseEvaluacion(string text, IReadOnlyList<CotizacionDto> ofertas)
    {
        var json = ExtractJson(text);
        if (json is null)
        {
            return new EvaluacionCotizacionesDto(false, "No se pudo interpretar la respuesta del agente.", null, text.Trim(), Array.Empty<CotizacionRankItem>());
        }
        var validos = ofertas.Select(o => o.ProveedorId).ToHashSet();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            Guid? ganador = null;
            if (root.TryGetProperty("ganador_proveedor_id", out var gEl)
                && Guid.TryParse(gEl.GetString(), out var g) && validos.Contains(g)) { ganador = g; }
            var resumen = root.TryGetProperty("resumen", out var rEl) ? (rEl.GetString() ?? string.Empty) : string.Empty;
            var ranking = new List<CotizacionRankItem>();
            if (root.TryGetProperty("ranking", out var rk) && rk.ValueKind == JsonValueKind.Array)
            {
                foreach (var it in rk.EnumerateArray())
                {
                    if (!it.TryGetProperty("proveedor_id", out var pEl)
                        || !Guid.TryParse(pEl.GetString(), out var pid) || !validos.Contains(pid)) { continue; }
                    var pos = it.TryGetProperty("posicion", out var posEl) && posEl.TryGetInt32(out var pv) ? pv : ranking.Count + 1;
                    var motivo = it.TryGetProperty("motivo", out var mEl) ? (mEl.GetString() ?? string.Empty) : string.Empty;
                    ranking.Add(new CotizacionRankItem(pid, pos, motivo));
                }
            }
            if (ganador is null && ranking.Count > 0) { ganador = ranking.OrderBy(x => x.Posicion).First().ProveedorId; }
            return new EvaluacionCotizacionesDto(true, null, ganador, resumen, ranking.OrderBy(x => x.Posicion).ToList());
        }
        catch
        {
            return new EvaluacionCotizacionesDto(false, "La respuesta del agente no es un JSON valido.", null, text.Trim(), Array.Empty<CotizacionRankItem>());
        }
    }

    /// <summary>Extrae el primer objeto JSON del texto, quitando fences de markdown si los hay.</summary>
    private static string? ExtractJson(string text)
    {
        var t = text.Trim();
        if (t.StartsWith("```", StringComparison.Ordinal))
        {
            var nl = t.IndexOf('\n');
            if (nl >= 0) { t = t[(nl + 1)..]; }
            var fe = t.LastIndexOf("```", StringComparison.Ordinal);
            if (fe >= 0) { t = t[..fe]; }
            t = t.Trim();
        }
        var start = t.IndexOf('{');
        var end = t.LastIndexOf('}');
        if (start < 0 || end <= start) { return null; }
        return t.Substring(start, end - start + 1);
    }
}
