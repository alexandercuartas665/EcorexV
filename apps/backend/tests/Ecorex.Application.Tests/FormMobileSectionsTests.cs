using Ecorex.Application.Forms;

namespace Ecorex.Application.Tests;

public sealed class FormMobileSectionsTests
{
    private static readonly Guid Datos = Guid.NewGuid();
    private static readonly Guid Avance = Guid.NewGuid();
    private static readonly Guid AvanceFila = Guid.NewGuid();
    private static readonly Guid Notas = Guid.NewGuid();

    [Fact]
    public void FlaggedSection_IncludesItsChildren_AndNothingElse()
    {
        var containers = new (Guid, Guid?, bool)[]
        {
            (Datos, null, false),
            (Avance, null, true),
            (AvanceFila, Avance, false),   // hija de una seccion marcada: tambien editable
            (Notas, Datos, false)
        };
        var questions = new (Guid?, string)[]
        {
            (Datos, "cliente"), (Avance, "estado"), (AvanceFila, "horas"), (Notas, "nota"), (null, "suelto")
        };

        var codes = FormMobileSections.EditableFieldCodes(containers, questions);

        Assert.Equal(new[] { "estado", "horas" }, codes.OrderBy(c => c).ToArray());
    }

    [Fact]
    public void NoFlaggedSection_NothingEditable()
    {
        var containers = new (Guid, Guid?, bool)[] { (Datos, null, false), (Notas, Datos, false) };
        Assert.Empty(FormMobileSections.EditableContainerIds(containers));
    }

    [Fact]
    public void ParentCycle_DoesNotHang()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var containers = new (Guid, Guid?, bool)[] { (a, b, false), (b, a, false), (Avance, null, true) };
        Assert.Equal(new[] { Avance }, FormMobileSections.EditableContainerIds(containers).ToArray());
    }
}
