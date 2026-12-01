using Ecorex.Application.Forms;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Enums;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>
/// Campos de lista con fuente del sistema (usuarios del tenant, origenes de compra) guardan el ID: la impresion y
/// los avisos de flujo deben mostrar el NOMBRE (requisicion AGRO 2026-12-01: el solicitante salia como Guid).
/// </summary>
public class FormSourceLabelsTests
{
    private static readonly IReadOnlyDictionary<string, string> Users = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["fea3dbf8-11c6-46b5-8971-8a7a541572b5"] = "Carlos Villa",
        ["2a54070b-b79d-4533-9f1f-3347dcc36ce4"] = "Diego Rojas",
    };

    [Theory]
    [InlineData(FormSourceKind.SystemUser, true)]
    [InlineData(FormSourceKind.RequerimientoOrigen, true)]
    [InlineData(FormSourceKind.Options, false)]
    public void Supports_solo_fuentes_que_sabe_nombrar(FormSourceKind kind, bool expected)
        => Assert.Equal(expected, FormSourceLabels.Supports(kind));

    [Theory]
    [InlineData("fea3dbf8-11c6-46b5-8971-8a7a541572b5", "Carlos Villa")]
    [InlineData("FEA3DBF8-11C6-46B5-8971-8A7A541572B5", "Carlos Villa")]
    [InlineData("[\"fea3dbf8-11c6-46b5-8971-8a7a541572b5\",\"2a54070b-b79d-4533-9f1f-3347dcc36ce4\"]", "Carlos Villa, Diego Rojas")]
    [InlineData("fea3dbf8-11c6-46b5-8971-8a7a541572b5, 2a54070b-b79d-4533-9f1f-3347dcc36ce4", "Carlos Villa, Diego Rojas")]
    [InlineData("Texto libre", "Texto libre")]
    public void Translate_un_id_varios_o_desconocido(string raw, string expected)
        => Assert.Equal(expected, FormSourceLabels.Translate(raw, Users));

    [Fact]
    public void ToOptionsJson_se_lee_como_opciones_del_formulario()
    {
        var opts = FormFieldValidator.ParseOptions(FormSourceLabels.ToOptionsJson(Users));
        Assert.Contains(opts, o => o.Id == "2a54070b-b79d-4533-9f1f-3347dcc36ce4" && o.Label == "Diego Rojas");
    }

    [Fact]
    public void Aviso_de_flujo_expone_el_nombre_del_usuario_y_no_su_id()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var labels = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase) { ["solicitante"] = Users };
        NotifyTokenResolver.AddFormTokens(map,
            ["""{"solicitante":{"type":"Select","value":"fea3dbf8-11c6-46b5-8971-8a7a541572b5"},"fecha_solicitud":{"type":"Date","value":"2026-12-01"}}"""],
            labels);

        Assert.Equal("Carlos Villa", map["form.solicitante"]);
        Assert.Equal("2026-12-01", map["form.fecha_solicitud"]);
    }

    [Fact]
    public void Impresion_de_seleccion_multiple_plana_imprime_nombres()
    {
        var html = FormTemplateMerge.Render(
            "<p>{{campo.autorizan}}</p>",
            """{"autorizan":{"type":"MultiCheck","value":"2a54070b-b79d-4533-9f1f-3347dcc36ce4"}}""",
            new Dictionary<string, string?>(), new Dictionary<string, string?>(), new Dictionary<string, string?>(),
            "AGRO", DateTimeOffset.UtcNow, "T1", "T1", "T1-1",
            new Dictionary<string, (string? OptionsJson, bool IsMulti)>(StringComparer.OrdinalIgnoreCase)
            {
                ["autorizan"] = (FormSourceLabels.ToOptionsJson(Users), true)
            });

        Assert.Contains("Diego Rojas", html);
    }
}
