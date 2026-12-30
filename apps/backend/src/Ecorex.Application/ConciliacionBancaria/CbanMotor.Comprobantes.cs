using Ecorex.Domain.Entities;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>Renglon del auxiliar que se carga para comprobar lo que quedo en el programa contable.</summary>
public sealed record CbanFilaErp(DateOnly Fecha, string? Tipo, string? Numero, decimal Valor);

public sealed record CbanComprobacion(int Iguales, int Distintos, int Faltan, int NoAplican);

public sealed partial class CbanMotor
{
    public const string AjusteAlPeso = "Ajuste al peso", DiferenciaEnCambio = "Diferencia en cambio", GastosDelMes = "Gastos bancarios del mes";
    private const decimal ToleranciaCambio = 0.5m;

    public DateOnly FinDeMes => _c.Periodo.AddMonths(1).AddDays(-1);

    private static DateOnly FechaTasa(CbanRenglon r) => Principal(r).Fecha;
    private decimal? Tasa(DateOnly f) => _c.Tasas.FirstOrDefault(t => t.Fecha == f)?.Valor;

    /// <summary>Dias que necesitan tasa de cambio: los de los renglones abiertos y el cierre.</summary>
    public IReadOnlyList<DateOnly> FechasDeTasa() => _c.Tasas.Select(t => t.Fecha)
        .Concat(_c.Renglones.Where(Abierto).Select(FechaTasa)).Append(FinDeMes).Distinct().Order().ToList();

    public CbanResult GuardarTasas(IReadOnlyDictionary<DateOnly, decimal> tasas)
    {
        if (!EnDolares) { return CbanResult.Mal("Esta cuenta no es en d\u00f3lares."); }
        if (tasas.Count == 0 || tasas.Values.Any(v => v <= 0)) { return CbanResult.Mal("Escriba la tasa de cada d\u00eda. Debe ser mayor que cero."); }
        foreach (var (f, v) in tasas)
        {
            var t = _c.Tasas.FirstOrDefault(z => z.Fecha == f);
            if (t is null) { _c.Tasas.Add(t = new CbanTasa { TenantId = _c.TenantId, ConciliacionId = _c.Id, Fecha = f }); }
            t.Valor = v;
        }
        Anotar($"Escribi\u00f3 la tasa de {tasas.Count} d\u00edas");
        return CbanResult.Bien("Tasas guardadas.");
    }

    /// <summary>Lo que un comprobante suma o resta en la cuenta que se concilia (en pesos).</summary>
    public decimal Efecto(CbanComprobante a) => a.Lineas.Where(l => l.CuentaContable == x.Cuenta.CuentaContable).Sum(l => l.Debito - l.Credito);

    public static decimal Valor(CbanComprobante a) => a.Lineas.Sum(l => l.Debito);

    /// <summary>Saldo en dolares a la tasa del cierre contra lo que dicen los libros en pesos.</summary>
    public decimal Cambio()
    {
        if (!EnDolares || Tasa(FinDeMes) is not decimal trm || _c.SaldoLibrosPesos is not decimal pesos) { return 0; }
        var ajustes = _c.Comprobantes.Where(a => a.Estado != CbanEstadoComprobante.Rechazado).Sum(Efecto);
        return Math.Round(EstadoCuenta().LibrosConciliado * trm, 2, MidpointRounding.AwayFromZero) - pesos - ajustes;
    }

    public CbanResult ProponerAjustes(Func<string> siguienteCodigo)
    {
        var rs = PorAjustar();
        var cs = ConCentavos();
        if (EnDolares && Tasa(FinDeMes) is null) { return CbanResult.Mal("Escriba primero la tasa de cambio de cada d\u00eda, con el bot\u00f3n \"Tasa de cambio\"."); }
        if (EnDolares && _c.SaldoLibrosPesos is null) { return CbanResult.Mal("Falta el saldo del auxiliar en pesos. Escr\u00edbalo al cargar el auxiliar."); }
        if (EnDolares && rs.FirstOrDefault(r => Tasa(FechaTasa(r)) is null) is { } sinTasa) { return CbanResult.Mal($"Falta la tasa del {Dia(FechaTasa(sinTasa))}. Escr\u00edbala con el bot\u00f3n de la tasa."); }
        var sinRepartir = Repartibles().Count(r => string.IsNullOrEmpty(r.PartesJson));
        if (sinRepartir > 0) { return CbanResult.Mal((sinRepartir == 1 ? "Falta repartir 1 rengl\u00f3n" : $"Faltan repartir {sinRepartir} renglones") + ": el banco cobr\u00f3 un solo valor que va a varias cuentas. Pulse \"Repartir valores\"."); }
        if (rs.FirstOrDefault(r => string.IsNullOrWhiteSpace(Clase(r.ClaseCodigo)!.CuentaContable)) is { } sinCuenta) { return CbanResult.Mal($"La clase {Clase(sinCuenta.ClaseCodigo)!.Nombre} no tiene cuenta contable. Escr\u00edbala en Configuraci\u00f3n."); }
        if (rs.Count == 0 && cs.Count == 0 && Math.Abs(Cambio()) <= ToleranciaCambio)
        {
            var ya = _c.Comprobantes.Where(a => a.Estado == CbanEstadoComprobante.Propuesto).Select(a => a.Codigo).Order().ToList();
            return CbanResult.Mal(ya.Count > 0 ? $"Esos renglones ya tienen comprobante: {string.Join(", ", ya)}. No se crea otro." : "No hay renglones clasificados para registrar en libros. Clasifique primero.");
        }

        var nuevos = new List<CbanComprobante>();
        // El datafono va en un comprobante por cada abono del banco, aunque el abono cubra ventas de varios dias.
        var abonos = rs.Count(r => r.ClaseCodigo == CbanClases.Datafono);
        foreach (var g in rs.GroupBy(r => (Concepto: Gastos.Contains(r.ClaseCodigo!) ? GastosDelMes : Clase(r.ClaseCodigo)!.Nombre, Abono: r.ClaseCodigo == CbanClases.Datafono ? r.Id : Guid.Empty)))
        {
            var concepto = g.Key.Abono != Guid.Empty && abonos > 1 ? $"{g.Key.Concepto} del {Dia(Principal(g.First()).Fecha)}" : g.Key.Concepto;
            var a = Nuevo(siguienteCodigo(), concepto, Asiento(g.ToList()));
            foreach (var r in g) { r.ComprobanteId = a.Id; r.Estado = CbanEstadoRenglon.EnAjuste; }
            nuevos.Add(a);
        }
        if (cs.Count > 0)
        {
            var tasa = EnDolares ? Tasa(FinDeMes)!.Value : 1m;
            var difs = cs.Select(r => Pesos(Dif(r) * tasa)).ToList();
            decimal pos = difs.Where(d => d > 0).Sum(), neg = -difs.Where(d => d < 0).Sum();
            var ls = new List<CbanComprobanteLinea>();
            if (neg > 0) { ls.Add(Linea(Cta(CentavosEnContra), x.Cuenta.Banco, x.Cuenta.Nit, neg)); }
            if (pos > 0) { ls.Add(Linea(Cta(CentavosAFavor), x.Cuenta.Banco, x.Cuenta.Nit, -pos)); }
            if (pos != neg) { ls.Add(LineaBanco(pos - neg)); }
            var a = Nuevo(siguienteCodigo(), AjusteAlPeso, ls);
            foreach (var r in cs) { r.ComprobanteId = a.Id; }
            nuevos.Add(a);
        }
        if (Math.Abs(Cambio()) > ToleranciaCambio)
        {
            var d = Cambio();
            nuevos.Add(Nuevo(siguienteCodigo(), DiferenciaEnCambio,
                [Linea(Cta(d < 0 ? CambioPerdida : CambioGanancia), x.Cuenta.Banco, x.Cuenta.Nit, -d), LineaBanco(d)]));
        }
        Anotar($"Propuso {Cuantos(nuevos.Count, "comprobante", "comprobantes")} de ajuste: {string.Join(", ", nuevos.Select(a => a.Codigo))}");
        return CbanResult.Bien(nuevos.Count == 1 ? "1 comprobante propuesto." : $"{nuevos.Count} comprobantes propuestos.");
    }

    private static decimal Pesos(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    /// <summary>Agrupa por cuenta y tercero. Valor positivo = debito.</summary>
    private List<CbanComprobanteLinea> Asiento(IReadOnlyList<CbanRenglon> rs)
    {
        var g = new SortedDictionary<(string Cuenta, string Tercero), (string Nombre, string? Nit, decimal Valor)>();
        decimal banco = 0;
        void Pone(string cuenta, string? nombre, decimal v, string? tercero, string? nit)
        {
            var k = (cuenta, tercero ?? x.Cuenta.Banco);
            var a = g.GetValueOrDefault(k);
            g[k] = (nombre ?? cuenta, a.Nit ?? nit, a.Valor + v);
        }
        foreach (var r in rs)
        {
            var k = Clase(r.ClaseCodigo)!;
            var tasa = EnDolares ? Tasa(FechaTasa(r))!.Value : 1m;
            var d = Pesos(Dif(r) * tasa);
            banco += d;
            var libro = r.Movimientos.FirstOrDefault(m => m.Lado == CbanLado.Libros && Vacio(m.Tercero) is not null);
            var tercero = Vacio(r.Tercero) ?? libro?.Tercero;
            var nit = tercero is null ? x.Cuenta.Nit : Vacio(r.Tercero) is not null ? r.Nit : libro?.Nit;
            if (k.Codigo == CbanClases.Gmf && x.Ajustes.Gmf50)
            {
                var mitad = Pesos(-d / 2);
                Pone(k.CuentaContable!, k.NombreCuenta, mitad, tercero, nit);
                Pone(x.Ajustes.CuentaGmfNoDeducible, "Gravamen no deducible", -d - mitad, tercero, nit);
            }
            else if (Repartos.TryGetValue(k.Codigo, out var reparto))
            {
                // Las partes son del banco: el es quien cobra y quien retiene.
                var signo = d < 0 ? 1 : -1; var resto = -d; var partes = Partes(r);
                foreach (var p in reparto.Partes)
                {
                    var v = Pesos(partes.GetValueOrDefault(p.Clave) * tasa * signo);
                    resto -= v;
                    var ct = Cta(ClaveParte(k.Codigo, p.Clave));
                    Pone(ct.Cuenta, ct.Nombre, v, null, x.Cuenta.Nit);
                }
                Pone(k.CuentaContable!, k.NombreCuenta, resto, null, x.Cuenta.Nit);
            }
            else { Pone(k.CuentaContable!, k.NombreCuenta, -d, tercero, nit); }
        }
        var ls = g.Where(e => e.Value.Valor != 0).Select(e => Linea(e.Key.Cuenta, e.Value.Nombre, e.Key.Tercero, e.Value.Nit, e.Value.Valor)).ToList();
        if (banco != 0) { ls.Add(LineaBanco(banco)); }
        return ls;
    }

    private CbanCta Cta(string clave) => CuentaDe(x.Ajustes, clave);

    private CbanComprobanteLinea Linea(CbanCta c, string? tercero, string? nit, decimal v) => Linea(c.Cuenta, c.Nombre, tercero, nit, v);

    private CbanComprobanteLinea Linea(string cuenta, string nombre, string? tercero, string? nit, decimal v)
        => new() { TenantId = _c.TenantId, CuentaContable = cuenta, NombreCuenta = nombre, Tercero = tercero, Nit = nit, Debito = v > 0 ? v : 0, Credito = v < 0 ? -v : 0 };

    private CbanComprobanteLinea LineaBanco(decimal v)
        => Linea(x.Cuenta.CuentaContable, (x.Cuenta.Tipo == CbanTipoCuenta.TarjetaCredito ? "" : "Bancos - ") + x.Cuenta.Banco, x.Cuenta.Banco, x.Cuenta.Nit, v);

    private CbanComprobante Nuevo(string codigo, string concepto, IEnumerable<CbanComprobanteLinea> lineas)
    {
        var a = new CbanComprobante { TenantId = _c.TenantId, ConciliacionId = _c.Id, Codigo = codigo, Concepto = concepto, Fecha = FinDeMes };
        var i = 0;
        foreach (var l in lineas) { l.ComprobanteId = a.Id; l.Orden = ++i; a.Lineas.Add(l); }
        _c.Comprobantes.Add(a);
        return a;
    }

    private void SoltarRenglones(CbanComprobante a)
    {
        foreach (var r in _c.Renglones.Where(r => r.ComprobanteId == a.Id))
        {
            r.ComprobanteId = null;
            if (r.Estado == CbanEstadoRenglon.EnAjuste)
            {
                r.Estado = Tiene(r, CbanLado.Banco) && Tiene(r, CbanLado.Libros) ? CbanEstadoRenglon.ConDiferencia : CbanEstadoRenglon.SinCruzar;
            }
        }
    }

    /// <summary>
    /// Lo rechaza quien la trabaja o, durante la revision, quien la revisa: sus renglones quedan abiertos y ya no se puede
    /// aprobar, solo devolver. Rechazar en revision no cuenta como trabajar la conciliacion.
    /// </summary>
    public CbanResult Rechazar(Guid id, string motivo)
    {
        var enRevision = _c.Estado == CbanEstado.EnRevision;
        if (enRevision && !Decide(x.Usuario)) { return CbanResult.Mal("Durante la revisi\u00f3n lo rechaza el contador o el representante de la cuenta."); }
        if (!enRevision && !EsEditable) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(_c.Estado)} y no se puede cambiar."); }
        var a = _c.Comprobantes.FirstOrDefault(z => z.Id == id);
        if (a is null || a.Estado != CbanEstadoComprobante.Propuesto) { return CbanResult.Mal("Solo se rechaza un comprobante propuesto."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        a.Estado = CbanEstadoComprobante.Rechazado; a.Motivo = motivo;
        if (!enRevision) { RegistrarMano(x.Usuario); }
        SoltarRenglones(a);
        Anotar($"Rechaz\u00f3 el comprobante {a.Codigo}", motivo, null, a.Id);
        return CbanResult.Bien($"{a.Codigo} rechazado. Sus renglones vuelven a quedar abiertos." + (enRevision ? " Devuelva la conciliaci\u00f3n para que los corrijan." : ""));
    }

    public CbanResult MarcarExportados(IReadOnlyCollection<Guid> ids)
    {
        var xs = _c.Comprobantes.Where(a => ids.Contains(a.Id)).ToList();
        if (xs.Count == 0 || xs.Any(a => a.Estado is not (CbanEstadoComprobante.Aprobado or CbanEstadoComprobante.Exportado or CbanEstadoComprobante.DistintoEnErp))) { return CbanResult.Mal("Solo se exportan comprobantes aprobados."); }
        foreach (var a in xs.Where(a => a.Estado == CbanEstadoComprobante.Aprobado)) { a.Estado = CbanEstadoComprobante.Exportado; }
        Anotar($"Export\u00f3 {string.Join(", ", xs.Select(a => a.Codigo).Order())} para el programa contable");
        return CbanResult.Bien();
    }

    /// <summary>
    /// Busca en el auxiliar nuevo cada comprobante exportado por su fecha y su valor: el numero lo pone el programa contable.
    /// Los renglones que ya se habian cargado en la conciliacion no cuentan.
    /// </summary>
    public (CbanResult Resultado, CbanComprobacion? Detalle) Comprobar(string archivo, IReadOnlyList<CbanFilaErp> filas)
    {
        var ex = _c.Comprobantes.Where(a => a.Estado is CbanEstadoComprobante.Exportado or CbanEstadoComprobante.DistintoEnErp).OrderBy(a => a.Codigo).ToList();
        if (ex.Count == 0) { return (CbanResult.Mal("No hay comprobantes exportados para comprobar."), null); }
        var libres = filas.ToList();
        CbanFilaErp? Saca(Func<CbanFilaErp, bool> f) { var i = libres.FindIndex(z => f(z)); if (i < 0) { return null; } var r = libres[i]; libres.RemoveAt(i); return r; }
        foreach (var m in _c.Movimientos.Where(m => m.Lado == CbanLado.Libros && !m.DeMesAnterior))
        {
            Saca(f => f.Valor == m.Valor && f.Fecha == m.Fecha && Norm(f.Numero) == Norm(m.Comprobante) && Norm(f.Tipo) == Norm(m.TipoComprobante));
        }
        foreach (var a in _c.Comprobantes.Where(a => a.Estado == CbanEstadoComprobante.Registrado)) { var v = Efecto(a); Saca(f => f.Fecha == a.Fecha && f.Valor == v); }

        int ok = 0, mal = 0, no = 0, sin = 0;
        var pendientes = new List<CbanComprobante>();
        foreach (var a in ex)
        {
            var v = Efecto(a);
            if (v == 0) { sin++; a.Motivo = "No mueve esta cuenta: no aparece en este auxiliar."; continue; }
            if (Saca(f => f.Fecha == a.Fecha && f.Valor == v) is { } f1)
            {
                ok++; a.Estado = CbanEstadoComprobante.Registrado; a.Motivo = null; a.NumeroErp = $"{f1.Tipo} {f1.Numero}".Trim();
                Anotar($"{a.Codigo} est\u00e1 en el auxiliar como {a.NumeroErp}", null, null, a.Id);
            }
            else { pendientes.Add(a); }
        }
        foreach (var a in pendientes)
        {
            var v = Efecto(a);
            // Un valor parecido el mismo dia se avisa como "distinto"; uno lejano no se atribuye al comprobante.
            if (libres.Where(f => f.Fecha == a.Fecha && Math.Sign(f.Valor) == Math.Sign(v) && Math.Abs(f.Valor - v) <= Math.Abs(v) * 0.2m).MinBy(f => Math.Abs(f.Valor - v)) is { } f2)
            {
                libres.Remove(f2); mal++; a.Estado = CbanEstadoComprobante.DistintoEnErp;
                a.Motivo = $"El auxiliar dice {Plata(Math.Abs(f2.Valor))} en el {$"{f2.Tipo} {f2.Numero}".Trim()} y el comprobante es de {Plata(Math.Abs(v))}.";
            }
            else { no++; a.Estado = CbanEstadoComprobante.Exportado; a.Motivo = "Todav\u00eda no est\u00e1 en el auxiliar. Falta cargarlo en el programa contable."; }
        }
        Anotar($"Comprob\u00f3 con {archivo}: {ok} iguales, {mal} distintos y {no} que no est\u00e1n");
        return (CbanResult.Bien(), new(ok, mal, no, sin));
    }

    public CbanResult Reversar(Guid id, string motivo, Func<string> siguienteCodigo)
    {
        var a = _c.Comprobantes.FirstOrDefault(z => z.Id == id);
        if (a is null || a.Estado is not (CbanEstadoComprobante.Exportado or CbanEstadoComprobante.Registrado or CbanEstadoComprobante.DistintoEnErp)) { return CbanResult.Mal("Solo se reversa un comprobante ya exportado."); }
        if (_c.Estado == CbanEstado.Cerrada) { return CbanResult.Mal("El mes est\u00e1 cerrado. Re\u00e1bralo primero."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        var r = Nuevo(siguienteCodigo(), "Reverso de " + a.Codigo, a.Lineas.OrderBy(l => l.Orden).Select(l => Linea(l.CuentaContable, l.NombreCuenta, l.Tercero, l.Nit, l.Credito - l.Debito)));
        r.Estado = CbanEstadoComprobante.Aprobado; r.ReversaDeId = a.Id;
        a.Estado = CbanEstadoComprobante.Reversado; a.Motivo = motivo;
        SoltarRenglones(a);
        if (_c.Estado is CbanEstado.Aprobada or CbanEstado.PorAprobar or CbanEstado.EnRevision) { _c.Estado = CbanEstado.Devuelta; _c.Motivo = motivo; }
        Anotar($"Revers\u00f3 el comprobante {a.Codigo} con {r.Codigo}", motivo, null, a.Id);
        return CbanResult.Bien($"{a.Codigo} reversado con {r.Codigo}.", r.Id);
    }
}
