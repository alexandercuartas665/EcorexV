using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ecorex.Application.Common;
using Ecorex.Domain.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Kit "Instalar flujo de taller" del modulo de Mantenimientos (ADR-0225). Deja listo en un paso lo que antes se
/// cableaba a mano: categoria MANTENIMIENTO con los conceptos "Mantenimiento de equipos" y "Recoger equipo", el
/// tablero MANTENIMIENTOS, los flujos FLW-MTTO y FLW-RECOG publicados, los 5 formularios MTTO-* (los codigos de cierre
/// y de actas de <see cref="MttoCampos"/>), el cargo COORDINADOR DE MANTENIMIENTO (con quien instala como
/// responsable), los ajustes del modulo y, si el tenant no tiene tipos de equipo, la plantilla de 13 tipos.
/// La definicion viaja como recurso embebido (Kit/mtto-taller.json, generado de la configuracion instalada en
/// produccion) y se inserta con ids nuevos en una sola transaccion. Idempotente: si ya esta instalado solo completa
/// los ajustes; si hay piezas sueltas con los mismos codigos no toca nada y dice cuales.
/// </summary>
public interface IMttoKitService
{
    /// <summary>Que piezas del kit ya existen en el tenant (por codigo).</summary>
    Task<MttoKitEstadoDto> EstadoAsync(CancellationToken ct = default);

    /// <summary>Instala el flujo de taller. Codigo = resumen de lo que hizo.</summary>
    Task<MttoResult> InstalarTallerAsync(CancellationToken ct = default);
}

/// <summary>Estado del kit: instalado completo, y las piezas que ya existen (por codigo).</summary>
public sealed record MttoKitEstadoDto(bool Instalado, IReadOnlyList<string> Existentes, int Faltan);

public sealed class MttoKitService : IMttoKitService
{
    internal const string Recurso = "Ecorex.Application.Mantenimientos.Kit.mtto-taller.json";
    internal const string NombreCargo = "COORDINADOR DE MANTENIMIENTO";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _clock;
    private readonly IMantenimientoConfigService _cfg;

    public MttoKitService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock, IMantenimientoConfigService cfg)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
        _cfg = cfg;
    }

    public async Task<MttoKitEstadoDto> EstadoAsync(CancellationToken ct = default)
    {
        var kit = Kit.Cargar();
        var (existentes, total) = await ExistentesAsync(kit, ct);
        return new MttoKitEstadoDto(existentes.Count == total, existentes, total - existentes.Count);
    }

    public async Task<MttoResult> InstalarTallerAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var kit = Kit.Cargar();
        var codMtto = kit.CodigoConceptoMantenimiento;
        var codRecog = kit.CodigoConceptoRecogida;
        var (existentes, total) = await ExistentesAsync(kit, ct);
        if (existentes.Count > 0 && existentes.Count < total)
        {
            return MttoResult.Mal("Ya existen piezas con los mismos c\u00f3digos (" + string.Join(", ", existentes)
                + "). Ren\u00f3mbralas o elim\u00ednalas antes de instalar, o completa el taller a mano.");
        }

        var resumen = new List<string>();
        if (existentes.Count == 0)
        {
            var responsable = await TenantUserIdAsync(ct);
            if (responsable is null) { return MttoResult.Mal("Tu usuario no pertenece a esta empresa: no se puede asignar el coordinador."); }
            await using var tx = await _db.BeginTransactionAsync(ct);
            Insertar(kit, tenantId, responsable.Value);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            resumen.Add("flujos " + string.Join(" y ", kit.Flujos.Select(f => f.ProcessCode)) + ", " + kit.Formularios.Count + " formularios, tablero "
                + kit.Tableros[0].Name + " y cargo " + NombreCargo);
        }

        // Ajustes del modulo: solo se llenan los que estan vacios (no pisa una eleccion del usuario).
        var conceptos = await _db.ActividadSubcategorias.AsNoTracking()
            .Where(s => s.Codigo == codMtto || s.Codigo == codRecog)
            .Select(s => new { s.Id, s.Codigo }).ToListAsync(ct);
        var mtto = conceptos.FirstOrDefault(c => c.Codigo == codMtto)?.Id;
        var recog = conceptos.FirstOrDefault(c => c.Codigo == codRecog)?.Id;
        var ajustes = await _db.MttoAjustes.FirstOrDefaultAsync(ct);
        var nuevo = ajustes is null;
        if (ajustes is null)
        {
            ajustes = new MttoAjustes { TenantId = tenantId };
            _db.MttoAjustes.Add(ajustes);
        }
        var cambio = false;
        if (ajustes.SubcategoriaId is null && mtto is not null) { ajustes.SubcategoriaId = mtto; cambio = true; }
        if (ajustes.RecogidaSubcategoriaId is null && recog is not null) { ajustes.RecogidaSubcategoriaId = recog; cambio = true; }
        if (cambio || nuevo)
        {
            await _db.SaveChangesAsync(ct);
            if (cambio) { resumen.Add("conceptos elegidos en Programaci\u00f3n"); }
        }

        if (!await _db.MttoTiposEquipo.AnyAsync(ct))
        {
            var p = await _cfg.CrearPlantillaInicialAsync(ct);
            if (p.Ok) { resumen.Add("plantilla de 13 tipos de equipo"); }
        }

        return MttoResult.Bien(codigo: resumen.Count == 0 ? "El taller ya estaba instalado." : "Instalado: " + string.Join("; ", resumen) + ".");
    }

    // ------------------------------------------------------------------------------------------------------------

    private async Task<(List<string> Existentes, int Total)> ExistentesAsync(Kit kit, CancellationToken ct)
    {
        var codForms = kit.Formularios.Select(f => f.Code).ToList();
        var codFlujos = kit.Flujos.Select(f => f.ProcessCode).ToList();
        var codConceptos = kit.Conceptos.Select(c => c.Codigo).ToList();
        var codCategorias = kit.Categorias.Select(c => c.Codigo).ToList();
        var codTableros = kit.Tableros.Select(t => t.Code!).ToList();
        var existentes = new List<string>();
        existentes.AddRange(await _db.FormDefinitions.AsNoTracking().Where(f => codForms.Contains(f.Code)).Select(f => f.Code).Distinct().ToListAsync(ct));
        existentes.AddRange(await _db.WorkflowDefinitions.AsNoTracking().Where(f => codFlujos.Contains(f.ProcessCode)).Select(f => f.ProcessCode).Distinct().ToListAsync(ct));
        existentes.AddRange(await _db.ActividadSubcategorias.AsNoTracking().Where(s => codConceptos.Contains(s.Codigo)).Select(s => s.Codigo).Distinct().ToListAsync(ct));
        existentes.AddRange(await _db.ActividadCategorias.AsNoTracking().Where(s => codCategorias.Contains(s.Codigo)).Select(s => s.Codigo).Distinct().ToListAsync(ct));
        existentes.AddRange(await _db.TaskBoards.AsNoTracking().Where(t => t.Code != null && codTableros.Contains(t.Code)).Select(t => t.Code!).Distinct().ToListAsync(ct));
        var total = codForms.Count + codFlujos.Count + codConceptos.Count + codCategorias.Count + codTableros.Count;
        return (existentes, total);
    }

    private void Insertar(Kit kit, Guid tenantId, Guid responsable)
    {
        var ahora = _clock.GetUtcNow();
        var mapa = new Dictionary<Guid, Guid>();
        void Ids<T>(IEnumerable<T> xs) where T : BaseEntity
        {
            foreach (var x in xs) { mapa[x.Id] = Guid.CreateVersion7(); }
        }
        Ids(kit.Categorias); Ids(kit.Tableros); Ids(kit.Columnas); Ids(kit.Formularios); Ids(kit.Contenedores); Ids(kit.Preguntas);
        Ids(kit.Flujos); Ids(kit.Nodos); Ids(kit.Aristas); Ids(kit.FormulariosNodo); Ids(kit.Conceptos);

        T Fijar<T>(T e) where T : TenantEntity
        {
            Remapear(e, mapa);
            e.TenantId = tenantId;
            e.CreatedAt = ahora;
            e.CreatedBy = null;
            e.UpdatedAt = null;
            e.UpdatedBy = null;
            return e;
        }

        var cargo = new OrgUnit
        {
            TenantId = tenantId,
            Name = NombreCargo,
            Kind = OrgUnitKind.Area,
            Classifier = OrgUnitClassifier.Cargo,
            ResponsibleTenantUserId = responsable,
            Description = "Recibe los pasos de coordinaci\u00f3n del flujo de mantenimientos (ADR-0225).",
            SortOrder = 900,
            CreatedAt = ahora
        };
        _db.OrgUnits.Add(cargo);
        _db.OrgUnitMembers.Add(new OrgUnitMember { TenantId = tenantId, OrgUnitId = cargo.Id, TenantUserId = responsable, IsResponsible = true, CreatedAt = ahora });

        foreach (var x in kit.Categorias) { _db.ActividadCategorias.Add(Fijar(x)); }
        foreach (var x in kit.Tableros) { _db.TaskBoards.Add(Fijar(x)); }
        foreach (var x in kit.Columnas) { _db.TaskBoardColumns.Add(Fijar(x)); }
        foreach (var x in kit.Formularios) { _db.FormDefinitions.Add(Fijar(x)); }
        foreach (var x in kit.Contenedores) { _db.FormContainers.Add(Fijar(x)); }
        foreach (var x in kit.Preguntas) { _db.FormQuestions.Add(Fijar(x)); }
        foreach (var x in kit.Flujos) { _db.WorkflowDefinitions.Add(Fijar(x)); }
        foreach (var x in kit.Nodos) { _db.WorkflowNodes.Add(Fijar(x)); }
        foreach (var x in kit.Aristas) { _db.WorkflowEdges.Add(Fijar(x)); }
        foreach (var x in kit.FormulariosNodo) { _db.WorkflowNodeForms.Add(Fijar(x)); }
        var orden = 0;
        foreach (var nodo in kit.NodosCoordinador)
        {
            _db.WorkflowNodePolicies.Add(new WorkflowNodePolicy
            {
                TenantId = tenantId,
                WorkflowNodeId = mapa[nodo],
                OrgUnitId = cargo.Id,
                SortOrder = orden++,
                CreatedAt = ahora
            });
        }
        foreach (var x in kit.Conceptos) { _db.ActividadSubcategorias.Add(Fijar(x)); }
    }

    /// <summary>
    /// Ids del kit -> ids nuevos en toda propiedad Guid escalar de la entidad. Un Guid opcional que apunta fuera del
    /// kit queda en null; uno obligatorio fuera del kit es un error del recurso.
    /// </summary>
    internal static void Remapear(object e, IReadOnlyDictionary<Guid, Guid> mapa)
    {
        foreach (var p in e.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!p.CanWrite || p.GetIndexParameters().Length > 0) { continue; }
            if (p.Name is nameof(TenantEntity.TenantId) or nameof(BaseEntity.CreatedBy) or nameof(BaseEntity.UpdatedBy)) { continue; }
            if (p.PropertyType == typeof(Guid))
            {
                var v = (Guid)p.GetValue(e)!;
                if (mapa.TryGetValue(v, out var n)) { p.SetValue(e, n); }
                else if (v != Guid.Empty) { throw new InvalidOperationException($"Kit de taller: {e.GetType().Name}.{p.Name} apunta fuera del kit."); }
            }
            else if (p.PropertyType == typeof(Guid?))
            {
                var v = (Guid?)p.GetValue(e);
                if (v is Guid g) { p.SetValue(e, mapa.TryGetValue(g, out var n) ? n : null); }
            }
        }
    }

    private async Task<Guid?> TenantUserIdAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid userId) { return null; }
        return await _db.TenantUsers.Where(u => u.PlatformUserId == userId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct);
    }

    /// <summary>Contenido del recurso embebido, deserializado a las entidades (convencion snake_case de EF).</summary>
    internal sealed class Kit
    {
        public List<ActividadCategoria> Categorias { get; init; } = new();
        public List<TaskBoard> Tableros { get; init; } = new();
        public List<TaskBoardColumn> Columnas { get; init; } = new();
        public List<FormDefinition> Formularios { get; init; } = new();
        public List<FormContainer> Contenedores { get; init; } = new();
        public List<FormQuestion> Preguntas { get; init; } = new();
        public List<WorkflowDefinition> Flujos { get; init; } = new();
        public List<WorkflowNode> Nodos { get; init; } = new();
        public List<WorkflowEdge> Aristas { get; init; } = new();
        public List<WorkflowNodeForm> FormulariosNodo { get; init; } = new();
        public List<Guid> NodosCoordinador { get; init; } = new();
        public List<ActividadSubcategoria> Conceptos { get; init; } = new();
        public Guid ConceptoMantenimiento { get; init; }
        public Guid ConceptoRecogida { get; init; }

        public string CodigoConceptoMantenimiento => Conceptos.Single(c => c.Id == ConceptoMantenimiento).Codigo;
        public string CodigoConceptoRecogida => Conceptos.Single(c => c.Id == ConceptoRecogida).Codigo;

        /// <summary>Cada llamada devuelve instancias NUEVAS (las entidades se agregan al contexto y se mutan).</summary>
        public static Kit Cargar()
        {
            using var s = typeof(MttoKitService).Assembly.GetManifestResourceStream(Recurso)
                ?? throw new InvalidOperationException("Falta el recurso del kit de taller (" + Recurso + ").");
            var kit = JsonSerializer.Deserialize<Kit>(s, Json) ?? throw new InvalidOperationException("Kit de taller vac\u00edo.");
            if (kit.Flujos.Count == 0 || kit.Formularios.Count == 0 || kit.Tableros.Count != 1 || kit.Conceptos.Count == 0)
            {
                throw new InvalidOperationException("Kit de taller incompleto.");
            }
            return kit;
        }
    }
}
