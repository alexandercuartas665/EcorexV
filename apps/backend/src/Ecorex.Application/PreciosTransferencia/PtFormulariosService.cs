using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Lectura, permisos y guardado. Lo del cliente esta en el archivo .Cliente y la revision en el .Firma.</summary>
public sealed partial class PtFormulariosService(IApplicationDbContext db, ITenantContext tenant, IPtParametrosService parametros, IPtFlujos flujos,
    IFileStorageService archivos, IPtReloj reloj, PtArchivosOpciones opciones, PtIntentos intentos) : IPtFormulariosService
{
    public const string Modulo = "precios-transferencia";
    private const string Recargar = "Otra persona cambi\u00f3 este formulario. Se recarg\u00f3 la pantalla: revise y repita el cambio.";
    private static readonly PtRol[] Revisan = [PtRol.Documentador, PtRol.Gerente, PtRol.Socio];
    private static readonly PtRol[] Gestion = [PtRol.Gerente, PtRol.Socio];

    // ============================================== Quien ==============================================

    private sealed record Quien(PtYoDto Yo, Guid? TenantUserId, PtAcceso? Acceso)
    {
        public bool EsCliente => Acceso is not null;
        public bool Es(params PtRol[] roles) => !EsCliente && Yo.Rol is PtRol r && roles.Contains(r);
        public bool Diligencia(Guid encargo, PtForm k) => Acceso is not null && Asignado(Acceso, encargo, k);
        /// <summary>El administrador y el lector entran a todos los encargos de su empresa; los demas, a los que les asignaron.</summary>
        public bool Entra(Guid encargo) => Acceso?.Rol is not (PtAccesoRol.Colaborador or PtAccesoRol.Externo) || Acceso.Formularios.Any(f => f.EncargoId == encargo);
        /// <summary>Sabe que existe. Un externo solo ve lo suyo; un colaborador ve los demas, cerrados.</summary>
        public bool Ve(Guid encargo, PtForm k) => Entra(encargo) && (Acceso?.Rol != PtAccesoRol.Externo || Diligencia(encargo, k));
        /// <summary>Puede leer sus respuestas y sus archivos.</summary>
        public bool Abre(Guid encargo, PtForm k) => Acceso?.Rol is not (PtAccesoRol.Colaborador or PtAccesoRol.Externo) || Diligencia(encargo, k);
        public string RolTexto => Acceso is null ? PtParametrosService.RolTexto(Yo.Rol) : PtFormTextos.Acceso(Acceso.Rol);
    }

    /// <summary>El administrador diligencia todo; el colaborador y el externo, lo que les asignaron; el lector, nada.</summary>
    internal static bool Asignado(PtAcceso a, Guid encargo, PtForm k) => a.Rol switch
    {
        PtAccesoRol.Administrador => true,
        PtAccesoRol.Colaborador or PtAccesoRol.Externo => a.Formularios.Any(f => f.EncargoId == encargo && f.Formulario == k),
        _ => false,
    };

    private IQueryable<PtAcceso> Vigentes()
    {
        var hoy = reloj.Hoy();
        return db.PtAccesos.AsNoTracking().Include(a => a.Formularios).Where(a => a.Activo && (a.VenceEl == null || a.VenceEl >= hoy));
    }

    /// <summary>Null si la persona no puede ver los encargos de ese cliente: es de otra empresa, o su acceso vencio o fue retirado.</summary>
    private async Task<Quien?> QuienAsync(Guid clienteId, CancellationToken ct)
    {
        if (tenant.TenantId is null || tenant.UserId is not Guid userId) { return null; }
        var yo = await parametros.YoAsync(ct);
        var tu = await db.TenantUsers.AsNoTracking().Where(u => u.PlatformUserId == userId && u.Status == PlatformUserStatus.Active).Select(u => new { u.Id, u.ExternalPortal }).FirstOrDefaultAsync(ct);
        if (tu is null) { return null; }
        // Un usuario externo nunca es de la firma: sin un acceso vigente a este cliente no ve nada.
        if (tu.ExternalPortal is null && (yo.Rol is not null || !await db.PtAccesos.AnyAsync(a => a.TenantUserId == tu.Id, ct))) { return new Quien(yo, tu.Id, null); }
        return await Vigentes().FirstOrDefaultAsync(a => a.TenantUserId == tu.Id && a.ClienteId == clienteId, ct) is { } acceso ? new Quien(yo, tu.Id, acceso) : null;
    }

    // ============================================== Sesion de cambio ==============================================

    private sealed record Sesion(PtEncargo E, PtInsumos Ins, PtFormVivo F, Quien Q)
    {
        public PtFormulario Fila => F.Fila!;
        public string K => F.Clave.ToString();
    }

    /// <summary>Carga lo que se va a cambiar. La version es la del formulario; 0 si nadie lo ha tocado.</summary>
    private async Task<(Sesion? S, string? Error)> SesionAsync(Guid encargoId, PtForm k, long version, CancellationToken ct)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || !Enum.IsDefined(k) || await QuienAsync(e.ClienteId, ct) is not { } q || !q.Ve(e.Id, k)) { return (null, "Encargo no encontrado."); }
        if (NoEditable(e) is string cerrado) { return (null, cerrado); }
        var ins = (await PtInsumos.CargarAsync(db, encargoId, true, ct))!;
        var f = ins.De(k);
        return (f.Fila?.Version ?? 0) == version ? (new Sesion(e, ins, f, q), null) : (null, Recargar);
    }

    private static string? NoEditable(PtEncargo e) => e.Estado == PtEncargoEstado.Borrador ? "El encargo a\u00fan no est\u00e1 activo"
        : PtEncargoTextos.SoloLectura(e.Estado) ? $"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLowerInvariant()}: queda en solo consulta" : null;

    /// <summary>Fila del formulario lista para cambiar: la crea la primera vez y sube su version.</summary>
    private PtFormulario Tocar(Sesion s)
    {
        if (s.F.Fila is null)
        {
            s.F.Fila = new PtFormulario { TenantId = s.E.TenantId, EncargoId = s.E.Id, Clave = s.F.Clave };
            db.PtFormularios.Add(s.F.Fila);
        }
        s.Fila.Version++;
        return s.Fila;
    }

    private void Anotar(Sesion s, string texto) => PtRecalculo.Anotar(db, s.E, s.Q.Yo, reloj.Ahora(), texto);

    private async Task<string?> GuardarCambiosAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return null; }
        catch (DbUpdateException) // incluye la concurrencia y el indice unico de la primera escritura
        {
            db.SoltarRastreo();
            return Recargar;
        }
    }

    private async Task<PtResult> CerrarAsync(string ok, CancellationToken ct) => await GuardarCambiosAsync(ct) is string error ? PtResult.Mal(error) : PtResult.Bien(ok);

    /// <summary>Guarda y mueve los flujos juntos.</summary>
    private async Task<PtResult> CerrarConFlujosAsync(PtEncargo e, Quien q, string ok, string? devolverArr, CancellationToken ct)
    {
        try { return await flujos.GuardarYMoverAsync(e.Id, q.TenantUserId, devolverArr, ct) is string error ? PtResult.Mal(error) : PtResult.Bien(ok); }
        catch (DbUpdateException)
        {
            db.SoltarRastreo();
            return PtResult.Mal(Recargar);
        }
    }

    /// <summary>Deja el intento en la bitacora y devuelve el mensaje. Lo que se llevaba cambiado no se guarda.</summary>
    private async Task<string> BloqueoAsync(Sesion s, string intento, string mensaje, CancellationToken ct)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.FirstAsync(x => x.Id == s.E.Id, ct);
        PtRecalculo.Anotar(db, e, s.Q.Yo, reloj.Ahora(), $"Intento bloqueado: {s.Q.Yo.Nombre} quiso {intento}");
        await GuardarCambiosAsync(ct);
        return mensaje;
    }

    private static string? Clip(string? s, int max) => s?.Trim() is { Length: > 0 } t ? (t.Length <= max ? t : t[..max]) : null;
    private static string Lbl(PtFormVivo f, string campo) => f.Def.Campo(campo)?.Nombre ?? campo;
    private static string EstadoTxt(PtFormVivo f) => PtFormTextos.Estado(f.Estado).ToLowerInvariant();
    private static JsonObject BrechasJson(PtFormVivo f) => new(f.Brechas.Select(b => KeyValuePair.Create(b.Campo, (JsonNode?)JsonValue.Create(b.Motivo))));

    private async Task<PtFormularioVersion?> UltimaVersionAsync(PtFormVivo f, CancellationToken ct) => f.Fila is null ? null
        : await db.PtFormularioVersiones.AsNoTracking().Where(v => v.FormularioId == f.Fila.Id).OrderByDescending(v => v.Numero).FirstOrDefaultAsync(ct);

    private async Task<List<PtFormularioObservacion>> ObservacionesAsync(PtFormVivo f, CancellationToken ct) => f.Fila is null ? []
        : await db.PtFormularioObservaciones.Where(o => o.FormularioId == f.Fila.Id).OrderBy(o => o.Fecha).ThenBy(o => o.Id).ToListAsync(ct);

    // ============================================== Lectura ==============================================

    private async Task<PtFormContexto> ConReglasAsync(PtFormContexto x, int ag, CancellationToken ct)
    {
        var r = await db.PtParametrosAnio.AsNoTracking().Where(p => p.AnioGravable == ag).Select(p => new { p.Uvt, p.TopeCbc, p.UvtAnterior }).FirstOrDefaultAsync(ct);
        if (r is null) { return x; }
        // En los formularios la UVT solo mide los ingresos consolidados del F6.
        var previa = !x.Control.Criterio.CbcUvtAnterior ? null
            : await db.PtParametrosAnio.AsNoTracking().Where(p => p.AnioGravable == ag - 1).Select(p => (decimal?)p.Uvt).FirstOrDefaultAsync(ct) ?? r.UvtAnterior;
        return x with { Uvt = previa ?? r.Uvt, TopeCbc = r.TopeCbc, AnioUvt = previa is null ? null : ag - 1 };
    }

    private PtFormItemDto Item(PtEncargo e, PtFormVivo f, Quien q, PtReglas? r)
    {
        var limite = PtSemaforo.Limite(e.Estado, e.LimiteInsumos, f.Estado, f.Fila?.CorreccionDesde, r);
        var avance = f.Estado switch { PtFormEstado.Aceptado => 100, PtFormEstado.NoAplica or PtFormEstado.Pendiente => 0, _ => f.AvanceBorrador ?? PtFormReglas.Avance(f.Def, f.Datos(), f.EstadoBrechas, f.Control) };
        return new PtFormItemDto(f.Clave, f.Def.Codigo, f.Def.Titulo, q.EsCliente ? PtTextoCliente.SinCodigos(f.Def.Descripcion) : f.Def.Descripcion, f.Def.Propuesta, f.Estado, f.MotivoNoAplica, avance, f.Brechas.Count(),
            f.Estado == PtFormEstado.Aceptado && f.Errores().Count > 0, f.Estado is PtFormEstado.Enviado or PtFormEstado.Aceptado or PtFormEstado.NoAplica || !q.Abre(e.Id, f.Clave) ? null : f.Fila?.UltimaDevolucion, limite,
            limite is DateOnly v ? Math.Max(0, reloj.Hoy().DayNumber - v.DayNumber) : 0, !q.EsCliente || q.Diligencia(e.Id, f.Clave), f.Fila?.Version ?? 0)
        {
            Abre = q.Abre(e.Id, f.Clave),
            // Las fechas de lo que no puede abrir no le dicen nada a un colaborador.
            GuardadoEn = q.Abre(e.Id, f.Clave) ? f.Fila?.GuardadoEn : null,
            NumeroConocida = q.EsCliente || !EnManosDelCliente(f.Estado) ? null : f.Conocida?.Numero ?? 0,
            Pedido = q.Abre(e.Id, f.Clave) ? Pedido(f) : null,
            PuedePedir = q.Acceso?.Rol == PtAccesoRol.Administrador && f.Estado == PtFormEstado.Aceptado && NoEditable(e) is null && Pedido(f) is not { Respuesta: null },
        };
    }

    private static PtQuienDto QuienDto(Quien q, PtEncargo e) => new(q.Yo.Nombre, q.EsCliente ? null : q.Yo.Rol, q.Acceso?.Rol, q.Es(PtRol.Socio) && e.SocioId is not null && e.SocioId == q.TenantUserId);
    private static PtBrechaDto BrechaDto(PtFormVivo f, PtBrecha b) => new(f.Clave, b.Campo, Lbl(f, b.Campo), b.Estado, b.Motivo, b.Por, b.DecididaPor, b.MotivoDecision);
    private static PtObservacionDto ObsDto(PtFormularioObservacion o) => new(o.Id, o.Campo, o.Estado, o.Texto, o.Por, o.Fecha, o.Respuesta, o.RespondidaPor, o.SinCambio);
    private static PtArchivoDto ArchivoDto(PtArchivo a, bool cliente) => new(a.Id, $"RI-{a.Numero:00}", a.VersionArchivo, a.Nombre, a.Bytes, a.Sha256, a.PorNombre, a.Fecha)
    {
        Alertas = (cliente ? a.AvisoCliente : a.Alertas)?.Split('\n') ?? [],
    };

    public async Task<PtInsumosDto?> InsumosAsync(Guid encargoId, CancellationToken ct = default)
    {
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || !q.Entra(e.Id) || (q.EsCliente && e.Estado == PtEncargoEstado.Borrador)) { return null; }
        return await InsumosAsync(e, q, (await PtReglas.TodasAsync(db, ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable), ct);
    }

    private async Task<PtInsumosDto> InsumosAsync(PtEncargo e, Quien q, PtReglas? r, CancellationToken ct)
    {
        var ins = (await PtInsumos.CargarAsync(db, e.Id, false, ct))!;
        if (!q.EsCliente) { await OcultarBorradoresAsync(ins, ct); }
        var quien = QuienDto(q, e);
        var decide = quien.EsSocioDelEncargo && NoEditable(e) is null;
        // El cliente no ve las decisiones internas de la compuerta.
        var arr = q.EsCliente ? new PtArrDto(ins.ArrAprobada, false, null, false, false, [], [], [], 0)
            : new PtArrDto(ins.ArrAprobada, ins.Reaprobar, NoEditable(e) is null ? ins.MotivoArr() : null, decide && !ins.ArrAprobada,
                decide && ins.ArrAprobada && e.Estado < PtEncargoEstado.EmisionAprobada, ins.Admitidas.Select(x => BrechaDto(x.Form, x.Brecha)).ToList(),
                ins.Formularios.Where(f => !f.Aplica).Select(f => $"{f.Clave} ({f.MotivoNoAplica ?? "sin motivo"})").ToList(),
                ins.Arr.Select(v => new PtDecisionDto(v.Accion, v.UserNombre, v.Fecha, v.Nota)).ToList(), await FlujosEnMarchaAsync(e.Id, ct))
            { Falta = ins.FaltaArr() };
        return new PtInsumosDto(e.Id, e.Codigo, ins.Contexto.Cliente, e.AnioGravable, e.Version, e.Estado, quien, e.LimiteInsumos,
            ins.Formularios.Where(f => q.Ve(e.Id, f.Clave)).Select(f => Item(e, f, q, r) with { Fijo = q.EsCliente ? null : ins.PorQueFijo(f.Clave) }).ToList(), arr)
        { Expediente = await ExpedienteAsync(e, ins, q, ct) };
    }

    /// <summary>Tareas de DI e IL que se devuelven si se revierte C-ARR.</summary>
    private Task<int> FlujosEnMarchaAsync(Guid encargoId, CancellationToken ct)
        => (from p in db.PtEncargoProgramaciones
            where p.EncargoId == encargoId && (p.Obligacion == PtObligacion.DI || p.Obligacion == PtObligacion.IL)
            join i in db.WorkflowInstances on p.TaskItemId equals i.TaskItemId
            where i.Status == WorkflowInstanceStatus.Running
            select i.Id).CountAsync(ct);

    public async Task<IReadOnlyList<PtInsumosDto>> MisEncargosAsync(CancellationToken ct = default)
    {
        if (tenant.UserId is not Guid userId) { return []; }
        var clientes = await Vigentes().Where(a => a.TenantUser!.PlatformUserId == userId).Select(a => a.ClienteId).ToListAsync(ct);
        if (clientes.Count == 0) { return []; }
        var reglas = await PtReglas.TodasAsync(db, ct);
        var r = new List<PtInsumosDto>();
        foreach (var e in await db.PtEncargos.AsNoTracking().Where(e => clientes.Contains(e.ClienteId) && e.Estado != PtEncargoEstado.Borrador)
            .OrderByDescending(e => e.AnioGravable).ThenBy(e => e.Codigo).ToListAsync(ct))
        {
            if (await QuienAsync(e.ClienteId, ct) is not { EsCliente: true } q || !q.Entra(e.Id)) { continue; }
            var i = await InsumosAsync(e, q, reglas.FirstOrDefault(x => x.AnioGravable == e.AnioGravable), ct);
            if (i.Formularios.Count > 0) { r.Add(i); }
        }
        return r;
    }

    public async Task<PtFormularioDto?> AbrirAsync(Guid encargoId, PtForm k, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || !Enum.IsDefined(k) || await QuienAsync(e.ClienteId, ct) is not { } q || !q.Abre(e.Id, k) || (q.EsCliente && e.Estado == PtEncargoEstado.Borrador)) { return null; }
        var ins = (await PtInsumos.CargarAsync(db, encargoId, false, ct))!;
        if (!q.EsCliente) { await OcultarBorradoresAsync(ins, ct); }
        var f = ins.De(k);
        var def = await ConEtiquetasAsync(f.Def, ct);
        var x = await ConReglasAsync(ins.Contexto, e.AnioGravable, ct);
        var datos = f.Datos();
        IReadOnlyDictionary<string, string> errores = f.Errores();
        var fila = f.Fila;
        var obs = (await ObservacionesAsync(f, ct)).GroupBy(o => o.Campo).ToDictionary(g => g.Key, g => q.EsCliente ? ObsDto(g.Last()) : ParaLaFirma(f, ObsDto(g.Last()), g.Last().RespondidaEn));
        List<string> Nombres(string csv) => csv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(c => def.Campo(c)?.Nombre ?? c).ToList();

        var porId = Adjuntos(f.Def, datos).ToDictionary(a => a.Id, a => a.Campo);
        var ids = porId.Keys.ToList();
        var adjuntos = (await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == e.Id && ids.Contains(a.Id)).ToListAsync(ct)).ToDictionary(a => porId[a.Id], a => ArchivoDto(a, q.EsCliente));

        IReadOnlySet<string> editables = PuedeEscribir(e, f, q) ? await EditablesAsync(f, datos, errores, ct) : new HashSet<string>();
        var difs = new Dictionary<string, string>();
        if (!q.EsCliente && f.Aplica && (!EnManosDelCliente(f.Estado) || f.Conocida is not null))
        {
            foreach (var c in f.Def.Campos.Where(c => !PtFormReglas.Vacio(datos, c)))
            {
                var dice = PtFormReglas.Texto(datos, c.Clave);
                if (x.Estimado(k, c.Clave) is string est && !Igual(c, est, dice))
                {
                    // Con la matriz del cliente ya en el encargo, estos conteos salen de ella y no de un estimado.
                    var mat = k == PtForm.F1 && c.Clave is "nVinc" or "nOps" ? ins.De(PtForm.MAT).Estado : PtFormEstado.Pendiente;
                    difs[c.Clave] = mat is PtFormEstado.Aceptado or PtFormEstado.Enviado
                        ? $"La matriz {(mat == PtFormEstado.Aceptado ? "aceptada" : "que envi\u00f3 el cliente")} trae {Ver(c, est)}; el F1 reporta {Ver(c, dice)}"
                        : $"La firma hab\u00eda estimado {Ver(c, est)}; el cliente reporta {Ver(c, dice)}";
                }
            }
        }
        var reglas = (await PtReglas.TodasAsync(db, ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable);
        var versiones = q.EsCliente || fila is null ? [] : await db.PtFormularioVersiones.AsNoTracking().Where(v => v.FormularioId == fila.Id).OrderByDescending(v => v.Numero)
            .Select(v => new PtFormVersionDto(v.Id, v.Numero, v.Motivo, v.UserNombre, v.Fecha, v.Nota)).ToListAsync(ct);
        IReadOnlyDictionary<string, string> avisos = PtFormReglas.Avisos(f.Def, datos, f.Control);
        IReadOnlyDictionary<string, string> calculos = f.Def.Campos.Where(c => c.Tipo == PtCampoTipo.Calculo).ToDictionary(c => c.Clave, c => PtFormReglas.Calcular(k, c.Clave, datos, x));
        if (q.EsCliente) { (def, errores, avisos, calculos) = (PtTextoCliente.SinCodigos(def), PtTextoCliente.SinCodigos(errores), PtTextoCliente.SinCodigos(avisos), PtTextoCliente.SinCodigos(calculos)); }
        var tipos = PtTiposArchivo.Lista(await db.PtParametrosAnio.AsNoTracking().Where(p => p.AnioGravable == e.AnioGravable).Select(p => p.TiposArchivo).FirstOrDefaultAsync(ct));
        return new PtFormularioDto(e.Id, e.Codigo, Item(e, f, q, reglas), def, QuienDto(q, e), datos, editables, errores, avisos,
            f.Brechas.ToDictionary(b => b.Campo, b => BrechaDto(f, b)), obs, adjuntos,
            calculos, difs,
            editables.Count > 0 && fila?.CamposAbiertos is { Length: > 0 } ab ? Nombres(ab) : null,
            !q.EsCliente && fila is { Estado: PtFormEstado.Enviado, CamposCambiados: string cc } ? Nombres(cc) : null,
            versiones, fila?.GuardadoEn, fila?.EnviadoPor, fila?.EnviadoEn, opciones.MaxMb)
        { Control = f.Control, Tipos = tipos, Aparte = !q.EsCliente && k == PtForm.MAT && f.Estado == PtFormEstado.Enviado ? PtMatrizReglas.Aparte(def, datos) : [] };
    }

    private static bool Igual(PtCampo c, string a, string b) => c.Tipo == PtCampoTipo.Pesos && PtEncargosService.TryPesos(a, out var x) && PtEncargosService.TryPesos(b, out var y) ? x == y : a == b;
    private static string Ver(PtCampo c, string v) => c.Tipo == PtCampoTipo.Pesos && PtEncargosService.TryPesos(v, out var n) ? PtEncargosService.Pesos(n) : v;

    public async Task<FileStorageStream?> ArchivoAsync(Guid archivoId, string? ip = null, CancellationToken ct = default)
    {
        var a = await db.PtArchivos.AsNoTracking().Where(x => x.Id == archivoId)
            .Select(x => new { A = x, x.EncargoId, x.Formulario, x.StoredFileId, x.Nombre, x.Numero, x.TenantId, x.Encargo!.ClienteId, x.Encargo.Estado }).FirstOrDefaultAsync(ct);
        if (a is null) { return null; }
        var q = await QuienAsync(a.ClienteId, ct);
        // El cliente baja lo de los formularios que puede ver; de la firma, solo quien tiene un rol en el modulo y solo lo que el cliente envio.
        var puede = q is not null && (q.EsCliente ? a.Estado != PtEncargoEstado.Borrador && (PtEmisionReglas.EsAcuse(a.A) || PtEmisionReglas.EsSuelto(a.A) || PtEmisionReglas.EsRespuesta(a.A) ? VeEntregables(q, a.EncargoId) : a.Formulario is PtForm k && q.Abre(a.EncargoId, k))
            : q.Yo.Rol is not null && LoVeLaFirma(a.A, await ArchivosEnviadosAsync(a.EncargoId, ct)));
        if (!puede)
        {
            // El intento queda en el encargo dueno del archivo. Va por la cola para no mezclarlo con una lectura ni repetirlo si insisten.
            var userId = tenant.UserId;
            var tu = await db.TenantUsers.AsNoTracking().Where(u => u.PlatformUserId == userId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct);
            var porque = q is null ? "no tiene acceso vigente a este cliente" : q.EsCliente ? "no es de un formulario que le hayan asignado" : q.Yo.Rol is null ? "no tiene un rol del m\u00f3dulo" : "el cliente a\u00fan no lo ha enviado";
            intentos.Publicar(new PtIntento(a.TenantId, a.EncargoId, tu, $"Intento bloqueado de abrir el archivo RI-{a.Numero:00}: {porque}{(ip is null ? "" : $". IP {ip}")}"));
            return null;
        }
        return await archivos.OpenReadAsync(a.StoredFileId, ct) is { } f ? f with { FileName = a.Nombre } : null;
    }

    public async Task<JsonObject?> VersionAsync(Guid versionId, CancellationToken ct = default)
    {
        var v = await db.PtFormularioVersiones.AsNoTracking().Where(x => x.Id == versionId).Select(x => new { x.DatosJson, x.Formulario!.Encargo!.ClienteId }).FirstOrDefaultAsync(ct);
        return v is null || await QuienAsync(v.ClienteId, ct) is not { EsCliente: false } ? null : PtFormReglas.Leer(v.DatosJson);
    }

    /// <summary>El nombre y la ayuda de cada campo se leen del constructor de formularios, si alli estan.</summary>
    private async Task<PtFormDef> ConEtiquetasAsync(PtFormDef def, CancellationToken ct)
    {
        var codigo = def.Codigo;
        var qs = await db.FormQuestions.AsNoTracking().Where(q => q.Definition!.Code == codigo && !q.Definition.IsArchived).Select(q => new { q.FieldCode, q.Label, q.HelpText }).ToListAsync(ct);
        if (qs.Count == 0) { return def; }
        var por = qs.GroupBy(q => q.FieldCode).ToDictionary(g => g.Key, g => g.First());
        return def with { Campos = def.Campos.Select(c => por.TryGetValue(c.Clave, out var q) && !string.IsNullOrWhiteSpace(q.Label) ? c with { Nombre = q.Label, Ayuda = q.HelpText } : c).ToList() };
    }
}
