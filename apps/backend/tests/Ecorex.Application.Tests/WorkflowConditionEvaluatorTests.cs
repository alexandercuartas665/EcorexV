using Ecorex.Application.Workflows;

namespace Ecorex.Application.Tests;

/// <summary>
/// Tests unitarios del evaluador de condiciones de compuertas exclusivas (FASE 4,
/// ADR-0014): formato simple "approval == 'X'" / "approval != 'X'", arista default
/// (expresion vacia) y fail-closed ante formatos desconocidos.
/// </summary>
public class WorkflowConditionEvaluatorTests
{
    [Theory]
    [InlineData("approval == 'Approved'", "Approved", true)]
    [InlineData("approval == 'Approved'", "Rejected", false)]
    [InlineData("approval == 'Approved'", null, false)]
    [InlineData("approval == 'Rejected'", "Rejected", true)]
    // Case-insensitive en la variable y en el literal; comillas dobles tambien valen.
    [InlineData("APPROVAL == 'approved'", "Approved", true)]
    [InlineData("approval == \"Approved\"", "Approved", true)]
    // Espacios flexibles.
    [InlineData("  approval   ==   'Approved'  ", "Approved", true)]
    public void Evaluate_EqualityExpressions(string expression, string? approval, bool expected)
        => Assert.Equal(expected, WorkflowConditionEvaluator.Evaluate(expression, approval));

    [Theory]
    [InlineData("approval != 'Rejected'", "Approved", true)]
    [InlineData("approval != 'Rejected'", "Rejected", false)]
    [InlineData("approval != 'Rejected'", null, true)]
    public void Evaluate_InequalityExpressions(string expression, string? approval, bool expected)
        => Assert.Equal(expected, WorkflowConditionEvaluator.Evaluate(expression, approval));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyExpression_IsDefaultEdge_AndNeverMatchesByCondition(string? expression)
    {
        Assert.True(WorkflowConditionEvaluator.IsDefault(expression));
        // La default no aplica "por condicion": se elige como fallback en el motor.
        Assert.False(WorkflowConditionEvaluator.Evaluate(expression, "Approved"));
    }

    [Theory]
    // Formatos desconocidos: fail-closed (nunca aplican).
    [InlineData("resultado == 'Approved'")]
    [InlineData("approval > 5")]
    [InlineData("approval ==")]
    [InlineData("1 == 1; DROP TABLE x")]
    public void UnknownFormats_NeverMatch(string expression)
    {
        Assert.False(WorkflowConditionEvaluator.IsDefault(expression));
        Assert.False(WorkflowConditionEvaluator.Evaluate(expression, "Approved"));
    }

    private sealed record Edge(string Id, string? Condition, string? Name);

    private static string? Pick(string? approval, params Edge[] edges)
        => WorkflowConditionEvaluator.SelectGatewayEdge(edges, e => e.Condition, e => e.Name, approval)?.Id;

    [Theory]
    // Ramas con nombre y SIN condicion (compuerta "Se repara?"): manda el nombre, no el orden.
    [InlineData("No reparable", "no")]
    [InlineData("Reparar", "si")]
    [InlineData("  no REPARABLE ", "no")]
    // Resultado que no nombra ninguna rama (o vacio): la primera sin condicion, como antes.
    [InlineData("Otra cosa", "si")]
    [InlineData(null, "si")]
    public void SelectGatewayEdge_NamedDefaults_FollowTheChosenName(string? approval, string expected)
        => Assert.Equal(expected, Pick(approval, new Edge("si", null, "Reparar"), new Edge("no", "", "No reparable")));

    [Fact]
    public void SelectGatewayEdge_ConditionWinsOverName()
        => Assert.Equal("cond", Pick("Approved",
            new Edge("nom", null, "Approved"), new Edge("cond", "approval == 'Approved'", "Aprobar")));

    [Fact]
    public void SelectGatewayEdge_NameNeverPicksAnEdgeWhoseConditionFailed()
        => Assert.Equal("def", Pick("Aprobar",
            new Edge("cond", "approval == 'Approved'", "Aprobar"), new Edge("def", null, "Otra")));

    [Fact]
    public void SelectGatewayEdge_NoEdges_ReturnsNull()
        => Assert.Null(Pick("Reparar"));
}
