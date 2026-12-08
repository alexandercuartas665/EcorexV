using ClosedXML.Excel;
using Ecorex.Application.Directorio;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>
/// Reglas de la importacion con actualizacion de terceros: al actualizar un existente solo pisan las celdas
/// LLENAS; las vacias (incluidos Tipo/Perfiles/Estado/TipoId, que el parser rellena con un valor por
/// defecto) conservan lo que habia.
/// </summary>
public class TerceroImportUpsertRulesTests
{
    private static TerceroDetailDto Actual() => new(
        Id: Guid.NewGuid(), Nombre: "Acme SAS", Tipo: TerceroTipo.Empresa, Perfiles: TerceroPerfil.Cliente,
        Estado: TerceroEstado.Activo, Vendedor: null, Ciudad: "Cali", IdTipo: TerceroIdTipo.Nit, IdValor: "900111",
        Identificacion: "NIT 900111", Sector: "Agro", Cargo: null, Email: "a@acme.test", Telefono: "300",
        EmpresaId: null, EmpresaNombre: null, EsEmpresa: true, EsPersona: false,
        FichasJson: "{\"cliente\":{\"segmento\":\"Oro\"}}",
        Fichas: new Dictionary<string, IReadOnlyDictionary<string, string?>>(), Contactos: Array.Empty<TerceroContactoDto>(),
        VendedorAsesorId: Guid.NewGuid(), ImagenUrl: "/uploads/x.png");

    private static TerceroImportXlsx.TerceroImportRow Row(
        string? email = null, string? ciudad = null, TerceroEstado estado = TerceroEstado.Activo, bool estadoDado = false,
        string? vendedor = null)
        => new(2, "Acme SAS", TerceroTipo.Empresa, TerceroPerfil.Ninguno, estado, TerceroIdTipo.Nit, "900111",
            ciudad, null, null, email, null, vendedor, null, null,
            TipoDado: false, PerfilesDado: false, EstadoDado: estadoDado, IdTipoDado: false);

    [Fact]
    public void Celdas_vacias_conservan_y_llenas_pisan()
    {
        var a = Actual();
        var r = TerceroImportXlsx.MergeInto(a, Row(email: "nuevo@acme.test"));
        Assert.Equal("nuevo@acme.test", r.Email);
        Assert.Equal("Cali", r.Ciudad);
        Assert.Equal("300", r.Telefono);
        Assert.Equal("Agro", r.Sector);
        Assert.Equal(TerceroPerfil.Cliente, r.Perfiles);     // parser puso Ninguno, pero la celda vino vacia
        Assert.Equal(a.VendedorAsesorId, r.VendedorAsesorId); // vendedor vacio: conserva el asesor
        Assert.Equal(a.FichasJson, r.FichasJson);
        Assert.Equal(a.ImagenUrl, r.ImagenUrl);
    }

    [Fact]
    public void Enum_dado_si_pisa_y_vendedor_texto_reemplaza_asesor()
    {
        var r = TerceroImportXlsx.MergeInto(Actual(), Row(estado: TerceroEstado.Inactivo, estadoDado: true, vendedor: "Pedro"));
        Assert.Equal(TerceroEstado.Inactivo, r.Estado);
        Assert.Null(r.VendedorAsesorId);
        Assert.Equal("Pedro", r.Vendedor);
    }

    [Fact]
    public void Sin_cambios_cuando_la_fila_no_trae_nada_distinto()
    {
        var a = Actual();
        Assert.True(TerceroImportXlsx.SinCambios(a, TerceroImportXlsx.MergeInto(a, Row())));
        Assert.True(TerceroImportXlsx.SinCambios(a, TerceroImportXlsx.MergeInto(a, Row(ciudad: "Cali"))));
        Assert.False(TerceroImportXlsx.SinCambios(a, TerceroImportXlsx.MergeInto(a, Row(ciudad: "Bogota"))));
    }

    [Fact]
    public void Parser_marca_que_celdas_vinieron_llenas()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Terceros");
        ws.Cell(2, 1).Value = "Acme SAS";
        ws.Cell(2, 4).Value = "Inactivo";
        ws.Cell(2, 6).Value = "900111";
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;

        var row = Assert.Single(TerceroImportXlsx.Parse(ms).Rows);
        Assert.False(row.TipoDado);
        Assert.False(row.PerfilesDado);
        Assert.True(row.EstadoDado);
        Assert.False(row.IdTipoDado);
    }

    [Fact]
    public void Modular_aplica_solo_lo_lleno_en_columnas_y_ficha_publica()
    {
        var pubKey = DirectorioModularDefaults.SeccionKey("publica");
        var t = new Tercero
        {
            Nombre = "Acme SAS",
            Tipo = TerceroTipo.Empresa,
            Ciudad = "Cali",
            Email = "a@acme.test",
            FichasJson = "{\"" + pubKey + "\":{\"codigo\":\"DIR-0001\",\"ciudad\":\"Cali\"}}"
        };
        Assert.True(DirectorioModularFichaService.AplicarFila(t, Row(email: "nuevo@acme.test"), pubKey));
        Assert.Equal("nuevo@acme.test", t.Email);
        Assert.Equal("Cali", t.Ciudad);
        Assert.Contains("DIR-0001", t.FichasJson);       // codigo de creacion intacto
        Assert.Contains("nuevo@acme.test", t.FichasJson); // correo en la ficha publica

        // Segunda vez con lo mismo: nada cambia.
        Assert.False(DirectorioModularFichaService.AplicarFila(t, Row(email: "nuevo@acme.test"), pubKey));
    }
}
