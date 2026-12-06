using System.Globalization;
using System.Text;

namespace Ecorex.Application.Requerimientos;

/// <summary>Fila diligenciada en el formulario de RECEPCION de mercancia: producto (clave), cantidad recibida,
/// novedad (sin novedad / faltante / sobrante / danado / no corresponde) y observacion.</summary>
public sealed record OcRecepcionFila(string Clave, decimal Recibida, string? Novedad, string? Observacion);

/// <summary>Linea de la Orden de compra (division del requerimiento) contra la que se empata la recepcion.</summary>
public sealed record OcRecepcionLinea(Guid HijoId, string Clave, decimal Pedida);

/// <summary>Resultado por linea: lo recibido que le toco, si quedo COMPLETA (recibido &gt;= pedido y sin novedad)
/// y la novedad/observacion reportada para su producto.</summary>
public sealed record OcRecepcionResultado(Guid HijoId, decimal Pedida, decimal Recibida, bool Completa,
    string? Novedad, string? Observacion);

/// <summary>Empate de la recepcion de mercancia contra las lineas de la Orden de compra (puro, sin IO). Las filas
/// se agrupan por clave de producto (se suman las cantidades recibidas); si la OC tiene varias lineas del mismo
/// producto, lo recibido se reparte en orden (cada una hasta lo pedido; la ultima absorbe el sobrante). Una linea
/// esta COMPLETA si le llego al menos lo pedido y su producto no reporta novedad (un "Faltante" se da por resuelto
/// cuando la cantidad ya esta completa: p.ej. tras la reposicion). Varias ENTREGAS (recepcion inicial +
/// reposiciones) se consolidan con <see cref="Consolidar"/>: se suman las cantidades y la novedad vigente de cada
/// producto es la de la entrega mas reciente que lo trae.</summary>
public static class OcRecepcion
{
    /// <summary>True si la novedad esta vacia o dice "sin novedad"/"ninguna"/"ok"/"conforme" (sin tildes ni mayusculas).</summary>
    public static bool EsSinNovedad(string? novedad)
    {
        var n = Normalizar(novedad);
        return n.Length == 0 || n.StartsWith("sin novedad", StringComparison.Ordinal) || n is "ninguna" or "ninguno"
            or "ok" or "conforme" or "no" or "sin" or "n/a" or "na";
    }

    /// <summary>True si la novedad es un FALTANTE (llego menos): se resuelve sola cuando la cantidad se completa.</summary>
    public static bool EsFaltante(string? novedad) => Normalizar(novedad).StartsWith("faltant", StringComparison.Ordinal);

    /// <summary>Consolida varias entregas (en orden cronologico) en una fila por producto: cantidades SUMADAS, la
    /// novedad de la entrega MAS RECIENTE que trae el producto y las observaciones unidas sin repetir.</summary>
    public static IReadOnlyList<OcRecepcionFila> Consolidar(IReadOnlyList<IReadOnlyList<OcRecepcionFila>> entregas)
    {
        var orden = new List<string>();
        var acum = new Dictionary<string, (decimal Recibida, string? Novedad, List<string> Obs)>(StringComparer.Ordinal);
        foreach (var entrega in entregas)
        {
            foreach (var g in entrega.Where(f => !string.IsNullOrWhiteSpace(f.Clave)).GroupBy(f => f.Clave, StringComparer.Ordinal))
            {
                if (!acum.TryGetValue(g.Key, out var a)) { a = (0m, null, new List<string>()); orden.Add(g.Key); }
                a.Recibida += g.Sum(f => Math.Max(0m, f.Recibida));
                a.Novedad = g.Select(f => f.Novedad).FirstOrDefault(n => !EsSinNovedad(n));   // la de ESTA entrega
                foreach (var o in g.Select(f => f.Observacion?.Trim()).Where(o => !string.IsNullOrEmpty(o)))
                {
                    if (!a.Obs.Contains(o!, StringComparer.Ordinal)) { a.Obs.Add(o!); }
                }
                acum[g.Key] = a;
            }
        }
        return orden.Select(k => new OcRecepcionFila(k, acum[k].Recibida, acum[k].Novedad,
            acum[k].Obs.Count == 0 ? null : string.Join(" | ", acum[k].Obs))).ToList();
    }

    /// <summary>Cantidad que aun falta por recibir de una linea: lo pedido menos lo recibido; si la cantidad esta
    /// completa pero hay novedad (p.ej. danado / no corresponde), se repone lo pedido. 0 si la linea esta completa.</summary>
    public static decimal PorReponer(OcRecepcionResultado r)
    {
        if (r.Completa) { return 0m; }
        var falta = r.Pedida - r.Recibida;
        return falta > 0m ? falta : r.Pedida;
    }

    public static IReadOnlyList<OcRecepcionResultado> Evaluar(IReadOnlyList<OcRecepcionLinea> lineas, IReadOnlyList<OcRecepcionFila> filas)
    {
        var porClave = filas
            .Where(f => !string.IsNullOrWhiteSpace(f.Clave))
            .GroupBy(f => f.Clave, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (
                Recibida: g.Sum(f => Math.Max(0m, f.Recibida)),
                Novedad: g.Select(f => f.Novedad).FirstOrDefault(n => !EsSinNovedad(n)),
                Observacion: string.Join(" | ", g.Select(f => f.Observacion?.Trim()).Where(o => !string.IsNullOrEmpty(o)))),
                StringComparer.Ordinal);

        var res = new List<OcRecepcionResultado>(lineas.Count);
        foreach (var grupo in lineas.Select((l, i) => (l, i)).GroupBy(x => x.l.Clave, StringComparer.Ordinal))
        {
            var items = grupo.OrderBy(x => x.i).ToList();
            porClave.TryGetValue(grupo.Key, out var info);
            var disponible = info.Recibida;
            for (var k = 0; k < items.Count; k++)
            {
                var l = items[k].l;
                var toca = k == items.Count - 1 ? disponible : Math.Min(disponible, Math.Max(0m, l.Pedida));
                disponible -= toca;
                var completa = toca >= l.Pedida && l.Pedida > 0m && (EsSinNovedad(info.Novedad) || EsFaltante(info.Novedad));
                res.Add(new OcRecepcionResultado(l.HijoId, l.Pedida, toca, completa, info.Novedad,
                    string.IsNullOrEmpty(info.Observacion) ? null : info.Observacion));
            }
        }
        // Mismo orden que las lineas de entrada.
        var orden = lineas.Select((l, i) => (l.HijoId, i)).ToDictionary(x => x.HijoId, x => x.i);
        return res.OrderBy(r => orden[r.HijoId]).ToList();
    }

    /// <summary>Numero en texto (punto o coma decimal) a decimal; vacio/invalido = 0.</summary>
    public static decimal Num(string? s)
    {
        s = (s ?? "").Trim().Replace(",", ".");
        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var n) ? n : 0m;
    }

    private static string Normalizar(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return string.Empty; }
        var d = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) { sb.Append(ch); }
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
