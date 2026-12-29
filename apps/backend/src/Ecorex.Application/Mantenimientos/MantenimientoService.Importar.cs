using System.Globalization;
using ClosedXML.Excel;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Importacion masiva de equipos desde Excel (ADR-0225, hallazgo 2 de la documentacion): una plantilla POR TIPO de
/// equipo con los datos generales + los campos de su ficha (por etiqueta o por clave), cliente por NIT o nombre y
/// responsable por correo. Valida todas las filas y devuelve el reporte por fila; al aplicar crea SOLO las validas,
/// en una transaccion. Las tablas dinamicas de la ficha no se importan (se llenan en la hoja de vida).
/// </summary>
public sealed partial class MantenimientoService
{
    public const string XlsxMime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const int MaxFilasImportacion = 2000;
    private const string HojaEquipos = "Equipos";

    private sealed record ColImport(string Clave, string Encabezado, string[] Alias, MttoCampoDto? Campo, IReadOnlyList<string>? Opciones, string Ayuda);

    public async Task<byte[]> PlantillaImportacionAsync(Guid tipoId, CancellationToken ct = default)
    {
        var tipo = await _db.MttoTiposEquipo.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tipoId, ct)
            ?? throw new InvalidOperationException("El tipo de equipo no existe.");
        var cols = await ColumnasImportacionAsync(tipoId, ct);

        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(HojaEquipos);
        var listas = wb.AddWorksheet("Listas");
        var listaCol = 0;
        for (var i = 0; i < cols.Count; i++)
        {
            var c = cols[i];
            var cell = ws.Cell(1, i + 1);
            cell.Value = c.Encabezado;
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = c.Campo is null ? XLColor.FromHtml("#E8EEF7") : XLColor.FromHtml("#EEF6EE");
            cell.CreateComment().AddText(c.Ayuda);
            if (c.Opciones is { Count: > 0 } ops)
            {
                listaCol++;
                listas.Cell(1, listaCol).Value = c.Encabezado;
                for (var j = 0; j < ops.Count; j++) { listas.Cell(j + 2, listaCol).Value = ops[j]; }
                var rango = listas.Range(2, listaCol, ops.Count + 1, listaCol);
                var dv = ws.Range(2, i + 1, MaxFilasImportacion + 1, i + 1).CreateDataValidation();
                dv.List(rango, true);
                dv.IgnoreBlanks = true;
                dv.ShowErrorMessage = false; // el importador valida y reporta
            }
            if (c.Clave == "fecha_instalacion" || c.Campo?.Type == "Date")
            {
                ws.Range(2, i + 1, MaxFilasImportacion + 1, i + 1).Style.NumberFormat.Format = "yyyy-mm-dd";
            }
        }
        ws.SheetView.FreezeRows(1);
        ws.Columns(1, cols.Count).Width = 22;
        listas.Hide();

        var ins = wb.AddWorksheet("Instrucciones");
        var lineas = new List<string>
        {
            "Importar equipos: " + tipo.Nombre,
            "",
            "1. Llena una fila por equipo en la hoja \"" + HojaEquipos + "\". La fila 1 son los encabezados: no los cambies (puedes quitar columnas que no uses).",
            "2. Las columnas con * son obligatorias. Las azules son datos generales; las verdes, campos de la ficha t\u00e9cnica del tipo.",
            "3. Cliente: escribe el NIT (con o sin d\u00edgito de verificaci\u00f3n) o el nombre exacto como est\u00e1 en el Directorio. Vac\u00edo = equipo propio.",
            "4. Responsable: correo o nombre de un usuario de la empresa. Estado y criticidad: elige de la lista (vac\u00edo = Operativo / Media).",
            "5. Fechas en formato AAAA-MM-DD. Listas de opciones m\u00faltiples separadas por coma.",
            "6. Un serial que ya exista en el m\u00f3dulo se rechaza (evita duplicar al reimportar).",
            "7. Al subir el archivo ver\u00e1s el reporte por fila; solo se crean las filas sin error.",
            "8. Las tablas de la ficha (repuestos, lecturas...) no se importan: se llenan en la hoja de vida.",
        };
        for (var i = 0; i < lineas.Count; i++) { ins.Cell(i + 1, 1).Value = lineas[i]; }
        ins.Cell(1, 1).Style.Font.Bold = true;
        ins.Column(1).Width = 120;

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    public async Task<MttoImportResultDto> ImportarEquiposAsync(Guid tipoId, Stream archivo, bool aplicar, CancellationToken ct = default)
    {
        static MttoImportResultDto Fatal(string m) => new(0, 0, 0, Array.Empty<MttoImportErrorDto>(), Array.Empty<string>(), m);
        if (_tenant.TenantId is not Guid tenantId) { return Fatal("No hay tenant activo."); }
        if (!await _db.MttoTiposEquipo.AnyAsync(t => t.Id == tipoId, ct)) { return Fatal("Elige un tipo de equipo v\u00e1lido."); }

        XLWorkbook wb;
        try { wb = new XLWorkbook(archivo); }
        catch (Exception ex) when (ex is not OperationCanceledException) { return Fatal("No se pudo leer el archivo Excel (" + ex.GetType().Name + ")."); }
        using var _ = wb;
        var ws = wb.Worksheets.FirstOrDefault(w => string.Equals(w.Name, HojaEquipos, StringComparison.OrdinalIgnoreCase)) ?? wb.Worksheets.First();

        // Encabezados -> columnas conocidas (por etiqueta o por clave, sin tildes ni mayusculas).
        var cols = await ColumnasImportacionAsync(tipoId, ct);
        var porAlias = new Dictionary<string, ColImport>(StringComparer.Ordinal);
        foreach (var c in cols)
        {
            foreach (var a in c.Alias) { porAlias.TryAdd(a, c); }
        }
        var mapa = new Dictionary<int, ColImport>();
        var ignoradas = new List<string>();
        var ultimaCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
        for (var i = 1; i <= ultimaCol; i++)
        {
            var h = ws.Cell(1, i).GetString().Trim();
            if (h.Length == 0) { continue; }
            if (porAlias.TryGetValue(MttoCampos.Slug(h.TrimEnd('*', ' ')), out var col) && !mapa.ContainsValue(col)) { mapa[i] = col; }
            else { ignoradas.Add(h); }
        }
        if (!mapa.Values.Any(c => c.Clave == "nombre"))
        {
            return Fatal("El archivo no tiene la columna \"Nombre\". Descarga la plantilla del tipo de equipo y \u00fasala.");
        }

        var ultimaFila = ws.LastRowUsed()?.RowNumber() ?? 1;
        if (ultimaFila - 1 > MaxFilasImportacion) { return Fatal($"El archivo trae m\u00e1s de {MaxFilasImportacion} filas; div\u00eddelo."); }

        // Catalogos para resolver cliente, responsable y seriales repetidos.
        var terceros = await _db.Terceros.AsNoTracking().Where(t => t.Estado == TerceroEstado.Activo)
            .Select(t => new { t.Id, t.Nombre, t.IdValor }).ToListAsync(ct);
        var porNit = terceros.Where(t => Digitos(t.IdValor).Length > 0).GroupBy(t => Digitos(t.IdValor)).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
        var porNombre = terceros.GroupBy(t => t.Nombre.Trim().ToLowerInvariant()).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());
        var usuarios = await _db.TenantUsers.AsNoTracking().Where(u => u.Status == PlatformUserStatus.Active && u.ExternalPortal == null)
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser != null ? u.PlatformUser.DisplayName : null }).ToListAsync(ct);
        var seriales = new HashSet<string>(
            (await _db.MttoEquipos.AsNoTracking().Where(e => e.Serial != null).Select(e => e.Serial!).ToListAsync(ct)).Select(s => s.Trim().ToLowerInvariant()),
            StringComparer.Ordinal);
        var estructura = await EstructuraAsync(tipoId, ct);

        var errores = new List<MttoImportErrorDto>();
        var validas = new List<(MttoEquipoDatos Datos, string Nombre, Dictionary<Guid, string?> Valores)>();
        var total = 0;
        for (var r = 2; r <= ultimaFila; r++)
        {
            var celdas = mapa.ToDictionary(kv => kv.Value.Clave, kv => LeerCelda(ws.Cell(r, kv.Key)));
            if (celdas.Values.All(string.IsNullOrWhiteSpace)) { continue; }
            total++;
            string? Get(string k) => celdas.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;
            string? error = null;
            void Err(string m) => error ??= m;

            Guid? clienteId = null;
            if (Get("cliente") is string cli && !EsPropio(cli))
            {
                var dig = Digitos(cli);
                List<Guid>? ids = null;
                if (dig.Length >= 5)
                {
                    porNit.TryGetValue(dig, out ids);
                    if (ids is null && cli.Contains('-') && dig.Length > 5) { porNit.TryGetValue(dig[..^1], out ids); } // NIT con DV
                }
                if (ids is null) { porNombre.TryGetValue(cli.ToLowerInvariant(), out ids); }
                if (ids is null || ids.Count == 0) { Err($"El cliente \"{cli}\" no est\u00e1 en el Directorio."); }
                else if (ids.Count > 1) { Err($"Hay varios clientes que coinciden con \"{cli}\": usa el NIT."); }
                else { clienteId = ids[0]; }
            }

            Guid? responsableId = null;
            if (Get("responsable") is string resp)
            {
                var u = usuarios.Where(x => string.Equals(x.Email, resp, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(x.Nombre?.Trim(), resp, StringComparison.OrdinalIgnoreCase)).ToList();
                if (u.Count == 1) { responsableId = u[0].Id; }
                else { Err(u.Count == 0 ? $"El responsable \"{resp}\" no es un usuario activo de la empresa." : $"Hay varios usuarios llamados \"{resp}\": usa el correo."); }
            }

            var estado = MttoEquipoEstado.Operativo;
            if (Get("estado") is string est && !TryEstado(est, out estado)) { Err($"Estado \"{est}\" no v\u00e1lido."); }
            var criticidad = MttoCriticidad.Media;
            if (Get("criticidad") is string cr && !TryCriticidad(cr, out criticidad)) { Err($"Criticidad \"{cr}\" no v\u00e1lida."); }

            DateOnly? fechaInst = null;
            if (Get("fecha_instalacion") is string fi)
            {
                if (DateOnly.TryParseExact(fi, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    || DateOnly.TryParse(fi, new CultureInfo("es-CO"), DateTimeStyles.None, out d)) { fechaInst = d; }
                else { Err($"La fecha de instalaci\u00f3n \"{fi}\" no es una fecha (usa AAAA-MM-DD)."); }
            }

            var serial = Get("serial");
            if (serial is not null && !seriales.Add(serial.ToLowerInvariant()))
            {
                Err($"El serial \"{serial}\" ya existe (en el m\u00f3dulo o m\u00e1s arriba en el archivo).");
            }

            var datos = new MttoEquipoDatos(Get("nombre") ?? string.Empty, tipoId, clienteId, Get("sede"), Get("ubicacion"), Get("marca"), Get("modelo"),
                serial, estado, criticidad, responsableId, fechaInst, Get("notas"));
            var nombre = Clip(datos.Nombre, 200);
            if (nombre is null) { Err("Falta el nombre del equipo."); }

            var entrada = new Dictionary<Guid, string?>();
            foreach (var c in cols.Where(c => c.Campo is not null))
            {
                if (celdas.TryGetValue(c.Clave, out var v)) { entrada[c.Campo!.Id] = v; }
            }
            var valores = NormalizarValores(estructura, entrada, exigirObligatorios: true, out var errValores);
            if (errValores is not null) { Err(errValores); }

            if (error is not null) { errores.Add(new MttoImportErrorDto(r, error)); }
            else { validas.Add((datos, nombre!, valores)); }
        }

        var creados = 0;
        if (aplicar && validas.Count > 0)
        {
            await using var tx = await _db.BeginTransactionAsync(ct);
            var siguiente = int.Parse((await SiguienteCodigoAsync(tenantId, ct)).AsSpan(3), CultureInfo.InvariantCulture);
            foreach (var (datos, nombre, valores) in validas)
            {
                var equipo = new MttoEquipo { TenantId = tenantId, Codigo = $"EQ-{siguiente++:0000}" };
                Aplicar(equipo, datos, nombre);
                _db.MttoEquipos.Add(equipo);
                foreach (var (campoId, value) in valores.Where(kv => kv.Value is not null))
                {
                    _db.MttoEquipoValores.Add(new MttoEquipoValor { TenantId = tenantId, EquipoId = equipo.Id, CampoId = campoId, Value = value });
                }
                if (datos.FechaInstalacion is DateOnly f)
                {
                    _db.MttoIntervenciones.Add(new MttoIntervencion
                    {
                        TenantId = tenantId,
                        EquipoId = equipo.Id,
                        Fecha = f,
                        Tipo = MttoIntervencionTipo.Instalacion,
                        Titulo = "Instalacion y puesta en marcha"
                    });
                }
                creados++;
            }
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        return new MttoImportResultDto(total, validas.Count, creados, errores, ignoradas);
    }

    // ------------------------------------------------------------------------------------------------------------

    private async Task<List<ColImport>> ColumnasImportacionAsync(Guid tipoId, CancellationToken ct)
    {
        var usuarios = await ListUsuariosAsync(ct);
        var estados = Enum.GetValues<MttoEquipoEstado>().Select(EstadoTexto).ToList();
        var criticidades = Enum.GetValues<MttoCriticidad>().Select(c => c.ToString()).ToList();
        var cols = new List<ColImport>
        {
            new("nombre", "Nombre *", ["nombre", "nombre_del_equipo", "equipo"], null, null, "Nombre del equipo (obligatorio)."),
            new("cliente", "Cliente (NIT o nombre)", ["cliente", "cliente_nit_o_nombre", "nit", "cliente_nit"], null, null, "NIT o nombre exacto del Directorio. Vac\u00edo = equipo propio."),
            new("sede", "Sede", ["sede"], null, null, "Sede o planta."),
            new("ubicacion", "Ubicaci\u00f3n", ["ubicacion"], null, null, "Ubicaci\u00f3n dentro de la sede."),
            new("marca", "Marca", ["marca"], null, null, "Marca del equipo."),
            new("modelo", "Modelo", ["modelo"], null, null, "Modelo del equipo."),
            new("serial", "Serial", ["serial", "numero_de_serie", "serie"], null, null, "Serial (no se admiten repetidos)."),
            new("estado", "Estado", ["estado"], null, estados, "Operativo, En observaci\u00f3n, En mantenimiento o Fuera de servicio."),
            new("criticidad", "Criticidad", ["criticidad"], null, criticidades, "Baja, Media o Alta."),
            new("responsable", "Responsable (correo)", ["responsable", "responsable_correo"], null, usuarios.Select(u => u.Detalle ?? u.Nombre).ToList(), "Correo o nombre de un usuario de la empresa."),
            new("fecha_instalacion", "Fecha de instalaci\u00f3n", ["fecha_de_instalacion", "fecha_instalacion", "instalacion"], null, null, "AAAA-MM-DD. Crea la intervenci\u00f3n de instalaci\u00f3n en la hoja de vida."),
            new("notas", "Notas", ["notas", "observaciones"], null, null, "Notas generales."),
        };
        var usados = new HashSet<string>(cols.SelectMany(c => c.Alias), StringComparer.Ordinal);
        foreach (var s in await EstructuraAsync(tipoId, ct))
        {
            if (s.Bloque.Kind != MttoBloqueKind.Campos) { continue; }
            foreach (var c in s.Campos.Where(c => !MttoCampos.EsNoEditable(c.Type)))
            {
                var etiqueta = c.Label + (c.Unidad is { Length: > 0 } u && !c.Label.Contains(u, StringComparison.OrdinalIgnoreCase) ? $" ({u})" : string.Empty);
                if (usados.Contains(MttoCampos.Slug(etiqueta))) { etiqueta = $"{c.Label} ({s.Bloque.Nombre})"; }
                var encabezado = etiqueta + (c.Required ? " *" : string.Empty);
                var alias = new[] { MttoCampos.Slug(etiqueta), "campo_" + c.FieldKey }
                    .Concat(usados.Contains(c.FieldKey) ? Array.Empty<string>() : [c.FieldKey]).Distinct().ToArray();
                foreach (var a in alias) { usados.Add(a); }
                var ayuda = (c.Description ?? s.Bloque.Nombre) + (c.Type switch
                {
                    "Number" => " (n\u00famero)",
                    "Date" => " (AAAA-MM-DD)",
                    "Bool" => " (S\u00ed / No)",
                    "MultiSelect" => " (varias opciones separadas por coma)",
                    _ => string.Empty
                });
                cols.Add(new ColImport("campo_" + c.FieldKey, encabezado, alias, c,
                    c.Type == "Select" && c.Options.Count > 0 ? c.Options : c.Type == "Bool" ? ["S\u00ed", "No"] : null, ayuda));
            }
        }
        return cols;
    }

    private static string LeerCelda(IXLCell cell)
    {
        if (cell.IsEmpty()) { return string.Empty; }
        return cell.DataType switch
        {
            XLDataType.DateTime => cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
            XLDataType.Boolean => cell.GetBoolean() ? "true" : "false",
            _ => cell.GetFormattedString().Trim()
        };
    }

    private static string Digitos(string? s) => new((s ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    private static bool EsPropio(string s) => MttoCampos.Slug(s) is "propio" or "equipo_propio" or "ninguno";

    private static string EstadoTexto(MttoEquipoEstado e) => e switch
    {
        MttoEquipoEstado.EnObservacion => "En observaci\u00f3n",
        MttoEquipoEstado.EnMantenimiento => "En mantenimiento",
        MttoEquipoEstado.FueraDeServicio => "Fuera de servicio",
        _ => e.ToString()
    };

    private static bool TryEstado(string s, out MttoEquipoEstado e)
    {
        var k = MttoCampos.Slug(s).Replace("_", string.Empty, StringComparison.Ordinal);
        foreach (var v in Enum.GetValues<MttoEquipoEstado>())
        {
            if (string.Equals(v.ToString(), k, StringComparison.OrdinalIgnoreCase)) { e = v; return true; }
        }
        e = MttoEquipoEstado.Operativo;
        return false;
    }

    private static bool TryCriticidad(string s, out MttoCriticidad c)
    {
        var ok = Enum.TryParse(MttoCampos.Slug(s), ignoreCase: true, out c) && Enum.IsDefined(c);
        if (!ok) { c = MttoCriticidad.Media; }
        return ok;
    }
}
