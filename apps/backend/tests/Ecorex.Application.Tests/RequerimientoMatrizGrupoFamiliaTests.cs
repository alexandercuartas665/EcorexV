using Ecorex.Application.Requerimientos;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Matriz de proveedores con Familia + Grupo de familia: la regla que exige ambas condiciones gana sobre
/// la de solo Familia; una necesidad sin grupo (dato abierto) cae a la de Familia; sin familia no calza ninguna.</summary>
public class RequerimientoMatrizGrupoFamiliaTests
{
    private static readonly Guid ProvFamilia = Guid.NewGuid();
    private static readonly Guid ProvFamiliaGrupo = Guid.NewGuid();
    private static readonly Guid ProvGrupoOtraFamilia = Guid.NewGuid();

    private static RequerimientoReglaDto Regla(Guid prov, int prioridad, params (RequerimientoDimension D, string V)[] cond)
        => new(Guid.NewGuid(), cond[0].D, cond[0].V, null, prov, null, prioridad, Aprendida: false, Activo: true,
            cond.Select(c => new ReglaCondicionResueltaDto(c.D, c.V, null)).ToList(), VigenciaDias: null);

    private static readonly List<RequerimientoReglaDto> Reglas =
    [
        // Prioridad MENOR en la de solo familia: aun asi pierde, porque la otra es mas especifica.
        Regla(ProvFamilia, 0, (RequerimientoDimension.Familia, "TORNILLERIA")),
        Regla(ProvFamiliaGrupo, 9, (RequerimientoDimension.Familia, "TORNILLERIA"), (RequerimientoDimension.GrupoFamilia, "Tuercas")),
        Regla(ProvGrupoOtraFamilia, 0, (RequerimientoDimension.Familia, "FERRETERIA"), (RequerimientoDimension.GrupoFamilia, "Tuercas")),
    ];

    private static Dictionary<RequerimientoDimension, string> Dims(string? familia, string? grupo)
    {
        var map = new Dictionary<RequerimientoDimension, string>();
        RequerimientoFamilia.AgregarDimensiones(map, [(RequerimientoFamilia.FieldKey, familia), (RequerimientoFamilia.GrupoFieldKey, grupo)]);
        return map;
    }

    [Fact]
    public void Familia_y_grupo_gana_la_regla_mas_especifica()
        => Assert.Equal(ProvFamiliaGrupo, RequerimientoService.MejorRegla(Reglas, Dims("tornilleria", " Tuercas "))!.ProveedorId);

    [Fact]
    public void Grupo_sin_regla_propia_cae_a_la_regla_de_la_familia()
        => Assert.Equal(ProvFamilia, RequerimientoService.MejorRegla(Reglas, Dims("TORNILLERIA", "Arandelas"))!.ProveedorId);

    [Fact]
    public void Sin_grupo_el_dato_abierto_usa_la_regla_de_la_familia()
        => Assert.Equal(ProvFamilia, RequerimientoService.MejorRegla(Reglas, Dims("TORNILLERIA", ""))!.ProveedorId);

    [Fact]
    public void El_grupo_solo_no_calza_con_reglas_de_otra_familia()
        => Assert.Null(RequerimientoService.MejorRegla(Reglas, Dims(null, "Tuercas")));

    // ---- Tercer nivel: Subgrupo (Familia > Grupo > Subgrupo) y reglas con solo Grupo ----
    private static readonly Guid ProvSubgrupo = Guid.NewGuid();
    private static readonly Guid ProvSoloGrupo = Guid.NewGuid();

    private static readonly List<RequerimientoReglaDto> Reglas3 =
    [
        .. Reglas,
        Regla(ProvSubgrupo, 9, (RequerimientoDimension.Familia, "TORNILLERIA"), (RequerimientoDimension.GrupoFamilia, "Tuercas"),
            (RequerimientoDimension.SubgrupoFamilia, "Inoxidable")),
        Regla(ProvSoloGrupo, 0, (RequerimientoDimension.GrupoFamilia, "Pernos")),
    ];

    private static Dictionary<RequerimientoDimension, string> Dims3(string? familia, string? grupo, string? subgrupo)
    {
        var map = new Dictionary<RequerimientoDimension, string>();
        RequerimientoFamilia.AgregarDimensiones(map,
            [("Familia", familia), ("GRUPO", grupo), (RequerimientoFamilia.SubgrupoFieldKey, subgrupo)]);
        return map;
    }

    [Fact]
    public void Familia_grupo_y_subgrupo_gana_la_regla_de_tres_niveles()
        => Assert.Equal(ProvSubgrupo, RequerimientoService.MejorRegla(Reglas3, Dims3("TORNILLERIA", "Tuercas", "inoxidable"))!.ProveedorId);

    [Fact]
    public void Subgrupo_sin_regla_propia_cae_a_familia_y_grupo()
        => Assert.Equal(ProvFamiliaGrupo, RequerimientoService.MejorRegla(Reglas3, Dims3("TORNILLERIA", "Tuercas", "Galvanizada"))!.ProveedorId);

    [Fact]
    public void Regla_de_solo_grupo_calza_sin_familia()
        => Assert.Equal(ProvSoloGrupo, RequerimientoService.MejorRegla(Reglas3, Dims3(null, "Pernos", null))!.ProveedorId);

    [Fact]
    public void Niveles_de_la_jerarquia()
    {
        Assert.True(RequerimientoFamilia.EsNivel(RequerimientoDimension.SubgrupoFamilia));
        Assert.False(RequerimientoFamilia.EsNivel(RequerimientoDimension.Marca));
        Assert.Equal("subgrupo", RequerimientoFamilia.CampoDe(RequerimientoDimension.SubgrupoFamilia));
        Assert.Null(RequerimientoFamilia.CampoDe(RequerimientoDimension.Marca));
        var d = Dims3("A", "B", "C");
        Assert.Equal(3, d.Count);
        Assert.Equal("C", d[RequerimientoDimension.SubgrupoFamilia]);
    }

    [Fact]
    public void Campos_vacios_no_aportan_dimension()
    {
        Assert.Empty(Dims("  ", null));
        var d = Dims("LAMINA", null);
        Assert.Single(d);
        Assert.Equal("LAMINA", d[RequerimientoDimension.Familia]);
    }
}
