using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Historicos;

public sealed record ExistenciaPapel(string Clave, string Nombre, DataContainerColumnType Tipo, bool Obligatorio, string Ayuda, string[] Sinonimos);

/// <summary>Las columnas con las que nace un Contenedor de existencias, y como se reconocen en un archivo.</summary>
public static class ExistenciaPapeles
{
    /// <summary>REGLA DE EJEMPLO (E12): desde cuantos dias un dato se considera viejo.</summary>
    public const int DiasAviso = 3;
    /// <summary>Mas que esto no es una lista de existencias.</summary>
    public const int TopeLineas = 50_000;

    public static readonly IReadOnlyList<ExistenciaPapel> Todos =
    [
        new("articulo", "Art\u00edculo", DataContainerColumnType.Text, true, "Evita duplicados", ["articulo", "producto", "item", "referencia", "sku", "codigo", "codigoarticulo", "codproducto"]),
        new("bodega", "Bodega", DataContainerColumnType.Text, false, "Evita duplicados", ["bodega", "almacen", "sede", "sucursal"]),
        new("existencias", "Existencias", DataContainerColumnType.Decimal, true, "", ["existencias", "existencia", "stock", "saldo", "disponible", "cantidad", "inventario"]),
        new("camino", "En camino", DataContainerColumnType.Decimal, false, "", ["encamino", "pedido", "transito", "entransito", "porllegar", "ordenado"]),
        new("llega", "Llega el", DataContainerColumnType.Date, false, "", ["llega", "llegael", "llegada", "fechallegada", "fechaentrega", "fechadellegada"]),
        new("fecha", "Fecha del dato", DataContainerColumnType.Date, false, "Avisa si est\u00e1 viejo", ["fechadeldato", "fechadato", "fecha", "fechacorte", "corte", "actualizado"]),
        // Ola 6 (ADR-0237): un articulo puede venir en varias lineas, una por lote.
        new("lote", "Lote", DataContainerColumnType.Text, false, "Una l\u00ednea por lote", ["lote", "numerolote", "nolote", "batch"]),
        new("vence", "Vence el", DataContainerColumnType.Date, false, "Avisa lo que se vencer\u00eda", ["vence", "venceel", "vencimiento", "fechavence", "fechavencimiento", "fechadevencimiento", "caducidad"]),
        // ADR-0248: con que documento se pidio lo que viene.
        new("documento", "Documento", DataContainerColumnType.Text, false, "El pedido que viene en camino", ["documento", "ordendecompra", "ordencompra", "oc", "numeropedido", "factura"])
    ];

    /// <summary>Propone que columna del archivo va en cada papel.</summary>
    public static Dictionary<string, string> Sugerir(IReadOnlyList<string> encabezados)
    {
        var r = new Dictionary<string, string>();
        foreach (var p in Todos)
        {
            foreach (var s in p.Sinonimos)
            {
                if (encabezados.FirstOrDefault(e => HistoricoPapeles.Normalizar(e) == s && !r.ContainsValue(e)) is not { } hit) { continue; }
                r[p.Clave] = hit;
                break;
            }
        }
        return r;
    }
}

/// <summary>Como leer un archivo de existencias.</summary>
public sealed class ExistenciaMapeo
{
    public char Separador { get; set; } = ';';
    public bool ComaDecimal { get; set; } = true;
    public bool MesPrimero { get; set; }
    /// <summary>Papel -> columna del archivo.</summary>
    public Dictionary<string, string> Columnas { get; set; } = [];

    public IReadOnlyList<string> Faltantes()
        => ExistenciaPapeles.Todos.Where(p => p.Obligatorio && !Columnas.ContainsKey(p.Clave)).Select(p => p.Nombre).ToList();
}

/// <param name="Dato">De cuando es el dato: la columna "Fecha del dato" o, si esta vacia, el dia en que cambio el registro.</param>
public sealed record ExistenciaFila(string Articulo, string? Bodega, decimal? Existencias, decimal? EnCamino, DateOnly? Llega, DateOnly Dato, int Dias, bool Viejo, string? Lote = null, DateOnly? Vence = null, string? Documento = null);

/// <summary>Una bodega y su dato mas viejo.</summary>
public sealed record ExistenciaBodega(string? Nombre, DateOnly Dato, int Dias, bool Viejo);

public sealed record ExistenciaDto(
    Guid ContainerId, Guid? ModelId, string Nombre, int DiasAviso, IReadOnlyList<ExistenciaFila> Filas, IReadOnlyList<ExistenciaBodega> Bodegas,
    IReadOnlyList<string> Faltan, int Repetidas, int SinEntender, Guid? Actualizacion)
{
    public int Articulos => Filas.Select(f => f.Articulo).Distinct(StringComparer.OrdinalIgnoreCase).Count();
    /// <summary>A cuantos articulos les falta un dato al dia.</summary>
    public int ArticulosViejos => Filas.Where(f => f.Viejo).Select(f => f.Articulo).Distinct(StringComparer.OrdinalIgnoreCase).Count();
}

public sealed record ExistenciaCarga(bool Ok, string? Mensaje, int Nuevas = 0, int Actualizadas = 0, int Rechazadas = 0, IReadOnlyList<HistoricoRechazo>? Ejemplos = null);

public interface IExistenciaService
{
    Task<IReadOnlyList<ExistenciaDto>> ListarAsync(CancellationToken ct = default);
    Task<ExistenciaDto?> ObtenerAsync(Guid containerId, CancellationToken ct = default);
    Task<HistoricoResultado> CrearAsync(string nombre, CancellationToken ct = default);
    Task<bool> CambiarAvisoAsync(Guid containerId, int dias, CancellationToken ct = default);
    /// <summary>Carga un CSV: actualiza por articulo y bodega, y agrega lo nuevo. Lo que el archivo no trae se queda como estaba, con su fecha.</summary>
    Task<ExistenciaCarga> CargarAsync(Guid containerId, string ruta, ExistenciaMapeo mapeo, CancellationToken ct = default);
}

/// <summary>
/// Existencias y compras en camino. Vive en un Contenedor NORMAL: se puede editar a mano o alimentar con una conexion como
/// cualquier otro. Aqui solo se sabe que columna es cada cosa, y de cuando es cada dato.
/// </summary>
public sealed class ExistenciaService(IApplicationDbContext db, ITenantContext tenant, TimeProvider reloj) : IExistenciaService
{
    public Task<IReadOnlyList<ExistenciaDto>> ListarAsync(CancellationToken ct = default) => LeerAsync(null, ct);

    public async Task<ExistenciaDto?> ObtenerAsync(Guid containerId, CancellationToken ct = default) => (await LeerAsync(containerId, ct)).FirstOrDefault();

    private async Task<IReadOnlyList<ExistenciaDto>> LeerAsync(Guid? soloEste, CancellationToken ct)
    {
        var lista = await db.ExistenciaContenedores.AsNoTracking().Where(e => soloEste == null || e.ContainerId == soloEste).OrderBy(e => e.Container!.Name)
            .Select(e => new { e.ContainerId, e.ColumnasJson, e.DiasAviso, e.Container!.Name, e.Container.ModelId }).ToListAsync(ct);
        var r = new List<ExistenciaDto>();
        if (lista.Count == 0) { return r; }
        var zona = await ZonaAsync(ct);
        foreach (var e in lista)
        {
            var columnas = await ColumnasAsync(e.ContainerId, e.ColumnasJson, ct);
            var faltan = ExistenciaPapeles.Todos.Where(p => p.Obligatorio && !columnas.ContainsKey(p.Clave)).Select(p => p.Nombre).ToList();
            var (filas, repetidas, malas) = faltan.Count > 0 ? ([], 0, 0) : await FilasAsync(e.ContainerId, columnas, e.DiasAviso, zona, ct);
            var bodegas = filas.GroupBy(f => f.Bodega ?? "", StringComparer.OrdinalIgnoreCase).Select(g => g.MinBy(f => f.Dato)!)
                .Select(f => new ExistenciaBodega(f.Bodega, f.Dato, f.Dias, f.Viejo)).OrderByDescending(b => b.Dias).ThenBy(b => b.Nombre).ToList();
            var proceso = await db.ImportProcesses.AsNoTracking().Where(p => p.IsActive && p.Connector != null && p.Connector.ContainerId == e.ContainerId)
                .Select(p => (Guid?)p.Id).FirstOrDefaultAsync(ct);
            r.Add(new ExistenciaDto(e.ContainerId, e.ModelId, e.Name, e.DiasAviso, filas, bodegas, faltan, repetidas, malas, proceso));
        }
        return r;
    }

    private async Task<Dictionary<string, Guid>> ColumnasAsync(Guid containerId, string json, CancellationToken ct)
    {
        // Alguien pudo quitar una columna desde el Contenedor: solo valen las que siguen ahi.
        var vivas = await db.DataContainerColumns.AsNoTracking().Where(c => c.ContainerId == containerId).Select(c => c.Id).ToListAsync(ct);
        return (JsonSerializer.Deserialize<Dictionary<string, Guid>>(json) ?? []).Where(x => vivas.Contains(x.Value)).ToDictionary();
    }

    private async Task<(List<ExistenciaFila> Filas, int Repetidas, int Malas)> FilasAsync(Guid containerId, Dictionary<string, Guid> columnas, int diasAviso, TimeZoneInfo zona, CancellationToken ct)
    {
        var papel = columnas.ToDictionary(x => x.Value, x => x.Key);
        var ids = papel.Keys.ToList();
        var celdas = await (from x in db.DataContainerRows.AsNoTracking()
                            where x.ContainerId == containerId && x.ParentRowId == null
                            join c in db.DataContainerCells.AsNoTracking() on x.Id equals c.RowId
                            where ids.Contains(c.ColumnId)
                            select new { c.RowId, c.ColumnId, c.Value, Toque = c.UpdatedAt ?? c.CreatedAt }).ToListAsync(ct);
        var filas = celdas.GroupBy(c => c.RowId).Select(g => (
            Valores: g.Where(c => !string.IsNullOrWhiteSpace(c.Value)).GroupBy(c => papel[c.ColumnId]).ToDictionary(x => x.Key, x => x.First().Value!.Trim()),
            Toque: g.Max(c => c.Toque))).Where(f => f.Valores.ContainsKey("articulo")).ToList();

        // Las celdas guardan el numero con punto; solo si lo escrito a mano dice otra cosa se usa la coma.
        var coma = HistoricoInterprete.DetectarComaDecimal(filas.SelectMany(f => new[] { f.Valores.GetValueOrDefault("existencias"), f.Valores.GetValueOrDefault("camino") }), sinPistas: false);
        var mesPrimero = HistoricoInterprete.DetectarMesPrimero(filas.SelectMany(f => new[] { f.Valores.GetValueOrDefault("llega"), f.Valores.GetValueOrDefault("fecha"), f.Valores.GetValueOrDefault("vence") }));
        var hoy = Dia(reloj.GetUtcNow(), zona);
        var malas = 0;
        decimal? Numero(string? t)
        {
            if (t is null) { return null; }
            if (HistoricoInterprete.TryNumero(t, coma, out var n) || decimal.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) { return n; }
            malas++;
            return null;
        }
        DateOnly? Fecha(string? t)
        {
            if (t is null) { return null; }
            if (HistoricoInterprete.TryFecha(t, mesPrimero, out var f)) { return f; }
            malas++;
            return null;
        }

        var r = new List<ExistenciaFila>(filas.Count);
        foreach (var (v, toque) in filas)
        {
            var dato = Fecha(v.GetValueOrDefault("fecha")) ?? Dia(toque, zona);
            var dias = Math.Max(0, hoy.DayNumber - dato.DayNumber);
            r.Add(new ExistenciaFila(v["articulo"], v.GetValueOrDefault("bodega"), Numero(v.GetValueOrDefault("existencias")), Numero(v.GetValueOrDefault("camino")),
                Fecha(v.GetValueOrDefault("llega")), dato, dias, dias > diasAviso, v.GetValueOrDefault("lote"), Fecha(v.GetValueOrDefault("vence")), v.GetValueOrDefault("documento")));
        }
        // Una conexion puede haber traido dos veces lo mismo: vale el dato mas reciente.
        var unicas = r.GroupBy(f => Llave(f.Articulo, f.Bodega, f.Lote)).Select(g => g.MaxBy(f => f.Dato)!).OrderByDescending(f => f.Dias > diasAviso ? f.Dias : 0).ThenBy(f => f.Articulo, StringComparer.OrdinalIgnoreCase).ToList();
        return (unicas, r.Count - unicas.Count, malas);
    }

    /// <summary>Lo que hace unica una linea: articulo, bodega y, si lo trae, lote.</summary>
    private static string Llave(string articulo, string? bodega, string? lote = null)
        => articulo.Trim().ToUpperInvariant() + "\n" + (bodega ?? "").Trim().ToUpperInvariant() + (string.IsNullOrWhiteSpace(lote) ? "" : "\n" + lote.Trim().ToUpperInvariant());

    private static DateOnly Dia(DateTimeOffset t, TimeZoneInfo zona) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(t, zona).DateTime);

    private async Task<TimeZoneInfo> ZonaAsync(CancellationToken ct)
    {
        var id = await db.Tenants.AsNoTracking().Where(t => t.Id == tenant.TenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct);
        try { return TimeZoneInfo.FindSystemTimeZoneById(string.IsNullOrWhiteSpace(id) ? "America/Bogota" : id); }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException) { return TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "COT", "COT"); }
    }

    public async Task<HistoricoResultado> CrearAsync(string nombre, CancellationToken ct = default)
    {
        if (tenant.TenantId is not { } tenantId) { return HistoricoResultado.Mal("No hay una empresa activa."); }
        nombre = (nombre ?? "").Trim();
        if (nombre.Length == 0) { return HistoricoResultado.Mal("Escribe un nombre."); }
        if (nombre.Length > 150) { return HistoricoResultado.Mal("El nombre es demasiado largo."); }
        if (await db.DataModels.AnyAsync(m => m.Name == nombre, ct)) { return HistoricoResultado.Mal($"Ya hay un Contenedor llamado \"{nombre}\"."); }

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var modelo = new DataModel { TenantId = tenantId, Name = nombre };
        var tabla = new DataContainer { TenantId = tenantId, ModelId = modelo.Id, Name = nombre, CanvasX = 40, CanvasY = 40 };
        db.DataModels.Add(modelo);
        db.DataContainers.Add(tabla);
        var papeles = new Dictionary<string, Guid>();
        for (var i = 0; i < ExistenciaPapeles.Todos.Count; i++)
        {
            var p = ExistenciaPapeles.Todos[i];
            var col = new DataContainerColumn { TenantId = tenantId, ContainerId = tabla.Id, Name = p.Nombre, Type = p.Tipo, SortOrder = i, IsRequired = p.Obligatorio };
            db.DataContainerColumns.Add(col);
            papeles[p.Clave] = col.Id;
        }
        db.ExistenciaContenedores.Add(new ExistenciaContenedor { TenantId = tenantId, ContainerId = tabla.Id, ColumnasJson = JsonSerializer.Serialize(papeles), DiasAviso = ExistenciaPapeles.DiasAviso });
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return HistoricoResultado.Bien(tabla.Id);
    }

    public async Task<bool> CambiarAvisoAsync(Guid containerId, int dias, CancellationToken ct = default)
        => dias is >= 1 and <= 365 && await db.ExistenciaContenedores.Where(e => e.ContainerId == containerId).ExecuteUpdateAsync(s => s.SetProperty(e => e.DiasAviso, dias), ct) == 1;

    public async Task<ExistenciaCarga> CargarAsync(Guid containerId, string ruta, ExistenciaMapeo mapeo, CancellationToken ct = default)
    {
        if (tenant.TenantId is not { } tenantId) { return new(false, "No hay una empresa activa."); }
        var json = await db.ExistenciaContenedores.AsNoTracking().Where(e => e.ContainerId == containerId).Select(e => e.ColumnasJson).FirstOrDefaultAsync(ct);
        if (json is null) { return new(false, "Este Contenedor ya no existe."); }
        if (mapeo.Faltantes() is { Count: > 0 } faltan) { return new(false, $"Falta decir qu\u00e9 columna trae: {string.Join(", ", faltan)}."); }
        var columnas = await ColumnasAsync(containerId, json, ct);
        // Un Contenedor de antes de la ola 6 no tiene Lote ni Vence: si el archivo los trae, nacen ahora.
        var nuevas0 = ExistenciaPapeles.Todos.Where(p => mapeo.Columnas.ContainsKey(p.Clave) && !(JsonSerializer.Deserialize<Dictionary<string, Guid>>(json) ?? []).ContainsKey(p.Clave)).ToList();
        if (nuevas0.Count > 0)
        {
            var guardado = JsonSerializer.Deserialize<Dictionary<string, Guid>>(json) ?? [];
            var orden = await db.DataContainerColumns.Where(c => c.ContainerId == containerId).Select(c => (int?)c.SortOrder).MaxAsync(ct) ?? 0;
            foreach (var p in nuevas0)
            {
                var col = new DataContainerColumn { TenantId = tenantId, ContainerId = containerId, Name = p.Nombre, Type = p.Tipo, SortOrder = ++orden, IsRequired = false };
                db.DataContainerColumns.Add(col);
                guardado[p.Clave] = col.Id;
                columnas[p.Clave] = col.Id;
            }
            json = JsonSerializer.Serialize(guardado);
            await db.SaveChangesAsync(ct);
            await db.ExistenciaContenedores.Where(e => e.ContainerId == containerId).ExecuteUpdateAsync(s => s.SetProperty(e => e.ColumnasJson, json), ct);
        }
        if (ExistenciaPapeles.Todos.FirstOrDefault(p => mapeo.Columnas.ContainsKey(p.Clave) && !columnas.ContainsKey(p.Clave)) is { } quitada)
        {
            return new(false, $"La columna \"{quitada.Nombre}\" ya no est\u00e1 en el Contenedor.");
        }

        // 1) Leer el archivo entero antes de guardar nada.
        var hoy = Dia(reloj.GetUtcNow(), await ZonaAsync(ct)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var filas = new Dictionary<string, Dictionary<string, string?>>();
        var rechazos = new List<HistoricoRechazo>();
        var linea = 1;
        using (var archivo = new HistoricoArchivo(ruta, mapeo.Separador))
        {
            var pos = mapeo.Columnas.ToDictionary(x => x.Key, x => archivo.Encabezados.ToList().IndexOf(x.Value));
            while (archivo.Siguiente(out var v))
            {
                if (++linea > ExistenciaPapeles.TopeLineas + 1) { return new(false, $"El archivo pasa de {ExistenciaPapeles.TopeLineas:N0} l\u00edneas. Revisa que sea el de existencias, no el de ventas."); }
                if (Interpretar(mapeo, pos, v, out var motivo) is not { } f) { rechazos.Add(new HistoricoRechazo(linea, motivo!)); continue; }
                // Sin fecha en el archivo, el dato es de hoy: la persona lo acaba de traer.
                if (columnas.ContainsKey("fecha") && f.GetValueOrDefault("fecha") is null) { f["fecha"] = hoy; }
                filas[Llave(f["articulo"]!, f.GetValueOrDefault("bodega"), f.GetValueOrDefault("lote"))] = f;
            }
        }
        var ejemplos = rechazos.Take(5).ToList();
        if (filas.Count == 0) { return new(false, rechazos.Count > 0 ? "Ninguna l\u00ednea del archivo se entiende." : "El archivo no trae datos.", Rechazadas: rechazos.Count, Ejemplos: ejemplos); }

        // 2) Actualizar por articulo y bodega, y agregar lo nuevo. Todo o nada.
        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var deArticulo = columnas["articulo"];
        Guid? deBodega = columnas.TryGetValue("bodega", out var b) ? b : null;
        Guid? deLote = columnas.TryGetValue("lote", out var lo) ? lo : null;
        var ids = columnas.Values.ToList();
        var celdas = (await (from r in db.DataContainerRows
                             where r.ContainerId == containerId && r.ParentRowId == null
                             join c in db.DataContainerCells on r.Id equals c.RowId
                             where ids.Contains(c.ColumnId)
                             select c).ToListAsync(ct)).GroupBy(c => c.RowId);
        var guardadas = new Dictionary<string, List<DataContainerCell>>();
        foreach (var g in celdas)
        {
            var art = g.FirstOrDefault(c => c.ColumnId == deArticulo)?.Value;
            if (string.IsNullOrWhiteSpace(art)) { continue; }
            guardadas.TryAdd(Llave(art, g.FirstOrDefault(c => c.ColumnId == deBodega)?.Value, g.FirstOrDefault(c => c.ColumnId == deLote)?.Value), g.ToList());
        }
        int nuevas = 0, actualizadas = 0;
        foreach (var (llave, f) in filas)
        {
            var existe = guardadas.TryGetValue(llave, out var actual);
            if (existe) { actualizadas++; }
            else
            {
                var fila = new DataContainerRow { TenantId = tenantId, ContainerId = containerId };
                db.DataContainerRows.Add(fila);
                actual = [new DataContainerCell { TenantId = tenantId, RowId = fila.Id, ColumnId = deArticulo, Value = f["articulo"] }];
                db.DataContainerCells.Add(actual[0]);
                nuevas++;
            }
            foreach (var (papel, valor) in f)
            {
                // El articulo y la bodega se quedan como estaban escritos: "NORTE" en un archivo no crea otra bodega.
                if (papel == "articulo" || (existe && papel is "bodega" or "lote")) { continue; }
                var col = columnas[papel];
                if (actual!.FirstOrDefault(c => c.ColumnId == col) is { } celda) { celda.Value = valor; }
                else if (valor is not null) { db.DataContainerCells.Add(new DataContainerCell { TenantId = tenantId, RowId = actual[0].RowId, ColumnId = col, Value = valor }); }
            }
        }
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return new(true, null, nuevas, actualizadas, rechazos.Count, ejemplos);
    }

    /// <summary>Una linea del archivo, con los valores como se guardan en el Contenedor (numero con punto, fecha 2026-12-10).</summary>
    private static Dictionary<string, string?>? Interpretar(ExistenciaMapeo m, Dictionary<string, int> pos, List<string?> v, out string? motivo)
    {
        motivo = null;
        var r = new Dictionary<string, string?>();
        foreach (var p in ExistenciaPapeles.Todos)
        {
            if (!pos.TryGetValue(p.Clave, out var i) || i < 0) { continue; }
            var t = i < v.Count ? v[i]?.Trim() : null;
            if (string.IsNullOrEmpty(t))
            {
                if (p.Obligatorio) { motivo = $"No trae {p.Nombre.ToLowerInvariant()}"; return null; }
                r[p.Clave] = null;
                continue;
            }
            switch (p.Tipo)
            {
                case DataContainerColumnType.Decimal:
                    if (!HistoricoInterprete.TryNumero(t, m.ComaDecimal, out var n)) { motivo = $"No se entiende \"{Corto(t)}\" en {p.Nombre.ToLowerInvariant()}"; return null; }
                    r[p.Clave] = n.ToString("0.####", CultureInfo.InvariantCulture);
                    break;
                case DataContainerColumnType.Date:
                    if (!HistoricoInterprete.TryFecha(t, m.MesPrimero, out var f)) { motivo = $"No se entiende \"{Corto(t)}\" en {p.Nombre.ToLowerInvariant()}"; return null; }
                    r[p.Clave] = f.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    break;
                default:
                    r[p.Clave] = t;
                    break;
            }
        }
        return r;
    }

    private static string Corto(string s) => s.Length > 30 ? s[..30] + "..." : s;
}
