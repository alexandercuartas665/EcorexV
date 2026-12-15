using Ecorex.Application.Common;
using Ecorex.Application.Mantenimientos;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0225 (modulo de Mantenimientos, ola 1) en matriz dual PostgreSQL / SQL Server:
/// - Estructura: secciones propias y bloques de la biblioteca compartidos entre tipos; un campo nuevo en la biblioteca
///   aparece en todos los tipos; desvincular crea una copia propia y remapea los datos de los equipos de ESE tipo.
/// - Equipos: codigo consecutivo, cliente del Directorio, obligatorios, normalizacion de valores, calculados, tablas,
///   columnas dinamicas de la grilla, concurrencia optimista, duplicar, intervenciones y borrado logico.
/// - Aislamiento: otro tenant no ve tipos, equipos ni clientes ajenos.
/// - Ola 2: programaciones -> actividades del concepto de mantenimientos (tablero + columna del concepto), ventanas
///   atrasadas, idempotencia, una sola vez, fallas, proximo mantenimiento en la grilla y aislamiento.
/// </summary>
public abstract class MantenimientosModuleTestsBase
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 5, 15, 0, 0, TimeSpan.Zero);

    private readonly TenantIsolationDbFixture _fixture;

    protected MantenimientosModuleTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Estructura_BibliotecaCompartidaYDesvincular()
    {
        var t = await SeedTenantAsync("Mtto Estructura");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);

        var motor = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Motores", "motor", "blue", 90,
            [new MttoMarcaDto("WEG", ["W22", "W22", " W21 "])]))).Id!.Value;
        var bomba = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Bombas", "bomba", "green", null, null))).Id!.Value;
        Assert.False((await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Motores", "motor", "blue", null, null))).Ok);

        var placa = (await cfg.CrearBloqueBibliotecaAsync("Placa", MttoBloqueKind.Campos, null)).Id!.Value;
        var potencia = (await cfg.GuardarCampoAsync(Campo(placa, "Potencia (kW)", "Number", grid: true))).Id!.Value;
        Assert.True((await cfg.AsociarBloqueAsync(motor, placa)).Ok);
        Assert.True((await cfg.AsociarBloqueAsync(bomba, placa)).Ok);
        Assert.False((await cfg.AsociarBloqueAsync(bomba, placa)).Ok); // ya asociado

        // Un campo nuevo en la biblioteca aparece en los dos tipos.
        Assert.True((await cfg.GuardarCampoAsync(Campo(placa, "Voltaje", "Number"))).Ok);
        var tipos = await cfg.ListTiposAsync();
        Assert.All(tipos, tp => Assert.Equal(2, tp.Secciones.Single(s => s.Bloque.Id == placa).Bloque.Campos.Count));
        Assert.Equal(new[] { "W22", "W21" }, tipos.Single(x => x.Id == motor).Marcas.Single().Modelos);
        var biblioteca = await cfg.ListBibliotecaAsync();
        Assert.Equal(new[] { "Bombas", "Motores" }, biblioteca.Single().UsadoEn);
        Assert.Equal("potencia_kw", biblioteca.Single().Campos[0].FieldKey);
        Assert.False((await cfg.EliminarBloqueAsync(placa)).Ok); // en uso

        // Equipos de ambos tipos con potencia.
        var eMotor = (await svc.CrearEquipoAsync(Equipo("Motor 1", motor, new() { [potencia] = "7,5" }))).Id!.Value;
        var eBomba = (await svc.CrearEquipoAsync(Equipo("Bomba 1", bomba, new() { [potencia] = "3" }))).Id!.Value;

        // Desvincular en Motores: copia propia + el dato del motor pasa a la copia; la bomba sigue en la biblioteca.
        var seccionMotor = (await cfg.ListTiposAsync()).Single(x => x.Id == motor).Secciones.Single(s => s.Bloque.Id == placa).SeccionId;
        var copia = (await cfg.DesvincularAsync(seccionMotor)).Id!.Value;
        var fMotor = (await svc.GetEquipoAsync(eMotor))!;
        var sMotor = fMotor.Secciones.Single(s => s.Nombre == "Placa");
        Assert.Equal(copia, sMotor.BloqueId);
        Assert.Equal(MttoBloqueAmbito.Propio, sMotor.Ambito);
        Assert.Equal("7.5", sMotor.Valores[sMotor.Campos.Single(c => c.FieldKey == "potencia_kw").Id]);
        var fBomba = (await svc.GetEquipoAsync(eBomba))!;
        Assert.Equal("3", fBomba.Secciones.Single(s => s.BloqueId == placa).Valores[potencia]);
        Assert.Equal(new[] { "Bombas" }, (await cfg.ListBibliotecaAsync()).Single().UsadoEn);

        // Formula: valida la sintaxis y rechaza ciclos.
        Assert.False((await cfg.GuardarCampoAsync(Campo(copia, "Malo", "Calculated", formula: "{a} +"))).Ok);
        var hp = await cfg.GuardarCampoAsync(Campo(copia, "Potencia HP", "Calculated", formula: "ROUND({potencia_kw} * 1.341, 2)"));
        Assert.True(hp.Ok, hp.Error);
        var fCalc = (await svc.GetEquipoAsync(eMotor))!.Secciones.Single(s => s.BloqueId == copia);
        Assert.Equal("10.06", fCalc.Valores[hp.Id!.Value]);

        // No se elimina un tipo con equipos; si no tiene, su seccion propia se va con el.
        Assert.False((await cfg.EliminarTipoAsync(motor)).Ok);
        var vacio = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Vacio", "servidor", "slate", null, null))).Id!.Value;
        var propia = (await cfg.AgregarSeccionAsync(vacio, "Datos", MttoBloqueKind.Campos)).Id!.Value;
        Assert.True((await cfg.EliminarTipoAsync(vacio)).Ok);
        Assert.False(await ctx.MttoBloques.AnyAsync(b => b.Id == propia));
        Assert.True(await ctx.MttoBloques.IgnoreQueryFilters().AnyAsync(b => b.Id == propia && b.IsDeleted));
    }

    [Fact]
    public async Task Equipos_AltaValidacionesTablasGrillaYHistorial()
    {
        var t = await SeedTenantAsync("Mtto Equipos");
        var cliente = await SeedTerceroAsync(t, "Agrometalicas S.A.S.", "900123456");
        var tecnico = await SeedUserAsync(t, "tecnico");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);

        var tipo = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Compresores", "compresor", "amber", 60, null))).Id!.Value;
        var datos = (await cfg.AgregarSeccionAsync(tipo, "Datos", MttoBloqueKind.Campos)).Id!.Value;
        var presion = (await cfg.GuardarCampoAsync(Campo(datos, "Presion", "Number", required: true, grid: true))).Id!.Value;
        var aceite = (await cfg.GuardarCampoAsync(Campo(datos, "Aceite", "Select", options: ["Mineral", "Sintetico"]))).Id!.Value;
        var revision = (await cfg.GuardarCampoAsync(Campo(datos, "Ultima revision", "Date"))).Id!.Value;
        var tabla = (await cfg.AgregarSeccionAsync(tipo, "Componentes", MttoBloqueKind.Tabla)).Id!.Value;
        await cfg.GuardarCampoAsync(Campo(tabla, "Componente", "Text"));
        await cfg.GuardarCampoAsync(Campo(tabla, "Cantidad", "Number"));
        var grilla = await cfg.GetBloqueGrillaAsync();
        var contrato = (await cfg.GuardarCampoAsync(Campo(grilla.Id, "Contrato", "Select", options: ["Integral", "Preventivo"]))).Id!.Value;

        // Validaciones: obligatorio, lista y cliente de otro tenant.
        Assert.False((await svc.CrearEquipoAsync(Equipo("Sin presion", tipo, new()))).Ok);
        Assert.False((await svc.CrearEquipoAsync(Equipo("Aceite malo", tipo, new() { [presion] = "8", [aceite] = "Agua" }))).Ok);
        var otro = await SeedTenantAsync("Mtto Equipos Otro");
        var clienteAjeno = await SeedTerceroAsync(otro, "Ajeno", "1");
        Assert.False((await svc.CrearEquipoAsync(Equipo("Ajeno", tipo, new() { [presion] = "8" }, clienteAjeno))).Ok);

        var filas = new Dictionary<Guid, IReadOnlyList<IReadOnlyDictionary<string, string?>>>
        {
            [tabla] = [new Dictionary<string, string?> { ["componente"] = "Filtro de aire", ["cantidad"] = "2" }, new Dictionary<string, string?>()]
        };
        var creado = await svc.CrearEquipoAsync(new CrearEquipoRequest(
            Datos("Compresor GA30", tipo, cliente, tecnico.TenantUserId, new DateOnly(2025, 3, 10)),
            new Dictionary<Guid, string?> { [presion] = "8,5", [aceite] = "sintetico", [revision] = "2026-11-30", [contrato] = "Integral" },
            filas));
        Assert.True(creado.Ok, creado.Error);
        Assert.Equal("EQ-0001", creado.Codigo);
        var segundo = await svc.CrearEquipoAsync(Equipo("Compresor 2", tipo, new() { [presion] = "7" }));
        Assert.Equal("EQ-0002", segundo.Codigo);

        var ficha = (await svc.GetEquipoAsync(creado.Id!.Value))!;
        Assert.Equal("Agrometalicas S.A.S.", ficha.Equipo.Cliente);
        Assert.False(ficha.Equipo.Propio);
        Assert.Equal("tecnico", ficha.Equipo.Responsable);
        var sDatos = ficha.Secciones.Single(s => s.BloqueId == datos);
        Assert.Equal("8.5", sDatos.Valores[presion]);
        Assert.Equal("Sintetico", sDatos.Valores[aceite]);
        var sTabla = ficha.Secciones.Single(s => s.BloqueId == tabla);
        Assert.Single(sTabla.Filas); // la fila vacia no se guarda
        Assert.Equal("2", sTabla.Filas[0].Celdas["cantidad"]);
        Assert.Equal("Integral", ficha.Secciones.Single(s => s.Ambito == MttoBloqueAmbito.Grilla).Valores[contrato]);
        Assert.Single(ficha.Intervenciones); // la instalacion queda en el historial
        Assert.Equal(MttoIntervencionTipo.Instalacion, ficha.Intervenciones[0].Tipo);

        // Grilla: columnas dinamicas = campo marcado + campo de la grilla; el equipo propio muestra la empresa.
        var cols = await svc.GridCamposAsync();
        Assert.Equal(new[] { contrato, presion }, cols.Select(c => c.CampoId).ToArray());
        var rows = await svc.ListEquiposAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal("8.5", rows[0].Valores[presion]);
        Assert.False(rows[0].Valores.ContainsKey(aceite));
        Assert.True(rows[1].Propio);
        Assert.Equal("Mtto Equipos", rows[1].Cliente);

        // Edicion con concurrencia optimista.
        var v1 = ficha.Version;
        var upd = await svc.ActualizarEquipoAsync(new ActualizarEquipoRequest(ficha.Equipo.Id, v1,
            Datos("Compresor GA30 editado", tipo, cliente, null, null), new Dictionary<Guid, string?> { [presion] = "9", [aceite] = "" }));
        Assert.True(upd.Ok, upd.Error);
        var stale = await svc.ActualizarEquipoAsync(new ActualizarEquipoRequest(ficha.Equipo.Id, v1,
            Datos("Otro nombre", tipo, cliente, null, null), null));
        Assert.False(stale.Ok);
        var ficha2 = (await svc.GetEquipoAsync(ficha.Equipo.Id))!;
        Assert.Equal("Compresor GA30 editado", ficha2.Equipo.Nombre);
        Assert.Null(ficha2.Secciones.Single(s => s.BloqueId == datos).Valores[aceite]);
        Assert.True(ficha2.Version > v1);

        // Filas: reemplazo completo.
        Assert.True((await svc.GuardarFilasAsync(ficha.Equipo.Id, tabla,
            [new Dictionary<string, string?> { ["componente"] = "Separador" }, new Dictionary<string, string?> { ["componente"] = "Valvula", ["cantidad"] = "1" }])).Ok);
        Assert.False((await svc.GuardarFilasAsync(ficha.Equipo.Id, tabla, [new Dictionary<string, string?> { ["cantidad"] = "x" }])).Ok);
        Assert.Equal(2, (await svc.GetEquipoAsync(ficha.Equipo.Id))!.Secciones.Single(s => s.BloqueId == tabla).Filas.Count);

        // Intervencion correctiva que deja el equipo en mantenimiento.
        var falla = await svc.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(ficha.Equipo.Id, new DateOnly(2026, 12, 4),
            MttoIntervencionTipo.Correctivo, "Cambio de valvula", "Fuga", tecnico.TenantUserId, 350000m, 2.5m, "T00812", MttoEquipoEstado.EnMantenimiento));
        Assert.True(falla.Ok, falla.Error);
        Assert.False((await svc.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(ficha.Equipo.Id, new DateOnly(2027, 1, 1),
            MttoIntervencionTipo.Preventivo, "Futuro", null, null, null, null, null, null))).Ok);
        var row = (await svc.ListEquiposAsync()).Single(r => r.Id == ficha.Equipo.Id);
        Assert.Equal(MttoEquipoEstado.EnMantenimiento, row.Estado);
        Assert.Equal(2, row.Intervenciones);
        Assert.Equal(350000m, row.CostoTotal);
        Assert.Equal(new DateOnly(2026, 12, 4), row.UltimaIntervencion);

        // Duplicar (sin serial) y borrado logico (el codigo no se reutiliza).
        var dup = await svc.DuplicarAsync(ficha.Equipo.Id);
        Assert.Equal("EQ-0003", dup.Codigo);
        Assert.Equal(2, (await svc.GetEquipoAsync(dup.Id!.Value))!.Secciones.Single(s => s.BloqueId == tabla).Filas.Count);
        Assert.True((await svc.EliminarEquipoAsync(dup.Id!.Value)).Ok);
        Assert.Equal(2, (await svc.ListEquiposAsync()).Count);
        Assert.Equal("EQ-0004", (await svc.CrearEquipoAsync(Equipo("Nuevo", tipo, new() { [presion] = "1" }))).Codigo);
        Assert.True((await svc.MarcarColorAsync(ficha.Equipo.Id, "red")).Ok);
        Assert.False((await svc.MarcarColorAsync(ficha.Equipo.Id, "fucsia")).Ok);

        // Animacion propia del equipo: pisa la del tipo y se puede devolver a la del tipo.
        var delTipo = (await svc.ListEquiposAsync()).Single(r => r.Id == ficha.Equipo.Id);
        Assert.False(delTipo.IlustracionPropia);
        Assert.True((await svc.CambiarIlustracionAsync(ficha.Equipo.Id, "molino", "green")).Ok);
        Assert.False((await svc.CambiarIlustracionAsync(ficha.Equipo.Id, "cohete", "green")).Ok);
        Assert.False((await svc.CambiarIlustracionAsync(ficha.Equipo.Id, "laser", "fucsia")).Ok);
        var propia = (await svc.GetEquipoAsync(ficha.Equipo.Id))!.Equipo;
        Assert.Equal(("molino", "green", true), (propia.Ilustracion, propia.Tono, propia.IlustracionPropia));
        Assert.True((await svc.CambiarIlustracionAsync(ficha.Equipo.Id, null, null)).Ok);
        var vuelta = (await svc.ListEquiposAsync()).Single(r => r.Id == ficha.Equipo.Id);
        Assert.Equal((delTipo.Ilustracion, delTipo.Tono, false), (vuelta.Ilustracion, vuelta.Tono, vuelta.IlustracionPropia));

        // Clientes: busqueda por nombre o NIT dentro del tenant.
        Assert.Single(await svc.BuscarClientesAsync("9001234"));
        Assert.Empty(await svc.BuscarClientesAsync("Ajeno"));
    }

    [Fact]
    public async Task Aislamiento_OtroTenantNoVeNada()
    {
        var a = await SeedTenantAsync("Mtto TA");
        var b = await SeedTenantAsync("Mtto TB");
        Guid equipoA;
        await using (var ctxA = _fixture.CreateContext(a))
        {
            var cfg = Cfg(ctxA, a);
            Assert.True((await cfg.CrearPlantillaInicialAsync()).Ok);
            Assert.False((await cfg.CrearPlantillaInicialAsync()).Ok); // idempotente
            var tipos = await cfg.ListTiposAsync();
            Assert.Equal(13, tipos.Count);
            Assert.Single(await cfg.ListBibliotecaAsync(), x => x.Nombre == "Placa el\u00e9ctrica");
            Assert.Equal(4, (await cfg.ListBibliotecaAsync()).Count);
            Assert.Contains(tipos, x => x.Secciones.Any(s => s.Bloque.Ambito == MttoBloqueAmbito.Biblioteca));
            var aire = tipos.Single(x => x.Ilustracion == "aire");
            var capacidad = aire.Secciones.SelectMany(s => s.Bloque.Campos).Single(c => c.FieldKey == "capacidad");
            equipoA = (await Svc(ctxA, a).CrearEquipoAsync(Equipo("Aire sala", aire.Id, new() { [capacidad.Id] = "24000" }))).Id!.Value;
        }

        await using var ctxB = _fixture.CreateContext(b);
        Assert.Empty(await Cfg(ctxB, b).ListTiposAsync());
        Assert.Empty(await Cfg(ctxB, b).ListBibliotecaAsync());
        var svcB = Svc(ctxB, b);
        Assert.Empty(await svcB.ListEquiposAsync());
        Assert.Null(await svcB.GetEquipoAsync(equipoA));
        Assert.False((await svcB.EliminarEquipoAsync(equipoA)).Ok);
        Assert.False((await svcB.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(equipoA, new DateOnly(2026, 12, 1),
            MttoIntervencionTipo.Inspeccion, "x", null, null, null, null, null, null))).Ok);
        Assert.Empty(await ctxB.MttoEquipoValores.ToListAsync());
    }

    [Fact]
    public async Task Programacion_CreaActividadesDelConceptoEnSuTablero()
    {
        // Ahora = 2026-12-05 15:00 UTC -> hoy en Bogota = 2026-12-05.
        var t = await SeedTenantAsync("Mtto Programacion");
        var cliente = await SeedTerceroAsync(t, "Ingenio Central", "800111222");
        var tecnico = await SeedUserAsync(t, "tecnico");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);
        var prog = Prog(ctx, t);

        var tipo = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Bombas", "bomba", "green", 30, null))).Id!.Value;
        var eq = await svc.CrearEquipoAsync(new CrearEquipoRequest(Datos("Bomba 1", tipo, cliente, tecnico.TenantUserId), null, null));
        var eq2 = await svc.CrearEquipoAsync(Equipo("Bomba 2", tipo, new()));
        var equipo = eq.Id!.Value;

        // Validaciones de la programacion.
        Assert.False((await prog.GuardarAsync(Req([], "x", 1))).Ok);
        Assert.False((await prog.GuardarAsync(Req([equipo], " ", 1))).Ok);
        Assert.False((await prog.GuardarAsync(Req([equipo], "x", 0))).Ok);
        Assert.False((await prog.GuardarAsync(Req([equipo], "x", 1) with { Modo = MttoAsignacionModo.TecnicoFijo })).Ok);

        // Varias a la vez: una por equipo.
        var mensual = await prog.GuardarAsync(Req([equipo, eq2.Id!.Value], "Preventivo mensual", 1, new DateOnly(2026, 12, 8), anticipa: 3));
        Assert.True(mensual.Ok, mensual.Error);
        Assert.Equal("2", mensual.Codigo);
        var progs = await prog.ListAsync(equipo);
        var pMensual = Assert.Single(progs);
        Assert.Equal(new DateOnly(2026, 12, 5), pMensual.DisparoFecha);
        Assert.Equal("Ingenio Central", pMensual.Cliente);

        // Sin concepto configurado no se crea nada y queda el error en la programacion.
        Assert.Equal(0, await prog.GenerarVencidasAsync());
        Assert.NotNull((await prog.ListAsync(equipo)).Single().UltimoError);
        Assert.Empty(await ctx.TaskItems.ToListAsync());

        // Concepto de mantenimientos -> su tablero.
        var (board, columna, sub) = await SeedConceptoAsync(t);
        Assert.False((await prog.GuardarAjustesAsync(Guid.CreateVersion7())).Ok);
        Assert.True((await prog.GuardarAjustesAsync(sub)).Ok);
        var ajustes = await prog.AjustesAsync();
        Assert.Equal("Mantenimientos", ajustes.Concepto!.Tablero);
        Assert.Equal("Por programar", ajustes.Concepto.Columna);

        // Recurrente semanal atrasada (desde el 1 de noviembre): UNA actividad, la de la ultima ventana vencida.
        Assert.True((await prog.GuardarAsync(Req([equipo], "Inspeccion semanal", 1, new DateOnly(2026, 11, 1), MttoRecurrenciaUnidad.Semanas,
            anticipa: 0, modo: MttoAsignacionModo.ResponsableEquipo))).Ok);
        // Una sola vez, hoy.
        Assert.True((await prog.GuardarAsync(Req([equipo], "Calibracion anual", null, new DateOnly(2026, 12, 5), anticipa: 0))).Ok);

        Assert.Equal(4, await prog.GenerarVencidasAsync()); // 2 mensuales + semanal + una vez
        Assert.Equal(0, await prog.GenerarVencidasAsync()); // ya avanzaron

        var tareas = await ctx.TaskItems.AsNoTracking().OrderBy(x => x.Number).ToListAsync();
        Assert.Equal(4, tareas.Count);
        Assert.All(tareas, x => Assert.Equal(board, x.BoardId));
        Assert.All(tareas, x => Assert.Equal(columna, x.ColumnId));
        Assert.All(tareas, x => Assert.Equal(sub, x.SubcategoriaId));

        var lista = (await prog.ListAsync(equipo)).ToDictionary(x => x.Nombre);
        Assert.Equal(new DateOnly(2027, 1, 8), lista["Preventivo mensual"].ProximaFecha);
        Assert.Equal(new DateOnly(2026, 12, 6), lista["Inspeccion semanal"].ProximaFecha);
        Assert.False(lista["Calibracion anual"].Activa);
        Assert.Equal(1, lista["Inspeccion semanal"].Generadas);
        Assert.Null(lista["Preventivo mensual"].UltimoError);

        var acts = await prog.ActividadesAsync(equipo);
        Assert.Equal(3, acts.Count);
        var semanalAct = acts.Single(a => a.Programacion == "Inspeccion semanal");
        Assert.Equal(new DateOnly(2026, 11, 29), semanalAct.Fecha);
        Assert.Equal("Por programar", semanalAct.Columna);
        Assert.Equal("tecnico", semanalAct.Asignado); // responsable del equipo
        var tSemanal = tareas.Single(x => x.Id == semanalAct.TaskItemId);
        Assert.Equal(cliente, tSemanal.TerceroId);
        Assert.Contains("EQ-0001", tSemanal.Title);
        Assert.Contains("/mantenimientos?equipo=" + equipo, tSemanal.Description);
        Assert.Null(tareas.Single(x => x.Id == acts.Single(a => a.Programacion == "Preventivo mensual").TaskItemId).AssigneeTenantUserId);

        // Idempotencia: si la programacion vuelve a una ventana ya generada, no se duplica la tarea.
        var pm = await ctx.MttoProgramaciones.SingleAsync(x => x.Id == lista["Preventivo mensual"].Id);
        pm.ProximaFecha = new DateOnly(2026, 12, 8);
        pm.DisparoFecha = new DateOnly(2026, 12, 5);
        await ctx.SaveChangesAsync();
        Assert.Equal(1, await prog.GenerarVencidasAsync());
        Assert.Equal(4, await ctx.TaskItems.CountAsync());
        Assert.Equal(new DateOnly(2027, 1, 8), (await ctx.MttoProgramaciones.AsNoTracking().SingleAsync(x => x.Id == pm.Id)).ProximaFecha);

        // Lanzar ahora: crea la de la proxima fecha y avanza.
        var ahora = await prog.GenerarAhoraAsync(lista["Preventivo mensual"].Id);
        Assert.True(ahora.Ok, ahora.Error);
        Assert.NotNull(ahora.Codigo);
        Assert.Equal(new DateOnly(2027, 2, 8), (await prog.ListAsync(equipo)).Single(x => x.Nombre == "Preventivo mensual").ProximaFecha);

        // Falla reportada: misma ruta, prioridad alta.
        var falla = await prog.CrearActividadAsync(new CrearActividadMttoRequest(equipo, MttoIntervencionTipo.Correctivo, MttoActividadOrigen.Falla,
            "Fuga en el sello", "Gotea por el eje", new DateOnly(2026, 12, 5), null));
        Assert.True(falla.Ok, falla.Error);
        var tFalla = await ctx.TaskItems.AsNoTracking().SingleAsync(x => x.Number == falla.Codigo);
        Assert.Equal(TaskPriority.High, tFalla.Priority);
        Assert.Equal(board, tFalla.BoardId);

        // La grilla muestra el proximo mantenimiento (la menor fecha de las activas).
        var fila = (await svc.ListEquiposAsync()).Single(x => x.Id == equipo);
        Assert.Equal(new DateOnly(2026, 12, 6), fila.ProximoMantenimiento);

        // Pausar / eliminar.
        Assert.True((await prog.CambiarActivaAsync(lista["Inspeccion semanal"].Id, false)).Ok);
        Assert.True((await prog.EliminarAsync(lista["Calibracion anual"].Id)).Ok);
        Assert.Equal(2, (await prog.ListAsync(equipo)).Count);

        // Aislamiento: otro tenant no ve ni dispara programaciones ajenas; el barrido devuelve solo ids de tenant.
        var otro = await SeedTenantAsync("Mtto Programacion Otro");
        await using var ctxB = _fixture.CreateContext(otro);
        var progB = Prog(ctxB, otro);
        Assert.Empty(await progB.ListAsync(null));
        Assert.Empty(await progB.ActividadesAsync(equipo));
        Assert.False((await progB.GenerarAhoraAsync(lista["Preventivo mensual"].Id)).Ok);
        Assert.Null((await progB.AjustesAsync()).Concepto);
        Assert.Equal(0, await progB.GenerarVencidasAsync());
        await using var ctxPlat = _fixture.CreateContext(tenantId: null);
        var tenants = await new MttoProgramacionDispatcher(ctxPlat).TenantsConVencidasAsync(new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero));
        Assert.Contains(t, tenants);
        Assert.DoesNotContain(otro, tenants);
    }

    [Fact]
    public async Task Cierre_ClienteSolicitanteYReparacionVuelveAHojaDeVida()
    {
        var t = await SeedTenantAsync("Mtto Cierre");
        var cliente = await SeedTerceroAsync(t, "Metalmecanica Andina", "900555111");
        var tecnico = await SeedUserAsync(t, "tecnico");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);
        var prog = Prog(ctx, t);
        (await ctx.Terceros.SingleAsync(x => x.Id == cliente)).Email = "compras@andina.test";
        await ctx.SaveChangesAsync();

        var tipo = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Tornos", "torno", "blue", 30, null))).Id!.Value;
        var torno = (await svc.CrearEquipoAsync(new CrearEquipoRequest(Datos("Torno 1", tipo, cliente), null, null))).Id!.Value;
        var ascensor = (await svc.CrearEquipoAsync(Equipo("Ascensor", tipo, new()))).Id!.Value;
        var (_, _, sub) = await SeedConceptoAsync(t);
        Assert.True((await prog.GuardarAjustesAsync(sub)).Ok);

        // Falla con su intervencion ligada por numero de tarea (como lo hace la hoja de vida).
        var hoy = new DateOnly(2026, 12, 5);
        var falla = await prog.CrearActividadAsync(new CrearActividadMttoRequest(torno, MttoIntervencionTipo.Correctivo, MttoActividadOrigen.Falla,
            "No arranca", "Ruido en el husillo", hoy, null));
        Assert.True(falla.Ok, falla.Error);
        Assert.True((await svc.RegistrarIntervencionAsync(new RegistrarIntervencionRequest(torno, hoy, MttoIntervencionTipo.Correctivo,
            "No arranca", "Ruido en el husillo", null, null, null, falla.Codigo, MttoEquipoEstado.EnObservacion))).Ok);
        // Preventivo sin intervencion previa: nace con el cierre.
        var prev = await prog.CrearActividadAsync(new CrearActividadMttoRequest(ascensor, MttoIntervencionTipo.Preventivo, MttoActividadOrigen.Manual,
            "Revision trimestral", null, hoy, null));
        Assert.True(prev.Ok, prev.Error);

        // G1: el cliente del equipo es el solicitante de la tarea ({tareas.cliente}, Resumen de la tarea).
        var tFalla = await ctx.TaskItems.SingleAsync(x => x.Number == falla.Codigo);
        Assert.Equal("Metalmecanica Andina", tFalla.RequesterName);
        Assert.Equal("compras@andina.test", tFalla.RequesterEmail);
        Assert.Equal("900555111", tFalla.RequesterDocument);
        var tPrev = await ctx.TaskItems.SingleAsync(x => x.Number == prev.Codigo);
        Assert.Null(tPrev.RequesterName); // equipo propio: sin solicitante externo

        // Formularios ENVIADOS de la tarea: gana el mas reciente por codigo.
        var form = new FormDefinition { TenantId = t, Code = "MTTO-INF", Title = "Informe", Status = FormStatus.Active };
        ctx.FormDefinitions.Add(form);
        ctx.FormResponses.AddRange(
            Envio(t, form.Id, falla.Codigo!, Ahora.AddHours(-3), ("mt_trabajo", "Limpieza"), ("mt_horas", "1")),
            Envio(t, form.Id, falla.Codigo!, Ahora.AddHours(-1), ("mt_trabajo", "Cambio de rodamientos"), ("mt_horas", "5"),
                ("mt_costo", "1210000"), ("mt_estado_final", "operativo"), ("mt_tecnico", tecnico.TenantUserId.ToString())),
            Envio(t, form.Id, prev.Codigo!, Ahora.AddHours(-1), ("mt_estado_final", "operativo"), ("mt_ent_resultado", "dado_de_baja")));
        await ctx.SaveChangesAsync();

        // Mientras la tarea no termine, nada pasa a la hoja de vida.
        Assert.Equal(0, await prog.SincronizarCierresAsync());
        tFalla.Status = TaskItemStatus.Done;
        tPrev.Status = TaskItemStatus.Closed;
        await ctx.SaveChangesAsync();
        await using (var ctxPlat = _fixture.CreateContext(tenantId: null))
        {
            Assert.Contains(t, await new MttoProgramacionDispatcher(ctxPlat).TenantsConCierresPendientesAsync());
        }

        Assert.Equal(2, await prog.SincronizarCierresAsync());
        Assert.Equal(0, await prog.SincronizarCierresAsync()); // una sola vez por actividad

        var ivTorno = await ctx.MttoIntervenciones.AsNoTracking().SingleAsync(x => x.EquipoId == torno);
        Assert.Equal(5m, ivTorno.Horas);
        Assert.Equal(1210000m, ivTorno.Costo);
        Assert.Equal(tecnico.TenantUserId, ivTorno.TecnicoTenantUserId);
        Assert.Equal("tecnico", ivTorno.TecnicoNombre);
        Assert.Contains("Ruido en el husillo", ivTorno.Descripcion);
        Assert.Contains("Trabajo realizado: Cambio de rodamientos", ivTorno.Descripcion);
        Assert.DoesNotContain("Limpieza", ivTorno.Descripcion);
        Assert.Equal(MttoEquipoEstado.Operativo, (await ctx.MttoEquipos.AsNoTracking().SingleAsync(x => x.Id == torno)).Estado);

        var ivAsc = await ctx.MttoIntervenciones.AsNoTracking().SingleAsync(x => x.EquipoId == ascensor);
        Assert.Equal(prev.Codigo, ivAsc.TaskNumber);
        Assert.Equal(MttoIntervencionTipo.Preventivo, ivAsc.Tipo);
        Assert.Equal(MttoEquipoEstado.FueraDeServicio, (await ctx.MttoEquipos.AsNoTracking().SingleAsync(x => x.Id == ascensor)).Estado);

        Assert.True(Assert.Single(await prog.ActividadesAsync(torno)).CierreAplicado);
        Assert.True(Assert.Single(await prog.ActividadesAsync(ascensor)).CierreAplicado);
        await using (var ctxPlat = _fixture.CreateContext(tenantId: null))
        {
            Assert.DoesNotContain(t, await new MttoProgramacionDispatcher(ctxPlat).TenantsConCierresPendientesAsync());
        }

        // Otro tenant no sincroniza nada ajeno.
        var otro = await SeedTenantAsync("Mtto Cierre Otro");
        await using var ctxB = _fixture.CreateContext(otro);
        Assert.Equal(0, await Prog(ctxB, otro).SincronizarCierresAsync(torno));
    }

    [Fact]
    public async Task Custodia_RecibirRecogerYEntregarConActas()
    {
        var t = await SeedTenantAsync("Mtto Custodia");
        var cliente = await SeedTerceroAsync(t, "Textiles del Valle", "900777888");
        await using var ctx = _fixture.CreateContext(t);
        var cfg = Cfg(ctx, t);
        var svc = Svc(ctx, t);
        var prog = Prog(ctx, t);
        var tipo = (await cfg.GuardarTipoAsync(new GuardarTipoRequest(null, "Prensas", "prensa", "blue", 30, null))).Id!.Value;
        var prensa = (await svc.CrearEquipoAsync(new CrearEquipoRequest(Datos("Prensa 1", tipo, cliente), null, null))).Id!.Value;
        var compresor = (await svc.CrearEquipoAsync(Equipo("Compresor", tipo, new()))).Id!.Value;
        var banda = (await svc.CrearEquipoAsync(Equipo("Banda", tipo, new()))).Id!.Value;
        var corrige = MttoIntervencionTipo.Correctivo;

        // Sin concepto de mantenimientos no se recibe: no queda movimiento ni cambia la custodia.
        Assert.False((await prog.RecibirAsync(new RecibirEquipoRequest(prensa, corrige, "No prende", null))).Ok);
        Assert.Equal(MttoCustodia.EnSitio, (await prog.CustodiaAsync(prensa))!.Custodia);
        Assert.Empty(await ctx.MttoMovimientos.ToListAsync());
        var (_, _, sub) = await SeedConceptoAsync(t);
        Assert.True((await prog.GuardarAjustesAsync(sub)).Ok);
        Assert.False((await prog.RecibirAsync(new RecibirEquipoRequest(prensa, corrige, "  ", null))).Ok);

        // Recibir: actividad de reparacion al concepto (con el cliente como solicitante), intervencion ligada y En taller.
        var rec = await prog.RecibirAsync(new RecibirEquipoRequest(prensa, corrige, "No prende", "Llega en el camion del cliente"));
        Assert.True(rec.Ok, rec.Error);
        var cust = (await prog.CustodiaAsync(prensa))!;
        Assert.Equal(MttoCustodia.EnTaller, cust.Custodia);
        Assert.NotNull(cust.Desde);
        Assert.Equal(rec.Codigo, cust.ReferenciaActa);
        Assert.Null(cust.FormRecepcionId); // aun no existen los formularios de actas
        Assert.False(cust.RecogidaConfigurada);
        var mRec = Assert.Single(cust.Movimientos);
        Assert.Equal(MttoMovimientoTipo.Recepcion, mRec.Tipo);
        Assert.Equal(MttoCustodia.EnSitio, mRec.Desde);
        Assert.Equal(rec.Codigo, mRec.TaskNumber);
        Assert.NotNull(mRec.TaskItemId);
        Assert.Null(mRec.FormResponseId);
        var tRep = await ctx.TaskItems.SingleAsync(x => x.Number == rec.Codigo);
        Assert.Equal(sub, tRep.SubcategoriaId);
        Assert.Equal("Textiles del Valle", tRep.RequesterName);
        Assert.Equal(MttoActividadOrigen.Recepcion, Assert.Single(await ctx.MttoActividades.Where(a => a.EquipoId == prensa).ToListAsync()).Origen);
        Assert.Contains("Recibido en el taller", (await ctx.MttoIntervenciones.SingleAsync(i => i.TaskNumber == rec.Codigo)).Descripcion);
        Assert.False((await prog.RecibirAsync(new RecibirEquipoRequest(prensa, corrige, "Otra vez", null))).Ok);
        Assert.False((await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(prensa, new DateOnly(2026, 12, 9), corrige, "x", null, null))).Ok);

        // Acta de recepcion: solo un envio del formulario MTTO-REC; quien entrega y la observacion salen por codigo.
        var fRec = new FormDefinition { TenantId = t, Code = MttoCampos.Actas.FormRecepcion, Title = "Acta de recepcion", Status = FormStatus.Active };
        var fEnt = new FormDefinition { TenantId = t, Code = MttoCampos.Actas.FormEntrega, Title = "Acta de entrega", Status = FormStatus.Active };
        var fOtro = new FormDefinition { TenantId = t, Code = "OTRO", Title = "Otro", Status = FormStatus.Active };
        ctx.FormDefinitions.AddRange(fRec, fEnt, fOtro);
        var actaRec = Envio(t, fRec.Id, rec.Codigo!, Ahora, (MttoCampos.Actas.QuienEntrega, "Carlos Perez"),
            (MttoCampos.Actas.EstadoFisico, "con_golpes"), (MttoCampos.Actas.Accesorios, "Cable de poder"));
        var borrador = Envio(t, fRec.Id, rec.Codigo!, Ahora, (MttoCampos.Actas.QuienEntrega, "Nadie"));
        borrador.Status = FormResponseStatus.Draft;
        var deOtro = Envio(t, fOtro.Id, rec.Codigo!, Ahora);
        ctx.FormResponses.AddRange(actaRec, borrador, deOtro);
        await ctx.SaveChangesAsync();
        Assert.False((await prog.RegistrarActaAsync(mRec.Id, borrador.Id)).Ok);
        Assert.False((await prog.RegistrarActaAsync(mRec.Id, deOtro.Id)).Ok);
        Assert.True((await prog.RegistrarActaAsync(mRec.Id, actaRec.Id)).Ok);
        cust = (await prog.CustodiaAsync(prensa))!;
        Assert.Equal(fRec.Id, cust.FormRecepcionId);
        Assert.Equal(fEnt.Id, cust.FormEntregaId);
        mRec = Assert.Single(cust.Movimientos);
        Assert.Equal(actaRec.Id, mRec.FormResponseId);
        Assert.Equal("Carlos Perez", mRec.Persona);
        Assert.Contains("Estado: Con golpes", mRec.Observacion);
        Assert.Contains("Accesorios: Cable de poder", mRec.Observacion);

        // Cierre de la reparacion sin acta de entrega: queda Listo para entregar.
        tRep.Status = TaskItemStatus.Done;
        await ctx.SaveChangesAsync();
        Assert.Equal(1, await prog.SincronizarCierresAsync());
        cust = (await prog.CustodiaAsync(prensa))!;
        Assert.Equal(MttoCustodia.ListoParaEntregar, cust.Custodia);
        Assert.Contains(cust.Movimientos, m => m.Tipo == MttoMovimientoTipo.ListoParaEntregar && m.TaskNumber == rec.Codigo);

        // Entregar: solo con el acta MTTO-ENT enviada; vuelve a En sitio con quien recibe y el comprobante.
        var actaEnt = Envio(t, fEnt.Id, rec.Codigo!, Ahora, (MttoCampos.Actas.QuienRecibe, "Laura Gomez"),
            (MttoCampos.Actas.ObservacionEntrega, "Probada en sitio"), ("mt_ent_resultado", "reparado"));
        ctx.FormResponses.Add(actaEnt);
        await ctx.SaveChangesAsync();
        Assert.False((await prog.EntregarAsync(prensa, actaRec.Id)).Ok);
        Assert.True((await prog.EntregarAsync(prensa, actaEnt.Id)).Ok);
        cust = (await prog.CustodiaAsync(prensa))!;
        Assert.Equal(MttoCustodia.EnSitio, cust.Custodia);
        var mEnt = cust.Movimientos.Single(m => m.Tipo == MttoMovimientoTipo.Entrega);
        Assert.Equal(MttoCustodia.ListoParaEntregar, mEnt.Desde);
        Assert.Equal("Laura Gomez", mEnt.Persona);
        Assert.Equal("Probada en sitio", mEnt.Observacion);
        Assert.Equal(actaEnt.Id, mEnt.FormResponseId);
        Assert.Equal(3, cust.Movimientos.Count);
        Assert.False((await prog.EntregarAsync(prensa, actaEnt.Id)).Ok); // ya no esta en el taller

        // Recogida: requiere su propio concepto.
        var hasta = new DateOnly(2026, 12, 9);
        Assert.False((await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(compresor, hasta, corrige, "Ruido fuerte", null, null))).Ok);
        var (_, _, subR) = await SeedConceptoAsync(t, "CAT-8", "Recoger equipo");
        Assert.False((await prog.GuardarRecogidaAsync(Guid.CreateVersion7())).Ok);
        Assert.True((await prog.GuardarRecogidaAsync(subR)).Ok);
        var ajustes = await prog.AjustesAsync();
        Assert.Equal("Recoger equipo", ajustes.Recogida!.Nombre);
        Assert.Equal(sub, ajustes.Concepto!.Id);
        Assert.False((await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(compresor, hasta, corrige, " ", null, null))).Ok);
        Assert.False((await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(compresor, hasta, corrige, "Ruido", null, Guid.CreateVersion7()))).Ok);

        var rg = await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(compresor, hasta, corrige, "Ruido fuerte", "Sede norte", null));
        Assert.True(rg.Ok, rg.Error);
        var tRg = await ctx.TaskItems.SingleAsync(x => x.Number == rg.Codigo);
        Assert.Equal(subR, tRg.SubcategoriaId);
        Assert.StartsWith("Recoger equipo", tRg.Title);
        cust = (await prog.CustodiaAsync(compresor))!;
        Assert.Equal(MttoCustodia.PorRecoger, cust.Custodia);
        Assert.Equal(rg.Codigo, cust.RecogidaTaskNumber);
        Assert.Equal(tRg.Id, cust.RecogidaTaskItemId);
        Assert.True(cust.RecogidaConfigurada);
        Assert.False((await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(compresor, hasta, corrige, "Otra", null, null))).Ok);

        // Cerrar la recogida con el acta de recepcion: En taller y nace la reparacion en el concepto de mantenimientos.
        var actaRg = Envio(t, fRec.Id, rg.Codigo!, Ahora, (MttoCampos.Actas.QuienEntrega, "Portero sede norte"));
        ctx.FormResponses.Add(actaRg);
        tRg.Status = TaskItemStatus.Done;
        await ctx.SaveChangesAsync();
        Assert.Equal(1, await prog.SincronizarCierresAsync());
        cust = (await prog.CustodiaAsync(compresor))!;
        Assert.Equal(MttoCustodia.EnTaller, cust.Custodia);
        Assert.Null(cust.RecogidaTaskNumber);
        var mRg = cust.Movimientos.Single(m => m.Tipo == MttoMovimientoTipo.Recogida);
        Assert.Equal(actaRg.Id, mRg.FormResponseId);
        Assert.Equal("Portero sede norte", mRg.Persona);
        Assert.Equal(MttoCustodia.PorRecoger, mRg.Desde);
        var actsC = await ctx.MttoActividades.AsNoTracking().Where(a => a.EquipoId == compresor).ToListAsync();
        Assert.Equal(2, actsC.Count);
        var reparacion = actsC.Single(a => a.Origen == MttoActividadOrigen.Recepcion);
        Assert.Null(reparacion.CerradaEn);
        Assert.Equal(sub, (await ctx.TaskItems.SingleAsync(x => x.Number == reparacion.TaskNumber)).SubcategoriaId);
        Assert.True(await ctx.MttoIntervenciones.AnyAsync(i => i.EquipoId == compresor && i.TaskNumber == reparacion.TaskNumber));
        Assert.NotEqual(rg.Codigo, cust.ReferenciaActa); // la entrega se ancla a la reparacion, no a la recogida
        Assert.Equal(reparacion.TaskNumber, cust.ReferenciaActa);

        // Recogida cerrada sin acta: se da por cancelada y el equipo sigue En sitio.
        var rgB = await prog.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(banda, hasta, corrige, "Revision", null, null));
        Assert.True(rgB.Ok, rgB.Error);
        (await ctx.TaskItems.SingleAsync(x => x.Number == rgB.Codigo)).Status = TaskItemStatus.Closed;
        await ctx.SaveChangesAsync();
        Assert.Equal(1, await prog.SincronizarCierresAsync());
        cust = (await prog.CustodiaAsync(banda))!;
        Assert.Equal(MttoCustodia.EnSitio, cust.Custodia);
        Assert.Contains(cust.Movimientos, m => m.Tipo == MttoMovimientoTipo.RecogidaCancelada);
        Assert.Equal(1, await ctx.MttoActividades.CountAsync(a => a.EquipoId == banda)); // sin reparacion
        Assert.All(cust.Movimientos.Where(m => m.Tipo == MttoMovimientoTipo.RecogidaCancelada), m => Assert.Equal("Flujo de la tarea", m.RegistradoPor));

        // Quien registra: el usuario conectado (el contexto trae el id de plataforma), no "Sistema".
        var coord = await SeedUserAsync(t, "coordinador");
        var progU = Prog(ctx, t, coord.PlatformUserId);
        var recB = await progU.RecibirAsync(new RecibirEquipoRequest(banda, corrige, "Se rompio la banda", null));
        Assert.True(recB.Ok, recB.Error);
        Assert.Equal("coordinador", (await prog.CustodiaAsync(banda))!.Movimientos.Single(m => m.Tipo == MttoMovimientoTipo.Recepcion).RegistradoPor);

        // La grilla muestra la custodia.
        var filas = (await svc.ListEquiposAsync()).ToDictionary(x => x.Id);
        Assert.Equal(MttoCustodia.EnTaller, filas[compresor].Custodia);
        Assert.Equal(MttoCustodia.EnSitio, filas[prensa].Custodia);
        Assert.Equal(MttoCustodia.EnTaller, filas[banda].Custodia);

        // Aislamiento: otro tenant no ve ni mueve la custodia ajena.
        var otro = await SeedTenantAsync("Mtto Custodia Otro");
        await using var ctxB = _fixture.CreateContext(otro);
        var progB = Prog(ctxB, otro);
        Assert.Null(await progB.CustodiaAsync(prensa));
        Assert.False((await progB.RecibirAsync(new RecibirEquipoRequest(prensa, corrige, "x", null))).Ok);
        Assert.False((await progB.EntregarAsync(compresor, actaEnt.Id)).Ok);
        Assert.False((await progB.RegistrarActaAsync(mRec.Id, actaRec.Id)).Ok);
        Assert.False((await progB.ProgramarRecogidaAsync(new ProgramarRecogidaRequest(banda, hasta, corrige, "x", null, null))).Ok);
        Assert.Empty(await ctxB.MttoMovimientos.ToListAsync());
        Assert.Null((await progB.AjustesAsync()).Recogida);
    }

    [Fact]
    public async Task Documentos_DelEquipoVanAlGestorYSeAislan()
    {
        var t = await SeedTenantAsync("Mtto Documentos");
        var coord = await SeedUserAsync(t, "coordinador");
        await using var ctx = _fixture.CreateContext(t);
        Assert.True((await Cfg(ctx, t).CrearPlantillaInicialAsync()).Ok);
        var tipo = (await Cfg(ctx, t).ListTiposAsync()).First();
        var equipo = (await Svc(ctx, t).CrearEquipoAsync(Equipo("Caldera 1", tipo.Id, new()))).Id!.Value;
        var otro = (await Svc(ctx, t).CrearEquipoAsync(Equipo("Caldera 2", tipo.Id, new()))).Id!.Value;
        var tc = new TestTenantContext(t, coord.PlatformUserId);
        var store = new MemoriaDocumentos();
        var docs = new MttoDocumentosService(ctx, tc, new Ecorex.Application.Documentos.DocumentoService(ctx, tc, store));

        var r = await docs.SubirAsync(equipo, "Manual del fabricante", "manual.pdf", "application/pdf", [1, 2, 3]);
        Assert.True(r.Ok, r.Error);
        Assert.True((await docs.SubirAsync(equipo, "", "garantia.pdf", "application/pdf", [4, 5])).Ok);
        Assert.False((await docs.SubirAsync(equipo, "Vacio", "x.pdf", null, [])).Ok);

        var lista = await docs.ListAsync(equipo);
        Assert.Equal(2, lista.Count);
        Assert.Contains(lista, d => d.Titulo == "garantia"); // sin titulo usa el nombre del archivo
        Assert.Empty(await docs.ListAsync(otro));
        var doc = await ctx.Documentos.AsNoTracking().SingleAsync(d => d.Id == r.Id);
        Assert.Equal(OrigenDocumento.Equipo, doc.Origen);
        Assert.Equal(equipo, doc.OrigenEntidadId);
        Assert.Equal(MttoDocumentosService.CategoriaNombre, (await ctx.DocumentoCategorias.AsNoTracking().SingleAsync(c => c.Id == doc.CategoriaId)).Nombre);
        Assert.Equal(new byte[] { 1, 2, 3 }, (await docs.DescargarAsync(r.Id!.Value))!.Value.Contenido);

        Assert.True((await docs.EliminarAsync(r.Id!.Value)).Ok);
        Assert.Single(await docs.ListAsync(equipo));
        Assert.False((await ctx.Documentos.AsNoTracking().SingleAsync(d => d.Id == r.Id)).Activo); // soft-delete

        // Otro tenant no ve ni descarga los documentos del equipo.
        var b = await SeedTenantAsync("Mtto Documentos B");
        await using var ctxB = _fixture.CreateContext(b);
        var tcB = new TestTenantContext(b, null);
        var docsB = new MttoDocumentosService(ctxB, tcB, new Ecorex.Application.Documentos.DocumentoService(ctxB, tcB, store));
        Assert.Empty(await docsB.ListAsync(equipo));
        Assert.Null(await docsB.DescargarAsync(lista.Single(d => d.Titulo == "garantia").Id));
    }

    private sealed class MemoriaDocumentos : Ecorex.Application.Documentos.IDocumentoFileStore
    {
        private readonly Dictionary<string, byte[]> _archivos = new();

        public Task<string> SaveAsync(Guid tenantId, byte[] contenido, string extension, CancellationToken ct = default)
        {
            var url = "/uploads/documentos/" + tenantId + "/" + Guid.NewGuid() + extension;
            _archivos[url] = contenido;
            return Task.FromResult(url);
        }

        public Task<byte[]?> ReadAsync(string urlPublica, CancellationToken ct = default)
            => Task.FromResult(_archivos.TryGetValue(urlPublica, out var b) ? b : null);
    }

    [Fact]
    public async Task Programacion_EditarRespetaLaPausaYFueraDeServicioNoGenera()
    {
        var t = await SeedTenantAsync("Mtto Pausa");
        await using var ctx = _fixture.CreateContext(t);
        var prog = Prog(ctx, t);
        var tipo = (await Cfg(ctx, t).GuardarTipoAsync(new GuardarTipoRequest(null, "Bombas", "bomba", "green", 30, null))).Id!.Value;
        var equipo = (await Svc(ctx, t).CrearEquipoAsync(Equipo("Bomba 1", tipo, new()))).Id!.Value;
        var (_, _, sub) = await SeedConceptoAsync(t);
        Assert.True((await prog.GuardarAjustesAsync(sub)).Ok);

        // Editar una programacion pausada la deja pausada.
        Assert.True((await prog.GuardarAsync(Req([equipo], "Mensual", 1, new DateOnly(2026, 12, 20)))).Ok);
        var p = Assert.Single(await prog.ListAsync(equipo));
        Assert.True((await prog.CambiarActivaAsync(p.Id, false)).Ok);
        Assert.True((await prog.GuardarAsync(Req([equipo], "Mensual con otro nombre", 2, new DateOnly(2026, 12, 22)) with { Id = p.Id })).Ok);
        var editada = Assert.Single(await prog.ListAsync(equipo));
        Assert.False(editada.Activa);
        Assert.Equal("Mensual con otro nombre", editada.Nombre);
        Assert.True((await prog.CambiarActivaAsync(p.Id, true)).Ok);

        // Una "una vez" ya generada que recibe otra fecha se vuelve a programar.
        Assert.True((await prog.GuardarAsync(Req([equipo], "Auditoria", null, new DateOnly(2026, 12, 5)))).Ok);
        var unaVez = (await prog.ListAsync(equipo)).Single(x => x.Nombre == "Auditoria");
        Assert.True((await prog.GenerarAhoraAsync(unaVez.Id)).Ok);
        Assert.False((await prog.ListAsync(equipo)).Single(x => x.Nombre == "Auditoria").Activa);
        Assert.True((await prog.GuardarAsync(Req([equipo], "Auditoria", null, new DateOnly(2027, 6, 5)) with { Id = unaVez.Id })).Ok);
        Assert.True((await prog.ListAsync(equipo)).Single(x => x.Nombre == "Auditoria").Activa);

        // Fuera de servicio: el barrido no crea nada y el planeador no proyecta; al volver a operar, si.
        var eq = await ctx.MttoEquipos.SingleAsync(x => x.Id == equipo);
        eq.Estado = MttoEquipoEstado.FueraDeServicio;
        await ctx.SaveChangesAsync();
        var pm = await ctx.MttoProgramaciones.SingleAsync(x => x.Id == p.Id);
        pm.ProximaFecha = new DateOnly(2026, 12, 1);
        pm.DisparoFecha = new DateOnly(2026, 12, 1);
        await ctx.SaveChangesAsync();
        var hoy = new DateOnly(2026, 12, 5);
        Assert.Equal(0, await prog.GenerarVencidasAsync());
        var plan = await prog.PlaneadorAsync(hoy.AddDays(-15), hoy.AddMonths(3));
        Assert.DoesNotContain(plan, i => i.ProgramacionId == p.Id);
        eq.Estado = MttoEquipoEstado.Operativo;
        await ctx.SaveChangesAsync();
        Assert.Equal(1, await prog.GenerarVencidasAsync());
    }

    [Fact]
    public async Task Planeador_ProyectaRecurrenciasVencidasYActividades()
    {
        var t = await SeedTenantAsync("Mtto Planeador");
        await using var ctx = _fixture.CreateContext(t);
        Assert.True((await Cfg(ctx, t).CrearPlantillaInicialAsync()).Ok);
        var tipo = (await Cfg(ctx, t).ListTiposAsync()).First();
        var equipo = (await Svc(ctx, t).CrearEquipoAsync(Equipo("Bomba 1", tipo.Id, new()))).Id!.Value;
        var hoy = DateOnly.FromDateTime(Ahora.UtcDateTime.AddHours(-5));
        ctx.MttoProgramaciones.Add(new MttoProgramacion
        {
            TenantId = t,
            EquipoId = equipo,
            Nombre = "Preventivo mensual",
            Cada = 1,
            Unidad = MttoRecurrenciaUnidad.Meses,
            ProximaFecha = hoy.AddDays(-3),
            DisparoFecha = hoy.AddDays(-6),
            Activa = true
        });
        ctx.MttoProgramaciones.Add(new MttoProgramacion
        {
            TenantId = t,
            EquipoId = equipo,
            Nombre = "Pausada",
            Cada = 7,
            Unidad = MttoRecurrenciaUnidad.Dias,
            ProximaFecha = hoy,
            DisparoFecha = hoy,
            Activa = false
        });
        ctx.MttoActividades.Add(new MttoActividad
        {
            TenantId = t,
            EquipoId = equipo,
            Fecha = hoy.AddDays(-10),
            Titulo = "Correctivo",
            Tipo = MttoIntervencionTipo.Correctivo,
            Origen = MttoActividadOrigen.Falla,
            TaskItemId = Guid.CreateVersion7(),
            TaskNumber = "T00001"
        });
        await ctx.SaveChangesAsync();

        var plan = await Prog(ctx, t).PlaneadorAsync(hoy.AddDays(-15), hoy.AddMonths(3));
        var mensual = plan.Where(p => p.Titulo == "Preventivo mensual").ToList();
        Assert.Equal(4, mensual.Count); // la vencida + 3 meses proyectados
        Assert.Equal(MttoPlanEstado.Vencido, mensual[0].Estado);
        Assert.All(mensual.Skip(1), p => Assert.Equal(MttoPlanEstado.Programado, p.Estado));
        Assert.Equal(hoy.AddDays(-3).AddMonths(1), mensual[1].Fecha);
        Assert.DoesNotContain(plan, p => p.Titulo == "Pausada");
        var act = Assert.Single(plan, p => p.Titulo == "Correctivo");
        Assert.Equal(MttoPlanEstado.EnCurso, act.Estado);
        Assert.Equal("T00001", act.TaskNumber);
        Assert.Equal(plan.OrderBy(p => p.Fecha).Select(p => p.Fecha), plan.Select(p => p.Fecha));

        // Otro tenant no ve nada.
        var b = await SeedTenantAsync("Mtto Planeador B");
        await using var ctxB = _fixture.CreateContext(b);
        Assert.Empty(await Prog(ctxB, b).PlaneadorAsync(hoy.AddDays(-15), hoy.AddMonths(3)));
    }

    [Fact]
    public async Task Custodia_MuestraLosUltimos100YTodosAPedido()
    {
        var t = await SeedTenantAsync("Mtto Custodia larga");
        await using var ctx = _fixture.CreateContext(t);
        Assert.True((await Cfg(ctx, t).CrearPlantillaInicialAsync()).Ok);
        var tipo = (await Cfg(ctx, t).ListTiposAsync()).First();
        var equipo = (await Svc(ctx, t).CrearEquipoAsync(Equipo("Montacargas de uso intenso", tipo.Id, new()))).Id!.Value;
        for (var i = 0; i < 105; i++)
        {
            ctx.MttoMovimientos.Add(new MttoMovimiento
            {
                TenantId = t,
                EquipoId = equipo,
                Fecha = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero).AddHours(i),
                Tipo = i % 2 == 0 ? MttoMovimientoTipo.Recepcion : MttoMovimientoTipo.Entrega,
                Desde = MttoCustodia.EnSitio,
                Hacia = MttoCustodia.EnTaller
            });
        }
        await ctx.SaveChangesAsync();
        var prog = Prog(ctx, t);

        var vista = (await prog.CustodiaAsync(equipo))!;
        Assert.Equal(105, vista.TotalMovimientos);
        Assert.Equal(100, vista.Movimientos.Count);
        Assert.Equal(new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero).AddHours(104), vista.Movimientos[0].Fecha); // el mas reciente primero
        var todos = (await prog.CustodiaAsync(equipo, todos: true))!;
        Assert.Equal(105, todos.Movimientos.Count);
    }

    [Fact]
    public async Task Importar_ValidaPorFilaYCreaSoloLasValidas()
    {
        var t = await SeedTenantAsync("Mtto Importar");
        var coord = await SeedUserAsync(t, "coordinador");
        var cliente = await SeedTerceroAsync(t, "Cliente Importado SAS", "900123456");
        await using var ctx = _fixture.CreateContext(t);
        Assert.True((await Cfg(ctx, t).CrearPlantillaInicialAsync()).Ok);
        var tipo = (await Cfg(ctx, t).ListTiposAsync()).Single(x => x.Nombre == "Compresores");
        var svc = new MantenimientoService(ctx, new TestTenantContext(t, coord.PlatformUserId), new FixedClock(Ahora));

        // La plantilla trae datos generales + campos de la ficha del tipo (con unidad) y las listas.
        using (var plantilla = new ClosedXML.Excel.XLWorkbook(new MemoryStream(await svc.PlantillaImportacionAsync(tipo.Id))))
        {
            var enc = plantilla.Worksheet("Equipos").Row(1).CellsUsed().Select(c => c.GetString()).ToList();
            Assert.Equal("Nombre *", enc[0]);
            Assert.Contains("Cliente (NIT o nombre)", enc);
            Assert.Contains("Caudal (m3/min)", enc);
            Assert.Contains("Frecuencia", enc);
            Assert.Contains("Contrato", enc); // campo de la grilla comun
            Assert.DoesNotContain(enc, h => h.StartsWith("Lecturas", StringComparison.Ordinal)); // las tablas no se importan
        }

        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.AddWorksheet("Equipos");
        string[] enc2 = ["Nombre *", "Cliente (NIT o nombre)", "Serial", "Estado", "Fecha de instalaci\u00f3n", "Caudal (m3/min)", "presion_maxima", "Frecuencia", "Columna rara"];
        for (var i = 0; i < enc2.Length; i++) { ws.Cell(1, i + 1).Value = enc2[i]; }
        object?[][] filas =
        [
            ["Compresor A", "900.123.456-7", "S-001", "En observaci\u00f3n", new DateTime(2025, 3, 1), 4.5, "8,5", "60 Hz", null],
            [null, "900123456", "S-002", null, null, null, null, null, "x"],
            ["Compresor duplicado", null, "s-001", null, null, null, null, null, null],
            ["Compresor C", "Cliente que no existe", "S-003", null, null, null, null, null, null],
            ["Compresor D", "Cliente Importado SAS", "S-004", null, null, "mucho", null, null, null],
            ["Compresor E", null, "S-005", "Raro", null, null, null, "70 Hz", null],
            [null, null, null, null, null, null, null, null, null],
            ["Compresor propio", "Propio", null, null, null, null, null, "50 Hz", null],
        ];
        for (var r = 0; r < filas.Length; r++)
        {
            for (var c = 0; c < filas[r].Length; c++)
            {
                var cell = ws.Cell(r + 2, c + 1);
                switch (filas[r][c])
                {
                    case null: break;
                    case DateTime d: cell.Value = d; break;
                    case double n: cell.Value = n; break;
                    case string x: cell.Value = x; break;
                }
            }
        }
        var ms = new MemoryStream();
        wb.SaveAs(ms);
        var bytes = ms.ToArray();

        var vista = await svc.ImportarEquiposAsync(tipo.Id, new MemoryStream(bytes), aplicar: false);
        Assert.Null(vista.Fatal);
        Assert.Equal(7, vista.Total); // la fila vacia no cuenta
        Assert.Equal(2, vista.Validas);
        Assert.Equal(0, vista.Creados);
        Assert.Equal(new[] { 3, 4, 5, 6, 7 }, vista.Errores.Select(e => e.Fila));
        Assert.Contains("nombre", vista.Errores[0].Mensaje);
        Assert.Contains("S-001", vista.Errores[1].Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Directorio", vista.Errores[2].Mensaje);
        Assert.Contains("n\u00famero", vista.Errores[3].Mensaje);
        Assert.Contains("Estado", vista.Errores[4].Mensaje);
        Assert.Equal(new[] { "Columna rara" }, vista.ColumnasIgnoradas);
        Assert.Empty(await ctx.MttoEquipos.ToListAsync());

        var hecho = await svc.ImportarEquiposAsync(tipo.Id, new MemoryStream(bytes), aplicar: true);
        Assert.Equal(2, hecho.Creados);
        var eqs = await ctx.MttoEquipos.AsNoTracking().OrderBy(e => e.Codigo).ToListAsync();
        Assert.Equal(new[] { "EQ-0001", "EQ-0002" }, eqs.Select(e => e.Codigo));
        var a = eqs[0];
        Assert.Equal("Compresor A", a.Nombre);
        Assert.Equal(cliente, a.ClienteId); // NIT con puntos y digito de verificacion
        Assert.Equal(MttoEquipoEstado.EnObservacion, a.Estado);
        Assert.Equal(MttoCriticidad.Media, a.Criticidad);
        Assert.Equal(new DateOnly(2025, 3, 1), a.FechaInstalacion);
        Assert.Null(eqs[1].ClienteId);
        var valores = await ctx.MttoEquipoValores.AsNoTracking().Where(v => v.EquipoId == a.Id)
            .Join(ctx.MttoCampos, v => v.CampoId, c => c.Id, (v, c) => new { c.FieldKey, v.Value }).ToListAsync();
        Assert.Contains(valores, v => v.FieldKey == "caudal" && v.Value == "4.5");
        Assert.Contains(valores, v => v.FieldKey == "presion_maxima" && v.Value == "8.5");
        Assert.Contains(valores, v => v.FieldKey == "frecuencia" && v.Value == "60 Hz");
        Assert.Single(await ctx.MttoIntervenciones.Where(i => i.EquipoId == a.Id && i.Tipo == MttoIntervencionTipo.Instalacion).ToListAsync());

        // Reimportar el mismo archivo: los seriales ya existen y no se duplican.
        var otra = await svc.ImportarEquiposAsync(tipo.Id, new MemoryStream(bytes), aplicar: false);
        Assert.Contains(otra.Errores, e => e.Fila == 2 && e.Mensaje.Contains("S-001", StringComparison.Ordinal));

        // Un archivo sin la columna Nombre se rechaza entero.
        using var malo = new ClosedXML.Excel.XLWorkbook();
        malo.AddWorksheet("Equipos").Cell(1, 1).Value = "Serial";
        var ms2 = new MemoryStream();
        malo.SaveAs(ms2);
        ms2.Position = 0;
        Assert.NotNull((await svc.ImportarEquiposAsync(tipo.Id, ms2, aplicar: true)).Fatal);
    }

    [Fact]
    public async Task Kit_InstalaElTallerCompletoYEsIdempotente()
    {
        var t = await SeedTenantAsync("Mtto Kit");
        var coord = await SeedUserAsync(t, "coordinador");
        await using var ctx = _fixture.CreateContext(t);
        var kit = Kit(ctx, t, coord.PlatformUserId);

        var antes = await kit.EstadoAsync();
        Assert.False(antes.Instalado);
        Assert.Empty(antes.Existentes);
        var r = await kit.InstalarTallerAsync();
        Assert.True(r.Ok, r.Error);
        Assert.StartsWith("Instalado", r.Codigo);

        // Formularios, flujos publicados, tablero, conceptos y ajustes.
        Assert.Equal(5, await ctx.FormDefinitions.CountAsync(f => f.Code.StartsWith("MTTO-")));
        Assert.Equal(35, await ctx.FormQuestions.CountAsync());
        var flujos = await ctx.WorkflowDefinitions.AsNoTracking().ToListAsync();
        Assert.Equal(new[] { "FLW-MTTO", "FLW-RECOG" }, flujos.Select(f => f.ProcessCode).OrderBy(x => x));
        Assert.All(flujos, f => Assert.True(f.IsPublished));
        Assert.Equal(10, await ctx.WorkflowNodes.CountAsync());
        Assert.Equal(9, await ctx.WorkflowEdges.CountAsync());
        Assert.False((await ctx.WorkflowNodes.SingleAsync(n => n.NodeType == WorkflowNodeType.ExclusiveGateway)).AllowsAssignment);
        var board = await ctx.TaskBoards.AsNoTracking().SingleAsync();
        Assert.Equal("PRY-MTTO", board.Code);
        Assert.Equal(3, await ctx.TaskBoardColumns.CountAsync(c => c.BoardId == board.Id));
        Assert.All(await ctx.WorkflowNodes.AsNoTracking().Where(n => n.TargetBoardId != null).ToListAsync(), n => Assert.Equal(board.Id, n.TargetBoardId));
        var cargo = await ctx.OrgUnits.AsNoTracking().SingleAsync(o => o.Name == MttoKitService.NombreCargo);
        Assert.Equal(coord.TenantUserId, cargo.ResponsibleTenantUserId);
        Assert.Equal(3, await ctx.WorkflowNodePolicies.CountAsync(p => p.OrgUnitId == cargo.Id));
        var prog = Prog(ctx, t, coord.PlatformUserId);
        var aj = await prog.AjustesAsync();
        Assert.Equal("Mantenimiento de equipos", aj.Concepto?.Nombre);
        Assert.Equal("Recoger equipo", aj.Recogida?.Nombre);
        Assert.NotNull(aj.Concepto?.Flujo);
        Assert.Equal("MANTENIMIENTOS", aj.Concepto?.Tablero);
        Assert.Empty(await prog.RevisarCodigosAsync()); // los codigos de cierre y actas vienen en el kit
        Assert.Equal(13, (await Cfg(ctx, t).ListTiposAsync()).Count);
        Assert.True((await kit.EstadoAsync()).Instalado);

        // Una falla arranca FLW-MTTO y cae en el tablero del kit.
        var tipo = (await Cfg(ctx, t).ListTiposAsync()).First();
        var equipo = (await Svc(ctx, t).CrearEquipoAsync(Equipo("Equipo kit", tipo.Id, new()))).Id!.Value;
        var falla = await prog.CrearActividadAsync(new CrearActividadMttoRequest(equipo, MttoIntervencionTipo.Correctivo, MttoActividadOrigen.Falla,
            "Prueba del kit", null, new DateOnly(2026, 12, 5), null));
        Assert.True(falla.Ok, falla.Error);
        var tarea = await ctx.TaskItems.AsNoTracking().SingleAsync(x => x.Number == falla.Codigo);
        Assert.Equal(board.Id, tarea.BoardId);
        Assert.NotNull(tarea.WorkflowInstanceId);

        // Tecnico sin el cargo del primer paso ("Asignar tecnico" es del coordinador): la actividad no falla,
        // nace para el coordinador y el tecnico queda sugerido en la descripcion.
        var tecnico = await SeedUserAsync(t, "tecnico sugerido");
        var conSugerido = await Prog(ctx, t, coord.PlatformUserId, conPrimerPaso: true).CrearActividadAsync(new CrearActividadMttoRequest(equipo,
            MttoIntervencionTipo.Preventivo, MttoActividadOrigen.Manual, "Con tecnico sugerido", null, new DateOnly(2026, 12, 6), tecnico.TenantUserId));
        Assert.True(conSugerido.Ok, conSugerido.Error);
        var tareaSug = await ctx.TaskItems.AsNoTracking().SingleAsync(x => x.Number == conSugerido.Codigo);
        Assert.NotEqual(tecnico.TenantUserId, tareaSug.AssigneeTenantUserId);
        Assert.Contains("sugerido", tareaSug.Description);

        // Idempotente: reinstalar no duplica nada.
        var otra = await Kit(ctx, t, coord.PlatformUserId).InstalarTallerAsync();
        Assert.True(otra.Ok, otra.Error);
        Assert.Equal(5, await ctx.FormDefinitions.CountAsync(f => f.Code.StartsWith("MTTO-")));
        Assert.Equal(2, await ctx.WorkflowDefinitions.CountAsync());
        Assert.Equal(1, await ctx.OrgUnits.CountAsync(o => o.Name == MttoKitService.NombreCargo));

        // Piezas sueltas con los mismos codigos: no instala nada y dice cuales.
        var b = await SeedTenantAsync("Mtto Kit Parcial");
        var coordB = await SeedUserAsync(b, "coordinador");
        await using var ctxB = _fixture.CreateContext(b);
        ctxB.FormDefinitions.Add(new FormDefinition { TenantId = b, Code = "MTTO-ASIG", Title = "Propio" });
        await ctxB.SaveChangesAsync();
        var kitB = Kit(ctxB, b, coordB.PlatformUserId);
        Assert.Contains("MTTO-ASIG", (await kitB.EstadoAsync()).Existentes);
        var parcial = await kitB.InstalarTallerAsync();
        Assert.False(parcial.Ok);
        Assert.Contains("MTTO-ASIG", parcial.Error);
        Assert.Empty(await ctxB.WorkflowDefinitions.ToListAsync());
        Assert.Empty(await ctxB.TaskBoards.ToListAsync());
    }

    [Fact]
    public async Task Programacion_AvisaLosCodigosDeCierreQueFaltan()
    {
        var t = await SeedTenantAsync("Mtto Codigos");
        var coord = await SeedUserAsync(t, "coordinador");
        await using var ctx = _fixture.CreateContext(t);
        Assert.True((await Kit(ctx, t, coord.PlatformUserId).InstalarTallerAsync()).Ok);
        var prog = Prog(ctx, t, coord.PlatformUserId);
        Assert.Empty(await prog.RevisarCodigosAsync());

        // Renombrar un codigo del informe y otro del acta de entrega: la configuracion los avisa.
        var horas = await ctx.FormQuestions.SingleAsync(q => q.FieldCode == MttoCampos.Cierre.Horas);
        horas.FieldCode = "horas_trabajo";
        var recibe = await ctx.FormQuestions.SingleAsync(q => q.FieldCode == MttoCampos.Actas.QuienRecibe);
        recibe.FieldCode = "recibe";
        await ctx.SaveChangesAsync();
        var faltan = await prog.RevisarCodigosAsync();
        Assert.Equal(new[] { MttoCampos.Actas.QuienRecibe, MttoCampos.Cierre.Horas }, faltan.Select(f => f.Codigo).OrderBy(x => x));
        Assert.Contains(faltan, f => f.Codigo == MttoCampos.Actas.QuienRecibe && f.Donde.Contains(MttoCampos.Actas.FormEntrega));

        // Sin concepto elegido no hay nada que revisar.
        var otro = await SeedTenantAsync("Mtto Codigos Otro");
        await using var ctxB = _fixture.CreateContext(otro);
        Assert.Empty(await Prog(ctxB, otro).RevisarCodigosAsync());
    }

    [Theory]
    [InlineData("operativo", null, MttoEquipoEstado.Operativo)]
    [InlineData("En observaci\u00f3n", null, MttoEquipoEstado.EnObservacion)]
    [InlineData("fuera_de_servicio", null, MttoEquipoEstado.FueraDeServicio)]
    [InlineData("operativo", "Dado de baja", MttoEquipoEstado.FueraDeServicio)]
    [InlineData(null, "sin_reparar_(devuelto)", null)]
    [InlineData("otro", null, null)]
    public void Cierre_EstadoDelEquipoSegunElFormulario(string? estadoFinal, string? resultado, MttoEquipoEstado? esperado)
        => Assert.Equal(esperado, MantenimientoProgramacionService.EstadoDeCierre(estadoFinal, resultado));

    [Theory]
    [InlineData("con_golpes", "Con golpes")]
    [InlineData("sin_reparar_(devuelto)", "Sin reparar (devuelto)")]
    [InlineData("bueno", "Bueno")]
    [InlineData("Golpe en la tapa", "Golpe en la tapa")]
    [InlineData("OK", "OK")]
    public void Acta_EtiquetaLegibleDeLaOpcion(string valor, string esperado)
        => Assert.Equal(esperado, MantenimientoProgramacionService.Etiqueta(valor));

    private static FormResponse Envio(Guid tenantId, Guid definitionId, string referencia, DateTimeOffset at, params (string Codigo, string Valor)[] valores) => new()
    {
        TenantId = tenantId,
        DefinitionId = definitionId,
        Reference = referencia,
        Status = FormResponseStatus.Submitted,
        SubmittedAt = at,
        Data = System.Text.Json.JsonSerializer.Serialize(
            valores.ToDictionary(v => v.Codigo, v => new Ecorex.Application.Forms.FormFieldValue(v.Valor, "text")),
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))
    };

    // ============================================== Helpers ==============================================

    private static GuardarProgramacionRequest Req(IReadOnlyList<Guid> equipos, string nombre, int? cada, DateOnly? fecha = null,
        MttoRecurrenciaUnidad unidad = MttoRecurrenciaUnidad.Meses, int anticipa = 0, MttoAsignacionModo modo = MttoAsignacionModo.Coordinador)
        => new(null, equipos, nombre, MttoIntervencionTipo.Preventivo, cada, unidad, fecha ?? new DateOnly(2026, 12, 20), anticipa, modo, null);

    private async Task<(Guid Board, Guid Columna, Guid Sub)> SeedConceptoAsync(Guid tenantId, string codigo = "CAT-9",
        string nombre = "Mantenimiento de equipos")
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var board = new TaskBoard { TenantId = tenantId, Name = "Mantenimientos", Kind = TaskBoardKind.Activities };
        ctx.TaskBoards.Add(board);
        var col = new TaskBoardColumn { TenantId = tenantId, BoardId = board.Id, Name = "Por programar", SortOrder = 0 };
        ctx.TaskBoardColumns.Add(col);
        ctx.TaskBoardColumns.Add(new TaskBoardColumn { TenantId = tenantId, BoardId = board.Id, Name = "En ejecucion", SortOrder = 1 });
        var categoria = new ActividadCategoria { TenantId = tenantId, Codigo = codigo, Nombre = "Mantenimiento" };
        ctx.ActividadCategorias.Add(categoria);
        var sub = new ActividadSubcategoria
        {
            TenantId = tenantId,
            CategoriaId = categoria.Id,
            Codigo = codigo + "-1",
            Nombre = nombre,
            TaskBoardId = board.Id,
            TaskBoardColumnId = col.Id
        };
        ctx.ActividadSubcategorias.Add(sub);
        await ctx.SaveChangesAsync();
        return (board.Id, col.Id, sub.Id);
    }

    private static MantenimientoProgramacionService Prog(EcorexDbContext ctx, Guid tenantId, Guid? userId = null, bool conPrimerPaso = false)
    {
        var tc = new TestTenantContext(tenantId, userId);
        var engine = new WorkflowEngine(ctx, tc, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
        var tasks = new TaskItemService(ctx, tc, new SequenceService(ctx, tc), engine, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
        return new MantenimientoProgramacionService(ctx, tc, tasks, new FixedClock(Ahora), NullLogger<MantenimientoProgramacionService>.Instance,
            conPrimerPaso ? new WorkflowStartService(ctx, new NodeAssigneeResolver(ctx)) : null);
    }


    private static GuardarCampoRequest Campo(Guid bloque, string label, string type, bool required = false, bool grid = false,
        IReadOnlyList<string>? options = null, string? formula = null)
        => new(null, bloque, label, type, options, formula, null, required, true, grid, null);

    private static MttoEquipoDatos Datos(string nombre, Guid tipo, Guid? cliente = null, Guid? responsable = null, DateOnly? instalacion = null)
        => new(nombre, tipo, cliente, "Sede principal", "Planta 1", "Atlas Copco", "GA 30", "SN-1", MttoEquipoEstado.Operativo,
            MttoCriticidad.Alta, responsable, instalacion, null);

    private static CrearEquipoRequest Equipo(string nombre, Guid tipo, Dictionary<Guid, string?> valores, Guid? cliente = null)
        => new(Datos(nombre, tipo, cliente), valores, null);

    private static MttoKitService Kit(EcorexDbContext ctx, Guid tenantId, Guid? userId)
    {
        var tc = new TestTenantContext(tenantId, userId);
        return new MttoKitService(ctx, tc, new FixedClock(Ahora), new MantenimientoConfigService(ctx, tc, new FixedClock(Ahora)));
    }

    private static MantenimientoConfigService Cfg(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenantContext(tenantId), new FixedClock(Ahora));

    private static MantenimientoService Svc(EcorexDbContext ctx, Guid tenantId)
        => new(ctx, new TestTenantContext(tenantId), new FixedClock(Ahora));

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Guid> SeedTerceroAsync(Guid tenantId, string nombre, string nit)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var t = new Tercero { TenantId = tenantId, Nombre = nombre, IdValor = nit, Perfiles = TerceroPerfil.Cliente };
        ctx.Terceros.Add(t);
        await ctx.SaveChangesAsync();
        return t.Id;
    }

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@mtto.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class MantenimientosModuleTests_Postgres : MantenimientosModuleTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public MantenimientosModuleTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture) { }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class MantenimientosModuleTests_SqlServer : MantenimientosModuleTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public MantenimientosModuleTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture) { }
}
