using Ecorex.Application.Tenancy;

namespace Ecorex.Application.Tests;

public sealed class TaskNumberTextTests
{
    [Theory]
    [InlineData("T01258", "T01258")]
    [InlineData("t01258", "T01258")]
    [InlineData("001258", "T01258")]
    [InlineData(" 1258 ", "T01258")]
    [InlineData("T1258", "T01258")]
    [InlineData("T-1258", "T01258")]
    [InlineData("T01258-1", "T01258")]
    [InlineData("T123456", "T123456")]
    public void Reconoce_el_numero_como_lo_escribe_la_gente(string text, string expected)
        => Assert.Equal(expected, TaskNumberText.Canonical(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("000")]
    [InlineData("tornillo 1258")]
    [InlineData("COT-0012")]
    [InlineData("3158095407")]
    public void Lo_que_no_es_un_numero_de_tarea_no_se_interpreta(string? text)
        => Assert.Null(TaskNumberText.Canonical(text));
}
