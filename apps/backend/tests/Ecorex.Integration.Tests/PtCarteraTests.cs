using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

// Cartera, semaforo, equipo y suplencias. Casos H02, H09, A05 y OP06 del manual.
public sealed partial class PtEncargosTests_Postgres
{
    [Fact]
    public async Task H02_H09_ElSemaforoSigueLaHolguraYLosPendientesDelCliente()
    {
        var e = await EscenarioAsync("PTE Cartera");
        var id = await e.CrearAsync(Nuevo());
        var f = await e.Ficha(id);
        var vence = f.Obligaciones.Where(o => o.Aplica).Min(o => o.Vence)!.Value;
        Assert.Equal(PtColor.Verde, f.Semaforo.Color);
        Assert.Equal(vence.DayNumber - e.Hoy.DayNumber - 40, f.Semaforo.Holgura);

        Assert.True((await e.InstalarAsync(e.Sofia)).Ok);
        var limite = new DateOnly(2026, 7, 21);
        var r = await e.Ger(id, (s, v) => s.ActivarAsync(id, v, limite));
        Assert.True(r.Ok, r.Mensaje);
        async Task<PtSemaforoDto> El(DateOnly dia)
        {
            e.Hoy = dia;
            var fila = (await e.Como(e.Sofia, s => s.ListarAsync())).Single();
            var ficha = (await e.Ficha(id)).Semaforo;
            Assert.Equal((fila.Semaforo.Color, fila.Semaforo.Motivo), (ficha.Color, ficha.Motivo)); // la grilla y la ficha dicen lo mismo
            return fila.Semaforo;
        }
        Assert.Empty((await El(limite)).Vencidos);
        var uno = await El(limite.AddDays(5));
        Assert.Equal(PtColor.Amarillo, uno.Color);
        Assert.Equal(5, uno.Atraso);
        var seis = await El(limite.AddDays(6));
        Assert.Equal(PtColor.Rojo, seis.Color);
        Assert.Contains("m\u00e1s de 5 d\u00edas", seis.Motivo);
        var tarde = await El(vence.AddDays(-39));
        Assert.Equal((PtColor.Rojo, -1), (tarde.Color, tarde.Holgura));
        Assert.Contains("Holgura negativa", tarde.Motivo);

        await e.ActivarAsync(id, PtEncargoEstado.Entregado);
        Assert.Equal(PtColor.Verde, (await El(vence.AddDays(20))).Color);
    }

    [Fact]
    public async Task OP06_UnSocioDelegaSuAprobacionPorFechas()
    {
        var e = await EscenarioAsync("PTE Suplencias");
        var ricardo = await SeedUserAsync(e.Tenant, "Ricardo", TenantRole.Advisor);
        var (d, h) = (new DateOnly(2026, 7, 15), new DateOnly(2026, 7, 31));
        Task<PtResult> Delega(Usuario de, Usuario a, DateOnly? desde, DateOnly? hasta, string? motivo = "Vacaciones") => e.Como(de, s => s.RegistrarSuplenciaAsync(a.TenantUserId, desde, hasta, motivo));
        Assert.Contains("otro socio", (await Delega(e.Sofia, ricardo, d, h)).Mensaje); // aun no tiene rol
        Assert.True((await e.Parametros(e.Admin, s => s.AsignarRolAsync(ricardo.TenantUserId, PtRol.Socio))).Ok);
        // Con dos socios el encargo nuevo queda sin socio: se escoge en la ficha.
        var id = await e.CrearAsync(Nuevo());
        Assert.True((await e.Ger(id, (s, v) => s.AsignarAsync(id, v, PtRol.Socio, e.Sofia.TenantUserId))).Ok);

        Assert.Contains("Solo un socio", (await Delega(e.Gerente, ricardo, d, h)).Mensaje);
        Assert.Contains("otro socio", (await Delega(e.Sofia, e.Gerente, d, h)).Mensaje);
        Assert.Contains("otro socio", (await Delega(e.Sofia, e.Sofia, d, h)).Mensaje);
        Assert.Contains("motivo", (await Delega(e.Sofia, ricardo, d, h, " ")).Mensaje);
        Assert.Contains("anterior a la inicial", (await Delega(e.Sofia, ricardo, h, d)).Mensaje);
        Assert.Contains("ya habr", (await Delega(e.Sofia, ricardo, d.AddDays(-9), d.AddDays(-1))).Mensaje);
        Assert.Contains("60 d", (await Delega(e.Sofia, ricardo, d, d.AddDays(61))).Mensaje);
        var r = await Delega(e.Sofia, ricardo, d, h);
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("Ya hay una suplencia", (await Delega(e.Sofia, ricardo, h, h.AddDays(5))).Mensaje);
        Assert.Contains("Ricardo", (await e.Ficha(id)).Bitacora[0].Texto);

        async Task<(PtSuplenciaEstado Estado, string? Suplente)> El(DateOnly dia)
        {
            e.Hoy = dia;
            var q = await e.Como(e.Sofia, s => s.EquipoYSuplenciasAsync());
            var p = q.Personas.Single(x => x.TenantUserId == e.Sofia.TenantUserId);
            Assert.Equal(1, p.SocioDe);
            return (q.Suplencias.Single().Estado, p.Suplente);
        }
        Assert.Equal((PtSuplenciaEstado.Programada, null), await El(d.AddDays(-1)));
        Assert.Equal((PtSuplenciaEstado.Vencida, null), await El(h.AddDays(1))); // vence sola
        Assert.Equal((PtSuplenciaEstado.Vigente, "Ricardo"), await El(h));

        var s1 = (await e.Como(e.Sofia, s => s.EquipoYSuplenciasAsync())).Suplencias.Single();
        Assert.Contains("Solo quien deleg", (await e.Como(ricardo, s => s.RevocarSuplenciaAsync(s1.Id, s1.Version))).Mensaje);
        Assert.False((await e.Como(e.Sofia, s => s.RevocarSuplenciaAsync(s1.Id, s1.Version + 1))).Ok);
        Assert.True((await e.Como(e.Sofia, s => s.RevocarSuplenciaAsync(s1.Id, s1.Version))).Ok);
        Assert.Equal((PtSuplenciaEstado.Revocada, null), await El(h));
        Assert.True((await Delega(e.Sofia, ricardo, h, h.AddDays(5))).Ok); // revocada la anterior, las fechas quedan libres

        var otra = await EscenarioAsync("PTE Suplencias B");
        Assert.Empty((await otra.Como(otra.Sofia, s => s.EquipoYSuplenciasAsync())).Suplencias);
        Assert.Contains("no encontrada", (await otra.Como(otra.Sofia, s => s.RevocarSuplenciaAsync(s1.Id, 2))).Mensaje);
    }
}
