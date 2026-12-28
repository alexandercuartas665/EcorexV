using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Forms;

/// <summary>Una franja de calificacion: desde <see cref="Min"/> puntos (inclusive) se llama <see cref="Label"/>.
/// <see cref="Tone"/> es solo presentacion (hot | warm | cold | ok | neutral).</summary>
public sealed record FormScoreBand(int Min, string Label, string? Tone);

/// <summary>Descarte: si <see cref="Field"/> trae CUALQUIERA de <see cref="AnyOf"/>, la calificacion es
/// <see cref="Band"/> con puntaje 0, sin mirar los criterios.</summary>
public sealed record FormScoreDiscard(string Field, IReadOnlyList<string> AnyOf, FormScoreBand Band);

/// <summary>Configuracion del puntaje (vive en el OptionsJson de un Heading como objeto <c>{"score":{...}}</c>).</summary>
public sealed record FormScoreConfig(
    IReadOnlyList<string> Fields,
    IReadOnlyList<FormScoreBand> Bands,
    string? Target,
    string? ScoreField,
    int? Max,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, int>> Points,
    FormScoreDiscard? Discard = null);

/// <summary>Resultado: criterios respondidos de cuantos, puntaje y franja (null mientras no esten todos).
/// <see cref="Discarded"/> = aplico el descarte: 0 criterios, 0 puntos y su propia franja.</summary>
public sealed record FormScoreResult(int Answered, int Total, int Score, int Max, FormScoreBand? Band, bool Discarded = false)
{
    public bool Complete => !Discarded && Total > 0 && Answered == Total;
}

/// <summary>
/// PUNTAJE calculado en vivo (ADR-0216; caso BANT del modal de Leads de CONTACTO CLIENTE). Generico y por
/// configuracion: un Heading declara en su OptionsJson
/// <code>
/// {"score":{"fields":["bant_budget","bant_authority","bant_need","bant_timing"],
///           "target":"estado_lead",
///           "bands":[{"min":80,"label":"Lead Caliente","tone":"hot"},
///                    {"min":50,"label":"Lead Tibio","tone":"warm"},
///                    {"min":0,"label":"Lead Frio","tone":"cold"}]}}
/// </code>
/// Los puntos de cada opcion salen, en orden: del mapa opcional <c>"points":{"campo":{"opcion":25}}</c>; del
/// primer entero del <c>desc</c> de la opcion ("25 puntos"); si no, 0. Con TODOS los criterios respondidos la
/// franja se escribe en <c>target</c> (y el numero en <c>scoreField</c>, opcional); si falta alguno, se
/// limpian. Opcional, <c>"discard":{"field":"estado_contacto","anyOf":["No responde"],"label":"Lead descartado",
/// "tone":"cold"}</c>: con una de esas opciones marcada, el resultado es esa franja con puntaje 0 aunque los
/// criterios sumen mas; al desmarcarla vuelve el puntaje normal.
/// El renderer lo pinta como badge junto al titulo del Heading y el servidor lo recalcula al guardar.
/// </summary>
public static class FormScoreBadge
{
    private static readonly Regex FirstInt = new(@"-?\d+", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100));

    /// <summary>Lee la config del OptionsJson de un Heading. Null si no es un objeto con "score" valido.</summary>
    public static FormScoreConfig? Parse(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson) || !optionsJson.TrimStart().StartsWith('{')) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(optionsJson);
            if (!doc.RootElement.TryGetProperty("score", out var s) || s.ValueKind != JsonValueKind.Object) { return null; }

            var fields = new List<string>();
            if (s.TryGetProperty("fields", out var pf) && pf.ValueKind == JsonValueKind.Array)
            {
                foreach (var f in pf.EnumerateArray())
                {
                    if (f.ValueKind == JsonValueKind.String && f.GetString() is { Length: > 0 } code) { fields.Add(code.Trim()); }
                }
            }
            if (fields.Count == 0) { return null; }

            var bands = new List<FormScoreBand>();
            if (s.TryGetProperty("bands", out var pb) && pb.ValueKind == JsonValueKind.Array)
            {
                foreach (var b in pb.EnumerateArray())
                {
                    if (b.ValueKind != JsonValueKind.Object) { continue; }
                    var label = b.TryGetProperty("label", out var pl) ? pl.GetString() : null;
                    if (string.IsNullOrWhiteSpace(label)) { continue; }
                    var min = b.TryGetProperty("min", out var pm) && TryInt(pm, out var mv) ? mv : 0;
                    var tone = b.TryGetProperty("tone", out var pt) ? pt.GetString() : null;
                    bands.Add(new FormScoreBand(min, label!.Trim(), string.IsNullOrWhiteSpace(tone) ? null : tone.Trim().ToLowerInvariant()));
                }
            }

            var points = new Dictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.OrdinalIgnoreCase);
            if (s.TryGetProperty("points", out var pp) && pp.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in pp.EnumerateObject())
                {
                    if (field.Value.ValueKind != JsonValueKind.Object) { continue; }
                    var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    foreach (var opt in field.Value.EnumerateObject())
                    {
                        if (TryInt(opt.Value, out var n)) { map[opt.Name] = n; }
                    }
                    points[field.Name] = map;
                }
            }

            var target = s.TryGetProperty("target", out var ptg) ? ptg.GetString() : null;
            var scoreField = s.TryGetProperty("scoreField", out var psf) ? psf.GetString() : null;
            int? max = s.TryGetProperty("max", out var pmx) && TryInt(pmx, out var mx) && mx > 0 ? mx : null;
            return new FormScoreConfig(
                fields,
                bands.OrderByDescending(b => b.Min).ToList(),
                string.IsNullOrWhiteSpace(target) ? null : target.Trim(),
                string.IsNullOrWhiteSpace(scoreField) ? null : scoreField.Trim(),
                max,
                points,
                ParseDiscard(s));
        }
        catch (JsonException) { return null; }
    }

    /// <summary>Descarte de la config. Null si falta o le falta el campo, las opciones o el nombre (no descarta).</summary>
    private static FormScoreDiscard? ParseDiscard(JsonElement score)
    {
        if (!score.TryGetProperty("discard", out var d) || d.ValueKind != JsonValueKind.Object) { return null; }
        var field = Text(d, "field");
        var label = Text(d, "label");
        var anyOf = d.TryGetProperty("anyOf", out var pa) && pa.ValueKind == JsonValueKind.Array
            ? pa.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(x => x.Length > 0).ToList()
            : [];
        return field is null || label is null || anyOf.Count == 0
            ? null : new FormScoreDiscard(field, anyOf, new FormScoreBand(0, label, Text(d, "tone")?.ToLowerInvariant()));

        static string? Text(JsonElement e, string name)
            => e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.GetString())
                ? p.GetString()!.Trim() : null;
    }

    /// <summary>Puntos de una opcion respondida del campo <paramref name="field"/>.</summary>
    public static int PointsOf(FormScoreConfig cfg, string field, string answer, IReadOnlyList<FormOption> options)
    {
        if (cfg.Points.TryGetValue(field, out var map) && map.TryGetValue(answer, out var explicitPts)) { return explicitPts; }
        var opt = options.FirstOrDefault(o => string.Equals(o.Id, answer, StringComparison.Ordinal))
                  ?? options.FirstOrDefault(o => string.Equals(o.Label, answer, StringComparison.OrdinalIgnoreCase));
        if (opt?.Desc is { Length: > 0 } desc)
        {
            var m = FirstInt.Match(desc);
            if (m.Success && int.TryParse(m.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)) { return n; }
        }
        return 0;
    }

    /// <summary>Calcula el puntaje con los valores actuales. <paramref name="optionsOf"/> da las opciones
    /// de cada campo criterio (para leer los puntos del desc).</summary>
    public static FormScoreResult Compute(
        FormScoreConfig cfg, Func<string, string?> getValue, Func<string, IReadOnlyList<FormOption>> optionsOf)
    {
        var answered = 0;
        var score = 0;
        var maxAuto = 0;
        foreach (var field in cfg.Fields)
        {
            var options = optionsOf(field);
            maxAuto += options.Count == 0 ? 0 : options.Max(o => PointsOf(cfg, field, o.Id, options));
            var v = getValue(field);
            if (string.IsNullOrWhiteSpace(v)) { continue; }
            answered++;
            score += PointsOf(cfg, field, v!, options);
        }
        var max = cfg.Max ?? (maxAuto > 0 ? maxAuto : 100);
        if (cfg.Discard is { } discard && discard.AnyOf.Any(o => FormVisibilityEvaluator.Test(discard.Field, "includes", o, getValue)))
        {
            return new FormScoreResult(0, cfg.Fields.Count, 0, max, discard.Band, Discarded: true);
        }
        var complete = answered == cfg.Fields.Count;
        var band = complete ? cfg.Bands.FirstOrDefault(b => score >= b.Min) : null;
        return new FormScoreResult(answered, cfg.Fields.Count, score, max, band);
    }

    /// <summary>Valores a escribir en el documento: (campo, valor) para target y scoreField. Incompleto -> null.</summary>
    public static IEnumerable<(string Field, string? Value)> Outputs(FormScoreConfig cfg, FormScoreResult r)
    {
        if (cfg.Target is { } t) { yield return (t, r.Band?.Label); }
        if (cfg.ScoreField is { } sf)
        {
            yield return (sf, r.Complete || r.Discarded ? r.Score.ToString(CultureInfo.InvariantCulture) : null);
        }
    }

    /// <summary>Texto del badge: "Lead Caliente - 85/100" o "Faltan N criterio(s)" / "Sin calificar".</summary>
    public static string BadgeText(FormScoreResult r)
    {
        if (r.Band is { } b) { return $"{b.Label} - {r.Score}/{r.Max}"; }
        if (r.Complete) { return $"{r.Score}/{r.Max}"; }
        return r.Answered == 0 ? "Sin calificar" : $"Faltan {r.Total - r.Answered} criterio(s)";
    }

    private static bool TryInt(JsonElement e, out int value)
    {
        value = 0;
        return e.ValueKind switch
        {
            JsonValueKind.Number => e.TryGetInt32(out value),
            JsonValueKind.String => int.TryParse(e.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value),
            _ => false,
        };
    }
}
