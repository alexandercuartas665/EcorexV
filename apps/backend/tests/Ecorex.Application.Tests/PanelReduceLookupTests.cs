using Ecorex.Application.Reporting.Panels;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0261: con KeyTransform las referencias "T1-1" y "T1-2" son versiones de "T1" y el cruce toma la creada de ultima,
/// sin importar el orden en que la BD devuelva las filas. Antes sobrevivian las dos y ganaba la primera en llegar.
/// </summary>
public class PanelReduceLookupTests
{
    private static readonly string[] Fechas = ["TransactionDate", "SubmittedAt", "CreatedAt"];

    private static Dictionary<string, object?> Fila(string referencia, decimal monto, string? creada, string? transaccion = null) => new()
    {
        ["Reference"] = referencia,
        ["tot_total"] = monto,
        ["CreatedAt"] = creada,
        ["SubmittedAt"] = null,
        ["TransactionDate"] = transaccion,
    };

    private static List<Dictionary<string, object?>> Reducir(IEnumerable<Dictionary<string, object?>> filas,
        string? transform = "beforeDash", bool ultima = true, string by = "Reference", string[]? fechas = null)
        => PanelDataEngine.ReduceLookup(filas, (r, f) => r.GetValueOrDefault(f), by, "Reference", transform, ultima, fechas ?? Fechas);

    private static readonly Dictionary<string, object?> V1 = Fila("T1-1", 100m, "2026-12-01T10:00:00Z");
    private static readonly Dictionary<string, object?> V2 = Fila("T1-2", 150m, "2026-12-05T10:00:00Z");

    [Fact]
    public void ConKeyTransform_GanaLaUltimaVersion_EnCualquierOrdenDeLlegada()
    {
        Assert.Equal(150m, Assert.Single(Reducir([V1, V2]))["tot_total"]);
        Assert.Equal(150m, Assert.Single(Reducir([V2, V1]))["tot_total"]);
    }

    [Fact]
    public void ReguardarUnaVersionVieja_NoLaVuelveLaUltima()
    {
        // La v1 se confirmo de nuevo despues de crear la v2: la fecha de transaccion queda mayor.
        var v1 = Fila("T1-1", 100m, "2026-12-01T10:00:00Z", "2026-12-20T10:00:00Z");
        var v2 = Fila("T1-2", 150m, "2026-12-05T10:00:00Z", "2026-12-05T10:00:00Z");
        Assert.Equal(150m, Assert.Single(Reducir([v1, v2]))["tot_total"]);
        Assert.Equal(150m, Assert.Single(Reducir([v2, v1]))["tot_total"]);
    }

    [Fact]
    public void TareaCopiada_ConLaMismaFechaDeCreacion_DecideElMayorSufijo()
    {
        const string copia = "2026-12-04T15:49:15Z";
        Dictionary<string, object?>[] v = [Fila("T1", 25m, copia), Fila("T1-2", 48m, copia), Fila("T1-10", 60m, copia)];
        Assert.Equal(60m, Assert.Single(Reducir(v))["tot_total"]);
        Assert.Equal(60m, Assert.Single(Reducir(v.Reverse()))["tot_total"]);
    }

    [Fact]
    public void SinSufijo_TambienEsUnaVersion_YLasClavesNoSeMezclan()
    {
        var filas = Reducir([Fila("T1", 10m, "2026-12-09T10:00:00Z"), V2, Fila("t2-1", 7m, "2026-12-01T10:00:00Z"), Fila("T2-2", 8m, "2026-12-02T10:00:00Z")]);
        Assert.Equal([10m, 8m], filas.Select(f => (decimal)f["tot_total"]!));
    }

    [Fact]
    public void KeepFirst_ConservaLaPrimeraQueLlega()
        => Assert.Equal(100m, Assert.Single(Reducir([V1, V2], ultima: false))["tot_total"]);

    [Fact]
    public void SinKeyTransform_IgualQueAntes()
    {
        // Cada referencia completa es su propio grupo y manda TransactionDate, no CreatedAt.
        var vieja = Fila("T1-1", 100m, "2026-12-01T10:00:00Z", "2026-12-20T10:00:00Z");
        var nueva = Fila("T1-1", 120m, "2026-12-10T10:00:00Z", "2026-12-10T10:00:00Z");
        var filas = Reducir([nueva, vieja, V2], transform: null);
        Assert.Equal([100m, 150m], filas.Select(f => (decimal)f["tot_total"]!));
    }

    [Fact]
    public void SinCreatedAt_UsaLasOtrasFechas()
    {
        var a = Fila("T1-1", 100m, null, "2026-12-20T10:00:00Z");
        var b = Fila("T1-2", 150m, null, "2026-12-05T10:00:00Z");
        Assert.Equal(100m, Assert.Single(Reducir([b, a]))["tot_total"]);
        Assert.Equal(100m, Assert.Single(Reducir([b, a], fechas: ["TransactionDate"]))["tot_total"]);
    }

    [Fact]
    public void ReducePorOtroCampo_TambienDejaUnaPorClave()
    {
        // Reduce.By distinto de la clave: primero dedupe por ese campo y despues una por clave transformada.
        var v1 = new Dictionary<string, object?>(V1) { ["Cliente"] = "A" };
        var v2 = new Dictionary<string, object?>(V2) { ["Cliente"] = "B" };
        Assert.Equal(150m, Assert.Single(Reducir([v1, v2], by: "Cliente"))["tot_total"]);
    }
}
