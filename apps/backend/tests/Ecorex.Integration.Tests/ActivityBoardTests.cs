using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Tests de integracion de los tableros de actividades unificados (ADR-0020) en matriz
/// dual PostgreSQL / SQL Server, reutilizando los fixtures de TenantIsolation. Cubre:
/// creacion de tablero Activities con code PRY autogenerado y columnas default, quick-create
/// que cuelga la tarea con consecutivo T unico, filtros combinables del detalle (columna,
/// asignado encargado-O-assignment, tag, fecha hoy) con contadores por alcance, transicion
/// oportunista a Done al mover a columna IsDone (y movimiento sin cambio cuando la maquina
/// no lo permite), progreso por checklist y aislamiento cross-tenant.
/// </summary>
public abstract class ActivityBoardTestsBase
{
    private readonly TenantIsolationDbFixture _fixture;

    protected ActivityBoardTestsBase(TenantIsolationDbFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task CreateBoard_AutogeneratesCode_AndSeedsDefaultColumns()
    {
        var seed = await SeedTenantAsync("Boards Codigo");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var service = BuildBoardService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId));

        var first = await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Comercial - Infraestructura",
                Description: "Tablero demo", DueDate: DateTimeOffset.UtcNow.AddDays(8)),
            seed.PlatformUserId, "Tester");
        Assert.True(first.IsOk, first.Error);
        Assert.Equal("PRY-0001", first.Value!.Code);
        Assert.Equal(TaskBoardStatus.InProgress, first.Value.Status);

        // Columnas default del prototipo, la ultima IsDone.
        var columns = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == first.Value.Id)
            .OrderBy(c => c.SortOrder)
            .ToListAsync();
        Assert.Equal(new[] { "Por hacer", "En progreso", "En revision", "Completado" },
            columns.Select(c => c.Name).ToArray());
        Assert.Equal(new[] { false, false, false, true }, columns.Select(c => c.IsDone).ToArray());

        // El consecutivo avanza y el tablero queda Kind = Activities (no toca el CRM legacy).
        var second = await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Segundo tablero"), seed.PlatformUserId, "Tester");
        Assert.True(second.IsOk, second.Error);
        Assert.Equal("PRY-0002", second.Value!.Code);
        var kinds = await ctx.TaskBoards.AsNoTracking().Select(b => b.Kind).Distinct().ToListAsync();
        Assert.Equal(new[] { TaskBoardKind.Activities }, kinds);

        // Codigo explicito y codigo duplicado.
        var custom = await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Con codigo", Code: "PRY-9999"), seed.PlatformUserId, "Tester");
        Assert.Equal("PRY-9999", custom.Value!.Code);
        var duplicate = await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Duplicado", Code: "PRY-9999"), seed.PlatformUserId, "Tester");
        Assert.Equal(TaskCoreStatus.Invalid, duplicate.Status);
    }

    [Fact]
    public async Task CreateBoard_SkipsCodesAlreadyTaken_WhenSequenceIsBehind()
    {
        // Caso tenant clonado: tableros PRY-#### copiados sin mover el consecutivo (seguia en 1).
        // Antes el alta chocaba con el indice unico, revertia el consecutivo y quedaba atascada.
        var seed = await SeedTenantAsync("Boards Codigo Atrasado");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var service = BuildBoardService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId));

        Assert.True((await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Clonado 1", Code: "PRY-0001"), seed.PlatformUserId, "Tester")).IsOk);
        Assert.True((await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Clonado 3", Code: "PRY-0003"), seed.PlatformUserId, "Tester")).IsOk);

        var a = await service.CreateBoardAsync(
            new CreateActivityBoardRequest("GENERAL"), seed.PlatformUserId, "Tester");
        Assert.True(a.IsOk, a.Error);
        Assert.Equal("PRY-0002", a.Value!.Code);

        var b = await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Otro"), seed.PlatformUserId, "Tester");
        Assert.True(b.IsOk, b.Error);
        Assert.Equal("PRY-0004", b.Value!.Code);

        // El consecutivo quedo re-sincronizado despues de los saltos.
        var next = await new SequenceService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId))
            .PeekAsync(ActivityBoardService.SequenceCode);
        Assert.Equal(5L, next);
    }

    [Fact]
    public async Task QuickCreate_HangsTaskOnBoardColumn_WithUniqueConsecutive()
    {
        var seed = await SeedTenantAsync("Boards QuickCreate");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var service = BuildBoardService(ctx, tenantContext);

        var board = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Tablero quick"), seed.PlatformUserId, "Tester")).Value!;
        var firstColumn = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == board.Id).OrderBy(c => c.SortOrder).FirstAsync();

        var t1 = await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, firstColumn.Id, "Cotizar equipos de red",
            Priority: TaskPriority.High, AssigneeTenantUserId: seed.OwnerUserId,
            DueDate: DateTimeOffset.UtcNow.AddDays(3)), seed.PlatformUserId, "Tester");
        var t2 = await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, firstColumn.Id, "Migrar formulario a EAV"), seed.PlatformUserId, "Tester");
        Assert.True(t1.IsOk, t1.Error);
        Assert.True(t2.IsOk, t2.Error);

        // Consecutivo T unico y correlativo, misma secuencia que CreateAsync.
        Assert.Equal("T00001", t1.Value!.Item.Number);
        Assert.Equal("T00002", t2.Value!.Item.Number);

        // Colgadas del tablero/columna con orden incremental.
        Assert.Equal(board.Id, t1.Value.Item.BoardId);
        Assert.Equal(firstColumn.Id, t1.Value.Item.ColumnId);
        var rows = await ctx.TaskItems.AsNoTracking()
            .Where(t => t.BoardId == board.Id)
            .OrderBy(t => t.BoardSortOrder)
            .ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { 0, 1 }, rows.Select(r => r.BoardSortOrder).ToArray());

        // Columna de otro tablero -> Invalid (coherencia ColumnId/BoardId).
        var otherBoard = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Otro"), seed.PlatformUserId, "Tester")).Value!;
        var wrongColumn = await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            otherBoard.Id, firstColumn.Id, "Columna ajena"), seed.PlatformUserId, "Tester");
        Assert.Equal(TaskCoreStatus.Invalid, wrongColumn.Status);
    }

    [Fact]
    public async Task BoardDetail_CombinableFilters_AndScopeCounters()
    {
        var seed = await SeedTenantAsync("Boards Filtros");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var service = BuildBoardService(ctx, tenantContext);
        var tasks = BuildTaskService(ctx, tenantContext);

        var board = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Tablero filtros"), seed.PlatformUserId, "Tester")).Value!;
        var columns = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == board.Id).OrderBy(c => c.SortOrder).ToListAsync();
        var today = DateTimeOffset.UtcNow;

        // t1: encargado OWNER, tag, vence HOY, columna 0.
        var tag = (await tasks.CreateTagAsync("Infraestructura", "#3b82f6")).Value!;
        var t1 = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, columns[0].Id, "T1 del owner", AssigneeTenantUserId: seed.OwnerUserId,
            DueDate: today, TagIds: [tag.Id]), seed.PlatformUserId, "Tester")).Value!;
        // t2: encargado OTRO usuario, pero el OWNER va de asignado M:N; columna 1, vence en 5 dias.
        var t2 = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, columns[1].Id, "T2 con owner asignado", AssigneeTenantUserId: seed.SecondUserId,
            DueDate: today.AddDays(5)), seed.PlatformUserId, "Tester")).Value!;
        Assert.True((await tasks.AddAssigneeAsync(t2.Item.Id, seed.OwnerUserId, seed.PlatformUserId, "Tester")).IsOk);
        // t3: SIN encargado y SIN asignados, columna 0, sin fecha.
        var t3 = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, columns[0].Id, "T3 sin asignar"), seed.PlatformUserId, "Tester")).Value!;
        // t4: encargado OTRO usuario, columna 2.
        var t4 = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, columns[2].Id, "T4 de otro", AssigneeTenantUserId: seed.SecondUserId),
            seed.PlatformUserId, "Tester")).Value!;

        // Sin filtros: 4 tarjetas y contadores team 4 / mine(owner) 2 / unassigned 1.
        var all = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(CurrentTenantUserId: seed.OwnerUserId));
        Assert.True(all.IsOk, all.Error);
        Assert.Equal(4, all.Value!.Columns.Sum(c => c.Cards.Count));
        Assert.Equal(new ActivityScopeCountersDto(4, 2, 1, 0), all.Value.ScopeCounters);

        // Filtro por columna.
        var byColumn = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(ColumnIds: [columns[0].Id], CurrentTenantUserId: seed.OwnerUserId));
        Assert.Equal(new[] { "T1 del owner", "T3 sin asignar" },
            byColumn.Value!.Columns.SelectMany(c => c.Cards).Select(c => c.Title).OrderBy(t => t).ToArray());

        // Filtro por asignado: matchea encargado (t1) Y asignacion M:N (t2).
        var byAssignee = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(AssigneeTenantUserIds: [seed.OwnerUserId], CurrentTenantUserId: seed.OwnerUserId));
        Assert.Equal(new[] { t1.Item.Id, t2.Item.Id }.OrderBy(id => id).ToArray(),
            byAssignee.Value!.Columns.SelectMany(c => c.Cards).Select(c => c.Id).OrderBy(id => id).ToArray());

        // Filtro por tag.
        var byTag = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(TagIds: [tag.Id], CurrentTenantUserId: seed.OwnerUserId));
        var tagCard = Assert.Single(byTag.Value!.Columns.SelectMany(c => c.Cards));
        Assert.Equal(t1.Item.Id, tagCard.Id);
        Assert.Equal("Infraestructura", Assert.Single(tagCard.Tags).Name);

        // Filtro fecha limite HOY (corte de dia UTC).
        var byToday = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(Due: ActivityDueFilter.Today, CurrentTenantUserId: seed.OwnerUserId));
        var todayCard = Assert.Single(byToday.Value!.Columns.SelectMany(c => c.Cards));
        Assert.Equal(t1.Item.Id, todayCard.Id);
        // ... y los contadores de alcance respetan los filtros aplicados.
        Assert.Equal(new ActivityScopeCountersDto(1, 1, 0, 0), byToday.Value.ScopeCounters);

        // Alcances: mine trae t1 (encargado) y t2 (asignado); unassigned trae t3.
        var mine = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(Scope: ActivityBoardScope.Mine, CurrentTenantUserId: seed.OwnerUserId));
        Assert.Equal(new[] { t1.Item.Id, t2.Item.Id }.OrderBy(id => id).ToArray(),
            mine.Value!.Columns.SelectMany(c => c.Cards).Select(c => c.Id).OrderBy(id => id).ToArray());
        var unassigned = await service.GetBoardDetailAsync(board.Id,
            new ActivityBoardDetailFilter(Scope: ActivityBoardScope.Unassigned));
        Assert.Equal(t3.Item.Id, Assert.Single(unassigned.Value!.Columns.SelectMany(c => c.Cards)).Id);

        // Filtros combinables AND: columna 0 + asignado owner = solo t1.
        var combined = await service.GetBoardDetailAsync(board.Id, new ActivityBoardDetailFilter(
            ColumnIds: [columns[0].Id], AssigneeTenantUserIds: [seed.OwnerUserId],
            CurrentTenantUserId: seed.OwnerUserId));
        Assert.Equal(t1.Item.Id, Assert.Single(combined.Value!.Columns.SelectMany(c => c.Cards)).Id);
        _ = t4; // t4 solo aporta al conteo del equipo
    }

    [Fact]
    public async Task MoveTask_ToDoneColumn_CompletesStatusOnlyWhenMachineAllows()
    {
        var seed = await SeedTenantAsync("Boards MoveTask");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var service = BuildBoardService(ctx, tenantContext);

        var board = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Tablero move"), seed.PlatformUserId, "Tester")).Value!;
        var columns = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == board.Id).OrderBy(c => c.SortOrder).ToListAsync();
        var doneColumn = columns.Single(c => c.IsDone);

        // Caso 1: tarea ACTIVA (nace asignada) -> Active -> Done es transicion valida.
        var active = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, columns[0].Id, "Tarea activa", AssigneeTenantUserId: seed.OwnerUserId),
            seed.PlatformUserId, "Tester")).Value!;
        Assert.Equal(TaskItemStatus.Active, active.Item.Status);
        var moved = await service.MoveTaskAsync(active.Item.Id, doneColumn.Id, 0, seed.PlatformUserId, "Tester", closeReason: "NEGOCIO GANADO");
        Assert.True(moved.IsOk, moved.Error);
        Assert.True(moved.Value!.StatusChangedToDone);
        Assert.Equal(TaskItemStatus.Done, moved.Value.Status);
        Assert.Null(moved.Value.StatusNote);

        // Caso 2: tarea PENDING -> Pending -> Done NO esta permitida: la tarjeta se mueve
        // igual, el estado queda intacto y el resultado lo reporta (no rompe).
        var pending = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, columns[0].Id, "Tarea pendiente"), seed.PlatformUserId, "Tester")).Value!;
        Assert.Equal(TaskItemStatus.Pending, pending.Item.Status);
        var movedPending = await service.MoveTaskAsync(pending.Item.Id, doneColumn.Id, 1, seed.PlatformUserId, "Tester");
        Assert.True(movedPending.IsOk, movedPending.Error);
        Assert.False(movedPending.Value!.StatusChangedToDone);
        Assert.Equal(TaskItemStatus.Pending, movedPending.Value.Status);
        Assert.NotNull(movedPending.Value.StatusNote);

        // Ambas tarjetas quedaron en la columna final; la actividad registro el movimiento.
        var inDone = await ctx.TaskItems.AsNoTracking()
            .Where(t => t.ColumnId == doneColumn.Id).CountAsync();
        Assert.Equal(2, inDone);
        var texts = await ctx.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == active.Item.Id).Select(a => a.Text).ToListAsync();
        Assert.Contains(texts, t => t.StartsWith("movio la tarea a la columna"));
        Assert.Contains(texts, t => t.Contains("cambio el estado de Active a Done"));

        // La tarjeta en la columna de cierre trae el concepto (se pinta en el tablero); la que se cerro sin
        // concepto no trae nada.
        var detail = await service.GetBoardDetailAsync(board.Id, new ActivityBoardDetailFilter(CurrentTenantUserId: seed.OwnerUserId));
        Assert.True(detail.IsOk, detail.Error);
        var doneCards = detail.Value!.Columns.Single(c => c.IsDone).Cards;
        Assert.Equal("NEGOCIO GANADO", doneCards.Single(c => c.Id == active.Item.Id).CloseReason);
        Assert.Null(doneCards.Single(c => c.Id == pending.Item.Id).CloseReason);

        // Columna de otro tablero -> Invalid.
        var otherBoard = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Otro board"), seed.PlatformUserId, "Tester")).Value!;
        var foreignColumn = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == otherBoard.Id).OrderBy(c => c.SortOrder).FirstAsync();
        var wrong = await service.MoveTaskAsync(active.Item.Id, foreignColumn.Id, 0, seed.PlatformUserId, "Tester");
        Assert.Equal(TaskCoreStatus.Invalid, wrong.Status);
    }

    [Fact]
    public async Task ChecklistToggle_UpdatesCardAndBoardProgress()
    {
        var seed = await SeedTenantAsync("Boards Checklist");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var service = BuildBoardService(ctx, tenantContext);
        var tasks = BuildTaskService(ctx, tenantContext);

        var board = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Tablero checklist"), seed.PlatformUserId, "Tester")).Value!;
        var firstColumn = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == board.Id).OrderBy(c => c.SortOrder).FirstAsync();
        var task = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, firstColumn.Id, "Con checklist"), seed.PlatformUserId, "Tester")).Value!;

        var i1 = (await tasks.AddChecklistItemAsync(task.Item.Id, "Pedir cotizaciones", seed.PlatformUserId, "Tester")).Value!;
        var i2 = (await tasks.AddChecklistItemAsync(task.Item.Id, "Comparar proveedores", seed.PlatformUserId, "Tester")).Value!;
        Assert.Equal(new[] { 0, 1 }, new[] { i1.SortOrder, i2.SortOrder });

        // Toggle del primero: progreso de tarjeta 1/2 (50%) y del indice 50% (via checklist).
        var toggled = await tasks.ToggleChecklistItemAsync(i1.Id, true, seed.OwnerUserId, seed.PlatformUserId, "Tester");
        Assert.True(toggled.IsOk, toggled.Error);
        Assert.True(toggled.Value!.IsCompleted);
        Assert.NotNull(toggled.Value.CompletedAt);
        Assert.Equal(seed.OwnerUserId, toggled.Value.CompletedByTenantUserId);

        var detail = await service.GetBoardDetailAsync(board.Id, new ActivityBoardDetailFilter());
        var card = Assert.Single(detail.Value!.Columns.SelectMany(c => c.Cards));
        Assert.Equal((1, 2, 50), (card.ChecklistDone, card.ChecklistTotal, card.ChecklistPct));

        var index = await service.ListBoardsAsync(new ActivityBoardIndexFilter());
        var boardRow = Assert.Single(index.Boards, b => b.Id == board.Id);
        Assert.Equal(50, boardRow.ProgressPct);

        // Completar la tarea via actividad quedo trazada.
        var activityTexts = await ctx.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == task.Item.Id).Select(a => a.Text).ToListAsync();
        Assert.Contains(activityTexts, t => t.Contains("completo el item de checklist"));

        // Destoggle: vuelve a 0/2 y limpia el rastro de completado.
        var untoggled = await tasks.ToggleChecklistItemAsync(i1.Id, false, null, seed.PlatformUserId, "Tester");
        Assert.False(untoggled.Value!.IsCompleted);
        Assert.Null(untoggled.Value.CompletedAt);
        Assert.Null(untoggled.Value.CompletedByTenantUserId);
    }

    [Fact]
    public async Task Boards_Checklists_Assignments_AreIsolatedBetweenTenants()
    {
        var seedA = await SeedTenantAsync("Boards Tenant A");
        var seedB = await SeedTenantAsync("Boards Tenant B");

        Guid boardId, taskId;
        await using (var ctxA = _fixture.CreateContext(seedA.TenantId))
        {
            var tenantContextA = new TestTenantContext(seedA.TenantId, seedA.PlatformUserId);
            var serviceA = BuildBoardService(ctxA, tenantContextA);
            var tasksA = BuildTaskService(ctxA, tenantContextA);
            var board = (await serviceA.CreateBoardAsync(
                new CreateActivityBoardRequest("Privado de A"), seedA.PlatformUserId, "Tester")).Value!;
            var column = await ctxA.TaskBoardColumns.AsNoTracking()
                .Where(c => c.BoardId == board.Id).OrderBy(c => c.SortOrder).FirstAsync();
            var task = (await serviceA.QuickCreateTaskAsync(new QuickCreateTaskRequest(
                board.Id, column.Id, "Tarea privada de A"), seedA.PlatformUserId, "Tester")).Value!;
            boardId = board.Id;
            taskId = task.Item.Id;
            Assert.True((await tasksA.AddChecklistItemAsync(taskId, "Item privado", seedA.PlatformUserId, "Tester")).IsOk);
            Assert.True((await tasksA.AddAssigneeAsync(taskId, seedA.OwnerUserId, seedA.PlatformUserId, "Tester")).IsOk);
        }

        // El tenant B no ve NADA de A: ni el indice, ni el detalle por id, ni las tablas.
        await using (var ctxB = _fixture.CreateContext(seedB.TenantId))
        {
            var tenantContextB = new TestTenantContext(seedB.TenantId, seedB.PlatformUserId);
            var serviceB = BuildBoardService(ctxB, tenantContextB);
            var index = await serviceB.ListBoardsAsync(new ActivityBoardIndexFilter(IncludeArchived: true));
            Assert.Empty(index.Boards);
            Assert.Equal(0, index.Kpis.TotalBoards);
            var detail = await serviceB.GetBoardDetailAsync(boardId, new ActivityBoardDetailFilter());
            Assert.Equal(TaskCoreStatus.NotFound, detail.Status);
            Assert.Empty(await ctxB.TaskBoards.ToListAsync());
            Assert.Empty(await ctxB.TaskItemChecklistItems.ToListAsync());
            Assert.Empty(await ctxB.TaskItemAssignments.ToListAsync());
            // Y tampoco puede operar sobre ellas.
            var move = await serviceB.MoveTaskAsync(taskId, Guid.CreateVersion7(), 0, seedB.PlatformUserId, "Tester");
            Assert.Equal(TaskCoreStatus.NotFound, move.Status);
        }

        // El tenant A si ve lo suyo.
        await using (var ctxA = _fixture.CreateContext(seedA.TenantId))
        {
            Assert.Single(await ctxA.TaskBoards.Where(b => b.Id == boardId).ToListAsync());
            Assert.Single(await ctxA.TaskItemChecklistItems.ToListAsync());
            Assert.Single(await ctxA.TaskItemAssignments.ToListAsync());
        }
    }

    // Restriccion de visibilidad por usuario (ADR-0117): vacio = todos; con usuarios solo esos (mas bypass
    // Owner/Admin via CanSeeRestricted). Se oculta del indice Y se bloquea el acceso directo al detalle.
    [Fact]
    public async Task Restricted_board_hides_from_others_and_blocks_direct_access()
    {
        var seed = await SeedTenantAsync("Boards Restringidos");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var service = BuildBoardService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId));

        // Tablero restringido al OWNER + tablero sin restriccion (para todos).
        var restricted = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Restringido", AllowedUserIds: new[] { seed.OwnerUserId }),
            seed.PlatformUserId, "Tester")).Value!;
        var open = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Abierto"), seed.PlatformUserId, "Tester")).Value!;

        // (a) El owner (en la lista) ve AMBOS; el restringido trae su AllowedUserIds.
        var forOwner = await service.ListBoardsAsync(new ActivityBoardIndexFilter(CurrentTenantUserId: seed.OwnerUserId));
        Assert.Contains(forOwner.Boards, b => b.Id == restricted.Id);
        Assert.Contains(forOwner.Boards, b => b.Id == open.Id);
        Assert.Contains(seed.OwnerUserId, forOwner.Boards.First(b => b.Id == restricted.Id).AllowedUserIds!);

        // (b) El segundo usuario (NO en la lista, sin bypass) SOLO ve el abierto.
        var forSecond = await service.ListBoardsAsync(new ActivityBoardIndexFilter(CurrentTenantUserId: seed.SecondUserId));
        Assert.DoesNotContain(forSecond.Boards, b => b.Id == restricted.Id);
        Assert.Contains(forSecond.Boards, b => b.Id == open.Id);

        // (c) Con bypass (Owner/Admin) ve AMBOS aunque no este en la lista.
        var forSecondAdmin = await service.ListBoardsAsync(
            new ActivityBoardIndexFilter(CurrentTenantUserId: seed.SecondUserId, CanSeeRestricted: true));
        Assert.Contains(forSecondAdmin.Boards, b => b.Id == restricted.Id);

        // (d) Acceso directo al detalle: el segundo es NEGADO; el owner y el bypass SI acceden.
        Assert.False((await service.GetBoardDetailAsync(restricted.Id,
            new ActivityBoardDetailFilter(CurrentTenantUserId: seed.SecondUserId))).IsOk);
        Assert.True((await service.GetBoardDetailAsync(restricted.Id,
            new ActivityBoardDetailFilter(CurrentTenantUserId: seed.OwnerUserId))).IsOk);
        Assert.True((await service.GetBoardDetailAsync(restricted.Id,
            new ActivityBoardDetailFilter(CurrentTenantUserId: seed.SecondUserId, CanSeeRestricted: true))).IsOk);

        // (e) Quitar la restriccion (lista vacia) -> el segundo YA lo ve.
        var upd = await service.UpdateBoardAsync(restricted.Id,
            new UpdateActivityBoardRequest("Restringido", null, null, TaskBoardStatus.InProgress, null, false,
                AllowedUserIds: new List<Guid>()),
            seed.PlatformUserId, "Tester");
        Assert.True(upd.IsOk, upd.Error);
        var afterClear = await service.ListBoardsAsync(new ActivityBoardIndexFilter(CurrentTenantUserId: seed.SecondUserId));
        Assert.Contains(afterClear.Boards, b => b.Id == restricted.Id);
    }

    // Borrar un ESTADO del tablero (TaskBoardService.DeleteColumnAsync): bloquea con tarjetas activas,
    // pero si solo quedan ARCHIVADAS las reubica a otro estado (FK ColumnId es Restrict en ambos modelos)
    // y entonces si borra. Antes esto reventaba el SaveChanges porque el guard solo miraba TaskCards.
    [Fact]
    public async Task DeleteColumn_RelocatesArchivedTasks_ButBlocksWhenActiveRemain()
    {
        var seed = await SeedTenantAsync("Boards DeleteColumn");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantContext = new TestTenantContext(seed.TenantId, seed.PlatformUserId);
        var service = BuildBoardService(ctx, tenantContext);
        var columnsSvc = BuildColumnService(ctx, tenantContext);

        var board = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Tablero borrar estado"), seed.PlatformUserId, "Tester")).Value!;
        var columns = await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == board.Id).OrderBy(c => c.SortOrder).ToListAsync();
        var doneColumn = columns.Single(c => c.IsDone);

        // Una tarea ARCHIVADA (cerrada) vive en el estado de cierre: es la que colgaba el borrado.
        var archived = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, doneColumn.Id, "Tarea cerrada", AssigneeTenantUserId: seed.OwnerUserId),
            seed.PlatformUserId, "Tester")).Value!;
        var archivedRow = await ctx.TaskItems.FirstAsync(t => t.Id == archived.Item.Id);
        archivedRow.IsArchived = true;
        await ctx.SaveChangesAsync();

        // (a) Con una tarea ACTIVA en el estado no se puede borrar.
        var active = (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(
            board.Id, doneColumn.Id, "Tarea viva", AssigneeTenantUserId: seed.OwnerUserId),
            seed.PlatformUserId, "Tester")).Value!;
        Assert.False(await columnsSvc.DeleteColumnAsync(doneColumn.Id, seed.PlatformUserId));
        Assert.True(await ctx.TaskBoardColumns.AnyAsync(c => c.Id == doneColumn.Id));

        // (b) Sin activas (archivamos la viva), el borrado reubica las archivadas y elimina el estado.
        var activeRow = await ctx.TaskItems.FirstAsync(t => t.Id == active.Item.Id);
        activeRow.IsArchived = true;
        await ctx.SaveChangesAsync();
        // Pre-chequeo: ambas deben estar archivadas y aun en doneColumn antes de borrar.
        var preState = await ctx.TaskItems.AsNoTracking()
            .Where(t => t.Id == archived.Item.Id || t.Id == active.Item.Id)
            .Select(t => new { t.Id, t.IsArchived, t.ColumnId }).ToListAsync();
        Assert.All(preState, s => Assert.True(s.IsArchived && s.ColumnId == doneColumn.Id,
            $"pre-delete inesperado: arch={s.IsArchived} col={(s.ColumnId?.ToString() ?? "NULL")} (done={doneColumn.Id})"));
        Assert.True(await columnsSvc.DeleteColumnAsync(doneColumn.Id, seed.PlatformUserId));
        Assert.False(await ctx.TaskBoardColumns.AnyAsync(c => c.Id == doneColumn.Id));

        // Las tarjetas archivadas sobrevivieron, siguen archivadas y reubicadas a OTRO estado del tablero
        // (nunca quedan con ColumnId null ni apuntando al estado borrado).
        var survivors = await ctx.TaskItems.AsNoTracking()
            .Where(t => t.Id == archived.Item.Id || t.Id == active.Item.Id).ToListAsync();
        Assert.Equal(2, survivors.Count);
        var validDests = columns.Where(c => c.Id != doneColumn.Id).Select(c => c.Id).ToHashSet();
        foreach (var t in survivors)
        {
            Assert.True(t.IsArchived);
            Assert.True(t.ColumnId is Guid cid && validDests.Contains(cid),
                $"ColumnId inesperado: {(t.ColumnId?.ToString() ?? "NULL")} (doneColumn={doneColumn.Id})");
        }
    }

    // Mover una tarea creada por error en un tablero equivocado: pasa con sus subtareas, conserva numero y
    // estado, y los campos que el destino no tiene quedan escritos en la bitacora.
    [Fact]
    public async Task MoveTaskToBoard_CarriesSubtasks_AndLogsFieldsMissingInTarget()
    {
        var seed = await SeedTenantAsync("Boards MoverTablero");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var service = BuildBoardService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId));
        var (from, fromCols) = await CreateBoardAsync(ctx, service, seed, "Origen");
        var (to, toCols) = await CreateBoardAsync(ctx, service, seed, "Destino");

        // "comun" existe en ambos tableros; "solo_origen" no existe en el destino.
        ctx.TaskFieldDefinitions.AddRange(
            new TaskFieldDefinition { TenantId = seed.TenantId, BoardId = from, FieldKey = "comun", Label = "Campo comun" },
            new TaskFieldDefinition { TenantId = seed.TenantId, BoardId = from, FieldKey = "solo_origen", Label = "Solo origen" },
            new TaskFieldDefinition { TenantId = seed.TenantId, BoardId = to, FieldKey = "comun", Label = "Campo comun" });
        await ctx.SaveChangesAsync();

        var task = await QuickAsync(service, seed, from, fromCols[0].Id, "Mal ubicada");
        var openSub = await QuickAsync(service, seed, from, fromCols[0].Id, "Sub abierta");
        var doneSub = await QuickAsync(service, seed, from, fromCols[0].Id, "Sub terminada");
        var elsewhere = await QuickAsync(service, seed, to, toCols[1].Id, "Hija en otro tablero");
        var outsider = await QuickAsync(service, seed, from, fromCols[0].Id, "Ajena");
        (await ctx.TaskItems.FirstAsync(t => t.Id == task.Id)).CustomFieldsJson = "{\"comun\":\"A\",\"solo_origen\":\"Valor B\"}";
        (await ctx.TaskItems.FirstAsync(t => t.Id == openSub.Id)).ParentId = task.Id;
        var doneRow = await ctx.TaskItems.FirstAsync(t => t.Id == doneSub.Id);
        doneRow.ParentId = task.Id;
        doneRow.Status = TaskItemStatus.Done;
        (await ctx.TaskItems.FirstAsync(t => t.Id == elsewhere.Id)).ParentId = task.Id;
        await ctx.SaveChangesAsync();

        // Opciones: solo el destino, sin columnas de cierre, con el campo que se pierde y 2 subtareas.
        var options = (await service.GetMoveBoardOptionsAsync(task.Id, seed.PlatformUserId)).Value!;
        var target = Assert.Single(options.Targets);
        Assert.Equal(to, target.BoardId);
        Assert.DoesNotContain(target.Columns, c => c.Id == toCols.Single(x => x.IsDone).Id);
        Assert.Equal(new[] { "Solo origen" }, target.FieldsLost.ToArray());
        Assert.Equal(2, options.SubtaskCount);
        Assert.False(options.FlowRunning);

        var moved = await service.MoveTaskToBoardAsync(task.Id, to, toCols[1].Id, seed.PlatformUserId, "Tester");
        Assert.True(moved.IsOk, moved.Error);

        await using var check = _fixture.CreateContext(seed.TenantId);
        var rows = await check.TaskItems.AsNoTracking().ToDictionaryAsync(t => t.Id);
        Assert.Equal((to, toCols[1].Id), (rows[task.Id].BoardId!.Value, rows[task.Id].ColumnId!.Value));
        Assert.Equal(task.Number, rows[task.Id].Number);
        Assert.Equal(task.Status, rows[task.Id].Status);
        Assert.NotNull(rows[task.Id].ColumnEnteredAt);
        Assert.Equal((to, toCols[1].Id), (rows[openSub.Id].BoardId!.Value, rows[openSub.Id].ColumnId!.Value));
        Assert.Equal((to, toCols.Single(c => c.IsDone).Id), (rows[doneSub.Id].BoardId!.Value, rows[doneSub.Id].ColumnId!.Value));
        Assert.Equal((from, fromCols[0].Id), (rows[outsider.Id].BoardId!.Value, rows[outsider.Id].ColumnId!.Value));
        // Quedan al final de la columna, sin chocar con la que ya estaba.
        Assert.True(rows[task.Id].BoardSortOrder > rows[elsewhere.Id].BoardSortOrder);
        Assert.True(rows[openSub.Id].BoardSortOrder > rows[task.Id].BoardSortOrder);

        var log = await check.TaskItemActivities.AsNoTracking()
            .Where(a => a.TaskItemId == task.Id).Select(a => a.Text).ToListAsync();
        var entry = Assert.Single(log, t => t.StartsWith("movio la tarea del tablero 'Origen'"));
        Assert.Contains("al tablero 'Destino'", entry);
        Assert.Contains("Solo origen: Valor B", entry);
        Assert.DoesNotContain("Campo comun", entry);
    }

    [Fact]
    public async Task MoveTaskToBoard_RejectsInvalidDestinations()
    {
        var seed = await SeedTenantAsync("Boards MoverTablero Reglas");
        var other = await SeedTenantAsync("Boards MoverTablero Ajeno");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var service = BuildBoardService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId));
        var (from, fromCols) = await CreateBoardAsync(ctx, service, seed, "Origen");
        var (to, toCols) = await CreateBoardAsync(ctx, service, seed, "Destino");
        var task = await QuickAsync(service, seed, from, fromCols[0].Id, "Tarea");

        // Tablero restringido a OTRO usuario: no se ofrece ni se acepta; Admin si puede.
        var hidden = (await service.CreateBoardAsync(
            new CreateActivityBoardRequest("Oculto", AllowedUserIds: new[] { seed.SecondUserId }),
            seed.PlatformUserId, "Tester")).Value!.Id;
        // Tablero de OTRO tenant: invisible por el filtro global.
        Guid foreign;
        await using (var otherCtx = _fixture.CreateContext(other.TenantId))
        {
            foreign = (await CreateBoardAsync(otherCtx,
                BuildBoardService(otherCtx, new TestTenantContext(other.TenantId, other.PlatformUserId)), other, "Ajeno")).Id;
        }

        async Task<TaskCoreStatus> MoveAsync(Guid boardId, Guid? columnId)
            => (await service.MoveTaskToBoardAsync(task.Id, boardId, columnId, seed.PlatformUserId, "Tester")).Status;

        Assert.DoesNotContain((await service.GetMoveBoardOptionsAsync(task.Id, seed.PlatformUserId)).Value!.Targets, t => t.BoardId == hidden);
        Assert.Equal(TaskCoreStatus.NotFound, await MoveAsync(hidden, null));
        Assert.Equal(TaskCoreStatus.NotFound, await MoveAsync(foreign, null));
        Assert.Equal(TaskCoreStatus.Invalid, await MoveAsync(from, null));
        Assert.Equal(TaskCoreStatus.Invalid, await MoveAsync(to, fromCols[0].Id));
        Assert.Equal(TaskCoreStatus.Invalid, await MoveAsync(to, toCols.Single(c => c.IsDone).Id));

        var row = await ctx.TaskItems.FirstAsync(t => t.Id == task.Id);
        row.Status = TaskItemStatus.Closed;
        await ctx.SaveChangesAsync();
        Assert.Equal(TaskCoreStatus.Invalid, await MoveAsync(to, null));
        row.Status = TaskItemStatus.Active;
        (await ctx.TenantUsers.FirstAsync(u => u.Id == seed.OwnerUserId)).TenantRole = TenantRole.Admin;
        await ctx.SaveChangesAsync();
        Assert.Equal(TaskCoreStatus.Ok, await MoveAsync(hidden, null));
    }

    [Fact]
    public async Task Search_BySourceTaskNumber_FindsDescendantsOnBoard_AndCardContextShowsOrigin()
    {
        var seed = await SeedTenantAsync("Boards Buscar Origen");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var service = BuildBoardService(ctx, new TestTenantContext(seed.TenantId, seed.PlatformUserId));
        var (quotes, quoteCols) = await CreateBoardAsync(ctx, service, seed, "Comercial");
        var (orders, orderCols) = await CreateBoardAsync(ctx, service, seed, "Ordenes");

        // Cotizacion (T00001, archivada) -> intermedia (T00002) -> orden de trabajo (T00003); T00004 no tiene relacion.
        var quote = await QuickAsync(service, seed, quotes, quoteCols[0].Id, "Cotizacion");
        var middle = await QuickAsync(service, seed, quotes, quoteCols[0].Id, "Intermedia");
        var order = await QuickAsync(service, seed, orders, orderCols[0].Id, "Orden");
        var other = await QuickAsync(service, seed, orders, orderCols[0].Id, "Ajena");
        var rows = await ctx.TaskItems.Where(t => t.BoardId == quotes || t.BoardId == orders).ToDictionaryAsync(t => t.Id);
        rows[quote.Id].IsArchived = true;
        rows[quote.Id].RequesterName = "INGENIO DEL CAUCA";
        rows[quote.Id].RequesterPhone = "3001112233";
        rows[middle.Id].SourceTaskId = quote.Id;
        rows[order.Id].ParentId = middle.Id;
        await ctx.SaveChangesAsync();

        async Task<Guid[]> FindAsync(string text)
            => (await service.GetBoardDetailAsync(orders, new ActivityBoardDetailFilter(Text: text)))
                .Value!.Columns.SelectMany(c => c.Cards).Select(c => c.Id).ToArray();

        // Por la cotizacion (dos saltos), como la escriba: la orden aparece y la ajena no.
        foreach (var text in new[] { quote.Number, "000001", "1", quote.Number + "-1" })
        {
            Assert.Contains(order.Id, await FindAsync(text));
        }
        Assert.Equal(new[] { order.Id }, await FindAsync(quote.Number));
        // Por el origen inmediato y por su propio numero con otro relleno.
        Assert.Equal(new[] { order.Id }, await FindAsync(middle.Number));
        Assert.Equal(new[] { order.Id }, await FindAsync("000003"));
        Assert.Equal(new[] { other.Id }, await FindAsync("000004"));
        // Por el cliente, que la orden no tiene: lo hereda de la cotizacion (orden -> padre -> origen).
        Assert.Equal(new[] { order.Id }, await FindAsync("ingenio del"));
        // Los contadores cuentan lo mismo que se ve.
        var counters = (await service.GetBoardDetailAsync(orders, new ActivityBoardDetailFilter(Text: "000001"))).Value!.ScopeCounters;
        Assert.Equal(1, counters.Team);

        // El lector movil resuelve igual.
        Assert.Equal(new[] { order.Id }, await service.ResolveScannedTasksOnBoardAsync(orders, "000001"));
        Assert.Empty(await service.ResolveScannedTasksOnBoardAsync(orders, "T00999"));

        // Contexto de la tarjeta: cadena de origen (la cercana primero) y cliente heredado de la cotizacion.
        var info = await service.GetCardContextAsync(order.Id);
        Assert.Equal(new[] { middle.Number, quote.Number }, info!.Origins.Select(o => o.Number).ToArray());
        Assert.Equal("Comercial", info.Origins[0].BoardName);
        Assert.Equal("INGENIO DEL CAUCA", info.Client);
        Assert.Equal("3001112233", info.ClientPhone);

        // Si de la misma origen salieron varias ordenes se devuelven todas (elige el operario); una archivada no cuenta.
        rows[other.Id].SourceTaskId = middle.Id;
        await ctx.SaveChangesAsync();
        Assert.Equal(new[] { order.Id, other.Id }, await service.ResolveScannedTasksOnBoardAsync(orders, "000001"));
        rows[other.Id].IsArchived = true;
        await ctx.SaveChangesAsync();
        Assert.Equal(new[] { order.Id }, await service.ResolveScannedTasksOnBoardAsync(orders, "000001"));

        // Otra empresa no ve nada de esto, aunque conozca los ids.
        var foreign = await SeedTenantAsync("Boards Buscar Origen Ajeno");
        await using var foreignCtx = _fixture.CreateContext(foreign.TenantId);
        var foreignService = BuildBoardService(foreignCtx, new TestTenantContext(foreign.TenantId, foreign.PlatformUserId));
        Assert.Null(await foreignService.GetCardContextAsync(order.Id));
        Assert.Empty(await foreignService.ResolveScannedTasksOnBoardAsync(orders, quote.Number));
    }

    // ---- Helpers ----

    private static async Task<(Guid Id, List<TaskBoardColumn> Columns)> CreateBoardAsync(
        EcorexDbContext ctx, ActivityBoardService service, SeedData seed, string name)
    {
        var id = (await service.CreateBoardAsync(new CreateActivityBoardRequest(name), seed.PlatformUserId, "Tester")).Value!.Id;
        return (id, await ctx.TaskBoardColumns.AsNoTracking()
            .Where(c => c.BoardId == id).OrderBy(c => c.SortOrder).ToListAsync());
    }

    private static async Task<TaskItemSummaryDto> QuickAsync(ActivityBoardService service, SeedData seed, Guid boardId, Guid columnId, string title)
        => (await service.QuickCreateTaskAsync(new QuickCreateTaskRequest(boardId, columnId, title),
            seed.PlatformUserId, "Tester")).Value!.Item;

    private TaskBoardService BuildColumnService(EcorexDbContext ctx, ITenantContext tenantContext)
        => new(ctx, tenantContext, new AuditWriter(ctx), _fixture.CreateFactory(tenantContext.TenantId));

    private ActivityBoardService BuildBoardService(EcorexDbContext ctx, ITenantContext tenantContext)
        => new(ctx, tenantContext, new SequenceService(ctx, tenantContext),
            BuildTaskService(ctx, tenantContext), new AuditWriter(ctx),
            new Ecorex.Application.Organization.NodeAssigneeResolver(ctx),
            _fixture.CreateFactory(tenantContext.TenantId));

    /// <summary>Servicio de tareas con motor de flujos real y broadcaster no-op (sin SignalR).</summary>
    private static TaskItemService BuildTaskService(EcorexDbContext ctx, ITenantContext tenantContext)
        => new(ctx, tenantContext, new SequenceService(ctx, tenantContext),
            new WorkflowEngine(ctx, tenantContext, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster()), new NoOpEmailSender(),
            new Ecorex.Application.Organization.NodeAssigneeResolver(ctx));

    /// <summary>
    /// Siembra un tenant fresco con DOS TenantUsers (owner y segundo miembro) y un
    /// ActivityType, minimo necesario para tableros de actividades.
    /// </summary>
    private async Task<SeedData> SeedTenantAsync(string name)
    {
        var tenantId = Guid.CreateVersion7();

        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenantId, Name = name });
            await ctx.SaveChangesAsync();
        }

        Guid ownerUserId, secondUserId, platformUserId, activityTypeId;
        await using (var ctx = _fixture.CreateContext(tenantId))
        {
            var ownerPlatform = new PlatformUser
            {
                Email = $"owner-{tenantId:N}@boards.test",
                DisplayName = "Owner Boards",
                EmailVerified = true,
                Status = PlatformUserStatus.Active
            };
            var secondPlatform = new PlatformUser
            {
                Email = $"second-{tenantId:N}@boards.test",
                DisplayName = "Second Boards",
                EmailVerified = true,
                Status = PlatformUserStatus.Active
            };
            ctx.PlatformUsers.AddRange(ownerPlatform, secondPlatform);
            var ownerUser = new TenantUser
            {
                TenantId = tenantId,
                PlatformUserId = ownerPlatform.Id,
                Email = ownerPlatform.Email
            };
            var secondUser = new TenantUser
            {
                TenantId = tenantId,
                PlatformUserId = secondPlatform.Id,
                Email = secondPlatform.Email
            };
            ctx.TenantUsers.AddRange(ownerUser, secondUser);
            var activityType = new ActivityType
            {
                TenantId = tenantId,
                Category = "General",
                Name = "Prueba"
            };
            ctx.ActivityTypes.Add(activityType);
            await ctx.SaveChangesAsync();
            ownerUserId = ownerUser.Id;
            secondUserId = secondUser.Id;
            platformUserId = ownerPlatform.Id;
            activityTypeId = activityType.Id;
        }

        return new SeedData(tenantId, ownerUserId, secondUserId, platformUserId, activityTypeId);
    }

    private sealed record SeedData(Guid TenantId, Guid OwnerUserId, Guid SecondUserId, Guid PlatformUserId, Guid ActivityTypeId);

    private sealed class TestTenantContext(Guid? tenantId, Guid? userId = null) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}

/// <summary>Matriz dual, motor PostgreSQL (contenedor efimero postgres:16-alpine).</summary>
public sealed class ActivityBoardTests_Postgres
    : ActivityBoardTestsBase, IClassFixture<PostgresTenantIsolationFixture>
{
    public ActivityBoardTests_Postgres(PostgresTenantIsolationFixture fixture)
        : base(fixture)
    {
    }
}

/// <summary>Matriz dual, motor SQL Server (contenedor efimero mssql/server:2022-latest).</summary>
public sealed class ActivityBoardTests_SqlServer
    : ActivityBoardTestsBase, IClassFixture<SqlServerTenantIsolationFixture>
{
    public ActivityBoardTests_SqlServer(SqlServerTenantIsolationFixture fixture)
        : base(fixture)
    {
    }
}
