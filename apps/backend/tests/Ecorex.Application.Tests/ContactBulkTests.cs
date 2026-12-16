using System.IO.Compression;
using System.Text;
using ClosedXML.Excel;
using Ecorex.Application.Directorio;
using Ecorex.Application.Directorio.CargaMasiva;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Reglas puras de la carga masiva de contactos (ADR-0247): lectura, columnas, valores, de quien es la fila y deshacer.</summary>
public sealed class ContactBulkTests
{
    private static readonly IReadOnlyList<TerceroFieldDto> Campos =
    [
        Campo("comercial", "segmento", "Segmento", TerceroFieldType.Select, "Oro\nPlata"),
        Campo("comercial", "cupo", "Cupo", TerceroFieldType.Currency),
        Campo("comercial", "desde", "Cliente desde", TerceroFieldType.Date),
        Campo("fiscal", "notas", "Notas", TerceroFieldType.Text),
        Campo("cliente", "notas", "Notas", TerceroFieldType.Text)
    ];

    private static readonly ContactBulkCatalogo Catalogo = new(Campos.ToDictionary(ContactBulkCampos.ClaveDe),
        new Dictionary<string, IReadOnlyDictionary<string, Guid>>(), new Dictionary<string, (Guid, string)>());

    private static TerceroFieldDto Campo(string ficha, string clave, string etiqueta, TerceroFieldType tipo, string? opciones = null)
        => new(Guid.NewGuid(), ficha, clave, etiqueta, tipo, 1, 0, opciones);

    private static ContactBulkFila Fila(params (string Campo, string Valor)[] datos)
    {
        var f = ContactBulkValores.Validar(2, datos.ToDictionary(d => d.Campo, d => d.Valor), Catalogo);
        ContactBulkValores.Deducir(f);
        return f;
    }

    private static ContactBulkCandidato Contacto(string nombre, TerceroTipo tipo, string? doc = null, string? tel = null, string? correo = null)
        => new(Guid.NewGuid(), nombre, tipo, TerceroEstado.Activo, doc, tel, correo);

    // ---- Lectura ----

    [Fact]
    public async Task Excel_MuyComprimido_SeRechazaSinAbrirlo()
    {
        // Pesa pocos KB y descomprimido pasa el tope: no puede llegar a ClosedXML.
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var s = zip.CreateEntry("xl/worksheets/sheet1.xml", CompressionLevel.SmallestSize).Open();
            var mega = new byte[1024 * 1024];
            for (var i = 0; i <= ContactBulkArchivo.TopeBytesExcelAbierto / mega.Length; i++) { s.Write(mega); }
        }
        var zipBytes = ms.ToArray();
        Assert.True(zipBytes.Length < ContactBulkArchivo.TopeBytesExcel);
        var (tabla, error) = await ContactBulkArchivo.LeerAsync(zipBytes);
        Assert.Null(tabla);
        Assert.Contains("al abrirlo", error);

        // El tope suma todas las partes, no mira cada una por separado.
        Assert.True(ContactBulkArchivo.CabeAbierto(DosPartes(), 2000));
        Assert.False(ContactBulkArchivo.CabeAbierto(DosPartes(), 1999));

        static byte[] DosPartes()
        {
            using var m = new MemoryStream();
            using (var z = new ZipArchive(m, ZipArchiveMode.Create, leaveOpen: true))
            {
                foreach (var n in new[] { "a", "b" }) { using var p = z.CreateEntry(n).Open(); p.Write(new byte[1000]); }
            }
            return m.ToArray();
        }
    }

    [Fact]
    public async Task Excel_ConservaCelularesFechasYNumeroDeFila()
    {
        using var libro = new XLWorkbook();
        var h = libro.AddWorksheet("Contactos");
        h.Cell(1, 1).Value = "Nombre";
        h.Cell(1, 2).Value = "Celular";
        h.Cell(1, 3).Value = "Desde";
        h.Cell(3, 1).Value = "Ana";
        h.Cell(3, 2).Value = 573001112233;
        h.Cell(3, 3).Value = new DateTime(2026, 3, 4);
        using var ms = new MemoryStream();
        libro.SaveAs(ms);
        var (t, error) = await ContactBulkArchivo.LeerAsync(ms.ToArray());
        Assert.Null(error);
        var fila = Assert.Single(t!.Filas);
        Assert.Equal(3, fila.Fila);
        Assert.Equal(["Ana", "573001112233", "2026-03-04"], fila.Celdas);
    }

    [Fact]
    public async Task Csv_Latin1YJsonAnidado_SeLeen()
    {
        var (csv, _) = await ContactBulkArchivo.LeerAsync(Encoding.Latin1.GetBytes("nombre;ciudad\nJos\u00e9;Bogot\u00e1\n"));
        Assert.Equal(["Jos\u00e9", "Bogot\u00e1"], Assert.Single(csv!.Filas).Celdas);
        var (json, _) = await ContactBulkArchivo.LeerAsync(Encoding.UTF8.GetBytes("""{"contactos":[{"nombre":"Ana","campos":{"segmento":"Oro"}},{"nombre":"Beto"}]}"""));
        Assert.Equal(["nombre", "segmento"], json!.Encabezados);
        Assert.Equal(["Beto", null], json.Filas[1].Celdas);
    }

    [Theory]
    [InlineData("")]
    [InlineData("nombre;tipo\n")]
    [InlineData("[{\"nombre\":")]
    public async Task ArchivoQueNoSirve_DiceElMotivo(string contenido)
        => Assert.NotNull((await ContactBulkArchivo.LeerAsync(Encoding.UTF8.GetBytes(contenido))).Error);

    // ---- Columnas ----

    [Fact]
    public void Columnas_SeReconocen_YLoDudosoSeAvisa()
    {
        var c = ContactBulkCampos.Repartir(["Celular", "Tel\u00e9fono", "Nombre completo", "Segmento", "Notas", "Motivo"], null, Campos);
        Assert.Equal([null, "telefono", "nombre", "comercial.segmento", null, null], c.Campos);
        Assert.Equal(["Celular", "Notas"], c.Ignoradas.Select(i => i.Columna).Order());
        c = ContactBulkCampos.Repartir(["Notas", "Cel 2"], new Dictionary<string, string> { ["notas"] = "fiscal.notas", ["cel 2"] = "telefono" }, Campos);
        Assert.Equal(["fiscal.notas", "telefono"], c.Campos);
    }

    [Fact]
    public void Columnas_SoloRazonSocial_SonEmpresas_YNitSueltoConPersonaNoSeAsigna()
    {
        var c = ContactBulkCampos.Repartir(["Raz\u00f3n social", "NIT"], null, Campos);
        Assert.Equal(["nombre", "identificacion"], c.Campos);
        Assert.True(c.DeEmpresas);
        c = ContactBulkCampos.Repartir(["Nombre", "Empresa", "NIT"], null, Campos);
        Assert.Equal(["nombre", "empresa", null], c.Campos);
        Assert.False(c.DeEmpresas);
    }

    // ---- Valores ----

    [Theory]
    [InlineData("comercial.cupo", "1.234.567,89", "1234567.89")]
    [InlineData("comercial.cupo", "$ 1.234", "1234")]
    [InlineData("comercial.cupo", "0,125", "0.125")]
    [InlineData("comercial.desde", "31/12/2026", "2026-12-31")]
    [InlineData("comercial.segmento", " ORO ", "Oro")]
    [InlineData("telefono", "+57 300 111 2233", "573001112233")]
    [InlineData("perfiles", "cliente, proveedor", "Cliente, Proveedor")]
    public void Valores_SeNormalizan(string campo, string crudo, string esperado)
    {
        var f = Fila((campo, crudo));
        Assert.Empty(f.Errores);
        Assert.Equal(esperado, f.Valores[campo]);
    }

    [Theory]
    [InlineData("comercial.cupo", "mucho")]
    [InlineData("comercial.desde", "31/02/2026")]
    [InlineData("comercial.segmento", "Bronce")]
    [InlineData("telefono", "123")]
    [InlineData("email", "ana arroba x")]
    [InlineData("estado", "inactivo")]
    [InlineData("tipo", "marciano")]
    public void Valores_LoQueNoSeEntiende_EsError(string campo, string crudo) => Assert.Single(Fila((campo, crudo)).Errores);

    // ---- De quien es la fila ----

    [Fact]
    public void Indice_Documento_IgnoraPuntosYDigitoDeVerificacion()
    {
        var acme = Contacto("Acme", TerceroTipo.Empresa, "900123456");
        Assert.Equal(acme, new ContactBulkIndice([acme]).Buscar(Fila(("nombre", "ACME S.A.S."), ("identificacion", "900.123.456-7"))).Contacto);
    }

    [Fact]
    public void Indice_TelefonoDeOtroNombre_YDosPosibles_NoSeAdivinan()
    {
        var ana = Contacto("Ana Perez", TerceroTipo.Persona, tel: "3001112233");
        var ix = new ContactBulkIndice([ana, Contacto("Luis Mora", TerceroTipo.Persona, correo: "l@x.test"), Contacto("Luis Mora", TerceroTipo.Persona, correo: "l@x.test")]);
        Assert.Equal(ana, ix.Buscar(Fila(("nombre", "Perez Ana Maria"), ("telefono", "573001112233"))).Contacto);
        Assert.NotNull(ix.Buscar(Fila(("nombre", "Carlos Ruiz"), ("telefono", "3001112233"))).Duda);
        Assert.NotNull(ix.Buscar(Fila(("nombre", "Luis Mora"), ("email", "L@x.test"))).Duda);
        var nuevo = ix.Buscar(Fila(("nombre", "Zoe Gil"), ("telefono", "3009998877")));
        Assert.Null(nuevo.Contacto);
        Assert.Null(nuevo.Duda);
    }

    [Fact]
    public void Indice_PersonaYEmpresaConElMismoTelefono_NoSeConfunden()
    {
        var ix = new ContactBulkIndice([Contacto("Acme", TerceroTipo.Empresa, tel: "6015551234")]);
        var h = ix.Buscar(Fila(("nombre", "Ana"), ("tipo", "persona"), ("telefono", "6015551234")));
        Assert.Null(h.Contacto);
        Assert.Null(h.Duda);
    }

    // ---- Aplicar y deshacer ----

    [Fact]
    public void Editor_LlenaVacios_YDeshaceSoloLoQueNadieToco()
    {
        var t = new Tercero { Nombre = "Ana", Tipo = TerceroTipo.Persona, Ciudad = "Cali", FichasJson = """{"fiscal":{"notas":"previa"}}""" };
        var valores = new Dictionary<string, string> { ["ciudad"] = "Bogota", ["cargo"] = "Gerente", ["email"] = "a@x.test", ["fiscal.notas"] = "otra", ["comercial.segmento"] = "Oro" };
        var ed = new ContactBulkEditor(t);
        Assert.Null(ed.Aplicar(valores, reemplazar: false));
        ed.Guardar();
        Assert.Equal(("Cali", "Gerente", "a@x.test"), (t.Ciudad, t.Cargo, t.Email));
        Assert.Equal(2, ed.Conservados);
        Assert.Contains("previa", t.FichasJson);
        Assert.Contains("Oro", t.FichasJson);

        t.Cargo = "Directora"; // alguien lo cambio despues
        Assert.Equal((2, 1), new ContactBulkEditor(t).Deshacer(ed.Antes, ed.Despues));
        Assert.Equal(("Directora", null), (t.Cargo, t.Email));
        Assert.DoesNotContain("Oro", t.FichasJson);
    }

    [Fact]
    public void Editor_Reemplazar_Pisa_YLosPerfilesSeSuman()
    {
        var t = new Tercero { Nombre = "Ana", Tipo = TerceroTipo.Persona, Ciudad = "Cali", Perfiles = TerceroPerfil.Cliente };
        new ContactBulkEditor(t).Aplicar(new Dictionary<string, string> { ["ciudad"] = "Bogota", ["perfiles"] = "Proveedor" }, reemplazar: true);
        Assert.Equal(("Bogota", TerceroPerfil.Cliente | TerceroPerfil.Proveedor), (t.Ciudad, t.Perfiles));
    }
}
