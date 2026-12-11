namespace Ecorex.Application.Pronosticos;

/// <summary>Como le fue a un metodo con un articulo.</summary>
/// <param name="Error">De cada 100 unidades reales, en cuantas se equivoco en los meses escondidos. Null si no se pudo medir.</param>
/// <param name="Nota">Como quedo ajustado o, si no dio resultado, por que.</param>
/// <param name="Fallo">No es que no aplique: se rompio al calcular.</param>
/// <param name="Ciegas">Lo que dijo de los meses escondidos.</param>
public sealed record MetodoMedido(string Id, double[]? P, double? Error, string Nota, bool Fallo, double[]? Ciegas = null);

/// <summary>El pronostico de un articulo.</summary>
/// <param name="Metodo">El metodo que se uso. Null si ninguno pudo: el articulo queda sin pronostico, nunca en cero.</param>
/// <param name="Aviso">Algo que conviene revisar. Null si todo bien.</param>
public sealed record ArticuloCalculado(string? Metodo, double[]? P, double? Error, IReadOnlyList<MetodoMedido> Metodos, string? Aviso);

/// <summary>
/// Calcula un articulo: cada metodo aprende sin ver los ultimos meses, se compara lo que dijo con lo que paso, y el que menos
/// se equivoco pronostica con toda la historia. El error lo mide UN SOLO evaluador, igual para todos. Si un metodo falla, los
/// demas siguen (E15).
/// </summary>
public static class PronosticoCalculo
{
    /// <summary>Cuantos meses hacia adelante se predice.</summary>
    public const int Horizonte = 12;
    /// <summary>Con menos meses que estos para aprender, no se puede probar a ciegas.</summary>
    public const int MinimoParaAprender = 6;

    /// <param name="y">La historia, mes a mes, de la primera venta al ultimo mes completo.</param>
    /// <param name="anios">Con cuantos anios aprende.</param>
    /// <param name="oculto">Cuantos meses se esconden para medir.</param>
    public static ArticuloCalculado Calcular(double[] y, IReadOnlyList<PronosticoMetodo> metodos, int anios, int oculto, int horizonte = Horizonte)
    {
        var corte = y.Length - oculto;
        var entreno = corte > 0 ? Entreno(y[..corte], anios) : null;
        var todo = y[Math.Max(0, y.Length - anios * 12)..];

        var medidos = new List<MetodoMedido>(metodos.Count);
        foreach (var m in metodos)
        {
            var (p, nota, fallo) = Intentar(m, todo, horizonte);
            var ciegas = p is not null && entreno is not null ? Intentar(m, entreno, oculto).P : null;
            medidos.Add(new(m.Id, p, ciegas is null ? null : Error(y[corte..], ciegas, entreno), nota, fallo, ciegas));
        }

        // El de menor error; si ninguno se pudo medir, el primero que pudo predecir (el catalogo va de sencillo a complejo).
        var mejor = medidos.Where(m => m.P is not null).OrderBy(m => m.Error ?? double.MaxValue).FirstOrDefault();
        var fallos = medidos.Where(m => m.Fallo).Select(m => metodos.First(x => x.Id == m.Id).Corto).ToList();
        var aviso = mejor is null ? Sin(y, medidos)
            : fallos.Count > 0 ? $"{string.Join(", ", fallos)} no pudo calcular. Los dem\u00e1s m\u00e9todos siguieron"
            : mejor.Error is null ? (corte < MinimoParaAprender ? "Tiene poca historia: todav\u00eda no se sabe cu\u00e1nto se equivoca" : "No vendi\u00f3 en los meses de prueba: no se sabe cu\u00e1nto se equivoca")
            : null;
        return new ArticuloCalculado(mejor?.Id, mejor?.P, mejor?.Error, medidos, aviso);
    }

    /// <summary>Con que meses aprende un metodo: los ultimos anios de lo que se puede ver. Null si son muy pocos.</summary>
    /// <param name="visto">La historia ya recortada en el corte: lo escondido no llega hasta aqui.</param>
    public static double[]? Entreno(double[] visto, int anios) => visto.Length < MinimoParaAprender ? null : visto[Math.Max(0, visto.Length - anios * 12)..];

    /// <summary>Corre un metodo sin dejar que un problema suyo tumbe a los demas.</summary>
    internal static (double[]? P, string Nota, bool Fallo) Intentar(PronosticoMetodo m, double[] y, int h)
    {
        try
        {
            var r = m.Calcular(y, h);
            return r.P is { } p && (p.Length != h || p.Any(v => !double.IsFinite(v))) ? (null, "El c\u00e1lculo no dio un n\u00famero v\u00e1lido", true) : (r.P, r.Nota, false);
        }
        catch (Exception)
        {
            return (null, "No pudo calcular este art\u00edculo", true);
        }
    }

    /// <summary>De cada 100 unidades reales, en cuantas se equivoco. Null si en esos meses no hubo ventas.</summary>
    /// <param name="entreno">Con lo que aprendio: si ahi habia ventas y predijo puros ceros, no es un pronostico y no puede ganar.</param>
    public static double? Error(double[] real, double[] p, double[]? entreno = null)
    {
        double e = 0, r = 0, s = 0;
        for (var i = 0; i < real.Length; i++) { e += Math.Abs(real[i] - p[i]); r += real[i]; s += p[i]; }
        return r <= 0 || (s == 0 && entreno?.Any(v => v > 0) == true) ? null : e / r * 100;
    }

    private static string Sin(double[] y, List<MetodoMedido> medidos)
        => y.Length < MinimoParaAprender ? $"Solo tiene {(y.Length == 1 ? "1 mes" : $"{y.Length} meses")} de historia"
            : medidos.All(m => m.Fallo) ? "Ning\u00fan m\u00e9todo pudo calcular este art\u00edculo" : "Ninguno de los m\u00e9todos elegidos sirve para este art\u00edculo";
}
