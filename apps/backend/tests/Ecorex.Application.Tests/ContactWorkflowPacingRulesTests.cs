using Ecorex.Application.Gestor;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Xunit;
using static Ecorex.Application.Gestor.ContactWorkflowPacingRules;

namespace Ecorex.Application.Tests;

/// <summary>Reglas puras del ritmo de una accion del motor (ADR-0256): cupo, a quien le toca y validacion.</summary>
public class ContactWorkflowPacingRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);

    private static HistoryRun Run(Guid contact, ContactWorkflowRunStatus status, DateTimeOffset at, int attempts = 1)
        => new(Guid.NewGuid(), contact, status, attempts, at);

    [Theory]
    [InlineData(50, null, 0, 50)]
    [InlineData(50, 500, 480, 20)]
    [InlineData(50, 500, 500, 0)]
    [InlineData(50, 500, 600, 0)]
    [InlineData(500, 100, 0, 100)]
    [InlineData(0, 100, 0, 0)]
    public void Room_acota_el_paquete_con_lo_que_queda_del_dia(int batch, int? cap, int used, int expected)
        => Assert.Equal(expected, Room(batch, cap, used));

    [Fact]
    public void Cada_dia_no_planea_nada_aqui()
    {
        var plan = PlanNext(new[] { Guid.NewGuid() }, Array.Empty<HistoryRun>(), ContactRepeatMode.Daily, null, 10, Now);
        Assert.Equal(0, plan.Count);
    }

    [Fact]
    public void Una_vez_sigue_con_los_que_faltan_en_el_orden_del_segmento()
    {
        var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToList();
        var history = new[]
        {
            Run(ids[0], ContactWorkflowRunStatus.Sent, Now.AddDays(-1)),
            Run(ids[1], ContactWorkflowRunStatus.Failed, Now.AddDays(-1), attempts: 3) // agotado: cuenta como intentado
        };
        var plan = PlanNext(ids, history, ContactRepeatMode.Once, null, room: 2, Now);
        Assert.Empty(plan.RetryRunIds);
        Assert.Equal(new[] { ids[2], ids[3] }, plan.NewContactIds);
    }

    [Fact]
    public void Una_vez_con_el_filtro_cubierto_no_devuelve_a_nadie()
    {
        var ids = Enumerable.Range(0, 3).Select(_ => Guid.NewGuid()).ToList();
        var history = ids.Select(i => Run(i, ContactWorkflowRunStatus.Sent, Now.AddDays(-40))).ToList();
        Assert.Equal(0, PlanNext(ids, history, ContactRepeatMode.Once, null, 10, Now).Count);
    }

    [Fact]
    public void Fallidos_primero_luego_nuevos_y_los_saltados_al_final()
    {
        var ids = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
        var failed = Run(ids[0], ContactWorkflowRunStatus.Failed, Now.AddMinutes(-20));
        var skipped = Run(ids[1], ContactWorkflowRunStatus.Skipped, Now.AddMinutes(-20));
        var plan = PlanNext(ids, new[] { failed, skipped }, ContactRepeatMode.Once, null, room: 10, Now);
        Assert.Equal(new[] { failed.RunId, skipped.RunId }, plan.RetryRunIds);
        Assert.Equal(new[] { ids[2], ids[3] }, plan.NewContactIds);

        // Sin cupo para todos: los saltados son los que esperan.
        var tight = PlanNext(ids, new[] { failed, skipped }, ContactRepeatMode.Once, null, room: 3, Now);
        Assert.Equal(new[] { failed.RunId }, tight.RetryRunIds);
        Assert.Equal(new[] { ids[2], ids[3] }, tight.NewContactIds);
    }

    [Fact]
    public void Reintento_respeta_la_espera_minima()
    {
        var id = Guid.NewGuid();
        var recent = Run(id, ContactWorkflowRunStatus.Failed, Now.AddMinutes(-5));
        Assert.Equal(0, PlanNext(new[] { id }, new[] { recent }, ContactRepeatMode.Once, null, 10, Now).Count);
    }

    [Fact]
    public void Rotacion_vuelve_a_los_que_cumplieron_la_espera_los_mas_antiguos_primero()
    {
        var ids = Enumerable.Range(0, 4).Select(_ => Guid.NewGuid()).ToList();
        var history = new[]
        {
            Run(ids[0], ContactWorkflowRunStatus.Sent, Now.AddDays(-31)),
            Run(ids[1], ContactWorkflowRunStatus.Sent, Now.AddDays(-45)),
            Run(ids[2], ContactWorkflowRunStatus.Sent, Now.AddDays(-3)), // aun no cumple
            // Ultima fila manda: tuvo un envio viejo pero el ultimo es reciente.
            Run(ids[3], ContactWorkflowRunStatus.Sent, Now.AddDays(-90)),
            Run(ids[3], ContactWorkflowRunStatus.Sent, Now.AddDays(-1))
        };
        var plan = PlanNext(ids, history, ContactRepeatMode.AfterDays, 30, room: 10, Now);
        Assert.Equal(new[] { ids[1], ids[0] }, plan.NewContactIds);
    }

    [Fact]
    public void Rotacion_da_prioridad_a_los_que_nunca_recibieron()
    {
        var old = Guid.NewGuid();
        var fresh = Guid.NewGuid();
        var history = new[] { Run(old, ContactWorkflowRunStatus.Sent, Now.AddDays(-60)) };
        var plan = PlanNext(new[] { old, fresh }, history, ContactRepeatMode.AfterDays, 30, room: 1, Now);
        Assert.Equal(new[] { fresh }, plan.NewContactIds);
    }

    [Fact]
    public void Alcanzados_segun_el_modo()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        var dayStart = new DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero);
        var history = new[]
        {
            Run(a, ContactWorkflowRunStatus.Sent, Now.AddDays(-40)),
            Run(b, ContactWorkflowRunStatus.Failed, Now.AddDays(-2), attempts: 3),
            Run(c, ContactWorkflowRunStatus.Skipped, Now.AddHours(-1)), // no cuenta
            Run(b, ContactWorkflowRunStatus.Sent, Now.AddHours(-2))
        };
        Assert.Equal(2, Reached(history, ContactRepeatMode.Once, null, Now, dayStart));
        Assert.Equal(1, Reached(history, ContactRepeatMode.AfterDays, 30, Now, dayStart));
        Assert.Equal(1, Reached(history, ContactRepeatMode.Daily, null, Now, dayStart));
    }

    [Fact]
    public void Limites_del_dia_en_la_zona_del_tenant()
    {
        var bogota = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "SA Pacific Standard Time" : "America/Bogota");
        var (start, end) = DayBoundsUtc(new DateOnly(2026, 12, 22), bogota);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 5, 0, 0, TimeSpan.Zero), start);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 5, 0, 0, TimeSpan.Zero), end);
    }

    [Theory]
    [InlineData(0, ContactRepeatMode.Daily, null, true)]
    [InlineData(10001, ContactRepeatMode.Daily, null, true)]
    [InlineData(500, ContactRepeatMode.Once, null, false)]
    [InlineData(null, ContactRepeatMode.AfterDays, null, true)]
    [InlineData(null, ContactRepeatMode.AfterDays, 0, true)]
    [InlineData(null, ContactRepeatMode.AfterDays, 30, false)]
    public void Validacion_del_ritmo(int? tope, ContactRepeatMode mode, int? dias, bool error)
    {
        var (value, err) = ContactWorkflowPacing.Normalize(new ContactWorkflowPacing(tope, mode, dias));
        Assert.Equal(error, err is not null);
        if (!error) { Assert.NotNull(value); }
    }

    [Fact]
    public void Fuera_de_la_rotacion_no_se_guardan_dias()
    {
        var (value, _) = ContactWorkflowPacing.Normalize(new ContactWorkflowPacing(100, ContactRepeatMode.Once, 30));
        Assert.Null(value!.RepetirCadaDias);
    }
}
