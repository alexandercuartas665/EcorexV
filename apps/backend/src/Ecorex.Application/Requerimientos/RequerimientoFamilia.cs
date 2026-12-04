using Ecorex.Domain.Enums;

namespace Ecorex.Application.Requerimientos;

/// <summary>Convencion de las dimensiones Familia y Grupo de familia de la matriz de proveedores: viven en campos
/// propios (ambito Padre) de la necesidad con estas claves. Las carga la regla GENERAR_REQUERIMIENTOS_DESDE_TABLA
/// (mapeo dyn:familia / dyn:grupo) o el usuario a mano. Ambas son ABIERTAS: pueden quedar vacias.</summary>
public static class RequerimientoFamilia
{
    public const string FieldKey = "familia";

    /// <summary>Clave del campo propio con el grupo dentro de la familia.</summary>
    public const string GrupoFieldKey = "grupo";

    /// <summary>Agrega al mapa de dimensiones de una necesidad su Familia y su Grupo de familia a partir de sus
    /// campos propios (clave, valor). Un valor vacio NO aporta condicion (el dato es abierto): una necesidad sin
    /// grupo solo calza con reglas de Familia sola; una sin familia ni grupo solo con reglas de su item.</summary>
    public static void AgregarDimensiones(IDictionary<RequerimientoDimension, string> map,
        IEnumerable<(string FieldKey, string? Value)> camposPropios)
    {
        foreach (var (key, value) in camposPropios)
        {
            if (string.IsNullOrWhiteSpace(value)) { continue; }
            if (string.Equals(key, FieldKey, StringComparison.OrdinalIgnoreCase))
            {
                map[RequerimientoDimension.Familia] = value.Trim();
            }
            else if (string.Equals(key, GrupoFieldKey, StringComparison.OrdinalIgnoreCase))
            {
                map[RequerimientoDimension.GrupoFamilia] = value.Trim();
            }
        }
    }
}
