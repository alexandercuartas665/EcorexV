using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ecorex.Application.Common;
using Ecorex.Application.Notifications;

namespace Ecorex.Application.DataContainers;

/// <summary>Cuando se manda el aviso de fin de corrida de un proceso de importacion (ADR-0226).</summary>
public enum ImportNotifyCuando
{
    /// <summary>Siempre que la corrida termine (ok o con error).</summary>
    Siempre = 0,

    /// <summary>Solo si la corrida termino bien.</summary>
    SoloOk = 1,

    /// <summary>Solo si termino bien y trajo algo: insertadas + actualizadas &gt; 0.</summary>
    SoloConCambios = 2,

    /// <summary>Solo si fallo.</summary>
    SoloFallo = 3
}

/// <summary>
/// "Avisar al terminar" de un <see cref="Domain.Entities.ImportProcess"/> (ADR-0226), guardado en
/// <c>ImportProcess.NotifyJson</c> (camelCase, enums como texto). Mismos canales que el paso Notificar del dron:
/// grupo de WhatsApp (texto libre), plantilla aprobada de WhatsApp a usuarios o numeros, correo y Telegram.
/// El texto lo escribe el operador con tokens de la corrida ({corrida.insertadas}, {proceso.nombre}, {hoy}...).
/// </summary>
public sealed record ImportNotifyConfig
{
    public bool Activo { get; init; } = true;

    public ImportNotifyCuando Cuando { get; init; } = ImportNotifyCuando.SoloOk;

    public NotifyChannel Canal { get; init; } = NotifyChannel.WhatsAppGrupo;

    /// <summary>Usuarios del tenant (correo o WhatsApp con plantilla).</summary>
    public List<Guid>? UsuarioIds { get; init; }

    /// <summary>Numeros de WhatsApp sueltos (canal WhatsApp con plantilla); se normalizan a E.164.</summary>
    public List<string>? Telefonos { get; init; }

    /// <summary>Correos sueltos (canal Correo).</summary>
    public List<string>? Correos { get; init; }

    /// <summary>Linea de WhatsApp (plantilla o grupo).</summary>
    public Guid? LineaId { get; init; }

    public string? Plantilla { get; init; }

    public string? Idioma { get; init; }

    /// <summary>Variables de la plantilla de WhatsApp: variable -&gt; expresion con tokens.</summary>
    public Dictionary<string, string>? Variables { get; init; }

    /// <summary>JID del grupo de WhatsApp (...@g.us).</summary>
    public string? GrupoJid { get; init; }

    public string? ChatId { get; init; }

    /// <summary>Asunto del correo (con tokens).</summary>
    public string? Asunto { get; init; }

    /// <summary>Cuerpo del aviso (con tokens). Ahi el operador pega el enlace publico del libro, o usa {libro.enlace}.</summary>
    public string? Mensaje { get; init; }

    /// <summary>Libro de indicadores cuyo enlace publico vigente pone el token {libro.enlace}.</summary>
    public Guid? LibroId { get; init; }
}

/// <summary>Resultado de un envio de aviso (prueba o real).</summary>
public sealed record ImportNotifyOutcome(bool Ok, int Enviados, int Fallidos, string Detalle);

/// <summary>Datos de una corrida para armar los tokens del aviso.</summary>
public sealed record ImportNotifyRun(
    bool Ok, int Inserted, int Updated, int Deleted, DateTimeOffset Inicio, DateTimeOffset? Fin, string? Detalle);

/// <summary>Reglas PURAS del aviso de fin de corrida (condicion, tokens, normalizacion), unit-testables.</summary>
public static class ImportNotifyRules
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Largo maximo de la columna NotifyJson.</summary>
    public const int MaxJson = 4000;

    public const string DefaultMensaje =
        "{proceso.nombre}: corrida {corrida.resultado} el {corrida.fin}. Insertadas {corrida.insertadas}, actualizadas {corrida.actualizadas}.";

    public const string DefaultAsunto = "{proceso.nombre}: corrida {corrida.resultado}";

    public static ImportNotifyConfig? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<ImportNotifyConfig>(json, Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Serialize(ImportNotifyConfig cfg) => JsonSerializer.Serialize(cfg, Web);

    /// <summary>True si con este resultado corresponde avisar.</summary>
    public static bool DebeAvisar(ImportNotifyCuando cuando, bool ok, int inserted, int updated) => cuando switch
    {
        ImportNotifyCuando.Siempre => true,
        ImportNotifyCuando.SoloOk => ok,
        ImportNotifyCuando.SoloConCambios => ok && inserted + updated > 0,
        ImportNotifyCuando.SoloFallo => !ok,
        _ => false
    };

    /// <summary>Error de configuracion (lo que falte es del operador, no del envio); null si esta completa.</summary>
    public static string? Validar(ImportNotifyConfig cfg)
    {
        return cfg.Canal switch
        {
            NotifyChannel.WhatsAppGrupo when cfg.LineaId is null || string.IsNullOrWhiteSpace(cfg.GrupoJid)
                => "Grupo de WhatsApp: elige la linea y el grupo (JID ...@g.us).",
            NotifyChannel.Telegram when string.IsNullOrWhiteSpace(cfg.ChatId)
                => "Telegram: indica el chat (id).",
            NotifyChannel.WhatsApp when cfg.LineaId is null || string.IsNullOrWhiteSpace(cfg.Plantilla)
                => "WhatsApp: elige la linea y la plantilla aprobada.",
            NotifyChannel.WhatsApp when (cfg.UsuarioIds?.Count ?? 0) == 0 && NormalizarTelefonos(cfg.Telefonos).Count == 0
                => "WhatsApp: elige usuarios o escribe al menos un numero valido.",
            NotifyChannel.Correo when (cfg.UsuarioIds?.Count ?? 0) == 0 && NormalizarCorreos(cfg.Correos).Count == 0
                => "Correo: elige usuarios o escribe al menos un correo valido.",
            _ => null
        };
    }

    /// <summary>
    /// Tokens de la corrida. Fechas en la zona del tenant (regla 9). {hoy}, {hoy-N} se resuelven aparte con
    /// <see cref="FechaRelativa.Expandir"/>.
    /// </summary>
    public static Dictionary<string, string> Tokens(ImportNotifyRun run, string? proceso, string? contenedor,
        TimeZoneInfo zona, string? libroNombre = null, string? libroEnlace = null)
    {
        string F(DateTimeOffset? d) => d is DateTimeOffset v
            ? TimeZoneInfo.ConvertTime(v, zona).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            : string.Empty;

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["corrida.resultado"] = run.Ok ? "exitosa" : "con errores",
            ["corrida.ok"] = run.Ok ? "si" : "no",
            ["corrida.insertadas"] = run.Inserted.ToString(CultureInfo.InvariantCulture),
            ["corrida.actualizadas"] = run.Updated.ToString(CultureInfo.InvariantCulture),
            ["corrida.eliminadas"] = run.Deleted.ToString(CultureInfo.InvariantCulture),
            ["corrida.total"] = (run.Inserted + run.Updated).ToString(CultureInfo.InvariantCulture),
            ["corrida.inicio"] = F(run.Inicio),
            ["corrida.fin"] = F(run.Fin),
            ["corrida.detalle"] = run.Detalle ?? string.Empty,
            ["proceso.nombre"] = proceso ?? string.Empty,
            ["contenedor.nombre"] = contenedor ?? string.Empty,
            ["libro.nombre"] = libroNombre ?? string.Empty,
            ["libro.enlace"] = libroEnlace ?? string.Empty
        };
        return map;
    }

    /// <summary>
    /// Sustituye {hoy}/{hoy-N} (fecha del tenant) y luego {ns.clave} del mapa. Un {ns.clave} desconocido queda VACIO
    /// (mismo criterio que los avisos de nodo); el resto del texto no se toca.
    /// </summary>
    public static string Render(string? template, IReadOnlyDictionary<string, string> tokens, DateOnly hoy)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return string.Empty;
        }

        var s = FechaRelativa.Expandir(template, hoy, null, out _);
        return TokenRx.Replace(s, m => tokens.TryGetValue(m.Groups[1].Value, out var v) ? v : string.Empty).Trim();
    }

    private static readonly System.Text.RegularExpressions.Regex TokenRx =
        new(@"\{([A-Za-z_]+\.[A-Za-z0-9_]+)\}", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// Variables de una plantilla de WhatsApp: copia los tokens y pone cada variable (minuscula, sin acentos) con su
    /// expresion renderizada (mismo criterio que el paso Notificar).
    /// </summary>
    public static Dictionary<string, string> Variables(IReadOnlyDictionary<string, string>? variables,
        IReadOnlyDictionary<string, string> tokens, DateOnly hoy)
    {
        var copy = new Dictionary<string, string>(tokens, StringComparer.OrdinalIgnoreCase);
        if (variables is null)
        {
            return copy;
        }

        foreach (var (name, expr) in variables)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(expr))
            {
                continue;
            }

            copy[SinAcentos(name.Trim().ToLowerInvariant())] = Render(expr, tokens, hoy);
        }

        return copy;
    }

    /// <summary>Telefono a E.164: solo digitos; 10 digitos que empiezan por 3 = celular de Colombia (+57).</summary>
    public static string? NormalizarTelefono(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("00", StringComparison.Ordinal))
        {
            digits = digits[2..];
        }

        if (digits.Length == 10 && digits[0] == '3')
        {
            digits = "57" + digits;
        }

        return digits.Length is >= 8 and <= 15 && digits[0] != '0' ? "+" + digits : null;
    }

    public static List<string> NormalizarTelefonos(IEnumerable<string>? phones)
        => phones is null ? [] : phones.Select(NormalizarTelefono).OfType<string>().Distinct(StringComparer.Ordinal).ToList();

    public static List<string> NormalizarCorreos(IEnumerable<string>? correos)
        => correos is null
            ? []
            : correos.Select(c => c?.Trim() ?? string.Empty)
                .Where(c => c.Length is > 3 and <= 254 && c.Contains('@') && !c.Contains(' '))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Parte el texto de un editor (uno por linea, o separados por coma / punto y coma).</summary>
    public static List<string> Partir(string? text)
        => string.IsNullOrWhiteSpace(text)
            ? []
            : text.Split(['\n', '\r', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static string SinAcentos(string s)
    {
        var norm = s.Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(norm.Length);
        foreach (var c in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
    }
}
