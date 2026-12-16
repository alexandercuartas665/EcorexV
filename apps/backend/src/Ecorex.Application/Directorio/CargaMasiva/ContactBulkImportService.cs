using System.Globalization;
using System.Text;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Directorio.CargaMasiva;

/// <summary>Implementacion de <see cref="IContactBulkImportService"/>. Aislamiento por el filtro global de empresa.</summary>
public sealed class ContactBulkImportService(IApplicationDbContext db, IDirectorioModularDbContext modular, ITenantContext tenant,
    ContactBulkEvaluador evaluador, IDirectoryVariantService variante, ITerceroDefaultsService porDefecto, ISequenceService consecutivos,
    IContactBulkTicketProtector protector, TimeProvider reloj, INotifyLinkBuilder? enlaces = null, IAuditWriter? auditoria = null)
    : IContactBulkImportService
{
    public const int MaxMinutos = 120;
    internal const int Tanda = 100;
    private const int MaxIntentos = 5;
    private static readonly TimeSpan Apartado = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SinConfirmar = TimeSpan.FromDays(7);
    private static readonly TimeSpan ConDetalle = TimeSpan.FromDays(30);

    private static readonly ContactBulkAccion[] SeGuardan = [ContactBulkAccion.Crear, ContactBulkAccion.Actualizar];
    private static readonly ContactBulkEstado[] RecibenArchivo = [ContactBulkEstado.EsperandoArchivo, ContactBulkEstado.Revisada];

    // ============================== Preparar y subir ==============================

    public async Task<(ContactBulkEmitida? Emitida, string? Error)> PrepararAsync(ContactBulkPedido pedido, Guid platformUserId, CancellationToken ct = default)
    {
        if (tenant.TenantId is not Guid tenantId) { return (null, "No hay empresa activa."); }
        if (!pedido.Crear && !pedido.Actualizar) { return (null, "La carga debe crear, actualizar o las dos cosas."); }
        var defs = await evaluador.CamposAsync(await EsModularAsync(ct), ct);

        foreach (var (columna, destino) in pedido.Columnas ?? new Dictionary<string, string>())
        {
            if (ContactBulkCampos.Norma(destino) is "ignorar" or "") { continue; }
            if (ContactBulkCampos.Resolver(destino, defs) is { Campo: null } mal) { return (null, $"columnas: '{columna}' -> '{destino}': {mal.Motivo}."); }
        }
        var fijos = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (nombre, valor) in pedido.Fijos ?? new Dictionary<string, string>())
        {
            var (campo, motivo) = ContactBulkCampos.Resolver(nombre, defs);
            if (campo is null) { return (null, $"valores_fijos: '{nombre}': {motivo}."); }
            if (campo is ContactBulkCampos.Id or ContactBulkCampos.Nombre or ContactBulkCampos.Identificacion or ContactBulkCampos.TipoIdentificacion
                or ContactBulkCampos.Telefono or ContactBulkCampos.Email)
            {
                return (null, $"valores_fijos: '{campo}' identifica a cada contacto, no puede ser igual para todos.");
            }
            fijos[campo] = valor;
        }
        var cat = await evaluador.CatalogoAsync(defs, fijos.Keys.ToHashSet(StringComparer.Ordinal), ct);
        var prueba = ContactBulkValores.Validar(0, fijos, cat);
        if (prueba.Referencias.Count > 0) { return (null, "valores_fijos: un campo que apunta a otro contacto no se puede fijar."); }
        if (prueba.Errores.Count > 0) { return (null, "valores_fijos: " + string.Join("; ", prueba.Errores) + "."); }

        var carga = new ContactBulkImport
        {
            TenantId = tenantId,
            PlatformUserId = platformUserId,
            Reemplazar = pedido.Reemplazar,
            PermiteCrear = pedido.Crear,
            PermiteActualizar = pedido.Actualizar,
            ColumnasJson = pedido.Columnas is { Count: > 0 } ? JsonSerializer.Serialize(pedido.Columnas, ContactBulkJson.Opciones) : null,
            FijosJson = fijos.Count > 0 ? JsonSerializer.Serialize(fijos, ContactBulkJson.Opciones) : null
        };
        db.ContactBulkImports.Add(carga);
        await db.SaveChangesAsync(ct);

        var vence = reloj.GetUtcNow().AddMinutes(Math.Clamp(pedido.Minutos <= 0 ? 60 : pedido.Minutos, 5, MaxMinutos));
        var token = protector.Protect(new ContactBulkTicket(carga.Id, tenantId, platformUserId, vence));
        var campos = ContactBulkCampos.Base.Concat(defs.Where(ContactBulkCampos.Escribible)
            .Where(f => ContactBulkCampos.Resolver(ContactBulkCampos.ClaveDe(f), defs).Campo == ContactBulkCampos.ClaveDe(f))
            .OrderBy(f => f.FichaKey, StringComparer.Ordinal).ThenBy(f => f.SortOrder)
            .Select(f => $"{ContactBulkCampos.ClaveDe(f)} ({f.Label})")).ToList();
        return (new ContactBulkEmitida(carga.Id, Absoluta("/subir-contactos/" + token), Absoluta("/api/contactos/carga/" + token), vence, campos), null);
    }

    public (ContactBulkTicket? Ticket, string? Motivo) LeerEnlace(string? token, bool paraSubir)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048 || protector.Unprotect(token.Trim()) is not { } t) { return (null, "El enlace no es valido."); }
        return (paraSubir ? t.SubeHasta : t.LeeHasta) <= reloj.GetUtcNow() ? (null, "El enlace vencio. Pide uno nuevo.") : (t, null);
    }

    public async Task<(ContactBulkVista? Vista, string? Error)> SubirAsync(ContactBulkTicket ticket, Stream contenido, string? nombre, CancellationToken ct = default)
    {
        // Quien llama fija la empresa del enlace; si no coincide, no se usa (nunca cruza de empresa).
        if (tenant.TenantId != ticket.TenantId) { return (null, "El enlace no es valido."); }
        var bytes = await LeerAsync(contenido, ct);
        if (bytes is null) { return (null, $"El archivo supera {ContactBulkArchivo.TopeBytes / (1024 * 1024)} MB: parte la carga en varios archivos."); }

        // Con el archivo completo en la mano, la revision termina aunque quien subio pierda la conexion o se canse de esperar.
        ct = CancellationToken.None;
        var ahora = reloj.GetUtcNow();
        var tomada = await db.ContactBulkImports
            .Where(c => c.Id == ticket.CargaId && (RecibenArchivo.Contains(c.Estado) || (c.Estado == ContactBulkEstado.Revisando && c.ApartadaHasta < ahora)))
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.Estado, ContactBulkEstado.Revisando).SetProperty(c => c.ApartadaHasta, ahora + Apartado), ct);
        if (tomada == 0)
        {
            var actual = await db.ContactBulkImports.AsNoTracking().Where(c => c.Id == ticket.CargaId).Select(c => (ContactBulkEstado?)c.Estado).FirstOrDefaultAsync(ct);
            return (null, actual switch
            {
                null => "El enlace no es valido.",
                ContactBulkEstado.Revisando => "Ya se esta revisando un archivo de esta carga: espera un momento.",
                _ => "Esta carga ya se confirmo. Pide un enlace nuevo para otro archivo."
            });
        }

        string? error;
        try
        {
            (var tabla, error) = await ContactBulkArchivo.LeerAsync(bytes, ct);
            if (tabla is not null)
            {
                db.SoltarRastreo();
                var carga = await db.ContactBulkImports.FirstAsync(c => c.Id == ticket.CargaId, ct);
                error = await SimularAsync(carga, tabla, nombre, ct);
            }
        }
        catch
        {
            await DevolverAsync(ticket.CargaId);
            throw;
        }
        if (error is not null) { await DevolverAsync(ticket.CargaId); return (null, error); }
        db.SoltarRastreo();
        return (await VerAsync(ticket.CargaId, ct), null);
    }

    /// <summary>El archivo no sirvio: la carga vuelve a esperar uno, sin restos del anterior.</summary>
    private async Task DevolverAsync(Guid id)
    {
        db.SoltarRastreo();
        await db.ContactBulkImportRows.Where(r => r.CargaId == id).ExecuteDeleteAsync(CancellationToken.None);
        await db.ContactBulkImports.Where(c => c.Id == id).ExecuteUpdateAsync(u => u
            .SetProperty(c => c.Estado, ContactBulkEstado.EsperandoArchivo).SetProperty(c => c.ApartadaHasta, (DateTimeOffset?)null), CancellationToken.None);
    }

    private async Task<string?> SimularAsync(ContactBulkImport carga, ContactBulkTabla tabla, string? nombre, CancellationToken ct)
    {
        var defs = await evaluador.CamposAsync(await EsModularAsync(ct), ct);
        var cols = ContactBulkCampos.Repartir(tabla.Encabezados, ContactBulkJson.Mapa(carga.ColumnasJson), defs);
        if (!cols.Campos.Any(c => c is ContactBulkCampos.Id or ContactBulkCampos.Nombre or ContactBulkCampos.Identificacion or ContactBulkCampos.Telefono or ContactBulkCampos.Email))
        {
            return "No se reconocio ninguna columna que identifique al contacto (nombre, identificacion, telefono, email o id). Encabezados leidos: "
                + string.Join(", ", tabla.Encabezados.Take(12).Select(ContactBulkValores.Corto)) + ". Revisa la primera fila o indica 'columnas' al preparar la carga.";
        }
        var fijosCrudos = ContactBulkJson.Mapa(carga.FijosJson);
        var datos = new List<(int Fila, IReadOnlyDictionary<string, string> Datos)>(tabla.Filas.Count);
        var rotas = new List<ContactBulkFilaLeida>();
        foreach (var fila in tabla.Filas)
        {
            if (fila.Error is not null) { rotas.Add(fila); continue; }
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 0; i < cols.Campos.Count && i < fila.Celdas.Count; i++)
            {
                if (cols.Campos[i] is { } campo && fila.Celdas[i] is { } v) { d[campo] = v; }
            }
            if (d.Count == 0) { continue; }
            if (cols.DeEmpresas && !fijosCrudos.ContainsKey(ContactBulkCampos.Tipo)) { d.TryAdd(ContactBulkCampos.Tipo, "empresa"); }
            datos.Add((fila.Fila, d));
        }

        var usados = cols.Campos.Where(c => c is not null).Select(c => c!).Concat(fijosCrudos.Keys).ToHashSet(StringComparer.Ordinal);
        var cat = await evaluador.CatalogoAsync(defs, usados, ct);
        var res = await evaluador.EvaluarAsync(datos, ContactBulkValores.Validar(0, fijosCrudos, cat), cat, carga, new Dictionary<Guid, int>(), ct);

        var crudos = datos.ToDictionary(x => x.Fila, x => x.Datos);
        var filas = new List<ContactBulkImportRow>(tabla.Filas.Count);
        foreach (var r in res)
        {
            var d = crudos[r.Fila.Fila];
            var fila = new ContactBulkImportRow
            {
                TenantId = carga.TenantId,
                CargaId = carga.Id,
                Fila = r.Fila.Fila,
                DatosJson = JsonSerializer.Serialize(d, ContactBulkJson.Opciones),
                Nombre = d.TryGetValue(ContactBulkCampos.Nombre, out var n) ? Recortar(n, 200) : null
            };
            Anotar(fila, r);
            filas.Add(fila);
        }
        filas.AddRange(rotas.Select(r => new ContactBulkImportRow
        {
            TenantId = carga.TenantId,
            CargaId = carga.Id,
            Fila = r.Fila,
            Accion = ContactBulkAccion.Error,
            Mensaje = r.Error
        }));

        var resumen = new ContactBulkResumen { Ignoradas = [.. cols.Ignoradas.Take(60)] };
        for (var i = 0; i < cols.Campos.Count; i++) { if (cols.Campos[i] is { } c) { resumen.Columnas[c] = tabla.Encabezados[i]; } }
        resumen.Filas = filas.GroupBy(f => f.Accion).OrderBy(g => g.Key).ToDictionary(g => g.Key.ToString(), g => g.Count());
        resumen.ConAviso = filas.Count(f => f.Aviso is not null);
        resumen.Conservados = res.Sum(r => r.Conservados);
        resumen.NuevasEmpresas = res.Count(r => r.Accion == ContactBulkAccion.Crear && r.Tipo == TerceroTipo.Empresa);
        resumen.NuevasPersonas = res.Count(r => r.Accion == ContactBulkAccion.Crear && r.Tipo == TerceroTipo.Persona);
        resumen.MotoresEncendidos = await db.ContactWorkflows.AsNoTracking().Where(w => w.Activo && w.Steps.Any() && w.TerceroFiltro != null)
            .Select(w => w.TerceroFiltro!.Nombre).Take(20).ToListAsync(ct);

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        await db.ContactBulkImportRows.Where(r => r.CargaId == carga.Id).ExecuteDeleteAsync(ct);
        carga.Estado = ContactBulkEstado.Revisada;
        carga.ApartadaHasta = null;
        carga.Archivo = string.IsNullOrWhiteSpace(nombre) ? null : Recortar(Path.GetFileName(nombre.Trim()), 260);
        carga.Total = filas.Count;
        carga.Procesadas = 0;
        carga.Detalle = null;
        // Siempre avanza: de esta hora sale la huella, y dos simulaciones de la misma carga no pueden compartirla.
        var subida = reloj.GetUtcNow();
        carga.SubidaAt = carga.SubidaAt is { } previa && subida <= previa ? previa.AddMilliseconds(1) : subida;
        carga.ResumenJson = JsonSerializer.Serialize(resumen, ContactBulkJson.Opciones);
        await db.SaveChangesAsync(ct);
        db.SoltarRastreo();
        foreach (var tanda in filas.Chunk(1000))
        {
            db.ContactBulkImportRows.AddRange(tanda);
            await db.SaveChangesAsync(ct);
            db.SoltarRastreo();
        }
        if (tx is not null) { await tx.CommitAsync(ct); }
        return null;
    }

    /// <summary>Pasa la decision a la fila guardada.</summary>
    private static void Anotar(ContactBulkImportRow fila, ContactBulkResultado r)
    {
        fila.Accion = r.Accion;
        fila.TerceroId = r.TerceroId;
        fila.Mensaje = r.Mensaje is null ? null : Recortar(r.Mensaje, 1000);
        fila.Aviso = r.Fila.Avisos.Count == 0 ? null : Recortar(string.Join("; ", r.Fila.Avisos), 1000);
        var cambia = r.Accion == ContactBulkAccion.Actualizar;
        fila.AntesJson = cambia ? JsonSerializer.Serialize(r.Antes, ContactBulkJson.Opciones) : null;
        fila.DespuesJson = cambia ? JsonSerializer.Serialize(r.Despues, ContactBulkJson.Opciones) : null;
    }

    // ============================== Consultar ==============================

    public async Task<ContactBulkVista?> VerAsync(Guid id, CancellationToken ct = default)
        => await db.ContactBulkImports.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) is { } c ? Vista(c) : null;

    public async Task<IReadOnlyList<ContactBulkVista>> UltimasAsync(int cuantas, CancellationToken ct = default)
        => (await db.ContactBulkImports.AsNoTracking().OrderByDescending(c => c.CreatedAt).Take(Math.Clamp(cuantas, 1, 50)).ToListAsync(ct)).Select(Vista).ToList();

    private static ContactBulkVista Vista(ContactBulkImport c)
        => new(c.Id, c.Estado, c.Reemplazar, c.PermiteCrear, c.PermiteActualizar, c.Archivo, c.Total, Math.Min(c.Procesadas, c.Total), Resumen(c), c.Detalle,
            c.CreatedAt, c.TerminadaAt, SePuedeDeshacer(c), Huella(c));

    /// <summary>Sale de la hora de subida leida de la base (en microsegundos, la precision de PostgreSQL).</summary>
    private static string? Huella(ContactBulkImport c)
        => c.Estado == ContactBulkEstado.Revisada && c.SubidaAt is { } s ? (s.UtcTicks / 10).ToString("x", CultureInfo.InvariantCulture) : null;

    private static bool SePuedeDeshacer(ContactBulkImport c)
        => !c.SinDetalle && (c.Estado == ContactBulkEstado.Terminada || c.Estado == ContactBulkEstado.Fallida);

    private static ContactBulkResumen Resumen(ContactBulkImport c)
    {
        try { return c.ResumenJson is null ? new() : JsonSerializer.Deserialize<ContactBulkResumen>(c.ResumenJson) ?? new(); }
        catch (JsonException) { return new(); }
    }

    public async Task<(int Total, IReadOnlyList<ContactBulkFilaVista> Filas)> FilasAsync(Guid id, IReadOnlyCollection<ContactBulkAccion>? acciones,
        bool conAviso, int desde, int cuantas, CancellationToken ct = default)
    {
        var q = db.ContactBulkImportRows.AsNoTracking().Where(r => r.CargaId == id);
        if (acciones is { Count: > 0 })
        {
            var lista = acciones.ToList();
            q = q.Where(r => lista.Contains(r.Accion));
        }
        if (conAviso) { q = q.Where(r => r.Aviso != null); }
        var total = await q.CountAsync(ct);
        var filas = await q.OrderBy(r => r.Fila).Skip(Math.Max(0, desde)).Take(Math.Clamp(cuantas, 1, 200)).ToListAsync(ct);
        return (total, filas.Select(r => new ContactBulkFilaVista(r.Fila, r.Accion, r.Nombre, r.TerceroId, r.Mensaje, r.Aviso,
            ConNulos(r.AntesJson), ConNulos(r.DespuesJson))).ToList());
    }

    private static Dictionary<string, string?> ConNulos(string? json)
    {
        if (json is null) { return new(StringComparer.Ordinal); }
        try { return JsonSerializer.Deserialize<Dictionary<string, string?>>(json) ?? new(StringComparer.Ordinal); }
        catch (JsonException) { return new(StringComparer.Ordinal); }
    }

    public async Task<byte[]?> ReporteAsync(Guid id, CancellationToken ct = default)
    {
        if (await db.ContactBulkImports.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } carga) { return null; }
        var columnas = Resumen(carga).Columnas.Keys.ToList();
        var malas = new[] { ContactBulkAccion.Error, ContactBulkAccion.Revisar, ContactBulkAccion.Repetida, ContactBulkAccion.Omitida };
        var sb = new StringBuilder();
        sb.AppendJoin(';', new[] { "fila", "resultado", "motivo" }.Concat(columnas).Select(Celda)).Append("\r\n");
        var filas = db.ContactBulkImportRows.AsNoTracking().Where(r => r.CargaId == id && malas.Contains(r.Accion)).OrderBy(r => r.Fila);
        await foreach (var r in filas.AsAsyncEnumerable().WithCancellation(ct))
        {
            var d = ContactBulkJson.Mapa(r.DatosJson);
            sb.AppendJoin(';', new[] { r.Fila.ToString(CultureInfo.InvariantCulture), r.Accion.ToString(), r.Mensaje }
                .Concat(columnas.Select(c => d.GetValueOrDefault(c))).Select(Celda)).Append("\r\n");
        }
        // Con BOM, para que Excel lo abra bien con tildes.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    /// <summary>Un texto que Excel ejecutaria como formula sale con apostrofo: el archivo trae datos de terceros.</summary>
    private static string Celda(string? s)
    {
        var t = s ?? string.Empty;
        if (t.Length > 1 && t[0] is '=' or '+' or '-' or '@' && t.Skip(1).Any(c => !char.IsAsciiDigit(c) && c is not ('.' or ',' or ' '))) { t = "'" + t; }
        return t.AsSpan().IndexOfAny(";\"\r\n") < 0 ? t : "\"" + t.Replace("\"", "\"\"") + "\"";
    }

    public string? EnlaceReporte(Guid id, Guid platformUserId)
        => tenant.TenantId is Guid t
            ? Absoluta("/api/contactos/carga/" + protector.Protect(new ContactBulkTicket(id, t, platformUserId, reloj.GetUtcNow())) + "/errores.csv")
            : null;

    // ============================== Confirmar y deshacer ==============================

    public async Task<string?> ConfirmarAsync(Guid id, string huella, CancellationToken ct = default)
    {
        if (await db.ContactBulkImports.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } c) { return "No existe esa carga."; }
        if (c.Estado != ContactBulkEstado.Revisada)
        {
            return c.Estado switch
            {
                ContactBulkEstado.EsperandoArchivo => "Todavia no se ha subido el archivo.",
                ContactBulkEstado.Revisando => "El archivo se esta revisando: espera un momento.",
                ContactBulkEstado.Guardando => "La carga ya se esta guardando.",
                _ => "La carga ya no se puede confirmar."
            };
        }
        if (!string.Equals(Huella(c), huella?.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return "Esa huella no es la de la simulacion actual: subieron otro archivo despues. Consulta otra vez la carga, muestra la nueva simulacion y pide de nuevo la aprobacion.";
        }
        if (!await db.ContactBulkImportRows.AnyAsync(r => r.CargaId == id && SeGuardan.Contains(r.Accion), ct))
        {
            return "No hay nada que guardar: ninguna fila crea ni cambia contactos.";
        }
        return await EncolarAsync(id, [ContactBulkEstado.Revisada], ContactBulkEstado.Guardando, ct, c.SubidaAt);
    }

    public async Task<string?> DeshacerAsync(Guid id, CancellationToken ct = default)
    {
        if (await db.ContactBulkImports.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) is not { } c) { return "No existe esa carga."; }
        if (!SePuedeDeshacer(c))
        {
            return c.Estado == ContactBulkEstado.Deshecha ? "Esa carga ya se deshizo."
                : c.SinDetalle ? "Paso mas de un mes: ya no se puede deshacer."
                : "Solo se deshace una carga que ya termino de guardarse.";
        }
        return await EncolarAsync(id, [ContactBulkEstado.Terminada, ContactBulkEstado.Fallida], ContactBulkEstado.Deshaciendo, ct);
    }

    /// <summary>De una en una por empresa: dos a la vez podrian crear el mismo contacto dos veces.</summary>
    /// <param name="subida">Si viene, solo encola ese archivo: otro que entre justo en medio no se cuela.</param>
    private async Task<string?> EncolarAsync(Guid id, ContactBulkEstado[] desde, ContactBulkEstado a, CancellationToken ct, DateTimeOffset? subida = null)
    {
        if (await db.ContactBulkImports.AnyAsync(c => c.Id != id && (c.Estado == ContactBulkEstado.Guardando || c.Estado == ContactBulkEstado.Deshaciendo), ct))
        {
            return "Hay otra carga trabajando en esta empresa: espera a que termine.";
        }
        var ahora = reloj.GetUtcNow();
        var n = await db.ContactBulkImports.Where(c => c.Id == id && desde.Contains(c.Estado) && (subida == null || c.SubidaAt == subida)).ExecuteUpdateAsync(u => u
            .SetProperty(c => c.Estado, a).SetProperty(c => c.ConfirmadaAt, ahora)
            .SetProperty(c => c.Procesadas, 0).SetProperty(c => c.Intentos, 0)
            .SetProperty(c => c.Detalle, (string?)null).SetProperty(c => c.ApartadaHasta, (DateTimeOffset?)null), ct);
        return n == 1 ? null : "La carga cambio mientras tanto: consulta su estado.";
    }

    // ============================== Trabajo en segundo plano ==============================

    public async Task<IReadOnlyList<(Guid TenantId, Guid CargaId, Guid UserId)>> PendientesAsync(CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        return (await db.ContactBulkImports.IgnoreQueryFilters().AsNoTracking()
                .Where(c => (c.Estado == ContactBulkEstado.Guardando || c.Estado == ContactBulkEstado.Deshaciendo) && (c.ApartadaHasta == null || c.ApartadaHasta < ahora))
                .OrderBy(c => c.CreatedAt).Select(c => new { c.TenantId, c.Id, c.PlatformUserId }).Take(20).ToListAsync(ct))
            .Select(c => (c.TenantId, c.Id, c.PlatformUserId)).ToList();
    }

    public async Task ProcesarAsync(Guid id, CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var mia = await db.ContactBulkImports
            .Where(c => c.Id == id && (c.Estado == ContactBulkEstado.Guardando || c.Estado == ContactBulkEstado.Deshaciendo) && (c.ApartadaHasta == null || c.ApartadaHasta < ahora))
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.ApartadaHasta, ahora + Apartado).SetProperty(c => c.Intentos, c => c.Intentos + 1), ct);
        if (mia == 0) { return; }
        var carga = await db.ContactBulkImports.AsNoTracking().FirstAsync(c => c.Id == id, ct);
        try
        {
            if (carga.Estado == ContactBulkEstado.Guardando) { await GuardarAsync(carga, ct); }
            else { await DeshacerFilasAsync(carga, ct); }
        }
        catch (OperationCanceledException)
        {
            // Se apaga el servidor: se suelta para que se retome apenas arranque.
            db.SoltarRastreo();
            await db.ContactBulkImports.Where(c => c.Id == id).ExecuteUpdateAsync(u => u.SetProperty(c => c.ApartadaHasta, (DateTimeOffset?)null), CancellationToken.None);
            throw;
        }
        catch (Exception)
        {
            db.SoltarRastreo();
            if (carga.Intentos >= MaxIntentos)
            {
                await TerminarAsync(carga, ContactBulkEstado.Fallida, "Fallo varias veces seguidas. Lo que alcanzo a guardarse quedo guardado y se puede deshacer.", CancellationToken.None);
            }
            // Si no, se reintenta cuando venza el apartado: sigue en lo que falta.
            throw;
        }
    }

    private async Task GuardarAsync(ContactBulkImport carga, CancellationToken ct)
    {
        var esModular = await EsModularAsync(ct);
        var defs = await evaluador.CamposAsync(esModular, ct);
        var fijosCrudos = ContactBulkJson.Mapa(carga.FijosJson);
        var usados = Resumen(carga).Columnas.Keys.Concat(fijosCrudos.Keys).ToHashSet(StringComparer.Ordinal);
        var cat = await evaluador.CatalogoAsync(defs, usados, ct);
        var fijos = ContactBulkValores.Validar(0, fijosCrudos, cat);
        var motor = esModular ? DirectoryEngine.Modular : DirectoryEngine.Clasico;
        var alta = new Alta(carga.TenantId, motor, await porDefecto.GetAsync(motor, ct), esModular ? await FechaLocalAsync(carga.TenantId, ct) : null,
            esModular ? await UsuarioAsync(carga.PlatformUserId, ct) : null);
        if (esModular) { await consecutivos.EnsureSequenceAsync(DirectorioModularFichaService.SequenceCode, ct); }

        // Primero las empresas; despues se vuelve a mirar el Directorio y las personas ya encuentran la suya.
        foreach (var soloEmpresas in new[] { true, false })
        {
            var pendientes = await db.ContactBulkImportRows.AsNoTracking()
                .Where(r => r.CargaId == carga.Id && !r.Aplicada && SeGuardan.Contains(r.Accion))
                .OrderBy(r => r.Fila).Select(r => new { r.Id, r.Fila, r.DatosJson }).ToListAsync(ct);
            if (pendientes.Count == 0) { break; }
            var tomados = (await db.ContactBulkImportRows.AsNoTracking().Where(r => r.CargaId == carga.Id && r.Aplicada && r.TerceroId != null)
                .Select(r => new { r.TerceroId, r.Fila }).ToListAsync(ct)).GroupBy(r => r.TerceroId!.Value).ToDictionary(g => g.Key, g => g.Min(x => x.Fila));
            var res = await evaluador.EvaluarAsync(
                pendientes.Select(p => (p.Fila, (IReadOnlyDictionary<string, string>)ContactBulkJson.Mapa(p.DatosJson))).ToList(), fijos, cat, carga, tomados, ct);
            var idDe = pendientes.ToDictionary(p => p.Fila, p => p.Id);
            var turno = res.Where(r => !soloEmpresas || (SeGuardan.Contains(r.Accion) && r.Tipo == TerceroTipo.Empresa)).ToList();
            foreach (var tanda in turno.Chunk(Tanda))
            {
                try { await GuardarTandaAsync(tanda, idDe, fijos, carga, alta, ct); }
                catch (DbUpdateException)
                {
                    // Una fila dana la tanda entera: se repite de una en una y solo esa queda con error.
                    foreach (var r in tanda) { await GuardarSolaAsync(r, idDe, fijos, carga, alta, ct); }
                }
                await AvanzarAsync(carga.Id, tanda.Length, ct);
            }
        }
        await TerminarAsync(carga, ContactBulkEstado.Terminada, null, ct);
    }

    private async Task GuardarSolaAsync(ContactBulkResultado r, IReadOnlyDictionary<int, Guid> idDe, ContactBulkFila fijos, ContactBulkImport carga, Alta alta, CancellationToken ct)
    {
        db.SoltarRastreo();
        try { await GuardarTandaAsync([r], idDe, fijos, carga, alta, ct); }
        catch (DbUpdateException)
        {
            db.SoltarRastreo();
            var filaId = idDe[r.Fila.Fila];
            await db.ContactBulkImportRows.Where(x => x.Id == filaId).ExecuteUpdateAsync(u => u
                .SetProperty(x => x.Accion, ContactBulkAccion.Error).SetProperty(x => x.TerceroId, (Guid?)null)
                .SetProperty(x => x.Mensaje, "la base de datos no acepto el contacto"), ct);
        }
    }

    private sealed record Alta(Guid TenantId, DirectoryEngine Motor, IReadOnlyList<TerceroDefaultValue> PorDefecto, string? Fecha, string? Usuario);

    private async Task GuardarTandaAsync(IReadOnlyList<ContactBulkResultado> tanda, IReadOnlyDictionary<int, Guid> idDe, ContactBulkFila fijos,
        ContactBulkImport carga, Alta alta, CancellationToken ct)
    {
        // Los consecutivos se piden antes de poner nada por guardar: usan el mismo contexto.
        var codigos = new Queue<string>();
        if (alta.Motor == DirectoryEngine.Modular)
        {
            for (var i = tanda.Count(r => r.Accion == ContactBulkAccion.Crear); i > 0; i--)
            {
                codigos.Enqueue(await consecutivos.NextAsync(DirectorioModularFichaService.SequenceCode, DirectorioModularFichaService.SequencePrefix,
                    DirectorioModularFichaService.SequencePadding, ct));
            }
        }
        var filaIds = tanda.Select(r => idDe[r.Fila.Fila]).ToList();
        var filas = await db.ContactBulkImportRows.Where(r => filaIds.Contains(r.Id)).ToDictionaryAsync(r => r.Fila, ct);
        var ids = tanda.Where(r => r.Accion == ContactBulkAccion.Actualizar).Select(r => r.TerceroId!.Value).ToList();
        var ts = ids.Count == 0 ? [] : await db.Terceros.Where(t => ids.Contains(t.Id)).ToDictionaryAsync(t => t.Id, ct);
        var vinculos = ids.Count == 0 ? [] : await evaluador.VinculosAsync(ids, ct);

        foreach (var r in tanda)
        {
            var fila = filas[r.Fila.Fila];
            if (r.Accion == ContactBulkAccion.Crear)
            {
                var t = Nuevo(r, fijos, alta, codigos);
                db.Terceros.Add(t);
                r.TerceroId = t.Id;
            }
            else if (r.Accion == ContactBulkAccion.Actualizar)
            {
                if (!ts.TryGetValue(r.TerceroId!.Value, out var t)) { ContactBulkEvaluador.Cerrar(r, ContactBulkAccion.Error, "el contacto ya no existe"); }
                else if (ContactBulkEvaluador.Aplicar(t, r, fijos, carga.Reemplazar, vinculos) is { } empresaId)
                {
                    var v = new TerceroVinculo { TenantId = carga.TenantId, PersonaId = t.Id, OrganizacionId = empresaId, Cargo = r.Fila.Valores.GetValueOrDefault(ContactBulkCampos.Cargo) };
                    modular.TerceroVinculos.Add(v);
                    r.Despues = new Dictionary<string, string?>(r.Despues, StringComparer.Ordinal) { [ContactBulkEvaluador.Vinculo] = v.Id.ToString() };
                }
            }
            Anotar(fila, r);
            fila.Aplicada = SeGuardan.Contains(r.Accion);
        }
        // Un solo guardado = una sola transaccion: los contactos y la marca de "aplicada" entran juntos o no entran.
        await db.SaveChangesAsync(ct);
        db.SoltarRastreo();
    }

    private static Tercero Nuevo(ContactBulkResultado r, ContactBulkFila fijos, Alta alta, Queue<string> codigos)
    {
        var t = new Tercero
        {
            TenantId = alta.TenantId,
            Nombre = string.Empty,
            Tipo = r.Tipo,
            DirectoryEngine = alta.Motor,
            IdTipo = r.Tipo == TerceroTipo.Empresa ? TerceroIdTipo.Nit : TerceroIdTipo.Identificacion
        };
        var valores = new Dictionary<string, string>(fijos.Valores, StringComparer.Ordinal);
        foreach (var (k, v) in r.Fila.Valores) { valores[k] = v; }
        var ed = new ContactBulkEditor(t);
        ed.Aplicar(valores, reemplazar: true);
        if (alta.Motor == DirectoryEngine.Modular)
        {
            var publica = DirectorioModularDefaults.SeccionKey("publica");
            ed.Cambiar(publica + ".codigo", codigos.Dequeue());
            ed.Cambiar(publica + ".fecha_creacion", alta.Fecha);
            ed.Cambiar(publica + ".usuario_creador", alta.Usuario);
        }
        ed.Guardar();
        t.FichasJson = TerceroFieldDefaults.Stamp(t.FichasJson, alta.PorDefecto);
        t.EmpresaId = r.Tipo == TerceroTipo.Persona ? r.EmpresaId : null;
        // Igual que el alta normal: en el Modular, lo que no cuelga de una empresa entra a la categoria base.
        if (alta.Motor == DirectoryEngine.Modular && t.EmpresaId is null) { t.Categorias.Add(new TerceroCategoria { TenantId = alta.TenantId, CategoriaKey = "publico" }); }
        return t;
    }

    private async Task DeshacerFilasAsync(ContactBulkImport carga, CancellationToken ct)
    {
        // Las empresas van al final: solo entonces se sabe si les quedo gente (alguien que se conserva o que vincularon despues).
        var empresas = false;
        while (true)
        {
            var filas = await db.ContactBulkImportRows
                .Where(r => r.CargaId == carga.Id && r.Aplicada && (empresas || !db.Terceros.Any(t => t.Id == r.TerceroId && t.Tipo == TerceroTipo.Empresa)))
                .OrderByDescending(r => r.Fila).Take(Tanda).ToListAsync(ct);
            if (filas.Count == 0)
            {
                if (empresas) { break; }
                empresas = true;
                continue;
            }
            var ids = filas.Select(f => f.TerceroId!.Value).ToList();
            var ts = await db.Terceros.Where(t => ids.Contains(t.Id)).ToDictionaryAsync(t => t.Id, ct);
            var enUso = (await db.TaskItems.AsNoTracking().Where(x => x.TerceroId != null && ids.Contains(x.TerceroId.Value)).Select(x => x.TerceroId!.Value).ToListAsync(ct))
                .Concat(await db.Oportunidades.AsNoTracking().Where(x => ids.Contains(x.TerceroId)).Select(x => x.TerceroId).ToListAsync(ct)).ToHashSet();
            var conGente = !empresas ? [] : (await db.Terceros.AsNoTracking()
                    .Where(x => x.Estado != TerceroEstado.Inactivo && x.EmpresaId != null && ids.Contains(x.EmpresaId.Value)).Select(x => x.EmpresaId!.Value).ToListAsync(ct))
                .Concat(await modular.TerceroVinculos.AsNoTracking()
                    .Where(v => ids.Contains(v.OrganizacionId) && db.Terceros.Any(p => p.Id == v.PersonaId && p.Estado != TerceroEstado.Inactivo))
                    .Select(v => v.OrganizacionId).ToListAsync(ct)).ToHashSet();
            foreach (var fila in filas)
            {
                fila.Aplicada = false;
                if (!ts.TryGetValue(fila.TerceroId!.Value, out var t)) { fila.Mensaje = "no se deshizo: el contacto ya no existe"; continue; }
                if (fila.Accion == ContactBulkAccion.Crear)
                {
                    if (enUso.Contains(t.Id)) { fila.Mensaje = "se conserva: ya tiene tareas u oportunidades"; continue; }
                    if (conGente.Contains(t.Id)) { fila.Mensaje = "se conserva: tiene contactos activos"; continue; }
                    if (t.UpdatedAt is not null) { fila.Mensaje = "se conserva: lo cambiaron despues de la carga"; continue; }
                    t.Estado = TerceroEstado.Inactivo; // baja logica, como en la pantalla
                    fila.Deshecha = true;
                    continue;
                }
                var despues = ConNulos(fila.DespuesJson);
                if (despues.Remove(ContactBulkEvaluador.Vinculo, out var vinculo) && Guid.TryParse(vinculo, out var vid)
                    && await modular.TerceroVinculos.FirstOrDefaultAsync(v => v.Id == vid, ct) is { } v0)
                {
                    modular.TerceroVinculos.Remove(v0);
                }
                var (_, quedan) = new ContactBulkEditor(t).Deshacer(ConNulos(fila.AntesJson), despues);
                fila.Deshecha = true;
                if (quedan > 0) { fila.Mensaje = $"{quedan} dato(s) se conservan: los cambiaron despues de la carga"; }
            }
            await db.SaveChangesAsync(ct);
            db.SoltarRastreo();
            await AvanzarAsync(carga.Id, filas.Count, ct);
        }
        await TerminarAsync(carga, ContactBulkEstado.Deshecha, null, ct);
    }

    private async Task AvanzarAsync(Guid id, int cuantas, CancellationToken ct)
    {
        var hasta = reloj.GetUtcNow() + Apartado;
        await db.ContactBulkImports.Where(c => c.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(c => c.Procesadas, c => c.Procesadas + cuantas).SetProperty(c => c.ApartadaHasta, hasta), ct);
    }

    private async Task TerminarAsync(ContactBulkImport carga, ContactBulkEstado estado, string? detalle, CancellationToken ct)
    {
        var deshaciendo = carga.Estado == ContactBulkEstado.Deshaciendo;
        var filas = db.ContactBulkImportRows.AsNoTracking().Where(r => r.CargaId == carga.Id);
        var c = await db.ContactBulkImports.FirstAsync(x => x.Id == carga.Id, ct);
        var resumen = Resumen(c);
        Dictionary<string, int> cuentas;
        if (deshaciendo)
        {
            var d = await filas.Where(r => SeGuardan.Contains(r.Accion)).GroupBy(r => new { r.Accion, r.Deshecha })
                .Select(g => new { g.Key.Accion, g.Key.Deshecha, N = g.Count() }).ToListAsync(ct);
            cuentas = resumen.Deshecho = new Dictionary<string, int>
            {
                ["creados_dados_de_baja"] = d.Where(x => x.Deshecha && x.Accion == ContactBulkAccion.Crear).Sum(x => x.N),
                ["actualizados_devueltos"] = d.Where(x => x.Deshecha && x.Accion == ContactBulkAccion.Actualizar).Sum(x => x.N),
                ["se_conservan"] = d.Where(x => !x.Deshecha).Sum(x => x.N)
            };
        }
        else
        {
            cuentas = resumen.Guardado = (await filas.GroupBy(r => new { r.Accion, r.Aplicada }).Select(g => new { g.Key.Accion, g.Key.Aplicada, N = g.Count() }).ToListAsync(ct))
                .GroupBy(x => SeGuardan.Contains(x.Accion) && !x.Aplicada ? "SinGuardar" : x.Accion.ToString()).ToDictionary(g => g.Key, g => g.Sum(x => x.N));
        }
        c.Estado = estado;
        c.Detalle = detalle;
        c.ApartadaHasta = null;
        c.TerminadaAt = reloj.GetUtcNow();
        c.ResumenJson = JsonSerializer.Serialize(resumen, ContactBulkJson.Opciones);
        // Una sola huella por carga, con las cuentas; el detalle por contacto esta en sus filas.
        auditoria?.Write(c.PlatformUserId, deshaciendo ? "contactos.carga.deshacer" : "contactos.carga.guardar", nameof(ContactBulkImport), c.Id,
            previousValue: null, newValue: new { archivo = c.Archivo, estado = estado.ToString(), cuentas }, tenantId: c.TenantId, reason: "carga-masiva");
        await db.SaveChangesAsync(ct);
        db.SoltarRastreo();
    }

    public async Task LimpiarAsync(CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var viejas = ahora - SinConfirmar;
        var sinDetalle = ahora - ConDetalle;
        var cargas = db.ContactBulkImports.IgnoreQueryFilters();
        var filas = db.ContactBulkImportRows.IgnoreQueryFilters();

        var vencidas = await cargas.Where(c => RecibenArchivo.Contains(c.Estado) && c.CreatedAt < viejas).Select(c => c.Id).Take(200).ToListAsync(ct);
        foreach (var id in vencidas)
        {
            await filas.Where(r => r.CargaId == id).ExecuteDeleteAsync(ct);
            await cargas.Where(c => c.Id == id).ExecuteUpdateAsync(u => u.SetProperty(c => c.Estado, ContactBulkEstado.Vencida).SetProperty(c => c.SinDetalle, true), ct);
        }
        // De lo deshecho se conserva el rastro de lo creado: con el se reconoce a quien se puede reactivar.
        var cerradas = await cargas.Where(c => !c.SinDetalle && c.TerminadaAt != null && c.TerminadaAt < sinDetalle
                && (c.Estado == ContactBulkEstado.Terminada || c.Estado == ContactBulkEstado.Fallida || c.Estado == ContactBulkEstado.Deshecha))
            .Select(c => c.Id).Take(200).ToListAsync(ct);
        foreach (var id in cerradas)
        {
            await filas.Where(r => r.CargaId == id && !(r.Deshecha && r.Accion == ContactBulkAccion.Crear)).ExecuteDeleteAsync(ct);
            await cargas.Where(c => c.Id == id).ExecuteUpdateAsync(u => u.SetProperty(c => c.SinDetalle, true), ct);
        }
    }

    // ============================== Utilidades ==============================

    private async Task<bool> EsModularAsync(CancellationToken ct) => await variante.GetAsync(ct) == DirectoryVariant.Modular;

    private async Task<string> FechaLocalAsync(Guid tenantId, CancellationToken ct)
    {
        var tz = await db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct);
        return TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), ScheduledJobRecurrence.ResolveTimeZone(tz)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private async Task<string> UsuarioAsync(Guid userId, CancellationToken ct)
        => await db.PlatformUsers.AsNoTracking().Where(u => u.Id == userId).Select(u => u.DisplayName ?? u.Email).FirstOrDefaultAsync(ct) ?? string.Empty;

    private static string Recortar(string s, int max) => s.Length <= max ? s : s[..max];

    private string Absoluta(string ruta) => enlaces?.ToAbsoluteUrl(ruta) ?? ruta;

    private static async Task<byte[]?> LeerAsync(Stream s, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        var buf = new byte[81920];
        int n;
        while ((n = await s.ReadAsync(buf, ct)) > 0)
        {
            if (ms.Length + n > ContactBulkArchivo.TopeBytes) { return null; }
            ms.Write(buf, 0, n);
        }
        return ms.ToArray();
    }
}
