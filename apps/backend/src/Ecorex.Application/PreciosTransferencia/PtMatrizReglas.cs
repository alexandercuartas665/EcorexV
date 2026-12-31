using System.Globalization;
using System.Text.Json.Nodes;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Aviso sobre la matriz. <paramref name="Alta"/>: hay que corregirlo antes de declarar; si no, basta con revisarlo.</summary>
public sealed record PtMatAlerta(bool Alta, string Codigo, string Celda, string Texto);

/// <summary>Una fila de la matriz con lo que miran las reglas, venga del encargo o de la plantilla.</summary>
public sealed record PtMatFila(int Fila, string Tipo, Guid? VinculadoId, string Vinculado, string? TaxId, decimal Monto, decimal? Principal, decimal? Tasa, bool? Deducible, string? Metodo, string? Pli)
{
    /// <summary>Se declaro, con su motivo, que el vinculado no tiene identificacion fiscal.</summary>
    public bool SinId { get; init; }
    public decimal? Saldo { get; init; }
    public int? Naturaleza { get; init; }
}

/// <summary>Lo que el cliente dice por fuera de la matriz y se cruza con ella; null si aun no lo ha enviado.</summary>
public sealed record PtMatCruce(decimal? EgresosEeff, int? VinculadosF1, int? OperacionesF1);

/// <summary>Un dato que el archivo de la matriz trae distinto del formulario.</summary>
public sealed record PtMatAparte(string Campo, string Nombre, string Archivo, string Formulario);

/// <summary>Validaciones de la matriz: V1 estructura, V2 contra los estados financieros, V3 contra el F1 y reglas del 1125. Calculo puro.</summary>
public static class PtMatrizReglas
{
    public static IReadOnlyList<PtMatAlerta> Validar(IReadOnlyList<PtMatFila> filas, PtMatCruce cruce, bool delCliente, PtControl? control = null)
    {
        var x = control ?? PtControl.Base;
        var r = new List<PtMatAlerta>();
        var vistos = new HashSet<(string, string)>();
        foreach (var o in filas)
        {
            // Las columnas de la pantalla de la firma no son las de la plantilla.
            void A(bool alta, string codigo, char col, string texto)
                => r.Add(new PtMatAlerta(alta, codigo, delCliente ? $"{col}{o.Fila}" : col switch { 'A' => $"C{o.Fila}", 'C' => $"D{o.Fila}", 'D' => $"E{o.Fila}", 'E' => $"F{o.Fila}", 'F' => $"I{o.Fila}", _ => $"{col}{o.Fila}" }, texto));
            var tipo = PtSujecion.Tipo(o.Tipo)!;
            if (string.IsNullOrWhiteSpace(o.TaxId) && !o.SinId) { A(true, "RN-PT-31", 'A', $"El vinculado {o.Vinculado} no tiene Tax ID" + (delCliente ? "" : ": escr\u00edbalo o declare que no tiene identificaci\u00f3n fiscal (Vinculados)")); }
            if (o.Monto <= 0) { A(true, "V1", 'C', "El monto debe ser mayor que cero"); }
            if (!vistos.Add((Quien(o), o.Tipo))) { A(false, "V1", 'A', $"Repite vinculado y tipo {o.Tipo}"); }
            if (tipo.EsPrestamo)
            {
                if (o.Principal is not > 0) { A(true, "R1125-05", 'D', "Pr\u00e9stamo sin principal (casilla 67)"); }
                if (o.Tasa > x.TasaAlerta || o.Tasa < 0.001m) { A(false, "RN-PT-51", 'E', $"Tasa {o.Tasa:0.####} %: posible error de escala"); }
                if (o.Deducible != false) // un egreso no deducible no lleva las casillas 67 a 86
                {
                    if (o.Saldo is null) { A(true, "R1125-05", 'H', "Pr\u00e9stamo sin el saldo del principal a 31 de diciembre (casilla 68)"); }
                    if (o.Tasa is null) { A(true, "R1125-05", 'E', "Pr\u00e9stamo sin la tasa pactada (casillas 71 a 74)"); }
                }
                if (o.Principal > 0 && o.Monto > o.Principal) { A(false, "R1125-05", 'C', "El monto de un pr\u00e9stamo es el inter\u00e9s del a\u00f1o, no el principal: aqu\u00ed lo supera"); }
            }
            if (tipo.Naturaleza == PtNaturaleza.Egreso && o.Deducible is null) { A(true, "R1125-03", 'F', "Egreso sin indicar si se pidi\u00f3 como costo o deducci\u00f3n en renta (casilla 66)"); }
            if (tipo.Naturaleza == PtNaturaleza.NoReflejada && o.Naturaleza is null) { A(true, "R1125-01", 'I', $"Tipo {o.Tipo} sin la naturaleza de la operaci\u00f3n (casilla 64: cr\u00e9dito o d\u00e9bito)"); }
            if (tipo.Naturaleza != PtNaturaleza.NoReflejada && o.Naturaleza is not null) { A(true, "R1125-02", 'I', "La naturaleza (casilla 64) solo va en los tipos 61 a 63"); }
            if (delCliente) { continue; } // el metodo lo pone la firma
            if (tipo.Naturaleza == PtNaturaleza.Egreso && o.Deducible == false && (o.Metodo is not null || o.Pli is not null)) { A(true, "R1125-04", 'G', "Egreso no solicitado como deducci\u00f3n: el m\u00e9todo y el indicador van vac\u00edos"); }
            if (o.Metodo == "PC" && o.Pli is not null) { A(true, "R1125-06", 'G', "Con PC el indicador debe quedar vac\u00edo"); }
            if (o.Deducible != false && o.Metodo is not (null or "PC" or "PU") && o.Pli is null) { A(true, "R1125-07", 'G', $"Con {o.Metodo} falta el indicador"); }
        }
        var egresos = Total(filas, PtNaturaleza.Egreso);
        if (cruce.EgresosEeff is > 0 and decimal eeff && Math.Abs(egresos - eeff) > eeff * x.ToleranciaEeff / 100)
        {
            r.Add(new PtMatAlerta(false, "V2", "Total egresos", $"Los egresos con vinculados de la matriz ({PtEncargosService.Pesos(egresos)}) difieren de los estados financieros ({PtEncargosService.Pesos(eeff)})"));
        }
        // Solo los que tienen operaciones: al recargar la matriz puede quedar en el encargo un vinculado sin ninguna.
        var vinculados = filas.Select(Quien).Distinct().Count();
        if (cruce.VinculadosF1 is int nv && nv != vinculados) { r.Add(new PtMatAlerta(false, "V3", "F1 2.12", $"El F1 declara {nv} vinculado(s) con operaciones y la matriz tiene {vinculados}")); }
        if (cruce.OperacionesF1 is int no && no != filas.Count) { r.Add(new PtMatAlerta(false, "V3", "F1 2.12", $"El F1 declara {no} operaci\u00f3n(es) y la matriz tiene {filas.Count}")); }
        return r;
        static string Quien(PtMatFila o) => o.VinculadoId?.ToString() ?? o.Vinculado.Trim().ToUpperInvariant();
    }

    /// <summary>Dato interno de la MAT: las cifras de las hojas 05 y 10 del archivo cargado, entren o no al formulario.</summary>
    public const string CifrasArchivo = "cifrasArchivo";
    private const string Otros = "otrosIngresos";
    private const string Formulario = "Formulario de la matriz del cliente";

    public static JsonObject DelArchivo(PtMatLibro libro)
    {
        static string N(decimal n) => n.ToString("0", CultureInfo.InvariantCulture);
        var r = new JsonObject();
        foreach (var (campo, n) in libro.Cuadre) { r[campo] = N(n); }
        if (libro.OtrosIngresos.Count > 0) { r[Otros] = new JsonArray([.. libro.OtrosIngresos.Select(x => new JsonObject { ["concepto"] = x.Concepto, ["monto"] = N(x.Monto) })]); }
        return r;
    }

    /// <summary>Lo que el archivo cargado trae distinto del formulario; el formulario es el que manda.</summary>
    public static IReadOnlyList<PtMatAparte> Aparte(PtFormDef def, JsonObject datos, JsonObject? archivo = null)
    {
        if ((archivo ?? datos[CifrasArchivo] as JsonObject) is not { } a) { return []; }
        static string Ver(decimal? n) => n is decimal x ? PtEncargosService.Pesos(x) : "sin dato";
        var r = new List<PtMatAparte>();
        foreach (var (campo, nombre) in PtMatrizExcel.Cuadre)
        {
            if (Cifra(a, campo) is decimal n && Cifra(datos, campo) is var suyo && n != (suyo ?? 0)) { r.Add(new(campo, def.Campo(campo)?.Nombre ?? nombre, Ver(n), Ver(suyo))); }
        }
        var (del, mio) = (Conceptos(a), Conceptos(datos));
        if (del.Count > 0 && !Claves(del).SequenceEqual(Claves(mio))) { r.Add(new(Otros, def.Campo(Otros)?.Nombre ?? Otros, Suma(del), Suma(mio))); }
        return r;

        static List<(string Concepto, decimal Monto)> Conceptos(JsonObject d) => PtFormReglas.Filas(d, Otros)
            .Select(f => ((f.GetValueOrDefault("concepto") ?? "").Trim(), PtEncargosService.TryPesos(f.GetValueOrDefault("monto"), out var n) ? n : 0)).Where(x => x.Item1.Length > 0).ToList();
        static IEnumerable<(string, decimal)> Claves(List<(string Concepto, decimal Monto)> l) => l.Select(x => (x.Concepto.ToUpperInvariant(), x.Monto)).Order();
        static string Suma(List<(string Concepto, decimal Monto)> l) => l.Count == 0 ? "sin dato"
            : $"{PtEncargosService.Pesos(l.Sum(x => x.Monto))} ({string.Join("; ", l.Take(3).Select(x => $"{x.Concepto}: {PtEncargosService.Pesos(x.Monto)}"))}{(l.Count > 3 ? "; ..." : "")})";
    }

    private static decimal? Cifra(JsonObject d, string campo) => PtFormReglas.Texto(d, campo) is { Length: > 0 } t && PtEncargosService.TryPesos(t, out var n) ? n : null;

    /// <summary>De donde sale una cifra del formulario. Solo se cita el archivo si dice lo mismo.</summary>
    public static (string Fuente, bool EnArchivo) Fuente(JsonObject? archivo, string campo, decimal n)
        => archivo is null ? (Formulario, false)
            : Cifra(archivo, campo) is not decimal a ? ($"{Formulario} (el archivo no trae esta cifra)", false)
            : a == n ? ("Hoja 10 de la matriz del cliente", true) : ($"{Formulario} (el archivo trae {PtEncargosService.Pesos(a)})", false);

    public static decimal Total(IEnumerable<PtMatFila> filas, PtNaturaleza n) => filas.Where(o => PtSujecion.Tipo(o.Tipo)?.Naturaleza == n).Sum(o => o.Monto);

    public static IReadOnlyList<PtMatFila> Filas(PtEncargo e)
    {
        var v = e.Vinculados.ToDictionary(x => x.Id);
        return e.Operaciones.Where(o => !o.IsDeleted).OrderBy(o => o.Orden).ThenBy(o => o.Id)
            .Select((o, i) => new PtMatFila(i + 2, o.Tipo, o.VinculadoId, v.GetValueOrDefault(o.VinculadoId)?.Nombre ?? "-", v.GetValueOrDefault(o.VinculadoId)?.TaxId, o.Monto, o.Principal, o.Tasa, o.Deducible, o.Metodo, o.Pli)
            { SinId = v.GetValueOrDefault(o.VinculadoId) is { } x && Pt1125.DeclaradoSinId(x), Saldo = o.Saldo, Naturaleza = o.Naturaleza }).ToList();
    }

    /// <summary>Solo cruza lo que el cliente ya envio: un borrador suyo no genera avisos a la firma.</summary>
    /// <param name="hoja">Hoja de datos del encargo: con la matriz ya aceptada manda ella, porque la firma pudo corregirla.</param>
    public static PtMatCruce Cruce(IReadOnlyCollection<PtFormulario> formularios, IEnumerable<PtEncargoCifra>? hoja = null)
    {
        var c = DelCliente(formularios);
        return formularios.Any(f => f is { Clave: PtForm.MAT, Estado: PtFormEstado.Enviado }) ? c
            : c with { EgresosEeff = hoja?.FirstOrDefault(x => x.Clave == PtCifra.EgresosVinculados)?.Valor ?? c.EgresosEeff };
    }

    private static PtMatCruce DelCliente(IEnumerable<PtFormulario> formularios)
    {
        var d = formularios.Where(f => f.Estado is PtFormEstado.Enviado or PtFormEstado.Aceptado).ToDictionary(f => f.Clave, f => PtFormReglas.Leer(f.DatosJson));
        string T(PtForm k, string campo) => d.TryGetValue(k, out var x) ? PtFormReglas.Texto(x, campo) : string.Empty;
        int? N(string campo) => int.TryParse(T(PtForm.F1, campo), out var n) && n > 0 ? n : null;
        return new PtMatCruce(PtEncargosService.TryPesos(T(PtForm.MAT, "egresosVinc"), out var eeff) && eeff > 0 ? eeff : null, N("nVinc"), N("nOps"));
    }
}
