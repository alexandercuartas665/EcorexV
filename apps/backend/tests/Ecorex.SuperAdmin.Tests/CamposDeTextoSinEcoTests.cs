using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Ecorex.SuperAdmin.Components.Shared;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// ADR-0275: un campo de texto con value="@x" @oninput="..." se traga letras con la red lenta, porque Blazor le
/// devuelve cada tecla. Debe usar @bind:get / @bind:set / @bind:event="oninput" (ver Tecla.cs).
/// </summary>
public sealed partial class CamposDeTextoSinEcoTests
{
    /// <summary>
    /// Campos cuyo valor NO es lo que se escribe (convierten a numero o solo guardan al salir): con el enlace se
    /// borraria lo escrito. Clave = texto que identifica al control dentro de la etiqueta.
    /// </summary>
    private static readonly (string Archivo, string Texto)[] Excepciones =
    [
        ("CotizarProveedor.razor", "TableQty("),
        ("CotizarProveedor.razor", "row.FleteVal"),
        ("AprobarDlg.razor", "Leer("),
        ("DynamicFormRenderer.razor", "GridLookupSearchAsync"),
        ("FlowEditor.razor", "OnPanelNameInput"),
    ];

    [Fact]
    public void Ningun_campo_de_texto_devuelve_la_tecla()
    {
        var raiz = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(EsteArchivo())!, "..", "..", "src", "Ecorex.SuperAdmin", "Components"));
        Assert.True(Directory.Exists(raiz), raiz);
        var malos = new List<string>();
        foreach (var archivo in Directory.EnumerateFiles(raiz, "*.razor", SearchOption.AllDirectories))
        {
            var texto = File.ReadAllText(archivo);
            foreach (var (pos, etiqueta) in Etiquetas(texto))
            {
                if (!Eco(etiqueta)) { continue; }
                if (Excepciones.Any(x => archivo.EndsWith(x.Archivo, StringComparison.Ordinal) && etiqueta.Contains(x.Texto, StringComparison.Ordinal))) { continue; }
                malos.Add($"{Path.GetFileName(archivo)}:{texto.AsSpan(0, pos).Count('\n') + 1}");
            }
        }
        Assert.True(malos.Count == 0, "Usa @bind:get / @bind:set con Tecla.De (ver Tecla.cs): " + string.Join(", ", malos));
    }

    [Theory]
    [InlineData("<input value=\"@_q\" @oninput=\"e => _q = e.Value?.ToString()\" />", true)]
    [InlineData("<textarea rows=\"3\" @oninput=\"Escribir\" value=\"@_t\">", true)]
    [InlineData("<input @bind:get=\"_q\" @bind:set=\"@(Tecla.De(Escribir))\" @bind:event=\"oninput\" />", false)]
    [InlineData("<input @bind=\"_q\" @bind:event=\"oninput\" />", false)]
    [InlineData("<input type=\"range\" value=\"@_n\" @oninput=\"Mover\" />", false)]
    [InlineData("<input value=\"@_q\" @onchange=\"Guardar\" />", false)]
    public void Reconoce_la_etiqueta(string etiqueta, bool eco) => Assert.Equal(eco, Eco(Etiquetas(etiqueta).Single().Etiqueta));

    [Fact]
    public async Task Tecla_entrega_lo_escrito_tal_cual()
    {
        var visto = new List<string?>();
        await Tecla.De(e => visto.Add(e.Value as string))(" hola ");
        await Tecla.De(async e => { await Task.Yield(); visto.Add(e.Value as string); })(null);
        Assert.Equal([" hola ", null], visto);
    }

    private static bool Eco(string etiqueta)
        => Valor().IsMatch(etiqueta) && AlEscribir().IsMatch(etiqueta) && !NoEsTexto().IsMatch(etiqueta);

    /// <summary>Etiquetas input y textarea completas; un ">" dentro de comillas no las cierra.</summary>
    private static IEnumerable<(int Pos, string Etiqueta)> Etiquetas(string t)
    {
        foreach (Match m in Inicio().Matches(t))
        {
            var i = m.Index + m.Length;
            var enComillas = false;
            var nivel = 0;
            for (; i < t.Length; i++)
            {
                var c = t[i];
                if (enComillas)
                {
                    if (c is '(' or '{') { nivel++; }
                    else if (c is ')' or '}') { nivel--; }
                    else if (c == '"' && nivel <= 0) { enComillas = false; }
                }
                else if (c == '"') { enComillas = true; nivel = 0; }
                else if (c == '>') { break; }
            }
            yield return (m.Index, t[m.Index..Math.Min(t.Length, i + 1)]);
        }
    }

    private static string EsteArchivo([CallerFilePath] string ruta = "") => ruta;

    [GeneratedRegex(@"<(input|textarea)\b")]
    private static partial Regex Inicio();

    [GeneratedRegex(@"(?<![\w:@-])value\s*=\s*""")]
    private static partial Regex Valor();

    [GeneratedRegex(@"@oninput\s*=")]
    private static partial Regex AlEscribir();

    [GeneratedRegex(@"type=""(range|color|date)""")]
    private static partial Regex NoEsTexto();
}
