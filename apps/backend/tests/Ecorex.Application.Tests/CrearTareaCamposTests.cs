using System.Text.Json;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0258: CREAR_TAREA toma el responsable y el vencimiento de campos del formulario.</summary>
public class CrearTareaCamposTests
{
    private static readonly Guid Elegido = Guid.CreateVersion7();
    private static readonly Guid Respaldo = Guid.CreateVersion7();

    private static async Task<(RuleVerbResult Result, RuleVerbTests.FakeTaskItemService Tasks)> RunAsync(
        string? asignacion, string? fecha, bool conRespaldo)
    {
        var p = new Dictionary<string, string>
        {
            ["subcategoriaId"] = Guid.CreateVersion7().ToString(),
            ["titleTemplate"] = "Actividad",
            ["assigneeField"] = "asignacion",
            ["dueDateField"] = "fecha",
        };
        if (conRespaldo) { p["assigneeUserId"] = Respaldo.ToString(); }
        var tasks = new RuleVerbTests.FakeTaskItemService();
        var result = await new CrearTareaVerb(tasks).ExecuteAsync(new RuleContext
        {
            TenantId = Guid.CreateVersion7(),
            RuleId = Guid.CreateVersion7(),
            TriggerKind = RuleTriggerKind.FormSubmit,
            Params = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(p))!,
            FormData = new Dictionary<string, string?> { ["asignacion"] = asignacion, ["fecha"] = fecha },
        }, CancellationToken.None);
        return (result, tasks);
    }

    [Fact]
    public async Task ElCampoMandaSobreElUsuarioFijo()
    {
        var (_, tasks) = await RunAsync(Elegido.ToString(), null, conRespaldo: true);
        Assert.Equal(Elegido, Assert.Single(tasks.Created).AssigneeTenantUserId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Ana Gomez")]
    public async Task SinUsuarioEnElCampo_UsaElRespaldo(string? valor)
    {
        var (_, tasks) = await RunAsync(valor, null, conRespaldo: true);
        Assert.Equal(Respaldo, Assert.Single(tasks.Created).AssigneeTenantUserId);
    }

    [Fact]
    public async Task UnNombreSuelto_SinRespaldo_FallaEnVezDeCrearlaSinResponsable()
    {
        var (result, tasks) = await RunAsync("Ana Gomez", null, conRespaldo: false);
        Assert.False(result.Success);
        Assert.Contains("Ana Gomez", result.Message);
        Assert.Empty(tasks.Created);
    }

    [Theory]
    // Sin empresa en la base aplica la zona por defecto (Bogota, UTC-5): el dia completo cuenta como a tiempo.
    [InlineData("2026-12-24", "2026-12-25T04:59:00+00:00")]
    [InlineData("2026-12-24T09:30", "2026-12-24T14:30:00+00:00")]
    [InlineData("", null)]
    [InlineData("manana", null)]
    public async Task Vencimiento_EnLaHoraDeLaEmpresa(string fecha, string? esperado)
    {
        var (result, tasks) = await RunAsync(Elegido.ToString(), fecha, conRespaldo: false);
        Assert.True(result.Success, result.Message);
        Assert.Equal(esperado is null ? null : DateTimeOffset.Parse(esperado), Assert.Single(tasks.Created).DueDate);
    }
}
