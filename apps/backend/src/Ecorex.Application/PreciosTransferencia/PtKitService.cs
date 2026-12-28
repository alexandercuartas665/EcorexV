using Ecorex.Application.Common;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Deja listo en la empresa lo que PT necesita de los modulos de tareas y flujos (ADR-0268): cargos del organigrama, tablero,
/// un flujo publicado y un concepto por obligacion, y el concepto de la verificacion de RUT e IFE. Usa las tablas normales:
/// despues se editan en sus pantallas. Todo o nada; si ya esta instalado no hace nada.
/// </summary>
public interface IPtKitService
{
    Task<bool> InstaladoAsync(CancellationToken ct = default);
    Task<PtResult> InstalarAsync(CancellationToken ct = default);
}

public sealed class PtKitService(IApplicationDbContext db, ITenantContext tenant, IPtParametrosService parametros) : IPtKitService
{
    public const string ClaveRut = "RUT";
    public const string CodigoTablero = "PT";
    private const string CodigoCategoria = "CAT-PT";

    public static readonly IReadOnlyList<string> Columnas =
        ["Por iniciar", "Insumos del cliente", "Validaci\u00f3n (C-ARR)", "An\u00e1lisis", "Documento y QA", "Aprobaci\u00f3n (C-EMI)", "Presentado"];

    /// <summary>Paso de un flujo. Con <paramref name="Devuelve"/> es una compuerta que decide una persona: Aprobado sigue, Devuelto repite ese paso.</summary>
    private sealed record Paso(string Id, string Nombre, int Columna, PtRol Rol, string? Devuelve = null);

    // Los pasos del cliente los cierra por ahora el gerente (decision D3): pasan al cliente cuando exista su portal.
    private static IReadOnlyList<Paso> Pasos(PtObligacion o)
    {
        Paso arr = new("C_ARR", "Validar insumos (C-ARR)", 2, PtRol.Socio, "Insumos");
        Paso Emi(string vuelve) => new("C_EMI", "Aprobar emisi\u00f3n (C-EMI)", 5, PtRol.Socio, vuelve);
        Paso presenta = new("Presentar", "El cliente presenta y carga el acuse", 6, PtRol.Gerente);
        return o switch
        {
            PtObligacion.DI =>
            [
                new("Insumos", "Solicitar insumos al cliente", 1, PtRol.Gerente), arr,
                new("Matriz", "Validar la matriz y calcular la sujeci\u00f3n", 3, PtRol.Gerente),
                new("Formato", "Preparar formato 1125 y F120", 4, PtRol.Documentador), Emi("Formato"), presenta,
            ],
            PtObligacion.IL =>
            [
                new("Insumos", "Solicitar insumos al cliente", 1, PtRol.Gerente), arr,
                new("Analisis", "An\u00e1lisis funcional y econ\u00f3mico", 3, PtRol.Documentador),
                new("Documento", "Redacci\u00f3n del documento y QA", 4, PtRol.Documentador), Emi("Documento"), presenta,
            ],
            PtObligacion.IM =>
            [
                new("Insumos", "Solicitar informaci\u00f3n del grupo", 1, PtRol.Gerente),
                new("C_AM", "Validar la informaci\u00f3n del grupo (C-AM)", 3, PtRol.Socio, "Insumos"),
                new("Documento", "Redacci\u00f3n IM-1 a IM-5 y QA", 4, PtRol.Documentador), Emi("Documento"), presenta,
            ],
            _ =>
            [
                new("Entidad", "Confirmar la entidad que presenta", 1, PtRol.Gerente),
                new("Notificacion", "Preparar la notificaci\u00f3n", 4, PtRol.Gerente),
                new("Presentar", "El cliente la presenta y carga el soporte", 6, PtRol.Gerente),
            ],
        };
    }

    public Task<bool> InstaladoAsync(CancellationToken ct = default) => db.PtConceptos.AnyAsync(c => c.Clave == ClaveRut, ct);

    public async Task<PtResult> InstalarAsync(CancellationToken ct = default)
    {
        if (tenant.TenantId is not Guid tenantId) { return PtResult.Mal("No hay empresa activa."); }
        var yo = await parametros.YoAsync(ct);
        if (!yo.PuedeAsignarRoles && yo.Rol != PtRol.Socio) { return PtResult.Mal("Los flujos los instala un administrador de la empresa o el socio"); }
        return await InstalarAsync(tenantId, ct);
    }

    /// <summary>Sin revisar quien lo pide: lo usa la carga de ejemplos.</summary>
    internal async Task<PtResult> InstalarAsync(Guid tenantId, CancellationToken ct)
    {
        if (await InstaladoAsync(ct))
        {
            // Empresas que instalaron los flujos antes de que existieran los formularios.
            var f = await PtFormInstalador.AgregarAsync(db, tenantId, ct);
            if (f == 0) { return PtResult.Bien("Los flujos ya estaban instalados"); }
            await db.SaveChangesAsync(ct);
            return PtResult.Bien($"Los flujos ya estaban instalados; se agregaron {f} formularios");
        }
        var procesos = PtObligaciones.Todas.Select(PtObligaciones.Flujo).ToList();
        var chocan = new List<string>();
        chocan.AddRange(await db.WorkflowDefinitions.AsNoTracking().Where(d => procesos.Contains(d.ProcessCode)).Select(d => "flujo " + d.ProcessCode).Distinct().ToListAsync(ct));
        chocan.AddRange(await db.ActividadCategorias.AsNoTracking().Where(c => c.Codigo == CodigoCategoria).Select(c => "categor\u00eda " + c.Codigo).ToListAsync(ct));
        chocan.AddRange(await db.ActividadSubcategorias.AsNoTracking().Where(c => c.Codigo.StartsWith(CodigoCategoria + "-")).Select(c => "concepto " + c.Codigo).ToListAsync(ct));
        chocan.AddRange(await db.TaskBoards.AsNoTracking().Where(b => b.Code == CodigoTablero).Select(b => "tablero " + b.Code).ToListAsync(ct));
        if (chocan.Count > 0) { return PtResult.Mal($"Ya existen piezas con los mismos c\u00f3digos ({string.Join(", ", chocan)}): c\u00e1mbielas antes de instalar"); }

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var cargos = new Dictionary<PtRol, Guid>();
        foreach (var rol in new[] { PtRol.Gerente, PtRol.Socio, PtRol.Documentador, PtRol.Calidad })
        {
            var u = new OrgUnit
            {
                TenantId = tenantId,
                Name = "PT - " + PtParametrosService.RolTexto(rol).ToUpperInvariant(),
                Kind = OrgUnitKind.Area,
                Classifier = OrgUnitClassifier.Cargo,
                Description = "Recibe los pasos de los flujos de Precios de Transferencia. Sus personas salen de los roles del m\u00f3dulo.",
                SortOrder = 910 + (int)rol,
            };
            db.OrgUnits.Add(u);
            db.PtCargos.Add(new PtCargo { TenantId = tenantId, Rol = rol, OrgUnitId = u.Id });
            cargos[rol] = u.Id;
        }

        var tablero = new TaskBoard
        {
            TenantId = tenantId,
            Code = CodigoTablero,
            Name = "Precios de Transferencia",
            Description = "Una tarjeta por flujo disparado. La etapa la mueve el flujo.",
            Kind = TaskBoardKind.Activities,
            Color = "#2563EB",
            AutoArchiveDoneDays = 0,
        };
        db.TaskBoards.Add(tablero);
        // Ninguna columna es "de cierre": llegar a ella arrastrando cancelaria el flujo. La tarea termina cuando termina su flujo.
        var columnas = Columnas.Select((c, i) => new TaskBoardColumn { TenantId = tenantId, BoardId = tablero.Id, Name = c, SortOrder = i }).ToList();
        db.TaskBoardColumns.AddRange(columnas);

        var categoria = new ActividadCategoria { TenantId = tenantId, Codigo = CodigoCategoria, Nombre = "Precios de transferencia", SortOrder = 900 };
        db.ActividadCategorias.Add(categoria);
        void Concepto(string clave, int n, string nombre, Guid? flujo)
        {
            var s = new ActividadSubcategoria { TenantId = tenantId, CategoriaId = categoria.Id, Codigo = $"{CodigoCategoria}-{n:00}", Nombre = nombre, SortOrder = n, WorkflowDefinitionId = flujo, TaskBoardId = tablero.Id };
            db.ActividadSubcategorias.Add(s);
            db.PtConceptos.Add(new PtConcepto { TenantId = tenantId, Clave = clave, SubcategoriaId = s.Id });
        }
        foreach (var o in PtObligaciones.Todas) { Concepto(o.ToString(), (int)o, PtObligaciones.Nombre(o), Flujo(tenantId, o, tablero.Id, columnas, cargos)); }
        await PtFormInstalador.AgregarAsync(db, tenantId, ct);
        Concepto(ClaveRut, 5, "Verificar RUT e IFE del representante", null);
        await db.SaveChangesAsync(ct);
        await SincronizarCargosAsync(db, tenantId, ct);
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return PtResult.Bien($"Instalados el tablero {tablero.Name}, {PtObligaciones.Todas.Count} flujos y sus conceptos");
    }

    private Guid Flujo(Guid tenantId, PtObligacion o, Guid tablero, IReadOnlyList<TaskBoardColumn> columnas, IReadOnlyDictionary<PtRol, Guid> cargos)
    {
        var def = new WorkflowDefinition
        {
            TenantId = tenantId,
            ProcessCode = PtObligaciones.Flujo(o),
            Name = "PT - " + PtObligaciones.Nombre(o),
            Category = "Precios de transferencia",
            IsPublished = true,
            ReopenFormsOnRestart = true,
        };
        var nodos = new List<WorkflowNode>();
        var aristas = new List<WorkflowEdge>();
        WorkflowNode Nodo(string id, string nombre, WorkflowNodeType tipo, int columna, int fila = 0)
        {
            var (w, h) = BpmnXmlWriter.DefaultSize(tipo);
            var n = new WorkflowNode
            {
                TenantId = tenantId,
                DefinitionId = def.Id,
                BpmnElementId = id,
                Name = nombre,
                NodeType = tipo,
                StepNumber = nodos.Count + 1,
                X = 130 + columna * 190 - w / 2,
                Y = 120 + fila * 140 - h / 2,
                W = w,
                H = h,
            };
            nodos.Add(n);
            return n;
        }
        void Une(WorkflowNode a, WorkflowNode b, string? nombre = null) => aristas.Add(new WorkflowEdge
        {
            TenantId = tenantId,
            DefinitionId = def.Id,
            SourceNodeId = a.Id,
            TargetNodeId = b.Id,
            BpmnElementId = $"F_{a.BpmnElementId}_{b.BpmnElementId}",
            Name = nombre,
        });

        var pasos = Pasos(o);
        var previo = Nodo("Inicio", "Inicio", WorkflowNodeType.StartEvent, 0);
        string? salida = null;
        for (var i = 0; i < pasos.Count; i++)
        {
            var p = pasos[i];
            var n = Nodo(p.Id, p.Nombre, p.Devuelve is null ? WorkflowNodeType.Task : WorkflowNodeType.ExclusiveGateway, i + 1);
            n.AllowsAssignment = true;
            n.TargetBoardId = tablero;
            n.TargetColumnId = columnas[p.Columna].Id;
            db.WorkflowNodePolicies.Add(new WorkflowNodePolicy { TenantId = tenantId, WorkflowNodeId = n.Id, OrgUnitId = cargos[p.Rol] });
            Une(previo, n, salida);
            salida = null;
            if (p.Devuelve is string vuelve)
            {
                var destino = nodos.First(x => x.BpmnElementId == vuelve);
                var d = Nodo("Devuelto_" + p.Id, "Devolver a: " + destino.Name, WorkflowNodeType.Task, i + 1, 1);
                d.RestartNodeId = destino.Id;
                Une(n, d, "Devuelto");
                salida = "Aprobado";
            }
            previo = n;
        }
        var fin = Nodo("Fin", "Fin", WorkflowNodeType.EndEvent, pasos.Count + 1);
        fin.TargetBoardId = tablero;
        fin.TargetColumnId = columnas[^1].Id;
        Une(previo, fin);

        var ids = nodos.ToDictionary(n => n.Id, n => n.BpmnElementId);
        def.BpmnXml = BpmnXmlWriter.Write(def.ProcessCode,
            nodos.Select(n => new BpmnWriterNode(n.BpmnElementId, n.Name, n.NodeType, n.X, n.Y, n.W!.Value, n.H!.Value)).ToList(),
            aristas.Select(a => new BpmnWriterEdge(a.BpmnElementId!, ids[a.SourceNodeId], ids[a.TargetNodeId], a.Name, null)).ToList());
        db.WorkflowDefinitions.Add(def);
        db.WorkflowNodes.AddRange(nodos);
        db.WorkflowEdges.AddRange(aristas);
        return def.Id;
    }

    /// <summary>Pone en cada cargo a las personas que hoy tienen su rol. Lee lo ya guardado y no guarda.</summary>
    internal static async Task SincronizarCargosAsync(IApplicationDbContext db, Guid tenantId, CancellationToken ct)
    {
        var cargos = await db.PtCargos.Include(c => c.OrgUnit).ToListAsync(ct);
        if (cargos.Count == 0) { return; }
        var unidades = cargos.Select(c => c.OrgUnitId).ToList();
        var roles = (await db.PtMiembros.AsNoTracking().ToListAsync(ct)).ToLookup(m => m.Rol, m => m.TenantUserId);
        var actuales = (await db.OrgUnitMembers.Where(m => unidades.Contains(m.OrgUnitId)).ToListAsync(ct)).ToLookup(m => m.OrgUnitId);
        foreach (var c in cargos)
        {
            var deben = roles[c.Rol].ToHashSet();
            foreach (var m in actuales[c.OrgUnitId].Where(m => !deben.Contains(m.TenantUserId))) { db.OrgUnitMembers.Remove(m); }
            foreach (var u in deben.Except(actuales[c.OrgUnitId].Select(m => m.TenantUserId)))
            {
                db.OrgUnitMembers.Add(new OrgUnitMember { TenantId = tenantId, OrgUnitId = c.OrgUnitId, TenantUserId = u });
            }
            if (c.OrgUnit!.ResponsibleTenantUserId is not Guid r || !deben.Contains(r)) { c.OrgUnit.ResponsibleTenantUserId = deben.Count == 0 ? null : deben.Order().First(); }
        }
    }
}
