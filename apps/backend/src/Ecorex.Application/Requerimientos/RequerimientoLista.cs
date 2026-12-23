using Ecorex.Domain.Enums;

namespace Ecorex.Application.Requerimientos;

/// <summary>Reglas de la lista de necesidades: que tan urgente es cada una y que datos le faltan. Puras, sin IO.</summary>
public static class RequerimientoLista
{
    /// <summary>Datos sin los que una necesidad no se puede priorizar ni cotizar bien. Al crear a mano son obligatorios;
    /// las que llegan de una requisicion no se rechazan, solo se marcan incompletas.</summary>
    public static IReadOnlyList<string> Faltantes(string? area, string? unidad, DateTimeOffset? fechaNecesidad)
    {
        var faltan = new List<string>(3);
        if (fechaNecesidad is null) { faltan.Add("fecha de necesidad"); }
        if (string.IsNullOrWhiteSpace(unidad)) { faltan.Add("unidad"); }
        if (string.IsNullOrWhiteSpace(area)) { faltan.Add("area"); }
        return faltan;
    }

    /// <summary>Aun hay que comprarla: no tiene la compra ejecutada ni esta cerrada.</summary>
    public static bool Pendiente(RequerimientoEstado estado)
        => estado is not (RequerimientoEstado.Ejecutado or RequerimientoEstado.Cerrado);

    /// <summary>Se necesitaba antes de hoy y sigue sin comprarse.</summary>
    public static bool Vencida(RequerimientoEstado estado, DateTimeOffset? fechaNecesidad, DateTime hoy)
        => Pendiente(estado) && fechaNecesidad is { } f && f.Date < hoy.Date;

    /// <summary>Lo mas urgente primero: las pendientes por fecha de necesidad, las pendientes sin fecha y, al final, lo ya
    /// comprado. En empate, por nombre.</summary>
    public static IReadOnlyList<RequerimientoDto> PorUrgencia(IEnumerable<RequerimientoDto> filas)
        => GruposPorUrgencia(filas.Select(f => new[] { f })).Select(g => g[0]).ToList();

    /// <summary>Igual que <see cref="PorUrgencia"/>, para lineas consolidadas: cada grupo vale lo que su necesidad mas urgente.</summary>
    public static IReadOnlyList<TGrupo> GruposPorUrgencia<TGrupo>(IEnumerable<TGrupo> grupos)
        where TGrupo : IReadOnlyList<RequerimientoDto>
        => grupos
            .OrderBy(g => g.Min(Tramo))
            .ThenBy(g => FechaMasUrgente(g) ?? DateTimeOffset.MaxValue)
            .ThenBy(g => g[0].ItemNombre ?? g[0].Descripcion, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>La fecha de necesidad mas cercana entre las pendientes; si no queda ninguna pendiente, entre todas.</summary>
    public static DateTimeOffset? FechaMasUrgente(IReadOnlyList<RequerimientoDto> grupo)
        => grupo.Any(r => Pendiente(r.Estado))
            ? grupo.Where(r => Pendiente(r.Estado)).Min(r => r.FechaNecesidad)
            : grupo.Min(r => r.FechaNecesidad);

    private static int Tramo(RequerimientoDto r) => !Pendiente(r.Estado) ? 2 : r.FechaNecesidad is null ? 1 : 0;
}
