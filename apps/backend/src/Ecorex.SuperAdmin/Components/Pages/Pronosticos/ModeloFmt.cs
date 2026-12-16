using System.Globalization;
using System.Text;
using Ecorex.Application.Pronosticos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.AspNetCore.Components;

namespace Ecorex.SuperAdmin.Components.Pages.Pronosticos;

/// <summary>Textos, colores y dibujos de los modelos (ADR-0234). Las ilustraciones salen de la maqueta aprobada.</summary>
public static class ModeloFmt
{
    public sealed record TipoInfo(PronosticoTipo Tipo, string Nombre, string Descripcion, string Arte, string Tono, bool Listo);

    public static readonly IReadOnlyList<TipoInfo> Tipos =
    [
        new(PronosticoTipo.Inventario, "Inventario", "Qu\u00e9 comprar, cu\u00e1nto y cu\u00e1ndo, art\u00edculo por art\u00edculo.", "inv", "blue", true),
        new(PronosticoTipo.Presupuesto, "Presupuesto", "Cu\u00e1nto entrar\u00e1 y saldr\u00e1 el pr\u00f3ximo a\u00f1o, rubro por rubro.", "pre", "green", true),
        new(PronosticoTipo.Redes, "Redes sociales", "Qu\u00e9 formato conviene publicar y a cu\u00e1nta gente llegar\u00eda.", "red", "violet", true),
        new(PronosticoTipo.Produccion, "Producci\u00f3n", "Cu\u00e1nto fabricar y si la capacidad alcanza, l\u00ednea por l\u00ednea.", "pro", "amber", true),
        new(PronosticoTipo.Ropa, "Inventario de ropa", "Qu\u00e9 reponer por talla y qu\u00e9 rebajar antes de que pase la temporada.", "inv", "rose", true),
        new(PronosticoTipo.Ferreteria, "Inventario de ferreter\u00eda", "Cu\u00e1ntas cajas o bultos pedir y qu\u00e9 dinero est\u00e1 quieto en la bodega.", "inv", "amber", true),
        new(PronosticoTipo.Medicamentos, "Inventario de medicamentos", "Qu\u00e9 pedir sin que falte lo vital y qu\u00e9 se vencer\u00eda antes de venderse.", "inv", "violet", true)
    ];

    /// <summary>Como se le dice a cada fila segun el tipo: rubro, formato, producto...</summary>
    public static (string Uno, string Varios) Fila(PronosticoTipo t) => t switch
    {
        PronosticoTipo.Presupuesto => ("rubro", "rubros"),
        PronosticoTipo.Redes => ("formato", "formatos"),
        PronosticoTipo.Produccion or PronosticoTipo.Ferreteria => ("producto", "productos"),
        PronosticoTipo.Medicamentos => ("medicamento", "medicamentos"),
        _ => ("art\u00edculo", "art\u00edculos")
    };

    /// <summary>La importancia como se dice en cada negocio: en farmacia, vital, esencial o no esencial.</summary>
    public static string Importancia(PronosticoTipo t, string abc) => t == PronosticoTipo.Medicamentos
        ? abc switch { "A" => "Vital", "B" => "Esencial", _ => "No esencial" }
        : abc;

    /// <summary>Un porcentaje con signo: +5,2% o -3%.</summary>
    public static string Pct(double? v) => v is not { } x ? "" : (x > 0 ? "+" : "") + x.ToString("0.#", PronosticoFmt.Co) + "%";

    public static TipoInfo Tipo(PronosticoTipo t) => Tipos.First(x => x.Tipo == t);

    public static (string Texto, string Tono, string Icono) Estado(PronosticoCorridaEstado e) => e switch
    {
        PronosticoCorridaEstado.EnCola => ("En espera", "t-blue", "clock"),
        PronosticoCorridaEstado.Calculando => ("Calculando", "t-blue", "repeat"),
        PronosticoCorridaEstado.Lista => ("Completado", "t-green", "check"),
        PronosticoCorridaEstado.ConAvisos => ("Con advertencias", "t-amber", "alert"),
        PronosticoCorridaEstado.Fallida => ("Fallido", "t-rose", "x"),
        PronosticoCorridaEstado.TiempoAgotado => ("Se pas\u00f3 del tiempo", "t-rose", "clock"),
        _ => ("Cancelado", "t-slate", "x")
    };

    // ---- Numeros y fechas ----

    /// <summary>Una cantidad: con un decimal solo si es peque\u00f1a.</summary>
    public static string Cant(decimal? v) => v is not { } n ? "" : n.ToString(Math.Abs(n) < 10 && n != Math.Truncate(n) ? "0.#" : "#,##0", PronosticoFmt.Co);

    /// <summary>Dinero: "$ 1,2 M" o "$ 12.300".</summary>
    public static string Plata(decimal? v) => v is not { } n ? "" : Math.Abs(n) >= 1_000_000 ? $"$ {(n / 1_000_000).ToString("#,##0.#", PronosticoFmt.Co)} M" : $"$ {n.ToString("#,##0", PronosticoFmt.Co)}";

    /// <summary>Como va en Compras lo que se aprobo. Null: alli lo borraron.</summary>
    public static string EnCompras(RequerimientoEstado? e) => e switch
    {
        null => "Lo quitaron de Compras",
        RequerimientoEstado.ConProveedor => "Con proveedor",
        RequerimientoEstado.EnOrdenCompra => "En orden de compra",
        { } x => x.ToString()
    };

    /// <summary>Cada cuanto se compra, en palabras.</summary>
    public static string CadaCuanto(int dias) => dias switch { 0 => "cuando haga falta", 1 => "todos los d\u00edas", 7 => "cada semana", 30 => "cada mes", _ => $"cada {dias} d\u00edas" };

    public static string Error(double? e) => e is { } v ? v.ToString(v > 999 ? "'m\u00e1s de 999'" : "0", PronosticoFmt.Co) + "%" : "";

    public static string Alcanza(double? d) => d switch
    {
        null => "",
        >= PronosticoSemaforo.MasDeUnAnio => "M\u00e1s de 1 a\u00f1o",
        < 1 => "Nada",
        var n => Math.Floor(n!.Value) is 1 ? "1 d\u00eda" : $"{Math.Floor(n!.Value).ToString("#,##0", PronosticoFmt.Co)} d\u00edas"
    };

    public static string Tardo(TimeSpan? t) => t switch
    {
        null => "",
        { TotalSeconds: < 1 } => "menos de 1 s",
        { TotalSeconds: < 60 } x => $"{x.TotalSeconds:0} s",
        var x => $"{(int)x!.Value.TotalMinutes} min {x.Value.Seconds} s"
    };

    /// <summary>"Hoy, 3:20 p. m.", "Ayer, ..." o la fecha, en la hora de quien mira.</summary>
    public static string Cuando(DateTimeOffset? d, TimeZoneInfo zona)
    {
        if (d is not { } x) { return ""; }
        var l = TimeZoneInfo.ConvertTime(x, zona);
        var hoy = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zona).Date;
        var dia = (l.Date - hoy).Days switch { 0 => "Hoy", -1 => "Ayer", 1 => "Ma\u00f1ana", _ => l.ToString("d MMM yyyy", PronosticoFmt.Co) };
        return $"{dia}, {Hora(l)}";
    }

    public static string Hora(DateTimeOffset l) => l.ToString("h:mm", CultureInfo.InvariantCulture) + (l.Hour < 12 ? " a. m." : " p. m.");

    // ---- Metodos ----

    /// <summary>Cada variante usa el color de su pariente, con rayas: mas colores no se distinguen.</summary>
    public static string Color(string? id) => $"var(--m-{PronosticoMetodos.De(id)?.Color ?? "mm"})";

    public static string Fondo(string? id)
    {
        var c = Color(id);
        return PronosticoMetodos.De(id) is not { } m || m.Color == m.Id ? c
            : $"repeating-linear-gradient({(m.Id is "tsb" or "sari" ? "45deg" : "135deg")},{c} 0 3px,color-mix(in srgb,{c} 35%,var(--surface)) 3px 6px)";
    }

    /// <summary>La linea de una variante va a rayas, para no confundirla con su pariente.</summary>
    public static string? Raya(string? id) => PronosticoMetodos.De(id) is not { } m || m.Color == m.Id ? null : m.Id is "tsb" or "sari" ? "2 5" : "8 5";

    public static string Corto(string? id) => PronosticoMetodos.De(id)?.Corto ?? "";

    // ---- Dibujos ----

    /// <summary>La linea pequena: lo vendido y lo que viene, con su color.</summary>
    public static MarkupString Mini(double[] serie, double[] futuro, string? metodo, int ancho = 130, int alto = 30, bool estirar = false)
    {
        var h = serie.TakeLast(24).ToArray();
        if (h.Length == 0) { return default; }
        var todo = h.Concat(futuro).ToArray();
        double mx = todo.Max(), mn = todo.Min() * 0.7, alcance = mx - mn <= 0 ? 1 : mx - mn;
        string X(int i) => D(2 + (todo.Length == 1 ? 0 : i * (ancho - 4d) / (todo.Length - 1)));
        string Y(double v) => D(alto - 3 - (v - mn) / alcance * (alto - 6));
        string L(IEnumerable<double> v, int desde) => string.Join(' ', v.Select((x, i) => $"{(i == 0 ? "M" : "L")}{X(i + desde)} {Y(x)}"));
        var s = new StringBuilder();
        s.Append($"<svg class=\"mini-l\" {(estirar ? "preserveAspectRatio=\"none\"" : $"width=\"{ancho}\" height=\"{alto}\"")} viewBox=\"0 0 {ancho} {alto}\" aria-hidden=\"true\">");
        if (estirar && futuro.Length > 0) { s.Append($"<rect class=\"fondo\" x=\"{X(h.Length - 1)}\" y=\"0\" width=\"{D(ancho - double.Parse(X(h.Length - 1), CultureInfo.InvariantCulture))}\" height=\"{alto}\"/>"); }
        s.Append($"<path vector-effect=\"non-scaling-stroke\" d=\"{L(h, 0)}\" fill=\"none\" stroke=\"var(--ink-2)\" stroke-width=\"1.7\" stroke-linejoin=\"round\"/>");
        if (futuro.Length > 0) { s.Append($"<path vector-effect=\"non-scaling-stroke\" d=\"{L(futuro.Prepend(h[^1]), h.Length - 1)}\" fill=\"none\" style=\"stroke:{Color(metodo)}\" stroke-width=\"2.2\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>"); }
        return new MarkupString(s.Append("</svg>").ToString());
    }

    internal static string D(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

    public static MarkupString Arte(string clave, string tono)
        => new($"<svg class=\"eqsvg\" viewBox=\"0 0 240 180\" aria-hidden=\"true\" style=\"--acc:var(--t-{tono});--acc-bg:var(--t-{tono}-bg);color:var(--ink)\">{Artes[clave]}</svg>");

    private static readonly Dictionary<string, string> Artes = new()
    {
        ["inv"] = @"<ellipse class=""shadow"" cx=""120"" cy=""166"" rx=""96"" ry=""7""/><path class=""stk"" d=""M30 20v144M30 70h140M30 116h140M30 162h140M170 60v104""/><g class=""caja c1""><rect class=""accb"" x=""42"" y=""136"" width=""30"" height=""26"" rx=""3""/><path class=""fine"" d=""M57 136v9""/></g><g class=""caja c2""><rect class=""bdy2"" x=""78"" y=""142"" width=""26"" height=""20"" rx=""3""/></g><g class=""caja c3""><rect class=""accb"" x=""112"" y=""132"" width=""34"" height=""30"" rx=""3""/><path class=""fine"" d=""M129 132v10""/></g><g class=""caja c4""><rect class=""bdy2"" x=""44"" y=""92"" width=""24"" height=""24"" rx=""3""/></g><g class=""caja c5""><rect class=""accb"" x=""76"" y=""84"" width=""36"" height=""32"" rx=""3""/><path class=""fine"" d=""M94 84v10""/></g><g class=""caja c6""><rect class=""bdy2"" x=""42"" y=""48"" width=""30"" height=""22"" rx=""3""/></g><path class=""accs curva"" pathLength=""1"" d=""M122 104C142 92 152 98 168 78S196 54 216 30""/><path class=""stk pun"" d=""M204 30h13v13"" style=""stroke:var(--acc)""/><circle class=""punto"" r=""4.5"" fill=""var(--acc)""><animateMotion dur=""3.4s"" repeatCount=""indefinite"" path=""M122 104C142 92 152 98 168 78S196 54 216 30""/></circle>",
        ["pre"] = @"<ellipse class=""shadow"" cx=""120"" cy=""166"" rx=""96"" ry=""7""/><path class=""stk"" d=""M32 24v138h180""/><rect class=""bdy2 barra b1"" x=""46"" y=""112"" width=""22"" height=""50"" rx=""3""/><rect class=""bdy2 barra b2"" x=""78"" y=""92"" width=""22"" height=""70"" rx=""3""/><rect class=""bdy2 barra b3"" x=""110"" y=""102"" width=""22"" height=""60"" rx=""3""/><rect class=""accb barra b4"" x=""142"" y=""76"" width=""22"" height=""86"" rx=""3""/><rect class=""accb barra b5"" x=""174"" y=""56"" width=""22"" height=""106"" rx=""3""/><path class=""accs flowd"" d=""M57 96 89 76l32 8 32-28 32-20""/><g class=""moneda""><circle class=""bdy"" cx=""186"" cy=""30"" r=""16""/><path class=""stk"" d=""M191 24c-2-2-9-2-9 2s9 2 9 6-7 4-10 2M186 20v20"" style=""stroke:var(--acc)""/></g>",
        ["red"] = @"<ellipse class=""shadow"" cx=""120"" cy=""168"" rx=""80"" ry=""6""/><rect class=""bdy"" x=""84"" y=""14"" width=""72"" height=""148"" rx=""13""/><path class=""fine"" d=""M110 22h20""/><rect class=""accb"" x=""93"" y=""34"" width=""54"" height=""48"" rx=""6""/><path class=""stk"" d=""M112 49v18l16-9z"" style=""fill:var(--surface)""/><path class=""fine"" d=""M94 94h40M94 104h26""/><rect class=""barra2 d1"" x=""96"" y=""128"" width=""8"" height=""22"" rx=""2""/><rect class=""barra2 d2"" x=""110"" y=""122"" width=""8"" height=""28"" rx=""2""/><rect class=""barra2 d3"" x=""124"" y=""116"" width=""8"" height=""34"" rx=""2""/><rect class=""barra2 d4"" x=""138"" y=""112"" width=""8"" height=""38"" rx=""2""/><g class=""cora k1""><path d=""M0 4C-6-4-14 2-8 9L0 16 8 9C14 2 6-4 0 4Z"" transform=""translate(182 96)""/></g><g class=""cora k2""><path d=""M0 4C-6-4-14 2-8 9L0 16 8 9C14 2 6-4 0 4Z"" transform=""translate(204 112) scale(.75)""/></g><g class=""cora k3""><path d=""M0 4C-6-4-14 2-8 9L0 16 8 9C14 2 6-4 0 4Z"" transform=""translate(190 120) scale(.6)""/></g><path class=""fine"" d=""M84 60 46 42M84 96H40M84 126l-34 20""/><circle class=""bdy2 nodo"" cx=""40"" cy=""38"" r=""11""/><circle class=""accb nodo d2"" cx=""30"" cy=""96"" r=""13""/><circle class=""bdy2 nodo d3"" cx=""42"" cy=""150"" r=""10""/>",
        ["pro"] = @"<ellipse class=""shadow"" cx=""120"" cy=""168"" rx=""100"" ry=""6""/><rect class=""bdy2"" x=""18"" y=""128"" width=""204"" height=""22"" rx=""11""/><g class=""spin-slow""><circle class=""bdy"" cx=""32"" cy=""139"" r=""7""/><path class=""fine"" d=""M32 132v14""/></g><g class=""spin-slow""><circle class=""bdy"" cx=""120"" cy=""139"" r=""7""/><path class=""fine"" d=""M120 132v14""/></g><g class=""spin-slow""><circle class=""bdy"" cx=""208"" cy=""139"" r=""7""/><path class=""fine"" d=""M208 132v14""/></g><g class=""banda""><path class=""accb"" d=""M26 128v-22q0-5 4-8v-8h12v8q4 3 4 8v22z""/><path class=""accb"" d=""M86 128v-22q0-5 4-8v-8h12v8q4 3 4 8v22z""/><path class=""accb"" d=""M146 128v-22q0-5 4-8v-8h12v8q4 3 4 8v22z""/></g><g class=""prensa""><path class=""stk"" d=""M126 16v40""/><rect class=""bdy2"" x=""106"" y=""54"" width=""40"" height=""20"" rx=""4""/></g><rect class=""bdy"" x=""92"" y=""8"" width=""68"" height=""18"" rx=""5""/><circle class=""acc blink"" cx=""104"" cy=""17"" r=""3""/><g class=""spin"" style=""--spd:4s""><circle class=""bdy2"" cx=""198"" cy=""50"" r=""19""/><path class=""stk"" d=""M198 25v9M198 66v9M173 50h9M214 50h9M180 32l7 7M209 61l7 7M216 32l-7 7M187 61l-7 7""/><circle class=""accb"" cx=""198"" cy=""50"" r=""7""/></g>",
        ["nuevo"] = @"<rect class=""fine"" x=""60"" y=""36"" width=""120"" height=""108"" rx=""20"" stroke-dasharray=""6 7""/><path class=""accs"" d=""M120 68v44M98 90h44"" style=""stroke:var(--ink-3)""/>"
    };
}
