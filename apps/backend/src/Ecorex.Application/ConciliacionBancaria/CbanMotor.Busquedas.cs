using Ecorex.Domain.Entities;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>Busquedas avanzadas: calculos fijos para parejas dificiles. No son IA y no cambian nada sin confirmar.</summary>
public sealed partial class CbanMotor
{
    public IReadOnlyList<CbanPropuesta> Proponer()
    {
        var ps = new List<CbanPropuesta>();
        var usados = new HashSet<Guid>();
        List<CbanRenglon> L(CbanLado l) => Libres(l).Where(r => !usados.Contains(r.Id)).ToList();
        void Add(string codigo, IReadOnlyList<CbanRenglon> rs, bool segura, string razon, string? clase = null)
        {
            foreach (var r in rs) { usados.Add(r.Id); }
            var m = Uno(rs[0]);
            ps.Add(new(Def(codigo).Nombre, rs.Select(r => r.Id).ToList(), segura, razon, clase, rs.Sum(Dif), m.Descripcion, m.Valor));
        }
        static bool Ref(CbanMovimiento a, CbanMovimiento b) => Vacio(a.Referencia) is string s && s == Vacio(b.Referencia);
        decimal Lim(string codigo) => Activa(codigo)!.Limite ?? Def(codigo).Limite ?? 0;

        if (Activa("b-devol") is not null)
        {
            foreach (var b in L(CbanLado.Banco).Where(b => Norm(Uno(b).Descripcion) is var t && (t.Contains("DEVOLUCION", StringComparison.Ordinal) || t.Contains("REVERSO", StringComparison.Ordinal))))
            {
                if (usados.Contains(b.Id)) { continue; }
                var y = L(CbanLado.Banco).FirstOrDefault(z => Uno(z).Valor == -Uno(b).Valor && Ref(Uno(z), Uno(b)));
                if (y is not null) { Add("b-devol", [y, b], true, $"El banco registr\u00f3 la salida y la entrada con la misma referencia {Uno(b).Referencia} y el mismo valor."); }
            }
        }
        if (Activa("b-neto") is not null)
        {
            foreach (var b in L(CbanLado.Banco).Where(b => Norm(Uno(b).Descripcion).Contains("DESEMBOLSO", StringComparison.Ordinal)))
            {
                var mb = Uno(b);
                var cand = L(CbanLado.Libros).Where(l => Dias(Uno(l).Fecha, mb.Fecha) <= 10).ToList();
                var par = (from a in cand from g in cand where Uno(a).Valor > 0 && Uno(g).Valor < 0 && Uno(a).Valor + Uno(g).Valor == mb.Valor select (a, g)).FirstOrDefault();
                if (par.a is not null)
                {
                    CbanMovimiento a = Uno(par.a), g = Uno(par.g);
                    Add("b-neto", [b, par.a, par.g], true, $"{P(a.Valor)} del {Doc(a)} menos {P(-g.Valor)} del {Doc(g)} da {P(mb.Valor)}.");
                }
            }
        }
        if (Activa("b-nomina") is not null)
        {
            foreach (var b in L(CbanLado.Banco).Where(b => Norm(Uno(b).Descripcion).Contains("NOMINA", StringComparison.Ordinal)))
            {
                var mb = Uno(b);
                var g = L(CbanLado.Libros).Where(l => Uno(l).Fecha == mb.Fecha && Uno(l).Valor < 0).ToList();
                decimal s = g.Sum(l => Uno(l).Valor), d = mb.Valor - s;
                if (g.Count < 2 || Math.Abs(d) >= Math.Abs(s) * Lim("b-nomina") / 100) { continue; }
                var rep = d == 0 ? null : _c.Movimientos.FirstOrDefault(m => m.Lado == CbanLado.Libros && m.Valor == -Math.Abs(d));
                Add("b-nomina", [b, .. g], true, $"{g.Count} comprobantes suman {P(-s)} y el banco pag\u00f3 {P(-mb.Valor)}. Diferencia: {P(Math.Abs(d))}"
                    + (rep is null ? "." : $", igual al {Doc(rep)} de {rep.Tercero}: puede estar registrado dos veces."), CbanClases.ErrorLibros);
            }
        }
        if (Activa("b-digitos") is not null)
        {
            static string Dg(decimal n) => string.Concat(Math.Round(Math.Abs(n)).ToString("0", System.Globalization.CultureInfo.InvariantCulture).Order());
            foreach (var b in L(CbanLado.Banco))
            {
                var mb = Uno(b); var dg = Dg(mb.Valor);
                var y = L(CbanLado.Libros).FirstOrDefault(l => Uno(l) is var m && m.Valor != mb.Valor && Math.Sign(m.Valor) == Math.Sign(mb.Valor) && Dias(m.Fecha, mb.Fecha) <= Lim("b-digitos") && Dg(m.Valor) == dg);
                if (y is not null) { Add("b-digitos", [b, y], true, $"El banco dice {P(mb.Valor)} y el {Doc(Uno(y))} dice {P(Uno(y).Valor)}: son los mismos d\u00edgitos en otro orden.", CbanClases.ErrorLibros); }
            }
        }
        if (Activa("b-datafono") is not null)
        {
            foreach (var b in L(CbanLado.Banco).Where(b => Norm(Uno(b).Descripcion).Contains("DATAFONO", StringComparison.Ordinal)))
            {
                var mb = Uno(b);
                var y = L(CbanLado.Libros).FirstOrDefault(l => Uno(l) is var m && m.Valor > mb.Valor && m.Valor * (1 - Lim("b-datafono") / 100) <= mb.Valor && Dias(m.Fecha, mb.Fecha) <= 3);
                if (y is not null) { var v = Uno(y).Valor; Add("b-datafono", [b, y], true, $"La venta fue {P(v)} y el banco abon\u00f3 {P(mb.Valor)}. Faltan {P(v - mb.Valor)}, el {Math.Round((1 - mb.Valor / v) * 100, 1).ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("es-CO"))} %.", CbanClases.Datafono); continue; }

                // Un abono puede cubrir las ventas de varios dias seguidos (fin de semana o puente) del mismo tercero.
                var tramos = new List<List<CbanRenglon>>();
                foreach (var g in L(CbanLado.Libros).Where(l => Uno(l).Valor > 0 && mb.Fecha.DayNumber - Uno(l).Fecha.DayNumber is >= 0 and <= 5).GroupBy(l => Norm(Vacio(Uno(l).Tercero) ?? Uno(l).Descripcion)))
                {
                    var dias = g.Select(l => Uno(l).Fecha).Distinct().Order().ToList();
                    for (var i = 0; i < dias.Count; i++)
                    {
                        for (var j = i + 1; j < dias.Count; j++)
                        {
                            var t = g.Where(l => Uno(l).Fecha >= dias[i] && Uno(l).Fecha <= dias[j]).OrderBy(l => Uno(l).Fecha).ToList();
                            var s = t.Sum(l => Uno(l).Valor);
                            if (s > mb.Valor && s * (1 - Lim("b-datafono") / 100) <= mb.Valor) { tramos.Add(t); }
                        }
                    }
                }
                if (tramos.Count == 0) { continue; }
                var mejor = tramos.MinBy(t => t.Sum(l => Uno(l).Valor))!;
                var ventas = mejor.Sum(l => Uno(l).Valor);
                // Si hay mas de un tramo posible, la persona decide: la propuesta sale sin marcar.
                Add("b-datafono", [b, .. mejor], tramos.Count == 1, $"Las ventas del {Dia(Uno(mejor[0]).Fecha)} al {Dia(Uno(mejor[^1]).Fecha)} suman {P(ventas)} y el banco abon\u00f3 {P(mb.Valor)}. Faltan {P(ventas - mb.Valor)}."
                    + (tramos.Count > 1 ? " Hay otros d\u00edas que tambi\u00e9n podr\u00edan ser: conf\u00edrmelo con el soporte del dat\u00e1fono." : ""), CbanClases.Datafono);
            }
        }
        if (Activa("b-gemelos") is not null)
        {
            foreach (var b in L(CbanLado.Banco))
            {
                if (usados.Contains(b.Id)) { continue; }
                var mb = Uno(b);
                var g = L(CbanLado.Banco).Where(z => Uno(z).Valor == mb.Valor && Uno(z).Fecha == mb.Fecha).ToList();
                var y = L(CbanLado.Libros).Where(l => Uno(l).Valor == mb.Valor && Dias(Uno(l).Fecha, mb.Fecha) <= 3).ToList();
                if (g.Count < 2 || y.Count != g.Count) { continue; }
                for (var i = 0; i < g.Count; i++) { Add("b-gemelos", [g[i], y[i]], false, $"Hay {g.Count} pagos de {P(Math.Abs(mb.Valor))} el mismo d\u00eda. Confirme que este es el de {Uno(y[i]).Tercero}."); }
            }
        }
        if (Activa("b-repetido") is not null)
        {
            foreach (var b in L(CbanLado.Banco))
            {
                if (usados.Contains(b.Id)) { continue; }
                var mb = Uno(b);
                var y = L(CbanLado.Banco).FirstOrDefault(z => z != b && Uno(z) is var m && m.Valor == mb.Valor && m.Descripcion == mb.Descripcion && Ref(m, mb) && m.Fecha.DayNumber - mb.Fecha.DayNumber == 1);
                if (y is not null) { Add("b-repetido", [y], true, $"El banco ya cobr\u00f3 {P(Math.Abs(mb.Valor))} el {Dia(mb.Fecha)} con la misma referencia {mb.Referencia}.", CbanClases.ReclamoBanco); }
            }
        }
        return ps;
    }

    private static string Doc(CbanMovimiento m) => $"{m.TipoComprobante} {m.Comprobante}".Trim();

    /// <summary>Aplica las propuestas que la persona dejo marcadas. Devuelve cuantas entraron y el primer rechazo.</summary>
    public CbanResult Confirmar(IReadOnlyList<CbanPropuesta> marcadas)
    {
        var n = 0; string? error = null;
        foreach (var p in marcadas)
        {
            CbanResult r;
            if (p.Renglones.Count == 1)
            {
                if (Renglon(p.Renglones[0]) is not { Estado: CbanEstadoRenglon.SinCruzar } uno) { error ??= "Un rengl\u00f3n cambi\u00f3 y su propuesta no se aplic\u00f3."; continue; }
                uno.Metodo = CbanMetodo.BusquedaAvanzada; uno.Regla = p.Regla;
                r = Clasificar(uno.Id, p.ClaseCodigo, p.Razon);
            }
            else { r = Cruzar(p.Renglones, p.ClaseCodigo, p.Razon, CbanMetodo.BusquedaAvanzada, p.Regla); }
            if (r.Ok) { n++; } else { error ??= r.Error; }
        }
        return n == 0 && error is not null ? CbanResult.Mal(error) : CbanResult.Bien($"{Cuantos(n, "propuesta confirmada", "propuestas confirmadas")}." + (error is null ? "" : " " + error));
    }
}
