namespace Ecorex.Application.Forms;

/// <summary>Respuesta anclada a la tarea padre, con lo necesario para saber si sigue vigente.</summary>
public sealed record ParentForm(Guid Id, Guid DefinitionId, bool IsActive, Guid? DerivedFromId, bool IsOriginal);

/// <summary>
/// Que formularios del padre ve la tarea hija de un salto de flujo (ADR-0076): los vigentes. Si el padre tuvo varias
/// cotizaciones, la orden de trabajo solo debe mostrar la que se vendio y la orden que salio de ella. Por formulario:
/// 1. el marcado como activo (ADR-0065); 2. si nadie marco, los que originaron otro registro (ADR-0078);
/// 3. si tampoco, y no son registros derivados, el que la ficha toma por activo: el original o el mas antiguo.
/// Un registro derivado de una respuesta que quedo fuera tambien queda fuera, salvo que sea lo unico de su formulario.
/// </summary>
public static class ParentFormSelection
{
    /// <summary>Ids vigentes. <paramref name="forms"/> viene del mas antiguo al mas nuevo.</summary>
    public static HashSet<Guid> Current(IReadOnlyList<ParentForm> forms)
    {
        var origins = forms.Where(f => f.DerivedFromId is not null).Select(f => f.DerivedFromId!.Value).ToHashSet();
        var groups = forms.GroupBy(f => f.DefinitionId).Select(g => Pick([.. g], origins)).ToList();
        var known = forms.Select(f => f.Id).ToHashSet();
        var kept = groups.SelectMany(g => g).Select(f => f.Id).ToHashSet();
        foreach (var group in groups)
        {
            var orphans = group.Where(f => !f.IsActive && f.DerivedFromId is Guid from && known.Contains(from) && !kept.Contains(from)).ToList();
            if (orphans.Count < group.Count) { kept.ExceptWith(orphans.Select(f => f.Id)); }
        }
        return kept;
    }

    private static List<ParentForm> Pick(List<ParentForm> group, HashSet<Guid> origins)
    {
        if (group.Count == 1) { return group; }
        var active = group.Where(f => f.IsActive).ToList();
        if (active.Count > 0) { return active; }
        var origin = group.Where(f => origins.Contains(f.Id)).ToList();
        if (origin.Count > 0) { return origin; }
        return group.Any(f => f.DerivedFromId is not null) ? group : [group.FirstOrDefault(f => f.IsOriginal) ?? group[0]];
    }
}
