using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Application.Common;
using Ecorex.Application.Forms.Calc;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Forms;

/// <summary>
/// Rellena una plantilla de impresion (<c>QuoteTemplate</c>, HTML con marcadores) con los datos de un
/// registro de formulario (<c>FormResponse</c>). Reusa el modulo Plantillas para NO imprimir el
/// formulario en si, sino un documento con formato (ej. una cotizacion al cliente).
///
/// <para>Marcadores soportados (ver <see cref="FormTemplateMerge"/>):</para>
/// <list type="bullet">
/// <item><c>{{empresa}}</c>, <c>{{fecha}}</c>, <c>{{numero}}</c>: sistema (tenant, fecha, numero de registro).</item>
/// <item><c>{{tarea}}</c>: numero de la TAREA (la Reference del registro sin el ordinal final, ej.
/// "T00042-1" -> "T00042"). Tambien <c>{{barcode:tarea}}</c> para su codigo de barras.</item>
/// <item><c>{{referencia}}</c>: la Reference COMPLETA del registro, con ordinal (ej. "T00717-1").</item>
/// <item><c>{{barcode:numero|tarea|campo.x[:alto]}}</c>: codigo de barras Code39 (SVG, 1D).</item>
/// <item><c>{{qr:numero|tarea|campo.x[:lado]}}</c>: codigo QR (SVG, 2D, correccion de errores H;
/// mas robusto que el Code39 para impresoras de baja calidad + escaneo con celular).</item>
/// <item><c>{{campo.codigo}}</c>: valor de un campo del formulario (con su formato de presentacion).</item>
/// <item><c>{{#tabla.items}} ... {{col.idColumna}} ... {{fila}} ... {{/tabla.items}}</c>: bloque que se
/// repite por cada fila del GridDetail <c>items</c>.</item>
/// </list>
/// Corre SIN contexto de sesion (lo invoca el renderer de PDF por URL): ignora el filtro por tenant y
/// acota a mano por el TenantId del registro.
/// </summary>
public interface IFormTemplateRenderService
{
    /// <summary>HTML de la plantilla indicada (o la predeterminada del tenant) rellenada con el registro. Null si
    /// el registro no existe. <paramref name="rowFilter"/> (FEATURE D) filtra las filas de UNA grilla en la impresion,
    /// formato "gridCode.columnId=valor" (ej. remision por fecha "entregas.fecha=2026-10-16"); null = todas.</summary>
    Task<string?> RenderHtmlAsync(Guid responseId, Guid? templateId = null, string? rowFilter = null, CancellationToken cancellationToken = default);

    /// <summary>Nombre de archivo AMIGABLE para el documento impreso (sin extension): "NombreFormulario
    /// CodigoActividad" (ej. "CONTACTO CLIENTE T00041"), ya saneado para usarse como nombre de archivo.
    /// El codigo de actividad es la Reference del registro (el ancla a la tarea). Null si el registro no
    /// existe: el endpoint cae al nombre por defecto.</summary>
    Task<string?> GetDocumentNameAsync(Guid responseId, CancellationToken cancellationToken = default);
}

public sealed class FormTemplateRenderService : IFormTemplateRenderService
{
    private readonly IApplicationDbContext _db;
    private readonly Storage.IFileStorageService _files;

    public FormTemplateRenderService(IApplicationDbContext db, Storage.IFileStorageService files)
    {
        _db = db;
        _files = files;
    }

    public async Task<string?> RenderHtmlAsync(Guid responseId, Guid? templateId = null, string? rowFilter = null, CancellationToken cancellationToken = default)
    {
        var response = await _db.FormResponses.IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.Id == responseId, cancellationToken);
        if (response is null) { return null; }

        var tenantId = response.TenantId;
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        var questions = await _db.FormQuestions.IgnoreQueryFilters()
            .Where(q => q.DefinitionId == response.DefinitionId && q.TenantId == tenantId)
            .Select(q => new { q.FieldCode, q.ControlType, q.Format, q.OptionsJson, q.SourceKind })
            .ToListAsync(cancellationToken);

        var template = templateId is Guid tid
            ? await _db.QuoteTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tid && t.TenantId == tenantId, cancellationToken)
            : null;
        template ??= await _db.QuoteTemplates.IgnoreQueryFilters()
            .Where(t => t.TenantId == tenantId)
            .OrderByDescending(t => t.IsDefault).ThenBy(t => t.Name)
            .FirstOrDefaultAsync(cancellationToken);

        if (template is null)
        {
            return "<html><body style='font-family:sans-serif;padding:40px;color:#555'>El tenant aun no tiene una plantilla de impresion configurada.</body></html>";
        }

        var fieldFormat = questions
            .Where(q => !string.IsNullOrWhiteSpace(q.Format))
            .ToDictionary(q => q.FieldCode, q => q.Format, StringComparer.OrdinalIgnoreCase);
        var gridOptions = questions
            .Where(q => q.ControlType == FormControlType.GridDetail)
            .ToDictionary(q => q.FieldCode, q => q.OptionsJson, StringComparer.OrdinalIgnoreCase);
        // Config de impresion de los campos Canvas (croquis): options_json trae printHeader/printCounterLabel.
        var canvasOptions = questions
            .Where(q => q.ControlType == FormControlType.Canvas)
            .ToDictionary(q => q.FieldCode, q => q.OptionsJson, StringComparer.OrdinalIgnoreCase);
        // Campos de eleccion: para imprimir la etiqueta (o "A, B" en multi) en vez del id/JSON crudo.
        // Los que toman sus valores de una fuente del sistema (usuarios, origenes de compra) guardan el ID y no
        // traen opciones fijas: se les arman opciones sinteticas id -> nombre (FormSourceLabels).
        var choiceQuestions = questions
            .Where(q => q.ControlType is FormControlType.Select or FormControlType.Radio or FormControlType.MultiCheck)
            .ToList();
        var sourceLabels = await FormSourceLabels.LoadAsync(_db, tenantId,
            choiceQuestions.Select(q => q.SourceKind), cancellationToken);
        var fieldChoices = choiceQuestions.ToDictionary(
                q => q.FieldCode,
                q => (OptionsJson: sourceLabels.TryGetValue(q.SourceKind, out var labels)
                        ? FormSourceLabels.ToOptionsJson(labels)
                        : q.OptionsJson,
                      IsMulti: q.ControlType == FormControlType.MultiCheck),
                StringComparer.OrdinalIgnoreCase);

        var fecha = (response.TransactionDate ?? response.SubmittedAt ?? response.CreatedAt).ToLocalTime();
        // Numero de la TAREA: la Reference SIN el ordinal final ("T00042-1" -> "T00042"). Alimenta {{tarea}} y
        // {{barcode:tarea}} en la impresion. Fallback al numero de registro si la Reference viene vacia.
        var tarea = StripTrailingOrdinal(response.Reference);
        if (string.IsNullOrEmpty(tarea)) { tarea = response.RecordNumber ?? response.Reference ?? string.Empty; }
        // Referencia COMPLETA con ordinal (ej. "T00717-1"). A diferencia de {{tarea}} (que recorta el ordinal),
        // imprime el identificador exacto del registro: dos registros de una misma tarea (-1 y -2) se distinguen.
        // Fallback al numero de registro si la Reference viene vacia.
        var referencia = string.IsNullOrWhiteSpace(response.Reference)
            ? (response.RecordNumber ?? string.Empty)
            : response.Reference;

        // FEATURE E (fix impresion): las celdas de firma guardan "/archivo/{id}", que exige sesion. En el PDF/IMG
        // (Puppeteer navega en loopback ANONIMO) esa URL redirige a /login y la firma no carga. Se resuelven aqui los
        // bytes del StoredFile (por el tenant del registro, sin depender de la sesion) y se EMBEBEN como data URI.
        var signatureDataUris = await BuildSignatureDataUrisAsync(response, gridOptions, cancellationToken);

        return FormTemplateMerge.Render(
            template.HtmlContent ?? string.Empty, response.Data, fieldFormat, gridOptions, canvasOptions,
            tenant?.Name ?? string.Empty, fecha, response.RecordNumber ?? response.Reference ?? string.Empty, tarea,
            referencia,
            fieldChoices, rowFilter, signatureDataUris);
    }

    /// <summary>
    /// FEATURE E: mapa "/archivo/{id}" -&gt; "data:{mime};base64,..." para TODAS las celdas de columnas de firma del
    /// registro. Se lee el StoredFile por el tenant del registro (sin sesion). Si un archivo no se puede leer, se omite
    /// (el render cae a la URL original). Diccionario vacio si no hay firmas.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, string>> BuildSignatureDataUrisAsync(
        Domain.Entities.FormResponse response, IReadOnlyDictionary<string, string?> gridOptions, CancellationToken ct)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var doc = FormResponseService.ParseDocument(response.Data);
        foreach (var (gridCode, opts) in gridOptions)
        {
            var sigCols = Lookups.FormGridColumnLookupParser.Parse(opts)
                .Where(kv => kv.Value.Signature is not null).Select(kv => kv.Key).ToList();
            if (sigCols.Count == 0 || !doc.TryGetValue(gridCode, out var gridVal)) { continue; }
            foreach (var row in FormFieldValidator.ParseGridRows(gridVal.Value))
            {
                foreach (var colId in sigCols)
                {
                    var cell = row.GetValueOrDefault(colId);
                    if (string.IsNullOrWhiteSpace(cell) || !cell!.StartsWith("/archivo/", StringComparison.Ordinal) || map.ContainsKey(cell)) { continue; }
                    if (!Guid.TryParse(cell["/archivo/".Length..], out var fileId)) { continue; }
                    var content = await _files.ReadForTenantAsync(fileId, response.TenantId, ct);
                    if (content is null || content.Content.Length == 0) { continue; }
                    var mime = string.IsNullOrWhiteSpace(content.ContentType) ? "image/png" : content.ContentType;
                    map[cell] = $"data:{mime};base64,{Convert.ToBase64String(content.Content)}";
                }
            }
        }
        return map;
    }

    public async Task<string?> GetDocumentNameAsync(Guid responseId, CancellationToken cancellationToken = default)
    {
        var response = await _db.FormResponses.IgnoreQueryFilters()
            .Where(r => r.Id == responseId)
            .Select(r => new { r.DefinitionId, r.TenantId, r.Reference, r.RecordNumber })
            .FirstOrDefaultAsync(cancellationToken);
        if (response is null) { return null; }

        var formName = await _db.FormDefinitions.IgnoreQueryFilters()
            .Where(d => d.Id == response.DefinitionId && d.TenantId == response.TenantId)
            .Select(d => d.Title)
            .FirstOrDefaultAsync(cancellationToken);

        // Codigo de la actividad: la Reference del registro (el ancla a la tarea, ej. "T00041" o "T00041-2").
        // Si viene vacia se cae al numero de registro.
        var codigo = string.IsNullOrWhiteSpace(response.Reference) ? response.RecordNumber : response.Reference;

        var raw = string.Join(" ", new[] { formName, codigo }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        var safe = SanitizeFileName(raw);
        return string.IsNullOrWhiteSpace(safe) ? null : safe;
    }

    // Numero de la tarea desde la Reference: si termina en "-<entero>" se corta ahi; si no, se deja igual.
    // Misma logica que FormResponseService.StripOrdinal (se duplican 3 lineas por ser private alli).
    private static string StripTrailingOrdinal(string? reference)
    {
        if (string.IsNullOrEmpty(reference)) { return string.Empty; }
        var dash = reference.LastIndexOf('-');
        return dash > 0 && int.TryParse(reference[(dash + 1)..], out _) ? reference[..dash] : reference;
    }

    // Deja un nombre de archivo legible: quita caracteres invalidos, colapsa espacios y acota el largo.
    private static string SanitizeFileName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) { return string.Empty; }
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(raw.Length);
        foreach (var ch in raw)
        {
            sb.Append(Array.IndexOf(invalid, ch) >= 0 ? ' ' : ch);
        }
        var collapsed = Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        return collapsed.Length > 120 ? collapsed[..120].Trim() : collapsed;
    }
}

/// <summary>
/// Merge PURO (sin BD) de una plantilla HTML con los datos de un registro. Aislado para poder testear
/// los marcadores sin base de datos. El orden importa: primero los bloques de tabla (para no pisar los
/// {{col.*}} con {{campo.*}}), luego los campos, luego el sistema.
/// </summary>
public static class FormTemplateMerge
{
    public static string Render(
        string templateHtml,
        string? responseDataJson,
        IReadOnlyDictionary<string, string?> fieldFormat,
        IReadOnlyDictionary<string, string?> gridOptions,
        IReadOnlyDictionary<string, string?> canvasOptions,
        string empresa,
        DateTimeOffset fecha,
        string numero,
        string tarea,
        // Reference COMPLETA del registro, con el ordinal final (ej. "T00717-1"). {{referencia}} imprime esto;
        // {{tarea}} imprime la misma Reference pero SIN el ordinal.
        string referencia,
        // Campos de eleccion (Select/Radio/MultiCheck): fieldCode -> (options_json, esMulti). Con esto un
        // {{campo.x}} de un campo de lista imprime la ETIQUETA (o "A, B" en multi) en vez del id/JSON crudo.
        IReadOnlyDictionary<string, (string? OptionsJson, bool IsMulti)>? fieldChoices = null,
        // FEATURE D: filtro de filas para la impresion (ej. remision por fecha). Formato "gridCode.columnId=valor"
        // (ej. "entregas.fecha=2026-10-16"); acepta VARIOS pares separados por ';' para filtrar varias grillas a la
        // vez por la misma fecha (ej. "entregas.fecha=X;remisiones.fecha=X" -> lineas Y firma). Null/vacio = todas.
        string? rowFilter = null,
        // FEATURE E: "/archivo/{id}" -> data URI base64 para embeber la firma en PDF/IMG (sin depender de la sesion).
        IReadOnlyDictionary<string, string>? signatureDataUris = null)
    {
        var values = ParseResponseData(responseDataJson);
        var html = RenderGridBlocks(templateHtml, values, gridOptions, rowFilter, signatureDataUris);

        html = Regex.Replace(html, @"\{\{\s*campo\.([a-zA-Z0-9_]+)\s*\}\}", m =>
        {
            var code = m.Groups[1].Value;
            if (!values.TryGetValue(code, out var raw)) { return string.Empty; }
            // Campo de lista/opciones: mapear id(s) a etiqueta legible antes de emitir.
            if (fieldChoices is not null && fieldChoices.TryGetValue(code, out var choice) && !string.IsNullOrWhiteSpace(raw))
            {
                return Esc(FormatChoiceField(choice.OptionsJson, choice.IsMulti, raw));
            }
            return EmitField(fieldFormat.GetValueOrDefault(code), raw, canvasOptions.GetValueOrDefault(code), values, fieldFormat, numero, tarea, fecha);
        });

        // Codigo de barras: {{barcode:numero}}, {{barcode:tarea}} o {{barcode:campo.codigo}} -> SVG Code39 inline.
        html = ResolveBarcodes(html, values, numero, tarea);
        // Codigo QR: {{qr:numero}}, {{qr:tarea}} o {{qr:campo.codigo}} -> SVG QR (correccion H) inline.
        html = ResolveQr(html, values, numero, tarea);

        var sb = new StringBuilder(html);
        sb.Replace("{{empresa}}", Esc(empresa));
        sb.Replace("{{numero}}", Esc(numero));
        sb.Replace("{{tarea}}", Esc(tarea));
        sb.Replace("{{referencia}}", Esc(referencia));
        // Fechas: {{fecha}} (dd/MM/yyyy), {{fechahora}} (dd/MM/yyyy HH:mm del registro) e {{impreso}}
        // (dd/MM/yyyy HH:mm del momento de impresion). Texto plano.
        return ResolveDateTokens(sb.ToString(), fecha);
    }

    /// <summary>FEATURE D: parsea el rowFilter de impresion. Uno o varios pares "gridCode.col=valor" separados por ';'.
    /// Devuelve mapa code -&gt; (columna, valor). Pares mal formados se ignoran; vacio = sin filtro.</summary>
    private static Dictionary<string, (string Col, string Val)> ParseRowFilters(string? rowFilter)
    {
        var map = new Dictionary<string, (string Col, string Val)>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(rowFilter)) { return map; }
        foreach (var part in rowFilter.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var dot = part.IndexOf('.');
            var eq = part.IndexOf('=');
            if (dot > 0 && eq > dot + 1)
            {
                var g = part[..dot].Trim();
                var c = part[(dot + 1)..eq].Trim();
                var v = part[(eq + 1)..].Trim();
                if (g.Length > 0 && c.Length > 0) { map[g] = (c, v); }
            }
        }
        return map;
    }

    private static string RenderGridBlocks(string html, IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string?> gridOptions, string? rowFilter = null, IReadOnlyDictionary<string, string>? signatureDataUris = null)
    {
        // FEATURE D: filtro de impresion. Acepta UNO o VARIOS pares "gridCode.columnId=valor" separados por ';'
        // (ej. "entregas.fecha=X;remisiones.fecha=X"): cada grilla se filtra por su propio par. Compatible con 1 par.
        var rowFilters = ParseRowFilters(rowFilter);
        return Regex.Replace(html, @"\{\{\s*#tabla\.([a-zA-Z0-9_]+)\s*\}\}(.*?)\{\{\s*/tabla\.\1\s*\}\}", m =>
        {
            var code = m.Groups[1].Value;
            var inner = m.Groups[2].Value;
            if (!values.TryGetValue(code, out var raw) || string.IsNullOrWhiteSpace(raw)) { return string.Empty; }

            var rows = ParseGridRows(raw);
            // FEATURE D: si hay un filtro para ESTA grilla, solo pasan las filas cuya columna coincide (ej. la fecha).
            if (rowFilters.TryGetValue(code, out var f))
            {
                rows = rows.Where(r => string.Equals((r.GetValueOrDefault(f.Col) ?? string.Empty).Trim(), f.Val, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            if (rows.Count == 0) { return string.Empty; }

            var cols = gridOptions.TryGetValue(code, out var opts)
                ? FormGridCalculator.ParseColumns(opts)
                : (IReadOnlyList<FormGridColumn>)System.Array.Empty<FormGridColumn>();
            var colFormat = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var col in cols) { colFormat[col.Id] = col.Format; }
            var colById = new Dictionary<string, FormGridColumn>(StringComparer.OrdinalIgnoreCase);
            foreach (var col in cols) { colById[col.Id] = col; }
            // FEATURE E: columnas de firma -> la celda guarda "/archivo/{id}" y se imprime como imagen.
            var sigCols = gridOptions.TryGetValue(code, out var optsSig)
                ? Lookups.FormGridColumnLookupParser.Parse(optsSig).Where(kv => kv.Value.Signature is not null).Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // CAP 3 (ADR-0081): si la plantilla usa un sub-bloque {{#grupo}} ... {{/grupo}}, se renderiza
            // AGRUPADO por la columna GroupRender (o, si no hay, como un solo grupo). Sin {{#grupo}}, plano.
            if (Regex.IsMatch(inner, @"\{\{\s*#grupo\s*\}\}", RegexOptions.Singleline))
            {
                return RenderGroupedGrid(inner, rows, cols, colFormat);
            }

            var outSb = new StringBuilder();
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var chunk = Regex.Replace(inner, @"\{\{\s*col\.([a-zA-Z0-9_]+)\s*\}\}", cm =>
                {
                    var colId = cm.Groups[1].Value;
                    var cell = row.TryGetValue(colId, out var cv) ? cv : null;
                    // FEATURE E: una columna de firma con ref /archivo/{id} se imprime como <img>. En PDF/IMG se embebe
                    // como data URI (si se resolvio) para no depender de la sesion; si no, cae a la URL (navegador logueado).
                    if (sigCols.Contains(colId) && cell is { Length: > 0 } && cell.StartsWith("/archivo/", System.StringComparison.Ordinal))
                    {
                        var src = signatureDataUris is not null && signatureDataUris.TryGetValue(cell, out var dataUri) ? dataUri : cell;
                        return $"<img src=\"{Esc(src)}\" style=\"max-height:64px;max-width:180px\" alt=\"Firma\" />";
                    }
                    return Esc(FormatCellDisplay(colById.GetValueOrDefault(colId), cell));
                });
                chunk = chunk.Replace("{{fila}}", (i + 1).ToString(CultureInfo.InvariantCulture));
                outSb.Append(chunk);
            }
            return outSb.ToString();
        }, RegexOptions.Singleline);
    }

    /// <summary>
    /// CAP 3: render AGRUPADO de un bloque de tabla. La grilla se agrupa por la columna GroupRender (o, si
    /// ninguna la tiene, como un unico grupo). Por cada grupo se emite el sub-bloque {{#grupo}}...{{/grupo}}
    /// una vez, resolviendo: {{grupo}} = etiqueta del grupo; {{#filas}}...{{/filas}} = las filas del grupo
    /// (con {{col.x}} y {{fila}} global 1-based); {{subtotal.<colId>}} = agregado de esa columna en el grupo
    /// (segun su Agg). Lo de fuera de {{#grupo}} (cabecera/pie de tabla) queda tal cual, una sola vez.
    /// </summary>
    private static string RenderGroupedGrid(
        string inner, List<Dictionary<string, string?>> rows, IReadOnlyList<FormGridColumn> cols,
        IReadOnlyDictionary<string, string?> colFormat)
    {
        var groupCol = cols.FirstOrDefault(c => c.GroupRender);
        var aggById = cols.ToDictionary(c => c.Id, c => c.Agg, StringComparer.OrdinalIgnoreCase);
        var colById = cols.ToDictionary(c => c.Id, c => c, StringComparer.OrdinalIgnoreCase);

        // Grupos en orden de primera aparicion (clave normalizada, misma semantica que el calculo).
        var order = new List<string>();
        var byKey = new Dictionary<string, List<Dictionary<string, string?>>>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var key = groupCol is null ? string.Empty
                : FormGridCalculator.NormalizeKey(row.TryGetValue(groupCol.Id, out var kv) ? kv : null);
            if (!byKey.TryGetValue(key, out var bucket)) { bucket = new List<Dictionary<string, string?>>(); byKey[key] = bucket; order.Add(key); }
            bucket.Add(row);
        }

        // Se separa el bloque {{#grupo}}...{{/grupo}} del resto: lo de ANTES y DESPUES (envoltura de la
        // tabla: thead, apertura/cierre) se emite UNA sola vez; el template de grupo, una vez por grupo.
        var mGroup = Regex.Match(inner, @"\{\{\s*#grupo\s*\}\}(.*?)\{\{\s*/grupo\s*\}\}", RegexOptions.Singleline);
        if (!mGroup.Success) { return inner; }
        var before = inner.Substring(0, mGroup.Index);
        var after = inner.Substring(mGroup.Index + mGroup.Length);
        var groupTpl = mGroup.Groups[1].Value;

        var fila = 0; // {{fila}} es global (1-based) a lo largo de todos los grupos.
        var outSb = new StringBuilder(before);
        foreach (var key in order)
        {
            var groupRows = byKey[key];
            var label = groupCol is null ? string.Empty : GroupLabel(groupCol, groupRows[0]);
            var tpl = Regex.Replace(groupTpl, @"\{\{\s*#filas\s*\}\}(.*?)\{\{\s*/filas\s*\}\}", fm =>
            {
                var rowTpl = fm.Groups[1].Value;
                var rowsSb = new StringBuilder();
                foreach (var row in groupRows)
                {
                    fila++;
                    var rowChunk = Regex.Replace(rowTpl, @"\{\{\s*col\.([a-zA-Z0-9_]+)\s*\}\}", cm =>
                    {
                        var cell = row.TryGetValue(cm.Groups[1].Value, out var cv) ? cv : null;
                        return Esc(FormatCellDisplay(colById.GetValueOrDefault(cm.Groups[1].Value), cell));
                    });
                    rowChunk = rowChunk.Replace("{{fila}}", fila.ToString(CultureInfo.InvariantCulture));
                    rowsSb.Append(rowChunk);
                }
                return rowsSb.ToString();
            }, RegexOptions.Singleline);
            // Subtotales del grupo por columna.
            tpl = Regex.Replace(tpl, @"\{\{\s*subtotal\.([a-zA-Z0-9_]+)\s*\}\}", sm =>
            {
                var colId = sm.Groups[1].Value;
                if (!aggById.TryGetValue(colId, out var agg) || agg == Ecorex.Domain.Enums.FormAggregate.None) { return string.Empty; }
                var total = FormGridCalculator.Aggregate(agg, groupRows.Select(r => r.TryGetValue(colId, out var v) ? v : null));
                return Esc(FormatCell(colFormat.GetValueOrDefault(colId), total?.ToString(CultureInfo.InvariantCulture)));
            });
            tpl = tpl.Replace("{{grupo}}", Esc(label));
            outSb.Append(tpl);
        }
        outSb.Append(after);
        return outSb.ToString();
    }

    /// <summary>Etiqueta del grupo: valor de la columna clave, mapeado a label si la columna es una lista.</summary>
    private static string GroupLabel(FormGridColumn groupCol, Dictionary<string, string?> firstRow)
    {
        var raw = firstRow.TryGetValue(groupCol.Id, out var v) ? v : null;
        if (string.IsNullOrWhiteSpace(raw)) { return string.Empty; }
        if (groupCol.IsSelect && groupCol.Options is { } opts)
        {
            var match = opts.FirstOrDefault(o => o.Id == raw);
            if (match is not null) { return match.Label; }
        }
        return raw!;
    }

    /// <summary>Data del registro: { fieldCode: { value, type } } (o valor directo) -> fieldCode -> texto.</summary>
    private static Dictionary<string, string> ParseResponseData(string? json)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) { return dict; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) { return dict; }
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                var val = p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("value", out var v)
                    ? ScalarText(v)
                    : ScalarText(p.Value);
                dict[p.Name] = val ?? string.Empty;
            }
        }
        catch (JsonException) { /* data invalida: sin campos */ }
        return dict;
    }

    private static string? ScalarText(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => el.GetString(),
        JsonValueKind.Number => el.GetRawText(),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null => null,
        _ => el.GetRawText(), // arreglos (grids) quedan como JSON crudo, para RenderGridBlocks
    };

    private static List<Dictionary<string, string?>> ParseGridRows(string raw)
    {
        var rows = new List<Dictionary<string, string?>>();
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) { return rows; }
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object) { continue; }
                var row = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in el.EnumerateObject()) { row[p.Name] = ScalarText(p.Value); }
                rows.Add(row);
            }
        }
        catch (JsonException) { /* no es un grid valido */ }
        return rows;
    }

    /// <summary>Formato de presentacion (currency/integer/decimal/percent). Sin formato o si no es numero, tal cual.</summary>
    /// <summary>Valor de celda para IMPRESION: mapea ids de opcion a su etiqueta legible. Una columna
    /// multicheck guarda un arreglo JSON de ids -> se imprime "Etiqueta1, Etiqueta2"; una columna select
    /// guarda un id -> se imprime su etiqueta. El resto pasa por el formato numerico habitual. Asi la
    /// plantilla nunca muestra el JSON crudo ni el id interno.</summary>
    private static string FormatCellDisplay(FormGridColumn? col, string? cell)
    {
        if (string.IsNullOrWhiteSpace(cell)) { return string.Empty; }
        // ADR-0216: columna de actividades -> "1. Capacitacion (2026-12-05, Ana); ..." en vez del JSON crudo.
        if (col?.IsActivities == true) { return FormGridActivities.Summary(cell); }
        if (col?.Options is { Count: > 0 } opts)
        {
            if (col.IsMultiCheck)
            {
                var labels = FormFieldValidator.ParseMultiValues(cell)
                    .Select(id => opts.FirstOrDefault(o => string.Equals(o.Id, id, StringComparison.Ordinal))?.Label ?? id);
                return string.Join(", ", labels);
            }
            if (col.IsSelect)
            {
                return opts.FirstOrDefault(o => string.Equals(o.Id, cell, StringComparison.Ordinal))?.Label ?? cell;
            }
        }
        return FormatCell(col?.Format, cell);
    }

    /// <summary>Valor de un CAMPO de eleccion (Select/Radio/MultiCheck) para impresion: mapea id(s) a su
    /// etiqueta. MultiCheck (arreglo JSON de ids) -> "Etiqueta1, Etiqueta2"; Select/Radio (un id) -> etiqueta.
    /// Si un id no esta en las opciones se deja tal cual (nunca se pierde el dato).</summary>
    private static string FormatChoiceField(string? optionsJson, bool isMulti, string raw)
    {
        var opts = FormFieldValidator.ParseOptions(optionsJson);
        if (isMulti)
        {
            // El valor multiple suele ser un arreglo JSON, pero algunos origenes lo guardan plano ("id" o
            // "id1,id2"): ParseMultiValues lo descartaba e imprimia vacio. SplitValues acepta ambos.
            return string.Join(", ", FormSourceLabels.SplitValues(raw)
                .Select(id => opts.FirstOrDefault(o => string.Equals(o.Id, id, StringComparison.OrdinalIgnoreCase))?.Label ?? id));
        }
        return opts.FirstOrDefault(o => string.Equals(o.Id, raw, StringComparison.Ordinal))?.Label ?? raw;
    }

    private static string FormatCell(string? format, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) { return string.Empty; }
        if (string.IsNullOrWhiteSpace(format)) { return value; }
        var ci = CultureInfo.InvariantCulture;
        if (!decimal.TryParse(value.Replace(" ", "").Replace(",", ""), NumberStyles.Any, ci, out var num)) { return value; }
        return format.Trim().ToLowerInvariant() switch
        {
            "currency" => "$ " + num.ToString("#,##0", ci),
            "percent" => num.ToString("0.##", ci) + " %",
            "integer" => Math.Round(num).ToString("#,##0", ci),
            "decimal" => num.ToString("#,##0.00", ci),
            _ => value,
        };
    }

    private static string Esc(string? s)
        => (s ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>Marcadores de fecha/hora (texto plano): {{fecha}} (dd/MM/yyyy del registro),
    /// {{fechahora}} (dd/MM/yyyy HH:mm del registro) e {{impreso}} (dd/MM/yyyy HH:mm del momento de
    /// impresion, hora local). Compartido por el merge principal y el cabezote del Canvas.</summary>
    private static string ResolveDateTokens(string html, DateTimeOffset fecha)
    {
        var impreso = DateTimeOffset.Now;
        return html
            .Replace("{{fechahora}}", fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))
            .Replace("{{impreso}}", impreso.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture))
            .Replace("{{fecha}}", fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
    }

    /// <summary>Emite el valor de un campo en la plantilla. Los artefactos grafados AUTOCONTENIDOS (ADR Canvas:
    /// un SVG que empieza con '&lt;svg'; o una imagen data-URL 'data:image') se emiten como MARKUP sin escapar
    /// (Chromium los renderiza al generar el PDF); el resto se formatea y se escapa normal para prevenir HTML.</summary>
    private static string EmitField(string? format, string? raw, string? canvasOptionsJson,
        IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string?> fieldFormat, string numero, string tarea, DateTimeOffset fecha)
    {
        var v = raw?.TrimStart();
        if (!string.IsNullOrEmpty(v))
        {
            // Canvas (croquis, ADR-0080): SVG suelto (legacy) o {"v":1,"pages":[...]} multipagina -> N hojas,
            // una por pagina, con salto de pagina y "{label} X de N". Si el campo tiene printHeader en su
            // options_json, se repite ese cabezote (con sus {{campo.x}} resueltos) arriba de cada hoja.
            if (v.StartsWith("<svg", StringComparison.OrdinalIgnoreCase)
                || (v[0] == '{' && FormCanvasHtml.IsCanvasValue(raw)))
            {
                var (header, counter, skipFirst, footer) = ParseCanvasPrint(canvasOptionsJson);
                var resolvedHeader = string.IsNullOrWhiteSpace(header) ? null : ResolveHeaderTokens(header!, values, fieldFormat, numero, tarea, fecha);
                var resolvedFooter = string.IsNullOrWhiteSpace(footer) ? null : ResolveHeaderTokens(footer!, values, fieldFormat, numero, tarea, fecha);
                return FormCanvasHtml.Render(raw, resolvedHeader, counter, skipFirst, resolvedFooter);
            }
            if (v.StartsWith("data:image", StringComparison.OrdinalIgnoreCase))
            {
                return "<img src=\"" + raw!.Trim() + "\" style=\"max-width:100%;height:auto\" alt=\"\" />";
            }
        }
        return Esc(FormatCell(format, raw));
    }

    /// <summary>Lee del options_json del campo Canvas el cabezote de impresion (printHeader, HTML con tokens
    /// {{campo.x}}), la etiqueta del contador (printCounterLabel, default "Grafico") y si se OMITE el cabezote
    /// en la primera hoja (printHeaderSkipFirst, default false: cabezote en todas las hojas).</summary>
    private static (string? header, string counter, bool skipFirst, string? footer) ParseCanvasPrint(string? optionsJson)
    {
        string? header = null; var counter = "Grafico"; var skipFirst = false; string? footer = null;
        if (!string.IsNullOrWhiteSpace(optionsJson))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(optionsJson);
                if (doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    if (doc.RootElement.TryGetProperty("printHeader", out var h) && h.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        var s = h.GetString();
                        if (!string.IsNullOrWhiteSpace(s)) { header = s; }
                    }
                    if (doc.RootElement.TryGetProperty("printCounterLabel", out var c) && c.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        var s = c.GetString();
                        if (!string.IsNullOrWhiteSpace(s)) { counter = s!.Trim(); }
                    }
                    // Omitir el cabezote en la 1a hoja: bool true, o el numero 1 (compat con "true"/1).
                    if (doc.RootElement.TryGetProperty("printHeaderSkipFirst", out var sf))
                    {
                        skipFirst = sf.ValueKind == System.Text.Json.JsonValueKind.True
                            || (sf.ValueKind == System.Text.Json.JsonValueKind.String && bool.TryParse(sf.GetString(), out var b) && b);
                    }
                    // Pie por hoja (HTML con {{campo.x}}), analogo a printHeader.
                    if (doc.RootElement.TryGetProperty("printFooter", out var f) && f.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        var s = f.GetString();
                        if (!string.IsNullOrWhiteSpace(s)) { footer = s; }
                    }
                }
            }
            catch (System.Text.Json.JsonException) { /* config invalida: sin cabezote */ }
        }
        return (header, counter, skipFirst, footer);
    }

    /// <summary>Resuelve los {{campo.x}} del cabezote contra los valores del registro (mismo criterio que los
    /// campos: valor formateado y ESCAPADO) y los {{barcode:...}} (SVG inline). El HTML del cabezote
    /// (etiquetas) es de config y NO se escapa. Recibe <paramref name="numero"/> para {{barcode:numero}}.</summary>
    private static string ResolveHeaderTokens(string template,
        IReadOnlyDictionary<string, string> values, IReadOnlyDictionary<string, string?> fieldFormat, string numero, string tarea, DateTimeOffset fecha)
    {
        var html = Regex.Replace(template, @"\{\{\s*campo\.([a-zA-Z0-9_]+)\s*\}\}", m =>
        {
            var code = m.Groups[1].Value;
            return values.TryGetValue(code, out var raw) ? Esc(FormatCell(fieldFormat.GetValueOrDefault(code), raw)) : string.Empty;
        });
        // Codigo de barras ({{barcode:numero|tarea|campo.x}}), QR ({{qr:...}}) y fechas
        // ({{fecha}}/{{fechahora}}/{{impreso}}), igual que en el cuerpo, para que el cabezote/pie los soporte.
        return ResolveDateTokens(ResolveQr(ResolveBarcodes(html, values, numero, tarea), values, numero, tarea), fecha);
    }

    /// <summary>Resuelve los marcadores de codigo de barras: <c>{{barcode:numero}}</c> (codifica el numero de
    /// registro) y <c>{{barcode:campo.codigo}}</c> (codifica el valor de un campo). Sintaxis opcional de altura:
    /// <c>{{barcode:target:48}}</c> (px, default 44). Emite un SVG Code39 INLINE (sin escapar); vacio si el
    /// valor no tiene caracteres codificables.</summary>
    private static string ResolveBarcodes(string html, IReadOnlyDictionary<string, string> values, string numero, string tarea)
        => Regex.Replace(html, @"\{\{\s*barcode:\s*(numero|tarea|campo\.[a-zA-Z0-9_]+)\s*(?::\s*(\d+)\s*)?\}\}", m =>
        {
            var target = m.Groups[1].Value;
            var data = target switch
            {
                "numero" => numero,
                "tarea" => tarea,
                _ => values.TryGetValue(target.Substring("campo.".Length), out var v) ? v : string.Empty
            };
            if (string.IsNullOrWhiteSpace(data)) { return string.Empty; }
            var height = m.Groups[2].Success && int.TryParse(m.Groups[2].Value, out var h) ? h : 44;
            return Barcode.Code39Svg(data, height);
        });

    /// <summary>Resuelve los marcadores de codigo QR: <c>{{qr:numero}}</c> (codifica el numero de registro),
    /// <c>{{qr:tarea}}</c> (numero de la tarea) y <c>{{qr:campo.codigo}}</c> (valor de un campo). Sintaxis
    /// opcional de lado: <c>{{qr:target:120}}</c> (px, clamp 40..400, default 110). Emite un SVG QR (correccion
    /// de errores H) INLINE (sin escapar); vacio si el valor esta vacio.</summary>
    private static string ResolveQr(string html, IReadOnlyDictionary<string, string> values, string numero, string tarea)
        => Regex.Replace(html, @"\{\{\s*qr:\s*(numero|tarea|campo\.[a-zA-Z0-9_]+)\s*(?::\s*(\d+)\s*)?\}\}", m =>
        {
            var target = m.Groups[1].Value;
            var data = target switch
            {
                "numero" => numero,
                "tarea" => tarea,
                _ => values.TryGetValue(target.Substring("campo.".Length), out var v) ? v : string.Empty
            };
            if (string.IsNullOrWhiteSpace(data)) { return string.Empty; }
            var side = m.Groups[2].Success && int.TryParse(m.Groups[2].Value, out var s) ? Math.Clamp(s, 40, 400) : 110;
            return Barcode.QrSvg(data, side);
        });
}
