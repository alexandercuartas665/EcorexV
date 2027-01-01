using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Lo que el sistema sabe del encargo: llena los campos previos y las cifras que la firma habia estimado.</summary>
public sealed record PtFormContexto(string Cliente, string Nit, string? Actividad, string? Contacto, bool Grupo, string? Matriz,
    IReadOnlyList<string> TiposOperacion, int Vinculados, decimal Ingresos, decimal Patrimonio, decimal Consolidados, decimal Uvt, decimal TopeCbc)
{
    public PtControl Control { get; init; } = PtControl.Base;
    /// <summary>Ano de <see cref="Uvt"/> cuando no es la del ano gravable; null si lo es.</summary>
    public int? AnioUvt { get; init; }
    private static readonly string[] Servicio = ["04", "05", "33", "34", "36"];
    private static readonly string[] Intangible = ["25", "26", "54", "55"];

    public bool Prestamos => TiposOperacion.Any(t => PtSujecion.Tipo(t)?.EsPrestamo == true);
    public bool Servicios => TiposOperacion.Any(Servicio.Contains);
    public bool Intangibles => TiposOperacion.Any(Intangible.Contains);

    /// <summary>Por que un formulario no aplica segun los datos del encargo; null si aplica.</summary>
    public string? NoAplica(PtForm k) => k switch
    {
        PtForm.F5 when !Servicios && !Intangibles => "No hay operaciones de servicios ni de intangibles con vinculados en el a\u00f1o",
        PtForm.F6 when !Grupo => "La entidad no pertenece a un grupo multinacional",
        _ => null,
    };

    private static string SiNo(bool b) => b ? PtFormCatalogo.Si : PtFormCatalogo.No;

    public string? Previo(PtForm k, string campo) => (k, campo) switch
    {
        (PtForm.F1, "razon") => Cliente,
        (PtForm.F1, "nit") => Nit,
        (PtForm.F1, "dv") => PtCalendario.DigitoVerificacion(Nit)?.ToString(CultureInfo.InvariantCulture),
        (PtForm.F1, "actividad") => Actividad,
        (PtForm.F1, "contacto") => Contacto,
        (PtForm.F4, "prestamos") => SiNo(Prestamos),
        (PtForm.F5, "servicios") => SiNo(Servicios),
        (PtForm.F5, "intangibles") => SiNo(Intangibles),
        (PtForm.F6, "grupo") => SiNo(Grupo),
        (PtForm.F6, "matriz") => Matriz,
        _ => null,
    };

    /// <summary>Cifra que la firma ya tenia, en el formato del campo; null si no hay.</summary>
    public string? Estimado(PtForm k, string campo) => (k, campo) switch
    {
        (PtForm.F1, "nVinc") => Num(Vinculados),
        (PtForm.F1, "nOps") => Num(TiposOperacion.Count),
        (PtForm.F6, "ingresosConsol") when Consolidados > 0 => Num(Consolidados),
        (PtForm.MAT, "ingresos") => Num(Ingresos),
        (PtForm.MAT, "patrimonio") => Num(Patrimonio),
        _ => null,
    };

    private static string Num(decimal n) => n.ToString("0", CultureInfo.InvariantCulture);
}

public sealed record PtRiesgosResumen(int N, decimal Inherente, decimal Residual, string Familia, int Incompletos, int SinResponder);

/// <summary>Validacion, visibilidad y calculos de los formularios de captura. Calculo puro: ni base de datos ni usuario.</summary>
public static partial class PtFormReglas
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");
    private const int MaxFilas = 200;
    /// <summary>Dato interno de la MAT: hojas de la plantilla que leyo el sistema.</summary>
    public const string HojasLeidas = "hojasLeidas";

    // ============================================== Lectura ==============================================

    public static JsonObject Leer(string? json)
    {
        try { return JsonNode.Parse(string.IsNullOrWhiteSpace(json) ? "{}" : json) as JsonObject ?? []; }
        catch (JsonException) { return []; }
    }

    /// <summary>Respuestas guardadas mas los campos previos que nadie ha tocado.</summary>
    public static JsonObject Datos(PtFormDef def, string? json, PtFormContexto x)
    {
        var d = Leer(json);
        foreach (var c in def.Campos.Where(c => c.Previo && !d.ContainsKey(c.Clave)))
        {
            if (x.Previo(def.Clave, c.Clave) is { Length: > 0 } v) { d[c.Clave] = v; }
        }
        return d;
    }

    public static string Texto(JsonObject d, string campo) => d[campo] is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : string.Empty;

    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Filas(JsonObject d, string campo) => d[campo] is not JsonArray xs ? []
        : xs.OfType<JsonObject>().Select(o => (IReadOnlyDictionary<string, string>)o.ToDictionary(p => p.Key, _ => _.Value is JsonValue v && v.TryGetValue<string>(out var s) ? s.Trim() : string.Empty)).ToList();

    public static IReadOnlyList<string> Marcadas(JsonObject d, string campo) => d[campo] is JsonArray xs ? xs.OfType<JsonValue>().Select(v => v.TryGetValue<string>(out var s) ? s : "").Where(s => s.Length > 0).ToList() : [];

    public static bool Vacio(JsonObject d, PtCampo c) => c.Tipo switch
    {
        PtCampoTipo.Tabla => Filas(d, c.Clave).All(f => f.Values.All(string.IsNullOrEmpty)),
        PtCampoTipo.Varias => Marcadas(d, c.Clave).Count == 0,
        PtCampoTipo.Matriz => Resumen(d).N == 0,
        _ => Texto(d, c.Clave).Length == 0,
    };

    public static bool Visible(PtFormDef def, JsonObject d, PtCampo c)
        => c.Si is not { } si || (Texto(d, si.Campo) == si.Valor && (def.Campo(si.Campo) is not { } padre || Visible(def, d, padre)));

    public static IEnumerable<PtCampo> Visibles(PtFormDef def, JsonObject d) => def.Campos.Where(c => Visible(def, d, c));

    /// <summary>La certificacion del bloque 10 se exige cuando la deuda pasa la relacion del art. 118-1 ET, o siempre si la firma lo eligio.</summary>
    public static bool Obligatorio(PtFormDef def, JsonObject d, PtCampo c, PtControl? x = null)
        => c.Obligatorio || (c.FilaCompleta && (x ?? PtControl.Base).FilasCompletas) || (def.Clave == PtForm.F4 && c.Clave == "cert118" && ((x ?? PtControl.Base).Criterio is var cr && (cr.Cert118Siempre || Relacion(d) > cr.Relacion118)));

    /// <summary>Valor de un campo como texto comparable: vacio y ausente son lo mismo.</summary>
    public static string Valor(JsonObject d, PtCampo c) => Vacio(d, c) ? string.Empty : d[c.Clave]!.ToJsonString();

    /// <summary>Huella de un valor: dice si cambio sin guardar una copia.</summary>
    public static string Huella(JsonObject d, PtCampo c) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Valor(d, c))));

    /// <summary>Campos que cambiaron entre dos versiones, incluidas las brechas declaradas.</summary>
    public static IReadOnlyList<PtCampo> Cambios(PtFormDef def, JsonObject antes, JsonObject brechasAntes, JsonObject ahora, JsonObject brechasAhora)
        => def.Campos.Where(c => c.Tipo != PtCampoTipo.Calculo && (Valor(antes, c) != Valor(ahora, c) || Texto(brechasAntes, c.Clave) != Texto(brechasAhora, c.Clave))).ToList();

    // ============================================== Entrada ==============================================

    /// <summary>
    /// Revisa la forma de un valor antes de guardarlo: tipo, opciones, columnas y tamano. Un dato mal escrito (una tasa, un NIT)
    /// si se guarda: el error se le muestra al cliente y le impide enviar.
    /// </summary>
    public static (JsonNode? Valor, string? Error) Normalizar(PtCampo c, JsonNode? v)
    {
        static (JsonNode?, string?) Mal(string m) => (null, m);
        static string? S(JsonNode? n) => n is null ? "" : n is JsonValue x && x.TryGetValue<string>(out var s) ? s.Trim() : null;
        switch (c.Tipo)
        {
            case PtCampoTipo.Calculo: return Mal("Ese campo lo calcula el sistema");
            case PtCampoTipo.Archivo: return Mal("Ese campo se llena adjuntando el archivo");
            case PtCampoTipo.Varias:
                if (v is not JsonArray marcas || marcas.Any(m => !c.Opciones.Contains(S(m)))) { return Mal("Opci\u00f3n desconocida"); }
                return (new JsonArray(c.Opciones.Where(o => marcas.Any(m => S(m) == o)).Select(o => (JsonNode?)o).ToArray()), null);
            case PtCampoTipo.Tabla:
                if (v is not JsonArray filas || filas.Any(f => f is not JsonObject)) { return Mal("Tabla con formato desconocido"); }
                if (filas.Count > MaxFilas) { return Mal($"La tabla admite hasta {MaxFilas} filas"); }
                var limpia = new JsonArray();
                foreach (var f in filas.OfType<JsonObject>())
                {
                    var n = new JsonObject();
                    foreach (var col in c.Columnas)
                    {
                        if (S(f[col.Clave]) is not { Length: <= 300 } s) { return Mal($"{col.Nombre}: hasta 300 caracteres"); }
                        n[col.Clave] = s;
                    }
                    limpia.Add((JsonNode)n);
                }
                return (limpia, null);
            case PtCampoTipo.Matriz:
                if (v is not JsonObject m0) { return Mal("Matriz con formato desconocido"); }
                var r = new JsonObject();
                foreach (var (id, fila) in m0)
                {
                    if (PtFormCatalogo.Riesgos.All(x => x.Id != id) || fila is not JsonObject o) { return Mal("Riesgo desconocido"); }
                    var (aplica, prob, imp, ctrl) = (S(o["aplica"]), S(o["prob"]), S(o["imp"]), S(o["ctrl"]));
                    if (aplica is not ("" or PtFormCatalogo.Si or PtFormCatalogo.No)) { return Mal("Respuesta desconocida"); }
                    if (aplica == "") { continue; }
                    if (aplica == PtFormCatalogo.No) { r[id] = new JsonObject { ["aplica"] = aplica }; continue; }
                    if (!Nota(prob) || !Nota(imp) || (ctrl != "" && !PtFormCatalogo.Controles.Contains(ctrl))) { return Mal("La probabilidad y el impacto van de 1 a 5"); }
                    r[id] = new JsonObject { ["aplica"] = aplica, ["prob"] = prob, ["imp"] = imp, ["ctrl"] = ctrl };
                }
                return (r, null);
            default:
                var max = c.Tipo == PtCampoTipo.Parrafo ? 5000 : 300;
                if (S(v) is not string t) { return Mal("Valor con formato desconocido"); }
                if (t.Length > max) { return Mal($"{c.Nombre}: hasta {max} caracteres"); }
                return c.Tipo == PtCampoTipo.Lista && t.Length > 0 && !c.Opciones.Contains(t) ? Mal("Opci\u00f3n desconocida") : (JsonValue.Create(t), null);
        }
        static bool Nota(string? s) => s is "" or "1" or "2" or "3" or "4" or "5";
    }

    // ============================================== Validacion ==============================================

    /// <summary>Errores que impiden enviar y aceptar. <paramref name="brechas"/>: campos con brecha y si la firma la rechazo.</summary>
    public static IReadOnlyDictionary<string, string> Validar(PtFormDef def, JsonObject d, IReadOnlyDictionary<string, PtBrechaEstado> brechas, PtControl? x = null)
    {
        var r = new Dictionary<string, string>();
        foreach (var c in Visibles(def, d).Where(c => c.Tipo != PtCampoTipo.Calculo))
        {
            if (Error(def, d, c, brechas, x ?? PtControl.Base) is string e) { r[c.Clave] = e; }
        }
        return r;
    }

    /// <summary>Por que no se puede enviar, con lo que falta. La matriz de riesgos es un solo campo: se cuentan sus riesgos.</summary>
    public static string NoSePuedeEnviar(PtFormDef def, JsonObject d, IReadOnlyDictionary<string, string> errores)
    {
        var partes = new List<string>();
        var campos = errores.Keys.Select(k => def.Campo(k)).OfType<PtCampo>().ToList();
        if (campos.Any(c => c.Tipo == PtCampoTipo.Matriz))
        {
            var r = Resumen(d);
            if (r.SinResponder > 0) { partes.Add($"{(r.SinResponder == 1 ? "Falta 1 riesgo" : $"Faltan {r.SinResponder} riesgos")} por responder: marque S\u00ed o No en cada uno"); }
            if (r.Incompletos > 0) { partes.Add($"{(r.Incompletos == 1 ? "Hay 1 riesgo marcado" : $"Hay {r.Incompletos} riesgos marcados")} \"S\u00ed\" sin probabilidad o impacto"); }
        }
        var otros = campos.Where(c => c.Tipo != PtCampoTipo.Matriz).ToList();
        if (otros.Count > 0) { partes.Add($"{(otros.Count == 1 ? "Hay 1 campo" : $"Hay {otros.Count} campos")} por completar o corregir: {string.Join(", ", otros.Take(3).Select(c => c.Nombre))}{(otros.Count > 3 ? "\u2026" : "")}"); }
        return $"No se puede enviar. {string.Join(". ", partes)}";
    }

    /// <summary>Por que la firma no puede aceptarlo: lo que falta y, aparte, lo que esta escrito pero mal, con su causa.</summary>
    public static string NoSePuedeAceptar(PtFormDef def, JsonObject d, IReadOnlyDictionary<string, string> errores)
    {
        var campos = errores.Select(e => (Campo: def.Campo(e.Key), e.Value)).Where(e => e.Campo is not null).ToList();
        var faltan = campos.Where(e => e.Campo!.Tipo == PtCampoTipo.Matriz || Vacio(d, e.Campo)).Select(e => e.Campo!.Nombre).ToList();
        var partes = new List<string>();
        if (faltan.Count > 0) { partes.Add($"{(faltan.Count == 1 ? "falta 1 dato obligatorio" : $"faltan {faltan.Count} datos obligatorios")} ({string.Join(", ", faltan.Take(3))}{(faltan.Count > 3 ? "\u2026" : "")}) (RN-PT-40)"); }
        partes.AddRange(campos.Where(e => !faltan.Contains(e.Campo!.Nombre)).Take(3).Select(e => $"\"{e.Campo!.Nombre}\": {char.ToLower(e.Value[0], Co)}{e.Value[1..]}"));
        return string.Join("; ", partes);
    }

    private static string? Error(PtFormDef def, JsonObject d, PtCampo c, IReadOnlyDictionary<string, PtBrechaEstado> brechas, PtControl x)
    {
        if (c.Tipo == PtCampoTipo.Matriz)
        {
            var r = Resumen(d);
            return r.Incompletos > 0 ? $"{r.Incompletos} riesgo(s) marcado(s) \"S\u00ed\" sin probabilidad o impacto"
                : r.SinResponder > 0 && c.Obligatorio ? $"Falta calificar o marcar \"No\" en {r.SinResponder} de {PtFormCatalogo.Riesgos.Count} riesgos" : null;
        }
        if (Vacio(d, c))
        {
            if (!Obligatorio(def, d, c, x)) { return null; }
            if (c.FilaCompleta) { return $"Agregue al menos una fila completa: {string.Join(", ", c.Columnas.Select(k => k.Nombre.ToLower(Co)))}"; }
            return !brechas.TryGetValue(c.Clave, out var b) ? "Obligatorio" : b == PtBrechaEstado.Rechazada ? "La firma no admiti\u00f3 la brecha: adjunte el documento" : null;
        }
        if (c.Tipo == PtCampoTipo.Tabla)
        {
            var n = 0;
            foreach (var f in Filas(d, c.Clave))
            {
                n++;
                if (c.FilaCompleta && x.FilasCompletas && FaltaEnFila(c, f) is string falta) { return $"Fila {n}: falta {falta}"; }
                foreach (var col in c.Columnas)
                {
                    if (f.GetValueOrDefault(col.Clave) is { Length: > 0 } v && Formato(col.Tipo, v, d, x) is string e) { return $"Fila {n}, {col.Nombre}: {char.ToLower(e[0], Co)}{e[1..]}"; }
                }
            }
            return x.SumaExigida ? NoSuma(d, c, x) : null;
        }
        return Formato(c.Tipo, Texto(d, c.Clave), d, x);
    }

    /// <summary>Columnas sin llenar de una fila que ya se empezo; null si esta completa o en blanco.</summary>
    private static string? FaltaEnFila(PtCampo c, IReadOnlyDictionary<string, string> f)
        => c.Columnas.Where(k => f.GetValueOrDefault(k.Clave) is not { Length: > 0 }).Select(k => k.Nombre.ToLower(Co)).ToList() is { Count: > 0 } xs && xs.Count < c.Columnas.Count ? string.Join(", ", xs) : null;

    /// <summary>Lo que esta mal escrito en una celda de una tabla; null si esta bien o vacia.</summary>
    public static string? ErrorCelda(PtColumna col, string v, JsonObject d, PtControl x) => v.Length == 0 ? null : Formato(col.Tipo, v, d, x);

    private static string? Formato(PtCampoTipo tipo, string v, JsonObject d, PtControl x) => tipo switch
    {
        PtCampoTipo.Correo when !CorreoRegex().IsMatch(v) => "Correo inv\u00e1lido",
        PtCampoTipo.Nit when v.Length is < 6 or > 10 || !v.All(char.IsAsciiDigit) => "Solo d\u00edgitos (6 a 10)",
        PtCampoTipo.Dv when PtCalendario.DigitoVerificacion(Texto(d, "nit")) is int dv && v != dv.ToString(CultureInfo.InvariantCulture) => $"DV no corresponde: deber\u00eda ser {dv}",
        PtCampoTipo.Tasa => Decimal(v) is not decimal t ? "N\u00famero inv\u00e1lido" : t > x.TasaAlerta || t < 0.001m ? "Escala sospechosa (x1.000): RN-PT-51" : null,
        PtCampoTipo.Porcentaje when Decimal(v) is not (>= 0 and <= 100) => "Porcentaje entre 0 y 100",
        PtCampoTipo.Pesos when !PtEncargosService.TryPesos(v, out _) => "Solo n\u00fameros",
        PtCampoTipo.Entero when v.Length > 9 || !v.All(char.IsAsciiDigit) => "Entero positivo",
        _ => null,
    };

    /// <summary>Avisos que no impiden enviar: suma distinta de 100 % y relacion deuda / patrimonio.</summary>
    public static IReadOnlyDictionary<string, string> Avisos(PtFormDef def, JsonObject d, PtControl? x = null)
    {
        var r = new Dictionary<string, string>();
        var control = x ?? PtControl.Base;
        var tope = control.Criterio.Relacion118;
        foreach (var c in Visibles(def, d))
        {
            if (NoSuma(d, c, control) is string mal) { r[c.Clave] = mal; }
            if (def.Clave == PtForm.F4 && c.Clave == "ratio118" && Relacion(d) > tope) { r[c.Clave] = $"Supera {PtCriterio.TextoRelacion(tope)}: los intereses del exceso no son deducibles (art. 118-1 ET; RN-PT-73). Adjunte la certificaci\u00f3n del bloque 10."; }
        }
        return r;
    }

    private static string? NoSuma(JsonObject d, PtCampo c, PtControl x) => c.Suma100 is null || Vacio(d, c) || x.Suma100(Suma(d, c)) ? null
        : $"Las participaciones suman {Suma(d, c).ToString("0.##", Co)} %; deben sumar 100 % (RN-PT-46)";

    public static decimal Suma(JsonObject d, PtCampo c) => c.Suma100 is not string col ? 0 : Filas(d, c.Clave).Sum(f => Decimal(f.GetValueOrDefault(col)) ?? 0);

    /// <summary>Porcentaje de obligatorios que ya lleno el cliente. Lo que trae el sistema no cuenta. La matriz de riesgos cuenta por
    /// la parte resuelta: solo esta completa cuando cada riesgo quedo calificado o marcado "No". Un dato con error no cuenta, y con
    /// cualquier error que impida enviar no llega a 100.</summary>
    public static int Avance(PtFormDef def, JsonObject d, IReadOnlyDictionary<string, PtBrechaEstado> brechas, PtControl? x = null)
    {
        var pide = Visibles(def, d).Where(c => c.Tipo != PtCampoTipo.Calculo && !c.Previo && Obligatorio(def, d, c, x)).ToList();
        var errores = Validar(def, d, brechas, x);
        var listos = pide.Sum(c => brechas.TryGetValue(c.Clave, out var b) && b != PtBrechaEstado.Rechazada ? 1m
            : c.Tipo == PtCampoTipo.Matriz ? ParteResuelta(d) : errores.ContainsKey(c.Clave) ? 0m : 1m);
        if (errores.Count == 0 && (pide.Count == 0 || listos == pide.Count)) { return 100; }
        if (pide.Count == 0) { return 99; }
        return Math.Min(99, (int)Math.Round(listos * 100m / pide.Count, MidpointRounding.AwayFromZero));
    }

    private static decimal ParteResuelta(JsonObject d)
    {
        var r = Resumen(d);
        return (PtFormCatalogo.Riesgos.Count - r.SinResponder - r.Incompletos) / (decimal)PtFormCatalogo.Riesgos.Count;
    }

    /// <summary>Campos que lleno el cliente: con cero, el formulario llego solo con el encabezado (RN-PT-40).</summary>
    public static int Propios(PtFormDef def, JsonObject d) => Visibles(def, d).Count(c => c.Tipo != PtCampoTipo.Calculo && !c.Previo && !Vacio(d, c));

    // ============================================== Calculos ==============================================

    public static string Calcular(PtForm k, string campo, JsonObject d, PtFormContexto x)
    {
        switch (k, campo)
        {
            case (PtForm.F2, "resumen"):
                var r = Resumen(d);
                var faltan = r.SinResponder == 0 ? "" : $" \u00b7 faltan {r.SinResponder} por responder";
                return r.N == 0 ? "Sin riesgos calificados" + faltan : $"{r.N} riesgo(s) aplican \u00b7 inherente promedio {Uno(r.Inherente)} \u00b7 residual promedio {Uno(r.Residual)} \u00b7 familia con mayor residual: {r.Familia}{faltan}";
            case (PtForm.F4, "ratio118"):
                return Relacion(d) is decimal n ? $"{n.ToString("0.00", Co)} a 1" : "Falta el patrimonio";
            case (PtForm.F6, "umbral"):
                if (!PtEncargosService.TryPesos(Texto(d, "ingresosConsol"), out var v) || v == 0) { return "Falta el dato de ingresos consolidados"; }
                return SuperaCbc(d, x) ? "Los ingresos consolidados superan el umbral: el grupo presenta informe pa\u00eds por pa\u00eds y la compa\u00f1\u00eda notifica (RN-PT-15)"
                    : $"Los ingresos consolidados equivalen a {(x.Uvt > 0 ? v / x.Uvt : 0).ToString("N0", Co)} UVT{(x.AnioUvt is int a ? $" (con la UVT de {a})" : "")}: por debajo del umbral de {x.TopeCbc.ToString("N0", Co)} UVT, no hay informe pa\u00eds por pa\u00eds";
            case (PtForm.MAT, "hojas"):
                var hojas = Marcadas(d, HojasLeidas);
                return Texto(d, "matrizXls").Length == 0 || hojas.Count == 0 ? "Descargue la plantilla, dilig\u00e9nciela y c\u00e1rguela" : $"{hojas.Count} de {PtMatrizExcel.Hojas.Count} hojas le\u00eddas: {string.Join(", ", PtMatrizExcel.Hojas.Where(h => hojas.Contains(h.Codigo)).Select(h => $"{h.Codigo} {h.Nombre}"))}";
            default: return string.Empty;
        }
    }

    public static bool SuperaCbc(JsonObject d, PtFormContexto x) => PtEncargosService.TryPesos(Texto(d, "ingresosConsol"), out var v) && x.Uvt > 0 && v >= x.TopeCbc * x.Uvt;

    /// <summary>Deuda promedio con vinculados sobre patrimonio liquido, a dos decimales; null si falta el patrimonio o no hay prestamos.</summary>
    public static decimal? Relacion(JsonObject d)
        => Texto(d, "prestamos") == PtFormCatalogo.Si && PtEncargosService.TryPesos(Texto(d, "patrimonioLiq"), out var p) && p > 0 && PtEncargosService.TryPesos(Texto(d, "deudaProm"), out var q)
            ? Math.Round(q / p, 2, MidpointRounding.AwayFromZero) : null;

    /// <summary>Inherente = probabilidad x impacto. Residual = inherente x factor del control.</summary>
    public static (int Inherente, decimal Residual)? Riesgo(JsonObject d, string id)
    {
        if ((d["matriz"] as JsonObject)?[id] is not JsonObject o || Texto(o, "aplica") != PtFormCatalogo.Si) { return null; }
        if (!int.TryParse(Texto(o, "prob"), out var p) || !int.TryParse(Texto(o, "imp"), out var i)) { return null; }
        var factor = Texto(o, "ctrl") switch { "Parcial" => 0.6m, "Fuerte" => 0.3m, _ => 1m };
        return (p * i, Math.Round(p * i * factor, 1, MidpointRounding.AwayFromZero));
    }

    public static PtRiesgosResumen Resumen(JsonObject d)
    {
        var filas = PtFormCatalogo.Riesgos.Where(r => (d["matriz"] as JsonObject)?[r.Id] is JsonObject o && Texto(o, "aplica") == PtFormCatalogo.Si)
            .Select(r => (r.Familia, Calculo: Riesgo(d, r.Id))).ToList();
        var ok = filas.Where(f => f.Calculo is not null).Select(f => (f.Familia, f.Calculo!.Value.Inherente, f.Calculo.Value.Residual)).ToList();
        decimal Prom(Func<(string Familia, int Inherente, decimal Residual), decimal> f) => ok.Count == 0 ? 0 : Math.Round(ok.Average(f), 1, MidpointRounding.AwayFromZero);
        return new PtRiesgosResumen(ok.Count, Prom(f => f.Inherente), Prom(f => f.Residual),
            ok.GroupBy(f => f.Familia).OrderByDescending(g => g.Sum(f => f.Residual)).FirstOrDefault()?.Key ?? "-", filas.Count - ok.Count,
            PtFormCatalogo.Riesgos.Count(r => (d["matriz"] as JsonObject)?[r.Id] is not JsonObject o || Texto(o, "aplica").Length == 0));
    }

    private static string Uno(decimal n) => n.ToString("0.0", Co);

    private static decimal? Decimal(string? s)
        => decimal.TryParse((s ?? string.Empty).Replace(" ", "").Replace("%", "").Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var n) ? n : null;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$")]
    private static partial Regex CorreoRegex();
}
