using System.Reflection;
using System.Text.Json;

namespace Ecorex.Application.Pronosticos;

/// <summary>Todo lo que necesita el informe de compra (ADR-0248). Es lo que viaja dentro del archivo HTML: sin ids ni datos de usuarios.</summary>
/// <param name="Primero">Primer mes del pronostico: el que sigue al ultimo mes completo.</param>
/// <param name="Cada">Cada cuantos dias se compra. Cero: cuando haga falta.</param>
/// <param name="Sobra">Desde cuantos dias se dice que sobra. Null: no se avisa.</param>
/// <param name="Oculto">Con cuantos meses escondidos se mide el error.</param>
/// <param name="Importancias">Como se dice A, B y C en este tipo de modelo.</param>
/// <param name="Lotes">Lo que se venceria no cuenta como disponible.</param>
public sealed record InformeDatos(string Empresa, string Modelo, DateOnly Hoy, DateOnly Primero, int Cada, int? Sobra, int Oculto,
    IReadOnlyDictionary<string, string> Importancias, IReadOnlyDictionary<string, int> Niveles, int CorteA, int CorteB, string ContraPedido, bool Lotes,
    IReadOnlyList<InformeMetodo> Metodos, IReadOnlyList<InformeArticulo> Articulos);

public sealed record InformeMetodo(string Id, string Nombre, string Explica);

/// <summary>Lo que dijo un metodo de un articulo.</summary>
/// <param name="P">Los 12 meses que vienen.</param>
/// <param name="Ciegas">Lo que habria dicho de los meses escondidos. Null si no se pudo probar.</param>
/// <param name="Error">De cada 100 unidades, en cuantas se equivoco.</param>
/// <param name="Mes">Lo mismo, en unidades al mes.</param>
public sealed record InformePrevisto(string Id, double[] P, double[]? Ciegas, double? Error, double? Mes);

/// <param name="Serie">Los ultimos meses vendidos, hasta el ultimo completo.</param>
/// <param name="Metodos">El primero es el que se usa.</param>
/// <param name="Mejor">El que recomienda el sistema.</param>
/// <param name="Hay">Null: no esta en la lista de existencias.</param>
/// <param name="Quieto">Hay existencias y no se vende hace mucho: no se pide.</param>
/// <param name="Sugerida">Lo que sugiere el modelo hoy.</param>
public sealed record InformeArticulo(string Codigo, string Nombre, string? Proveedor, decimal? Costo, string Importancia, double[] Serie,
    IReadOnlyList<InformePrevisto> Metodos, string? Mejor, decimal? Hay, decimal Viene, IReadOnlyList<PronosticoCamino> Camino, IReadOnlyList<PronosticoOtros.Lote> Lotes,
    int Entrega, decimal? Empaque, decimal? Minimo, bool Contra, bool Quieto, bool Viejo, decimal Vendido12, double? Cambio, DateOnly? UltimaVenta,
    decimal? Pedido, DateOnly? PedidoEl, decimal? Sugerida, string? Aviso)
{
    public string Patron => InformeCompra.Patron(Serie);
    public int ConVenta => Serie.TakeLast(18).Count(v => v > 0);
}

/// <summary>"Que pasa si" del informe: no cambia el modelo.</summary>
public sealed record InformeEscenario(int Cada, int Demora = 0, int Ventas = 0);

/// <summary>Lo que una persona movio en la pantalla antes de descargar.</summary>
/// <param name="Mano">Cantidades escritas a mano, por articulo.</param>
/// <param name="Fuera">Articulos que no se van a pedir.</param>
public sealed record InformeEstado(InformeEscenario? Escenario, IReadOnlyDictionary<string, decimal>? Mano, IReadOnlyList<string>? Fuera);

/// <summary>Un renglon del informe ya calculado.</summary>
public sealed record InformeLinea(InformeArticulo A, InformePrevisto? Uso, string Estado, double AlMes, decimal? Disponible, decimal Vencera, double Mientras, double Entre, double Reserva,
    decimal Tener, decimal? Sugerida, double? Alcanza, int Entrega, decimal Cantidad);

/// <summary>Las cuentas del informe de compra. Son las del ADR-0236 y el ADR-0245; el archivo HTML las repite en su propio codigo para el "que pasa si".</summary>
public static class InformeCompra
{
    /// <summary>Con mas articulos que estos, el detalle de los metodos solo va en los primeros: el archivo seria muy pesado.</summary>
    public const int TopeDetalle = 1000;
    /// <summary>Cuantos metodos se comparan por articulo, con el que se usa.</summary>
    public const int TopeMetodos = 6;

    /// <summary>Clave, nombre y que quiere decir. En orden de urgencia.</summary>
    public static readonly IReadOnlyList<(string Id, string Nombre, string Que)> Estados =
    [
        ("agotado", "Agotado", "No queda nada"), ("corto", "No alcanza", "Se acaba antes de que llegue"), ("pedir", "Pedir", "Ya toca comprar"), ("bien", "Bien", "No hace falta pedir"),
        ("sobra", "Sobra", "Hay para mucho tiempo"), ("contra", "Contra pedido", "Se compra si lo encargan"), ("quieto", "Sin venta", "No se est\u00e1 vendiendo"),
        ("sinhay", "Sin existencias", "Falta saber cu\u00e1nto hay"), ("sinp", "Sin pron\u00f3stico", "No se pudo calcular")
    ];

    public static string Estado(string id) => Estados.First(e => e.Id == id).Nombre;

    /// <summary>Como se vende (clasificacion de Syntetos y Boylan): cada cuanto hay ventas y que tanto cambia la cantidad, en los ultimos 24 meses.</summary>
    public static string Patron(double[] serie)
    {
        var y = serie.Length > 24 ? serie[^24..] : serie;
        if (y.TakeLast(12).All(v => v <= 0)) { return "Sin venta"; }
        var con = Array.FindAll(y, v => v > 0);
        var media = con.Average();
        var espaciada = (double)y.Length / con.Length >= 1.32;
        var cambia = con.Average(v => (v - media) * (v - media)) / (media * media) >= .49;
        return (espaciada, cambia) switch { (false, false) => "Pareja", (false, true) => "Cambiante", (true, false) => "De vez en cuando", _ => "Irregular" };
    }

    public static InformeEscenario Hoy(InformeDatos d) => new(d.Cada);

    public static IReadOnlyList<InformeLinea> Calcular(InformeDatos d, InformeEstado? e = null)
    {
        var s = e?.Escenario ?? Hoy(d);
        var fuera = (e?.Fuera ?? []).ToHashSet(StringComparer.Ordinal);
        return d.Articulos.Select(a => Uno(d, a, s)).Select(l => l with
        {
            Cantidad = fuera.Contains(l.A.Codigo) || l.A.Pedido is not null ? 0 : e?.Mano?.TryGetValue(l.A.Codigo, out var m) == true ? Math.Clamp(m, 0, 1_000_000_000m) : l.Sugerida ?? 0
        }).ToList();
    }

    private static InformeLinea Uno(InformeDatos d, InformeArticulo a, InformeEscenario s)
    {
        var entrega = a.Entrega + s.Demora;
        if (a.Metodos.Count == 0) { return new(a, null, "sinp", 0, a.Hay is null ? null : a.Hay + a.Viene, 0, 0, 0, 0, 0, null, null, entrega, 0); }
        var uso = a.Metodos[0];
        var p = s.Ventas == 0 ? uso.P : Array.ConvertAll(uso.P, v => v * (1 + s.Ventas / 100d));
        var vencera = d.Lotes && a.Lotes.Count > 0 ? PronosticoOtros.Vencera(a.Lotes, p, d.Primero, d.Hoy).Vencera : 0;
        var hay = a.Hay + a.Viene - vencera;
        var r = PronosticoInventario.Reponer(p, d.Primero, d.Hoy, entrega, d.Niveles[a.Importancia], uso.Mes, hay, s.Cada);
        if (a.Contra) { r = r.AContraPedido(); }
        var sinVenta = a.Vendido12 <= 0 || a.Quieto;
        var sugerida = sinVenta && r.Sugerida is not null ? 0 : PronosticoOtros.Redondear(r.Sugerida, a.Empaque, a.Minimo);
        var alcanza = PronosticoSemaforo.Alcanza(hay, p, d.Primero, d.Hoy);
        var estado = sinVenta ? "quieto" : a.Contra ? "contra" : hay is not { } h ? "sinhay" : h <= 0 ? "agotado" : (double)h < r.MientrasLlega ? "corto"
            : sugerida > 0 ? "pedir" : d.Sobra is { } x && alcanza > x ? "sobra" : "bien";
        return new(a, uso, estado, r.AlMes, hay, vencera, r.MientrasLlega, r.EntrePedidos, r.Reserva, r.PuntoPedido, sugerida, alcanza, entrega, 0);
    }

    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    /// <summary>El informe en un solo archivo HTML, que se abre sin internet y sin entrar a ECOREX.</summary>
    /// <param name="enPantalla">Dentro de ECOREX: con los botones que guardan, descargan y aprueban.</param>
    /// <param name="puedeEditar">Puede cambiar el modelo y aprobar compras.</param>
    public static string Html(InformeDatos d, InformeEstado? e = null, bool enPantalla = false, bool puedeEditar = false)
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Ecorex.Application.Pronosticos.informe-compra.html")!;
        using var r = new StreamReader(s);
        // El serializador escapa < > y &: ningun nombre puede cerrar el script.
        var json = JsonSerializer.Serialize(new { d, e, enPantalla, puedeEditar }, Web);
        return r.ReadToEnd().Replace("\"@@DATOS@@\"", json, StringComparison.Ordinal);
    }

    /// <summary>"Informe de compra - Medicamentos - 2026-12-16".</summary>
    public static string Archivo(InformeDatos d)
    {
        var n = string.Concat(d.Modelo.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' ? c : ' ')).Trim();
        return $"Informe de compra - {(n.Length > 60 ? n[..60].Trim() : n)} - {d.Hoy:yyyy-MM-dd}";
    }
}
