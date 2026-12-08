using Ecorex.Domain.Enums;

namespace Ecorex.Application.Requerimientos;

/// <summary>Convencion de la jerarquia de compras Familia > Grupo > Subgrupo de la matriz de proveedores: cada nivel
/// vive en un campo propio (ambito Padre) de la necesidad con estas claves. Los carga la regla
/// GENERAR_REQUERIMIENTOS_DESDE_TABLA (mapeo dyn:familia / dyn:grupo / dyn:subgrupo) o el usuario a mano. Todos son
/// ABIERTOS: pueden quedar vacios.</summary>
public static class RequerimientoFamilia
{
    public const string FieldKey = "familia";

    /// <summary>Clave del campo propio con el grupo dentro de la familia.</summary>
    public const string GrupoFieldKey = "grupo";

    /// <summary>Clave del campo propio con el subgrupo dentro del grupo.</summary>
    public const string SubgrupoFieldKey = "subgrupo";

    /// <summary>Niveles de la jerarquia en orden (dimension de la matriz + clave del campo propio).</summary>
    public static readonly IReadOnlyList<(RequerimientoDimension Dimension, string FieldKey)> Niveles =
    [
        (RequerimientoDimension.Familia, FieldKey),
        (RequerimientoDimension.GrupoFamilia, GrupoFieldKey),
        (RequerimientoDimension.SubgrupoFamilia, SubgrupoFieldKey),
    ];

    /// <summary>True si la dimension es un nivel de la jerarquia (se guarda por NOMBRE, no por Guid).</summary>
    public static bool EsNivel(RequerimientoDimension dimension) => Niveles.Any(n => n.Dimension == dimension);

    /// <summary>Clave del campo propio de un nivel de la jerarquia (null si la dimension no es un nivel).</summary>
    public static string? CampoDe(RequerimientoDimension dimension)
        => Niveles.Where(n => n.Dimension == dimension).Select(n => n.FieldKey).FirstOrDefault();

    /// <summary>Agrega al mapa de dimensiones de una necesidad su Familia, Grupo y Subgrupo a partir de sus campos
    /// propios (clave, valor). Un valor vacio NO aporta condicion (el dato es abierto): una necesidad sin grupo solo
    /// calza con reglas de Familia sola; una sin familia ni grupo solo con reglas de su item.</summary>
    public static void AgregarDimensiones(IDictionary<RequerimientoDimension, string> map,
        IEnumerable<(string FieldKey, string? Value)> camposPropios)
    {
        foreach (var (key, value) in camposPropios)
        {
            if (string.IsNullOrWhiteSpace(value)) { continue; }
            foreach (var n in Niveles)
            {
                if (string.Equals(key, n.FieldKey, StringComparison.OrdinalIgnoreCase)) { map[n.Dimension] = value.Trim(); }
            }
        }
    }
}

/// <summary>Un nodo de la jerarquia de compras (Familia > Grupo > Subgrupo) tal como aparece en el catalogo
/// configurado. Grupo/Subgrupo null = ese nivel no esta definido en la fila. Alimenta la cascada del editor de reglas
/// (cada lista se filtra por el nivel anterior).</summary>
public sealed record RequerimientoJerarquiaNodo(string Familia, string? Grupo, string? Subgrupo);
