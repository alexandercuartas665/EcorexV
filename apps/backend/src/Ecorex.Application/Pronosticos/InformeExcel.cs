using ClosedXML.Excel;
using Ecorex.Application.Reporting;

namespace Ecorex.Application.Pronosticos;

/// <summary>
/// El informe de compra en Excel (ADR-0248): el plan con todas las columnas, la ficha de un producto que se elige en una lista,
/// los metodos, las ventas, lo que vence, lo que viene y las reglas. Las cantidades se pueden cambiar: los totales son formulas.
/// </summary>
public static class InformeExcel
{
    private const string HPlan = "Plan de compra", HDetalle = "Detalle", HMetodos = "M\u00e9todos", HVentas = "Ventas";
    private const int Meses = 18, Vienen = 12;

    public static byte[] Generar(InformeDatos d, InformeEstado? e = null)
    {
        var l = InformeCompra.Calcular(d, e).OrderBy(x => InformeCompra.Estados.ToList().FindIndex(s => s.Id == x.Estado)).ThenBy(x => x.Alcanza ?? 0).ToList();
        var s = e?.Escenario ?? InformeCompra.Hoy(d);
        using var libro = new XLWorkbook();
        libro.Style.Font.FontName = "Calibri";
        var resumen = libro.AddWorksheet("Resumen");
        var columnas = Plan(libro.AddWorksheet(HPlan), d, l, s);
        var detalle = libro.AddWorksheet(HDetalle);
        Metodos(libro.AddWorksheet(HMetodos), d, l);
        Ventas(libro.AddWorksheet(HVentas), d, l);
        if (d.Lotes) { Vence(libro.AddWorksheet("Por vencer"), d, l, s); }
        if (l.Any(x => x.A.Camino.Count > 0)) { Camino(libro.AddWorksheet("En camino"), l); }
        Reglas(libro.AddWorksheet("Reglas"), d, s);
        Resumen(resumen, d, s, l.Count, columnas);
        var grafica = Detalle(detalle, d, l, columnas);

        using var ms = new MemoryStream();
        // Con los valores ya calculados: el celular muestra los totales sin recalcular.
        libro.SaveAs(ms, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        return ReportExcelCharts.AddCharts(ms.ToArray(), HDetalle, [grafica]);
    }

    /// <summary>Columna del plan: su titulo, su letra y como se llena.</summary>
    private sealed record Col(string Titulo, Func<InformeLinea, XLCellValue> Valor, string? Formato = null, double Ancho = 13);

    private static Dictionary<string, string> Plan(IXLWorksheet h, InformeDatos d, List<InformeLinea> l, InformeEscenario s)
    {
        static XLCellValue N(decimal? v) => v is { } x ? x : Blank.Value;
        static XLCellValue R(double? v, int dec = 1) => v is { } x ? Math.Round(x, dec) : Blank.Value;
        static XLCellValue T(string? v) => string.IsNullOrEmpty(v) ? Blank.Value : v;
        const string Ent = "#,##0.##", Dec = "#,##0.0", Plata = "$ #,##0", Pct = "0\\%", Fecha = "yyyy-mm-dd";
        var costo = d.Articulos.Any(a => a.Costo is not null);
        var nombre = d.Metodos.ToDictionary(m => m.Id, m => m.Nombre);
        List<Col> cols =
        [
            new("C\u00f3digo", x => x.A.Codigo, Ancho: 30), new("Producto", x => x.A.Nombre, Ancho: 34), new("Estado", x => InformeCompra.Estado(x.Estado), Ancho: 15), new("Proveedor", x => T(x.A.Proveedor), Ancho: 24),
            new("Importancia", x => d.Importancias[x.A.Importancia]), new("C\u00f3mo se vende", x => x.A.Patron, Ancho: 17), new("M\u00e9todo", x => T(x.Uso is { } u ? nombre.GetValueOrDefault(u.Id, u.Id) : null), Ancho: 20),
            new("Error", x => R(x.Uso?.Error, 0), Pct, 9), new("Pron\u00f3stico al mes", x => R(x.AlMes), Dec), new("Promedio 3 meses", x => R(x.A.Serie.TakeLast(3).DefaultIfEmpty(0).Average()), Dec),
            new("Vendido en 12 meses", x => x.A.Vendido12, Ent), new("Contra el a\u00f1o anterior", x => R(x.A.Cambio, 0), "+0\\%;-0\\%;0\\%"), new("Meses con venta (de 18)", x => x.A.ConVenta), new("\u00daltima venta", x => x.A.UltimaVenta is { } u ? u.ToDateTime(TimeOnly.MinValue) : Blank.Value, Fecha),
            new("Entrega (d\u00edas)", x => x.Entrega), new("Que no se agote", x => x.A.Contra ? Blank.Value : d.Niveles[x.A.Importancia], Pct), new("Reserva", x => R(x.Reserva), Dec), new(s.Cada > 0 ? "Hay que tener" : "Punto de pedido", x => x.Tener, Ent),
            new("Hay", x => N(x.A.Hay), Ent), new("Viene en camino", x => x.A.Viene, Ent), new("Se vencer\u00edan", x => x.Vencera, Ent), new("Disponible", x => N(x.Disponible), Ent),
            new("Alcanza para (d\u00edas)", x => x.Alcanza is not { } a ? Blank.Value : a >= PronosticoSemaforo.MasDeUnAnio ? "M\u00e1s de 1 a\u00f1o" : Math.Floor(a), "#,##0", 15),
            new("Se acaba el", x => x.Alcanza is { } a && a < PronosticoSemaforo.MasDeUnAnio ? d.Hoy.AddDays((int)Math.Floor(a)).ToDateTime(TimeOnly.MinValue) : Blank.Value, Fecha),
            new("C\u00f3mo se compra", x => x.A.Contra ? "Contra pedido" : "Se tiene siempre", Ancho: 17), new("Empaque", x => N(x.A.Empaque), Ent), new("Pedido m\u00ednimo", x => N(x.A.Minimo), Ent),
            new("Sugerido", x => N(x.Sugerida), Ent), new("PEDIR", x => x.Cantidad, Ent), new("Costo por unidad", x => N(x.A.Costo), Plata), new("Costo de la compra", _ => Blank.Value, Plata, 18),
            new("Nota", x => T(x.A.Pedido is { } p ? $"Ya se pidieron {p:0.##} el {x.A.PedidoEl:yyyy-MM-dd}" : x.A.Aviso), Ancho: 44)
        ];
        if (!costo) { cols.RemoveAll(c => c.Titulo.StartsWith("Costo", StringComparison.Ordinal)); }
        if (!d.Lotes) { cols.RemoveAll(c => c.Titulo == "Se vencer\u00edan"); }
        if (d.Articulos.All(a => a.Nombre == a.Codigo)) { cols.RemoveAll(c => c.Titulo == "Producto"); } // sin catalogo, el nombre es el mismo codigo
        var letra = cols.Select((c, i) => (c.Titulo, XLHelper.GetColumnLetterFromNumber(i + 1))).ToDictionary(c => c.Titulo == "Punto de pedido" ? "Hay que tener" : c.Titulo, c => c.Item2);
        Cabeza(h, 1, cols.Select(c => c.Titulo));
        for (var i = 0; i < l.Count; i++)
        {
            for (var j = 0; j < cols.Count; j++) { h.Cell(i + 2, j + 1).Value = cols[j].Valor(l[i]); }
            if (costo) { h.Cell($"{letra["Costo de la compra"]}{i + 2}").FormulaA1 = $"{letra["PEDIR"]}{i + 2}*{letra["Costo por unidad"]}{i + 2}"; }
        }
        var fin = l.Count + 1;
        for (var j = 0; j < cols.Count; j++)
        {
            h.Column(j + 1).Width = cols[j].Ancho;
            if (cols[j].Formato is { } f) { h.Range(2, j + 1, fin, j + 1).Style.NumberFormat.Format = f; }
        }
        // Los filtros no incluyen el total, y el total solo suma lo que se ve.
        h.Range(1, 1, fin, cols.Count).SetAutoFilter();
        h.Cell(fin + 2, 1).Value = "Total de lo que se ve";
        foreach (var t in new[] { "Vendido en 12 meses", "Hay", "Viene en camino", "Sugerido", "PEDIR", "Costo de la compra" })
        {
            if (!letra.TryGetValue(t, out var k)) { continue; }
            var c = h.Cell($"{k}{fin + 2}");
            c.FormulaA1 = $"SUBTOTAL(109,{k}2:{k}{fin})";
            c.Style.NumberFormat.Format = t.StartsWith("Costo", StringComparison.Ordinal) ? Plata : Ent;
        }
        h.Row(fin + 2).Style.Font.Bold = true;
        var pedir = h.Range($"{letra["PEDIR"]}2:{letra["PEDIR"]}{fin}");
        pedir.Style.Fill.BackgroundColor = XLColor.FromHtml("#FFF7DB");
        pedir.Style.Font.Bold = true;
        pedir.CreateDataValidation().Decimal.EqualOrGreaterThan(0);
        var estado = h.Range($"{letra["Estado"]}2:{letra["Estado"]}{fin}");
        foreach (var (id, fondo, tinta) in new[] { ("agotado", "#FEE7EC", "#C81E45"), ("corto", "#FEE7EC", "#C81E45"), ("pedir", "#FBEFD4", "#955A00"), ("bien", "#DDF6E6", "#12803A"), ("sobra", "#EEE8FD", "#7C3AED"), ("quieto", "#E6EFFE", "#2563EB") })
        {
            var f = estado.AddConditionalFormat().WhenEquals($"\"{InformeCompra.Estado(id)}\"");
            f.Fill.SetBackgroundColor(XLColor.FromHtml(fondo));
            f.Font.SetFontColor(XLColor.FromHtml(tinta));
        }
        h.SheetView.Freeze(1, 2);
        Imprimir(h);
        return letra;
    }

    private static void Resumen(IXLWorksheet h, InformeDatos d, InformeEscenario s, int n, Dictionary<string, string> k)
    {
        string Rango(string c) => $"'{HPlan}'!${k[c]}$2:${k[c]}${n + 1}";
        var costo = k.ContainsKey("Costo de la compra");
        h.Cell("A1").Value = d.Empresa;
        h.Cell("A2").Value = $"Informe de compra: {d.Modelo}";
        h.Cell("A2").Style.Font.SetBold().Font.SetFontSize(16);
        h.Cell("A3").Value = $"Existencias al {d.Hoy:yyyy-MM-dd}. Ventas hasta {d.Primero.AddMonths(-1):yyyy-MM}.";
        (h.Cell("A5").Value, h.Cell("A6").Value) = ("Unidades a pedir", "Productos a pedir");
        h.Cell("B5").FormulaA1 = $"SUM({Rango("PEDIR")})";
        h.Cell("B6").FormulaA1 = $"COUNTIF({Rango("PEDIR")},\">0\")";
        if (costo)
        {
            h.Cell("A7").Value = "Costo de la compra";
            h.Cell("B7").FormulaA1 = $"SUM({Rango("Costo de la compra")})";
            h.Cell("B7").Style.NumberFormat.Format = "$ #,##0";
        }
        h.Range("A5:B7").Style.Font.SetBold();
        h.Range("B5:B6").Style.NumberFormat.Format = "#,##0.##";
        Cabeza(h, 9, costo ? ["Estado", "Productos", "Unidades a pedir", "Costo", "Qu\u00e9 quiere decir"] : ["Estado", "Productos", "Unidades a pedir", "Qu\u00e9 quiere decir"]);
        var f = 10;
        foreach (var (_, nombre, que) in InformeCompra.Estados)
        {
            h.Cell(f, 1).Value = nombre;
            h.Cell(f, 2).FormulaA1 = $"COUNTIF({Rango("Estado")},A{f})";
            h.Cell(f, 3).FormulaA1 = $"SUMIF({Rango("Estado")},A{f},{Rango("PEDIR")})";
            if (costo) { h.Cell(f, 4).FormulaA1 = $"SUMIF({Rango("Estado")},A{f},{Rango("Costo de la compra")})"; }
            h.Cell(f, costo ? 5 : 4).Value = que;
            f++;
        }
        h.Range(10, 2, f, 3).Style.NumberFormat.Format = "#,##0.##";
        if (costo) { h.Range(10, 4, f, 4).Style.NumberFormat.Format = "$ #,##0"; }
        if (s != InformeCompra.Hoy(d)) { h.Cell(f + 1, 1).Value = "Ojo: es una prueba de \"qu\u00e9 pasa si\", no lo que dice hoy el modelo. " + Prueba(s); h.Cell(f + 1, 1).Style.Font.SetBold().Font.SetFontColor(XLColor.FromHtml("#C81E45")); }
        h.Cell(f + 3, 1).Value = $"Para cambiar una cantidad, escr\u00edbela en la columna PEDIR de \"{HPlan}\": estos totales se actualizan.";
        h.Column(1).Width = 26;
        h.Columns(2, 4).Width = 18;
        h.Column(5).Width = 34;
    }

    private static string Prueba(InformeEscenario s) => $"Compra {(s.Cada > 0 ? $"cada {s.Cada} d\u00edas" : "cuando haga falta")}, el proveedor tarda {s.Demora} d\u00edas m\u00e1s y las ventas cambian {s.Ventas}%.";

    /// <summary>Se elige un producto en la lista y todo lo demas se llena con formulas.</summary>
    private static ReportExcelChartPlacement Detalle(IXLWorksheet h, InformeDatos d, List<InformeLinea> l, Dictionary<string, string> k)
    {
        var n = l.Count + 1;
        h.Cell("A1").Value = "Elige un producto";
        h.Cell("B1").Value = l[0].A.Codigo;
        h.Cell("B1").Style.Fill.SetBackgroundColor(XLColor.FromHtml("#FFF7DB")).Font.SetBold().Font.SetFontSize(13);
        h.Cell("B1").CreateDataValidation().List($"'{HPlan}'!$A$2:$A${n}", true);
        var fila = 3;
        foreach (var c in k.Where(c => c.Key is not "C\u00f3digo"))
        {
            h.Cell(fila, 1).Value = c.Key;
            // Una celda vacia del plan se ve vacia aqui, no en cero.
            var x = $"INDEX('{HPlan}'!${c.Value}$2:${c.Value}${n},MATCH($B$1,'{HPlan}'!$A$2:$A${n},0))";
            h.Cell(fila, 2).FormulaA1 = $"IF(ISBLANK({x}),\"\",{x})";
            h.Cell(fila, 2).Style.NumberFormat.Format = h.Workbook.Worksheet(HPlan).Cell($"{c.Value}2").Style.NumberFormat.Format;
            fila++;
        }
        h.Range(3, 2, fila, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

        // Los metodos, del que se usa al que mas se equivoco.
        Cabeza(h, 3, ["M\u00e9todo", "Pr\u00f3ximo mes", "Se equivoca al mes", "Error"], 4);
        var total = l.Sum(x => Math.Max(1, x.A.Metodos.Count)) + 1;
        for (var i = 0; i < InformeCompra.TopeMetodos; i++)
        {
            for (var j = 0; j < 4; j++)
            {
                var y = $"INDEX('{HMetodos}'!${(char)('D' + j)}$2:${(char)('D' + j)}${total},MATCH($B$1&\"|{i + 1}\",'{HMetodos}'!$A$2:$A${total},0))";
                h.Cell(4 + i, 4 + j).FormulaA1 = $"IFERROR(IF(ISBLANK({y}),\"\",{y}),\"\")";
            }
        }
        h.Range("E4:F9").Style.NumberFormat.Format = "#,##0.0";
        h.Range("G4:G9").Style.NumberFormat.Format = "0\\%";

        // Mes a mes: lo vendido, lo que habria dicho sin verlo y lo que viene.
        const int F0 = 30;
        Cabeza(h, F0, ["Mes", "Vendido", "Pron\u00f3stico"], 4);
        List<string> meses = [];
        List<double?> vendido = [], previsto = [];
        for (var i = 0; i < Meses + Vienen; i++)
        {
            var mes = d.Primero.AddMonths(i - Meses);
            var f = F0 + 1 + i;
            meses.Add(mes.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture));
            h.Cell(f, 4).Value = meses[^1];
            string Busca(int col) => $"INDEX('{HVentas}'!${XLHelper.GetColumnLetterFromNumber(col)}$2:${XLHelper.GetColumnLetterFromNumber(col)}${n},MATCH($B$1,'{HVentas}'!$A$2:$A${n},0))";
            if (i < Meses) { h.Cell(f, 5).FormulaA1 = Vacia(Busca(2 + i)); }
            h.Cell(f, 6).FormulaA1 = Vacia(Busca(2 + Meses + i));
            var a = l[0].A;
            vendido.Add(i < Meses ? Vendido(a, i) : null);
            previsto.Add(Previsto(d, a, i));
        }
        h.Range(F0 + 1, 5, F0 + Meses + Vienen, 6).Style.NumberFormat.Format = "#,##0.0";
        // El #N/A hace falta para la grafica, pero no se ve.
        h.Range(F0 + 1, 5, F0 + Meses + Vienen, 6).AddConditionalFormat().WhenIsTrue($"=ISNA(E{F0 + 1})").Font.SetFontColor(XLColor.White);
        h.Column(1).Width = 25;
        h.Column(2).Width = 38;
        h.Column(4).Width = 22;
        h.Columns(5, 7).Width = 18;
        return new(ReportExcelChartKind.Line, "Vendido y pron\u00f3stico", 3, 10, 760, 360, F0, F0 + 1, F0 + Meses + Vienen, 2, meses, ["Vendido", "Pron\u00f3stico"], [vendido, previsto]);

        // NA() deja un hueco en la grafica en vez de un cero.
        static string Vacia(string x) => $"IF(ISBLANK({x}),NA(),{x})";
    }

    private static double? Vendido(InformeArticulo a, int i) => a.Serie.Length - Meses + i is var j && j >= 0 ? a.Serie[j] : null;

    /// <param name="i">Cero es el primero de los ultimos 18 meses vendidos.</param>
    private static double? Previsto(InformeDatos d, InformeArticulo a, int i)
    {
        if (a.Metodos.Count == 0) { return null; }
        var m = a.Metodos[0];
        if (i >= Meses) { return i - Meses < m.P.Length ? m.P[i - Meses] : null; }
        return m.Ciegas is { } c && i - Meses + c.Length is var j && j >= 0 && j < c.Length ? c[j] : null;
    }

    private static void Metodos(IXLWorksheet h, InformeDatos d, List<InformeLinea> l)
    {
        Cabeza(h, 1, ["Clave", "C\u00f3digo", "Producto", "M\u00e9todo", "Pr\u00f3ximo mes", "Se equivoca al mes", "Error", "Se usa", "Suma de 12 meses"]);
        var nombre = d.Metodos.ToDictionary(m => m.Id, m => m.Nombre);
        var f = 2;
        foreach (var x in l)
        {
            var i = 0;
            foreach (var m in x.A.Metodos)
            {
                (h.Cell(f, 1).Value, h.Cell(f, 2).Value, h.Cell(f, 3).Value, h.Cell(f, 4).Value) = ($"{x.A.Codigo}|{++i}", x.A.Codigo, x.A.Nombre, nombre.GetValueOrDefault(m.Id, m.Id));
                h.Cell(f, 5).Value = m.P[0];
                if (m.Mes is { } e) { h.Cell(f, 6).Value = Math.Round(e, 1); }
                if (m.Error is { } p) { h.Cell(f, 7).Value = Math.Round(p); }
                h.Cell(f, 8).Value = i == 1 ? "S\u00ed" : "";
                h.Cell(f++, 9).Value = Math.Round(m.P.Sum(), 1);
            }
            if (i == 0) { (h.Cell(f, 1).Value, h.Cell(f, 2).Value, h.Cell(f, 3).Value, h.Cell(f++, 4).Value) = ($"{x.A.Codigo}|1", x.A.Codigo, x.A.Nombre, "Sin pron\u00f3stico"); }
        }
        h.Range(2, 5, f, 6).Style.NumberFormat.Format = "#,##0.0";
        h.Range(2, 7, f, 7).Style.NumberFormat.Format = "0\\%";
        h.Range(2, 9, f, 9).Style.NumberFormat.Format = "#,##0.0";
        h.Range(1, 1, f - 1, 9).SetAutoFilter();
        h.Column(1).Hide(); // solo la usa la hoja Detalle
        h.Columns(2, 3).Width = 32;
        h.Columns(4, 9).Width = 19;
        h.SheetView.FreezeRows(1);
    }

    private static void Ventas(IXLWorksheet h, InformeDatos d, List<InformeLinea> l)
    {
        string Mes(int i) => d.Primero.AddMonths(i).ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
        Cabeza(h, 1, ["C\u00f3digo", .. Enumerable.Range(0, Meses).Select(i => "Vendido " + Mes(i - Meses)), .. Enumerable.Range(0, Meses + Vienen).Select(i => "Pron\u00f3stico " + Mes(i - Meses))]);
        for (var r = 0; r < l.Count; r++)
        {
            h.Cell(r + 2, 1).Value = l[r].A.Codigo;
            for (var i = 0; i < Meses; i++) { if (Vendido(l[r].A, i) is { } v) { h.Cell(r + 2, 2 + i).Value = v; } }
            for (var i = 0; i < Meses + Vienen; i++) { if (Previsto(d, l[r].A, i) is { } v) { h.Cell(r + 2, 2 + Meses + i).Value = Math.Round(v, 1); } }
        }
        h.Range(2, 2, l.Count + 1, 1 + Meses * 2 + Vienen).Style.NumberFormat.Format = "#,##0.#";
        h.Column(1).Width = 32;
        h.Columns(2, 1 + Meses * 2 + Vienen).Width = 12;
        h.SheetView.Freeze(1, 1);
    }

    private static void Vence(IXLWorksheet h, InformeDatos d, List<InformeLinea> l, InformeEscenario s)
    {
        Cabeza(h, 1, ["C\u00f3digo", "Producto", "Lote", "Vence", "Hay en el lote", "Se vencer\u00edan", "Costo de lo que se vence"]);
        var f = 2;
        foreach (var x in l.Where(x => x.Uso is not null))
        {
            decimal antes = 0;
            var van = x.A.Lotes.Where(q => q.Cantidad > 0 && q.Vence is not null).OrderBy(q => q.Vence).ToList();
            for (var i = 0; i < van.Count; i++)
            {
                // Lo que se vence de cada lote es lo que crece la cuenta al sumarlo.
                var p = Array.ConvertAll(x.Uso!.P, v => v * (1 + s.Ventas / 100d));
                var hasta = PronosticoOtros.Vencera(van[..(i + 1)], p, d.Primero, d.Hoy).Vencera;
                var pierde = hasta - antes;
                antes = hasta;
                if (pierde < .5m) { continue; }
                (h.Cell(f, 1).Value, h.Cell(f, 2).Value, h.Cell(f, 3).Value) = (x.A.Codigo, x.A.Nombre, van[i].Numero ?? "Sin n\u00famero");
                h.Cell(f, 4).Value = van[i].Vence!.Value.ToDateTime(TimeOnly.MinValue);
                (h.Cell(f, 5).Value, h.Cell(f, 6).Value) = (van[i].Cantidad, Math.Round(pierde));
                if (x.A.Costo is { } c) { h.Cell(f, 7).Value = Math.Round(pierde) * c; }
                f++;
            }
        }
        if (f == 2) { h.Cell(2, 1).Value = "Nada se vencer\u00eda con estas ventas."; }
        h.Column(4).Style.NumberFormat.Format = "yyyy-mm-dd";
        h.Column(7).Style.NumberFormat.Format = "$ #,##0";
        h.Columns(1, 2).Width = 32;
        h.Columns(3, 7).Width = 18;
    }

    private static void Camino(IXLWorksheet h, List<InformeLinea> l)
    {
        Cabeza(h, 1, ["C\u00f3digo", "Producto", "Viene", "Llega el", "Documento"]);
        var f = 2;
        foreach (var (a, c) in l.SelectMany(x => x.A.Camino.Select(c => (x.A, c))))
        {
            (h.Cell(f, 1).Value, h.Cell(f, 2).Value, h.Cell(f, 3).Value) = (a.Codigo, a.Nombre, c.Cantidad);
            if (c.Llega is { } q) { h.Cell(f, 4).Value = q.ToDateTime(TimeOnly.MinValue); }
            h.Cell(f++, 5).Value = c.Documento ?? "";
        }
        h.Column(4).Style.NumberFormat.Format = "yyyy-mm-dd";
        h.Columns(1, 2).Width = 32;
        h.Columns(3, 5).Width = 18;
    }

    private static void Reglas(IXLWorksheet h, InformeDatos d, InformeEscenario s)
    {
        Cabeza(h, 1, ["Regla", "Valor"]);
        (string, XLCellValue)[] r =
        [
            ("Se compra", s.Cada > 0 ? $"Cada {s.Cada} d\u00edas" : "Cuando haga falta"), ("D\u00edas de m\u00e1s del proveedor", s.Demora), ("Cambio de las ventas", $"{s.Ventas}%"),
            .. new[] { "A", "B", "C" }.Select(k => ($"{(d.Importancias[k] == k ? "Importancia " : "")}{d.Importancias[k]}: que no se agote", (XLCellValue)(d.ContraPedido.Contains(k, StringComparison.Ordinal) ? "Contra pedido" : $"{d.Niveles[k]} de cada 100 veces"))),
            ($"{d.Importancias["A"]}: hasta este porcentaje del dinero", $"{d.CorteA}%"), ($"{d.Importancias["B"]}: hasta este porcentaje del dinero", $"{d.CorteB}%"),
            ("Se avisa que sobra", d.Sobra is { } x ? $"Con m\u00e1s de {x} d\u00edas" : "No"), ("Meses con que se mide el error", d.Oculto), ("Lo que se vence antes de venderse", d.Lotes ? "No cuenta como disponible" : "No se revisa")
        ];
        for (var i = 0; i < r.Length; i++) { (h.Cell(i + 2, 1).Value, h.Cell(i + 2, 2).Value) = r[i]; }
        h.Column(1).Width = 46;
        h.Column(2).Width = 30;
        h.Column(2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
    }

    private static void Cabeza(IXLWorksheet h, int fila, IEnumerable<string> titulos, int desde = 1)
    {
        var j = desde;
        foreach (var t in titulos) { h.Cell(fila, j++).Value = t; }
        var r = h.Range(fila, desde, fila, j - 1);
        r.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#1B1B1E"));
        r.Style.Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Center);
    }

    private static void Imprimir(IXLWorksheet h)
    {
        h.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        h.PageSetup.FitToPages(1, 0);
        h.PageSetup.SetRowsToRepeatAtTop(1, 1);
    }
}
