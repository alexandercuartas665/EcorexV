using System.Collections.Concurrent;
using System.Reflection;
using System.Text.RegularExpressions;
using Ecorex.Application.Common;
using Ecorex.Domain.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Encargo abierto a partir de otro ya presentado.</summary>
public sealed record PtDerivadoDto(Guid Id, string Codigo, PtDerivado Tipo, PtObligacion Obligacion, PtEncargoEstado Estado, bool Presentado, PtSituacion? Situacion, DateOnly? Notificado, DateOnly? Plazo)
{
    public bool Abierto => !Presentado && Estado != PtEncargoEstado.Cancelado;
}

/// <summary>Pedido o decision de que una obligacion exigida no aplica (RN-PT-108).</summary>
public sealed record PtNoAplicaDto(string Motivo, string? Soporte, string PedidaPor, DateTimeOffset? PedidaEn, string? AprobadaPor, DateTimeOffset? AprobadaEn);

public partial interface IPtEncargosService
{
    /// <summary>El gerente pide que una obligacion exigida no aplique, con motivo y soporte. La decide el socio (RN-PT-108).</summary>
    Task<PtResult> PedirNoAplicaAsync(Guid id, long version, PtObligacion o, string? motivo, string nombre, byte[] archivo, CancellationToken ct = default);
    Task<PtResult> AprobarNoAplicaAsync(Guid id, long version, PtObligacion o, CancellationToken ct = default);
    /// <summary>Rechaza el pedido o revierte lo aprobado: la obligacion vuelve a exigirse.</summary>
    Task<PtResult> QuitarNoAplicaAsync(Guid id, long version, PtObligacion o, string? motivo, CancellationToken ct = default);
    /// <summary>Abre el encargo que corrige una declaracion o un informe local ya presentados (RN-PT-107).</summary>
    Task<PtCrearResult> CorregirAsync(Guid id, long version, PtObligacion o, PtSituacion? situacion, string? motivo, CancellationToken ct = default);
    /// <summary>Abre el encargo que atiende un requerimiento de la DIAN y congela el expediente original mientras se responde.</summary>
    Task<PtCrearResult> RequerimientoAsync(Guid id, long version, PtObligacion o, DateOnly? notificado, string? referencia, CancellationToken ct = default);
    /// <summary>Cancela una correccion o un requerimiento abierto por error, sin nada publicado.</summary>
    Task<PtResult> CancelarDerivadoAsync(Guid id, long version, string? motivo, CancellationToken ct = default);
}

/// <summary>Lo que pasa despues de presentar: correccion, requerimiento y "No aplica".</summary>
public sealed partial class PtEncargosService
{
    /// <summary>Textos de la situacion en que se corrige.</summary>
    public static readonly IReadOnlyDictionary<PtSituacion, string> Situaciones = new Dictionary<PtSituacion, string>
    {
        [PtSituacion.Voluntaria] = "Voluntaria, antes de requerimiento o pliego",
        [PtSituacion.TrasRequerimiento] = "Despu\u00e9s de requerimiento o pliego de cargos",
        [PtSituacion.TrasLiquidacion] = "Despu\u00e9s de liquidaci\u00f3n oficial o resoluci\u00f3n sanci\u00f3n",
    };

    // ============================================== No aplica (RN-PT-108) ==============================================

    public async Task<PtResult> PedirNoAplicaAsync(Guid id, long version, PtObligacion o, string? motivo, string nombre, byte[] archivo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, [PtRol.Gerente])) { return PtResult.Mal($"Que una obligaci\u00f3n no aplica lo pide el gerente. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba por qu\u00e9 no aplica, aunque el c\u00e1lculo la exija"); }
        return await ConArchivoAsync(id, version, PtEmisionReglas.CampoNoAplica(o), nombre, archivo, (f, g) => EditarAsync(id, version, [PtRol.Gerente], "Lo pide el gerente", false, (e, _) =>
        {
            if (e.Derivado is not null) { return Cambio.Mal("Este encargo existe solo por esa obligaci\u00f3n: canc\u00e9lelo si se abri\u00f3 por error"); }
            if (e.Obligaciones.FirstOrDefault(x => x.Obligacion == o) is not { Exigida: true, Estado: PtObligacionEstado.Pendiente } x) { return Cambio.Mal("Solo se pide para una obligaci\u00f3n que exige la ley y est\u00e1 pendiente"); }
            if (x.NaPedidaEn is not null) { return Cambio.Mal("Ya hay un pedido por decidir"); }
            (x.NaMotivo, x.NaArchivoId, x.NaPedidaPor, x.NaPedidaEn) = (m, f.Id, yo.Nombre, reloj.Ahora());
            AvisarA(e, [e.SocioId], $"{e.Codigo}: decida si {PtObligaciones.Corto(o)} no aplica", $"{yo.Nombre} pide marcar {PtObligaciones.Nombre(o)} como No aplica: {m}");
            return Cambio.Con($"{PtObligaciones.Nombre(o)}: el gerente pide que no aplique (RN-PT-108). Motivo: {m}. Soporte RI-{f.Numero:00} v{f.VersionArchivo}. Falta la decisi\u00f3n del socio");
        }, ct, g, matriz: false), ct);
    }

    private async Task<string?> NoDecideNaAsync(Guid id, CancellationToken ct)
        => await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e ? "Encargo no encontrado." : await NoSocioAsync(e, await YoAsync(ct), "decide si una obligaci\u00f3n no aplica", ct);

    public async Task<PtResult> AprobarNoAplicaAsync(Guid id, long version, PtObligacion o, CancellationToken ct = default)
    {
        if (await NoDecideNaAsync(id, ct) is string no) { return PtResult.Mal(no); }
        var yo = await YoAsync(ct);
        Guid? tarea = null;
        var motivo = "";
        var r = await EditarAsync(id, version, [PtRol.Socio], "Lo decide el socio del encargo", true, (e, _) =>
        {
            if (e.Obligaciones.FirstOrDefault(x => x.Obligacion == o) is not { NaPedidaEn: not null, NaAprobadaEn: null } x) { return Cambio.Mal("No hay un pedido por decidir"); }
            if (x.Estado != PtObligacionEstado.Pendiente) { return Cambio.Mal("Esa obligaci\u00f3n ya se present\u00f3"); }
            (x.NaAprobadaPor, x.NaAprobadaEn) = (yo.Nombre, reloj.Ahora());
            if (e.Programaciones.FirstOrDefault(p => p.Obligacion == o) is { } p) { (p.Activa, tarea) = (false, p.TaskItemId); }
            motivo = x.NaMotivo!;
            AvisarA(e, [e.GerenteId, e.DocumentadorId], $"{e.Codigo}: {PtObligaciones.Corto(o)} no aplica", $"{yo.Nombre} lo aprob\u00f3: {motivo}");
            return Cambio.Con($"{PtObligaciones.Nombre(o)}: No aplica, aprobado por el socio (RN-PT-108). Motivo: {motivo}. Su programaci\u00f3n queda pausada");
        }, ct);
        if (!r.Ok || tarea is not Guid t) { return r; }
        return await disparador.CerrarTareaAsync(t, $"La obligaci\u00f3n no aplica: {motivo}", yo, ct) is string falla ? PtResult.Bien($"{r.Mensaje}. Su tarea sigue abierta: {falla}") : PtResult.Bien(r.Mensaje + ". Su tarea qued\u00f3 cerrada");
    }

    public async Task<PtResult> QuitarNoAplicaAsync(Guid id, long version, PtObligacion o, string? motivo, CancellationToken ct = default)
    {
        if (await NoDecideNaAsync(id, ct) is string no) { return PtResult.Mal(no); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo: lo ve el gerente"); }
        return await EditarAsync(id, version, [PtRol.Socio], "Lo decide el socio del encargo", true, (e, _) =>
        {
            if (e.Obligaciones.FirstOrDefault(x => x.Obligacion == o) is not { NaPedidaEn: not null } x) { return Cambio.Mal("Esa obligaci\u00f3n no tiene un pedido de No aplica"); }
            var aprobada = x.NaAprobadaEn is not null;
            (x.NaMotivo, x.NaArchivoId, x.NaPedidaPor, x.NaPedidaEn, x.NaAprobadaPor, x.NaAprobadaEn) = (null, null, null, null, null, null);
            if (aprobada && e.Programaciones.FirstOrDefault(p => p.Obligacion == o) is { TaskItemId: not null } p)
            {
                // Su tarea se cerro al aprobar: al reanudar sale una nueva.
                (p.TaskItemId, p.TaskNumber, p.DisparadaEn, p.LeTocaba, p.ReservadaEn, p.PorRevisarEn) = (null, null, null, null, null, null);
            }
            AvisarA(e, [e.GerenteId], $"{e.Codigo}: {PtObligaciones.Corto(o)} s\u00ed aplica", $"El socio {(aprobada ? "revirti\u00f3 el No aplica" : "no acept\u00f3 el pedido")}: {m}");
            return Cambio.Con($"{PtObligaciones.Nombre(o)}: {(aprobada ? "el socio revierte el No aplica y vuelve a exigirse. Reanude su programaci\u00f3n" : "el socio no acepta que no aplique")} (RN-PT-108). Motivo: {m}");
        }, ct);
    }

    // ============================================== Derivados ==============================================

    [GeneratedRegex(@"-[CR]\d+$")]
    private static partial Regex SufijoRx();

    internal static async Task<List<PtDerivadoDto>> DerivadosAsync(IApplicationDbContext db, Guid origen, CancellationToken ct)
        => (await (from d in db.PtEncargos.AsNoTracking()
                   where d.OrigenId == origen && d.Derivado != null && d.SoloObligacion != null
                   select new { d.Id, d.Codigo, d.Derivado, d.SoloObligacion, d.Estado, d.Situacion, d.Notificado, d.Plazo, d.NumeroCorreccion, Fila = db.PtEncargoObligaciones.Where(o => o.EncargoId == d.Id && o.Obligacion == d.SoloObligacion).Select(o => o.Estado).FirstOrDefault() }).ToListAsync(ct))
            .OrderBy(d => d.NumeroCorreccion).Select(d => new PtDerivadoDto(d.Id, d.Codigo, d.Derivado!.Value, d.SoloObligacion!.Value, d.Estado, PtEncargoTextos.Lista(d.Fila), d.Situacion, d.Notificado, d.Plazo)).ToList();

    /// <summary>Requerimiento sin responder que congela este expediente; null si no hay.</summary>
    internal static async Task<PtDerivadoDto?> CongeladoAsync(IApplicationDbContext db, Guid id, CancellationToken ct)
        => (await DerivadosAsync(db, id, ct)).FirstOrDefault(d => d is { Tipo: PtDerivado.Requerimiento, Abierto: true });

    internal static string Congelado(PtDerivadoDto r) => $"Requerimiento sobre {PtObligaciones.Corto(r.Obligacion)}: el expediente est\u00e1 congelado hasta cargar la respuesta en {r.Codigo}";

    /// <summary>Encargo con sus obligaciones presentadas y quien puede derivarlo. Deja el encargo rastreado.</summary>
    private async Task<(PtEncargo? E, PtReglas? R, PtEncargoObligacion? O, string? Error)> ParaDerivarAsync(Guid id, long version, PtObligacion o, CancellationToken ct)
    {
        db.SoltarRastreo();
        if (await db.PtEncargos.Include(x => x.Cliente).FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return (null, null, null, "Encargo no encontrado."); }
        if (e.Version != version) { return (null, null, null, Recargar); }
        if (o is not (PtObligacion.DI or PtObligacion.IL)) { return (null, null, null, "Solo se abre sobre la declaraci\u00f3n informativa o el informe local"); }
        if (e.Derivado == PtDerivado.Requerimiento) { return (null, null, null, "Este encargo atiende un requerimiento: \u00e1bralo desde el encargo original"); }
        if (await db.PtEncargoObligaciones.AsNoTracking().FirstOrDefaultAsync(x => x.EncargoId == id && x.Obligacion == o, ct) is not { } fila || !PtEncargoTextos.Lista(fila.Estado)) { return (null, null, null, $"{PtObligaciones.Nombre(o)}: a\u00fan no tiene acuse. Sin presentar no hay nada que corregir ni responder"); }
        return (await ReglasAsync(ct)).FirstOrDefault(x => x.AnioGravable == e.AnioGravable) is { Aprobado: true } r ? (e, r, fila, null) : (null, null, null, SinAprobar(e.AnioGravable));
    }

    public async Task<PtCrearResult> CorregirAsync(Guid id, long version, PtObligacion o, PtSituacion? situacion, string? motivo, CancellationToken ct = default)
    {
        static PtCrearResult Mal(string m) => new(false, m);
        var yo = await YoAsync(ct);
        var (e, reglas, _, error) = await ParaDerivarAsync(id, version, o, ct);
        if (e is null || reglas is null) { return Mal(error!); }
        if (await NoSocioAsync(e, yo, "abre una correcci\u00f3n", ct) is string no) { return Mal(no); }
        if (situacion is not PtSituacion s || !Enum.IsDefined(s)) { return Mal("Elija en qu\u00e9 momento se corrige: de eso depende la sanci\u00f3n"); }
        if (s == PtSituacion.TrasLiquidacion) { return Mal("Despu\u00e9s de la liquidaci\u00f3n oficial o de la resoluci\u00f3n sanci\u00f3n ya no se corrige: el camino es el recurso (RN-PT-107)"); }
        if (Clip(motivo, 500) is not string m) { return Mal("Escriba qu\u00e9 se corrige y por qu\u00e9"); }

        var hijos = (await DerivadosAsync(db, id, ct)).Where(d => d.Obligacion == o && d.Estado != PtEncargoEstado.Cancelado).ToList();
        if (hijos.LastOrDefault(d => d.Tipo == PtDerivado.Correccion) is { } previa)
        {
            return Mal(previa.Abierto ? $"Ya hay una correcci\u00f3n abierta: {previa.Codigo}" : $"Lo \u00faltimo presentado es la correcci\u00f3n {previa.Codigo}: corrija desde ese encargo");
        }
        // Un requerimiento sobre lo que este encargo corrige tambien cierra la puerta a la correccion voluntaria.
        var requeridos = hijos.Where(d => d.Tipo == PtDerivado.Requerimiento).ToList();
        for (var arriba = e.OrigenId; arriba is Guid a; arriba = await db.PtEncargos.AsNoTracking().Where(x => x.Id == a).Select(x => x.OrigenId).FirstOrDefaultAsync(ct))
        {
            requeridos.AddRange((await DerivadosAsync(db, a, ct)).Where(d => d.Tipo == PtDerivado.Requerimiento && d.Obligacion == o && d.Estado != PtEncargoEstado.Cancelado));
        }
        if (s == PtSituacion.Voluntaria && requeridos.Count > 0)
        {
            PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), $"Intento de correcci\u00f3n voluntaria de {PtObligaciones.Corto(o)} bloqueado: hay un requerimiento, {requeridos[^1].Codigo}");
            await db.SaveChangesAsync(ct);
            return Mal($"La DIAN ya requiri\u00f3 esta obligaci\u00f3n ({requeridos[^1].Codigo}): la correcci\u00f3n dej\u00f3 de ser voluntaria. Elija \u00ab{Situaciones[PtSituacion.TrasRequerimiento]}\u00bb");
        }
        var abierto = requeridos.LastOrDefault(d => d.Abierto);
        var plazo = abierto?.Plazo ?? reglas.Vence(o, e.Cliente!.Nit, false)?.AddYears(reglas.Despues.AniosCorreccion);
        if (plazo is not DateOnly p) { return Mal("Falta la fecha de vencimiento de esa obligaci\u00f3n en los par\u00e1metros del a\u00f1o"); }
        if (p < reloj.Hoy()) { return Mal($"El plazo para corregir venci\u00f3 el {p:dd/MM/yyyy}"); }

        var ops = await db.PtEncargoOperaciones.AsNoTracking().Where(x => x.EncargoId == id).Select(x => new { x.Tipo, x.Monto, x.Principal }).ToListAsync(ct);
        var total = PtSanciones.Base(ops.Select(x => (x.Tipo, x.Monto, x.Principal)));
        var (conducta, reducida) = PtSanciones.DeCorreccion(o, s);
        var sancion = PtSanciones.Calcular(reglas, conducta, total, total, null, null, reducida);
        return await DerivarAsync(e, o, PtDerivado.Correccion, s, null, p, yo,
            $"Correcci\u00f3n de {PtObligaciones.Nombre(o)} de {e.Codigo} (RN-PT-107). {Situaciones[s]}. Motivo: {m}. Plazo: {p:dd/MM/yyyy}. Exposici\u00f3n si la correcci\u00f3n toca todas las operaciones: {Pesos(sancion.Valor)}, estimaci\u00f3n que no es una liquidaci\u00f3n oficial", ct);
    }

    public async Task<PtCrearResult> RequerimientoAsync(Guid id, long version, PtObligacion o, DateOnly? notificado, string? referencia, CancellationToken ct = default)
    {
        static PtCrearResult Mal(string m) => new(false, m);
        var yo = await YoAsync(ct);
        if (!Puede(yo, Gestion)) { return Mal($"Solo el gerente o el socio registran un requerimiento. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        var (e, reglas, _, error) = await ParaDerivarAsync(id, version, o, ct);
        if (e is null || reglas is null) { return Mal(error!); }
        if (notificado is not DateOnly n) { return Mal("Escriba la fecha en que la DIAN notific\u00f3 el requerimiento"); }
        if (n > reloj.Hoy()) { return Mal("La fecha de notificaci\u00f3n no puede ser futura"); }
        if (Clip(referencia, 200) is not string q) { return Mal("Escriba el n\u00famero o el asunto del requerimiento"); }
        if ((await DerivadosAsync(db, id, ct)).FirstOrDefault(d => d is { Tipo: PtDerivado.Requerimiento, Abierto: true } && d.Obligacion == o) is { } ya) { return Mal($"Ya hay un requerimiento abierto sobre {PtObligaciones.Corto(o)}: {ya.Codigo}"); }
        var plazo = n.AddMonths(reglas.Despues.MesesRequerimiento);
        return await DerivarAsync(e, o, PtDerivado.Requerimiento, null, n, plazo, yo,
            $"Requerimiento de la DIAN sobre {PtObligaciones.Nombre(o)} de {e.Codigo}: {q}. Notificado el {n:dd/MM/yyyy}; se responde a m\u00e1s tardar el {plazo:dd/MM/yyyy} ({reglas.Despues.MesesRequerimiento} mes(es))", ct);
    }

    /// <summary>
    /// Crea el encargo derivado con una copia de lo que respalda la obligacion. El original no cambia. La aprobacion de arranque se
    /// conserva porque los insumos son los mismos; las secciones y la emision se vuelven a aprobar.
    /// </summary>
    private async Task<PtCrearResult> DerivarAsync(PtEncargo src, PtObligacion o, PtDerivado tipo, PtSituacion? situacion, DateOnly? notificado, DateOnly plazo, PtYoDto yo, string texto, CancellationToken ct)
    {
        var id = src.Id;
        var ahora = reloj.Ahora();
        var reglas = (await ReglasAsync(ct)).First(r => r.AnioGravable == src.AnioGravable);
        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var otros = await db.PtEncargos.AsNoTracking().Where(x => x.ClienteId == src.ClienteId && x.AnioGravable == src.AnioGravable).Select(x => new { x.Codigo, x.NumeroCorreccion }).ToListAsync(ct);
        var raiz = $"{SufijoRx().Replace(src.Codigo, "")}-{(tipo == PtDerivado.Correccion ? 'C' : 'R')}";

        var n = Copia(src);
        n.Codigo = raiz + (otros.Count(x => x.Codigo.StartsWith(raiz, StringComparison.Ordinal)) + 1);
        n.NumeroCorreccion = otros.Max(x => x.NumeroCorreccion) + 1;
        (n.OrigenId, n.Derivado, n.SoloObligacion, n.Situacion, n.Notificado, n.Plazo) = (id, tipo, o, situacion, notificado, plazo);
        (n.Estado, n.ActivadoEn, n.ActivadoPor, n.CalculadoEn) = (PtEncargoEstado.ArranqueAprobado, ahora, yo.Nombre, null);
        (n.EmisionHuellaJson, n.DevueltaHuellaJson, n.MotivoVersion, n.CerradoEn, n.CerradoPor, n.LimiteInsumos) = (null, null, null, null, null, null);
        (n.DocumentoHuella, n.DocumentoVerificadoPor, n.DocumentoVerificadoEn, n.MaestroHuella, n.MaestroVerificadoPor, n.MaestroVerificadoEn) = (null, null, null, null, null, null);
        db.PtEncargos.Add(n);

        // ---- Quien del cliente ya trabajaba el original trabaja este. El invitado externo no: su encargo era un formulario puntual.
        foreach (var x in await db.PtAccesoFormularios.AsNoTracking().Where(x => x.EncargoId == id && x.Acceso!.Rol != PtAccesoRol.Externo).ToListAsync(ct)) { var c = Copia(x); c.EncargoId = n.Id; db.PtAccesoFormularios.Add(c); }

        // ---- Expediente: el mismo archivo guardado, con su propia fila. Calidad y los acuses son del original.
        var ids = new Dictionary<Guid, Guid>();
        Guid? Otro(Guid? x) => x is Guid g && ids.TryGetValue(g, out var r) ? r : null;
        var archivos = (await db.PtArchivos.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct)).Where(x => !PtEmisionReglas.Interno(x) || x.Campo == PtEmisionReglas.CampoMatriz).Select(x => Con(x, ids)).ToList();
        foreach (var a in archivos) { (a.EncargoId, a.MovidoAArchivoId, a.MovidoDeArchivoId) = (n.Id, Otro(a.MovidoAArchivoId), Otro(a.MovidoDeArchivoId)); }
        db.PtArchivos.AddRange(archivos);
        n.MatrizSoporteId = Otro(n.MatrizSoporteId);

        // ---- Vinculados y matriz.
        var vinculados = (await db.PtEncargoVinculados.AsNoTracking().Where(x => x.EncargoId == id && !x.IsDeleted).ToListAsync(ct)).Select(x => Con(x, ids)).ToList();
        foreach (var v in vinculados) { v.EncargoId = n.Id; }
        db.PtEncargoVinculados.AddRange(vinculados);
        var viejos = ids.Keys.ToList();
        foreach (var d in await db.PtVinculadoDirecciones.AsNoTracking().Where(x => viejos.Contains(x.VinculadoId)).ToListAsync(ct)) { var c = Copia(d); c.VinculadoId = ids[d.VinculadoId]; db.PtVinculadoDirecciones.Add(c); }
        foreach (var x in (await db.PtEncargoOperaciones.AsNoTracking().Where(x => x.EncargoId == id && !x.IsDeleted).ToListAsync(ct)).Select(x => Con(x, ids))) { (x.EncargoId, x.VinculadoId) = (n.Id, ids[x.VinculadoId]); db.PtEncargoOperaciones.Add(x); }
        foreach (var x in await db.PtSoportesJnc.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct))
        {
            if (Otro(x.VinculadoId) is not Guid v) { continue; }
            var c = Copia(x);
            (c.EncargoId, c.VinculadoId, c.ArchivoId) = (n.Id, v, Otro(x.ArchivoId));
            db.PtSoportesJnc.Add(c);
        }
        foreach (var x in await db.PtEncargoCifras.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct)) { var c = Copia(x); (c.EncargoId, c.ArchivoId) = (n.Id, Otro(x.ArchivoId)); db.PtEncargoCifras.Add(c); }

        // ---- Formularios aceptados. Sus respuestas citan los archivos por id.
        var formularios = (await db.PtFormularios.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct)).Select(x => Con(x, ids)).ToList();
        foreach (var f in formularios)
        {
            f.EncargoId = n.Id;
            (f.PedidoEn, f.PedidoPor, f.PedidoMotivo, f.PedidoRespuesta) = (null, null, null, null);
            foreach (var (viejo, nuevo) in ids) { f.DatosJson = f.DatosJson.Replace(viejo.ToString(), nuevo.ToString(), StringComparison.OrdinalIgnoreCase); }
        }
        db.PtFormularios.AddRange(formularios);
        foreach (var b in await db.PtBrechas.AsNoTracking().Where(b => b.Formulario!.EncargoId == id && !b.IsDeleted).ToListAsync(ct)) { var c = Copia(b); c.FormularioId = ids[b.FormularioId]; db.PtBrechas.Add(c); }

        // ---- Analisis economico, con su confirmacion: vale mientras no cambien las cifras.
        foreach (var x in await db.PtAnalisisEconomicos.AsNoTracking().Include(a => a.Comparables).ThenInclude(c => c.Cambios).Where(a => a.EncargoId == id).ToListAsync(ct))
        {
            var a = Copia(x);
            (a.EncargoId, a.OperacionId, a.SegCertificacionId, a.SegEstadosId, a.SegHojasId) = (n.Id, Otro(x.OperacionId), Otro(x.SegCertificacionId), Otro(x.SegEstadosId), Otro(x.SegHojasId));
            if (x.OperacionId is not null && a.OperacionId is null) { continue; } // de una operacion que ya no esta
            db.PtAnalisisEconomicos.Add(a);
            foreach (var y in x.Comparables)
            {
                var c = Copia(y);
                (c.AnalisisId, c.ArchivoId) = (a.Id, Otro(y.ArchivoId));
                db.PtComparables.Add(c);
                foreach (var z in y.Cambios) { var k = Copia(z); k.ComparableId = c.Id; db.PtComparableCambios.Add(k); }
            }
        }

        // ---- Informe local: el texto se conserva, pero lo aprueba otra vez una persona.
        if (o == PtObligacion.IL)
        {
            foreach (var x in (await db.PtDocumentoSecciones.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct)).Where(x => !PtMaestro.Es(x.Codigo)))
            {
                var c = Copia(x);
                (c.EncargoId, c.Estado) = (n.Id, x.Texto.Length > 0 ? PtSeccionEstado.EnRevision : PtSeccionEstado.Pendiente);
                db.PtDocumentoSecciones.Add(c);
            }
        }

        db.PtCompuertaEventos.Add(new PtCompuertaEvento { TenantId = n.TenantId, EncargoId = n.Id, Compuerta = PtCompuerta.ARR, Orden = 1, Accion = PtCompuertaAccion.Aprobada, Nota = $"Conserva la aprobaci\u00f3n de {src.Codigo}: son los mismos insumos", UserId = yo.UserId, UserNombre = yo.Nombre, Fecha = ahora });
        foreach (var x in PtObligaciones.Todas) { db.PtEncargoObligaciones.Add(new PtEncargoObligacion { TenantId = n.TenantId, EncargoId = n.Id, Obligacion = x }); }
        PtRecalculo.Aplicar(db, n, src.Cliente!.Nit, reglas, ahora);
        PtRecalculo.Anotar(db, n, yo, ahora, texto);
        PtRecalculo.Anotar(db, src, yo, ahora, $"{texto}. Se trabaja en {n.Codigo}; este encargo no cambia");
        AvisarA(n, [n.GerenteId, n.SocioId, n.DocumentadorId], $"{n.Codigo}: {(tipo == PtDerivado.Correccion ? "correcci\u00f3n abierta" : "requerimiento de la DIAN")}", $"{PtObligaciones.Nombre(o)}. Plazo: {plazo:dd/MM/yyyy}.");
        try
        {
            await db.SaveChangesAsync(ct);
            if (tx is not null) { await tx.CommitAsync(ct); }
        }
        catch (DbUpdateException) { db.SoltarRastreo(); return new(false, "No se pudo abrir: otra persona acaba de cambiar este encargo. Actualice e intente de nuevo"); }

        var programacion = n.Programaciones.First(p => p.Obligacion == o).Id;
        var r = await disparador.DispararAsync(programacion, yo, ct);
        return new(true, $"{n.Codigo} abierto, con plazo al {plazo:dd/MM/yyyy}. {(r.Ok ? $"Tarea {r.Tarea} creada" : $"Su tarea no sali\u00f3: {r.Mensaje}")}", n.Id, n.Codigo);
    }

    public async Task<PtResult> CancelarDerivadoAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        db.SoltarRastreo();
        if (yo.Rol is null || await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return PtResult.Mal("Encargo no encontrado."); }
        if (await NoSocioAsync(e, yo, "cancela una correcci\u00f3n o un requerimiento", ct) is string no) { return PtResult.Mal(no); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        if (e.Derivado is null) { return PtResult.Mal("Solo se cancela as\u00ed una correcci\u00f3n o un requerimiento"); }
        if (PtEncargoTextos.SoloLectura(e.Estado) || await db.PtPublicaciones.AnyAsync(p => p.EncargoId == id, ct)) { return PtResult.Mal("Ya tiene entregables publicados o est\u00e1 terminado: no se cancela"); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo"); }
        e.Estado = PtEncargoEstado.Cancelado;
        var tarea = await db.PtEncargoProgramaciones.AsNoTracking().Where(p => p.EncargoId == id && p.TaskItemId != null).Select(p => p.TaskItemId).FirstOrDefaultAsync(ct);
        PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), $"Encargo cancelado por el socio: {m}");
        if (await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == e.OrigenId, ct) is { } origen) { PtRecalculo.Anotar(db, origen, yo, reloj.Ahora(), $"{e.Codigo} cancelado: {m}"); }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { db.SoltarRastreo(); return PtResult.Mal(Recargar); }
        return tarea is Guid t && await disparador.CerrarTareaAsync(t, $"Encargo cancelado: {m}", yo, ct) is string falla ? PtResult.Bien($"Encargo cancelado. Su tarea sigue abierta: {falla}") : PtResult.Bien("Encargo cancelado");
    }

    // ============================================== Copia de filas ==============================================

    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Copiables = new();

    /// <summary>Fila nueva con los mismos datos simples; las relaciones las pone quien copia.</summary>
    private static T Copia<T>(T x) where T : BaseEntity, new()
    {
        var n = new T();
        foreach (var p in Copiables.GetOrAdd(typeof(T), t => t.GetProperties().Where(p => p is { CanRead: true, CanWrite: true } && (p.PropertyType.IsValueType || p.PropertyType == typeof(string))
            && p.Name is not (nameof(BaseEntity.Id) or nameof(BaseEntity.CreatedAt) or nameof(BaseEntity.CreatedBy) or nameof(BaseEntity.UpdatedAt) or nameof(BaseEntity.UpdatedBy) or "Version")).ToArray())) { p.SetValue(n, p.GetValue(x)); }
        return n;
    }

    /// <summary>Copia y anota que id reemplaza a cual.</summary>
    private static T Con<T>(T x, Dictionary<Guid, Guid> ids) where T : BaseEntity, new()
    {
        var n = Copia(x);
        ids[x.Id] = n.Id;
        return n;
    }
}
