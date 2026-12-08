using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Ritmo humano de publicacion en Facebook/Instagram (ADR-0227), para no disparar los controles anti-abuso de
/// Meta. Reglas PURAS (sin BD ni reloj): se prueban solas.
/// - Franja: solo entre HoraInicio y HoraFin, hora local del tenant.
/// - Tope diario: MaxFeedPorDia (feed y reels) y MaxHistoriasPorDia, por red y por dia local.
/// - Separacion: MinutosEntre desde la ultima publicacion de la misma pagina (cualquier red).
/// - Variacion: al reprogramar se suman 0..MinutosVariacion minutos al azar.
/// </summary>
public static class MetaPacing
{
    /// <summary>Una publicacion ya hecha (o en curso) de la misma pagina, para medir separacion y topes.</summary>
    public sealed record Hecha(DateTimeOffset AtUtc, MarketingChannel Channel, MarketingPublicationFormat Formato);

    /// <summary>Ajustes de ritmo de una pagina.</summary>
    public sealed record Ajustes(int MaxFeedPorDia, int MaxHistoriasPorDia, int MinutosEntre, int MinutosVariacion,
        TimeOnly HoraInicio, TimeOnly HoraFin)
    {
        public static Ajustes De(MarketingMetaConnection c)
            => new(c.MaxFeedPorDia, c.MaxHistoriasPorDia, c.MinutosEntre, c.MinutosVariacion, c.HoraInicio, c.HoraFin);
    }

    /// <summary>Valida los ajustes que edita el usuario. Null si sirven, o el error.</summary>
    public static string? ValidarAjustes(int maxFeed, int maxHistorias, int minutosEntre, int variacion, TimeOnly inicio, TimeOnly fin)
    {
        if (maxFeed is < 1 or > 50) { return "Publicaciones de muro por dia: entre 1 y 50."; }
        if (maxHistorias is < 1 or > 50) { return "Historias por dia: entre 1 y 50."; }
        if (minutosEntre is < 0 or > 720) { return "Separacion entre publicaciones: entre 0 y 720 minutos."; }
        if (variacion is < 0 or > 120) { return "Variacion aleatoria: entre 0 y 120 minutos."; }
        if (fin <= inicio) { return "La hora final de publicacion debe ser posterior a la inicial."; }
        if ((fin - inicio).TotalMinutes < 60) { return "Deja al menos una hora de franja para publicar."; }
        return null;
    }

    /// <summary>
    /// Proximo momento (UTC) en que se puede publicar, o null si se puede ya (<paramref name="nowUtc"/>).
    /// <paramref name="hechas"/>: publicaciones de la misma pagina (todas las redes) de las ultimas ~48 h.
    /// <paramref name="random"/>: devuelve un entero en [0, max] (inyectable para pruebas).
    /// </summary>
    public static DateTimeOffset? SiguienteHueco(DateTimeOffset nowUtc, TimeZoneInfo tz, Ajustes a, MarketingChannel canal,
        MarketingPublicationFormat formato, IReadOnlyList<Hecha> hechas, Func<int, int> random)
    {
        var candidato = nowUtc;
        // Varias vueltas: mover por separacion puede sacar de la franja, y mover de dia puede chocar con el tope.
        for (var vuelta = 0; vuelta < 40; vuelta++)
        {
            var antes = candidato;

            // 1) Separacion con la ultima publicacion de la pagina.
            if (a.MinutosEntre > 0)
            {
                var ultima = hechas.Where(h => h.AtUtc <= candidato).Select(h => (DateTimeOffset?)h.AtUtc).Max();
                if (ultima is DateTimeOffset u && candidato < u.AddMinutes(a.MinutosEntre))
                {
                    candidato = u.AddMinutes(a.MinutosEntre);
                }
            }

            // 2) Franja horaria local.
            var local = TimeZoneInfo.ConvertTime(candidato, tz);
            var hora = TimeOnly.FromDateTime(local.DateTime);
            if (hora < a.HoraInicio)
            {
                candidato = Local(tz, DateOnly.FromDateTime(local.DateTime), a.HoraInicio);
            }
            else if (hora >= a.HoraFin)
            {
                candidato = Local(tz, DateOnly.FromDateTime(local.DateTime).AddDays(1), a.HoraInicio);
            }

            // 3) Tope diario de esa red y formato (dia local del candidato).
            var dia = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(candidato, tz).DateTime);
            var esHistoria = formato == MarketingPublicationFormat.Historia;
            var tope = esHistoria ? a.MaxHistoriasPorDia : a.MaxFeedPorDia;
            var delDia = hechas.Count(h => h.Channel == canal
                && (h.Formato == MarketingPublicationFormat.Historia) == esHistoria
                && DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(h.AtUtc, tz).DateTime) == dia);
            if (delDia >= tope)
            {
                candidato = Local(tz, dia.AddDays(1), a.HoraInicio);
            }

            if (candidato == antes) { break; }
        }

        if (candidato <= nowUtc) { return null; }
        var extra = a.MinutosVariacion > 0 ? random(a.MinutosVariacion) : 0;
        var final = candidato.AddMinutes(extra);
        // La variacion no debe sacar la publicacion de la franja.
        var lf = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(final, tz).DateTime);
        return lf >= a.HoraFin || lf < a.HoraInicio ? candidato : final;
    }

    private static DateTimeOffset Local(TimeZoneInfo tz, DateOnly dia, TimeOnly hora)
    {
        var dt = dia.ToDateTime(hora, DateTimeKind.Unspecified);
        return new DateTimeOffset(dt, tz.GetUtcOffset(dt)).ToUniversalTime();
    }
}
