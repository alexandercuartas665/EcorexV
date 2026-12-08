using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Workflows;

/// <inheritdoc />
public sealed class NotifyTokenResolver : INotifyTokenResolver
{
    private readonly IApplicationDbContext _db;
    private readonly TimeProvider _clock;

    // Zona del tenant (America/Bogota = UTC-5, sin horario de verano) mientras el Tenant no guarde la suya.
    private static readonly TimeSpan TenantOffset = TimeSpan.FromHours(-5);

    // Meses en espanol para {sistema.fechalarga} (sin depender de la cultura del contenedor).
    private static readonly string[] MesesEs =
    {
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    };

    // {ns.clave}: dos segmentos alfanumericos, insensible a espacios. Ej: {tarea.contacto}, {form.total}.
    private static readonly Regex TokenRegex = new(@"\{\s*([a-zA-Z0-9_]+)\.([a-zA-Z0-9_]+)\s*\}", RegexOptions.Compiled);

    public NotifyTokenResolver(IApplicationDbContext db, TimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<IReadOnlyDictionary<string, string>> BuildAsync(Domain.Entities.TaskItem task, CancellationToken cancellationToken = default)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        void Put(string key, string? value)
        {
            var v = value ?? string.Empty;
            map[key] = v;              // bare (para variables HSM por nombre)
            map["tarea." + key] = v;   // con prefijo (para texto libre {tarea.x})
        }

        // Sistema: fecha/hora actuales (zona del tenant). Se exponen como {sistema.fecha} y, si no colisiona,
        // tambien bare (para una variable HSM llamada p.ej. "fecha").
        var now = _clock.GetUtcNow().ToOffset(TenantOffset);
        void PutSys(string key, string value)
        {
            map["sistema." + key] = value;
            if (!map.ContainsKey(key)) { map[key] = value; }
        }
        PutSys("fecha", now.ToString("yyyy-MM-dd"));
        // Fecha en letras (es-CO), p.ej. "10 de septiembre de 2026": las cartas comerciales la piden escrita.
        // Meses hardcodeados para no depender de que la cultura es-CO exista en el contenedor (InvariantGlobalization).
        PutSys("fechalarga", $"{now.Day} de {MesesEs[now.Month - 1]} de {now.Year}");
        PutSys("hora", now.ToString("HH:mm"));
        PutSys("fechahora", now.ToString("yyyy-MM-dd HH:mm"));

        // Datos de la tarea (mismos alias que el prellenado de formularios).
        var nombre = task.RequesterName ?? string.Empty;
        Put("id", task.Id.ToString());
        Put("numero", task.Number);
        Put("titulo", task.Title);
        Put("cliente", nombre);
        Put("contacto", nombre);
        Put("solicitante", nombre);
        Put("email", task.RequesterEmail);
        Put("correo", task.RequesterEmail);
        Put("telefono", task.RequesterPhone);
        Put("celular", task.RequesterPhone);
        Put("documento", task.RequesterDocument);
        Put("nit", task.RequesterDocument);

        // Usuario ASIGNADO a la tarea (el responsable). Solo con prefijo {usuario.*} (no bare) para no
        // colisionar con las variables del solicitante/tarea. Alimenta los avisos de "tarea asignada"
        // (ej. {usuario.nombre}, {usuario.telefono}) y esta disponible para cualquier notificacion de nodo.
        if (task.AssigneeTenantUserId is Guid assigneeId)
        {
            var asignado = await _db.TenantUsers.AsNoTracking()
                .Where(u => u.Id == assigneeId)
                .Select(u => new { u.Email, u.Phone, Display = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
                .FirstOrDefaultAsync(cancellationToken);
            if (asignado is not null)
            {
                void PutUsuario(string key, string? value) => map["usuario." + key] = value ?? string.Empty;
                PutUsuario("nombre", string.IsNullOrWhiteSpace(asignado.Display) ? asignado.Email : asignado.Display);
                PutUsuario("email", asignado.Email);
                PutUsuario("correo", asignado.Email);
                PutUsuario("telefono", asignado.Phone);
                PutUsuario("celular", asignado.Phone);
            }
        }

        // Empresa: datos de la Entidad PRINCIPAL del tenant (membrete de documentos, {empresa.*}).
        // Solo con prefijo (no bare): evita colisionar con variables de tarea/formulario.
        var empresa = await _db.Entidades.AsNoTracking()
            .Where(e => e.IsActive && !e.IsArchived)
            .OrderByDescending(e => e.IsPrincipal).ThenBy(e => e.SortOrder).ThenBy(e => e.Codigo)
            .FirstOrDefaultAsync(cancellationToken);
        if (empresa is not null)
        {
            void PutEmp(string key, string? value) => map["empresa." + key] = value ?? string.Empty;
            var nit = empresa.TaxId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(empresa.TaxIdDv)) { nit = nit + "-" + empresa.TaxIdDv; }
            PutEmp("razonsocial", empresa.Nombre);
            PutEmp("nombre", empresa.Nombre);
            PutEmp("nombrecomercial", empresa.NombreComercial);
            PutEmp("sigla", empresa.Sigla);
            PutEmp("nit", nit);
            PutEmp("taxid", empresa.TaxId);
            PutEmp("direccion", empresa.Direccion);
            PutEmp("ciudad", empresa.Ciudad);
            PutEmp("departamento", empresa.Departamento);
            PutEmp("pais", empresa.Pais);
            PutEmp("telefono", empresa.Telefono);
            PutEmp("email", empresa.Email);
            PutEmp("correo", empresa.Email);
            PutEmp("web", empresa.Web);
            PutEmp("representantelegal", empresa.RepresentanteLegal);
            // Logo listo para <img src="{empresa.logo}">: si ya es data URI se usa tal cual; si es base64
            // "pelado" se le antepone el prefijo PNG. Vacio si el tenant no cargo logo.
            var logo = empresa.LogoBase64;
            if (!string.IsNullOrWhiteSpace(logo) && !logo.TrimStart().StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                logo = "data:image/png;base64," + logo.Trim();
            }
            PutEmp("logo", logo);
        }

        // Tercero del Directorio (000232) enlazado a la tarea: tokens {tercero.*} y alias {directorio.*}
        // (ADR-0114 Ola 3). Columnas + campos dinamicos de las fichas (jsonb) -> p.ej. {directorio.direccion}.
        if (task.TerceroId is Guid terceroId)
        {
            var tercero = await _db.Terceros.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == terceroId, cancellationToken);
            if (tercero is not null)
            {
                void PutTercero(string key, string? value)
                {
                    var norm = NormalizeKey(key);
                    if (norm.Length == 0) { return; }
                    var v = value ?? string.Empty;
                    map.TryAdd("tercero." + norm, v);
                    map.TryAdd("directorio." + norm, v);
                }
                PutTercero("nombre", tercero.Nombre);
                PutTercero("razonsocial", tercero.Nombre);
                PutTercero("ciudad", tercero.Ciudad);
                PutTercero("email", tercero.Email);
                PutTercero("correo", tercero.Email);
                PutTercero("telefono", tercero.Telefono);
                PutTercero("celular", tercero.Telefono);
                PutTercero("sector", tercero.Sector);
                PutTercero("cargo", tercero.Cargo);
                PutTercero("tipo", tercero.Tipo.ToString());
                PutTercero("identificacion", tercero.IdValor);
                PutTercero("nit", tercero.IdValor);
                PutTercero("documento", tercero.IdValor);
                PutTercero("idtipo", tercero.IdTipo.ToString());
                // Campos de las fichas dinamicas: los de columna ya estan puestos y ganan (TryAdd no pisa).
                AddFichasTokens(map, tercero.FichasJson);
            }
        }

        // Datos de los formularios anclados a la tarea (Reference == numero o "numero-n"). Primer valor no
        // vacio por codigo de campo. Se exponen como {form.<codigo>} y, si no colisiona con la tarea, tambien bare.
        var anchored = await AnchoredToTask(_db.FormResponses.AsNoTracking(), task.Number)
            .Select(r => new { r.DefinitionId, r.Data })
            .ToListAsync(cancellationToken);
        // Campos de lista que guardan el ID de una fuente del sistema (usuarios, origenes de compra): el aviso
        // debe decir el NOMBRE ({form.solicitante} = "Richard Gonzalez", no su Guid).
        var defIds = anchored.Select(r => r.DefinitionId).Distinct().ToList();
        var sourced = defIds.Count == 0
            ? []
            : (await _db.FormQuestions.AsNoTracking()
                .Where(q => defIds.Contains(q.DefinitionId)
                    && (q.ControlType == Domain.Enums.FormControlType.Select
                        || q.ControlType == Domain.Enums.FormControlType.Radio
                        || q.ControlType == Domain.Enums.FormControlType.MultiCheck))
                .Select(q => new { q.FieldCode, q.SourceKind })
                .ToListAsync(cancellationToken))
                .Where(q => Forms.FormSourceLabels.Supports(q.SourceKind))
                .ToList();
        Dictionary<string, IReadOnlyDictionary<string, string>>? fieldLabels = null;
        if (sourced.Count > 0)
        {
            var labels = await Forms.FormSourceLabels.LoadAsync(_db, task.TenantId, sourced.Select(q => q.SourceKind), cancellationToken);
            fieldLabels = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var q in sourced)
            {
                if (labels.TryGetValue(q.SourceKind, out var l)) { fieldLabels.TryAdd(q.FieldCode, l); }
            }
        }
        AddFormTokens(map, anchored.Select(r => r.Data), fieldLabels);

        return map;
    }

    /// <summary>
    /// Respuestas de formulario ancladas a la tarea (Reference == numero o "numero-n"), en el orden en que
    /// ganan el "primer valor no vacio": primero la marcada IsActive y luego la mas antigua.
    /// OJO: IsActive NO significa "vigente"; es la marca EXCLUSIVA y OPCIONAL de "formulario principal de la
    /// tarea" (ADR-0065) y casi nunca esta puesta. Antes se filtraba por IsActive y {form.*} quedaba vacio
    /// casi siempre (bug 2026-11-16, SOLDARCO T00084). Mismo criterio que NodeNotifyService.ResolveFormPdfAsync.
    /// Las borradas (IsDeleted) ya las excluye el filtro global.
    /// </summary>
    internal static IQueryable<Domain.Entities.FormResponse> AnchoredToTask(
        IQueryable<Domain.Entities.FormResponse> source, string num) =>
        source.Where(r => r.Reference == num || (r.Reference != null && r.Reference.StartsWith(num + "-")))
            .OrderByDescending(r => r.IsActive)
            .ThenBy(r => r.CreatedAt);

    /// <summary>Vuelca los campos de las respuestas como {form.codigo} (y bare sin pisar); primer valor no vacio gana.</summary>
    /// <param name="fieldLabels">Opcional: codigo de campo -&gt; (id -&gt; nombre) para los campos que guardan el ID de
    /// una fuente del sistema; su valor se traduce al nombre antes de exponerlo.</param>
    internal static void AddFormTokens(Dictionary<string, string> map, IEnumerable<string?> datas,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? fieldLabels = null)
    {
        foreach (var data in datas)
        {
            if (string.IsNullOrWhiteSpace(data)) { continue; }
            try
            {
                using var doc = JsonDocument.Parse(data);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) { continue; }
                foreach (var field in doc.RootElement.EnumerateObject())
                {
                    var value = ReadFieldValue(field.Value);
                    if (string.IsNullOrWhiteSpace(value)) { continue; }
                    if (fieldLabels is not null && fieldLabels.TryGetValue(field.Name, out var labels))
                    {
                        value = Forms.FormSourceLabels.Translate(value!, labels);
                    }
                    var formKey = "form." + field.Name;
                    if (!map.ContainsKey(formKey)) { map[formKey] = value!; }       // primer valor gana
                    if (!map.ContainsKey(field.Name)) { map[field.Name] = value!; } // bare, sin pisar los de tarea
                    // Campos NUMERICOS: ademas {form.<codigo>_fmt} con separador de miles (es-CO: 607.860; hasta 2
                    // decimales). Token aparte para no cambiar el valor crudo que usan expresiones/variables.
                    if (FormatNumber(field.Value, value!) is { } fmt) { map.TryAdd(formKey + "_fmt", fmt); }
                }
            }
            catch (JsonException) { /* respuesta corrupta: se ignora */ }
        }
    }

    public string Render(string? template, IReadOnlyDictionary<string, string> tokens)
    {
        if (string.IsNullOrEmpty(template)) { return string.Empty; }
        return TokenRegex.Replace(template, m =>
        {
            var key = m.Groups[1].Value + "." + m.Groups[2].Value;
            return tokens.TryGetValue(key, out var v) ? v : string.Empty;
        });
    }

    // Aplana los campos de las fichas dinamicas del tercero (jsonb: ficha -> campo -> valor) y los expone
    // como {directorio.<campo>} y {tercero.<campo>}. TryAdd: no pisa los tokens de columna ya puestos ni el
    // primer valor no vacio de un campo repetido entre fichas.
    private static void AddFichasTokens(IDictionary<string, string> map, string? fichasJson)
    {
        if (string.IsNullOrWhiteSpace(fichasJson)) { return; }
        try
        {
            using var doc = JsonDocument.Parse(fichasJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) { return; }
            foreach (var ficha in doc.RootElement.EnumerateObject())
            {
                if (ficha.Value.ValueKind != JsonValueKind.Object) { continue; }
                foreach (var campo in ficha.Value.EnumerateObject())
                {
                    var value = ReadFieldValue(campo.Value);
                    if (string.IsNullOrWhiteSpace(value)) { continue; }
                    var norm = NormalizeKey(campo.Name);
                    if (norm.Length == 0) { continue; }
                    map.TryAdd("directorio." + norm, value!);
                    map.TryAdd("tercero." + norm, value!);
                }
            }
        }
        catch (JsonException) { /* fichas corruptas: se ignoran */ }
    }

    // Normaliza una clave a los caracteres que admite el token {ns.clave} ([a-z0-9_]): sin tildes, en
    // minuscula, espacios/guiones -> '_', el resto se descarta. "Direccion" -> "direccion".
    private static string NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) { return string.Empty; }
        var normalized = key.Trim().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == System.Globalization.UnicodeCategory.NonSpacingMark) { continue; }
            if (ch is ' ' or '-') { sb.Append('_'); }
            else if (char.IsLetterOrDigit(ch) && ch < 128) { sb.Append(char.ToLowerInvariant(ch)); }
            else if (ch == '_') { sb.Append('_'); }
        }
        return sb.ToString().Trim('_');
    }

    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-CO");

    /// <summary>Valor de un campo de tipo Number/Currency con separador de miles es-CO; null si no es numerico.</summary>
    internal static string? FormatNumber(JsonElement field, string value)
    {
        if (field.ValueKind != JsonValueKind.Object || !field.TryGetProperty("type", out var t)
            || t.ValueKind != JsonValueKind.String) { return null; }
        var tipo = t.GetString();
        if (!string.Equals(tipo, "Number", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(tipo, "Currency", StringComparison.OrdinalIgnoreCase)) { return null; }
        return decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var n)
            ? n.ToString("#,##0.##", Es) : null;
    }

    // Lee el valor de un campo del Data ({ code: { value, type } }); tolera value string o escalar.
    private static string? ReadFieldValue(JsonElement field)
    {
        if (field.ValueKind == JsonValueKind.Object && field.TryGetProperty("value", out var v))
        {
            return v.ValueKind == JsonValueKind.String ? v.GetString() : (v.ValueKind is JsonValueKind.Null ? null : v.ToString());
        }
        if (field.ValueKind == JsonValueKind.String) { return field.GetString(); }
        return null;
    }
}
