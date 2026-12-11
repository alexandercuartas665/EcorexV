namespace Ecorex.Application.Forms;

/// <summary>
/// Secciones "Editables en la vista movil" (FormContainer.EditableOnMobile): en el tablero movil sus campos se
/// cambian aunque el formulario ya este Enviado o venga de la tarea origen. Una seccion marcada arrastra a todo
/// lo que tenga dentro (subcontenedores). La misma regla la usan el renderer (que campos habilita) y el servidor
/// (que campos acepta al guardar), para que el celular no pueda escribir fuera de esas secciones.
/// </summary>
public static class FormMobileSections
{
    /// <summary>Ids de los contenedores editables en el movil: los marcados y todos sus descendientes.</summary>
    public static HashSet<Guid> EditableContainerIds(IEnumerable<(Guid Id, Guid? ParentId, bool EditableOnMobile)> containers)
    {
        var list = containers.ToList();
        var parentOf = list.ToDictionary(c => c.Id, c => c.ParentId);
        var flagged = list.Where(c => c.EditableOnMobile).Select(c => c.Id).ToHashSet();
        var result = new HashSet<Guid>();
        if (flagged.Count == 0) { return result; }
        foreach (var c in list)
        {
            // Sube por la cadena de padres (con tope, por si hubiera un ciclo en datos viejos).
            Guid? cur = c.Id;
            for (var depth = 0; depth < 32 && cur is Guid id; depth++)
            {
                if (flagged.Contains(id)) { result.Add(c.Id); break; }
                cur = parentOf.TryGetValue(id, out var p) ? p : null;
            }
        }
        return result;
    }

    /// <summary>Codigos de campo que quedan dentro de una seccion editable en el movil.</summary>
    public static HashSet<string> EditableFieldCodes(
        IEnumerable<(Guid Id, Guid? ParentId, bool EditableOnMobile)> containers,
        IEnumerable<(Guid? ContainerId, string FieldCode)> questions)
    {
        var zone = EditableContainerIds(containers);
        return questions.Where(q => q.ContainerId is Guid cid && zone.Contains(cid))
            .Select(q => q.FieldCode).ToHashSet(StringComparer.Ordinal);
    }
}
