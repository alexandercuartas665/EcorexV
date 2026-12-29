using Ecorex.Application.Forms;

namespace Ecorex.Application.Tests;

/// <summary>Formularios de la tarea comercial que ve la orden de trabajo.</summary>
public class ParentFormSelectionTests
{
    private static readonly Guid Cot = Guid.CreateVersion7(), Ot = Guid.CreateVersion7();

    private static ParentForm F(Guid def, bool active = false, ParentForm? from = null, bool original = false)
        => new(Guid.CreateVersion7(), def, active, from?.Id, original);

    private static void Ve(ParentForm[] esperados, params ParentForm[] todos)
        => Assert.Equal(esperados.Select(e => e.Id).Order(), ParentFormSelection.Current(todos).Order());

    [Fact]
    public void ConActivo_SoloPasaElActivo_YLaOrdenQueSalioDeEl()
    {
        ParentForm c1 = F(Cot, original: true), c2 = F(Cot, active: true), o = F(Ot, from: c2);
        Ve([c2, o], c1, c2, o);
    }

    [Fact]
    public void VariasOrdenes_QuedaLaDeLaCotizacionActiva()
    {
        ParentForm c1 = F(Cot), c2 = F(Cot), c3 = F(Cot, active: true), o1 = F(Ot, from: c2), o2 = F(Ot, from: c1), o3 = F(Ot, from: c3);
        Ve([c3, o3], c1, c2, c3, o1, o2, o3);
    }

    [Fact]
    public void SinActivo_PasaLaCotizacionQueOriginoLaOrden()
    {
        ParentForm c1 = F(Cot, original: true), c2 = F(Cot), o = F(Ot, from: c2);
        Ve([c2, o], c1, c2, o);
    }

    [Fact]
    public void SinActivo_ConDosOrdenes_NoEscondeNinguna()
    {
        ParentForm c1 = F(Cot, original: true), o1 = F(Ot, from: c1), c2 = F(Cot), o2 = F(Ot, from: c2);
        Ve([c1, o1, c2, o2], c1, o1, c2, o2);
    }

    [Fact]
    public void LaUnicaOrden_NoDesaparece_AunqueLuegoSeActiveOtraCotizacion()
    {
        ParentForm c1 = F(Cot), o = F(Ot, from: c1), c2 = F(Cot, active: true);
        Ve([o, c2], c1, o, c2);
    }

    [Fact]
    public void SinActivoNiOrden_PasaElOriginal_YSinOriginalElMasAntiguo()
    {
        ParentForm c1 = F(Cot), c2 = F(Cot, original: true);
        Ve([c2], c1, c2);
        ParentForm d1 = F(Cot), d2 = F(Cot);
        Ve([d1], d1, d2);
    }

    [Fact]
    public void UnFormularioDeCadaTipo_PasanTodos()
    {
        ParentForm c = F(Cot), o = F(Ot, from: c);
        Ve([c, o], c, o);
        Assert.Empty(ParentFormSelection.Current([]));
    }
}
