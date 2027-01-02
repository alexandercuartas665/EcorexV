using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Opciones del ano sobre el final del encargo, por validar con la firma.</summary>
/// <param name="DiasArchivo">Dias entre el cierre y el archivo automatico.</param>
/// <param name="Anios">Anos que se conserva el expediente.</param>
/// <param name="CierreUltima">Cerrar exige que cada acuse sea de la ultima version publicada.</param>
/// <param name="DevolverExigeCambio">Tras devolver la emision hace falta un cambio o una ronda nueva de calidad para aprobarla.</param>
/// <param name="FirmaCarga">El gerente y el socio pueden cargar el acuse en nombre del cliente.</param>
public sealed record PtOpcionesEmision(int DiasArchivo = 30, int Anios = 10, bool CierreUltima = false, bool DevolverExigeCambio = false, bool FirmaCarga = false)
{
    public static PtOpcionesEmision De(PtParametroAnio p) => new(p.DiasParaArchivar ?? 30, p.AniosConservacion ?? 10, p.CierreExigeUltima ?? false, p.DevolverExigeCambio ?? false, p.FirmaCargaAcuse ?? false);
}

/// <summary>Como quedo un hallazgo al emitir una ronda de calidad.</summary>
public sealed record PtHallazgoFoto(Guid Id, string Codigo, PtSeveridad Severidad, PtHallazgoEstado Estado);

/// <summary>Reglas de calidad, emision y acuses. Calculo puro: no toca la base de datos.</summary>
public static class PtEmisionReglas
{
    public const int Capas = 6;
    /// <summary>Capa de consultas externas: solo existe si el encargo tuvo alguna.</summary>
    public const int CapaExterna = 6;
    public const int Repeticiones = 3;
    public const int MinimoAceptar = 20;
    public static readonly TimeSpan VidaEnlace = TimeSpan.FromMinutes(15);
    private const string DeCalidad = "calidad", DeAcuse = "acuse", DeNoAplica = "no aplica";
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    public const string CampoInforme = DeCalidad + " informe", CampoHallazgos = DeCalidad + " hallazgos";
    public const string CampoMatriz = "propiedad del grupo", CampoRespuesta = "respuesta DIAN", CampoSuelto = "para la firma";
    public static string CampoNoAplica(PtObligacion o) => $"{DeNoAplica} {o}";
    public static string CampoAcuse(PtObligacion o) => $"{DeAcuse} {o}";

    /// <summary>Papeles de calidad, acuses y soportes del encargo: estan en el expediente, pero no son insumo del informe local.</summary>
    public static bool Interno(PtArchivo a) => a.Formulario is null && a.Campo is string c && (c.StartsWith(DeCalidad + " ", StringComparison.Ordinal) || c.StartsWith(DeNoAplica + " ", StringComparison.Ordinal) || c == CampoMatriz || c == CampoRespuesta || EsAcuse(a));
    /// <summary>Lo cargo el cliente fuera de los formularios. Nadie lo ha aceptado: no entra solo al documento.</summary>
    public static bool EsSuelto(PtArchivo a) => a.Formulario is null && a.Campo == CampoSuelto;
    public static bool EsRespuesta(PtArchivo a) => a.Formulario is null && a.Campo == CampoRespuesta;
    public static bool EsAcuse(PtArchivo a) => a.Formulario is null && a.Campo?.StartsWith(DeAcuse + " ", StringComparison.Ordinal) == true;

    // ============================================== Textos ==============================================

    /// <summary>El protocolo de la firma solo nombra dos capas.</summary>
    public static string Capa(int? n) => n switch { null => "Sin capa", 4 => "C4 \u00b7 unidad de entidad", CapaExterna => "C6 \u00b7 consultas externas", _ => $"C{n} \u00b7 nombre por definir con la firma" };
    public static string Codigo(PtHallazgo h) => h.Capa is int c ? $"C{c}-{h.Numero}" : "Sin capa";
    public static string Severidad(PtSeveridad s) => s switch { PtSeveridad.A => "A \u00b7 cr\u00edtico", PtSeveridad.B => "B \u00b7 mayor", PtSeveridad.C => "C \u00b7 menor", _ => "D \u00b7 observaci\u00f3n" };
    public static string Tipo(PtHallazgoTipo t) => t switch
    {
        PtHallazgoTipo.CotejoDeclaracion => "Informe local distinto a la declaraci\u00f3n",
        PtHallazgoTipo.Rango => "Rango o tabla de comparables",
        PtHallazgoTipo.Cifra => "Cifra sin fuente",
        PtHallazgoTipo.Residuo => "Residuo en el texto",
        PtHallazgoTipo.Formato => "Formato y presentaci\u00f3n",
        _ => "Insumo incompleto del cliente",
    };
    public static string Estado(PtHallazgoEstado e) => e switch { PtHallazgoEstado.Aceptado => "Aceptado con motivaci\u00f3n", _ => e.ToString() };
    public static bool Resuelto(PtHallazgoEstado e) => e is PtHallazgoEstado.Cerrado or PtHallazgoEstado.Aceptado;

    /// <summary>RN-PT-92.</summary>
    public static PtColor Semaforo(IEnumerable<PtHallazgo> hs)
    {
        var abiertos = hs.Where(h => !Resuelto(h.Estado)).Select(h => h.Severidad).ToHashSet();
        return abiertos.Contains(PtSeveridad.A) ? PtColor.Rojo : abiertos.Contains(PtSeveridad.B) ? PtColor.Amarillo : PtColor.Verde;
    }

    /// <summary>"A 0 - B 1 - C 2 - D 0", sin resolver.</summary>
    public static string Conteo(IEnumerable<PtHallazgo> hs)
    {
        var xs = hs.Where(h => !Resuelto(h.Estado)).ToList();
        return string.Join(" \u00b7 ", Enum.GetValues<PtSeveridad>().Select(s => $"{s} {xs.Count(h => h.Severidad == s)}"));
    }

    // ============================================== Huellas ==============================================

    public static string Sha(string s) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

    /// <summary>Con que se hizo una ronda de calidad: el contenido revisado y como iba cada hallazgo.</summary>
    public static string HuellaRevision(IReadOnlyDictionary<string, string> contenido, IEnumerable<PtHallazgo> hs)
        => Sha(JsonSerializer.Serialize(contenido.Where(x => x.Key is not (Paquete or Arranque or Grupo)).OrderBy(x => x.Key, StringComparer.Ordinal))
            + "\u001e" + string.Join('\u001f', hs.OrderBy(h => h.Id).Select(h => $"{h.Id:N}:{h.Capa}:{h.Severidad}:{h.Estado}")));

    public const string Paquete = "el paquete 1125", Arranque = "el arranque (C-ARR)", Grupo = "los insumos del grupo (C-AM)";

    public static IReadOnlyDictionary<string, string> LeerHuella(string? json) => json is null ? new Dictionary<string, string>() : JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;

    /// <summary>Que cambio entre dos contenidos.</summary>
    public static IReadOnlyList<string> Cambios(IReadOnlyDictionary<string, string> antes, IReadOnlyDictionary<string, string> hoy)
        => antes.Keys.Union(hoy.Keys).Where(k => antes.GetValueOrDefault(k) != hoy.GetValueOrDefault(k)).Order(StringComparer.Ordinal).ToList();

    /// <summary>Cambio de fondo frente a lo publicado: volver a generar el mismo paquete no es una correccion.</summary>
    public static bool Corrige(IReadOnlyDictionary<string, string> publicado, IReadOnlyDictionary<string, string> hoy) => Cambios(publicado, hoy).Any(k => k is not (Paquete or Arranque or Grupo));

    // ============================================== Acuses ==============================================

    public const string PorCorreo = "CORREO";
    /// <summary>Respuesta a un requerimiento: su constancia no es un formulario.</summary>
    public const string Respuesta = "RESP";
    /// <summary>Constancias sin numero de formulario.</summary>
    public static bool SinNumero(string? codigo) => codigo is PorCorreo or Respuesta;

    /// <summary>Que soporte se espera. Null: la notificacion del pais por pais que va dentro del Formulario 120 no lleva acuse aparte.</summary>
    public static (string Codigo, string Nombre)? Formulario(PtObligacion o, bool presenta, bool declara, bool respuesta = false) => respuesta ? (Respuesta, "Constancia de la respuesta al requerimiento de la DIAN") : o switch
    {
        PtObligacion.DI => ("120", "Formulario 120 (declaraci\u00f3n informativa)"),
        PtObligacion.IL => ("1729", "Formato 1729 (informe local)"),
        PtObligacion.IM => ("5231", "Formato 5231 (informe maestro)"),
        _ => presenta ? ("CBC", "Informe pa\u00eds por pa\u00eds") : declara ? null : (PorCorreo, "Constancia del correo de notificaci\u00f3n del pa\u00eds por pa\u00eds"),
    };

    /// <summary>Lo que no corresponde entre el acuse y la obligacion; vacio si sirve.</summary>
    public static IReadOnlyList<string> Revisar(PtAcuseNuevo a, string formulario, string nit, int ag, DateOnly publicada, DateOnly hoy)
    {
        var r = new List<string>();
        var correo = SinNumero(formulario);
        if (!correo && (a.Numero?.Trim() is not { Length: > 0 and <= 30 } n || !n.All(char.IsAsciiDigit))) { r.Add("escriba el n\u00famero del formulario como aparece en el acuse, solo d\u00edgitos"); }
        var suNit = new string((a.Nit ?? "").Where(char.IsAsciiDigit).ToArray());
        if (suNit != nit && suNit != nit + PtCalendario.DigitoVerificacion(nit)) { r.Add($"NIT {(suNit.Length == 0 ? "sin escribir" : suNit)}: la obligaci\u00f3n es del {nit}"); }
        if (a.Anio != ag) { r.Add($"a\u00f1o {(a.Anio is int y ? y.ToString(CultureInfo.InvariantCulture) : "sin escribir")}: la obligaci\u00f3n es del {ag}"); }
        if (a.Fecha is not DateOnly f) { r.Add("escriba la fecha que trae el acuse"); }
        else if (f > hoy) { r.Add("la fecha no puede ser futura"); }
        else if (f < publicada) { r.Add($"la fecha {f:dd/MM/yyyy} es anterior a la publicaci\u00f3n de los entregables ({publicada:dd/MM/yyyy})"); }
        return r;
    }

    // ============================================== Archivos ==============================================

    /// <summary>El mismo contenido del Word, para imprimirlo a PDF.</summary>
    public static string Html(string titulo, string subtitulo, IEnumerable<(string Titulo, string Texto)> secciones)
    {
        static string E(string s) => WebUtility.HtmlEncode(s);
        var b = new StringBuilder("<!doctype html><html lang=\"es\"><head><meta charset=\"utf-8\"><style>body{font:11pt Calibri,Arial,sans-serif;color:#111;margin:0}h1{font-size:20pt}h2{font-size:14pt;margin-top:22pt}p{margin:0 0 7pt;line-height:1.4}table{border-collapse:collapse;width:100%;margin:6pt 0 12pt}td,th{border:1px solid #bfbfbf;padding:3pt 5pt;font-size:9pt;text-align:left}tr{page-break-inside:avoid}</style></head><body>");
        b.Append("<h1>").Append(E(titulo)).Append("</h1><p>").Append(E(subtitulo)).Append("</p>");
        foreach (var s in secciones)
        {
            b.Append("<h2>").Append(E(s.Titulo)).Append("</h2>");
            foreach (var x in PtDocumentoWord.Bloques(s.Texto))
            {
                if (!PtDocumentoWord.EsFila(x[0])) { b.Append("<p>").Append(E(x[0])).Append("</p>"); continue; }
                b.Append("<table>");
                for (var i = 0; i < x.Count; i++) { b.Append("<tr>"); foreach (var c in PtDocumentoWord.Celdas(x[i])) { b.Append(i == 0 ? "<th>" : "<td>").Append(E(c)).Append(i == 0 ? "</th>" : "</td>"); } b.Append("</tr>"); }
                b.Append("</table>");
            }
        }
        return b.Append("</body></html>").ToString();
    }

    public static byte[] Libro(IEnumerable<(string Hoja, string[] Columnas, IEnumerable<object?[]> Filas)> hojas)
    {
        using var wb = new XLWorkbook();
        foreach (var (hoja, columnas, filas) in hojas)
        {
            var ws = wb.AddWorksheet(hoja);
            for (var i = 0; i < columnas.Length; i++) { ws.Cell(1, i + 1).Value = columnas[i]; }
            ws.Row(1).Style.Font.Bold = true;
            var f = 2;
            foreach (var fila in filas)
            {
                for (var i = 0; i < fila.Length; i++)
                {
                    var c = ws.Cell(f, i + 1);
                    // SetValue de un texto no lo interpreta: "=..." queda escrito, no como formula.
                    switch (fila[i]) { case decimal d: c.SetValue(d); c.Style.NumberFormat.Format = "#,##0.00"; break; case int n: c.SetValue(n); break; case string s: c.SetValue(s); break; }
                }
                f++;
            }
            ws.SheetView.FreezeRows(1);
            for (var i = 1; i <= columnas.Length; i++) { ws.Column(i).Width = 24; }
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Matriz de operaciones y rango de cada analisis: entregable de la declaracion.</summary>
    public static byte[] MatrizYRango(PtEncargo e, IReadOnlyList<PtAnalizado> analisis)
    {
        var por = e.Vinculados.ToDictionary(v => v.Id);
        return Libro(
        [
            ("Matriz", ["Tipo", "Operaci\u00f3n", "Vinculado", "Pa\u00eds", "Monto en pesos", "Principal", "Tasa %", "M\u00e9todo", "Indicador"],
                e.Operaciones.Where(o => !o.IsDeleted).OrderBy(o => o.Orden).Select(o => { var v = por.GetValueOrDefault(o.VinculadoId); return new object?[] { o.Tipo, PtEncargoTextos.Tipo(o.Tipo), v?.Nombre, v?.Pais, o.Monto, o.Principal, o.Tasa, o.Metodo, o.Pli }; })),
            ("Rango", ["Tipo", "An\u00e1lisis", "Q1", "Mediana", "Q3", "Resultado", "Ajuste en pesos"],
                analisis.Select(z => new object?[] { z.Tipo, PtEncargoTextos.Tipo(z.Tipo), z.R.Rango?.Q1, z.R.Rango?.Mediana, z.R.Rango?.Q3, z.R.Comparado, z.Analisis?.AjusteMonto })),
            ("Comparables", ["Tipo", "Comparable", "Valor", "Estado", "Fuente"],
                analisis.SelectMany(z => (z.Analisis?.Comparables ?? []).Select(c => new object?[] { z.Tipo, c.Nombre, c.Valor, c.Estado.ToString(), c.Fuente }))),
        ]);
    }

    public static string Pesos(decimal v) => "$ " + v.ToString("N0", Co);
}
