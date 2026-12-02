namespace Ecorex.Application.Requerimientos;

/// <summary>Convencion de la dimension Familia de la matriz de proveedores: la familia de una necesidad vive en
/// su campo propio (ambito Padre) con esta clave. La carga la regla GENERAR_REQUERIMIENTOS_DESDE_TABLA (mapeo
/// dyn:familia) o el usuario a mano.</summary>
public static class RequerimientoFamilia
{
    public const string FieldKey = "familia";
}
