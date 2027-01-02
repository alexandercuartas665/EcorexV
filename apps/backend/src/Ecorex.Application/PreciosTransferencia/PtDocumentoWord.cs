using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Informe local en Word. Las lineas "| a | b |" del texto salen como tabla; la primera es la cabeza.</summary>
public static class PtDocumentoWord
{
    public const string Tipo = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    /// <param name="marcaDeAgua">RN-PT-89: "BORRADOR" en todo lo que no se ha emitido. Null: sin marca.</param>
    public static byte[] Crear(string titulo, string subtitulo, IEnumerable<(string Titulo, string Nota, string Texto)> secciones, string? marcaDeAgua)
    {
        using var ms = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var main = doc.AddMainDocumentPart();
            var body = new Body();
            main.Document = new Document(body);
            body.Append(Parrafo(titulo, 40, true), Parrafo(subtitulo, 22));
            foreach (var s in secciones)
            {
                body.Append(Parrafo(s.Titulo, 28, true, antes: 360));
                if (s.Nota.Length > 0) { body.Append(Parrafo(s.Nota, 18, color: "B45309")); }
                foreach (var b in Bloques(s.Texto)) { body.Append(b is { Count: > 0 } && EsFila(b[0]) ? Tabla(b) : Parrafo(b[0], 21)); if (EsFila(b[0])) { body.Append(new Paragraph()); } }
            }
            var fin = new SectionProperties();
            if (marcaDeAgua is not null)
            {
                var cabeza = main.AddNewPart<HeaderPart>();
                cabeza.Header = new Header(MarcaDeAgua(marcaDeAgua));
                fin.Append(new HeaderReference { Type = HeaderFooterValues.Default, Id = main.GetIdOfPart(cabeza) });
            }
            fin.Append(new PageSize { Width = 12240, Height = 15840 }, new PageMargin { Top = 1440, Bottom = 1440, Left = 1300, Right = 1300, Header = 700, Footer = 700, Gutter = 0 });
            body.Append(fin);
        }
        return ms.ToArray();
    }

    public static bool EsFila(string linea) => linea.StartsWith("| ", StringComparison.Ordinal) && linea.EndsWith(" |", StringComparison.Ordinal);
    public static string[] Celdas(string linea) => linea[2..^2].Split(" | ");

    /// <summary>Cada parrafo suelto y cada grupo de filas seguidas.</summary>
    public static IReadOnlyList<IReadOnlyList<string>> Bloques(string texto)
    {
        var r = new List<List<string>>();
        foreach (var l in texto.Replace("\r", "").Split('\n').Select(x => x.Trim()).Where(x => x.Length > 0))
        {
            if (EsFila(l) && r.Count > 0 && EsFila(r[^1][0])) { r[^1].Add(l); } else { r.Add([l]); }
        }
        return r;
    }

    private static Paragraph Parrafo(string texto, int medios, bool negrita = false, int antes = 80, string? color = null)
    {
        var p = new RunProperties(new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" });
        if (negrita) { p.Append(new Bold()); }
        if (color is not null) { p.Append(new Color { Val = color }); }
        p.Append(new FontSize { Val = medios.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        return new Paragraph(new ParagraphProperties(new SpacingBetweenLines { Before = antes.ToString(System.Globalization.CultureInfo.InvariantCulture), After = "120" }), new Run(p, new Text(Limpio(texto)) { Space = SpaceProcessingModeValues.Preserve }));
    }

    /// <summary>Un caracter de control pegado desde otro programa dejaria el Word sin poder abrirse.</summary>
    private static string Limpio(string s) => string.Concat(s.Where(c => c >= ' ' && c is not ('\uFFFE' or '\uFFFF')));

    private static Table Tabla(IReadOnlyList<string> filas)
    {
        var n = filas.Max(f => Celdas(f).Length);
        var t = new Table(new TableProperties(new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct }, new TableBorders(
            new TopBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" }, new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" }, new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" },
            new RightBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" }, new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" }, new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "BFBFBF" })),
            new TableGrid(Enumerable.Range(0, n).Select(_ => new GridColumn())));
        for (var i = 0; i < filas.Count; i++)
        {
            var cs = Celdas(filas[i]);
            t.Append(new TableRow(Enumerable.Range(0, n).Select(c => new TableCell(Parrafo(c < cs.Length ? cs[c] : "", 18, i == 0, 20)))));
        }
        return t;
    }

    private static Paragraph MarcaDeAgua(string texto) => new($"""
        <w:p xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" xmlns:v="urn:schemas-microsoft-com:vml" xmlns:o="urn:schemas-microsoft-com:office:office"><w:r><w:pict>
        <v:shapetype id="_x0000_t136" coordsize="21600,21600" o:spt="136" adj="10800" path="m@7,l@8,m@5,21600l@6,21600e"><v:formulas><v:f eqn="sum #0 0 10800"/><v:f eqn="prod #0 2 1"/><v:f eqn="sum 21600 0 @1"/><v:f eqn="sum 0 0 @2"/><v:f eqn="sum 21600 0 @3"/><v:f eqn="if @0 @3 0"/><v:f eqn="if @0 21600 @1"/><v:f eqn="if @0 0 @2"/><v:f eqn="if @0 @4 21600"/></v:formulas><v:path textpathok="t" o:connecttype="custom"/><v:textpath on="t" fitshape="t"/></v:shapetype>
        <v:shape id="MarcaDeAgua" o:spid="_x0000_s2049" type="#_x0000_t136" style="position:absolute;margin-left:0;margin-top:0;width:460pt;height:115pt;rotation:315;z-index:-251658752;mso-position-horizontal:center;mso-position-horizontal-relative:margin;mso-position-vertical:center;mso-position-vertical-relative:margin" fillcolor="silver" stroked="f"><v:fill opacity=".5"/><v:textpath style="font-family:Calibri;font-size:1pt" string="{texto}"/></v:shape>
        </w:pict></w:r></w:p>
        """);
}
