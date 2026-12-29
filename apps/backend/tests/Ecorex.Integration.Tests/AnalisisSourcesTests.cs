using Ecorex.Application.Analisis;
using Ecorex.Application.Common;
using Ecorex.Application.Reporting;
using Ecorex.Application.Reporting.Sources;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0158 Ola 1 en matriz dual PostgreSQL / SQL Server: las fuentes nuevas del modulo Analisis
/// (Directorio, bitacora del Directorio, horas trabajadas), los campos extendidos de Actividades y los
/// indicadores curados. Cada fuente se prueba con su AISLAMIENTO cross-tenant: el tenant B nunca ve
/// filas del tenant A, aunque las fuentes consulten en un contexto EFIMERO propio (fabrica).
/// </summary>
public abstract class AnalisisSourcesTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected AnalisisSourcesTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Tercero_GroupByPerfil_AndNormalizedNit()
    {
        var s = await SeedAsync("Analisis Dir");

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            GroupBy = new[] { "EsCliente" },
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        });
        var counts = ds.Rows.ToDictionary(r => (bool)r[0]!, r => Convert.ToInt64(r[1]));
        Assert.Equal(1, counts[true]);
        Assert.Equal(1, counts[false]);

        var nit = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            Fields = new[] { "Nombre", "NitNormalizado", "Perfiles" },
            Filters = new[] { ReportFilter.Eq("NitNormalizado", "900123456") }
        });
        Assert.Single(nit.Rows);
        Assert.Equal("ACME Industrial", nit.Rows[0][0]);
        Assert.Equal("Cliente, Proveedor", nit.Rows[0][2]);
    }

    /// <summary>
    /// Ultima actualizacion del contacto: "Actualizado" (UpdatedAt), "Mes de actualizacion" en la zona del tenant y
    /// "Actualizado por" resuelto al NOMBRE tanto si UpdatedBy trae el id de PLATAFORMA (lo que sella el interceptor
    /// de auditoria) como el del TenantUser. Un id ajeno al tenant o un guardado sin usuario quedan en blanco.
    /// </summary>
    [Fact]
    public async Task Tercero_UltimaActualizacion_ResuelveAutorPorIdDePlataformaOTenantUser()
    {
        var s = await SeedAsync("Analisis Actualizado");
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var tu = ctx.TenantUsers.Single();
            ctx.PlatformUsers.Single(p => p.Id == tu.PlatformUserId).DisplayName = "Ana Comercial";
            ctx.Terceros.Add(new Tercero { TenantId = s.TenantId, Nombre = "Ajeno", Tipo = TerceroTipo.Persona });
            ctx.Terceros.Add(new Tercero { TenantId = s.TenantId, Nombre = "Sin tocar", Tipo = TerceroTipo.Persona });
            await ctx.SaveChangesAsync();
            // ExecuteUpdate (sin interceptor) para fijar fecha y autor exactos.
            var nov = new DateTimeOffset(2026, 11, 20, 15, 0, 0, TimeSpan.Zero);
            var oct = new DateTimeOffset(2026, 10, 5, 12, 0, 0, TimeSpan.Zero);
            await ctx.Terceros.Where(t => t.Nombre == "ACME Industrial")
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.UpdatedAt, nov).SetProperty(t => t.UpdatedBy, tu.PlatformUserId));
            await ctx.Terceros.Where(t => t.Nombre == "ACME Industrial contacto")
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.UpdatedAt, oct).SetProperty(t => t.UpdatedBy, tu.Id));
            await ctx.Terceros.Where(t => t.Nombre == "Ajeno")
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.UpdatedAt, oct).SetProperty(t => t.UpdatedBy, Guid.NewGuid()));
            await ctx.Terceros.Where(t => t.Nombre == "Sin tocar")
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.UpdatedAt, (DateTimeOffset?)null).SetProperty(t => t.UpdatedBy, (Guid?)null));
        }

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            Fields = new[] { "Nombre", "UpdatedByName", "ActualizadoMes", "UpdatedAt" }
        });
        var byName = ds.Rows.ToDictionary(r => (string)r[0]!, r => r);
        Assert.Equal("Ana Comercial", byName["ACME Industrial"][1]);
        Assert.Equal("2026-11", byName["ACME Industrial"][2]);
        Assert.Equal("Ana Comercial", byName["ACME Industrial contacto"][1]);
        Assert.Equal("2026-10", byName["ACME Industrial contacto"][2]);
        Assert.Null(byName["Ajeno"][1]);
        Assert.Null(byName["Sin tocar"][1]);
        Assert.Null(byName["Sin tocar"][2]);
        Assert.Null(byName["Sin tocar"][3]);

        // Agrupacion por autor (widget "Actualizaciones por usuario").
        var porAutor = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            GroupBy = new[] { "UpdatedByName" },
            Filters = new[] { ReportFilter.Eq("UpdatedByName", "Ana Comercial") },
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        });
        Assert.Equal(2L, Convert.ToInt64(Assert.Single(porAutor.Rows)[1]));
    }

    /// <summary>
    /// ADR-0208: native:tercero publica los campos de FICHA del tenant (clave ficha_{seccion}_{campo}, etiqueta de
    /// la definicion, etiquetas repetidas desambiguadas) y tambien las claves con dato SIN definicion (cliente.direccion,
    /// como en AGRO); lee el valor escalar o envuelto { value }, convierte los
    /// numericos y resuelve la lista de contenedor a su etiqueta. Otro tenant no ve esos campos.
    /// </summary>
    [Fact]
    public async Task Tercero_CamposDeFicha_EnCatalogoFiltroYAgrupacion()
    {
        var s = await SeedAsync("Analisis Fichas");
        var otro = await SeedAsync("Analisis Fichas B", "Beta Comercial");
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            var model = new DataModel { TenantId = s.TenantId, Name = "Catalogos" };
            ctx.DataModels.Add(model);
            var tabla = new DataContainer { TenantId = s.TenantId, Name = "Zonas", ModelId = model.Id };
            ctx.DataContainers.Add(tabla);
            var col = new DataContainerColumn { TenantId = s.TenantId, ContainerId = tabla.Id, Name = "zona", Type = DataContainerColumnType.Text };
            ctx.DataContainerColumns.Add(col);
            var fila = new DataContainerRow { TenantId = s.TenantId, ContainerId = tabla.Id };
            ctx.DataContainerRows.Add(fila);
            ctx.DataContainerCells.Add(new DataContainerCell { TenantId = s.TenantId, RowId = fila.Id, ColumnId = col.Id, Value = "Pacifico" });

            ctx.TerceroFichaDefinitions.Add(new TerceroFichaDefinition { TenantId = s.TenantId, FichaKey = "cliente", Title = "Cliente", SortOrder = 1 });
            ctx.TerceroFichaDefinitions.Add(new TerceroFichaDefinition { TenantId = s.TenantId, FichaKey = "general", Title = "General", SortOrder = 2 });
            ctx.TerceroFieldDefinitions.AddRange(
                new TerceroFieldDefinition { TenantId = s.TenantId, FichaKey = "general", FieldKey = "direccion", Label = "Direccion", FieldType = TerceroFieldType.Text },
                new TerceroFieldDefinition { TenantId = s.TenantId, FichaKey = "general", FieldKey = "tipo_de_empresa_subsector", Label = "Subsector", FieldType = TerceroFieldType.Select },
                new TerceroFieldDefinition { TenantId = s.TenantId, FichaKey = "cliente", FieldKey = "cupo", Label = "Cupo", FieldType = TerceroFieldType.Currency },
                new TerceroFieldDefinition { TenantId = s.TenantId, FichaKey = "mod_publica", FieldKey = "razon", Label = "Razon", FieldType = TerceroFieldType.Text },
                new TerceroFieldDefinition
                {
                    TenantId = s.TenantId,
                    FichaKey = "cliente",
                    FieldKey = "zona",
                    Label = "Zona",
                    FieldType = TerceroFieldType.Lookup,
                    Options = "{\"tableId\":\"" + tabla.Id + "\",\"displayColumnId\":\"" + col.Id + "\"}"
                },
                new TerceroFieldDefinition { TenantId = s.TenantId, FichaKey = "cliente", FieldKey = "sep", Label = "Sep", FieldType = TerceroFieldType.Separator });
            var acme = ctx.Terceros.Single(t => t.Nombre == "ACME Industrial");
            acme.FichasJson = "{\"cliente\":{\"direccion\":\"Calle 5\",\"cupo\":\"1500000.50\",\"zona\":\"" + fila.Id + "\"},"
                + "\"general\":{\"tipo_de_empresa_subsector\":{\"type\":\"select\",\"value\":\"Metalmecanica\"}}}";
            await ctx.SaveChangesAsync();
        }

        var catalogo = await new TerceroReportSource(new ApplicationDbContextFactory(() => _fixture.CreateContext(s.TenantId))).DescribeAsync();
        Assert.Equal("Subsector", catalogo.FindField("ficha_general_tipo_de_empresa_subsector")!.DisplayName);
        Assert.Equal("Direccion (Cliente)", catalogo.FindField("ficha_cliente_direccion")!.DisplayName);
        Assert.Equal("Direccion (General)", catalogo.FindField("ficha_general_direccion")!.DisplayName);
        Assert.True(catalogo.FindField("ficha_cliente_cupo")!.CanAggregate);
        Assert.Null(catalogo.FindField("ficha_cliente_sep"));
        Assert.Null(catalogo.FindField("ficha_mod_publica_razon")); // seccion Modular sin datos: no se publica
        Assert.NotNull(catalogo.FindField("Sector")); // el fijo no se pisa

        var grupos = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            GroupBy = new[] { "ficha_general_tipo_de_empresa_subsector" },
            Aggregates = new[] { new ReportAggregate(string.Empty, ReportAggregateFunction.Count) }
        });
        Assert.Contains(grupos.Rows, r => Equals(r[0], "Metalmecanica") && Convert.ToInt64(r[1]) == 1);

        var fila1 = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            Fields = new[] { "Nombre", "ficha_cliente_direccion", "ficha_cliente_cupo", "ficha_cliente_zona" },
            Filters = new[] { ReportFilter.Eq("ficha_general_tipo_de_empresa_subsector", "Metalmecanica") }
        });
        var r1 = Assert.Single(fila1.Rows);
        Assert.Equal("ACME Industrial", r1[0]);
        Assert.Equal("Calle 5", r1[1]);
        Assert.Equal(1500000.50m, Convert.ToDecimal(r1[2]));
        Assert.Equal("Pacifico", r1[3]);

        // El otro tenant no tiene esas fichas: su catalogo no las publica y no puede consultarlas.
        var ajeno = await RunAsync(otro.TenantId, ds => ds.QueryAsync(new ReportQuerySpec
        {
            SourceKey = TerceroReportSource.SourceKey,
            Fields = new[] { "ficha_general_tipo_de_empresa_subsector" }
        }, new ReportContext(otro.TenantId)).ContinueWith(t => t.Exception?.InnerException));
        Assert.IsType<ReportValidationException>(ajeno);
    }

    [Fact]
    public async Task TerceroNota_SumsValorByAccion()
    {
        var s = await SeedAsync("Analisis Notas");

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TerceroNotaReportSource.SourceKey,
            GroupBy = new[] { "Accion" },
            Aggregates = new[] { new ReportAggregate("Valor", ReportAggregateFunction.Sum) }
        });
        var sums = ds.Rows.ToDictionary(r => (string)r[0]!, r => r[1] is null ? (decimal?)null : Convert.ToDecimal(r[1]));
        Assert.Equal(1500m, sums["Venta"]);
        Assert.Null(sums["Llamada"]);
    }

    [Fact]
    public async Task WorkLog_SumsHoursByCliente()
    {
        var s = await SeedAsync("Analisis Horas");

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = WorkLogReportSource.SourceKey,
            GroupBy = new[] { "Cliente" },
            Aggregates = new[] { new ReportAggregate("Horas", ReportAggregateFunction.Sum) }
        });
        Assert.Single(ds.Rows);
        Assert.Equal("ACME Industrial", ds.Rows[0][0]);
        Assert.Equal(2.5m, Convert.ToDecimal(ds.Rows[0][1]));
    }

    [Fact]
    public async Task TaskItem_ExtendedFields_ClienteAndVencida()
    {
        var s = await SeedAsync("Analisis Tareas");

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TaskItemReportSource.SourceKey,
            Fields = new[] { "Number", "Cliente", "ClienteNit", "Vencida" },
            Sort = new[] { new ReportSort("Number") }
        });
        Assert.Equal(3, ds.RowCount);
        Assert.Equal("ACME Industrial", ds.Rows[0][1]);
        Assert.Equal("900123456", ds.Rows[0][2]);
        Assert.Equal(true, ds.Rows[0][3]);   // AN-1 vencida y abierta
        Assert.Equal(false, ds.Rows[2][3]);  // AN-3 terminada
    }

    /// <summary>Un filtro da lo mismo solo (consulta en BD) que junto a un campo extendido (motor en memoria).</summary>
    [Fact]
    public async Task TaskItem_Filters_SameResultInBothRoutes()
    {
        var s = await SeedAsync("Analisis Paridad");
        var otroTablero = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            ctx.TaskBoards.Add(new TaskBoard { Id = otroTablero, TenantId = s.TenantId, Name = "Comercial 2", Kind = TaskBoardKind.Activities });
            ctx.TaskItems.Add(new TaskItem
            {
                Id = Guid.CreateVersion7(),
                TenantId = s.TenantId,
                Number = "AN-10",
                Title = "Vencida dos",
                Status = TaskItemStatus.Active,
                Priority = TaskPriority.High,
                BoardId = otroTablero,
                IsArchived = true
            });
            await ctx.SaveChangesAsync();
        }

        async Task<string> Numeros(params ReportFilter[] filtros) => string.Join(",", (await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TaskItemReportSource.SourceKey,
            Fields = new[] { "Number" },
            Filters = filtros
        })).Rows.Select(r => (string)r[0]!).Order(StringComparer.Ordinal));
        var siempre = new ReportFilter("DiasAbierta", ReportFilterOperator.GreaterThanOrEqual, new[] { "-1" });
        var hoy = DateTimeOffset.UtcNow;
        string[] fechas = [hoy.AddDays(-3).ToString("O"), hoy.ToString("O")];

        var valores = new Dictionary<string, string?[]>
        {
            ["Number"] = ["AN-1", "AN-3"],
            ["Title"] = ["Vencida", "Vencida dos"],
            ["Board"] = ["Comercial", "Comercial 2"],
            ["BoardId"] = [otroTablero.ToString()],
            ["Stage"] = ["En curso"],
            ["Priority"] = ["High"],
            ["Status"] = ["Active"],
            ["IsArchived"] = ["true"],
            ["DueDate"] = fechas,
            ["ClosedAt"] = fechas,
            ["ProjectId"] = [Guid.Empty.ToString()]
        };
        foreach (var (campo, vals) in valores)
        {
            // "Vacio" y "con valor" no aplican a fuentes nativas: el catalogo los rechaza antes de consultar.
            foreach (var op in Enum.GetValues<ReportFilterOperator>().Where(o => o is not (ReportFilterOperator.IsNull or ReportFilterOperator.IsNotNull)))
            {
                var filtro = new ReportFilter(campo, op, vals);
                Assert.True(await Numeros(siempre, filtro) is var esperado && await Numeros(filtro) == esperado, $"{campo} {op}: se esperaba [{esperado}]");
            }
        }

        Assert.Equal("AN-10,AN-2,AN-3", await Numeros(new ReportFilter("Number", ReportFilterOperator.NotEquals, new[] { "AN-1" })));
        Assert.Equal("AN-10,AN-2,AN-3", await Numeros(new ReportFilter("Title", ReportFilterOperator.NotEquals, new[] { "Vencida" })));
        Assert.Equal("AN-1,AN-10,AN-3", await Numeros(new ReportFilter("Board", ReportFilterOperator.NotEquals, new[] { "Comercial" })));
    }

    /// <summary>Dias hasta la etapa: de la creacion a la entrada en la etapa; sin fecha de entrada queda en blanco.</summary>
    [Fact]
    public async Task TaskItem_DiasHastaEtapa()
    {
        var s = await SeedAsync("Analisis Dias etapa");
        await using (var ctx = _fixture.CreateContext(s.TenantId))
        {
            await ctx.TaskItems.Where(t => t.Number == "AN-2")
                .ExecuteUpdateAsync(x => x.SetProperty(t => t.CreatedAt, t => t.ColumnEnteredAt!.Value.AddDays(-4)));
        }

        var ds = await QueryAsync(s.TenantId, new ReportQuerySpec { SourceKey = TaskItemReportSource.SourceKey, Fields = new[] { "Number", "DiasHastaEtapa" } });
        var dias = ds.Rows.ToDictionary(r => (string)r[0]!, r => r[1]);
        Assert.Equal(4m, dias["AN-2"]);
        Assert.Null(dias["AN-1"]);

        var promedio = await QueryAsync(s.TenantId, new ReportQuerySpec
        {
            SourceKey = TaskItemReportSource.SourceKey,
            Aggregates = new[] { new ReportAggregate("DiasHastaEtapa", ReportAggregateFunction.Avg) }
        });
        Assert.Equal(4m, promedio.Rows.Single().Single());
    }

    [Fact]
    public async Task Curados_Semaforo_AndTiempoPorEtapa()
    {
        var s = await SeedAsync("Analisis Curados");

        var semaforo = (CategoriasShape)await RunAsync(s.TenantId, ds =>
            new SemaforoVencimientoIndicador(ds).QueryAsync(new IndicadorContexto(new ReportContext(s.TenantId))));
        var byLabel = semaforo.Items.ToDictionary(i => i.Etiqueta, i => i.Valor);
        Assert.Equal(1m, byLabel["Vencidas"]);
        Assert.Equal(1m, byLabel["Sin fecha"]);

        var etapas = (CategoriasShape)await RunAsync(s.TenantId, ds =>
            new TiempoPorEtapaIndicador(ds).QueryAsync(new IndicadorContexto(new ReportContext(s.TenantId))));
        var enCurso = Assert.Single(etapas.Items);
        Assert.Equal("En curso", enCurso.Etiqueta);
        Assert.True(enCurso.Valor >= 9.9m, $"Promedio esperado ~10 dias, fue {enCurso.Valor}");
    }

    [Fact]
    public async Task NewSources_AreTenantIsolated()
    {
        var a = await SeedAsync("Analisis Iso A");
        var b = await SeedAsync("Analisis Iso B", nombreCliente: "Solo B");

        foreach (var (key, field) in new[]
        {
            (TerceroReportSource.SourceKey, "Nombre"),
            (TerceroNotaReportSource.SourceKey, "Tercero"),
            (WorkLogReportSource.SourceKey, "Cliente"),
            (TaskItemReportSource.SourceKey, "Cliente")
        })
        {
            var seenByB = await QueryAsync(b.TenantId, new ReportQuerySpec { SourceKey = key, Fields = new[] { field } });
            Assert.NotEmpty(seenByB.Rows);
            Assert.DoesNotContain(seenByB.Rows, r => Equals(r[0], "ACME Industrial"));
        }

        // Y el tenant A sigue viendo lo suyo.
        var seenByA = await QueryAsync(a.TenantId, new ReportQuerySpec { SourceKey = TerceroReportSource.SourceKey, Fields = new[] { "Nombre" } });
        Assert.Contains(seenByA.Rows, r => Equals(r[0], "ACME Industrial"));
    }

    // ---- Helpers ----

    private Task<ReportDataSet> QueryAsync(Guid tenantId, ReportQuerySpec spec) =>
        RunAsync(tenantId, ds => ds.QueryAsync(spec, new ReportContext(tenantId)));

    private async Task<T> RunAsync<T>(Guid tenantId, Func<IReportDataSource, Task<T>> action)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var factory = new ApplicationDbContextFactory(() => _fixture.CreateContext(tenantId));
        var tenantCtx = new TestTenantContext(tenantId);
        var native = new IReportableSource[]
        {
            new TaskItemReportSource(ctx, factory),
            new TerceroReportSource(factory),
            new TerceroNotaReportSource(factory),
            new WorkLogReportSource(factory)
        };
        var containers = new ContainerReportReader(ctx);
        var external = ExternalTestDoubles.Reader(ctx);
        var forms = new FormResponseReportReader(ctx);
        var catalog = new ReportCatalog(native, containers, external, forms, tenantCtx, ctx);
        return await action(new ReportDataSource(catalog, native, containers, external, forms, tenantCtx));
    }

    /// <summary>
    /// Por tenant: 2 terceros (uno cliente+proveedor con NIT con DV, uno sin perfil), 2 notas, un tablero
    /// con etapa "En curso", 3 tareas (vencida abierta del cliente, sin fecha en etapa hace 10 dias,
    /// terminada) y 2 registros de horas (1.5h + 1h) sobre la tarea del cliente.
    /// </summary>
    private async Task<Guid> SeedTenantRowAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
        await ctx.SaveChangesAsync();
        return tenantId;
    }

    private async Task<Seed> SeedAsync(string tenantName, string nombreCliente = "ACME Industrial")
    {
        var tenantId = await SeedTenantRowAsync(tenantName);
        var now = DateTimeOffset.UtcNow;

        await using var ctx = _fixture.CreateContext(tenantId);

        var platformUser = new PlatformUser { Email = $"an-{tenantId:N}@analisis.test", EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(platformUser);
        var tenantUser = new TenantUser { TenantId = tenantId, PlatformUserId = platformUser.Id, Email = platformUser.Email };
        ctx.TenantUsers.Add(tenantUser);

        var cliente = new Tercero
        {
            TenantId = tenantId,
            Nombre = nombreCliente,
            Tipo = TerceroTipo.Empresa,
            Perfiles = TerceroPerfil.Cliente | TerceroPerfil.Proveedor,
            IdValor = "900.123.456-7",
            Vendedor = "Laura"
        };
        var otro = new Tercero { TenantId = tenantId, Nombre = nombreCliente + " contacto", Tipo = TerceroTipo.Persona };
        ctx.Terceros.AddRange(cliente, otro);

        ctx.TerceroNotas.AddRange(
            new TerceroNota { TenantId = tenantId, TerceroId = cliente.Id, Texto = "Cierre", Accion = "Venta", Valor = 1500m },
            new TerceroNota { TenantId = tenantId, TerceroId = cliente.Id, Texto = "Seguimiento", Accion = "Llamada" });

        var board = new TaskBoard { TenantId = tenantId, Name = "Comercial", Kind = TaskBoardKind.Activities };
        ctx.TaskBoards.Add(board);
        var col = new TaskBoardColumn { TenantId = tenantId, BoardId = board.Id, Name = "En curso", SortOrder = 0 };
        ctx.TaskBoardColumns.Add(col);

        var vencida = new TaskItem
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Number = "AN-1",
            Title = "Vencida",
            Status = TaskItemStatus.Active,
            Priority = TaskPriority.Medium,
            DueDate = now.AddDays(-2),
            TerceroId = cliente.Id
        };
        var enEtapa = new TaskItem
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Number = "AN-2",
            Title = "Sin fecha",
            Status = TaskItemStatus.InProgress,
            Priority = TaskPriority.Medium,
            BoardId = board.Id,
            ColumnId = col.Id,
            ColumnEnteredAt = now.AddDays(-10)
        };
        var terminada = new TaskItem
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Number = "AN-3",
            Title = "Lista",
            Status = TaskItemStatus.Done,
            Priority = TaskPriority.Medium,
            DueDate = now.AddDays(-5),
            ClosedAt = now.AddDays(-1)
        };
        ctx.TaskItems.AddRange(vencida, enEtapa, terminada);

        ctx.TaskWorkLogs.AddRange(
            new TaskWorkLog { TenantId = tenantId, TaskItemId = vencida.Id, TenantUserId = tenantUser.Id, Seconds = 5400, LoggedAt = now },
            new TaskWorkLog { TenantId = tenantId, TaskItemId = vencida.Id, TenantUserId = tenantUser.Id, Seconds = 3600, LoggedAt = now });

        await ctx.SaveChangesAsync();
        return new Seed(tenantId);
    }

    private sealed record Seed(Guid TenantId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class AnalisisSourcesTests_Postgres
    : AnalisisSourcesTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public AnalisisSourcesTests_Postgres(PostgresTenantIsolationFixture fixture) : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class AnalisisSourcesTests_SqlServer
    : AnalisisSourcesTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public AnalisisSourcesTests_SqlServer(SqlServerTenantIsolationFixture fixture) : base(fixture)
    {
    }
}
