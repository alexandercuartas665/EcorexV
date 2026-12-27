using System.Text.Json;
using Ecorex.Domain.Entities;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>Resultado de una operacion: un error de negocio llega como texto para la persona, nunca como excepcion.</summary>
public sealed record CbanResult(bool Ok, string? Error = null, Guid? Id = null, string? Mensaje = null)
{
    public static CbanResult Bien(string? mensaje = null, Guid? id = null) => new(true, null, id, mensaje);
    public static CbanResult Mal(string error) => new(false, error);
}

public sealed record CbanReglasResultado(int Cruces, int Clasificados, int Dudas);

/// <summary>Propuesta de una busqueda avanzada. Nada cambia hasta que una persona la confirma.</summary>
public sealed record CbanPropuesta(string Regla, IReadOnlyList<Guid> Renglones, bool Segura, string Razon, string? ClaseCodigo,
    decimal Diferencia, string Texto, decimal Valor);

/// <summary>Las dos columnas del estado de conciliacion y lo que falta por explicar.</summary>
public sealed record CbanEstadoCuenta(decimal SaldoBanco, decimal SaldoLibros, IReadOnlyList<CbanRenglon> EnEspera, IReadOnlyList<CbanRenglon> EnAjuste,
    decimal Centavos, decimal CentavosSinComprobante, int RenglonesConCentavos, int Abiertos, decimal BancoConciliado, decimal LibrosConciliado)
{
    public decimal PorExplicar => BancoConciliado - LibrosConciliado;
}

/// <summary>Todo lo que el motor necesita: la conciliacion con sus colecciones cargadas y la configuracion del tenant.</summary>
public sealed record CbanContexto(CbanConciliacion Conc, CbanCuenta Cuenta, IReadOnlyList<CbanClase> Clases, IReadOnlyList<CbanRegla> Reglas,
    CbanAjustes Ajustes, Guid? Usuario, DateTimeOffset Ahora);

/// <summary>
/// Motor de la conciliacion bancaria (ADR-0263): cruces, clases, comprobantes, estado y transiciones. Trabaja sobre las
/// entidades en memoria y no conoce la base de datos: el servicio carga, llama y guarda en una transaccion.
/// </summary>
public sealed partial class CbanMotor(CbanContexto x)
{
    private readonly CbanConciliacion _c = x.Conc;
    private readonly Dictionary<Guid, string?> _cheques = new();

    private string Moneda => x.Cuenta.Tipo == CbanTipoCuenta.Dolares ? "US$" : "$";
    private bool EnDolares => x.Cuenta.Tipo == CbanTipoCuenta.Dolares;
    private string P(decimal n) => Plata(n, Moneda);

    // ------------------------------------------ Valores ------------------------------------------

    public static decimal Banco(CbanRenglon r) => r.Movimientos.Where(m => m.Lado == CbanLado.Banco).Sum(m => m.Valor);
    public static decimal Libros(CbanRenglon r) => r.Movimientos.Where(m => m.Lado == CbanLado.Libros).Sum(m => m.Valor);
    public static decimal Dif(CbanRenglon r) => Banco(r) - Libros(r);
    public static bool Tiene(CbanRenglon r, CbanLado l) => r.Movimientos.Any(m => m.Lado == l);
    public static bool Abierto(CbanRenglon r) => r.Estado is CbanEstadoRenglon.SinCruzar or CbanEstadoRenglon.ConDiferencia;
    private static CbanMovimiento Principal(CbanRenglon r)
        => r.Movimientos.OrderBy(m => m.Lado).ThenBy(m => m.Fecha).ThenBy(m => m.Orden).First();
    private static CbanMovimiento Uno(CbanRenglon r) => r.Movimientos.First();
    private static int Dias(DateOnly a, DateOnly b) => Math.Abs(a.DayNumber - b.DayNumber);

    private CbanClase? Clase(string? codigo) => codigo is null ? null : x.Clases.FirstOrDefault(k => k.Codigo == codigo);
    private CbanRegla? Activa(string codigo) => x.Reglas.FirstOrDefault(r => r.Codigo == codigo && r.Activa);
    private static CbanReglaDef Def(string codigo) => CbanCatalogo.Reglas.First(r => r.Codigo == codigo);
    private CbanRenglon? Renglon(Guid id) => _c.Renglones.FirstOrDefault(r => r.Id == id);

    /// <summary>La persona responsable puede trabajarla mientras no este en revision ni cerrada.</summary>
    public bool EsEditable => _c.Estado is CbanEstado.SinArchivos or CbanEstado.EnProceso or CbanEstado.Devuelta;

    // ------------------------------------------ Bitacora ------------------------------------------

    public void Anotar(string texto, string? motivo = null, Guid? renglon = null, Guid? comprobante = null)
        => _c.Bitacora.Add(new CbanBitacora
        {
            TenantId = _c.TenantId,
            ConciliacionId = _c.Id,
            RenglonId = renglon,
            ComprobanteId = comprobante,
            TenantUserId = x.Usuario,
            Fecha = x.Ahora,
            Texto = texto.Length > 600 ? texto[..600] : texto,
            Motivo = motivo
        });

    // ------------------------------------------ Renglones ------------------------------------------

    private CbanRenglon NuevoRenglon(IEnumerable<CbanMovimiento> movs)
    {
        var r = new CbanRenglon { TenantId = _c.TenantId, ConciliacionId = _c.Id, Numero = ++_c.ConsecutivoRenglon };
        foreach (var m in movs) { Mover(m, r); }
        _c.Renglones.Add(r);
        return r;
    }

    private static void Mover(CbanMovimiento m, CbanRenglon destino)
    {
        m.Renglon?.Movimientos.Remove(m);
        m.Renglon = destino;
        m.RenglonId = destino.Id;
        destino.Movimientos.Add(m);
    }

    private CbanRenglon Unir(IReadOnlyList<CbanRenglon> rs, CbanEstadoRenglon estado, CbanMetodo metodo, string? regla)
    {
        var p = rs[0];
        foreach (var r in rs.Skip(1))
        {
            foreach (var m in r.Movimientos.ToList()) { Mover(m, p); }
            if (r.DeMesAnterior) { p.DeMesAnterior = true; }
            _c.Renglones.Remove(r);
        }
        p.Estado = estado; p.Metodo = metodo; p.Regla = regla; p.ClaseCodigo = null; p.PartesJson = null;
        return p;
    }

    private List<CbanRenglon> Separar(CbanRenglon r)
    {
        var nuevos = new List<CbanRenglon>();
        foreach (var m in r.Movimientos.ToList())
        {
            var n = NuevoRenglon([m]);
            if (m.DeMesAnterior)
            {
                n.Estado = CbanEstadoRenglon.EnEsperaDelBanco; n.DeMesAnterior = true; n.Metodo = CbanMetodo.MesAnterior;
                n.ClaseCodigo = ClaseDeEspera(m);
            }
            nuevos.Add(n);
        }
        _c.Renglones.Remove(r);
        return nuevos;
    }

    private string ClaseDeEspera(CbanMovimiento m) => m.Lado == CbanLado.Banco ? CbanClases.ReclamoBanco
        : m.Valor >= 0 ? CbanClases.ConsignacionTransito
        : x.Cuenta.Tipo == CbanTipoCuenta.TarjetaCredito ? CbanClases.CompraTransito
        : EnDolares ? CbanClases.GiroCamino : CbanClases.ChequeGirado;

    /// <summary>Entran los movimientos ya revisados de un archivo, cada uno en su renglon.</summary>
    public void Cargar(CbanArchivo archivo, IReadOnlyList<CbanMovimiento> movs)
    {
        _c.Archivos.Add(archivo);
        foreach (var m in movs)
        {
            m.TenantId = _c.TenantId; m.ConciliacionId = _c.Id; m.ArchivoId = archivo.Id;
            NuevoRenglon([m]);
            _c.Movimientos.Add(m);
        }
        archivo.Movimientos = movs.Count;
        Recalcular();
        if (_c.Estado == CbanEstado.SinArchivos && _c.SaldoFinalBanco is not null && _c.SaldoFinalLibros is not null) { _c.Estado = CbanEstado.EnProceso; }
        Anotar($"Carg\u00f3 {archivo.Nombre} con {Cuantos(movs.Count, "movimiento", "movimientos")}");
    }

    public void Recalcular()
    {
        decimal S(CbanLado l) => _c.Movimientos.Where(m => m.Lado == l && !m.DeMesAnterior).Sum(m => m.Valor);
        if (_c.SaldoInicialBanco is decimal b && _c.Archivos.Any(a => a.Lado == CbanLado.Banco)) { _c.SaldoFinalBanco = b + S(CbanLado.Banco); }
        if (_c.SaldoInicialLibros is decimal l && _c.Archivos.Any(a => a.Lado == CbanLado.Libros)) { _c.SaldoFinalLibros = l + S(CbanLado.Libros); }
    }

    // ------------------------------------------ Reglas ------------------------------------------

    private string? Ch(CbanMovimiento m)
    {
        if (!_cheques.TryGetValue(m.Id, out var n)) { _cheques[m.Id] = n = NumeroCheque(m.Descripcion); }
        return n;
    }

    private bool Choca(CbanMovimiento a, CbanMovimiento b) => Ch(a) is string p && Ch(b) is string q && p != q;
    private bool MismoCheque(CbanMovimiento a, CbanMovimiento b) => Ch(a) is string p && p == Ch(b);

    private List<CbanRenglon> Libres(CbanLado lado) => _c.Renglones
        .Where(r => r.Estado == CbanEstadoRenglon.SinCruzar && r.Movimientos.Count > 0 && r.Movimientos.All(m => m.Lado == lado))
        .OrderBy(r => r.Numero).ToList();

    public CbanReglasResultado AplicarReglas()
    {
        int cruces = 0, clases = 0, dudas = 0;
        void Cruza(IReadOnlyList<CbanRenglon> rs, string codigo) { cruces++; Unir(rs, CbanEstadoRenglon.Conciliado, CbanMetodo.Regla, Def(codigo).Nombre); }

        if (Activa("r-prev") is not null)
        {
            foreach (var b in Libres(CbanLado.Banco))
            {
                var mb = Uno(b);
                var ps = _c.Renglones.Where(r => r.DeMesAnterior && r.Estado == CbanEstadoRenglon.EnEsperaDelBanco && Tiene(r, CbanLado.Libros)
                    && Libros(r) == mb.Valor && !Choca(mb, r.Movimientos.First(m => m.Lado == CbanLado.Libros))).OrderBy(r => r.Numero).ToList();
                var eq = ps.Where(r => MismoCheque(mb, r.Movimientos.First(m => m.Lado == CbanLado.Libros))).ToList();
                if (eq.Count == 1) { ps = eq; }
                if (ps.Count == 1) { Cruza([ps[0], b], "r-prev"); } else if (ps.Count > 1) { dudas++; }
            }
        }

        foreach (var codigo in new[] { "r-exacto", "r-dias", "r-cent" })
        {
            if (Activa(codigo) is not { } regla) { continue; }
            var tol = codigo == "r-cent" ? regla.Tolerancia : 0m;
            var dias = codigo == "r-exacto" ? 0 : regla.Dias;
            var libros = Libres(CbanLado.Libros);
            var bancos = Libres(CbanLado.Banco);
            var gemelos = bancos.GroupBy(b => (Uno(b).Valor, Uno(b).Fecha)).ToDictionary(g => g.Key, g => g.Count());
            foreach (var b in bancos)
            {
                var mb = Uno(b);
                var cand = libros.Where(l => { var ml = Uno(l); return Math.Abs(ml.Valor - mb.Valor) <= tol && Dias(ml.Fecha, mb.Fecha) <= dias && !Choca(mb, ml); }).ToList();
                if (cand.Count > 1)
                {
                    var eq = cand.Where(l => MismoCheque(mb, Uno(l))).ToList();
                    if (eq.Count == 1) { cand = eq; }
                }
                // Dos pagos iguales del banco el mismo dia no se adivinan, salvo que el numero de cheque lo diga.
                var unico = gemelos[(mb.Valor, mb.Fecha)] == 1 || (cand.Count == 1 && MismoCheque(mb, Uno(cand[0])));
                if (cand.Count == 1 && unico)
                {
                    libros.Remove(cand[0]);
                    gemelos[(mb.Valor, mb.Fecha)]--;
                    Cruza([b, cand[0]], codigo);
                }
                else if (cand.Count > 1) { dudas++; }
            }
        }

        if (Activa("r-nomina") is not null)
        {
            foreach (var b in Libres(CbanLado.Banco).Where(b => Norm(Uno(b).Descripcion).Contains("NOMINA", StringComparison.Ordinal)))
            {
                var mb = Uno(b);
                var g = Libres(CbanLado.Libros).Where(l =>
                {
                    var ml = Uno(l); var t = Norm(ml.Descripcion);
                    return ml.Fecha == mb.Fecha && ml.Valor < 0 && (t.Contains("NOMINA", StringComparison.Ordinal) || t.Contains("SERVICIO", StringComparison.Ordinal));
                }).ToList();
                if (g.Count > 1 && g.Sum(l => Uno(l).Valor) == mb.Valor) { Cruza([b, .. g], "r-nomina"); }
            }
        }

        if (Activa("r-gastos") is not null)
        {
            var gs = Libres(CbanLado.Banco).Where(b => ClasePorTexto(Uno(b).Descripcion) is string k && Gastos.Contains(k)).ToList();
            var total = gs.Sum(b => Uno(b).Valor);
            var l = gs.Count > 1 ? Libres(CbanLado.Libros).FirstOrDefault(r => Uno(r).Valor == total) : null;
            if (l is not null) { Cruza([.. gs, l], "r-gastos"); }
        }

        if (Activa("r-texto") is not null)
        {
            foreach (var b in Libres(CbanLado.Banco).Where(b => b.ClaseCodigo is null))
            {
                if (ClasePorTexto(Uno(b).Descripcion) is not string k || Clase(k) is null) { continue; }
                b.ClaseCodigo = k; b.Metodo = CbanMetodo.ClasePorDescripcion; b.Regla = Def("r-texto").Nombre; clases++;
            }
        }
        Anotar($"Aplic\u00f3 las reglas: {Cuantos(cruces, "cruce", "cruces")} y {Cuantos(clases, "rengl\u00f3n clasificado", "renglones clasificados")}");
        return new(cruces, clases, dudas);
    }

    /// <summary>Deshace solo los cruces de regla (los de una persona se respetan) y vuelve a calcular.</summary>
    public CbanReglasResultado Reaplicar()
    {
        foreach (var r in _c.Renglones.Where(r => r.Metodo == CbanMetodo.Regla && r.Estado == CbanEstadoRenglon.Conciliado && r.ComprobanteId is null).ToList()) { Separar(r); }
        foreach (var r in _c.Renglones.Where(r => r.Estado == CbanEstadoRenglon.SinCruzar && r.Metodo == CbanMetodo.ClasePorDescripcion))
        {
            r.ClaseCodigo = null; r.Metodo = CbanMetodo.Ninguno; r.Regla = null;
        }
        return AplicarReglas();
    }

    // ------------------------------------------ Trabajo de una persona ------------------------------------------

    public CbanResult Cruzar(IReadOnlyList<Guid> ids, string? clase, string? observacion, CbanMetodo metodo = CbanMetodo.Persona, string? regla = null, string? tercero = null, string? nit = null)
    {
        var rs = ids.Distinct().Select(Renglon).OfType<CbanRenglon>().ToList();
        if (rs.Count < 2) { return CbanResult.Mal("Marque por lo menos dos renglones para conciliar."); }
        var mal = rs.FirstOrDefault(r => !(Abierto(r) || r.Estado == CbanEstadoRenglon.EnEsperaDelBanco) || r.ComprobanteId is not null);
        if (mal is not null) { return CbanResult.Mal($"El rengl\u00f3n {mal.Numero} est\u00e1 en estado {Estado(mal.Estado)}. Deshaga primero ese cruce."); }
        var dif = rs.Sum(Dif);
        if (dif != 0 && Clase(clase) is null) { return CbanResult.Mal($"Los valores no son iguales: queda una diferencia de {P(dif)}. Elija la clase de la diferencia para poder unirlos."); }
        if (dif != 0 && Clase(clase)!.Tipo != CbanTipoClase.Ajuste) { return CbanResult.Mal("La clase de una diferencia debe ser de las que se registran en libros."); }
        if (dif != 0 && FaltaCliente(Clase(clase)!, dif, rs.SelectMany(z => z.Movimientos), tercero) is { } falta) { return CbanResult.Mal(falta); }
        var r = Unir(rs, dif != 0 ? CbanEstadoRenglon.ConDiferencia : CbanEstadoRenglon.Conciliado, metodo, regla);
        r.ClaseCodigo = dif != 0 ? clase : null;
        if (dif != 0 && PideCliente(clase)) { r.Tercero = Vacio(tercero); r.Nit = Vacio(nit); }
        r.Observacion = Vacio(observacion) ?? r.Observacion;
        Anotar($"Concili\u00f3 el rengl\u00f3n {r.Numero}" + (metodo == CbanMetodo.BusquedaAvanzada ? " con una b\u00fasqueda avanzada" : ""), observacion, r.Id);
        return CbanResult.Bien("Rengl\u00f3n conciliado.", r.Id);
    }

    public CbanResult Deshacer(Guid id, string motivo)
    {
        var r = Renglon(id);
        if (r is null) { return CbanResult.Mal("Ese rengl\u00f3n ya no existe. Recargue la conciliaci\u00f3n."); }
        if (r.ComprobanteId is not null) { return CbanResult.Mal("Este rengl\u00f3n tiene un comprobante. Rechace o reverse primero el comprobante."); }
        if (r.Movimientos.Count < 2) { return CbanResult.Mal("Este rengl\u00f3n no tiene un cruce para deshacer."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        var numero = r.Numero;
        var n = Separar(r);
        Anotar($"Deshizo el cruce {numero}: {n.Count} movimientos vuelven a su estado anterior", motivo);
        return CbanResult.Bien($"{n.Count} movimientos quedaron separados.");
    }

    public CbanResult Clasificar(Guid id, string? clase, string? observacion, string? tercero = null, string? nit = null)
    {
        var r = Renglon(id);
        if (r is null) { return CbanResult.Mal("Ese rengl\u00f3n ya no existe. Recargue la conciliaci\u00f3n."); }
        if (r.ComprobanteId is not null || r.Estado is CbanEstadoRenglon.Conciliado or CbanEstadoRenglon.EnAjuste) { return CbanResult.Mal("Este rengl\u00f3n ya est\u00e1 resuelto. Deshaga primero el cruce o rechace el comprobante."); }
        var k = Clase(clase);
        if (k is null) { return CbanResult.Mal("Elija una clase."); }
        bool enLibros = Tiene(r, CbanLado.Libros), dos = enLibros && Tiene(r, CbanLado.Banco);
        var l = Libros(r);
        if (k.Tipo == CbanTipoClase.Esperar && k.Codigo != CbanClases.ReclamoBanco && !enLibros) { return CbanResult.Mal($"La clase {k.Nombre} es para comprobantes que el banco todav\u00eda no refleja. Este rengl\u00f3n viene del banco."); }
        if (k.Codigo is CbanClases.CompraTransito or CbanClases.GiroCamino && l > 0) { return CbanResult.Mal($"La clase {k.Nombre} es para salidas y este rengl\u00f3n es una entrada."); }
        if (k.Codigo == CbanClases.ChequeGirado && l > 0) { return CbanResult.Mal("Un cheque girado es una salida de dinero y este rengl\u00f3n es una entrada."); }
        if (k.Codigo == CbanClases.ConsignacionTransito && l < 0) { return CbanResult.Mal("Una consignaci\u00f3n en tr\u00e1nsito es una entrada de dinero y este rengl\u00f3n es una salida."); }
        if (k.Codigo is CbanClases.SinIdentificar or CbanClases.RecaudoCliente && Dif(r) <= 0) { return CbanResult.Mal($"La clase {k.Nombre} es para dinero que entr\u00f3 al banco y no est\u00e1 en libros."); }
        if (FaltaCliente(k, Dif(r), r.Movimientos, tercero) is { } falta) { return CbanResult.Mal(falta); }
        if (r.ClaseCodigo != k.Codigo) { r.PartesJson = null; }
        r.ClaseCodigo = k.Codigo;
        r.Observacion = Vacio(observacion) ?? r.Observacion;
        r.Tercero = Vacio(tercero); r.Nit = Vacio(nit);
        if (r.Metodo != CbanMetodo.BusquedaAvanzada) { r.Metodo = CbanMetodo.Persona; r.Regla = null; }
        r.Estado = k.Tipo == CbanTipoClase.Esperar ? CbanEstadoRenglon.EnEsperaDelBanco : dos ? CbanEstadoRenglon.ConDiferencia : CbanEstadoRenglon.SinCruzar;
        Anotar($"Clasific\u00f3 el rengl\u00f3n {r.Numero} como {k.Nombre}", observacion, r.Id);
        return CbanResult.Bien("Rengl\u00f3n clasificado.", r.Id);
    }

    /// <summary>Lo que impide usar una clase de cartera: el signo del cheque devuelto o no saber quien es el cliente.</summary>
    private static string? FaltaCliente(CbanClase k, decimal dif, IEnumerable<CbanMovimiento> ms, string? tercero)
        => k.Codigo == CbanClases.ChequeDevuelto && dif >= 0 ? $"La clase {k.Nombre} es para dinero que el banco sac\u00f3 y no est\u00e1 en libros."
        : PideCliente(k.Codigo) && Vacio(tercero) is null && !ms.Any(m => Vacio(m.Tercero) is not null) ? "Escriba el cliente: el comprobante lo necesita en cartera." : null;

    // ------------------------------------------ Reparto en varias cuentas ------------------------------------------

    public List<CbanRenglon> PorAjustar() => _c.Renglones
        .Where(r => Abierto(r) && r.ComprobanteId is null && Clase(r.ClaseCodigo)?.Tipo == CbanTipoClase.Ajuste).OrderBy(r => r.Numero).ToList();

    public List<CbanRenglon> Repartibles() => PorAjustar().Where(r => Repartos.ContainsKey(r.ClaseCodigo!)).ToList();

    public List<CbanRenglon> ConCentavos() => _c.Renglones
        .Where(r => r.Estado == CbanEstadoRenglon.Conciliado && r.ComprobanteId is null && Dif(r) != 0).OrderBy(r => r.Numero).ToList();

    public static IReadOnlyDictionary<string, decimal> Partes(CbanRenglon r) => string.IsNullOrEmpty(r.PartesJson)
        ? new Dictionary<string, decimal>() : JsonSerializer.Deserialize<Dictionary<string, decimal>>(r.PartesJson) ?? new();

    public CbanResult Repartir(IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal?>> valores)
    {
        var rs = Repartibles();
        foreach (var r in rs)
        {
            var total = Math.Abs(Dif(r)); var suma = 0m; var texto = Principal(r).Descripcion;
            foreach (var parte in Repartos[r.ClaseCodigo!].Partes)
            {
                var v = valores.GetValueOrDefault(r.Id)?.GetValueOrDefault(parte.Clave);
                if (v is null) { return CbanResult.Mal($"Falta el valor de {parte.Nombre} en {texto}. Si no aplica, escriba 0."); }
                if (v < 0) { return CbanResult.Mal($"El valor de {parte.Nombre} no puede ser negativo."); }
                suma += v.Value;
            }
            if (suma > total) { return CbanResult.Mal($"En {texto} las partes suman {P(suma)} y el total es {P(total)}. Revise los valores."); }
        }
        foreach (var r in rs)
        {
            r.PartesJson = JsonSerializer.Serialize(Repartos[r.ClaseCodigo!].Partes.ToDictionary(p => p.Clave, p => Math.Round(valores[r.Id][p.Clave]!.Value, 2)));
        }
        Anotar($"Reparti\u00f3 el valor de {Cuantos(rs.Count, "rengl\u00f3n", "renglones")}: {string.Join(", ", rs.Select(r => r.Numero))}");
        return CbanResult.Bien(rs.Count == 1 ? "1 rengl\u00f3n repartido." : $"{rs.Count} renglones repartidos.");
    }

    // ------------------------------------------ Estado de conciliacion ------------------------------------------

    public CbanEstadoCuenta EstadoCuenta()
    {
        decimal sb = _c.SaldoFinalBanco ?? 0, sl = _c.SaldoFinalLibros ?? 0, cent = 0, centSin = 0;
        int nCent = 0, abiertos = 0;
        var espera = new List<CbanRenglon>(); var ajuste = new List<CbanRenglon>();
        foreach (var r in _c.Renglones.OrderBy(r => r.Numero))
        {
            switch (r.Estado)
            {
                case CbanEstadoRenglon.EnEsperaDelBanco: espera.Add(r); break;
                case CbanEstadoRenglon.EnAjuste: ajuste.Add(r); break;
                case CbanEstadoRenglon.Conciliado:
                    var d = Dif(r);
                    if (r.ComprobanteId is not null) { cent += d; } else if (d != 0) { centSin += d; nCent++; }
                    break;
                default: abiertos++; break;
            }
        }
        return new(sb, sl, espera, ajuste, cent, centSin, nCent, abiertos, sb - espera.Sum(Dif), sl + ajuste.Sum(Dif) + cent);
    }

    private static string? Vacio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
