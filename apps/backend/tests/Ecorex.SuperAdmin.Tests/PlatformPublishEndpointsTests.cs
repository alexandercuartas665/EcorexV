using Ecorex.SuperAdmin.Endpoints;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// API de plataforma (ADR-0213): el {plantilla} y el {empresa} de las rutas se resuelven por id, nombre o slug del
/// nombre. El slug debe ser estable y coincidir con lo que muestran GET /cerebros-plantilla y GET /empresas.
/// </summary>
public class PlatformPublishEndpointsTests
{
    [Theory]
    [InlineData("Guia de uso de ECOREX por IA", "guia-de-uso-de-ecorex-por-ia")]
    [InlineData("EMPRESA_DEMOSTRACION", "empresa-demostracion")]
    [InlineData("SKY SYSTEM", "sky-system")]
    [InlineData("  Cerebro de formularios  ", "cerebro-de-formularios")]
    [InlineData("Compa\u00f1\u00eda \u00c1ndina", "compania-andina")]
    [InlineData("a--b__c", "a-b-c")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Slugify_EsEstable(string? input, string expected)
        => Assert.Equal(expected, PlatformPublishEndpoints.Slugify(input));
}
