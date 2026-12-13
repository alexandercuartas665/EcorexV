using Ecorex.Application.Pronosticos;

namespace Ecorex.SuperAdmin.Components.Pages.Pronosticos;

/// <summary>Una fila de la tabla de resultados: el articulo y el valor de los campos propios.</summary>
public sealed class ModeloFila(PronosticoFila f)
{
    public PronosticoFila F => f;
    /// <summary>Lo escrito a mano, tal como se guarda.</summary>
    public Dictionary<string, string> Escrito { get; } = [];
    /// <summary>El resultado de los campos calculados.</summary>
    public Dictionary<string, object?> Calculado { get; } = [];

    /// <summary>El valor de una columna del sistema o de un campo propio.</summary>
    public object? Valor(string clave, IReadOnlyDictionary<string, PronosticoCampo> campos)
        => !campos.TryGetValue(clave, out var c) ? PronosticoColumnas.Valor(f, clave)
            : c.Tipo == CampoTipo.Calculado ? Calculado.GetValueOrDefault(clave)
            : PronosticoColumnas.Escrito(c, Escrito.GetValueOrDefault(clave));

    /// <summary>Vuelve a calcular los campos de todas las filas.</summary>
    public static void Calcular(IReadOnlyList<ModeloFila> filas, IReadOnlyList<PronosticoCampo> campos, DateOnly hoy)
    {
        foreach (var (clave, v) in Calculos(filas, campos, hoy))
        {
            for (var i = 0; i < filas.Count; i++) { filas[i].Calculado[clave] = v[i]; }
        }
    }

    /// <summary>Los resultados, sin guardarlos en las filas (para la vista previa de un campo).</summary>
    public static Dictionary<string, object?[]> Calculos(IReadOnlyList<ModeloFila> filas, IReadOnlyList<PronosticoCampo> campos, DateOnly hoy)
    {
        var porClave = campos.ToDictionary(c => c.Clave);
        return PronosticoCampos.Calcular(filas.Count, (k, i) => filas[i].Valor(k, porClave), campos, hoy);
    }

    /// <summary>Un numero listo para la tabla. Null si no es un numero que se pueda mostrar.</summary>
    public static decimal? Num(object? v) => v is double d && double.IsFinite(d) && Math.Abs(d) < 1e27 ? (decimal)d : null;

    /// <summary>El valor de un campo, como se lee en pantalla.</summary>
    public static string Texto(PronosticoCampo c, object? v) => v switch
    {
        null => "",
        bool b => b ? "S\u00ed" : "No",
        DateOnly d => d.ToString("dd/MM/yyyy", PronosticoFmt.Co),
        double => Num(v) is not { } n ? "" : c.Formato switch
        {
            CampoFormato.Pesos => (n < 0 ? "-$ " : "$ ") + Math.Abs(n).ToString("N" + c.Decimales, PronosticoFmt.Co),
            CampoFormato.Porcentaje => n.ToString("N" + c.Decimales, PronosticoFmt.Co) + "%",
            _ => n.ToString(c.Tipo == CampoTipo.Numero ? "#,##0.##########" : "N" + c.Decimales, PronosticoFmt.Co)
        },
        _ => v.ToString() ?? ""
    };
}
