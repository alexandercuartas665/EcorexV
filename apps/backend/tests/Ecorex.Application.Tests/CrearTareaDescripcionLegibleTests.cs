using System.Text.Json;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0252: CREAR_TAREA arma titulo y descripcion LEGIBLES (caso SOLDARCO FRM-LEAD / FRM-LEAD-WEB): la ubicacion
/// sale "Ciudad, Departamento, Pais" (nunca el JSON), una opcion sale con su etiqueta (no el id), "otro" usa el
/// campo _otro y un token vacio no deja "Etiqueta: ." colgando.
/// </summary>
public class CrearTareaDescripcionLegibleTests
{
    private const string Areas = """[{"id":"soldadura","label":"Soldadura"},{"id":"partes_repuestos","label":"Partes y repuestos"},{"id":"otro","label":"Otro"}]""";

    private static readonly Dictionary<string, FormFieldMeta> Meta = new(StringComparer.Ordinal)
    {
        ["necesidad"] = new("necesidad", "Necesidad", FormControlType.TextArea, null),
        ["area"] = new("area", "Area de interes", FormControlType.Radio, Areas),
        ["ubicacion"] = new("ubicacion", "Ubicacion", FormControlType.Geografia, null),
        ["telefono"] = new("telefono", "Telefono", FormControlType.Text, null),
        ["email"] = new("email", "Correo", FormControlType.Text, null),
    };

    private static Dictionary<string, string?> Lead(string? necesidad = "Repuestos para maquina Lincoln", string area = "partes_repuestos",
        string ubicacion = """{"Pais":"Colombia","Departamento":"Cordoba","Ciudad":"Lorica"}""") => new()
        {
            ["necesidad"] = necesidad,
            ["area"] = area,
            ["ubicacion"] = ubicacion,
            ["telefono"] = "3001112233",
            ["email"] = "lead@ejemplo.test",
        };

    [Theory]
    [InlineData("""{"Pais":"Colombia","Departamento":"Valle del Cauca","Ciudad":"Cali"}""", "Cali, Valle del Cauca, Colombia")]
    [InlineData("""{"Pais":"Brasil","Departamento":"","Ciudad":"Brasilia"}""", "Brasilia, Brasil")]
    [InlineData("""{"pais":"Colombia","ciudad":"Cali"}""", "Cali, Colombia")]
    [InlineData("""{"Pais":"","Ciudad":""}""", null)]
    public void Geografia_SaleLegible_SinJson(string raw, string? esperado)
        => Assert.Equal(esperado, FormValueText.Display("ubicacion", new Dictionary<string, string?> { ["ubicacion"] = raw }, Meta));

    [Fact]
    public void Geografia_SinMetadatos_TambienSaleLegible()
        => Assert.Equal("Lorica, Cordoba, Colombia", FormValueText.Display("ubicacion", Lead(), meta: null));

    [Fact]
    public void Opcion_SaleConSuEtiqueta_OtroUsaElCampoOtro_YIdDesconocidoQuedaCrudo()
    {
        Assert.Equal("Partes y repuestos", FormValueText.Display("area", Lead(), Meta));
        var otro = Lead(area: "otro");
        otro["area_otro"] = "Corte por plasma";
        Assert.Equal("Corte por plasma", FormValueText.Display("area", otro, Meta));
        Assert.Equal("Otro", FormValueText.Display("area", Lead(area: "otro"), Meta));
        Assert.Equal("ya_no_existe", FormValueText.Display("area", Lead(area: "ya_no_existe"), Meta));
    }

    [Fact]
    public void Plantilla_QuitaLaFraseDeUnTokenVacio_YNoVuelcaJsonNiIds()
    {
        const string plantilla = "Lead desde formulario. Necesidad: {necesidad}. Area: {area}. Ubicacion: {ubicacion}.";
        var texto = FormValueText.Render(plantilla, Lead(necesidad: ""), Meta, dropEmptyClauses: true);
        Assert.Equal("Lead desde formulario. Area: Partes y repuestos. Ubicacion: Lorica, Cordoba, Colombia.", texto);
        Assert.DoesNotContain("{", texto);
        Assert.DoesNotContain("Necesidad", texto);
    }

    [Fact]
    public void Lineas_EnOrden_SaltaVacios_YUsaLaEtiquetaDelCampoSiNoHayLabel()
    {
        var campos = FormValueText.ParseFields(JsonDocument.Parse("""
            [{"field":"necesidad","label":"Necesidad"},{"field":"area","label":"Area"},"ubicacion",
             {"field":"telefono","label":"Telefono"},{"field":"email","label":"Correo"},{"field":"no_existe"}]
            """).RootElement);
        var texto = FormValueText.Lines(campos, Lead(necesidad: "  "), Meta);
        Assert.Equal(
            "Area: Partes y repuestos\nUbicacion: Lorica, Cordoba, Colombia\nTelefono: 3001112233\nCorreo: lead@ejemplo.test",
            texto);
    }

    [Fact]
    public async Task Verbo_ConDescriptionFields_ArmaLineasLegibles()
    {
        var tasks = new RuleVerbTests.FakeTaskItemService();
        var context = new RuleContext
        {
            TenantId = Guid.CreateVersion7(),
            RuleId = Guid.CreateVersion7(),
            TriggerKind = RuleTriggerKind.FormSubmit,
            Params = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>($$"""
                {"subcategoriaId":"{{Guid.CreateVersion7()}}","titleTemplate":"Lead - {ubicacion}",
                 "descriptionFields":"[{\"field\":\"necesidad\",\"label\":\"Necesidad\"},{\"field\":\"ubicacion\",\"label\":\"Ubicacion\"},{\"field\":\"telefono\",\"label\":\"Telefono\"}]"}
                """)!,
            FormData = Lead(),
        };

        var result = await new CrearTareaVerb(tasks).ExecuteAsync(context, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        var req = Assert.Single(tasks.Created);
        Assert.Equal("Lead - Lorica, Cordoba, Colombia", req.Title);
        Assert.Equal("Necesidad: Repuestos para maquina Lincoln\nUbicacion: Lorica, Cordoba, Colombia\nTelefono: 3001112233", req.Description);
    }

    [Fact]
    public async Task Verbo_SinDescriptionFields_UsaLaPlantillaLegible()
    {
        var tasks = new RuleVerbTests.FakeTaskItemService();
        var context = new RuleContext
        {
            TenantId = Guid.CreateVersion7(),
            RuleId = Guid.CreateVersion7(),
            TriggerKind = RuleTriggerKind.FormSubmit,
            Params = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>($$"""
                {"subcategoriaId":"{{Guid.CreateVersion7()}}","titleTemplate":"Lead",
                 "descriptionTemplate":"Necesidad: {necesidad}. Ubicacion: {ubicacion}."}
                """)!,
            FormData = Lead(necesidad: null),
        };

        var result = await new CrearTareaVerb(tasks).ExecuteAsync(context, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("Ubicacion: Lorica, Cordoba, Colombia.", Assert.Single(tasks.Created).Description);
    }
}
