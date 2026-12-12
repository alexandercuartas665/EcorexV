using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Estado = Ecorex.Application.Pronosticos.PronosticoSemaforo.Estado;

namespace Ecorex.Application.Pronosticos;

/// <summary>Las columnas con las que nace un Contenedor de cartera, y como se reconocen en un archivo (ADR-0242).</summary>
public static class CarteraPapeles
{
    /// <summary>Mas que esto no es una lista de facturas.</summary>
    public const int TopeLineas = 100_000;

    public static readonly IReadOnlyList<ExistenciaPapel> Todos =
    [
        new("cliente", "Cliente", DataContainerColumnType.Text, true, "", ["cliente", "tercero", "nombrecliente", "razonsocial", "nombre", "deudor"]),
        new("factura", "Factura", DataContainerColumnType.Text, true, "Evita duplicados", ["factura", "numerofactura", "nrofactura", "nofactura", "documento", "numero", "consecutivo"]),
        new("valor", "Valor", DataContainerColumnType.Decimal, true, "", ["valor", "saldo", "total", "monto", "importe", "valorfactura", "valortotal"]),
        new("emitida", "Emitida el", DataContainerColumnType.Date, false, "", ["fechafactura", "emitida", "emitidael", "emision", "fechaemision", "expedida", "fecha"]),
        new("vence", "Vence el", DataContainerColumnType.Date, true, "", ["vence", "venceel", "vencimiento", "fechavence", "fechavencimiento", "fechadevencimiento"]),
        new("pagada", "Pagada el", DataContainerColumnType.Date, false, "Vac\u00eda si no se ha pagado", ["pagada", "pagadael", "fechapago", "fechadepago", "pago", "cancelada", "fecharecaudo"])
    ];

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

/// <summary>Como leer un archivo de facturas.</summary>
public sealed class CarteraMapeo
{
    public char Separador { get; set; } = ';';
    public bool ComaDecimal { get; set; } = true;
    public bool MesPrimero { get; set; }
    /// <summary>Papel -> columna del archivo.</summary>
    public Dictionary<string, string> Columnas { get; set; } = [];

    public IReadOnlyList<string> Faltantes()
        => CarteraPapeles.Todos.Where(p => p.Obligatorio && !Columnas.ContainsKey(p.Clave)).Select(p => p.Nombre).ToList();
}

/// <summary>Una factura, pagada o por cobrar.</summary>
public sealed record CarteraFactura(string Cliente, string Factura, decimal Valor, DateOnly? Emitida, DateOnly Vence, DateOnly? Pagada);

/// <summary>Cuando pagaria una factura por cobrar.</summary>
/// <param name="Desde">Lo mas pronto que pagaria, en lo normal de ese cliente.</param>
/// <param name="Hasta">Lo mas tarde, en lo normal de ese cliente.</param>
/// <param name="Riesgo">Probabilidad de que se atrase, de 0 a 1.</param>
/// <param name="Atrasos">Cuantos dias se paso el cliente en sus ultimas facturas pagadas, de la mas reciente a la mas vieja.</param>
/// <param name="Poca">El cliente tiene menos de 3 facturas pagadas: se uso lo de todos los clientes.</param>
public sealed record CarteraPrediccion(CarteraFactura F, DateOnly Pagaria, DateOnly Desde, DateOnly Hasta, double Riesgo, Estado Estado, IReadOnlyList<int> Atrasos, bool Poca);

/// <summary>Una semana del grafico: lo que vence y lo que se pagaria en ella.</summary>
public sealed record CarteraSemana(DateOnly Desde, decimal Vence, decimal Pagaria);

public sealed record CarteraVista(Guid ContainerId, string Nombre, DateOnly Hoy, IReadOnlyList<CarteraPrediccion> Abiertas, int Pagadas, int Clientes,
    decimal PorCobrar, decimal Vence30, decimal Entraria30, int EnRiesgo, IReadOnlyList<CarteraSemana> Semanas, IReadOnlyList<string> Faltan, int SinEntender);

public sealed record CarteraDto(Guid ContainerId, Guid? ModelId, string Nombre, int Abiertas, int Pagadas, IReadOnlyList<string> Faltan);

public sealed record CarteraCarga(bool Ok, string? Mensaje, int Nuevas = 0, int Actualizadas = 0, int Rechazadas = 0, IReadOnlyList<HistoricoRechazo>? Ejemplos = null);

/// <summary>Cuando pagaria cada cliente, por como ha pagado antes. Puro: no lee ni guarda nada. Todas son REGLAS DE EJEMPLO (E18).</summary>
public static class CarteraCalculo
{
    /// <summary>Cuantas facturas pagadas de un cliente se miran: las mas recientes.</summary>
    public const int Ultimas = 8;
    /// <summary>Con menos facturas pagadas que esto, el cliente se parece a todos.</summary>
    public const int Minimo = 3;
    /// <summary>Desde que probabilidad de atraso se avisa.</summary>
    public const double Alto = 0.7, Medio = 0.4;
    /// <summary>Si ya se vencio y nunca se ha visto un atraso asi de largo, se supone que paga en estos dias.</summary>
    public const int DiasSiYaVencio = 7;
    /// <summary>Sin ninguna factura pagada, la probabilidad de atraso de partida.</summary>
    public const double SinHistoria = 0.3;

    public static readonly Estado Vencida = new("Ya se venci\u00f3", "rose", 0, true);
    public static readonly Estado MuyProbable = new("Muy probable que se atrase", "rose", 0, true);
    public static readonly Estado Puede = new("Puede atrasarse", "amber", 1, true);
    public static readonly Estado ATiempo = new("Pagar\u00eda a tiempo", "green", 2, false);

    public static int Atraso(CarteraFactura f) => f.Pagada is { } p ? p.DayNumber - f.Vence.DayNumber : 0;

    public static IReadOnlyList<CarteraPrediccion> Predecir(IReadOnlyList<CarteraFactura> facturas, DateOnly hoy)
    {
        var pagadas = facturas.Where(f => f.Pagada is not null).ToList();
        var todos = pagadas.Select(Atraso).ToList();
        var tasa = todos.Count == 0 ? SinHistoria : todos.Count(d => d > 0) / (double)todos.Count;
        var porCliente = pagadas.GroupBy(f => Llave(f.Cliente)).ToDictionary(g => g.Key, g => g.OrderByDescending(f => f.Pagada).Take(Ultimas).Select(Atraso).ToList());

        var r = new List<CarteraPrediccion>();
        foreach (var f in facturas.Where(f => f.Pagada is null))
        {
            var propios = porCliente.GetValueOrDefault(Llave(f.Cliente)) ?? [];
            var poca = propios.Count < Minimo;
            var muestra = poca ? (todos.Count > 0 ? todos : [0]) : propios;
            // Si ya se vencio, solo cuentan los atrasos al menos asi de largos.
            var lleva = Math.Max(0, hoy.DayNumber - f.Vence.DayNumber);
            var posibles = muestra.Where(d => lleva == 0 || d >= lleva).Order().ToList();
            int medio, desde, hasta;
            if (posibles.Count == 0) { (medio, desde, hasta) = (lleva + DiasSiYaVencio, lleva, lleva + 2 * DiasSiYaVencio); }
            else { (medio, desde, hasta) = (Percentil(posibles, 0.5), Percentil(posibles, 0.25), Percentil(posibles, 0.75)); }
            var tarde = propios.Count(d => d > 0);
            var riesgo = lleva > 0 ? 1 : (tarde + 2 * tasa) / (propios.Count + 2);
            var estado = lleva > 0 ? Vencida : riesgo > Alto ? MuyProbable : riesgo > Medio ? Puede : ATiempo;
            var pagaria = Max(f.Vence.AddDays(medio), hoy);
            r.Add(new(f, pagaria, Max(f.Vence.AddDays(desde), hoy), Max(f.Vence.AddDays(Math.Max(hasta, desde)), hoy), Math.Round(riesgo, 3), estado, propios, poca));
        }
        return r.OrderBy(p => p.Estado.Orden).ThenByDescending(p => p.Riesgo).ThenByDescending(p => p.F.Valor).ThenBy(p => p.F.Factura, StringComparer.Ordinal).ToList();
    }

    /// <summary>Lo que vence y lo que se pagaria en las proximas 8 semanas; la ultima junta todo lo que sigue. Lo de antes de hoy cae en la primera.</summary>
    public static IReadOnlyList<CarteraSemana> Semanas(IReadOnlyList<CarteraPrediccion> abiertas, DateOnly hoy)
    {
        var vence = new decimal[8];
        var paga = new decimal[8];
        int S(DateOnly d) => Math.Clamp((d.DayNumber - hoy.DayNumber) / 7, 0, 7);
        foreach (var p in abiertas)
        {
            vence[S(p.F.Vence)] += p.F.Valor;
            paga[S(p.Pagaria)] += p.F.Valor;
        }
        return Enumerable.Range(0, 8).Select(k => new CarteraSemana(hoy.AddDays(k * 7), vence[k], paga[k])).ToList();
    }

    public static string Llave(string cliente) => cliente.Trim().ToUpperInvariant();

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;

    private static int Percentil(IReadOnlyList<int> ordenados, double p) => ordenados[(int)Math.Round((ordenados.Count - 1) * p, MidpointRounding.AwayFromZero)];
}

public interface ICarteraService
{
    Task<IReadOnlyList<CarteraDto>> ListarAsync(CancellationToken ct = default);
    Task<HistoricoResultado> CrearAsync(string nombre, CancellationToken ct = default);
    /// <summary>Carga un CSV: actualiza por factura y agrega lo nuevo. Nunca borra.</summary>
    Task<CarteraCarga> CargarAsync(Guid containerId, string ruta, CarteraMapeo mapeo, CancellationToken ct = default);
    /// <summary>Cuando pagaria cada factura por cobrar. Null si el Contenedor ya no existe.</summary>
    Task<CarteraVista?> VistaAsync(Guid containerId, CancellationToken ct = default);
}

/// <summary>
/// Cartera (ola 7, ADR-0242): facturas en un Contenedor NORMAL y la fecha probable de pago de cada una.
/// Solo lee: una prediccion nunca registra un pago ni cambia una fecha.
/// </summary>
public sealed class CarteraService(IApplicationDbContext db, ITenantContext tenant, TimeProvider reloj) : ICarteraService
{
    public async Task<IReadOnlyList<CarteraDto>> ListarAsync(CancellationToken ct = default)
    {
        var lista = await db.CarteraContenedores.AsNoTracking().OrderBy(e => e.Container!.Name)
            .Select(e => new { e.ContainerId, e.ColumnasJson, e.Container!.Name, e.Container.ModelId }).ToListAsync(ct);
        var r = new List<CarteraDto>();
        foreach (var e in lista)
        {
            var columnas = await ColumnasAsync(e.ContainerId, e.ColumnasJson, ct);
            var faltan = Faltan(columnas);
            var (facturas, _) = faltan.Count > 0 ? ([], 0) : await FacturasAsync(e.ContainerId, columnas, ct);
            r.Add(new(e.ContainerId, e.ModelId, e.Name, facturas.Count(f => f.Pagada is null), facturas.Count(f => f.Pagada is not null), faltan));
        }
        return r;
    }

    public async Task<CarteraVista?> VistaAsync(Guid containerId, CancellationToken ct = default)
    {
        if (await db.CarteraContenedores.AsNoTracking().Where(e => e.ContainerId == containerId).Select(e => new { e.ColumnasJson, e.Container!.Name }).FirstOrDefaultAsync(ct) is not { } e) { return null; }
        var hoy = Dia(reloj.GetUtcNow(), await ZonaAsync(ct));
        var columnas = await ColumnasAsync(containerId, e.ColumnasJson, ct);
        var faltan = Faltan(columnas);
        var (facturas, malas) = faltan.Count > 0 ? ([], 0) : await FacturasAsync(containerId, columnas, ct);
        var abiertas = CarteraCalculo.Predecir(facturas, hoy);
        var en30 = hoy.AddDays(30);
        return new(containerId, e.Name, hoy, abiertas, facturas.Count(f => f.Pagada is not null), abiertas.Select(p => CarteraCalculo.Llave(p.F.Cliente)).Distinct().Count(),
            abiertas.Sum(p => p.F.Valor), abiertas.Where(p => p.F.Vence <= en30).Sum(p => p.F.Valor), abiertas.Where(p => p.Pagaria <= en30).Sum(p => p.F.Valor),
            abiertas.Count(p => p.Estado.Tono == "rose"), CarteraCalculo.Semanas(abiertas, hoy), faltan, malas);
    }

    private static List<string> Faltan(Dictionary<string, Guid> columnas) => CarteraPapeles.Todos.Where(p => p.Obligatorio && !columnas.ContainsKey(p.Clave)).Select(p => p.Nombre).ToList();

    private async Task<Dictionary<string, Guid>> ColumnasAsync(Guid containerId, string json, CancellationToken ct)
    {
        // Alguien pudo quitar una columna desde el Contenedor: solo valen las que siguen ahi.
        var vivas = await db.DataContainerColumns.AsNoTracking().Where(c => c.ContainerId == containerId).Select(c => c.Id).ToListAsync(ct);
        return (JsonSerializer.Deserialize<Dictionary<string, Guid>>(json) ?? []).Where(x => vivas.Contains(x.Value)).ToDictionary();
    }

    private async Task<(List<CarteraFactura> Facturas, int Malas)> FacturasAsync(Guid containerId, Dictionary<string, Guid> columnas, CancellationToken ct)
    {
        var papel = columnas.ToDictionary(x => x.Value, x => x.Key);
        var ids = papel.Keys.ToList();
        var celdas = await (from x in db.DataContainerRows.AsNoTracking()
                            where x.ContainerId == containerId && x.ParentRowId == null
                            join c in db.DataContainerCells.AsNoTracking() on x.Id equals c.RowId
                            where ids.Contains(c.ColumnId)
                            select new { c.RowId, c.ColumnId, c.Value }).ToListAsync(ct);
        var filas = celdas.GroupBy(c => c.RowId)
            .Select(g => g.Where(c => !string.IsNullOrWhiteSpace(c.Value)).GroupBy(c => papel[c.ColumnId]).ToDictionary(x => x.Key, x => x.First().Value!.Trim()))
            .Where(v => v.ContainsKey("factura")).ToList();
        // Las celdas guardan el numero con punto y la fecha 2026-12-10; lo escrito a mano puede decir otra cosa.
        var coma = HistoricoInterprete.DetectarComaDecimal(filas.Select(v => v.GetValueOrDefault("valor")), sinPistas: false);
        var mesPrimero = HistoricoInterprete.DetectarMesPrimero(filas.SelectMany(v => new[] { v.GetValueOrDefault("emitida"), v.GetValueOrDefault("vence"), v.GetValueOrDefault("pagada") }));
        var malas = 0;
        DateOnly? Fecha(string? t) => t is null ? null : HistoricoInterprete.TryFecha(t, mesPrimero, out var f) ? f : null;
        var r = new Dictionary<string, CarteraFactura>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in filas)
        {
            var t = v.GetValueOrDefault("valor");
            decimal valor = 0;
            var vence = Fecha(v.GetValueOrDefault("vence"));
            if (v.GetValueOrDefault("cliente") is not { } cliente || t is null || vence is null
                || !(HistoricoInterprete.TryNumero(t, coma, out valor) || decimal.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out valor)) || valor <= 0)
            {
                malas++;
                continue;
            }
            // Una conexion puede haber traido dos veces la misma factura: vale la ultima que se lee.
            r[v["factura"]] = new(cliente, v["factura"], valor, Fecha(v.GetValueOrDefault("emitida")), vence.Value, Fecha(v.GetValueOrDefault("pagada")));
        }
        return ([.. r.Values], malas);
    }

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
        for (var i = 0; i < CarteraPapeles.Todos.Count; i++)
        {
            var p = CarteraPapeles.Todos[i];
            var col = new DataContainerColumn { TenantId = tenantId, ContainerId = tabla.Id, Name = p.Nombre, Type = p.Tipo, SortOrder = i, IsRequired = p.Obligatorio };
            db.DataContainerColumns.Add(col);
            papeles[p.Clave] = col.Id;
        }
        db.CarteraContenedores.Add(new CarteraContenedor { TenantId = tenantId, ContainerId = tabla.Id, ColumnasJson = JsonSerializer.Serialize(papeles) });
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return HistoricoResultado.Bien(tabla.Id);
    }

    public async Task<CarteraCarga> CargarAsync(Guid containerId, string ruta, CarteraMapeo mapeo, CancellationToken ct = default)
    {
        if (tenant.TenantId is not { } tenantId) { return new(false, "No hay una empresa activa."); }
        var json = await db.CarteraContenedores.AsNoTracking().Where(e => e.ContainerId == containerId).Select(e => e.ColumnasJson).FirstOrDefaultAsync(ct);
        if (json is null) { return new(false, "Este Contenedor ya no existe."); }
        if (mapeo.Faltantes() is { Count: > 0 } faltan) { return new(false, $"Falta decir qu\u00e9 columna trae: {string.Join(", ", faltan)}."); }
        var columnas = await ColumnasAsync(containerId, json, ct);
        if (CarteraPapeles.Todos.FirstOrDefault(p => mapeo.Columnas.ContainsKey(p.Clave) && !columnas.ContainsKey(p.Clave)) is { } quitada)
        {
            return new(false, $"La columna \"{quitada.Nombre}\" ya no est\u00e1 en el Contenedor.");
        }

        // 1) Leer el archivo entero antes de guardar nada.
        var filas = new Dictionary<string, Dictionary<string, string?>>(StringComparer.OrdinalIgnoreCase);
        var rechazos = new List<HistoricoRechazo>();
        var linea = 1;
        using (var archivo = new HistoricoArchivo(ruta, mapeo.Separador))
        {
            var pos = mapeo.Columnas.ToDictionary(x => x.Key, x => archivo.Encabezados.ToList().IndexOf(x.Value));
            while (archivo.Siguiente(out var v))
            {
                if (++linea > CarteraPapeles.TopeLineas + 1) { return new(false, $"El archivo pasa de {CarteraPapeles.TopeLineas:N0} l\u00edneas."); }
                if (Interpretar(mapeo, pos, v, out var motivo) is not { } f) { rechazos.Add(new HistoricoRechazo(linea, motivo!)); continue; }
                filas[f["factura"]!.Trim()] = f;
            }
        }
        var ejemplos = rechazos.Take(5).ToList();
        if (filas.Count == 0) { return new(false, rechazos.Count > 0 ? "Ninguna l\u00ednea del archivo se entiende." : "El archivo no trae datos.", Rechazadas: rechazos.Count, Ejemplos: ejemplos); }

        // 2) Actualizar por factura y agregar lo nuevo. Todo o nada.
        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var deFactura = columnas["factura"];
        var ids = columnas.Values.ToList();
        var celdas = (await (from r in db.DataContainerRows
                             where r.ContainerId == containerId && r.ParentRowId == null
                             join c in db.DataContainerCells on r.Id equals c.RowId
                             where ids.Contains(c.ColumnId)
                             select c).ToListAsync(ct)).GroupBy(c => c.RowId);
        var guardadas = new Dictionary<string, List<DataContainerCell>>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in celdas)
        {
            if (g.FirstOrDefault(c => c.ColumnId == deFactura)?.Value?.Trim() is { Length: > 0 } fac) { guardadas.TryAdd(fac, g.ToList()); }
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
                actual = [new DataContainerCell { TenantId = tenantId, RowId = fila.Id, ColumnId = deFactura, Value = f["factura"] }];
                db.DataContainerCells.Add(actual[0]);
                nuevas++;
            }
            foreach (var (papel, valor) in f)
            {
                if (papel == "factura") { continue; }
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
    private static Dictionary<string, string?>? Interpretar(CarteraMapeo m, Dictionary<string, int> pos, List<string?> v, out string? motivo)
    {
        motivo = null;
        var r = new Dictionary<string, string?>();
        foreach (var p in CarteraPapeles.Todos)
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
                    if (n <= 0) { motivo = $"El {p.Nombre.ToLowerInvariant()} tiene que ser mayor que cero"; return null; }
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
