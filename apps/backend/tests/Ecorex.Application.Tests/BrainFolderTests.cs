using System.IO.Compression;
using System.Text;
using Ecorex.Application.Integraciones.Maqueta;

namespace Ecorex.Application.Tests;

/// <summary>Carpetas del cerebro (v0.16.450): reglas de rutas, lectura del vault con carpetas y exportacion ida y vuelta.</summary>
public class BrainFolderTests
{
    private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13 };
    private static readonly DateTimeOffset At = new(2026, 12, 7, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  /  ", null)]
    [InlineData("Docs", "Docs")]
    [InlineData("/ Docs \\  Capa   1/ ", "Docs/Capa 1")]
    [InlineData("01. Requerimiento//Capa 0 Vision", "01. Requerimiento/Capa 0 Vision")]
    public void Normalize_LimpiaLaRuta(string? input, string? expected)
    {
        var (path, error) = BrainFolderPaths.Normalize(input);
        Assert.Null(error);
        Assert.Equal(expected, path);
    }

    [Theory]
    [InlineData("A/../B")]
    [InlineData("A/./B")]
    [InlineData("Ideas [borrador]")]
    [InlineData("Que? hacer")]
    [InlineData("a/b/c/d/e/f/g/h/i/j/k/l/m")]
    public void Normalize_RechazaRutasInvalidas(string input)
    {
        var (path, error) = BrainFolderPaths.Normalize(input);
        Assert.Null(path);
        Assert.NotNull(error);
    }

    [Fact]
    public void Sanitize_NoFalla_CambiaCaracteresYDescartaPuntos()
    {
        Assert.Equal("Ideas -borrador-/Q-", BrainFolderPaths.Sanitize("Ideas [borrador]/./Q?"));
        Assert.Null(BrainFolderPaths.Sanitize("../.."));
        Assert.Null(BrainFolderPaths.Sanitize(null));
    }

    [Fact]
    public void Ancestros_Padre_Nombre_YDentroDe()
    {
        Assert.Equal(new[] { "A", "A/B", "A/B/C" }, BrainFolderPaths.WithAncestors("A/B/C"));
        Assert.Empty(BrainFolderPaths.WithAncestors(null));
        Assert.Equal("A/B", BrainFolderPaths.Parent("A/B/C"));
        Assert.Null(BrainFolderPaths.Parent("A"));
        Assert.Equal("C", BrainFolderPaths.Name("A/B/C"));
        Assert.True(BrainFolderPaths.IsSameOrUnder("docs/capa 1", "Docs"));
        Assert.True(BrainFolderPaths.IsSameOrUnder("Docs", "docs"));
        Assert.False(BrainFolderPaths.IsSameOrUnder("Docs2/x", "Docs"));
        Assert.False(BrainFolderPaths.IsSameOrUnder(null, "Docs"));
    }

    [Theory]
    [InlineData("A/B", "A/B", "Z", "Z")]
    [InlineData("A/B/x/y", "A/B", "Z", "Z/x/y")]
    [InlineData("A/B/x", "A/B", null, "x")]
    [InlineData("A/Bx", "A/B", "Z", "A/Bx")]
    [InlineData("Otra", "A/B", "Z", "Otra")]
    public void Rebase_CambiaSoloElPrefijo(string path, string from, string? to, string? expected)
        => Assert.Equal(expected, BrainFolderPaths.Rebase(path, from, to));

    [Fact]
    public void CommonRoot_SoloSiTodoEstaDentroDeUnaCarpeta()
    {
        Assert.Equal("Vault", BrainFolderPaths.CommonRoot(new[] { "Vault/a.md", "Vault/Docs/b.md", "Vault/img.png" }));
        Assert.Null(BrainFolderPaths.CommonRoot(new[] { "Vault/a.md", "suelta.md" }));
        Assert.Null(BrainFolderPaths.CommonRoot(new[] { "A/a.md", "B/b.md" }));
        Assert.Equal("Docs", BrainFolderPaths.FolderOf("Vault/Docs/b.md", "Vault"));
        Assert.Null(BrainFolderPaths.FolderOf("Vault/a.md", "Vault"));
        Assert.Equal("A", BrainFolderPaths.FolderOf("A/a.md", null));
    }

    [Fact]
    public void ReadVault_ConservaCarpetas_QuitaLaRaizDelVault_YCarpetasVacias()
    {
        var zip = ZipOf(
            ("OBSIDIAN.tareas/00 - INDICE.md", Encoding.UTF8.GetBytes("Ver [[Vision]]")),
            ("OBSIDIAN.tareas/01. Requerimiento/Capa 0/Vision.md", Encoding.UTF8.GetBytes("vision")),
            ("OBSIDIAN.tareas/02. Inventario/Modulos.md", Encoding.UTF8.GetBytes("modulos")),
            ("OBSIDIAN.tareas/05. Pruebas/", Array.Empty<byte>()),
            ("OBSIDIAN.tareas/.obsidian/app.json", Encoding.UTF8.GetBytes("{}")));

        var read = MockupBrainService.ReadVault(zip);

        Assert.Null(read.Error);
        Assert.Null(read.Notes.Single(n => n.Title == "00 - INDICE").Folder);
        Assert.Equal("01. Requerimiento/Capa 0", read.Notes.Single(n => n.Title == "Vision").Folder);
        Assert.Equal("02. Inventario", read.Notes.Single(n => n.Title == "Modulos").Folder);
        Assert.Contains("05. Pruebas", read.Folders!);
    }

    [Fact]
    public void ReadVault_AdjuntosConElMismoNombreEnCarpetasDistintas_YaNoSeOmiten()
    {
        var zip = ZipOf(
            ("V/nota.md", Encoding.UTF8.GetBytes("![[image.png]]")),
            ("V/A/image.png", Png),
            ("V/B/image.png", Png),
            ("V/B/image.png", Png));

        var read = MockupBrainService.ReadVault(zip);

        Assert.Null(read.Error);
        Assert.Equal(new[] { "A", "B" }, read.Assets.Select(a => a.Folder).OrderBy(f => f));
        Assert.Contains(read.Warnings, w => w.Contains("misma carpeta", StringComparison.Ordinal));
    }

    [Fact]
    public void Export_IdaYVuelta_ConservaCarpetasAdjuntosYCarpetasVacias()
    {
        var notes = new[]
        {
            new MockupBrainExportNote("Indice", "Ver [[Vision]]", At),
            new MockupBrainExportNote("Vision", "![[diagrama.png]]", At, "Requerimiento/Capa 0"),
            new MockupBrainExportNote("Hora: 10am?", "reunion", At, "Actas: 2026")
        };
        var assets = new[]
        {
            new MockupBrainExportAsset("diagrama.png", Png, "Requerimiento/Capa 0"),
            new MockupBrainExportAsset("logo.png", Png)
        };

        var zip = MockupBrainExport.Build("vault", notes, assets, null, new[] { "Requerimiento/Capa 0", "Pruebas" });

        var entries = Entries(zip.Zip);
        Assert.Contains("vault/Requerimiento/Capa 0/Vision.md", entries);
        Assert.Contains("vault/Requerimiento/Capa 0/diagrama.png", entries);
        Assert.Contains("vault/adjuntos/logo.png", entries);
        Assert.Contains("vault/Actas- 2026/Hora- 10am-.md", entries);
        Assert.Contains("vault/Pruebas/", entries);

        var read = MockupBrainService.ReadVault(zip.Zip);
        Assert.Null(read.Error);
        Assert.Equal("Requerimiento/Capa 0", read.Notes.Single(n => n.Title == "Vision").Folder);
        Assert.Null(read.Notes.Single(n => n.Title == "Indice").Folder);
        Assert.Equal("Requerimiento/Capa 0", read.Assets.Single(a => a.Name == "diagrama.png").Folder);
        Assert.Contains("Pruebas", read.Folders!);
    }

    private static List<string> Entries(byte[] zip)
    {
        using var archive = new ZipArchive(new MemoryStream(zip), ZipArchiveMode.Read);
        return archive.Entries.Select(e => e.FullName).ToList();
    }

    private static byte[] ZipOf(params (string Path, byte[] Content)[] entries)
    {
        using var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (path, content) in entries)
            {
                var entry = archive.CreateEntry(path);
                if (path.EndsWith('/')) { continue; }
                using var s = entry.Open();
                s.Write(content);
            }
        }
        return ms.ToArray();
    }
}
