using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ecorex.Application.Tests;

/// <summary>
/// Tests del toolset NUEVO ActividadesToolset (ADR-0098, Opcion A): ver_formulario_concepto lista los
/// campos+opciones del formulario del concepto, y crear_actividad crea la actividad tipada por concepto
/// (SubcategoriaId correcto) + crea y ENVIA la respuesta del formulario con los valores por field_code.
/// Ante un valor de seleccion invalido, PRE-VALIDA y devuelve ok:false SIN crear nada (no deja actividad
/// huerfana). No toca TasksToolset/crear_tarea. Corre con fakes (sin BD real).
/// </summary>
public class ActividadesToolsetTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid SubId = Guid.NewGuid();
    private static readonly Guid DefId = Guid.NewGuid();
    private static readonly Guid AgentId = Guid.NewGuid();
    private static readonly Guid BoardId = Guid.NewGuid();       // tablero del concepto (idempotencia rev.3)
    private static readonly Guid OtherBoardId = Guid.NewGuid();  // otro tablero (multi-tema)

    // ---- Fakes ----

    private sealed class InnerDb(DbContextOptions<InnerDb> options) : DbContext(options)
    {
        public DbSet<ActividadSubcategoria> ActividadSubcategorias => Set<ActividadSubcategoria>();
        public DbSet<TaskItem> TaskItems => Set<TaskItem>();
        public DbSet<Conversation> Conversations => Set<Conversation>();
        // Con conversacion, crear_actividad adjunta la media del chat: consulta Messages.
        public DbSet<Message> Messages => Set<Message>();
        public DbSet<TaskBoard> TaskBoards => Set<TaskBoard>();
        // ADR-0128: el reparto (AgentAssigneePicker) consulta AiAgents y, en el fallback, Asesores.
        public DbSet<Asesor> Asesores => Set<Asesor>();
        public DbSet<AiAgent> AiAgents => Set<AiAgent>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            // Idempotencia (ADR-0101): el helper consulta TaskItems. Solo escalares (sin navegaciones).
            b.Entity<TaskItem>(e =>
            {
                e.Ignore(x => x.ActivityType); e.Ignore(x => x.Subcategoria); e.Ignore(x => x.Entidad);
                e.Ignore(x => x.AssigneeTenantUser); e.Ignore(x => x.Board); e.Ignore(x => x.Column);
                e.Ignore(x => x.Project); e.Ignore(x => x.Milestone); e.Ignore(x => x.WorkflowInstance);
                e.Ignore(x => x.Parent); e.Ignore(x => x.SourceTask);
            });
            b.Entity<Asesor>().Ignore(x => x.TenantUser);
            b.Entity<Message>().Ignore(x => x.Conversation);
        }
    }

    private sealed class FakeTenant : ITenantContext
    {
        public Guid? TenantId => Tenant;
        public Guid? UserId => null;
    }

    private sealed class FakeTasks : ITaskItemService
    {
        public CreateTaskItemRequest? LastRequest { get; private set; }
        public int CreateCalls { get; private set; }
        public int ArchiveCalls { get; private set; }

        public Task<TaskCoreResult<TaskItemDetailDto>> CreateAsync(CreateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
        {
            LastRequest = request; CreateCalls++;
            var item = new TaskItemSummaryDto(
                Guid.NewGuid(), "T-100", request.Title, request.ActivityTypeId, null,
                request.Priority, TaskItemStatus.Pending, request.AssigneeTenantUserId,
                request.DueDate, null, null, false, null, 1, DateTimeOffset.UtcNow,
                Array.Empty<TaskItemTagDto>(), BoardId: request.BoardId);
            var detail = new TaskItemDetailDto(
                item, request.Description, null, null, null, null,
                Array.Empty<string>(), 0,
                Array.Empty<TaskItemActivityDto>(), Array.Empty<TaskItemAttachmentDto>(),
                Array.Empty<TaskItemChecklistItemDto>(), Array.Empty<TaskItemAssigneeDto>());
            return Task.FromResult(TaskCoreResult<TaskItemDetailDto>.Ok(detail));
        }

        public Task<TaskCoreResult<TaskItemSummaryDto>> ArchiveAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default)
        {
            ArchiveCalls++;
            var item = new TaskItemSummaryDto(taskId, "T-100", "x", null, null, TaskPriority.Medium,
                TaskItemStatus.Pending, null, null, null, null, true, null, 1, DateTimeOffset.UtcNow,
                Array.Empty<TaskItemTagDto>(), BoardId: null);
            return Task.FromResult(TaskCoreResult<TaskItemSummaryDto>.Ok(item));
        }

        public Task<TaskCoreResult<TaskItemDetailDto>> CreateSubtaskAsync(Guid parentId, string title, Guid? assigneeTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> UpdateAsync(Guid taskId, UpdateTaskItemRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> CopyAsync(Guid sourceTaskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> UpdateCustomFieldsAsync(Guid taskId, string? customFieldsJson, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemDetailDto>> SetContactTerceroAsync(Guid taskId, Guid terceroId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> ChangeStatusAsync(Guid taskId, TaskItemStatus newStatus, string? reason, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> AssignAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> UnassignAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemSummaryDto>> RestoreAsync(Guid taskId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListTagsAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemTagDto>> CreateTagAsync(string name, string? color, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> CountTagUsageAsync(Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> AttachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DetachTagAsync(Guid taskId, Guid tagId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListColumnAllowedTagsAsync(Guid columnId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> SetColumnAllowedTagsAsync(Guid columnId, IReadOnlyList<Guid> tagIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskItemTagDto>> ListAssignableTagsForTaskAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemChecklistItemDto>> AddChecklistItemAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemChecklistItemDto>> ToggleChecklistItemAsync(Guid checklistItemId, bool isCompleted, Guid? completedByTenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> RemoveChecklistItemAsync(Guid checklistItemId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> ReorderChecklistAsync(Guid taskId, IReadOnlyList<Guid> orderedItemIds, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> AddAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> RemoveAssigneeAsync(Guid taskId, Guid tenantUserId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemActivityDto>> AddCommentAsync(Guid taskId, string text, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskItemAttachmentDto>> AddAttachmentAsync(AddTaskAttachmentRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DeleteAttachmentAsync(Guid attachmentId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> MoveAttachmentAsync(Guid attachmentId, string targetTaskNumber, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskWorkLogDto>> AddWorkLogAsync(AddTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskWorkLogDto>> ListWorkLogsAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<long> TotalSecondsAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<TaskWorkLogDto>> UpdateWorkLogAsync(UpdateTaskWorkLogRequest request, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskCoreResult<bool>> DeleteWorkLogAsync(Guid workLogId, Guid actorUserId, string actorName, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<PagedResult<TaskItemSummaryDto>> ListAsync(TaskItemListFilter filter, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskItemDetailDto?> GetDetailAsync(Guid taskId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeForms : IFormResponseService
    {
        public IReadOnlyDictionary<string, FormFieldValue>? LastData { get; private set; }
        public bool LastSubmit { get; private set; }
        public Guid? LastAgentId { get; private set; }
        public int CreateFormCalls { get; private set; }

        public Task<FormResult<TaskConceptFormItemDto>> CreateTaskConceptFormAsync(Guid taskItemId, CancellationToken cancellationToken = default)
        {
            CreateFormCalls++;
            var item = new TaskConceptFormItemDto(Guid.NewGuid(), "T-100", FormResponseStatus.Draft, null, null, DateTimeOffset.UtcNow);
            return Task.FromResult(FormResult<TaskConceptFormItemDto>.Ok(item));
        }

        public Task<FormResult<FormResponseDto>> SaveAsync(Guid responseId, IReadOnlyDictionary<string, FormFieldValue> data, bool submit,
            Guid? submittedByTenantUserId = null, string? approvalResult = null, IReadOnlyCollection<string>? hiddenFieldCodes = null,
            Guid? executedByAiAgentId = null, CancellationToken cancellationToken = default)
        {
            LastData = data; LastSubmit = submit; LastAgentId = executedByAiAgentId;
            var dto = new FormResponseDto(responseId, DefId, "T-100", FormResponseStatus.Submitted,
                data, DateTimeOffset.UtcNow, null, 1);
            return Task.FromResult(FormResult<FormResponseDto>.Ok(dto));
        }

        public Task<FormResult<FormResponseDto>> SaveMobileSectionsAsync(Guid responseId, IReadOnlyDictionary<string, FormFieldValue> data,
            Guid? actorTenantUserId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormResponseDto>> GetOrCreateDraftAsync(Guid definitionId, string? reference, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResponseDto?> GetAsync(Guid responseId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormResponseDto>> SetReferenceAsync(Guid responseId, string reference, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskStepFormDto>> GetTaskStepFormsAsync(Guid taskItemId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<TaskConceptFormsDto?> GetTaskConceptFormsAsync(Guid taskItemId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskConceptFormsDto>> GetTaskFormGenerosAsync(Guid taskItemId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CreationFlowFormDto>> GetSubcategoriaCreationFlowFormsAsync(Guid subcategoriaId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<TaskConceptFormItemDto>> CreateTaskFormAsync(Guid taskItemId, Guid definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<TaskConceptFormItemDto>> DuplicateResponseAsync(Guid responseId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<TaskConceptFormItemDto>> CopyParentFormToTaskAsync(Guid responseId, Guid taskItemId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> SetActiveTaskFormAsync(Guid responseId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<Guid>> CreateDerivedFormAsync(Guid sourceResponseId, Guid targetDefinitionId, IReadOnlyDictionary<string, string>? fieldMapping, IReadOnlyDictionary<string, string>? contextDefaults = null, Guid? actorTenantUserId = null, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? gridMapping = null, IReadOnlyDictionary<string, IReadOnlyList<GridDeriveRule>>? gridDerive = null, IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>? seedGrid = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskRelatedFormDto>> GetTaskRelatedFormsAsync(Guid taskItemId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DerivedFormRefDto?> GetDerivedRecordAsync(Guid sourceResponseId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BoardFormDto>> GetBoardFormsAsync(Guid boardId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskFormDataDto>> GetBoardTaskFormValuesAsync(Guid boardId, IReadOnlyList<Guid> definitionIds, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<BoardGridSourceDto>> GetBoardGridSourcesAsync(Guid boardId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TaskGridRowsDto>> GetBoardTaskGridRowsAsync(Guid boardId, Guid formDefId, string gridFieldCode, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormResponseDto>> ReopenResponseAsync(Guid responseId, Guid? actorTenantUserId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormResponseDto>> VoidAsync(Guid responseId, string reason, Guid? byTenantUserId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> DeleteRecordAsync(Guid responseId, Guid? deletedByTenantUserId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RecordPdfSnapshotAsync(Guid responseId, string? note = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<FormRecordListItemDto>> ListRecordsAsync(Guid definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<byte[]?> ExportRecordsXlsxAsync(Guid definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<FormRecordListItemDto>> ListChildrenAsync(Guid parentResponseId, string parentFieldCode, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<Guid>> AddChildAsync(Guid parentResponseId, string parentFieldCode, Guid childDefinitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> UnlinkChildAsync(Guid parentResponseId, string parentFieldCode, Guid childResponseId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<Guid>> AddRowChildAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, Guid childDefinitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<FormRecordListItemDto>> ListRowChildrenAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid?> FindRowChildAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, Guid childDefinitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<string, IReadOnlyDictionary<Guid, int>>> CountRowChildrenAsync(Guid parentResponseId, string parentFieldCode, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<RowRecordDto>> OpenRowRecordAsync(Guid parentResponseId, string parentFieldCode, string? parentRowId, Guid? recordId, Guid? childDefinitionId, IReadOnlyDictionary<string, FormGridActivityValue>? prefill, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormResponseDto>> CreateRowRecordAsync(Guid parentResponseId, string parentFieldCode, string parentRowId, Guid recordId, Guid childDefinitionId, IReadOnlyDictionary<string, FormFieldValue> data, Guid? actorTenantUserId = null, IReadOnlyCollection<string>? hiddenFieldCodes = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormResponseDto>> SaveRowRecordAsync(Guid responseId, IReadOnlyDictionary<string, FormFieldValue> data, Guid? actorTenantUserId = null, IReadOnlyCollection<string>? hiddenFieldCodes = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> RetireRowRecordAsync(Guid parentResponseId, string parentFieldCode, string? parentRowId, Guid recordId, Guid? actorTenantUserId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid?> ResolveDefinitionIdByCodeAsync(string code, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<PrefillDraftOutcome>> PrefillDraftAsync(string definitionCode, string reference, IReadOnlyDictionary<string, string?> values, IReadOnlyDictionary<string, string>? mapping = null, Guid? actorTenantUserId = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeFormDefs : IFormDefinitionService
    {
        public FormDefinitionDetailDto? Def { get; set; }

        public Task<FormDefinitionDetailDto?> GetAsync(Guid definitionId, CancellationToken cancellationToken = default) => Task.FromResult(Def);

        public Task<IReadOnlyList<FormDefinitionListItemDto>> ListAsync(bool includeArchived = false, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> CreateAsync(CreateFormDefinitionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<string>> ExportAsync(Guid definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> ImportAsync(string json, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> ReplaceStructureFromJsonAsync(Guid definitionId, string json, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> UpdateHeaderAsync(Guid definitionId, UpdateFormDefinitionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> SetTransactionalAsync(Guid definitionId, SetFormTransactionalRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<long>> SetSequenceNextAsync(Guid definitionId, long next, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> SetCustomCssAsync(Guid definitionId, SetFormCssRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> SetStatusLadderAsync(Guid definitionId, string? statusLadderJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> SetThemeAsync(Guid definitionId, string? themeJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> SetCloseRuleAsync(Guid definitionId, string? closeRuleJson, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> SetModuleAsync(Guid definitionId, SetFormModuleRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> ActivateAsync(Guid definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormDefinitionDetailDto>> DeactivateAsync(Guid definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> SetArchivedAsync(Guid definitionId, bool archived, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormContainerDto>> AddContainerAsync(Guid definitionId, SaveFormContainerRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormContainerDto>> UpdateContainerAsync(Guid containerId, SaveFormContainerRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> DeleteContainerAsync(Guid containerId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> MoveContainerAsync(Guid containerId, bool moveUp, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> MoveContainerToAsync(Guid containerId, Guid? parentId, int index, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormQuestionDto>> AddQuestionAsync(Guid definitionId, SaveFormQuestionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<FormQuestionDto>> UpdateQuestionAsync(Guid questionId, SaveFormQuestionRequest request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<RenameFieldCodeReport>> RenameFieldCodeAsync(Guid questionId, string newCode, bool apply, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormQuestionDto?> GetQuestionAsync(Guid questionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormContainerDto?> GetContainerAsync(Guid containerId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> DeleteQuestionAsync(Guid questionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> MoveQuestionAsync(Guid questionId, bool moveUp, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> MoveQuestionToAsync(Guid questionId, Guid? containerId, int index, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<FormResult<bool>> AssignToWorkflowNodeAsync(Guid workflowNodeId, Guid? definitionId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Guid?> GetWorkflowNodeFormAsync(Guid workflowNodeId, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    // IApplicationDbContext de mentira: solo respalda ActividadSubcategorias (InMemory); el resto lanza.
    // El toolset, en estos tests (sin ConversationId y con TaskBoardId null), NO toca Messages/TaskBoards/
    // Conversations/TaskItemAttachments, asi que basta con lanzar en esos.
    private sealed class FakeActDb(InnerDb inner) : IApplicationDbContext
    {
        public DbSet<Ecorex.Domain.Entities.UserTablePreference> UserTablePreferences => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.StoredFile> StoredFiles => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.SavedFilter> SavedFilters => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionRule> ConciliacionRules => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionFieldDefinition> ConciliacionFieldDefinitions => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionFieldValue> ConciliacionFieldValues => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.ConciliacionDianAsignacion> ConciliacionDianAsignaciones => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoOrigen> RequerimientoOrigenes => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoProveedorRegla> RequerimientoProveedorReglas => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoCompra> RequerimientosCompra => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoCompraHijo> RequerimientoCompraHijos => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoCotizacion> RequerimientoCotizaciones => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoFieldDefinition> RequerimientoFieldDefinitions => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoFieldValue> RequerimientoFieldValues => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoRfq> RequerimientoRfqs => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoRfqLinea> RequerimientoRfqLineas => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RequerimientoRfqToken> RequerimientoRfqTokens => throw new NotSupportedException();
        public DbSet<ActividadSubcategoria> ActividadSubcategorias => inner.ActividadSubcategorias;

        public DbSet<PlatformUser> PlatformUsers => throw new NotSupportedException();
        public DbSet<TenantUser> TenantUsers => throw new NotSupportedException();
        public DbSet<Tenant> Tenants => throw new NotSupportedException();
        public DbSet<TenantEmailConfig> TenantEmailConfigs => throw new NotSupportedException();
        public DbSet<TenantTelegramConfig> TenantTelegramConfigs => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellVoiceLine> RetellVoiceLines => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.VoiceCall> VoiceCalls => throw new NotSupportedException();
        public DbSet<Ecorex.Domain.Entities.RetellAgentMap> RetellAgentMaps => throw new NotSupportedException();
        public DbSet<StorageConfig> StorageConfigs => throw new NotSupportedException();
        public DbSet<Asesor> Asesores => inner.Asesores;
        public DbSet<DataModelRelation> DataModelRelations => throw new NotSupportedException();
        public DbSet<DataModelRelationLink> DataModelRelationLinks => throw new NotSupportedException();
        public DbSet<ReportDefinition> ReportDefinitions => throw new NotSupportedException();
        public DbSet<ReportDefinitionRole> ReportDefinitionRoles => throw new NotSupportedException();
        public DbSet<ReportTemplate> ReportTemplates => throw new NotSupportedException();
        public DbSet<ExternalDataSource> ExternalDataSources => throw new NotSupportedException();
        public DbSet<ExternalDataSet> ExternalDataSets => throw new NotSupportedException();
        public DbSet<ExternalDataSourceGrant> ExternalDataSourceGrants => throw new NotSupportedException();
        public DbSet<DocumentoCategoria> DocumentoCategorias => throw new NotSupportedException();
        public DbSet<DocumentoCarpeta> DocumentoCarpetas => throw new NotSupportedException();
        public DbSet<Documento> Documentos => throw new NotSupportedException();
        public DbSet<DocumentoVersion> DocumentoVersiones => throw new NotSupportedException();
        public DbSet<DocumentoEtiquetaCatalogo> DocumentoEtiquetaCatalogos => throw new NotSupportedException();
        public DbSet<DocumentoEtiqueta> DocumentoEtiquetas => throw new NotSupportedException();
        public DbSet<DocumentoDestacadoPersonal> DocumentoDestacadosPersonales => throw new NotSupportedException();
        public DbSet<DocumentoAuditoria> DocumentoAuditorias => throw new NotSupportedException();
        public DbSet<DocumentoConsumo> DocumentoConsumos => throw new NotSupportedException();
        public DbSet<SerieDocumental> SeriesDocumentales => throw new NotSupportedException();
        public DbSet<SubserieDocumental> SubseriesDocumentales => throw new NotSupportedException();
        public DbSet<SubserieTipologia> SubserieTipologias => throw new NotSupportedException();
        public DbSet<SubserieCampo> SubserieCampos => throw new NotSupportedException();
        public DbSet<Expediente> Expedientes => throw new NotSupportedException();
        public DbSet<ExpedienteTipologia> ExpedienteTipologias => throw new NotSupportedException();
        public DbSet<ExpedienteCampo> ExpedienteCampos => throw new NotSupportedException();
        public DbSet<TerceroFormLink> TerceroFormLinks => throw new NotSupportedException();
        public DbSet<TenantConfiguration> TenantConfigurations => throw new NotSupportedException();
        public DbSet<ConceptoActividad> ConceptosActividad => throw new NotSupportedException();
        public DbSet<AnalisisLibro> AnalisisLibros => throw new NotSupportedException();
        public DbSet<AnalisisHoja> AnalisisHojas => throw new NotSupportedException();
        public DbSet<AnalisisWidget> AnalisisWidgets => throw new NotSupportedException();
        public DbSet<AnalisisLibroToken> AnalisisLibroTokens => throw new NotSupportedException();
        public DbSet<AgendaTipoRecurso> AgendaTiposRecurso => throw new NotSupportedException();
        public DbSet<AgendaRecurso> AgendaRecursos => throw new NotSupportedException();
        public DbSet<AgendaPlantilla> AgendaPlantillas => throw new NotSupportedException();
        public DbSet<AgendaPlantillaFranja> AgendaPlantillaFranjas => throw new NotSupportedException();
        public DbSet<AgendaRecursoVigencia> AgendaRecursoVigencias => throw new NotSupportedException();
        public DbSet<AgendaRecursoFranja> AgendaRecursoFranjas => throw new NotSupportedException();
        public DbSet<AgendaNovedad> AgendaNovedades => throw new NotSupportedException();
        public DbSet<AgendaServicio> AgendaServicios => throw new NotSupportedException();
        public DbSet<AgendaServicioRequisito> AgendaServicioRequisitos => throw new NotSupportedException();
        public DbSet<AgendaTurno> AgendaTurnos => throw new NotSupportedException();
        public DbSet<AgendaTurnoRecurso> AgendaTurnoRecursos => throw new NotSupportedException();
        public DbSet<AgendaRecordatorioRegla> AgendaRecordatorioReglas => throw new NotSupportedException();
        public DbSet<AgendaRecordatorioEnvio> AgendaRecordatorioEnvios => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaPlantillaGrupo> ActividadSubcategoriaPlantillaGrupos => throw new NotSupportedException();
        public DbSet<DocumentTemplateGroup> DocumentTemplateGroups => throw new NotSupportedException();
        public DbSet<DocumentTemplate> DocumentTemplates => throw new NotSupportedException();
        public DbSet<TenantEvolutionConfig> TenantEvolutionConfigs => throw new NotSupportedException();
        public DbSet<WhatsAppLine> WhatsAppLines => throw new NotSupportedException();
        public DbSet<PipelineStage> PipelineStages => throw new NotSupportedException();
        public DbSet<PipelineFieldDefinition> PipelineFieldDefinitions => throw new NotSupportedException();
        public DbSet<BusinessUnit> BusinessUnits => throw new NotSupportedException();
        public DbSet<Lead> Leads => throw new NotSupportedException();
        public DbSet<LeadActivity> LeadActivities => throw new NotSupportedException();
        public DbSet<LeadNote> LeadNotes => throw new NotSupportedException();
        public DbSet<LeadFile> LeadFiles => throw new NotSupportedException();
        public DbSet<ContactImportBatch> ContactImportBatches => throw new NotSupportedException();
        public DbSet<ContactSearchRun> ContactSearchRuns => throw new NotSupportedException();
        public DbSet<EmailTemplate> EmailTemplates => throw new NotSupportedException();
        public DbSet<FollowUpTask> FollowUpTasks => throw new NotSupportedException();
        public DbSet<Conversation> Conversations => inner.Conversations;
        public DbSet<Message> Messages => inner.Messages;
        public DbSet<TenantBlockedNumber> TenantBlockedNumbers => throw new NotSupportedException();
        public DbSet<MessageTemplate> MessageTemplates => throw new NotSupportedException();
        public DbSet<QuoteTemplate> QuoteTemplates => throw new NotSupportedException();
        public DbSet<TemplateAsset> TemplateAssets => throw new NotSupportedException();
        public DbSet<AiAgent> AiAgents => inner.AiAgents;
        public DbSet<AiAgentResource> AiAgentResources => throw new NotSupportedException();
        public DbSet<AiAgentPrompt> AiAgentPrompts => throw new NotSupportedException();
        public DbSet<AiAgentCacheField> AiAgentCacheFields => throw new NotSupportedException();
        public DbSet<AiAgentCacheValue> AiAgentCacheValues => throw new NotSupportedException();
        public DbSet<AiAgentLineBinding> AiAgentLineBindings => throw new NotSupportedException();
        public DbSet<AiAgentRunLog> AiAgentRunLogs => throw new NotSupportedException();
        public DbSet<AiUsageLog> AiUsageLogs => throw new NotSupportedException();
        public DbSet<AutomationRule> AutomationRules => throw new NotSupportedException();
        public DbSet<TaskBoard> TaskBoards => inner.TaskBoards;
        public DbSet<TaskBoardColumn> TaskBoardColumns => throw new NotSupportedException();
        public DbSet<TaskCard> TaskCards => throw new NotSupportedException();
        public DbSet<TaskCardAssignment> TaskCardAssignments => throw new NotSupportedException();
        public DbSet<TaskCardTag> TaskCardTags => throw new NotSupportedException();
        public DbSet<TaskCardTagAssignment> TaskCardTagAssignments => throw new NotSupportedException();
        public DbSet<TaskCardChecklistItem> TaskCardChecklistItems => throw new NotSupportedException();
        public DbSet<TaskCardActivity> TaskCardActivities => throw new NotSupportedException();
        public DbSet<TaskCardAttachment> TaskCardAttachments => throw new NotSupportedException();
        public DbSet<ActivityType> ActivityTypes => throw new NotSupportedException();
        public DbSet<Project> Projects => throw new NotSupportedException();
        public DbSet<ProjectMember> ProjectMembers => throw new NotSupportedException();
        public DbSet<ProjectMilestone> ProjectMilestones => throw new NotSupportedException();
        public DbSet<ProjectBudgetItem> ProjectBudgetItems => throw new NotSupportedException();
        public DbSet<ProjectDofa> ProjectDofas => throw new NotSupportedException();
        public DbSet<TaskItem> TaskItems => inner.TaskItems;
        public DbSet<TaskItemTag> TaskItemTags => throw new NotSupportedException();
        public DbSet<TaskItemTagAssignment> TaskItemTagAssignments => throw new NotSupportedException();
        public DbSet<TaskBoardColumnTag> TaskBoardColumnTags => throw new NotSupportedException();
        public DbSet<TaskWorkLog> TaskWorkLogs => throw new NotSupportedException();
        public DbSet<TaskItemActivity> TaskItemActivities => throw new NotSupportedException();
        public DbSet<Notification> Notifications => throw new NotSupportedException();
        public DbSet<TaskItemAttachment> TaskItemAttachments => throw new NotSupportedException();
        public DbSet<TaskItemChecklistItem> TaskItemChecklistItems => throw new NotSupportedException();
        public DbSet<TaskItemAssignment> TaskItemAssignments => throw new NotSupportedException();
        public DbSet<TaskFieldDefinition> TaskFieldDefinitions => throw new NotSupportedException();
        public DbSet<TenantSequence> TenantSequences => throw new NotSupportedException();
        public DbSet<WorkflowDefinition> WorkflowDefinitions => throw new NotSupportedException();
        public DbSet<CardTag> CardTags => throw new NotSupportedException();
        public DbSet<FlowTag> FlowTags => throw new NotSupportedException();
        public DbSet<FormTag> FormTags => throw new NotSupportedException();
        public DbSet<MarketplaceItem> MarketplaceItems => throw new NotSupportedException();
        public DbSet<WorkflowNode> WorkflowNodes => throw new NotSupportedException();
        public DbSet<WorkflowEdge> WorkflowEdges => throw new NotSupportedException();
        public DbSet<WorkflowDecisionToken> WorkflowDecisionTokens => throw new NotSupportedException();
        public DbSet<WorkflowInstance> WorkflowInstances => throw new NotSupportedException();
        public DbSet<WorkflowStepHistory> WorkflowStepHistories => throw new NotSupportedException();
        public DbSet<FormDefinition> FormDefinitions => throw new NotSupportedException();
        public DbSet<FormContainer> FormContainers => throw new NotSupportedException();
        public DbSet<FormQuestion> FormQuestions => throw new NotSupportedException();
        public DbSet<FormResponse> FormResponses => throw new NotSupportedException();
        public DbSet<FormResponseAudit> FormResponseAudits => throw new NotSupportedException();
        public DbSet<FormBuilderSnapshot> FormBuilderSnapshots => throw new NotSupportedException();
        public DbSet<FormBuilderConversation> FormBuilderConversations => throw new NotSupportedException();
        public DbSet<FormBuilderMessage> FormBuilderMessages => throw new NotSupportedException();
        public DbSet<WorkflowNodeNote> WorkflowNodeNotes => throw new NotSupportedException();
        public DbSet<FormSubmitRule> FormSubmitRules => throw new NotSupportedException();
        public DbSet<FormFlowLink> FormFlowLinks => throw new NotSupportedException();
        public DbSet<FormToken> FormTokens => throw new NotSupportedException();
        public DbSet<ConfidentialityPolicy> ConfidentialityPolicies => throw new NotSupportedException();
        public DbSet<ConfidentialityPolicyAcceptance> ConfidentialityPolicyAcceptances => throw new NotSupportedException();
        public DbSet<FormSignatureToken> FormSignatureTokens => throw new NotSupportedException();
        public DbSet<FormRecordLink> FormRecordLinks => throw new NotSupportedException();
        public DbSet<WorkflowNodeForm> WorkflowNodeForms => throw new NotSupportedException();
        public DbSet<WorkflowNodeAgent> WorkflowNodeAgents => throw new NotSupportedException();
        public DbSet<ScheduledJob> ScheduledJobs => throw new NotSupportedException();
        public DbSet<ScheduledJobRule> ScheduledJobRules => throw new NotSupportedException();
        public DbSet<ScheduledJobChannel> ScheduledJobChannels => throw new NotSupportedException();
        public DbSet<ScheduledJobRun> ScheduledJobRuns => throw new NotSupportedException();
        public DbSet<RuleDocument> RuleDocuments => throw new NotSupportedException();
        public DbSet<Rule> Rules => throw new NotSupportedException();
        public DbSet<RuleExecutionLog> RuleExecutionLogs => throw new NotSupportedException();
        public DbSet<FormFieldRule> FormFieldRules => throw new NotSupportedException();
        public DbSet<WorkflowNodeRule> WorkflowNodeRules => throw new NotSupportedException();
        public DbSet<OrgUnit> OrgUnits => throw new NotSupportedException();
        public DbSet<OrgUnitMember> OrgUnitMembers => throw new NotSupportedException();
        public DbSet<WorkflowNodePolicy> WorkflowNodePolicies => throw new NotSupportedException();
        public DbSet<TenantOperatingDay> TenantOperatingDays => throw new NotSupportedException();
        public DbSet<ModuleDefinition> ModuleDefinitions => throw new NotSupportedException();
        public DbSet<TenantModule> TenantModules => throw new NotSupportedException();
        public DbSet<SaasPlan> SaasPlans => throw new NotSupportedException();
        public DbSet<SaasPlanLimit> SaasPlanLimits => throw new NotSupportedException();
        public DbSet<TenantSubscription> TenantSubscriptions => throw new NotSupportedException();
        public DbSet<TenantPayment> TenantPayments => throw new NotSupportedException();
        public DbSet<WompiMasterConfig> WompiMasterConfigs => throw new NotSupportedException();
        public DbSet<WompiWebhookEvent> WompiWebhookEvents => throw new NotSupportedException();
        public DbSet<EvolutionMasterConfig> EvolutionMasterConfigs => throw new NotSupportedException();
        public DbSet<AiProviderConfig> AiProviderConfigs => throw new NotSupportedException();
        public DbSet<PlatformBranding> PlatformBrandings => throw new NotSupportedException();
        public DbSet<EmailConfig> EmailConfigs => throw new NotSupportedException();
        public DbSet<GoogleAuthConfig> GoogleAuthConfigs => throw new NotSupportedException();
        public DbSet<TenantApiConfig> TenantApiConfigs => throw new NotSupportedException();
        public DbSet<PasswordResetToken> PasswordResetTokens => throw new NotSupportedException();
        public DbSet<AccountActivationCode> AccountActivationCodes => throw new NotSupportedException();
        public DbSet<SuperAdminAuditLog> SuperAdminAuditLogs => throw new NotSupportedException();
        public DbSet<ScrapeSource> ScrapeSources => throw new NotSupportedException();
        public DbSet<ScrapeRun> ScrapeRuns => throw new NotSupportedException();
        public DbSet<ScrapeFlow> ScrapeFlows => throw new NotSupportedException();
        public DbSet<ScrapeStep> ScrapeSteps => throw new NotSupportedException();
        public DbSet<ScrapeVariable> ScrapeVariables => throw new NotSupportedException();
        public DbSet<ScrapeFlowRun> ScrapeFlowRuns => throw new NotSupportedException();
        public DbSet<OtpMailboxConfig> OtpMailboxConfigs => throw new NotSupportedException();
        public DbSet<ConciliacionDianDocumento> ConciliacionDianDocumentos => throw new NotSupportedException();
        public DbSet<ConciliacionDianRenglon> ConciliacionDianRenglones => throw new NotSupportedException();
        public DbSet<ConciliacionDianBotDummy> ConciliacionDianBotDummies => throw new NotSupportedException();
        public DbSet<ConciliacionDianNewtonDummy> ConciliacionDianNewtonDummies => throw new NotSupportedException();
        public DbSet<ConciliacionDianErpRefDummy> ConciliacionDianErpRefDummies => throw new NotSupportedException();
        public DbSet<AgentActivityLog> AgentActivityLogs => throw new NotSupportedException();
        public DbSet<Warehouse> Warehouses => throw new NotSupportedException();
        public DbSet<Brand> Brands => throw new NotSupportedException();
        public DbSet<ItemGroup> ItemGroups => throw new NotSupportedException();
        public DbSet<ItemSubgroup> ItemSubgroups => throw new NotSupportedException();
        public DbSet<ItemType> ItemTypes => throw new NotSupportedException();
        public DbSet<Item> Items => throw new NotSupportedException();
        public DbSet<ItemImage> ItemImages => throw new NotSupportedException();
        public DbSet<ItemStock> ItemStocks => throw new NotSupportedException();
        public DbSet<ItemFieldDefinition> ItemFieldDefinitions => throw new NotSupportedException();
        public DbSet<Entidad> Entidades => throw new NotSupportedException();
        public DbSet<EntidadFieldDefinition> EntidadFieldDefinitions => throw new NotSupportedException();
        public DbSet<DataModel> DataModels => throw new NotSupportedException();
        public DbSet<DataDestination> DataDestinations => throw new NotSupportedException();
        public DbSet<DataContainer> DataContainers => throw new NotSupportedException();
        public DbSet<DataContainerColumn> DataContainerColumns => throw new NotSupportedException();
        public DbSet<DataContainerRow> DataContainerRows => throw new NotSupportedException();
        public DbSet<DataContainerCell> DataContainerCells => throw new NotSupportedException();
        public DbSet<DataContainerLink> DataContainerLinks => throw new NotSupportedException();
        public DbSet<DataConnector> DataConnectors => throw new NotSupportedException();
        public DbSet<DataClient> DataClients => throw new NotSupportedException();
        public DbSet<ImportProcess> ImportProcesses => throw new NotSupportedException();
        public DbSet<ImportRun> ImportRuns => throw new NotSupportedException();
        public DbSet<WhatsAppTemplate> WhatsAppTemplates => throw new NotSupportedException();
        public DbSet<MenuView> MenuViews => throw new NotSupportedException();
        public DbSet<MenuNode> MenuNodes => throw new NotSupportedException();
        public DbSet<Rol> Roles => throw new NotSupportedException();
        public DbSet<Ciudad> Ciudades => throw new NotSupportedException();
        public DbSet<TenantApiToken> TenantApiTokens => throw new NotSupportedException();
        public DbSet<ExternalTaskLink> ExternalTaskLinks => throw new NotSupportedException();
        public DbSet<RolPermiso> RolPermisos => throw new NotSupportedException();
        public DbSet<Tercero> Terceros => throw new NotSupportedException();
        public DbSet<TerceroContacto> TerceroContactos => throw new NotSupportedException();
        public DbSet<TerceroFieldDefinition> TerceroFieldDefinitions => throw new NotSupportedException();
        public DbSet<ContactSearchDefinition> ContactSearchDefinitions => throw new NotSupportedException();
        public DbSet<TerceroFichaDefinition> TerceroFichaDefinitions => throw new NotSupportedException();
        public DbSet<TerceroNota> TerceroNotas => throw new NotSupportedException();
        public DbSet<BolsaColumna> BolsaColumnas => throw new NotSupportedException();
        public DbSet<Oportunidad> Oportunidades => throw new NotSupportedException();
        public DbSet<OportunidadEstado> OportunidadEstados => throw new NotSupportedException();
        public DbSet<Cita> Citas => throw new NotSupportedException();
        public DbSet<TerceroFiltro> TerceroFiltros => throw new NotSupportedException();
        public DbSet<ProspectoScrapeado> ProspectosScrapeados => throw new NotSupportedException();
        public DbSet<ContactWorkflow> ContactWorkflows => throw new NotSupportedException();
        public DbSet<ContactWorkflowStep> ContactWorkflowSteps => throw new NotSupportedException();
        public DbSet<ContactWorkflowSchedule> ContactWorkflowSchedules => throw new NotSupportedException();
        public DbSet<ContactWorkflowRun> ContactWorkflowRuns => throw new NotSupportedException();
        public DbSet<ActividadCategoria> ActividadCategorias => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaCargo> ActividadSubcategoriaCargos => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaTercero> ActividadSubcategoriaTerceros => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaNotificacion> ActividadSubcategoriaNotificaciones => throw new NotSupportedException();
        public DbSet<ActividadSubcategoriaSede> ActividadSubcategoriaSedes => throw new NotSupportedException();
        public DbSet<ActivityPriority> ActivityPriorities => throw new NotSupportedException();
        public DbSet<ActivityState> ActivityStates => throw new NotSupportedException();
        public DbSet<ProjectType> ProjectTypes => throw new NotSupportedException();

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public bool HasActiveTransaction => false;
    }

    // ---- Helpers ----

    private static FormQuestionDto Q(string code, string label, FormControlType type, bool required, string? optionsJson = null)
        => new(Guid.NewGuid(), null, code, label, null, null, type, optionsJson, required, 0, "col-12", null, null);

    private static FormDefinitionDetailDto Def(params FormQuestionDto[] qs)
        => new(DefId, "FRM-LEAD", "Registro Lead", null, FormStatus.Active, 1, false, 1,
            Array.Empty<FormContainerDto>(), qs);

    private static (ActividadesToolset Ts, FakeTasks Tasks, FakeForms Forms) NewToolset(FormDefinitionDetailDto? def, bool withConcept = true)
    {
        var (ts, tasks, forms, _) = NewToolsetWithDb(def, withConcept);
        return (ts, tasks, forms);
    }

    /// <summary>Como NewToolset pero expone el InnerDb para sembrar TaskItems (tests de idempotencia).</summary>
    private static (ActividadesToolset Ts, FakeTasks Tasks, FakeForms Forms, InnerDb Inner) NewToolsetWithDb(FormDefinitionDetailDto? def, bool withConcept = true)
    {
        var inner = new InnerDb(new DbContextOptionsBuilder<InnerDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        if (withConcept)
        {
            inner.ActividadSubcategorias.Add(new ActividadSubcategoria
            {
                Id = SubId,
                TenantId = Tenant,
                CategoriaId = Guid.NewGuid(),
                Codigo = "LEAD-01",
                Nombre = "f1.CAPTACION DE LEAD test",
                TaskBoardId = BoardId,
                FormDefinitionId = def is null ? null : DefId
            });
            inner.SaveChanges();
        }
        var db = new FakeActDb(inner);
        var tasks = new FakeTasks();
        var forms = new FakeForms();
        var defs = new FakeFormDefs { Def = def };
        return (new ActividadesToolset(db, tasks, forms, defs, new FakeTenant(), new FakeAviso()), tasks, forms, inner);
    }

    // Aviso de tarea asignada: no-op en las pruebas del toolset (su logica se cubre aparte).
    private sealed class FakeAviso : IAgentAvisoTareaService
    {
        public Task NotifyTaskAssignedAsync(Guid agentId, Guid taskId, Guid? conversationId, Guid actorUserId, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private static async Task<JsonElement> RunAsync(ActividadesToolset ts, string tool, object args)
    {
        var res = await ts.ExecuteAsync(tool, JsonSerializer.Serialize(args), Guid.NewGuid(), autonomous: true);
        return JsonDocument.Parse(res.Json).RootElement;
    }

    // ---- Tests ----

    [Fact]
    public async Task VerFormularioConcepto_lista_campos_y_opciones()
    {
        var def = Def(
            Q("nombre", "Nombre Contacto", FormControlType.Text, required: true),
            Q("area", "Area interesada", FormControlType.Radio, required: true,
                optionsJson: """[{"id":"ventas","label":"Ventas"},{"id":"soporte","label":"Soporte"}]"""));
        var (ts, _, _) = NewToolset(def);

        var r = await RunAsync(ts, "ver_formulario_concepto", new { concepto = "f1.CAPTACION DE LEAD test" });

        Assert.True(r.GetProperty("ok").GetBoolean());
        var campos = r.GetProperty("campos").EnumerateArray().ToList();
        Assert.Equal(2, campos.Count);
        var area = campos.First(c => c.GetProperty("field_code").GetString() == "area");
        Assert.True(area.GetProperty("requerido").GetBoolean());
        var opciones = area.GetProperty("opciones").EnumerateArray().Select(o => o.GetProperty("id").GetString()).ToList();
        Assert.Equal(new[] { "ventas", "soporte" }, opciones);
    }

    [Fact]
    public async Task CrearActividad_exito_crea_con_subcategoria_y_envia_formulario()
    {
        var def = Def(
            Q("nombre", "Nombre Contacto", FormControlType.Text, required: true),
            Q("area", "Area interesada", FormControlType.Radio, required: true,
                optionsJson: """[{"id":"ventas","label":"Ventas"},{"id":"soporte","label":"Soporte"}]"""),
            Q("detalle", "Necesidad", FormControlType.TextArea, required: false));
        var (ts, tasks, forms) = NewToolset(def);

        JsonElement r;
        using (AiToolRunContext.Begin(null, null, null, null, null, agentId: AgentId))
        {
            r = await RunAsync(ts, "crear_actividad", new
            {
                concepto = "LEAD-01",
                datos = new { nombre = "Juan Perez", area = "ventas", detalle = "Quiero cotizar" }
            });
        }

        Assert.True(r.GetProperty("ok").GetBoolean());
        Assert.Equal("T-100", r.GetProperty("ticket").GetString());
        // La actividad se creo tipada por el concepto (SubcategoriaId) y sin BoardId (hereda del concepto).
        Assert.Equal(1, tasks.CreateCalls);
        Assert.Equal(SubId, tasks.LastRequest!.SubcategoriaId);
        Assert.Null(tasks.LastRequest.BoardId);
        Assert.Equal("Juan Perez", tasks.LastRequest.RequesterName);
        // El formulario se lleno y ENVIO con los valores por field_code, con el agente como autor.
        Assert.True(forms.LastSubmit);
        Assert.Equal(AgentId, forms.LastAgentId);
        Assert.NotNull(forms.LastData);
        Assert.Equal("Juan Perez", forms.LastData!["nombre"].Value);
        Assert.Equal("ventas", forms.LastData["area"].Value);
        Assert.Equal("Quiero cotizar", forms.LastData["detalle"].Value);
    }

    [Fact]
    public async Task CrearActividad_pone_la_descripcion_en_la_actividad()
    {
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _) = NewToolset(def);

        JsonElement r;
        using (AiToolRunContext.Begin(null, null, null, null, null, agentId: AgentId))
        {
            r = await RunAsync(ts, "crear_actividad", new
            {
                concepto = "LEAD-01",
                descripcion = "  Cliente quiere cotizar 3 equipos  ",
                datos = new { nombre = "Juan Perez" }
            });
        }

        Assert.True(r.GetProperty("ok").GetBoolean());
        // La descripcion se guarda (trim) en la actividad, igual que crear_tarea.
        Assert.Equal("Cliente quiere cotizar 3 equipos", tasks.LastRequest!.Description);
    }

    [Fact]
    public async Task CrearActividad_sin_descripcion_deja_Description_null()
    {
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _) = NewToolset(def);

        using (AiToolRunContext.Begin(null, null, null, null, null, agentId: AgentId))
        {
            await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", datos = new { nombre = "Juan" } });
        }

        Assert.Null(tasks.LastRequest!.Description);
    }

    [Fact]
    public async Task CrearActividad_dos_veces_mismo_turno_no_duplica()
    {
        // Capa 1 (ADR-0101): dos llamadas identicas en el MISMO turno -> una sola actividad, mismo ticket.
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _) = NewToolset(def);

        JsonElement r1, r2;
        using (AiToolRunContext.Begin(null, null, null, null, null, agentId: AgentId))
        {
            var args = new { concepto = "LEAD-01", datos = new { nombre = "Juan Perez" } };
            r1 = await RunAsync(ts, "crear_actividad", args);
            r2 = await RunAsync(ts, "crear_actividad", args);
        }

        Assert.Equal(1, tasks.CreateCalls);
        Assert.Equal(r1.GetProperty("ticket").GetString(), r2.GetProperty("ticket").GetString());
    }

    // ---- Telefono REAL en el formulario (FRM-LEAD SOLDARCO: guardaba "Mismo WhatsApp") ----

    private static FormDefinitionDetailDto DefConTelefono()
        => Def(
            Q("nombre", "Nombre Contacto", FormControlType.Text, required: true),
            Q("telefono", "Movil / WhatsApp", FormControlType.Text, required: true));

    private static async Task<(JsonElement R, FakeTasks Tasks, FakeForms Forms)> CrearConConversacionAsync(object datos, string? contactPhone)
    {
        var (ts, tasks, forms, inner) = NewToolsetWithDb(DefConTelefono());
        Guid? conv = null;
        if (contactPhone is not null)
        {
            var c = new Conversation { Id = Guid.NewGuid(), TenantId = Tenant, ContactPhone = contactPhone };
            inner.Conversations.Add(c);
            inner.SaveChanges();
            conv = c.Id;
        }
        JsonElement r;
        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            r = await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", datos });
        }
        return (r, tasks, forms);
    }

    [Fact]
    public async Task CrearActividad_telefono_MismoWhatsApp_guarda_el_numero_de_la_conversacion()
    {
        var (r, tasks, forms) = await CrearConConversacionAsync(new { nombre = "Juan", telefono = "Mismo WhatsApp" }, "573001110009");

        Assert.True(r.GetProperty("ok").GetBoolean());
        Assert.Equal("573001110009", forms.LastData!["telefono"].Value);
        Assert.Equal("573001110009", tasks.LastRequest!.RequesterPhone);
    }

    [Fact]
    public async Task CrearActividad_sin_telefono_requerido_con_conversacion_no_falla_y_guarda_el_real()
    {
        var (r, _, forms) = await CrearConConversacionAsync(new { nombre = "Juan" }, "573001110009");

        Assert.True(r.GetProperty("ok").GetBoolean());
        Assert.Equal("573001110009", forms.LastData!["telefono"].Value);
    }

    [Fact]
    public async Task CrearActividad_telefono_con_numero_se_respeta()
    {
        // "Llamenme a otro numero": el numero que dicto el cliente (7+ digitos) se conserva en el formulario.
        var (r, _, forms) = await CrearConConversacionAsync(new { nombre = "Juan", telefono = "3105551234" }, "573001110009");

        Assert.True(r.GetProperty("ok").GetBoolean());
        Assert.Equal("3105551234", forms.LastData!["telefono"].Value);
    }

    [Fact]
    public async Task CrearActividad_sin_conversacion_el_telefono_requerido_sigue_fallando()
    {
        var (r, tasks, _) = await CrearConConversacionAsync(new { nombre = "Juan" }, contactPhone: null);

        Assert.False(r.GetProperty("ok").GetBoolean());
        Assert.True(r.GetProperty("campos").TryGetProperty("telefono", out _));
        Assert.Equal(0, tasks.CreateCalls);
    }

    [Fact]
    public void FindPhoneFieldCode_usa_la_definicion_y_solo_campos_de_texto()
    {
        Assert.Equal("movil_whatsapp", ActividadesToolset.FindPhoneFieldCode(new[]
        {
            Q("nombre", "Nombre", FormControlType.Text, required: true),
            Q("telefono_fijo_sel", "Tipo", FormControlType.Select, required: false),
            Q("movil_whatsapp", "Movil", FormControlType.Text, required: true),
        }));
        Assert.Null(ActividadesToolset.FindPhoneFieldCode(new[] { Q("nombre", "Nombre", FormControlType.Text, required: true) }));
    }

    private static TaskItem OpenActividad(Guid conv, string title, DateTimeOffset createdAt) => new()
    {
        TenantId = Tenant,
        Number = "T-900",
        Title = title,
        SubcategoriaId = SubId,
        BoardId = BoardId,
        RequesterName = "Juan Perez",
        IsArchived = false,
        ConversationId = conv,
        CreatedAt = createdAt
    };

    [Fact]
    public async Task CrearActividad_tema_distinto_con_caso_abierto_crea_nueva()
    {
        // ADR-0163 (regresion T00783): la conversacion tiene una actividad ABIERTA en el tablero del concepto
        // (una cotizacion) y el agente registra otro tema (un reclamo). Antes (rev.3, sin ventana) devolvia el
        // ticket de la cotizacion; ahora un titulo distinto crea una actividad nueva.
        var conv = Guid.NewGuid();
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _, inner) = NewToolsetWithDb(def);
        inner.TaskItems.Add(OpenActividad(conv, "Cotizacion corte laser", DateTimeOffset.UtcNow.AddDays(-1)));
        inner.SaveChanges();

        JsonElement r;
        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            r = await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", titulo = "Reclamo por mala atencion", datos = new { nombre = "Juan Perez" } });
        }

        Assert.Equal(1, tasks.CreateCalls);
        Assert.False(r.TryGetProperty("idempotente", out _));
    }

    [Fact]
    public async Task CrearActividad_mismo_titulo_en_30_min_devuelve_existente()
    {
        // Red de seguridad ADR-0163: mismo titulo, misma conversacion y tablero, dentro de 30 min -> repeticion.
        var conv = Guid.NewGuid();
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _, inner) = NewToolsetWithDb(def);
        inner.TaskItems.Add(OpenActividad(conv, "Reclamo por mala atencion", DateTimeOffset.UtcNow.AddMinutes(-5)));
        inner.SaveChanges();

        JsonElement r;
        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            r = await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", titulo = "RECLAMO por mala atencion", datos = new { nombre = "Juan Perez" } });
        }

        Assert.Equal(0, tasks.CreateCalls);
        Assert.Equal("T-900", r.GetProperty("ticket").GetString());
        Assert.True(r.GetProperty("idempotente").GetBoolean());
    }

    [Fact]
    public async Task CrearActividad_mismo_titulo_fuera_de_ventana_crea_nueva()
    {
        var conv = Guid.NewGuid();
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _, inner) = NewToolsetWithDb(def);
        inner.TaskItems.Add(OpenActividad(conv, "Reclamo por mala atencion", DateTimeOffset.UtcNow.AddHours(-6)));
        inner.SaveChanges();

        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", titulo = "Reclamo por mala atencion", datos = new { nombre = "Juan Perez" } });
        }

        Assert.Equal(1, tasks.CreateCalls);
    }

    [Fact]
    public async Task CrearActividad_otro_tablero_crea_nueva()
    {
        // Multi-tema: la tarea previa de la MISMA conversacion esta en OTRO tablero, asi que el concepto (que
        // apunta a BoardId) SI crea una actividad nueva en su tablero.
        var conv = Guid.NewGuid();
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _, inner) = NewToolsetWithDb(def);
        inner.TaskItems.Add(new TaskItem
        {
            TenantId = Tenant,
            Number = "T-900",
            Title = "Juan Perez",
            Description = null,
            SubcategoriaId = SubId,
            BoardId = OtherBoardId,
            RequesterName = "Juan Perez",
            IsArchived = false,
            ConversationId = conv,
            CreatedAt = DateTimeOffset.UtcNow
        });
        inner.SaveChanges();

        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", datos = new { nombre = "Juan Perez" } });
        }

        Assert.Equal(1, tasks.CreateCalls);
    }

    [Fact]
    public async Task CrearActividad_previa_archivada_crea_nueva()
    {
        // El lead previo ya se resolvio/archivo: un nuevo cierre en la misma conversacion+tablero crea nueva.
        var conv = Guid.NewGuid();
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true));
        var (ts, tasks, _, inner) = NewToolsetWithDb(def);
        inner.TaskItems.Add(new TaskItem
        {
            TenantId = Tenant,
            Number = "T-900",
            Title = "Juan Perez",
            Description = null,
            SubcategoriaId = SubId,
            BoardId = BoardId,
            RequesterName = "Juan Perez",
            IsArchived = true,
            ConversationId = conv,
            CreatedAt = DateTimeOffset.UtcNow
        });
        inner.SaveChanges();

        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", datos = new { nombre = "Juan Perez" } });
        }

        Assert.Equal(1, tasks.CreateCalls);
    }

    [Fact]
    public async Task CrearActividad_telefono_real_de_conversacion_gana_sobre_el_del_formulario()
    {
        // ADR-0101 rev.2: el telefono REAL de la conversacion gana; el del formulario (que el modelo alucina)
        // solo seria respaldo sin conversacion. Ademas se estampa el ConversationId en la tarea.
        var conv = Guid.NewGuid();
        var def = Def(Q("nombre", "Nombre Contacto", FormControlType.Text, required: true),
                      Q("telefono", "Telefono", FormControlType.Text, required: false));
        var (ts, tasks, _, inner) = NewToolsetWithDb(def);
        inner.Conversations.Add(new Conversation { Id = conv, TenantId = Tenant, ContactPhone = "573001112233" });
        inner.SaveChanges();

        using (AiToolRunContext.Begin(conv, null, null, null, null, agentId: AgentId))
        {
            await RunAsync(ts, "crear_actividad", new { concepto = "LEAD-01", datos = new { nombre = "Juan Perez", telefono = "999-INVENTADO" } });
        }

        Assert.Equal(1, tasks.CreateCalls);
        Assert.Equal("573001112233", tasks.LastRequest!.RequesterPhone);
        Assert.Equal(conv, tasks.LastRequest!.ConversationId);
    }

    [Fact]
    public async Task CrearActividad_opcion_invalida_no_crea_y_devuelve_campos()
    {
        var def = Def(
            Q("nombre", "Nombre Contacto", FormControlType.Text, required: true),
            Q("area", "Area interesada", FormControlType.Radio, required: true,
                optionsJson: """[{"id":"ventas","label":"Ventas"},{"id":"soporte","label":"Soporte"}]"""));
        var (ts, tasks, forms) = NewToolset(def);

        var r = await RunAsync(ts, "crear_actividad", new
        {
            concepto = "LEAD-01",
            datos = new { nombre = "Juan", area = "marketing" }   // opcion invalida
        });

        Assert.False(r.GetProperty("ok").GetBoolean());
        Assert.True(r.GetProperty("campos").TryGetProperty("area", out _));
        // NO se creo nada (ni actividad ni formulario): no dejar actividad huerfana.
        Assert.Equal(0, tasks.CreateCalls);
        Assert.Equal(0, forms.CreateFormCalls);
    }

    [Fact]
    public async Task CrearActividad_requerido_faltante_no_crea()
    {
        var def = Def(
            Q("nombre", "Nombre Contacto", FormControlType.Text, required: true),
            Q("detalle", "Necesidad", FormControlType.TextArea, required: false));
        var (ts, tasks, _) = NewToolset(def);

        var r = await RunAsync(ts, "crear_actividad", new
        {
            concepto = "LEAD-01",
            datos = new { detalle = "algo" }   // falta 'nombre' (requerido)
        });

        Assert.False(r.GetProperty("ok").GetBoolean());
        Assert.True(r.GetProperty("campos").TryGetProperty("nombre", out _));
        Assert.Equal(0, tasks.CreateCalls);
    }

    [Fact]
    public async Task Concepto_inexistente_devuelve_error()
    {
        var (ts, _, _) = NewToolset(def: null, withConcept: false);
        var r = await RunAsync(ts, "crear_actividad", new { concepto = "NO-EXISTE", datos = new { } });
        Assert.False(r.GetProperty("ok").GetBoolean());
        Assert.Contains("No existe un concepto", r.GetProperty("error").GetString());
    }
}
