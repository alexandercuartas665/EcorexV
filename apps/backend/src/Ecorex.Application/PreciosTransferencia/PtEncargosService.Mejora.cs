using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Traduccion del maestro, XML del pais por pais, mejora continua y enlace de aprobacion. Cada valor esta por validar con la firma.</summary>
public sealed record PtOpcionesOtras(int DiasTraduccion = 20, bool XmlCbc = false, int EncargosAlerta = PtEmisionReglas.Repeticiones, int HorasEnlace = 24)
{
    public static PtOpcionesOtras De(PtParametroAnio p) => new(p.DiasTraduccion ?? 20, p.XmlCbc == true, p.EncargosAlerta ?? PtEmisionReglas.Repeticiones, p.HorasEnlace ?? 24);
}

/// <param name="Seccion">Seccion de la biblioteca cuyo protocolo se propone cambiar.</param>
public sealed record PtMejoraDto(PtHallazgoTipo Tipo, IReadOnlyList<string> Encargos, bool Alerta, string Seccion, PtPropuestaMejora? Propuesta)
{
    /// <summary>Se propone con la alerta encendida y sin otra propuesta en curso.</summary>
    public bool SePropone => Alerta && Propuesta?.Estado is null or PtPropuestaEstado.Aceptada or PtPropuestaEstado.Devuelta;
}

/// <param name="Problema">Por que no se puede decidir aqui. Null: se puede.</param>
public sealed record PtAprobacionDto(string? Problema, Guid EncargoId, string Codigo, int AnioGravable, string Cliente, DateOnly? Vence, int Siguiente, bool Aprobada, IReadOnlyList<PtPuntoDto> Compuertas, IReadOnlyList<string> Faltas, int HallazgosA, string Documento, string Para, long Version);

public partial interface IPtEncargosService
{
    Task<PtResult> IdiomaMaestroAsync(Guid id, long version, bool ingles, CancellationToken ct = default);
    /// <summary>La DIAN pidio la traduccion oficial del informe maestro. Tambien con el encargo ya entregado.</summary>
    Task<PtResult> PedirTraduccionAsync(Guid id, long version, DateOnly? fecha, CancellationToken ct = default);
    /// <summary>XML ilustrativo del pais por pais: la estructura esta por verificar. Null si no se puede.</summary>
    Task<FileStorageStream?> CbcXmlAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PtMejoraDto>> MejoraAsync(CancellationToken ct = default);
    Task<PtResult> ProponerMejoraAsync(PtHallazgoTipo tipo, CancellationToken ct = default);
    Task<PtResult> AceptarMejoraAsync(Guid propuestaId, CancellationToken ct = default);
    /// <summary>Enlace personal para que el socio, o su suplente, decida la emision desde el celular.</summary>
    Task<PtResult> EnlazarAprobacionAsync(Guid id, CancellationToken ct = default);
    /// <summary>Lo que ve quien abre el enlace. Null si el enlace no existe para esa persona.</summary>
    Task<PtAprobacionDto?> AprobacionAsync(Guid enlaceId, CancellationToken ct = default);
    Task<PtResult> DecidirAprobacionAsync(Guid enlaceId, long version, bool aprobar, string? comentario, CancellationToken ct = default);
}

public sealed partial class PtEncargosService
{
    // ============================================== Idioma y traduccion del maestro ==============================================

    private static readonly PtRol[] Dirige = [PtRol.Gerente, PtRol.Socio];

    public Task<PtResult> IdiomaMaestroAsync(Guid id, long version, bool ingles, CancellationToken ct = default)
        => EditarAsync(id, version, Dirige, "El idioma del informe maestro lo decide el gerente o el socio", false, (e, r) =>
        {
            if ((e.MaestroIngles == true) == ingles) { return Cambio.Nada; }
            e.MaestroIngles = ingles ? true : null;
            return Cambio.Con(ingles ? $"Informe maestro en ingl\u00e9s: la DIAN puede pedir la traducci\u00f3n oficial ({r.Otras.DiasTraduccion} d\u00edas h\u00e1biles)" : "Informe maestro en espa\u00f1ol");
        }, ct);

    public async Task<PtResult> PedirTraduccionAsync(Guid id, long version, DateOnly? fecha, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, Dirige)) { return PtResult.Mal($"El requerimiento de traducci\u00f3n lo registra el gerente o el socio. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e0 || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e0.AnioGravable) is not { } reglas) { return PtResult.Mal("Encargo no encontrado."); }
        if (e0.MaestroIngles != true) { return PtResult.Mal("El informe maestro est\u00e1 en espa\u00f1ol: no lleva traducci\u00f3n"); }
        if (e0.Estado is PtEncargoEstado.Borrador or PtEncargoEstado.Suspendido or PtEncargoEstado.Cancelado) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e0.Estado).ToLower(Co)}"); }
        if (fecha is not DateOnly d) { return PtResult.Mal("Escriba la fecha en que la DIAN pidi\u00f3 la traducci\u00f3n"); }
        if (d > reloj.Hoy()) { return PtResult.Mal($"La fecha del requerimiento no puede ser posterior a hoy ({reloj.Hoy():dd/MM/yyyy}): se registra cuando la DIAN ya lo pidi\u00f3"); }
        if (d.Year <= e0.AnioGravable) { return PtResult.Mal($"El informe maestro del {e0.AnioGravable} se presenta despu\u00e9s de ese a\u00f1o: revise la fecha"); }
        var vence = PtCalendario.SumarHabiles(d, reglas.Otras.DiasTraduccion, await FestivosDesdeAsync(d, ct));
        return await MoverAsync(id, version, yo, e =>
        {
            (e.TraduccionPedida, e.TraduccionVence) = (d, vence);
            AvisarA(e, [e.GerenteId, e.DocumentadorId, e.SocioId], $"{e.Codigo}: traducci\u00f3n oficial del informe maestro", $"La DIAN la pidi\u00f3 el {d:dd/MM/yyyy}. Vence el {vence:dd/MM/yyyy}.");
            return Cambio.Con($"La DIAN pidi\u00f3 la traducci\u00f3n oficial del informe maestro el {d:dd/MM/yyyy}: vence el {vence:dd/MM/yyyy} ({reglas.Otras.DiasTraduccion} d\u00edas h\u00e1biles, DUR 1.2.2.2.2.1, par\u00e1grafo)");
        }, null, ct);
    }

    /// <summary>Los festivos del ano en que corre el plazo, que puede no ser el del encargo.</summary>
    private async Task<IReadOnlySet<DateOnly>> FestivosDesdeAsync(DateOnly d, CancellationToken ct)
        => (await ReglasAsync(ct)).SelectMany(r => r.Festivos).Where(f => f >= d).ToHashSet();

    // ============================================== XML del pais por pais ==============================================

    public async Task<FileStorageStream?> CbcXmlAsync(Guid id, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null) { return null; }
        db.SoltarRastreo();
        if (await db.PtEncargos.AsNoTracking().Include(x => x.Cliente).ThenInclude(c => c!.Tercero).FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return null; }
        if ((await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { Otras.XmlCbc: true }) { return null; }
        if (!await db.PtEncargoObligaciones.AnyAsync(o => o.EncargoId == id && o.Obligacion == PtObligacion.CBC && o.Presenta && (o.Exigida || o.Contratada), ct)) { return null; }
        var (js, es) = await CbcAsync(id, ct);
        if (js.Count == 0 || PtCbc.Faltas(e, true, js, es).Count > 0) { return null; } // el boton no se ofrece con datos por completar
        var bytes = PtCbc.Xml(e.Cliente!.Tercero!.Nombre, PtEncargoTextos.NitConDv(e.Cliente.Nit), e, js, es);
        db.PtEncargoBitacora.Add(new PtEncargoBitacora { TenantId = e.TenantId, EncargoId = id, Texto = $"XML del pa\u00eds por pa\u00eds generado (ilustrativo, estructura por verificar): {js.Count} jurisdicciones", UserId = yo.UserId, UserNombre = yo.Nombre, Rol = yo.Rol, Fecha = reloj.Ahora() });
        await db.SaveChangesAsync(ct);
        return new FileStorageStream(new MemoryStream(bytes), "application/xml", $"Pais por pais {e.Codigo} ILUSTRATIVO.xml", bytes.Length);
    }

    // ============================================== Mejora continua (RN-PT-94) ==============================================

    private static readonly IReadOnlyDictionary<PtHallazgoTipo, (string Seccion, string Texto)> Mejoras = new Dictionary<PtHallazgoTipo, (string, string)>
    {
        [PtHallazgoTipo.CotejoDeclaracion] = ("3.2", "Antes de aprobar, cotejar m\u00e9todo e indicador de cada operaci\u00f3n con la matriz de la declaraci\u00f3n, fila por fila."),
        [PtHallazgoTipo.Rango] = ("3.10", "Rotular Q1, mediana y Q3 en la tabla de rango."),
        [PtHallazgoTipo.Cifra] = ("2.2", "Toda cifra lleva su fuente RI-nn."),
        [PtHallazgoTipo.Residuo] = ("2.5", "Buscar c\u00f3digos de pregunta y nombres de otros clientes antes de aprobar."),
        [PtHallazgoTipo.Formato] = ("A", "Usar un separador de miles uniforme."),
        [PtHallazgoTipo.Insumo] = ("2.1", "Verificar que el insumo del cliente est\u00e9 aceptado antes de redactar."),
    };

    /// <summary>La biblioteca es de toda la firma: rige la opcion del ano gravable mas reciente con parametros aprobados.</summary>
    private async Task<int> AlertaAsync(CancellationToken ct) => (await ReglasAsync(ct)).Where(r => r.Aprobado).MaxBy(r => r.AnioGravable)?.Otras.EncargosAlerta ?? PtEmisionReglas.Repeticiones;

    public async Task<IReadOnlyList<PtMejoraDto>> MejoraAsync(CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null) { return []; }
        var alerta = await AlertaAsync(ct);
        var propuestas = (await db.PtPropuestasMejora.AsNoTracking().ToListAsync(ct)).GroupBy(p => p.Tipo).ToDictionary(g => g.Key, g => g.MaxBy(p => p.PropuestaEn)!);
        return (await db.PtHallazgos.AsNoTracking().Select(h => new { h.Tipo, h.Encargo!.Codigo }).Distinct().ToListAsync(ct)).GroupBy(h => h.Tipo).OrderByDescending(g => g.Count())
            .Select(g => new PtMejoraDto(g.Key, g.Select(h => h.Codigo).Order(StringComparer.Ordinal).ToList(), g.Count() >= alerta, Mejoras[g.Key].Seccion, propuestas.GetValueOrDefault(g.Key))).ToList();
    }

    public async Task<PtResult> ProponerMejoraAsync(PtHallazgoTipo tipo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if ((await MejoraAsync(ct)).FirstOrDefault(m => m.Tipo == tipo) is not { Alerta: true } x) { return PtResult.Mal("Ese hallazgo a\u00fan no se repite lo suficiente"); }
        if (!x.SePropone) { return PtResult.Mal("Ya hay una propuesta en curso para ese hallazgo"); }
        var texto = Mejoras[tipo].Texto;
        if ((await NodosAsync(await VigenteAsync(ct), ct)).FirstOrDefault(n => n.Codigo == x.Seccion) is not { } nodo) { return PtResult.Mal($"La biblioteca no tiene la secci\u00f3n {x.Seccion}: metodolog\u00eda debe cambiar a mano la que corresponda"); }
        if (nodo.Protocolo.Contains(texto, StringComparison.OrdinalIgnoreCase)) { return PtResult.Mal($"El protocolo de la secci\u00f3n {x.Seccion} ya lo dice: metodolog\u00eda debe escribir otro cambio"); }
        db.SoltarRastreo();
        db.PtPropuestasMejora.Add(new PtPropuestaMejora { TenantId = tenant.TenantId!.Value, Tipo = tipo, Seccion = x.Seccion, Texto = texto, Encargos = x.Encargos.Count, PropuestaPor = yo.Nombre, PropuestaEn = reloj.Ahora() });
        await AvisarMetodologiaAsync("Propuesta para la biblioteca", $"{yo.Nombre} propone cambiar el protocolo de la secci\u00f3n {x.Seccion}: \"{PtEmisionReglas.Tipo(tipo)}\" se repite en {x.Encargos.Count} encargos.", ct);
        await db.SaveChangesAsync(ct);
        return PtResult.Bien($"Propuesta enviada a metodolog\u00eda: cambiar el protocolo de la secci\u00f3n {x.Seccion}");
    }

    private async Task AvisarMetodologiaAsync(string titulo, string texto, CancellationToken ct)
    {
        if (await db.PtEncargos.AsNoTracking().OrderBy(e => e.Codigo).FirstOrDefaultAsync(ct) is not { } e) { return; }
        foreach (var m in (await parametros.MiembrosAsync(ct)).Where(m => m.Rol == PtRol.Metodologia))
        {
            var aviso = PtTareas.Aviso(e, m.TenantUserId, titulo, texto);
            aviso.LinkRoute = "pt-biblioteca";
            db.Notifications.Add(aviso);
        }
    }

    public async Task<PtResult> AceptarMejoraAsync(Guid propuestaId, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        if (await db.PtPropuestasMejora.FirstOrDefaultAsync(p => p.Id == propuestaId, ct) is not { Estado: PtPropuestaEstado.Propuesta } p) { return PtResult.Mal("Esa propuesta ya se atendi\u00f3"); }
        if ((await NodosAsync(await VigenteAsync(ct), ct)).FirstOrDefault(n => n.Codigo == p.Seccion) is not { } nodo) { return PtResult.Mal(SinSeccion); }
        // Se suma al protocolo: lo que ya decia sigue rigiendo.
        return await PrepararAsync(nodo with { Protocolo = $"{nodo.Protocolo.TrimEnd()} {p.Texto}" }, false, v =>
        {
            v.Cambio = $"Protocolo de la secci\u00f3n {p.Seccion} ajustado: \"{PtEmisionReglas.Tipo(p.Tipo)}\" se repite en {p.Encargos} encargos";
            (p.Estado, p.VersionBiblioteca) = (PtPropuestaEstado.EnAprobacion, v.Numero);
        }, ct);
    }

    // ============================================== Aprobar desde el celular ==============================================

    /// <summary>A quien le toca hoy: el suplente vigente o, si no hay, el socio del encargo.</summary>
    private async Task<Guid?> DecideHoyAsync(PtEncargo e, CancellationToken ct)
    {
        if (e.SocioId is not Guid socio) { return null; }
        var hoy = reloj.Hoy();
        return (await db.PtSuplencias.AsNoTracking().Where(s => s.DeId == socio).ToListAsync(ct)).FirstOrDefault(s => PtSuplencias.Estado(s, hoy) == PtSuplenciaEstado.Vigente)?.SuplenteId ?? socio;
    }

    public async Task<PtResult> EnlazarAprobacionAsync(Guid id, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, Dirige)) { return PtResult.Mal($"La aprobaci\u00f3n al celular la pide el gerente o el socio. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        db.SoltarRastreo();
        if (await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return PtResult.Mal("Encargo no encontrado."); }
        if (e.EmisionHuellaJson is not null) { return PtResult.Mal("La emisi\u00f3n ya est\u00e1 aprobada"); }
        if (e.Estado is not (PtEncargoEstado.EnElaboracion or PtEncargoEstado.EnRevisionCalidad)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: no hay una emisi\u00f3n por aprobar"); }
        if (await DecideHoyAsync(e, ct) is not Guid para) { return PtResult.Mal("Asigne primero el socio del encargo"); }
        var nombre = (await parametros.MiembrosAsync(ct)).FirstOrDefault(m => m.TenantUserId == para)?.Nombre ?? "el socio";
        var ahora = reloj.Ahora();
        foreach (var viejo in await db.PtEnlacesAprobacion.Where(x => x.EncargoId == id && x.CerradoEn == null).ToListAsync(ct)) { (viejo.CerradoEn, viejo.Resultado) = (ahora, "Reemplazado"); }
        var enlace = new PtEnlaceAprobacion { Id = Guid.NewGuid(), TenantId = e.TenantId, EncargoId = id, ParaTenantUserId = para, Para = nombre, CreadoPor = yo.Nombre, CreadoEn = ahora, VenceEn = ahora.AddHours(reglas.Otras.HorasEnlace) };
        db.PtEnlacesAprobacion.Add(enlace);
        var aviso = PtTareas.Aviso(e, para, $"{e.Codigo}: aprobaci\u00f3n de la emisi\u00f3n", $"{yo.Nombre} le pide decidir la emisi\u00f3n (C-EMI). El enlace es personal y vence el {PtZona.LocalConHora(enlace.VenceEn):dd/MM/yyyy HH:mm}.");
        aviso.LinkRoute = $"pt-aprobar/{enlace.Id}";
        db.Notifications.Add(aviso);
        PtRecalculo.Anotar(db, e, yo, ahora, $"Enlace de aprobaci\u00f3n enviado a {nombre} por {yo.Nombre}: personal, vence el {PtZona.LocalConHora(enlace.VenceEn):dd/MM/yyyy HH:mm}");
        await db.SaveChangesAsync(ct);
        return PtResult.Bien($"Enlace enviado a {nombre}: lo abre desde sus avisos, en el celular o en el computador. Vence en {reglas.Otras.HorasEnlace} hora(s)");
    }

    /// <summary>El enlace, si es de quien lo abre y sigue sirviendo. Lo que se niega queda en la bitacora.</summary>
    private async Task<(PtEnlaceAprobacion? Enlace, string? Problema)> AbrirEnlaceAsync(Guid enlaceId, PtYoDto yo, CancellationToken ct)
    {
        db.SoltarRastreo();
        if (yo.Rol is null || await db.PtEnlacesAprobacion.Include(x => x.Encargo).FirstOrDefaultAsync(x => x.Id == enlaceId, ct) is not { } x) { return (null, null); }
        if (await MiIdAsync(yo, ct) != x.ParaTenantUserId)
        {
            PtRecalculo.Anotar(db, x.Encargo!, yo, reloj.Ahora(), $"Acceso denegado al enlace de aprobaci\u00f3n para {yo.Nombre}: es personal de {x.Para}");
            await db.SaveChangesAsync(ct);
            return (x, $"Este enlace de aprobaci\u00f3n es personal de {x.Para}. El intento qued\u00f3 en la bit\u00e1cora del encargo.");
        }
        if (x.CerradoEn is not null) { return (x, "Este enlace ya se us\u00f3 o lo reemplaz\u00f3 otro. Pida uno nuevo al gerente del encargo."); }
        if (reloj.Ahora() > x.VenceEn)
        {
            (x.CerradoEn, x.Resultado) = (reloj.Ahora(), "Vencido");
            PtRecalculo.Anotar(db, x.Encargo!, yo, reloj.Ahora(), $"Enlace de aprobaci\u00f3n vencido: {yo.Nombre} lo abri\u00f3 despu\u00e9s del plazo");
            await db.SaveChangesAsync(ct);
            return (x, $"Este enlace venci\u00f3 el {PtZona.LocalConHora(x.VenceEn):dd/MM/yyyy HH:mm}. Pida uno nuevo al gerente del encargo.");
        }
        return (x, null);
    }

    public async Task<PtAprobacionDto?> AprobacionAsync(Guid enlaceId, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        var (x, problema) = await AbrirEnlaceAsync(enlaceId, yo, ct);
        if (x is null) { return null; }
        if (problema is not null) { return new(problema, x.EncargoId, x.Encargo!.Codigo, x.Encargo.AnioGravable, "", null, 0, false, [], [], 0, "", x.Para, 0); } // a quien no es no se le cuenta nada mas
        if (await EmiAsync(x.EncargoId, ct) is not { } m || await PulsoAsync(x.EncargoId, ct) is not { } p) { return null; }
        var e = m.E;
        var cliente = await db.PtClientes.AsNoTracking().Where(c => c.Id == e.ClienteId).Select(c => c.Tercero!.Nombre).FirstAsync(ct);
        return new(await NoFirmaAsync(e, m.Secciones, yo, ct), e.Id, e.Codigo, e.AnioGravable, cliente, p.Vence, m.Siguiente, e.EmisionHuellaJson is not null, p.Puntos, FaltasEmision(m),
            m.Hallazgos.Count(h => h.Severidad == PtSeveridad.A && !PtEmisionReglas.Resuelto(h.Estado)), m.D.Aplica ? $"Informe local, versi\u00f3n {m.Siguiente}" : "Sin informe local", x.Para, e.Version);
    }

    public async Task<PtResult> DecidirAprobacionAsync(Guid enlaceId, long version, bool aprobar, string? comentario, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        var (x, problema) = await AbrirEnlaceAsync(enlaceId, yo, ct);
        if (x is null) { return PtResult.Mal("Ese enlace no existe"); }
        if (problema is not null) { return PtResult.Mal(problema); }
        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var r = aprobar ? await AprobarEmisionAsync(x.EncargoId, version, ct) : await DevolverEmisionAsync(x.EncargoId, version, comentario, ct);
        if (!r.Ok) { return r; } // sin confirmar la transaccion, el enlace sigue abierto
        db.SoltarRastreo();
        var enlace = await db.PtEnlacesAprobacion.Include(z => z.Encargo).FirstAsync(z => z.Id == enlaceId, ct);
        (enlace.CerradoEn, enlace.Resultado) = (reloj.Ahora(), aprobar ? "Aprobada" : "Devuelta");
        PtRecalculo.Anotar(db, enlace.Encargo!, yo, reloj.Ahora(), $"{yo.Nombre} {(aprobar ? "aprob\u00f3" : "devolvi\u00f3")} la emisi\u00f3n con su enlace personal, con confirmaci\u00f3n en pantalla");
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return PtResult.Bien(aprobar ? $"Emisi\u00f3n aprobada el {PtZona.LocalConHora(reloj.Ahora()):dd/MM/yyyy} a las {PtZona.LocalConHora(reloj.Ahora()):HH:mm}, hora de Colombia. El gerente ya puede publicar" : "Devuelta al gerente con su comentario. El enlace ya no sirve");
    }
}
