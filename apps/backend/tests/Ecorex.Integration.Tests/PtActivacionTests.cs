using Ecorex.Application.PreciosTransferencia;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0268 (activacion, flujos y programaciones). Casos simulados del manual que cubren: A07, F01, F02, IN-01, IN-02,
/// IN-06, IN-07, NV-E02, NV-G01, NV-G02, S07, S08 y S25.
/// </summary>
public sealed partial class PtEncargosTests_Postgres
{
    [Fact]
    public async Task Kit_SeInstalaUnaVezYTodoONada()
    {
        var e = await EscenarioAsync("PTF Kit");
        Assert.False((await e.InstalarAsync(e.Diego)).Ok);
        var r = await e.InstalarAsync(e.Sofia);
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("ya estaban", (await e.InstalarAsync(e.Admin)).Mensaje);

        await using var ctx = _fixture.CreateContext(e.Tenant);
        var columnas = await ctx.TaskBoardColumns.OrderBy(c => c.SortOrder).ToListAsync();
        Assert.Equal(PtKitService.Columnas, columnas.Select(c => c.Name));
        Assert.All(columnas, c => Assert.False(c.IsDone)); // arrastrar a una columna de cierre cancelaria el flujo
        var defs = await ctx.WorkflowDefinitions.ToListAsync();
        Assert.Equal(["FLW-PT-CBC", "FLW-PT-DI", "FLW-PT-IL", "FLW-PT-IM"], defs.Select(d => d.ProcessCode).Order());
        Assert.All(defs, d => { Assert.True(d.IsPublished); Assert.Contains(BpmnProcessParser.Parse(d.BpmnXml).Nodes, n => n.BpmnElementId == "Fin"); });
        Assert.Equal(5, await ctx.PtConceptos.CountAsync());

        // El cargo sigue al rol.
        Assert.Equal(e.Diego.TenantUserId, await MiembroAsync(ctx, PtRol.Documentador));
        Assert.True((await e.Parametros(e.Admin, s => s.AsignarRolAsync(e.Diego.TenantUserId, PtRol.Calidad))).Ok);
        Assert.Null(await MiembroAsync(ctx, PtRol.Documentador));
        Assert.Equal(e.Diego.TenantUserId, await MiembroAsync(ctx, PtRol.Calidad));

        // Si un codigo ya esta usado, no queda nada a medias.
        var otra = await EscenarioAsync("PTF Kit choque");
        await using var ctx2 = _fixture.CreateContext(otra.Tenant);
        ctx2.TaskBoards.Add(new TaskBoard { TenantId = otra.Tenant, Code = "PT", Name = "Otro" });
        await ctx2.SaveChangesAsync();
        Assert.Contains("tablero PT", (await otra.InstalarAsync(otra.Admin)).Mensaje);
        Assert.Empty(await ctx2.WorkflowDefinitions.ToListAsync());
        Assert.Empty(await ctx2.PtCargos.ToListAsync());

        static async Task<Guid?> MiembroAsync(Ecorex.Infrastructure.Persistence.EcorexDbContext c, PtRol rol)
            => await (from p in c.PtCargos where p.Rol == rol join m in c.OrgUnitMembers on p.OrgUnitId equals m.OrgUnitId select (Guid?)m.TenantUserId).SingleOrDefaultAsync();
    }

    [Fact]
    public async Task A07_IN01_ActivarProponeFechaYCreaLasTareas()
    {
        var e = await EscenarioAsync("PTF A07");
        var id = await e.CrearAsync(Nuevo("900123451")); // digito 1: vence el 09/09/2026
        var propuesta = (await e.Como(e.Gerente, s => s.PropuestaActivacionAsync(id)))!;
        Assert.Equal(new DateOnly(2026, 9, 9), propuesta.Vence);
        Assert.Equal(new DateOnly(2026, 7, 31), propuesta.Limite);
        Assert.Contains("40 d\u00edas de elaboraci\u00f3n", propuesta.Porque);
        Assert.Contains("inst\u00e1lelos", (await e.Ger(id, (s, v) => s.ActivarAsync(id, v, propuesta.Limite))).Mensaje);

        Assert.True((await e.InstalarAsync(e.Sofia)).Ok);
        Assert.Contains("Activan el encargo", (await e.Doc(id, (s, v) => s.ActivarAsync(id, v, propuesta.Limite))).Mensaje);
        // IN-02: fecha vacia, pasada o posterior al vencimiento
        Assert.Contains("Escriba la fecha", (await e.Ger(id, (s, v) => s.ActivarAsync(id, v, null))).Mensaje);
        Assert.Contains("anterior a hoy", (await e.Ger(id, (s, v) => s.ActivarAsync(id, v, new DateOnly(2026, 7, 14)))).Mensaje);
        Assert.Contains("anterior al vencimiento legal", (await e.Ger(id, (s, v) => s.ActivarAsync(id, v, new DateOnly(2026, 9, 9)))).Mensaje);
        Assert.Equal(PtEncargoEstado.Borrador, (await e.Ficha(id)).Estado);

        var r = await e.Ger(id, (s, v) => s.ActivarAsync(id, v, propuesta.Limite));
        Assert.True(r.Ok, r.Mensaje);
        var f = await e.Ficha(id);
        Assert.Equal(PtEncargoEstado.EnRecoleccion, f.Estado);
        Assert.Equal(propuesta.Limite, f.LimiteInsumos);
        Assert.Equal("Gerardo", f.ActivadoPor);
        // DI dispara 60 dias antes salvo en este encargo (33): aun no le toca. IL (90) e IM (75) si.
        Assert.Equal(PtProgramaEstado.Programada, Prog(f, PtObligacion.DI).Estado);
        var il = Prog(f, PtObligacion.IL);
        Assert.Equal(PtProgramaEstado.Disparada, il.Estado);
        Assert.Null(il.LeTocaba); // al activar no es un atraso del sistema
        Assert.Equal("Solicitar insumos al cliente", il.Pasos.Single(p => p.Actual).Nombre);
        Assert.Equal(6, il.Pasos.Count);
        Assert.False((await e.Ger(id, (s, v) => s.ActivarAsync(id, v, propuesta.Limite))).Ok);

        await using var ctx = _fixture.CreateContext(e.Tenant);
        var t = await ctx.TaskItems.SingleAsync(x => x.Id == il.TareaId);
        Assert.StartsWith("ENC-25-001 \u00b7 Informe local", t.Title);
        Assert.Equal(PtZona.Fin(new DateOnly(2026, 9, 9)), t.DueDate);
        Assert.Equal("Insumos del cliente", await ctx.TaskBoardColumns.Where(c => c.Id == t.ColumnId).Select(c => c.Name).SingleAsync());
        Assert.Equal(e.Gerente.TenantUserId, t.AssigneeTenantUserId);
        Assert.Null(t.RequesterEmail); // sin datos del cliente en la tarea
    }

    [Fact]
    public async Task ActivarExigeCifrasEquipoYAlcance()
    {
        var e = await EscenarioAsync("PTF Exige");
        Assert.True((await e.InstalarAsync(e.Sofia)).Ok);
        var id = await e.CrearAsync(Nuevo());
        var lim = new DateOnly(2026, 7, 31);
        Assert.True((await e.Ger(id, (s, v) => s.AsignarAsync(id, v, PtRol.Socio, null))).Ok);
        Assert.Contains("gerente y el socio", (await e.Ger(id, (s, v) => s.ActivarAsync(id, v, lim))).Mensaje);
        Assert.True((await e.Ger(id, (s, v) => s.AsignarAsync(id, v, PtRol.Socio, e.Sofia.TenantUserId))).Ok);
        Assert.True((await e.Doc(id, (s, v) => s.AgregarOperacionAsync(id, v))).Ok);
        Assert.Contains("necesita su monto", (await e.Ger(id, (s, v) => s.ActivarAsync(id, v, lim))).Mensaje);
    }

    [Fact]
    public async Task Flujo_DevolverRepiteElPasoYElCierreCumpleLaProgramacion()
    {
        var (e, id) = await ActivoAsync("PTF Devolver");
        var tarea = Prog(await e.Ficha(id), PtObligacion.IL).Tarea!;
        await e.PasoAsync(tarea, e.Gerente);
        Assert.Equal("Validar insumos (C-ARR)", await Actual());
        Assert.Equal("Validaci\u00f3n (C-ARR)", await Columna());
        await e.PasoAsync(tarea, e.Sofia, "Devuelto");
        Assert.Equal("Solicitar insumos al cliente", await Actual());
        Assert.Equal("Insumos del cliente", await Columna());
        await e.PasoAsync(tarea, e.Gerente);
        await e.PasoAsync(tarea, e.Sofia, "Aprobado");
        Assert.Equal("An\u00e1lisis", await Columna());
        await e.PasoAsync(tarea, e.Diego);
        await e.PasoAsync(tarea, e.Diego);
        Assert.Equal("Aprobaci\u00f3n (C-EMI)", await Columna());
        await e.PasoAsync(tarea, e.Sofia, "Devuelto");
        Assert.Equal("Redacci\u00f3n del documento y QA", await Actual());
        await e.PasoAsync(tarea, e.Diego);
        await e.PasoAsync(tarea, e.Sofia, "Aprobado");
        await e.PasoAsync(tarea, e.Gerente);
        var fin = Prog(await e.Ficha(id), PtObligacion.IL);
        Assert.Equal(PtProgramaEstado.Cumplida, fin.Estado);
        Assert.All(fin.Pasos, p => Assert.True(p.Hecho));
        Assert.Equal("Presentado", await Columna());

        async Task<string> Actual() => Prog(await e.Ficha(id), PtObligacion.IL).Pasos.Single(p => p.Actual).Nombre;
        async Task<string> Columna()
        {
            await using var ctx = _fixture.CreateContext(e.Tenant);
            return await ctx.TaskItems.Where(t => t.Number == tarea).Join(ctx.TaskBoardColumns, t => t.ColumnId, c => (Guid?)c.Id, (_, c) => c.Name).SingleAsync();
        }
    }

    [Fact]
    public async Task F01_NVG01_ProcesoDiarioTardioYPorRevisar()
    {
        var (e, id) = await ActivoAsync("PTF Diario"); // DI a 33 dias de 09/09: dispara el 07/08
        Assert.Empty((await e.ProcesoAsync()).Disparadas);
        e.Hoy = new DateOnly(2026, 7, 26);
        Assert.Equal(["FLW-PT-CBC ENC-25-001"], (await e.ProcesoAsync()).Disparadas); // domingo: igual sale
        e.Hoy = new DateOnly(2026, 8, 7);
        var r = await e.ProcesoAsync();
        Assert.Equal(["FLW-PT-DI ENC-25-001"], r.Disparadas);
        Assert.Null(Prog(await e.Ficha(id), PtObligacion.DI).LeTocaba);
        Assert.Empty((await e.ProcesoAsync()).Disparadas);

        // El servicio estuvo apagado: en recoleccion sale tarde y queda dicho; mas adelante, una persona decide.
        e.Hoy = new DateOnly(2026, 7, 15);
        var tarde = await e.CrearAsync(Nuevo("900123461"));
        var revisar = await e.CrearAsync(Nuevo("900123471"));
        foreach (var x in new[] { tarde, revisar }) { Assert.True((await e.Ger(x, (s, v) => s.ActivarAsync(x, v, new DateOnly(2026, 7, 31)))).Ok); }
        e.Hoy = new DateOnly(2026, 7, 26);
        Assert.Equal(2, (await e.ProcesoAsync()).Disparadas.Count);
        await e.ActivarAsync(revisar, PtEncargoEstado.EnElaboracion);
        e.Hoy = new DateOnly(2026, 8, 12);
        r = await e.ProcesoAsync();
        Assert.Single(r.Disparadas);
        Assert.Single(r.PorRevisar);
        Assert.Equal(new DateOnly(2026, 8, 7), Prog(await e.Ficha(tarde), PtObligacion.DI).LeTocaba);
        Assert.Equal(PtProgramaEstado.PorRevisar, Prog(await e.Ficha(revisar), PtObligacion.DI).Estado);
        Assert.Contains("motivo", (await e.Ger(revisar, (s, v) => s.OmitirProgramacionAsync(revisar, v, PtObligacion.DI, " "))).Mensaje);
        Assert.True((await e.Ger(revisar, (s, v) => s.OmitirProgramacionAsync(revisar, v, PtObligacion.DI, "La DI se trabaja por fuera"))).Ok);
        Assert.Equal(PtProgramaEstado.Omitida, Prog(await e.Ficha(revisar), PtObligacion.DI).Estado);
        r = await e.ProcesoAsync();
        Assert.Empty(r.Disparadas.Concat(r.PorRevisar)); // segunda corrida: nada
        Assert.False((await e.Como(e.Gerente, s => s.DispararProgramacionAsync(Prog(Lee(revisar), PtObligacion.DI).Id))).Ok);

        PtEncargoFichaDto Lee(Guid x) => e.Ficha(x).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task NVG02_DosDisparosALaVezCreanUnaSolaTarea()
    {
        var (e, id) = await ActivoAsync("PTF Doble");
        var di = Prog(await e.Ficha(id), PtObligacion.DI).Id;
        var rs = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() => e.Como(e.Gerente, s => s.DispararProgramacionAsync(di)))));
        Assert.Contains(rs, r => r.Ok && r.Mensaje.Contains("creada"));
        Assert.Single(rs, r => r.Mensaje.Contains("creada"));
        var otra = await e.Como(e.Gerente, s => s.DispararProgramacionAsync(di));
        Assert.True(otra.Ok);
        Assert.StartsWith("Ya fue disparada", otra.Mensaje);

        // El proceso se corto despues de crear la tarea y antes de enlazarla: se enlaza la misma.
        await using var ctx = _fixture.CreateContext(e.Tenant);
        await ctx.PtEncargoProgramaciones.Where(p => p.Id == di).ExecuteUpdateAsync(s => s.SetProperty(p => p.TaskItemId, (Guid?)null).SetProperty(p => p.TaskNumber, (string?)null));
        Assert.True((await e.Como(e.Gerente, s => s.DispararProgramacionAsync(di))).Ok);
        Assert.Equal(1, await ctx.TaskItems.CountAsync(t => t.Title.Contains("Declaraci\u00f3n informativa")));
        Assert.Contains("Solo el gerente", (await e.Como(e.Diego, s => s.DispararProgramacionAsync(di))).Mensaje);
    }

    [Fact]
    public async Task F02_ProgramacionDiasPausaYDisparoManual()
    {
        var (e, id) = await ActivoAsync("PTF F02");
        Assert.True((await e.Ger(id, (s, v) => s.GuardarProgramacionAsync(id, v, PtObligacion.DI, 50, e.Diego.TenantUserId))).Ok);
        var p = Prog(await e.Ficha(id), PtObligacion.DI);
        Assert.Equal(new DateOnly(2026, 7, 21), p.Dispara);
        Assert.Equal("Diego", p.Responsable);
        Assert.False((await e.Doc(id, (s, v) => s.GuardarProgramacionAsync(id, v, PtObligacion.DI, 10, null))).Ok);
        Assert.False((await e.Ger(id, (s, v) => s.GuardarProgramacionAsync(id, v, PtObligacion.DI, 366, null))).Ok);
        Assert.Contains("ya sali", (await e.Ger(id, (s, v) => s.GuardarProgramacionAsync(id, v, PtObligacion.IL, 10, null))).Mensaje);

        Assert.True((await e.Ger(id, (s, v) => s.PausarProgramacionAsync(id, v, PtObligacion.DI, false))).Ok);
        Assert.Contains("pausada", (await e.Como(e.Gerente, s => s.DispararProgramacionAsync(p.Id))).Mensaje);
        e.Hoy = new DateOnly(2026, 7, 25);
        Assert.Empty((await e.ProcesoAsync()).Disparadas);
        Assert.True((await e.Ger(id, (s, v) => s.PausarProgramacionAsync(id, v, PtObligacion.DI, true))).Ok);
        Assert.True((await e.Como(e.Gerente, s => s.DispararProgramacionAsync(p.Id))).Ok);
        var filas = await e.Como(e.Gerente, s => s.ProgramadorAsync());
        Assert.Equal([PtObligacion.CBC], filas.Where(f => f.Programacion.Estado == PtProgramaEstado.Programada).Select(f => f.Programacion.Obligacion)); // la pais por pais dispara el 26/07
    }

    [Fact]
    public async Task S07_S08_RecordatoriosYRutUnaSolaVez()
    {
        var (e, id) = await ActivoAsync("PTF Avisos");
        var avisos = (await e.Ficha(id)).Avisos;
        Assert.Equal([new DateOnly(2026, 9, 2), new DateOnly(2026, 9, 4), new DateOnly(2026, 9, 6), new DateOnly(2026, 9, 8)], avisos.Select(a => a.Fecha));
        Assert.Equal(PtAvisoTipo.RutIfe, avisos[1].Tipo); // tres dias habiles antes del 09/09

        e.Hoy = new DateOnly(2026, 9, 2);
        Assert.Contains("ENC-25-001: recordatorio de 7 d\u00eda(s)", (await e.ProcesoAsync()).Avisos);
        Assert.Empty((await e.ProcesoAsync()).Avisos);
        e.Hoy = new DateOnly(2026, 9, 4);
        Assert.Equal(["ENC-25-001: tarea de RUT e IFE"], (await e.ProcesoAsync()).Avisos);
        Assert.Empty((await e.ProcesoAsync()).Avisos);
        var f = await e.Ficha(id);
        Assert.NotNull(f.Avisos.Single(a => a.Tipo == PtAvisoTipo.RutIfe).Tarea);
        Assert.Equal(PtAvisoEstado.Enviado, f.Avisos[0].Estado);
        Assert.Equal(PtAvisoEstado.Pendiente, f.Avisos[^1].Estado);

        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Single(await ctx.ExternalTaskLinks.Where(l => l.MetadataJson!.Contains($"?id={id}&t=resumen") || l.MetadataJson!.Contains($"?id={id}\\u0026t=resumen")).ToListAsync());
        var rec = await ctx.Notifications.Where(n => n.Title.StartsWith("Recordatorio")).ToListAsync();
        Assert.Equal(2, rec.Count); // gerente y documentador
        Assert.All(rec, n => Assert.Equal($"pt-encargos?id={id}", n.LinkRoute));
    }

    [Fact]
    public async Task IN06_IN07_CambiarLaFechaLimite()
    {
        var (e, id) = await ActivoAsync("PTF Limite");
        var nueva = new DateOnly(2026, 8, 6);
        Assert.Contains("motivo", (await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, nueva, ""))).Mensaje);
        Assert.Contains("igual a la actual", (await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, new DateOnly(2026, 7, 31), "x"))).Mensaje);
        Assert.False((await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, new DateOnly(2026, 9, 10), "x"))).Ok);
        Assert.Empty((await e.Ficha(id)).Limites);
        var r = await e.Ger(id, (s, v) => s.CambiarLimiteAsync(id, v, nueva, "Cierran estados financieros el 31 de julio"));
        Assert.True(r.Ok, r.Mensaje);
        var f = await e.Ficha(id);
        Assert.Equal(nueva, f.LimiteInsumos);
        var h = Assert.Single(f.Limites);
        Assert.Equal((new DateOnly(2026, 7, 31), nueva, "Gerardo"), (h.Anterior!.Value, h.Nueva, h.Por));

        Assert.False((await e.Como(e.Diego, s => s.PuedeCambiarLimiteAsync(id))).Ok);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.StartsWith("Intento de cambiar la fecha l\u00edmite"));

        // La bitacora sigue el orden en que se escribio, aunque la fecha anotada (simulada) quede antes.
        e.Hoy = new DateOnly(2026, 7, 14);
        Assert.False((await e.Como(e.Diego, s => s.PuedeCambiarLimiteAsync(id))).Ok);
        f = await e.Ficha(id);
        Assert.StartsWith("Intento de cambiar la fecha l\u00edmite", f.Bitacora[0].Texto);
        Assert.True(f.Bitacora[0].Fecha < f.Bitacora[1].Fecha);
        Assert.Contains("creado en Borrador", f.Bitacora[^1].Texto);

        e.Hoy = new DateOnly(2026, 8, 7);
        Assert.Contains((await e.ProcesoAsync()).Avisos, a => a.Contains("l\u00edmite de insumos"));
        Assert.DoesNotContain((await e.ProcesoAsync()).Avisos, a => a.Contains("l\u00edmite de insumos"));
    }

    [Fact]
    public async Task NVE02_AprobarOtroPlazoMueveProgramacionesYTareasSinDuplicar()
    {
        var (e, id) = await ActivoAsync("PTF Plazo");
        var antes = await e.Ficha(id);
        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Decreto nuevo de plazos"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.True((await e.Par(e.Laura, (s, v) => s.GuardarCifraAsync(2025, v, "diaInicio", "12"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Decreto simulado"))).Ok);
        await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025));
        var r = await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v));
        Assert.True(r.Ok, r.Mensaje);

        var f = await e.Ficha(id);
        Assert.Equal(new DateOnly(2026, 9, 16), f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Vence);
        Assert.Equal(Prog(antes, PtObligacion.IL).Tarea, Prog(f, PtObligacion.IL).Tarea);
        Assert.Equal(new DateOnly(2026, 8, 14), Prog(f, PtObligacion.DI).Dispara);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.All(await ctx.TaskItems.ToListAsync(), t => Assert.Equal(PtZona.Fin(new DateOnly(2026, 9, 16)), t.DueDate));
        Assert.Single(await ctx.Notifications.Where(n => n.Title.Contains("el vencimiento pasa al 16/09/2026")).ToListAsync());
    }

    [Fact]
    public async Task S25_CopiarAOtroAnoSinContenido()
    {
        var (e, id) = await ActivoAsync("PTF Copia");
        Assert.True((await e.Ger(id, (s, v) => s.GuardarProgramacionAsync(id, v, PtObligacion.DI, 45, null))).Ok);
        Assert.Contains("RN-PT-01", (await e.Como(e.Gerente, s => s.CopiarAsync(id, 2026))).Mensaje); // 2026 en borrador
        Assert.False((await e.Como(e.Diego, s => s.CopiarAsync(id, 2024))).Ok);
        var r = await e.Como(e.Gerente, s => s.CopiarAsync(id, 2024));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("Ya hay un encargo", (await e.Como(e.Gerente, s => s.CopiarAsync(id, 2024))).Mensaje);

        var o = await e.Ficha(id);
        var c = await e.Ficha(r.EncargoId!.Value);
        Assert.Equal("ENC-24-002", c.Codigo); // el consecutivo es uno solo
        Assert.Equal(PtEncargoEstado.Borrador, c.Estado);
        Assert.Equal((0m, 0m), (c.Patrimonio, c.Ingresos));
        Assert.Equal(o.Vinculados.Select(v => (v.Nombre, v.TaxId)), c.Vinculados.Select(v => (v.Nombre, v.TaxId)));
        Assert.Equal(o.Operaciones.Select(x => (x.Tipo, x.Metodo, x.Pli)), c.Operaciones.Select(x => (x.Tipo, x.Metodo, x.Pli)));
        Assert.All(c.Operaciones, x => Assert.Equal(0, x.Monto));
        Assert.Equal(o.Obligaciones.Where(x => x.Aplica).Select(x => x.Obligacion), c.Obligaciones.Where(x => x.Aplica).Select(x => x.Obligacion));
        Assert.Equal(45, Prog(c, PtObligacion.DI).DiasAntes);
        Assert.All(c.Programaciones, p => Assert.Null(p.Tarea));
        Assert.Contains("patrimonio", (await e.Ger(c.Id, (s, v) => s.ActivarAsync(c.Id, v, new DateOnly(2026, 7, 31)))).Mensaje);
    }

    [Fact]
    public async Task Calendario_MuestraVencimientosDisparosYAvisos()
    {
        var (e, id) = await ActivoAsync("PTF Calendario");
        var ev = await e.Como(e.Gerente, s => s.CalendarioAsync(new DateOnly(2026, 8, 1), new DateOnly(2026, 9, 30)));
        Assert.Contains(ev, x => x.Tipo == PtEventoTipo.Vencimiento && x.Fecha == new DateOnly(2026, 9, 9) && x.Texto.StartsWith("Vence DI+IL"));
        Assert.Contains(ev, x => x.Tipo == PtEventoTipo.Disparo && x.Fecha == new DateOnly(2026, 8, 7) && x.EncargoId == id);
        Assert.Contains(ev, x => x.Tipo == PtEventoTipo.Aviso && x.Fecha == new DateOnly(2026, 9, 4));
        var otra = await EscenarioAsync("PTF Calendario B");
        Assert.Empty(await otra.Como(otra.Gerente, s => s.CalendarioAsync(new DateOnly(2026, 8, 1), new DateOnly(2026, 9, 30))));
        Assert.Empty(await otra.Como(otra.Gerente, s => s.ProgramadorAsync()));
        Assert.False((await otra.Como(otra.Gerente, s => s.DispararProgramacionAsync(Prog(Lee(), PtObligacion.DI).Id))).Ok);
        Assert.Empty((await otra.ProcesoAsync()).Disparadas);

        PtEncargoFichaDto Lee() => e.Ficha(id).GetAwaiter().GetResult();
    }

    private static PtProgramacionDto Prog(PtEncargoFichaDto f, PtObligacion o) => f.Programaciones.Single(p => p.Obligacion == o);

    /// <summary>Encargo de digito 1 (vence el 09/09/2026) activado el 15/07/2026 con limite 31/07.</summary>
    private async Task<(Escenario E, Guid Id)> ActivoAsync(string nombre, PtNuevoEncargo? nuevo = null)
    {
        var e = await EscenarioAsync(nombre);
        Assert.True((await e.InstalarAsync(e.Sofia)).Ok);
        var id = await e.CrearAsync(nuevo ?? Nuevo("900123451"));
        var r = await e.Ger(id, (s, v) => s.ActivarAsync(id, v, new DateOnly(2026, 7, 31)));
        Assert.True(r.Ok, r.Mensaje);
        return (e, id);
    }
}
