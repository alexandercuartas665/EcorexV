using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>Pulso del encargo, suspension, cancelacion y recordatorio manual.</summary>
public sealed partial class PtEncargosTests_Postgres
{
    private static async Task<PtResult> Vez(Escenario e, Guid id, Usuario u, Func<IPtEncargosService, long, Task<PtResult>> f)
    {
        var v = (await e.Ficha(id)).Version;
        return await e.Como(u, s => f(s, v));
    }

    private async Task<TaskItemStatus> TareaAsync(Escenario e, string numero)
    {
        await using var ctx = _fixture.CreateContext(e.Tenant);
        return await ctx.TaskItems.Where(t => t.Number == numero).Select(t => t.Status).SingleAsync();
    }

    private async Task ManejoAsync(Escenario e, PtOpcionesManejo o)
    {
        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Opciones de manejo"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.Contains("0 a 365", (await e.Par(e.Laura, (s, v) => s.GuardarOpcionesManejoAsync(2025, v, o with { DiasDeshacer = 400 }))).Mensaje);
        var r = await e.Par(e.Laura, (s, v) => s.GuardarOpcionesManejoAsync(2025, v, o));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Equal("Sin cambios", (await e.Par(e.Laura, (s, v) => s.GuardarOpcionesManejoAsync(2025, v, o))).Mensaje);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Decision de la firma"))).Ok);
        await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025));
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v))).Ok);
    }

    [Fact]
    public async Task E11_SuspenderYReanudar_LoAtrasadoNoSaleSoloYLoVencidoSeDecide()
    {
        var (e, id) = await ActivoAsync("PTN Suspender");
        Assert.Contains("socio", (await Vez(e, id, e.Gerente, (s, v) => s.SuspenderAsync(id, v, "No paga"))).Mensaje); // inicial: solo el socio
        Assert.Equal("Escriba el motivo", (await Vez(e, id, e.Sofia, (s, v) => s.SuspenderAsync(id, v, " "))).Mensaje);
        Assert.False((await Vez(e, id, e.Sofia, (s, v) => s.ReanudarAsync(id, v, null))).Ok);
        var r = await Vez(e, id, e.Sofia, (s, v) => s.SuspenderAsync(id, v, "El cliente pidio una pausa"));
        Assert.True(r.Ok, r.Mensaje);
        var f = await e.Ficha(id);
        Assert.Equal((PtEncargoEstado.Suspendido, "El cliente pidio una pausa", null), (f.Estado, f.Lateral!.Motivo, f.Lateral.DeshacerHasta));
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("RN-PT-100"));
        Assert.Contains("solo consulta", (await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "patrimonio", "1"))).Mensaje);

        // Con la DI ya debida, el proceso diario no dispara ni avisa.
        e.Hoy = new DateOnly(2026, 8, 12);
        var p = await e.ProcesoAsync();
        Assert.Empty(p.Disparadas.Concat(p.PorRevisar).Concat(p.Avisos));

        // Vencio suspendido: reanudar exige la decision y queda escrita con su exposicion.
        e.Hoy = new DateOnly(2026, 9, 20);
        var i = (await e.Como(e.Sofia, s => s.ImpactoLateralAsync(id)))!;
        Assert.Contains(i.Vencidas, x => x is { Obligacion: PtObligacion.DI, Exposicion: > 0 });
        Assert.All(i.Vencidas.Where(x => x.Obligacion == PtObligacion.CBC), x => Assert.Null(x.Exposicion));
        Assert.Contains("decisi\u00f3n", (await Vez(e, id, e.Sofia, (s, v) => s.ReanudarAsync(id, v, null))).Mensaje);
        Assert.Equal(PtEncargoEstado.Suspendido, (await e.Ficha(id)).Estado);
        r = await Vez(e, id, e.Sofia, (s, v) => s.ReanudarAsync(id, v, "Se presenta con la sancion minima"));
        Assert.True(r.Ok, r.Mensaje);
        f = await e.Ficha(id);
        Assert.Null(f.Lateral);
        Assert.NotEqual(PtEncargoEstado.Suspendido, f.Estado);
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("RN-PT-101") && b.Texto.Contains("Se presenta con la sancion minima") && b.Texto.Contains("exposici\u00f3n estimada"));
        Assert.Equal(PtProgramaEstado.PorRevisar, Prog(f, PtObligacion.DI).Estado);
        Assert.Empty((await e.ProcesoAsync()).Disparadas); // sin rafaga
        Assert.True((await e.Como(e.Gerente, s => s.DispararProgramacionAsync(Prog(f, PtObligacion.DI).Id))).Ok);
    }

    [Fact]
    public async Task E11_CancelarYDeshacer_CierraTareasYSaleUnaNueva()
    {
        var (e, id) = await ActivoAsync("PTN Cancelar");
        await ManejoAsync(e, new PtOpcionesManejo(true, 10));
        e.Hoy = new DateOnly(2026, 8, 7);
        Assert.NotEmpty((await e.ProcesoAsync()).Disparadas);
        var tarea = Prog(await e.Ficha(id), PtObligacion.DI).Tarea!;
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.True((await e.Form(mario, s => s.InvitarAsync(id, new PtInvitar("Rita", "rita@empresa.test", false, null, [PtForm.F1])))).Ok);

        // Con la opcion, el gerente suspende; cancelar sigue siendo del socio, tambien desde suspendido.
        Assert.True((await Vez(e, id, e.Gerente, (s, v) => s.SuspenderAsync(id, v, "Pausa"))).Ok);
        Assert.Contains("socio", (await Vez(e, id, e.Gerente, (s, v) => s.CancelarEncargoAsync(id, v, "Se retiro"))).Mensaje);
        Assert.Equal("Escriba el motivo", (await Vez(e, id, e.Sofia, (s, v) => s.CancelarEncargoAsync(id, v, ""))).Mensaje);
        var antes = (await e.Como(e.Sofia, s => s.ImpactoLateralAsync(id)))!;
        Assert.Equal(1, antes.Invitaciones);
        var r = await Vez(e, id, e.Sofia, (s, v) => s.CancelarEncargoAsync(id, v, "El cliente se retiro"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.DoesNotContain("siguen abiertas", r.Mensaje);
        Assert.Equal(TaskItemStatus.Closed, await TareaAsync(e, tarea));
        var f = await e.Ficha(id);
        Assert.Equal((PtEncargoEstado.Cancelado, new DateOnly(2026, 8, 17)), (f.Estado, f.Lateral!.DeshacerHasta));
        Assert.DoesNotContain(await e.Form(mario, s => s.AccesosAsync(id)), a => a.Invitada);

        Assert.Contains("socio", (await Vez(e, id, e.Gerente, (s, v) => s.DeshacerCancelacionAsync(id, v))).Mensaje);
        e.Hoy = new DateOnly(2026, 8, 18);
        Assert.Contains("ya no se puede deshacer", (await Vez(e, id, e.Sofia, (s, v) => s.DeshacerCancelacionAsync(id, v))).Mensaje);
        e.Hoy = new DateOnly(2026, 8, 17);
        r = await Vez(e, id, e.Sofia, (s, v) => s.DeshacerCancelacionAsync(id, v));
        Assert.True(r.Ok, r.Mensaje);
        f = await e.Ficha(id);
        Assert.Null(f.Lateral);
        Assert.NotEqual(PtEncargoEstado.Suspendido, f.Estado); // vuelve al estado anterior a la pausa
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("RN-PT-103") && b.Texto.Contains(tarea) && b.Texto.Contains("sale una tarea nueva"));
        Assert.Equal(PtProgramaEstado.PorRevisar, Prog(f, PtObligacion.DI).Estado);
        Assert.Empty((await e.ProcesoAsync()).Disparadas);
        r = await e.Como(e.Gerente, s => s.DispararProgramacionAsync(Prog(f, PtObligacion.DI).Id));
        Assert.True(r.Ok, r.Mensaje);
        var nueva = Prog(await e.Ficha(id), PtObligacion.DI).Tarea!;
        Assert.NotEqual(tarea, nueva);
        Assert.Equal(TaskItemStatus.Closed, await TareaAsync(e, tarea));
        Assert.NotEqual(TaskItemStatus.Closed, await TareaAsync(e, nueva));
    }

    [Fact]
    public async Task E11_RecordatorioManual_SoloAQuienLeFaltaYConEspera()
    {
        var (e, id) = await ActivoAsync("PTN Recordar");
        Assert.Contains("Solo el gerente", (await Vez(e, id, e.Diego, (s, v) => s.RecordarClienteAsync(id, v))).Mensaje);
        Assert.Contains("Nadie del cliente", (await Vez(e, id, e.Gerente, (s, v) => s.RecordarClienteAsync(id, v))).Mensaje);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var luis = await ClienteAsync(e, id, "Luis", PtAccesoRol.Lector);
        for (var i = 0; i < 2; i++) // sin espera: dos el mismo dia
        {
            var r = await Vez(e, id, e.Gerente, (s, v) => s.RecordarClienteAsync(id, v));
            Assert.True(r.Ok, r.Mensaje);
            Assert.Contains("1 persona", r.Mensaje);
        }
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            Assert.Equal(2, await ctx.Notifications.CountAsync(n => n.RecipientTenantUserId == mario.TenantUserId && n.Title.StartsWith("La firma le recuerda")));
            Assert.False(await ctx.Notifications.AnyAsync(n => n.RecipientTenantUserId == luis.TenantUserId && n.Title.StartsWith("La firma le recuerda")));
        }
        Assert.Equal(4, (await e.Ficha(id)).Avisos.Count); // los manuales no se mezclan con los programados
        await ManejoAsync(e, new PtOpcionesManejo(DiasRecordatorio: 3));
        Assert.Contains("desde el 18/07/2026", (await Vez(e, id, e.Gerente, (s, v) => s.RecordarClienteAsync(id, v))).Mensaje);
        e.Hoy = new DateOnly(2026, 7, 18);
        Assert.Null((await e.Como(e.Gerente, s => s.RecordatorioAsync(id)))!.NoPuede);
    }

    [Fact]
    public async Task E11_Pulso_SaleDeLosDatosDelEncargo()
    {
        var (e, id) = await ActivoAsync("PTN Pulso");
        var p = (await e.Como(e.Gerente, s => s.PulsoAsync(id)))!;
        Assert.Equal((new DateOnly(2026, 9, 9), 56, 0, false), (p.Vence, p.Dias, p.Aceptados, p.Presentado));
        Assert.Equal(new DateTimeOffset(2026, 9, 10, 4, 59, 0, TimeSpan.Zero), p.Limite!.Value.ToUniversalTime()); // fin del dia en Colombia
        Assert.Equal(["C-ARR", "C-AM", "C-EXT", "C-EMI"], p.Puntos.Select(x => x.Codigo));
        Assert.False(p.Puntos[0].Ok);
        Assert.True(p.Puntos[2].NoAplica);
        await e.ActivarAsync(id, PtEncargoEstado.EnElaboracion);
        var antes = (await e.Como(e.Gerente, s => s.PulsoAsync(id)))!.Avance;
        Assert.InRange(antes, p.Avance + 1, 99);
        Assert.True((await Vez(e, id, e.Sofia, (s, v) => s.SuspenderAsync(id, v, "Pausa"))).Ok);
        Assert.Equal(antes, (await e.Como(e.Gerente, s => s.PulsoAsync(id)))!.Avance); // la pausa no cambia el avance
        var otra = await EscenarioAsync("PTN Pulso B");
        Assert.Null(await otra.Como(otra.Gerente, s => s.PulsoAsync(id)));
        Assert.Null(await otra.Como(otra.Gerente, s => s.ImpactoLateralAsync(id)));
        Assert.False((await otra.Como(otra.Sofia, s => s.CancelarEncargoAsync(id, 1, "x"))).Ok);
    }
}
