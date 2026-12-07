using Ecorex.Application.DataContainers;
using Ecorex.Application.Notifications;
using Ecorex.Application.Scheduling;

namespace Ecorex.Application.Tests;

/// <summary>ADR-0226: reglas puras del aviso de fin de corrida (condicion, tokens, render, validacion).</summary>
public class ImportNotifyRulesTests
{
    private static readonly TimeZoneInfo Bogota = ScheduledJobRecurrence.ResolveTimeZone("America/Bogota");

    [Theory]
    [InlineData(ImportNotifyCuando.Siempre, true, 0, 0, true)]
    [InlineData(ImportNotifyCuando.Siempre, false, 0, 0, true)]
    [InlineData(ImportNotifyCuando.SoloOk, true, 0, 0, true)]
    [InlineData(ImportNotifyCuando.SoloOk, false, 5, 5, false)]
    [InlineData(ImportNotifyCuando.SoloConCambios, true, 0, 0, false)]
    [InlineData(ImportNotifyCuando.SoloConCambios, true, 1, 0, true)]
    [InlineData(ImportNotifyCuando.SoloConCambios, true, 0, 3, true)]
    [InlineData(ImportNotifyCuando.SoloConCambios, false, 9, 9, false)]
    [InlineData(ImportNotifyCuando.SoloFallo, false, 0, 0, true)]
    [InlineData(ImportNotifyCuando.SoloFallo, true, 0, 0, false)]
    public void DebeAvisar_SegunCondicion(ImportNotifyCuando cuando, bool ok, int ins, int upd, bool esperado)
        => Assert.Equal(esperado, ImportNotifyRules.DebeAvisar(cuando, ok, ins, upd));

    [Fact]
    public void Tokens_FechasEnZonaDelTenant_YConteos()
    {
        var inicio = new DateTimeOffset(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);
        var run = new ImportNotifyRun(true, 12, 3, 1, inicio, inicio.AddMinutes(5), "ok");
        var t = ImportNotifyRules.Tokens(run, "Cargue", "Ventas", Bogota, "Libro", "https://x/a/abc");

        Assert.Equal("exitosa", t["corrida.resultado"]);
        Assert.Equal("12", t["corrida.insertadas"]);
        Assert.Equal("3", t["corrida.actualizadas"]);
        Assert.Equal("15", t["corrida.total"]);
        Assert.Equal("2026-12-07 07:00", t["corrida.inicio"]); // UTC-5
        Assert.Equal("2026-12-07 07:05", t["corrida.fin"]);
        Assert.Equal("Ventas", t["contenedor.nombre"]);
        Assert.Equal("https://x/a/abc", t["libro.enlace"]);
        Assert.Equal("con errores", ImportNotifyRules.Tokens(run with { Ok = false }, null, null, Bogota)["corrida.resultado"]);
    }

    [Fact]
    public void Render_SustituyeTokens_Hoy_YDejaVacioLoDesconocido()
    {
        var run = new ImportNotifyRun(true, 2, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null);
        var t = ImportNotifyRules.Tokens(run, "DIAN", null, Bogota);
        var s = ImportNotifyRules.Render("{proceso.nombre} {hoy}: {corrida.insertadas} {no.existe}fin", t, new DateOnly(2026, 12, 7));

        Assert.StartsWith("DIAN ", s);
        Assert.Contains("2026-12-07", s);
        Assert.EndsWith(": 2 fin", s);
        Assert.Equal(string.Empty, ImportNotifyRules.Render("  ", t, new DateOnly(2026, 12, 7)));
    }

    [Fact]
    public void Variables_DeLaPlantilla_SeRenderizanSinAcentos()
    {
        var run = new ImportNotifyRun(true, 4, 1, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null);
        var t = ImportNotifyRules.Tokens(run, "Cargue", null, Bogota);
        var v = ImportNotifyRules.Variables(new Dictionary<string, string> { ["Numero"] = "{corrida.total}", ["Descripcion"] = "{proceso.nombre}" }, t, new DateOnly(2026, 12, 7));

        Assert.Equal("5", v["numero"]);
        Assert.Equal("Cargue", v["descripcion"]);
        Assert.Equal("4", v["corrida.insertadas"]); // copia de los tokens
    }

    [Fact]
    public void Validar_PorCanal()
    {
        Assert.NotNull(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.WhatsAppGrupo }));
        Assert.Null(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.WhatsAppGrupo, LineaId = Guid.NewGuid(), GrupoJid = "1@g.us" }));
        Assert.NotNull(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.Telegram }));
        Assert.NotNull(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.WhatsApp, LineaId = Guid.NewGuid(), Plantilla = "aviso" }));
        Assert.Null(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.WhatsApp, LineaId = Guid.NewGuid(), Plantilla = "aviso", Telefonos = ["3001234567"] }));
        Assert.NotNull(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.Correo, Correos = ["no-es-correo"] }));
        Assert.Null(ImportNotifyRules.Validar(new ImportNotifyConfig { Canal = NotifyChannel.Correo, Correos = ["a@b.co"] }));
    }

    [Fact]
    public void Json_IdaYVuelta_EnumsComoTexto()
    {
        var cfg = new ImportNotifyConfig { Cuando = ImportNotifyCuando.SoloConCambios, Canal = NotifyChannel.Telegram, ChatId = "-100" };
        var json = ImportNotifyRules.Serialize(cfg);

        Assert.Contains("\"SoloConCambios\"", json);
        Assert.Contains("\"Telegram\"", json);
        Assert.Equal(cfg with { }, ImportNotifyRules.Parse(json) with { });
        Assert.Null(ImportNotifyRules.Parse("{no json"));
    }

    [Theory]
    [InlineData("3001234567", "+573001234567")]
    [InlineData("+57 300 123 4567", "+573001234567")]
    [InlineData("0057 3001234567", "+573001234567")]
    [InlineData("123", null)]
    public void NormalizarTelefono(string entrada, string? esperado)
        => Assert.Equal(esperado, ImportNotifyRules.NormalizarTelefono(entrada));
}
