using Ecorex.Application.Forms;
using Xunit;

namespace Ecorex.Application.Tests.Forms;

// ADR-0216: PUNTAJE en vivo (calificacion BANT del modal de Leads). Puntos por el desc de la opcion
// ("25 puntos") igual que la config de FRM-CRM-LEAD en prod; franjas >=80 Caliente, >=50 Tibio, resto Frio.
public class FormScoreBadgeTests
{
    private const string Cfg = """
    {"score":{"fields":["bant_budget","bant_authority","bant_need","bant_timing"],"target":"estado_lead",
      "bands":[{"min":80,"label":"Lead Caliente","tone":"hot"},{"min":50,"label":"Lead Tibio","tone":"warm"},{"min":0,"label":"Lead Frio","tone":"cold"}]}}
    """;

    private static readonly Dictionary<string, IReadOnlyList<FormOption>> Options = new()
    {
        ["bant_budget"] = Three("Aprobado", "Estimado", "No definido"),
        ["bant_authority"] = Three("Comprador", "Influye", "No participa"),
        ["bant_need"] = Three("Urgente", "Futura", "Consultando"),
        ["bant_timing"] = Three("C.P. 0 - 1 mes", "M.P. 1 - 3", "Mas 3 meses"),
    };

    private static IReadOnlyList<FormOption> Three(string a, string b, string c) =>
    [
        new(a, a, null, "25 puntos"),
        new(b, b, null, "15 puntos"),
        new(c, c, null, "0 puntos"),
    ];

    private static FormScoreResult Run(params (string k, string? v)[] vals)
    {
        var d = vals.ToDictionary(x => x.k, x => x.v);
        var cfg = FormScoreBadge.Parse(Cfg)!;
        return FormScoreBadge.Compute(cfg, k => d.GetValueOrDefault(k), k => Options.GetValueOrDefault(k) ?? []);
    }

    [Fact]
    public void Parse_lee_campos_destino_y_franjas_ordenadas_desc()
    {
        var cfg = FormScoreBadge.Parse(Cfg)!;
        Assert.Equal(4, cfg.Fields.Count);
        Assert.Equal("estado_lead", cfg.Target);
        Assert.Equal(new[] { 80, 50, 0 }, cfg.Bands.Select(b => b.Min));
    }

    [Theory]
    [InlineData("Aprobado", "Comprador", "Urgente", "C.P. 0 - 1 mes", 100, "Lead Caliente")]
    [InlineData("Aprobado", "Comprador", "Urgente", "Mas 3 meses", 75, "Lead Tibio")]
    [InlineData("Estimado", "Influye", "Futura", "M.P. 1 - 3", 60, "Lead Tibio")]
    [InlineData("Aprobado", "Influye", "Futura", "Mas 3 meses", 55, "Lead Tibio")]
    [InlineData("Estimado", "No participa", "Futura", "Mas 3 meses", 30, "Lead Frio")]
    [InlineData("No definido", "No participa", "Consultando", "Mas 3 meses", 0, "Lead Frio")]
    [InlineData("Aprobado", "Comprador", "Urgente", "M.P. 1 - 3", 90, "Lead Caliente")]
    [InlineData("Aprobado", "Comprador", "Consultando", "M.P. 1 - 3", 65, "Lead Tibio")]
    [InlineData("Aprobado", "Comprador", "Futura", "M.P. 1 - 3", 80, "Lead Caliente")]
    public void Suma_y_franja_igual_a_la_maqueta(string b, string a, string n, string t, int score, string band)
    {
        var r = Run(("bant_budget", b), ("bant_authority", a), ("bant_need", n), ("bant_timing", t));
        Assert.True(r.Complete);
        Assert.Equal(score, r.Score);
        Assert.Equal(100, r.Max);
        Assert.Equal(band, r.Band!.Label);
    }

    [Fact]
    public void Incompleto_no_tiene_franja_y_limpia_el_destino()
    {
        var r = Run(("bant_budget", "Aprobado"), ("bant_authority", "Comprador"));
        Assert.False(r.Complete);
        Assert.Equal(2, r.Answered);
        Assert.Null(r.Band);
        Assert.Equal("Faltan 2 criterio(s)", FormScoreBadge.BadgeText(r));
        var outs = FormScoreBadge.Outputs(FormScoreBadge.Parse(Cfg)!, r).ToList();
        Assert.Equal(("estado_lead", (string?)null), outs.Single());
        Assert.Equal("Sin calificar", FormScoreBadge.BadgeText(Run()));
    }

    [Fact]
    public void Mapa_points_explicito_gana_sobre_desc()
    {
        var cfg = FormScoreBadge.Parse("""{"score":{"fields":["x"],"points":{"x":{"Si":40}},"bands":[{"min":40,"label":"Alto"}]}}""")!;
        var r = FormScoreBadge.Compute(cfg, _ => "Si", _ => [new FormOption("Si", "Si", null, "10 puntos")]);
        Assert.Equal(40, r.Score);
        Assert.Equal("Alto", r.Band!.Label);
    }

    private static FormScoreConfig ConDescarte(string discard) => FormScoreBadge.Parse(
        Cfg.Replace("\"target\":\"estado_lead\",", $"\"target\":\"estado_lead\",\"scoreField\":\"puntos\",\"discard\":{discard},", StringComparison.Ordinal))!;

    private const string Descarte = """{"field":"estado_contacto","anyOf":["No responde","Fuera de alcance"],"label":"Lead descartado","tone":"cold"}""";

    // Los 4 criterios en 100: basta UNA de las dos opciones para descartar; sin ninguna, el puntaje normal.
    [Theory]
    [InlineData("[\"No responde\"]", true)]
    [InlineData("[\"Fuera de alcance\"]", true)]
    [InlineData("[\"No responde\",\"Fuera de alcance\"]", true)]
    [InlineData("Fuera de alcance", true)]
    [InlineData("[\"Contactado\"]", false)]
    [InlineData("[]", false)]
    [InlineData(null, false)]
    public void Descarte_anula_el_puntaje_con_cualquiera_de_sus_opciones(string? estado, bool descarta)
    {
        var cfg = ConDescarte(Descarte);
        var vals = new Dictionary<string, string?>
        {
            ["bant_budget"] = "Aprobado",
            ["bant_authority"] = "Comprador",
            ["bant_need"] = "Urgente",
            ["bant_timing"] = "C.P. 0 - 1 mes",
            ["estado_contacto"] = estado,
        };
        var r = FormScoreBadge.Compute(cfg, k => vals.GetValueOrDefault(k), k => Options.GetValueOrDefault(k) ?? []);
        Assert.Equal(descarta ? (0, 0, "Lead descartado", "cold") : (4, 100, "Lead Caliente", "hot"), (r.Answered, r.Score, r.Band!.Label, r.Band.Tone));
        Assert.Equal((descarta, !descarta), (r.Discarded, r.Complete));
        Assert.Equal(new[] { ("estado_lead", r.Band.Label), ("puntos", descarta ? "0" : "100") }, FormScoreBadge.Outputs(cfg, r).Select(o => (o.Field, o.Value!)));
    }

    [Fact]
    public void Descarte_aplica_aunque_falten_criterios()
    {
        var r = FormScoreBadge.Compute(ConDescarte(Descarte), k => k == "estado_contacto" ? "[\"No responde\"]" : null, k => Options.GetValueOrDefault(k) ?? []);
        Assert.Equal("Lead descartado - 0/100", FormScoreBadge.BadgeText(r));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("""{"field":"estado_contacto","anyOf":[],"label":"X"}""")]
    [InlineData("""{"field":"estado_contacto","anyOf":["No responde"]}""")]
    [InlineData("""{"anyOf":["No responde"],"label":"X"}""")]
    public void Descarte_incompleto_se_ignora_y_el_puntaje_sigue(string discard)
    {
        var cfg = ConDescarte(discard);
        Assert.Null(cfg.Discard);
        Assert.Equal(4, cfg.Fields.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("[{\"id\":\"a\",\"label\":\"A\"}]")]
    [InlineData("{\"score\":{\"fields\":[]}}")]
    [InlineData("{no json")]
    public void Parse_sin_config_valida_devuelve_null(string? json)
        => Assert.Null(FormScoreBadge.Parse(json));
}
