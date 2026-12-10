using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Domain.Enums;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>
/// "Rechazar" con una sola funcion (SOLDARCO 2026-12-10): DEVOLVER_CONCILIADOR sin emptyFieldCode devuelve siempre,
/// y el asistente de parametros puede BORRAR un valor que trae el catalogo (override en null).
/// </summary>
public class DevolverConciliadorVerbTests
{
    private const string Catalogo = """{"confirmMessage":"Seguro?","emptyFieldCode":"fecha_compra"}""";

    [Fact]
    public async Task Sin_campo_configurado_devuelve_aunque_haya_usuario_asignado()
    {
        var r = await EjecutarAsync("""{"confirmMessage":"Seguro?"}""", "usuario-1");

        Assert.True(r.Success, r.Message);
        var action = Assert.Single(r.ActionList);
        Assert.Equal(RuleActionKind.Confirm, action.Kind);   // sin confirmar no toca nada
        Assert.Equal("Seguro?", action.Value);
    }

    [Theory]
    [InlineData("usuario-1", false)]
    [InlineData("", true)]
    [InlineData(null, true)]
    public async Task Con_campo_configurado_solo_devuelve_si_esta_vacio(string? valor, bool devuelve)
    {
        var r = await EjecutarAsync(Catalogo, valor);

        Assert.True(r.Success, r.Message);
        Assert.Equal(devuelve, r.ActionList.Any(a => a.Kind == RuleActionKind.Confirm));
    }

    [Fact]
    public void El_campo_es_opcional_en_el_catalogo_de_verbos()
        => Assert.False(Verbo().Descriptor.Params.Single(p => p.Name == "emptyFieldCode").Required);

    [Fact]
    public void Merge_null_en_el_override_quita_el_parametro_del_catalogo()
    {
        var merged = Objeto(RuleParamsOverride.Merge(Catalogo, """{"emptyFieldCode":null}"""));

        Assert.False(merged.ContainsKey("emptyFieldCode"));
        Assert.Equal("Seguro?", (string?)merged["confirmMessage"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{no es json")]
    public void Merge_sin_override_util_deja_la_regla_tal_cual(string? over)
        => Assert.Equal(Catalogo, RuleParamsOverride.Merge(Catalogo, over));

    [Fact]
    public void Merge_la_clave_del_override_pisa_y_agrega()
    {
        var merged = Objeto(RuleParamsOverride.Merge(Catalogo, """{"emptyFieldCode":"otro","logMessage":"x"}"""));

        Assert.Equal("otro", (string?)merged["emptyFieldCode"]);
        Assert.Equal("x", (string?)merged["logMessage"]);
    }

    [Fact]
    public void Borrar_en_el_asistente_un_valor_del_catalogo_se_conserva_al_mezclar()
    {
        var guardado = new JsonObject { ["confirmMessage"] = "Otro texto" };   // emptyFieldCode quedo "(sin valor)"
        RuleParamsOverride.MarkCleared(guardado, Catalogo);
        var merged = Objeto(RuleParamsOverride.Merge(Catalogo, guardado.ToJsonString()));

        Assert.False(merged.ContainsKey("emptyFieldCode"));
        Assert.Equal("Otro texto", (string?)merged["confirmMessage"]);
    }

    [Fact]
    public void Desmarcar_una_casilla_del_catalogo_queda_en_false()
    {
        var guardado = new JsonObject();
        RuleParamsOverride.MarkCleared(guardado, """{"autoComplete":true}""");

        Assert.False((bool)guardado["autoComplete"]!);
    }

    private static JsonObject Objeto(string? json) => JsonNode.Parse(json!)!.AsObject();

    // Los servicios no se usan antes de la confirmacion: el verbo no debe tocar nada todavia.
    private static DevolverConciliadorVerb Verbo() => new(null!, null!, null!, null!, null!, null!);

    private static Task<RuleVerbResult> EjecutarAsync(string paramsJson, string? redireccion)
    {
        using var doc = JsonDocument.Parse(paramsJson);
        return Verbo().ExecuteAsync(new RuleContext
        {
            TenantId = Guid.CreateVersion7(),
            RuleId = Guid.CreateVersion7(),
            TriggerKind = RuleTriggerKind.FormField,
            FormResponseId = Guid.CreateVersion7(),
            Params = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone(), StringComparer.Ordinal),
            FormData = new Dictionary<string, string?>(StringComparer.Ordinal) { ["fecha_compra"] = redireccion },
        }, CancellationToken.None);
    }
}
