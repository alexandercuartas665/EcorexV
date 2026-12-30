using System.Text.Json;
using Ecorex.Application.Integraciones.Maqueta;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Datos del mapa del cerebro por partes (ADR-0274): orden, lotes, grupos, colores y enlaces.</summary>
public class MockupBrainMapTests
{
    [Fact]
    public void Vacio_SoloMetaYFin()
    {
        var lines = Parse(new MockupBrainGraphDto(Array.Empty<MockupBrainNodeDto>(), Array.Empty<MockupBrainEdgeDto>()));
        Assert.Equal(new[] { "meta", "fin" }, lines.Select(l => l.GetProperty("t").GetString()));
        Assert.Equal(0, lines[0].GetProperty("nodos").GetInt32());
    }

    [Fact]
    public void Lotes_MasConectadasPrimero_YCadaEnlaceUsaNodosYaEnviados()
    {
        var nodes = Enumerable.Range(0, 1000).Select(i => Note($"n{i:0000}", "Docs", degree: i % 50)).ToList();
        var edges = Enumerable.Range(1, 999).Select(i => new MockupBrainEdgeDto($"note:n{i:0000}", $"note:n{i / 2:0000}")).ToList();
        edges.Add(new MockupBrainEdgeDto("note:n0000", "note:n0001")); // el mismo enlace al reves: cuenta una vez
        edges.Add(new MockupBrainEdgeDto("note:n0003", "note:n0003")); // a si misma: no cuenta
        edges.Add(new MockupBrainEdgeDto("note:n0003", "note:nadie"));

        var lines = Parse(new MockupBrainGraphDto(nodes, edges));
        Assert.Equal(999, lines[0].GetProperty("enlaces").GetInt32());
        var batches = lines.Where(l => l.GetProperty("t").GetString() == "lote").ToList();
        Assert.Equal(new[] { 120, 400, 400, 80 }, batches.Select(b => b.GetProperty("n").GetArrayLength()));

        var sent = 0;
        var pairs = 0;
        foreach (var b in batches)
        {
            sent += b.GetProperty("n").GetArrayLength();
            var e = b.GetProperty("e").EnumerateArray().Select(x => x.GetInt32()).ToList();
            Assert.All(e, x => Assert.InRange(x, 0, sent - 1));
            pairs += e.Count / 2;
        }
        Assert.Equal(999, pairs);
        Assert.EndsWith("49", batches[0].GetProperty("n")[0][0].GetString());
    }

    [Fact]
    public void Grupos_CarpetasPrimero_LuegoSueltasYLoQueNoEsNota()
    {
        var lines = Parse(new MockupBrainGraphDto(new[]
        {
            Note("a", "Ventas"), Note("b", "Compras/Proveedores"), Note("c", null),
            new MockupBrainNodeDto("page:x.html", "page", "x.html", 0, null, "x.html"),
            new MockupBrainNodeDto("task:T1", "task", "T1 Tarea", 0, null, "T1"),
            new MockupBrainNodeDto("tag:ux", "tag", "#ux", 0, null, "ux"),
            new MockupBrainNodeDto("missing:z", "missing", "Z", 0, null, "z"),
        }, Array.Empty<MockupBrainEdgeDto>()));

        var groups = lines[0].GetProperty("grupos").EnumerateArray().ToList();
        Assert.Equal(new[] { "Compras", "Ventas", "Sin carpeta", "Pantallas", "Tarjetas", "Etiquetas", "Pendientes de crear" },
            groups.Select(g => g[0].GetString()));
        Assert.Equal(groups.Count, groups.Select(g => g[1].GetString()).Distinct().Count());
        Assert.Equal(1, groups[^1][3].GetInt32()); // los pendientes se pintan huecos
        Assert.Equal(3, lines[0].GetProperty("notas").GetInt32());

        var byLabel = lines[1].GetProperty("n").EnumerateArray().ToDictionary(n => n[0].GetString()!);
        Assert.Equal(4, byLabel["x.html"][1].GetInt32());
        Assert.Equal(5, byLabel["T1 Tarea"][1].GetInt32());
        Assert.Equal("ux", byLabel["#ux"][4].GetString());
        Assert.True(Guid.TryParse(byLabel["a"][4].GetString(), out _));
        Assert.Equal(-1, byLabel["c"][3].GetInt32());
    }

    [Fact]
    public void CarpetaQueAcaparaElCerebro_SeParteEnSubcarpetas()
    {
        var nodes = Enumerable.Range(0, 6).Select(i => Note($"a{i}", "Vault/Capa 1"))
            .Concat(Enumerable.Range(0, 4).Select(i => Note($"b{i}", "Vault/Capa 2/Detalle")))
            .Append(Note("indice", "Vault")).Append(Note("otra", "Aparte")).ToList();
        Assert.Equal(new[] { "Aparte", "Vault", "Capa 1", "Capa 2" }, GroupNames(nodes));

        // Repartido en partes iguales, cada carpeta principal es un grupo.
        var even = Enumerable.Range(0, 4).Select(i => Note($"a{i}", "Uno/x")).Concat(Enumerable.Range(0, 4).Select(i => Note($"b{i}", "Dos/y"))).ToList();
        Assert.Equal(new[] { "Dos", "Uno" }, GroupNames(even));
    }

    [Fact]
    public void SinCarpetas_ElGrupoSeLlamaNotas()
        => Assert.Equal(new[] { "Notas" }, GroupNames(new[] { Note("a", null), Note("b", null) }));

    private static IEnumerable<string?> GroupNames(IReadOnlyList<MockupBrainNodeDto> nodes)
        => Parse(new MockupBrainGraphDto(nodes, Array.Empty<MockupBrainEdgeDto>()))[0].GetProperty("grupos").EnumerateArray().Select(g => g[0].GetString());

    private static MockupBrainNodeDto Note(string id, string? folder, int degree = 0) => new("note:" + id, "note", id, degree, Guid.NewGuid(), id, folder);

    private static List<JsonElement> Parse(MockupBrainGraphDto graph)
        => MockupBrainMap.Lines(graph).Select(l => JsonDocument.Parse(l).RootElement).ToList();
}
