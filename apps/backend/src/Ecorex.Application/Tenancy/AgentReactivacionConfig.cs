using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Un PASO de la secuencia de reactivacion. Tras <see cref="OffsetHoras"/> horas de inactividad (contadas
/// desde el ULTIMO mensaje del cliente), se emite un mensaje. Dentro de la ventana de 24h de Meta se usa
/// <see cref="MensajeTexto"/> (texto libre); fuera de ella se usa <see cref="Plantilla"/> (HSM aprobada). Si
/// el paso no tiene plantilla y la ventana esta cerrada, el paso se OMITE (nunca texto libre &gt;24h).
/// </summary>
public sealed record AgentReactivacionPaso(
    int OffsetHoras = 24,
    string? MensajeTexto = null,
    string? Plantilla = null,
    string? Idioma = null,
    bool Habilitado = true);

/// <summary>
/// Configuracion de REACTIVACION del agente. Se serializa a <see cref="Domain.Entities.AiAgent.ReactivacionJson"/>.
/// Mismo patron que <see cref="AgentCierreConfig"/> (JSON en el agente, sin tabla de pasos).
/// VENTANA HORARIA (opcional, hora LOCAL del tenant): <see cref="VentanaInicioHora"/>..<see cref="VentanaFinHora"/>
/// (0-23; el fin es EXCLUSIVO: 7..20 permite de 07:00 a 19:59) y <see cref="DiasPermitidos"/>. Fuera de la ventana
/// la reactivacion NO envia y NO avanza el paso: solo se POSPONE a la proxima corrida dentro de la ventana.
/// Nulos/vacios = sin restriccion (24/7, todos los dias). Si inicio &gt; fin la ventana cruza la medianoche
/// (20..6 = de 20:00 a 05:59).
/// </summary>
public sealed record AgentReactivacionConfig(
    bool Habilitada = false,
    IReadOnlyList<AgentReactivacionPaso>? Pasos = null,
    int? VentanaInicioHora = null,
    int? VentanaFinHora = null,
    IReadOnlyList<DayOfWeek>? DiasPermitidos = null)
{
    public static readonly AgentReactivacionConfig Empty = new(false, Array.Empty<AgentReactivacionPaso>());

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Parsea el JSON almacenado. Null/vacio/invalido =&gt; configuracion vacia (sin reactivacion).</summary>
    public static AgentReactivacionConfig Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Empty; }
        try
        {
            var cfg = JsonSerializer.Deserialize<AgentReactivacionConfig>(json, JsonOpts);
            return cfg is null ? Empty : cfg with { Pasos = cfg.Pasos ?? Array.Empty<AgentReactivacionPaso>() };
        }
        catch { return Empty; }
    }

    public string Serialize() => JsonSerializer.Serialize(this, JsonOpts);

    /// <summary>Pasos HABILITADOS ordenados por horas de inactividad (el orden en que deben dispararse).</summary>
    [JsonIgnore]
    public IReadOnlyList<AgentReactivacionPaso> PasosActivos =>
        (Pasos ?? Array.Empty<AgentReactivacionPaso>())
            .Where(p => p.Habilitado && p.OffsetHoras >= 0)
            .OrderBy(p => p.OffsetHoras)
            .ToList();

    /// <summary>true si no hay nada que hacer (deshabilitada o sin pasos activos).</summary>
    [JsonIgnore]
    public bool IsNoop => !Habilitada || PasosActivos.Count == 0;

    /// <summary>true si hay restriccion de hora o de dia (si no, la reactivacion corre 24/7).</summary>
    [JsonIgnore]
    public bool TieneVentana => TieneFranjaHoraria || (DiasPermitidos is { Count: > 0 } d && d.Distinct().Count() < 7);

    // Franja de horas efectiva: ambas horas validas y distintas (inicio == fin se trata como "todo el dia").
    private bool TieneFranjaHoraria =>
        VentanaInicioHora is int i && VentanaFinHora is int f && i is >= 0 and <= 23 && f is >= 0 and <= 23 && i != f;

    /// <summary>
    /// true si a la hora LOCAL <paramref name="local"/> (ya convertida a la zona del tenant) se puede enviar.
    /// Sin ventana configurada siempre es true (comportamiento historico).
    /// </summary>
    public bool PermiteEnviar(DateTime local)
    {
        if (DiasPermitidos is { Count: > 0 } dias && !dias.Contains(local.DayOfWeek)) { return false; }
        if (!TieneFranjaHoraria) { return true; }
        var inicio = VentanaInicioHora!.Value;
        var fin = VentanaFinHora!.Value;
        var h = local.Hour;
        return inicio < fin
            ? h >= inicio && h < fin            // diurna: 7..20
            : h >= inicio || h < fin;           // cruza medianoche: 20..6
    }
}
