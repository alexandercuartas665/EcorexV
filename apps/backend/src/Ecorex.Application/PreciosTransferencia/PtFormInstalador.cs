using System.Text.Encodings.Web;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Deja los formularios FORX-201 a 207 en el constructor. El portal toma de alli el nombre y la ayuda de cada campo; las secciones,
/// los calculos y las validaciones son de <see cref="PtFormCatalogo"/> y <see cref="PtFormReglas"/>. Solo crea lo que falta.
/// </summary>
internal static class PtFormInstalador
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Agrega al contexto los que falten y no guarda. Devuelve cuantos.</summary>
    public static async Task<int> AgregarAsync(IApplicationDbContext db, Guid tenantId, CancellationToken ct)
    {
        var codigos = PtFormCatalogo.Todos.Select(d => d.Codigo).ToList();
        var hay = await db.FormDefinitions.AsNoTracking().Where(f => codigos.Contains(f.Code)).Select(f => f.Code).ToListAsync(ct);
        var faltan = PtFormCatalogo.Todos.Where(d => !hay.Contains(d.Codigo)).ToList();
        foreach (var d in faltan) { Agregar(db, tenantId, d); }
        return faltan.Count;
    }

    private static void Agregar(IApplicationDbContext db, Guid tenantId, PtFormDef d)
    {
        var f = new FormDefinition { TenantId = tenantId, Code = d.Codigo, Title = "PT \u00b7 " + d.Titulo, Description = d.Descripcion, Status = FormStatus.Active };
        db.FormDefinitions.Add(f);
        var n = 0;
        foreach (var s in d.Secciones)
        {
            var c = new FormContainer { TenantId = tenantId, DefinitionId = f.Id, Name = $"{d.Clave}.{s.Codigo} \u00b7 {s.Nombre}", ContainerType = FormContainerType.Section, SortOrder = n };
            db.FormContainers.Add(c);
            foreach (var q in d.Campos.Where(q => q.Seccion == s.Codigo))
            {
                db.FormQuestions.Add(new FormQuestion
                {
                    TenantId = tenantId,
                    DefinitionId = f.Id,
                    ContainerId = c.Id,
                    FieldCode = q.Clave,
                    Label = q.Nombre,
                    HelpText = q.Ayuda,
                    ControlType = Control(q.Tipo),
                    OptionsJson = Opciones(q),
                    Required = q.Obligatorio,
                    IsReadOnly = q.Tipo == PtCampoTipo.Calculo,
                    SortOrder = n++,
                    Width = q.Ancho * 2,
                });
            }
        }
    }

    private static FormControlType Control(PtCampoTipo t) => t switch
    {
        PtCampoTipo.Parrafo => FormControlType.TextArea,
        PtCampoTipo.Entero or PtCampoTipo.Pesos or PtCampoTipo.Porcentaje or PtCampoTipo.Tasa => FormControlType.Number,
        PtCampoTipo.Lista => FormControlType.Select,
        PtCampoTipo.Varias => FormControlType.MultiCheck,
        PtCampoTipo.Tabla => FormControlType.GridDetail,
        PtCampoTipo.Matriz => FormControlType.FixedMatrix,
        PtCampoTipo.Archivo => FormControlType.File,
        _ => FormControlType.Text,
    };

    private static string? Opciones(PtCampo q) => q.Tipo switch
    {
        PtCampoTipo.Lista or PtCampoTipo.Varias => JsonSerializer.Serialize(q.Opciones.Select((o, i) => new { id = $"o{i + 1}", label = o, value = o }), Json),
        PtCampoTipo.Tabla => JsonSerializer.Serialize(q.Columnas.Select(c => new { id = c.Clave, label = c.Nombre, type = Control(c.Tipo) == FormControlType.Number ? "number" : "text" }), Json),
        PtCampoTipo.Matriz => JsonSerializer.Serialize(new
        {
            rows = PtFormCatalogo.Riesgos.Select(r => new { id = r.Id, label = $"{r.Familia}: {r.Nombre}" }),
            cols = new[] { new { id = "aplica", label = "\u00bfAplica?" }, new { id = "prob", label = "Probabilidad" }, new { id = "imp", label = "Impacto" }, new { id = "ctrl", label = "Control" } },
        }, Json),
        _ => null,
    };
}
