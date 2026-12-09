using Ecorex.Application.Gestor;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Reglas puras del paso "Completar datos" (ADR-0230).</summary>
public class ContactEnrichRulesTests
{
    private static readonly ContactWorkflowEnrichParams Ambos = new("cli_1", Guid.NewGuid(), Telefono: true, Correo: true);

    [Theory]
    [InlineData(true, null, null, true)]            // empresa sin nada
    [InlineData(true, "3001112233", null, true)]    // empresa sin correo
    [InlineData(true, null, "a@b.co", true)]        // empresa sin telefono
    [InlineData(true, "3001112233", "a@b.co", false)] // empresa completa
    [InlineData(false, null, null, false)]          // persona: nunca
    public void NeedsData_SoloEmpresasConAlgoFaltante(bool empresa, string? tel, string? mail, bool esperado)
        => Assert.Equal(esperado, ContactEnrichRules.NeedsData(empresa, tel, mail, Ambos));

    [Fact]
    public void NeedsData_RespetaLoQueElPasoBusca()
    {
        var soloTel = Ambos with { Correo = false };
        Assert.False(ContactEnrichRules.NeedsData(true, "3001112233", null, soloTel)); // le falta correo, pero no se busca
        Assert.True(ContactEnrichRules.NeedsData(true, " ", "a@b.co", soloTel));
    }

    [Theory]
    [InlineData(null, 0, ContactEnrichRules.DefaultBatch)]
    [InlineData(3, 0, 3)]
    [InlineData(3, 2, 1)]
    [InlineData(3, 5, 0)]
    [InlineData(500, 0, ContactEnrichRules.HardBatch)]
    public void BatchSize_DescuentaLoQueSigueEnCola(int? package, int queued, int esperado)
        => Assert.Equal(esperado, ContactEnrichRules.BatchSize(package, queued));

    private static readonly DateTimeOffset Ahora = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(5, 0, 0, 5)]    // nada encolado hoy
    [InlineData(5, 0, 5, 0)]    // ya se encolo el paquete de hoy: NO se rellena aunque la cola este vacia
    [InlineData(5, 2, 3, 2)]    // faltan 2 del dia
    [InlineData(null, 0, ContactEnrichRules.DefaultBatch, 0)]
    public void NewRoom_SinRepetir_ElPaqueteEsElTopeDelDia(int? package, int queued, int hoy, int esperado)
        => Assert.Equal(esperado, ContactEnrichRules.NewRoom(package, null, queued, hoy, Ahora.AddHours(-1), Ahora));

    [Theory]
    [InlineData(59, 0)]   // aun no pasa el intervalo
    [InlineData(60, 5)]   // otro paquete
    public void NewRoom_ConRepetir_EncolaOtroPaqueteCadaIntervalo(int minutos, int esperado)
        => Assert.Equal(esperado, ContactEnrichRules.NewRoom(5, 60, 0, 5, Ahora.AddMinutes(-minutos), Ahora));

    [Fact]
    public void StatusLabel_DistingueEncontradoDeSinDatos()
    {
        Assert.Equal("Encontrado", ContactEnrichRules.StatusLabel(ContactWorkflowRunStatus.Sent));
        Assert.Equal("Sin datos", ContactEnrichRules.StatusLabel(ContactWorkflowRunStatus.NoData));
        Assert.Equal("En cola", ContactEnrichRules.StatusLabel(ContactWorkflowRunStatus.Pending));
        Assert.Equal("Buscando", ContactEnrichRules.StatusLabel(ContactWorkflowRunStatus.Processing));
        Assert.Equal("Fallo", ContactEnrichRules.StatusLabel(ContactWorkflowRunStatus.Failed));
    }

    [Theory]
    [InlineData("CLINICA DENTAL SONRISA S.A.S.", "Clinica Dental Sonrisa", true)]
    [InlineData("Estacion Dental", "Estaci\u00f3n Dental - Sede Unicentro", true)]
    [InlineData("Ferreteria El Tornillo Ltda", "Tornillos y Tuercas del Norte", false)]
    [InlineData("Sonrisa", "Clinica Sonrisa Bogota", true)]
    [InlineData("Sonrisa", "Odontologia Integral", false)]
    [InlineData("Clinica Sonrisa", null, false)]
    public void NameMatches_ConfirmaQueLaFichaEsDeLaEmpresa(string tercero, string? ficha, bool esperado)
        => Assert.Equal(esperado, ContactEnrichRules.NameMatches(tercero, ficha));

    [Fact]
    public void Tokens_QuitaTildesSignosYRelleno()
        => Assert.Equal(new[] { "clinica", "dental", "nina" }, ContactEnrichRules.Tokens("Cl\u00ednica Dental de la Ni\u00f1a S.A.S."));
}
