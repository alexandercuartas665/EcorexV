using Ecorex.Application.Storage;
using Ecorex.SuperAdmin.Components.Pages;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Orden de los documentos de una factura en el Conciliador DIAN: primero el proveedor integrador,
/// al final la DIAN; dentro de cada grupo el PDF antes que el XML.</summary>
public class ConciliacionArchivosOrdenTests
{
    private static StoredFileDto F(string ref2, string fileName, string contentType) =>
        new(Guid.NewGuid(), "ConciliacionDian", "CUFE1", ref2, fileName, contentType, 100, DateTimeOffset.UtcNow, "Local");

    [Fact]
    public void Integrador_primero_dian_al_final_y_pdf_antes_que_xml()
    {
        // Orden de llegada tipico del gestor: DIAN primero (se carga antes que la ingesta del integrador).
        var files = new[]
        {
            F("DIAN_XML", "CUFE1_dian.xml", "application/xml"),
            F("DIAN_PDF", "CUFE1_dian.pdf", "application/pdf"),
            F("NEWTON_XML", "CUFE1.xml", "application/xml"),
            F("NEWTON_PDF", "CUFE1_newton.pdf", "application/pdf"),
        };

        var orden = ConciliacionDian.OrdenarArchivos(files).Select(f => f.Ref2).ToList();

        Assert.Equal(new[] { "NEWTON_PDF", "NEWTON_XML", "DIAN_PDF", "DIAN_XML" }, orden);
    }

    [Fact]
    public void Archivo_sin_etiqueta_conocida_queda_entre_integrador_y_dian()
    {
        var files = new[]
        {
            F("DIAN_PDF", "CUFE1_dian.pdf", "application/pdf"),
            F("OTRO", "soporte.pdf", "application/pdf"),
            F("NEWTON_PDF", "CUFE1_newton.pdf", "application/pdf"),
        };

        var orden = ConciliacionDian.OrdenarArchivos(files).Select(f => f.Ref2).ToList();

        Assert.Equal(new[] { "NEWTON_PDF", "OTRO", "DIAN_PDF" }, orden);
    }
}
