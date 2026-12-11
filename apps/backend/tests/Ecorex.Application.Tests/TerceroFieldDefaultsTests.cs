using System.Text.Json;
using Ecorex.Application.Directorio;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Reglas puras del valor por defecto al crear de un campo del Directorio (ADR-0231).</summary>
public sealed class TerceroFieldDefaultsTests
{
    private const string Ciclo = " 1. Registro inicial \n\n2. Prospecto\n3. Cliente";

    [Fact]
    public void Primer_elemento_es_la_primera_opcion_en_el_orden_configurado()
        => Assert.Equal("1. Registro inicial", TerceroFieldDefaults.ResolveSelect(Ciclo, TerceroFieldDefaults.First));

    [Fact]
    public void Valor_fijo_solo_vale_si_sigue_en_la_lista()
    {
        Assert.Equal("2. Prospecto", TerceroFieldDefaults.ResolveSelect(Ciclo, "2. Prospecto"));
        Assert.Null(TerceroFieldDefaults.ResolveSelect(Ciclo, "Opcion renombrada"));
        Assert.Null(TerceroFieldDefaults.ResolveSelect(Ciclo, null));
        Assert.Null(TerceroFieldDefaults.ResolveSelect(null, TerceroFieldDefaults.First));
    }

    [Fact]
    public void Lista_dependiente_no_tiene_primer_elemento()
    {
        var dep = new DependentSelectOptions("sector", new() { ["Industria"] = ["Textil"] }).ToJson();
        Assert.Empty(TerceroFieldDefaults.SelectOptions(dep));
        Assert.Null(TerceroFieldDefaults.ResolveSelect(dep, TerceroFieldDefaults.First));
    }

    [Theory]
    [InlineData(TerceroFieldType.Select, " @first ", "@first")]
    [InlineData(TerceroFieldType.Lookup, "@first", "@first")]
    [InlineData(TerceroFieldType.Select, "", null)]
    [InlineData(TerceroFieldType.Text, "@first", null)]     // al cambiar el tipo no quedan restos
    [InlineData(TerceroFieldType.MultiSelect, "@first", null)]
    public void Normalize_guarda_solo_lo_que_aplica(TerceroFieldType tipo, string valor, string? esperado)
        => Assert.Equal(esperado, TerceroFieldDefaults.Normalize(tipo, valor));

    [Fact]
    public void Stamp_llena_lo_vacio_y_nunca_pisa_lo_lleno()
    {
        TerceroDefaultValue[] defaults = [new("comercial", "estado", "Inicial")];

        Assert.Equal("Inicial", Leer(TerceroFieldDefaults.Stamp((string?)null, defaults)));
        Assert.Equal("Inicial", Leer(TerceroFieldDefaults.Stamp("{\"comercial\":{\"estado\":\" \"}}", defaults)));
        Assert.Equal("Cliente", Leer(TerceroFieldDefaults.Stamp("{\"comercial\":{\"estado\":\"Cliente\"}}", defaults)));

        // Conserva las demas fichas y campos.
        var json = TerceroFieldDefaults.Stamp("{\"base\":{\"direccion\":\"Calle 1\"}}", defaults)!;
        Assert.Contains("Calle 1", json);
        Assert.Equal("Inicial", Leer(json));
    }

    [Fact]
    public void Stamp_sin_defaults_o_con_json_inesperado_no_toca_nada()
    {
        TerceroDefaultValue[] defaults = [new("comercial", "estado", "Inicial")];
        Assert.Null(TerceroFieldDefaults.Stamp((string?)null, Array.Empty<TerceroDefaultValue>()));
        Assert.Equal("[1]", TerceroFieldDefaults.Stamp("[1]", defaults));
        Assert.Equal("{roto", TerceroFieldDefaults.Stamp("{roto", defaults));
        Assert.Equal("{\"comercial\":7}", TerceroFieldDefaults.Stamp("{\"comercial\":7}", defaults));
    }

    private static string? Leer(string? json)
        => JsonDocument.Parse(json!).RootElement.GetProperty("comercial").GetProperty("estado").GetString();
}
