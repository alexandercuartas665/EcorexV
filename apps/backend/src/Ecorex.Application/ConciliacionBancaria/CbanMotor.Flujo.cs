using System.Text.Json;
using Ecorex.Domain.Entities;
using static Ecorex.Application.ConciliacionBancaria.CbanCatalogo;

namespace Ecorex.Application.ConciliacionBancaria;

public sealed partial class CbanMotor
{
    // ------------------------------------------ Nacimiento y mes siguiente ------------------------------------------

    /// <summary>Crea la conciliacion de un mes. Si el anterior esta cerrado, trae sus saldos y lo que quedo en espera.</summary>
    public static CbanConciliacion Crear(CbanCuenta cuenta, DateOnly periodo, string codigo, CbanConciliacion? anterior, bool esPrimerMes)
    {
        var c = new CbanConciliacion
        {
            TenantId = cuenta.TenantId,
            CuentaId = cuenta.Id,
            Codigo = codigo,
            Periodo = periodo,
            ResponsableTenantUserId = cuenta.ResponsableTenantUserId,
            EsPrimerMes = esPrimerMes,
            SaldoInicialBanco = anterior?.SaldoFinalBanco,
            SaldoInicialLibros = anterior?.SaldoLibrosAjustado,
            Vence = periodo.AddMonths(1).AddDays(9)
        };
        if (anterior is not null)
        {
            foreach (var r in anterior.Renglones.Where(r => r.Estado == CbanEstadoRenglon.EnEsperaDelBanco).OrderBy(r => r.Numero)) { Traer(c, r, r.Movimientos); }
        }
        return c;
    }

    private static void Traer(CbanConciliacion c, CbanRenglon origen, IEnumerable<CbanMovimiento> movs)
    {
        var n = new CbanRenglon
        {
            TenantId = c.TenantId,
            ConciliacionId = c.Id,
            Numero = ++c.ConsecutivoRenglon,
            Estado = CbanEstadoRenglon.EnEsperaDelBanco,
            DeMesAnterior = true,
            Metodo = CbanMetodo.MesAnterior,
            ClaseCodigo = origen.ClaseCodigo,
            Observacion = origen.Observacion
        };
        foreach (var m in movs)
        {
            var k = new CbanMovimiento
            {
                TenantId = c.TenantId,
                ConciliacionId = c.Id,
                Lado = m.Lado,
                Fecha = m.Fecha,
                Descripcion = m.Descripcion,
                Referencia = m.Referencia,
                TipoComprobante = m.TipoComprobante,
                Comprobante = m.Comprobante,
                Tercero = m.Tercero,
                Nit = m.Nit,
                Valor = m.Valor,
                Orden = m.Orden,
                DeMesAnterior = true,
                OrigenId = m.OrigenId ?? m.Id
            };
            Mover(k, n);
            c.Movimientos.Add(k);
        }
        c.Renglones.Add(n);
    }

    /// <summary>
    /// El mes siguiente ya existia cuando se reabrio este: se conserva y solo se actualizan los saldos y las partidas en
    /// espera que cambiaron. Se llama sobre el motor del mes SIGUIENTE.
    /// </summary>
    public CbanResult Sincronizar(CbanConciliacion anterior)
    {
        int entran = 0, salen = 0;
        var hoy = anterior.Renglones.Where(r => r.Estado == CbanEstadoRenglon.EnEsperaDelBanco)
            .SelectMany(r => r.Movimientos.Select(m => (Clave: m.OrigenId ?? m.Id, Mov: m, Renglon: r))).ToDictionary(z => z.Clave);
        foreach (var m in _c.Movimientos.Where(m => m.DeMesAnterior && m.OrigenId is not null).ToList())
        {
            if (hoy.Remove(m.OrigenId!.Value)) { continue; }
            salen++;
            var r = m.Renglon!;
            if (r.ComprobanteId is not null) { return CbanResult.Mal($"El rengl\u00f3n {r.Numero} de {_c.Codigo} ya tiene comprobante y su partida sali\u00f3 del mes anterior. Rechace primero ese comprobante."); }
            if (r.Movimientos.Count > 1) { Separar(r); r = m.Renglon!; }
            _c.Renglones.Remove(r);
            _c.Movimientos.Remove(m);
        }
        foreach (var h in hoy.Values) { Traer(_c, h.Renglon, [h.Mov]); entran++; }
        _c.SaldoInicialBanco = anterior.SaldoFinalBanco; _c.SaldoInicialLibros = anterior.SaldoLibrosAjustado; _c.EnPausaPor = null;
        Recalcular();
        Anotar($"Se actualiz\u00f3 con {anterior.Codigo} versi\u00f3n {anterior.Revision}: salen {salen} partidas y entran {entran}");
        return CbanResult.Bien();
    }

    /// <summary>Primer mes: saldo del banco mas las partidas en espera debe dar el saldo en libros.</summary>
    public CbanResult SaldosIniciales(decimal banco, decimal libros, IReadOnlyList<CbanMovimiento> partidas, string? archivo, bool guardar)
    {
        if (!_c.EsPrimerMes || _c.TieneSaldosIniciales) { return CbanResult.Mal("Los saldos iniciales se escriben una sola vez, en el primer mes de la cuenta."); }
        var s = partidas.Sum(p => p.Valor);
        var d = banco + s - libros;
        if (d != 0) { return CbanResult.Mal($"No cuadra: saldo del banco {P(banco)} m\u00e1s partidas {P(s)} da {P(banco + s)}, pero libros dice {P(libros)}. Diferencia: {P(d)}. Falta o sobra una partida."); }
        if (!guardar) { return CbanResult.Bien($"Cuadra: saldo del banco {P(banco)} m\u00e1s {partidas.Count} partidas por {P(s)} da el saldo en libros {P(libros)}."); }
        _c.SaldoInicialBanco = banco; _c.SaldoInicialLibros = libros; _c.TieneSaldosIniciales = true;
        foreach (var m in partidas)
        {
            m.TenantId = _c.TenantId; m.ConciliacionId = _c.Id; m.DeMesAnterior = true;
            var r = NuevoRenglon([m]);
            r.Estado = CbanEstadoRenglon.EnEsperaDelBanco; r.DeMesAnterior = true; r.Metodo = CbanMetodo.PartidaInicial; r.ClaseCodigo = ClaseDeEspera(m);
            _c.Movimientos.Add(m);
        }
        Anotar($"Carg\u00f3 los saldos iniciales y {Cuantos(partidas.Count, "partida", "partidas")}" + (archivo is null ? "" : " de " + archivo));
        return CbanResult.Bien("Saldos iniciales guardados.");
    }

    // ------------------------------------------ Transiciones ------------------------------------------

    private List<Guid> Manos => string.IsNullOrEmpty(_c.ManosJson) ? [] : JsonSerializer.Deserialize<List<Guid>>(_c.ManosJson) ?? [];

    /// <summary>Todo el que la trabajo queda anotado: no puede revisarla aunque despues la envie otra persona.</summary>
    public void RegistrarMano(Guid? persona)
    {
        var m = Manos;
        if (persona is Guid p && !m.Contains(p)) { m.Add(p); _c.ManosJson = JsonSerializer.Serialize(m); }
    }

    public CbanResult Enviar()
    {
        if (_c.Estado is not (CbanEstado.EnProceso or CbanEstado.Devuelta)) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(_c.Estado)} y no se puede enviar."); }
        if (_c.SaldoFinalBanco is null || _c.SaldoFinalLibros is null) { return CbanResult.Mal("Faltan archivos: cargue el extracto y el auxiliar."); }
        var e = EstadoCuenta();
        if (e.Abiertos > 0) { return CbanResult.Mal($"{(e.Abiertos == 1 ? "Falta" : "Faltan")} {Cuantos(e.Abiertos, "rengl\u00f3n", "renglones")} por resolver y {P(e.PorExplicar)} por explicar. Resu\u00e9lvalos antes de enviar a revisi\u00f3n."); }
        if (e.RenglonesConCentavos > 0) { return CbanResult.Mal($"Hay {P(e.CentavosSinComprobante)} de centavos en {e.RenglonesConCentavos} renglones conciliados. Pulse \"Proponer ajustes\" para crear el comprobante de ajuste al peso."); }
        if (e.PorExplicar != 0) { return CbanResult.Mal($"Todav\u00eda hay {P(e.PorExplicar)} por explicar."); }
        if (EnDolares && (Tasa(FinDeMes) is null || _c.SaldoLibrosPesos is null || Math.Abs(Cambio()) > ToleranciaCambio)) { return CbanResult.Mal("Falta la diferencia en cambio. Escriba la tasa del cierre y pulse \"Proponer ajustes\"."); }
        if (_c.EnPausaPor is not null) { return CbanResult.Mal($"Espere a que se cierre otra vez {_c.EnPausaPor}. Sus partidas pueden cambiar."); }
        RegistrarMano(x.Usuario); RegistrarMano(_c.ResponsableTenantUserId);
        var manos = Manos;
        var revisor = new[] { x.Cuenta.RevisorTenantUserId, x.Cuenta.AprobadorTenantUserId }.FirstOrDefault(u => u is Guid g && !manos.Contains(g));
        if (revisor is null) { return CbanResult.Mal("No hay quien la revise: el contador y el representante de la cuenta ya la trabajaron o no est\u00e1n escritos. C\u00e1mbielos en Configuraci\u00f3n."); }
        if (x.Cuenta.PideAprobacion && x.Cuenta.AprobadorTenantUserId is null) { return CbanResult.Mal("La cuenta pide la firma del representante y no tiene uno escrito. Escr\u00edbalo en Configuraci\u00f3n."); }
        _c.Estado = CbanEstado.EnRevision; _c.RevisorTenantUserId = revisor; _c.Motivo = null;
        Anotar(revisor == x.Cuenta.AprobadorTenantUserId && revisor != x.Cuenta.RevisorTenantUserId
            ? "Envi\u00f3 a revisi\u00f3n del representante: el contador trabaj\u00f3 la conciliaci\u00f3n" : "Envi\u00f3 a revisi\u00f3n del contador");
        return CbanResult.Bien("Enviada a revisi\u00f3n.");
    }

    public CbanResult Aprobar()
    {
        if (x.Usuario is not Guid yo) { return CbanResult.Mal("No se reconoce el usuario."); }
        if (_c.Estado == CbanEstado.EnRevision)
        {
            if (Manos.Contains(yo)) { return CbanResult.Mal("Usted trabaj\u00f3 en esta conciliaci\u00f3n y no puede aprobar su propio trabajo."); }
            if (_c.RevisorTenantUserId != yo) { return CbanResult.Mal("La revisi\u00f3n la tiene otra persona."); }
            if (EstadoCuenta().Abiertos is var ab and > 0) { return CbanResult.Mal((ab == 1 ? "Queda 1 rengl\u00f3n" : $"Quedan {ab} renglones") + " por resolver. Devu\u00e9lvala al auxiliar para que lo corrija."); }
            foreach (var a in _c.Comprobantes.Where(a => a.Estado == CbanEstadoComprobante.Propuesto)) { a.Estado = CbanEstadoComprobante.Aprobado; }
            _c.RevisadaPorTenantUserId = yo;
            if (yo == x.Cuenta.AprobadorTenantUserId || !x.Cuenta.PideAprobacion)
            {
                _c.Estado = CbanEstado.Aprobada; _c.AprobadaPorTenantUserId = yo == x.Cuenta.AprobadorTenantUserId ? yo : null;
                Anotar(x.Cuenta.PideAprobacion ? "Revis\u00f3 y aprob\u00f3 en un solo paso" : "Revis\u00f3 y aprob\u00f3. Esta cuenta no pide la firma del representante");
                return CbanResult.Bien("Conciliaci\u00f3n aprobada.");
            }
            _c.Estado = CbanEstado.PorAprobar;
            Anotar("Revis\u00f3 y pas\u00f3 a aprobaci\u00f3n del representante");
            return CbanResult.Bien("Revisada. Pasa a la firma del representante.");
        }
        if (_c.Estado != CbanEstado.PorAprobar) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(_c.Estado)} y no se puede aprobar."); }
        if (x.Cuenta.AprobadorTenantUserId != yo) { return CbanResult.Mal("La firma le corresponde al representante de la cuenta."); }
        _c.Estado = CbanEstado.Aprobada; _c.AprobadaPorTenantUserId = yo;
        Anotar("Aprob\u00f3 la conciliaci\u00f3n");
        return CbanResult.Bien("Conciliaci\u00f3n aprobada.");
    }

    private bool Decide(Guid? yo) => yo is not null && (yo == _c.RevisorTenantUserId || yo == x.Cuenta.RevisorTenantUserId || yo == x.Cuenta.AprobadorTenantUserId);

    private void DevolverComprobantes()
    {
        foreach (var a in _c.Comprobantes.Where(a => a.Estado == CbanEstadoComprobante.Aprobado && a.ReversaDeId is null)) { a.Estado = CbanEstadoComprobante.Propuesto; }
    }

    public CbanResult Devolver(string motivo)
    {
        if (_c.Estado is not (CbanEstado.EnRevision or CbanEstado.PorAprobar)) { return CbanResult.Mal("Solo se devuelve una conciliaci\u00f3n en revisi\u00f3n o por aprobar."); }
        if (!Decide(x.Usuario)) { return CbanResult.Mal("La devuelve quien la revisa o la aprueba."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo: es lo que lee el auxiliar."); }
        DevolverComprobantes();
        _c.Estado = CbanEstado.Devuelta; _c.Motivo = motivo;
        Anotar("Devolvi\u00f3 la conciliaci\u00f3n", motivo);
        return CbanResult.Bien("Conciliaci\u00f3n devuelta.");
    }

    /// <summary>Cierra el mes. El servicio crea o actualiza el siguiente en la misma transaccion.</summary>
    public CbanResult Cerrar()
    {
        if (_c.Estado != CbanEstado.Aprobada) { return CbanResult.Mal("Solo se cierra una conciliaci\u00f3n aprobada."); }
        if (!Decide(x.Usuario)) { return CbanResult.Mal("El mes lo cierra el contador o el representante de la cuenta."); }
        if (_c.EnPausaPor is not null) { return CbanResult.Mal($"Primero cierre otra vez {_c.EnPausaPor}."); }
        var falta = _c.Comprobantes.Where(a => a.Estado is CbanEstadoComprobante.Aprobado or CbanEstadoComprobante.DistintoEnErp
            || (a.Estado == CbanEstadoComprobante.Exportado && Efecto(a) != 0)).OrderBy(a => a.Codigo).ToList();
        if (falta.FirstOrDefault(a => a.Estado == CbanEstadoComprobante.DistintoEnErp) is { } d) { return CbanResult.Mal($"El comprobante {d.Codigo} tiene otro valor en el ERP. Corr\u00edjalo all\u00e1 y pulse \"Comprobar con el auxiliar\"."); }
        var sinExportar = falta.Where(a => a.Estado == CbanEstadoComprobante.Aprobado).Select(a => a.Codigo).ToList();
        if (sinExportar.Count > 0) { return CbanResult.Mal($"Falta exportar {string.Join(", ", sinExportar)} para registrarlos en el ERP. Exp\u00f3rtelos en la pesta\u00f1a Ajustes."); }
        if (falta.Count > 0) { return CbanResult.Mal($"Falta comprobar {string.Join(", ", falta.Select(a => a.Codigo))} en el ERP. En la pesta\u00f1a Ajustes, pulse \"Comprobar con el auxiliar\"."); }
        var e = EstadoCuenta();
        _c.SaldoLibrosAjustado = e.LibrosConciliado; _c.Estado = CbanEstado.Cerrada; _c.CerradaEl = x.Ahora; _c.Motivo = null;
        Anotar($"Cerr\u00f3 {Mes(_c.Periodo)}, versi\u00f3n {_c.Revision}. Renglones que pasan al mes siguiente: {e.EnEspera.Count}");
        return CbanResult.Bien($"Mes cerrado. Renglones que pasan al mes siguiente: {e.EnEspera.Count}.");
    }

    public CbanResult Reabrir(string motivo, CbanMotor? siguiente)
    {
        if (_c.Estado != CbanEstado.Cerrada) { return CbanResult.Mal("Solo se reabre un mes cerrado."); }
        if (!Decide(x.Usuario)) { return CbanResult.Mal("El mes lo reabre el contador o el representante de la cuenta."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        if (siguiente is not null)
        {
            var s = siguiente._c;
            if (s.Estado == CbanEstado.Cerrada) { return CbanResult.Mal($"{Mes(s.Periodo)} ya est\u00e1 cerrado. Reabra primero {s.Codigo}."); }
            s.EnPausaPor = _c.Codigo;
            if (s.Estado is CbanEstado.EnRevision or CbanEstado.PorAprobar or CbanEstado.Aprobada)
            {
                siguiente.DevolverComprobantes();
                s.Estado = CbanEstado.Devuelta; s.Motivo = $"Se reabri\u00f3 {_c.Codigo}.";
            }
            siguiente.Anotar($"Se conserva. Se actualiza cuando se cierre otra vez {_c.Codigo}", motivo);
        }
        _c.SaldoLibrosAjustado = null; _c.CerradaEl = null; _c.Revision++; _c.Estado = CbanEstado.Devuelta; _c.Motivo = motivo;
        Anotar($"Reabri\u00f3 el mes. Empieza la versi\u00f3n {_c.Revision}", motivo);
        return CbanResult.Bien($"Mes reabierto. Empieza la versi\u00f3n {_c.Revision}.");
    }

    public CbanResult Suspender(string motivo)
    {
        if (_c.Estado is CbanEstado.Cerrada or CbanEstado.Anulada or CbanEstado.Suspendida) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(_c.Estado)} y no se puede suspender."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        _c.EstadoAntesDeSuspender = _c.Estado; _c.Estado = CbanEstado.Suspendida; _c.Motivo = motivo;
        Anotar("Suspendi\u00f3 la conciliaci\u00f3n", motivo);
        return CbanResult.Bien("Conciliaci\u00f3n suspendida.");
    }

    public CbanResult Reanudar()
    {
        if (_c.Estado != CbanEstado.Suspendida) { return CbanResult.Mal("No est\u00e1 suspendida."); }
        _c.Estado = _c.EstadoAntesDeSuspender ?? CbanEstado.EnProceso; _c.EstadoAntesDeSuspender = null; _c.Motivo = null;
        Anotar("Reanud\u00f3 la conciliaci\u00f3n");
        return CbanResult.Bien("Conciliaci\u00f3n reanudada.");
    }

    public CbanResult Anular(string motivo)
    {
        if (_c.Estado is CbanEstado.Cerrada or CbanEstado.Anulada) { return CbanResult.Mal(_c.Estado == CbanEstado.Cerrada ? "Un mes cerrado no se anula: re\u00e1bralo." : "Ya est\u00e1 anulada."); }
        if (_c.Comprobantes.Any(a => a.Estado is CbanEstadoComprobante.Exportado or CbanEstadoComprobante.Registrado or CbanEstadoComprobante.DistintoEnErp)) { return CbanResult.Mal("Tiene comprobantes que ya salieron al programa contable. Rev\u00e9rselos primero."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        foreach (var a in _c.Comprobantes.Where(a => a.Estado is CbanEstadoComprobante.Propuesto or CbanEstadoComprobante.Aprobado)) { a.Estado = CbanEstadoComprobante.Rechazado; a.Motivo = "Se anul\u00f3 la conciliaci\u00f3n"; }
        _c.Estado = CbanEstado.Anulada; _c.Motivo = motivo;
        Anotar("Anul\u00f3 la conciliaci\u00f3n", motivo);
        return CbanResult.Bien("Conciliaci\u00f3n anulada.");
    }

    public CbanResult Reasignar(Guid persona, string nombre, string motivo)
    {
        if (_c.Estado is CbanEstado.Cerrada or CbanEstado.Anulada) { return CbanResult.Mal($"Est\u00e1 en estado {Estado(_c.Estado)} y no se reasigna."); }
        if (Vacio(motivo) is null) { return CbanResult.Mal("Escriba el motivo."); }
        RegistrarMano(_c.ResponsableTenantUserId); RegistrarMano(persona);
        _c.ResponsableTenantUserId = persona;
        Anotar($"Pas\u00f3 la conciliaci\u00f3n a {nombre}", motivo);
        return CbanResult.Bien($"Ahora la trabaja {nombre}.");
    }
}
