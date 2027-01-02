using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Parametros del regimen de Precios de Transferencia por ano gravable (ADR-0264): propuesta de metodologia,
/// aprobacion del socio con segregacion, bitacora y reapertura con impacto. Reglas RN-PT-01, 02, 24 y 111.
/// Tenant-scoped por el filtro global; cada operacion guarda en un solo SaveChanges (todo o nada).
/// </summary>
public interface IPtParametrosService
{
    Task<PtYoDto> YoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PtMiembroDto>> MiembrosAsync(CancellationToken ct = default);
    /// <summary>Asigna (o quita, con null) el rol de PT de una persona. Solo administradores de la empresa.</summary>
    Task<PtResult> AsignarRolAsync(Guid tenantUserId, PtRol? rol, CancellationToken ct = default);

    Task<IReadOnlyList<PtAnioDto>> ListarAsync(CancellationToken ct = default);
    /// <summary>True si el ano esta Aprobado: condicion para calcular obligaciones (RN-PT-01).</summary>
    Task<bool> EstaAprobadoAsync(int anioGravable, CancellationToken ct = default);

    /// <summary>Crea los anos base en Borrador si la empresa aun no tiene ninguno.</summary>
    Task<PtResult> CargarBaseAsync(CancellationToken ct = default);
    /// <summary>Crea el ano siguiente al ultimo, copiando sus cifras, en Borrador y sin fechas de consulta.</summary>
    Task<PtResult> NuevoAnioAsync(CancellationToken ct = default);

    Task<PtResult> GuardarCifraAsync(int ag, long version, string clave, string? valor, CancellationToken ct = default);
    Task<PtResult> GuardarTarifaAsync(int ag, long version, string clave, string? valor, CancellationToken ct = default);
    Task<PtResult> GuardarFuenteAsync(int ag, long version, PtBloque bloque, string? fuente, CancellationToken ct = default);
    Task<PtResult> GuardarFechaConsultaAsync(int ag, long version, PtBloque bloque, DateOnly? fecha, CancellationToken ct = default);
    Task<PtResult> GuardarRecordatoriosAsync(int ag, long version, string? dias, CancellationToken ct = default);
    Task<PtResult> AgregarFestivoAsync(int ag, long version, DateOnly? fecha, CancellationToken ct = default);
    Task<PtResult> QuitarFestivoAsync(int ag, long version, DateOnly fecha, CancellationToken ct = default);
    Task<PtResult> AgregarJncAsync(int ag, long version, string? nombre, CancellationToken ct = default);
    Task<PtResult> QuitarJncAsync(int ag, long version, string nombre, CancellationToken ct = default);

    Task<PtResult> AprobarAsync(int ag, long version, CancellationToken ct = default);
    /// <summary>Opciones donde la norma admite dos lecturas: tope de quien declara solo por JNC, tipos 61 a 63 con JNC y certificacion del art. 118-1.</summary>
    Task<PtResult> GuardarCriterioAsync(int ag, long version, PtCriterio criterio, CancellationToken ct = default);
    /// <summary>UVT del ano anterior, cuando ese ano no tiene parametros en la empresa.</summary>
    Task<PtResult> GuardarUvtAnteriorAsync(int ag, long version, string? valor, CancellationToken ct = default);
    /// <summary>Un archivo solo se mueve entre encargos del mismo cliente, y no entre los de la misma matriz controlante.</summary>
    Task<PtResult> GuardarMoverAsync(int ag, long version, bool soloMismoCliente, CancellationToken ct = default);
    /// <summary>Tipos de archivo que el cliente puede cargar. Ejecutables y scripts, nunca.</summary>
    Task<PtResult> GuardarTiposArchivoAsync(int ag, long version, string? tipos, CancellationToken ct = default);
    /// <summary>RN-PT-46: si las participaciones que no suman 100 % impiden enviar o solo avisan.</summary>
    Task<PtResult> GuardarSumaExigidaAsync(int ag, long version, bool exigida, CancellationToken ct = default);
    /// <summary>Formularios que no se pueden marcar No aplica mientras una obligacion los necesite.</summary>
    Task<PtResult> GuardarFormulariosFijosAsync(int ag, long version, IReadOnlyCollection<PtForm> formularios, CancellationToken ct = default);
    /// <summary>Que suma el valor total del XML 1125: los montos o la casilla "pais".</summary>
    Task<PtResult> GuardarTotal1125Async(int ag, long version, bool porPais, CancellationToken ct = default);
    /// <summary>Codigos de pais del 1125 propios del ano: "Pais=123" separados por punto y coma.</summary>
    Task<PtResult> GuardarCodigosPaisAsync(int ag, long version, string? codigos, CancellationToken ct = default);
    /// <summary>Opciones del analisis economico y de como llega al XML 1125.</summary>
    Task<PtResult> GuardarOpcionesAnalisisAsync(int ag, long version, PtOpcionesAnalisis opciones, CancellationToken ct = default);
    Task<PtResult> GuardarOpcionesDocumentoAsync(int ag, long version, PtOpcionesDocumento opciones, CancellationToken ct = default);
    /// <summary>Cierre, archivo y conservacion del expediente.</summary>
    /// <summary>Uso de IA del ano (por validar). Todo apagado al empezar.</summary>
    Task<PtResult> GuardarOpcionesIaAsync(int ag, long version, PtOpcionesIa opciones, CancellationToken ct = default);
    /// <summary>Suspension, cancelacion y recordatorio manual (por validar).</summary>
    Task<PtResult> GuardarOpcionesManejoAsync(int ag, long version, PtOpcionesManejo opciones, CancellationToken ct = default);
    /// <summary>Traduccion del maestro, XML del pais por pais, mejora continua y enlace de aprobacion (por validar).</summary>
    Task<PtResult> GuardarOpcionesOtrasAsync(int ag, long version, PtOpcionesOtras opciones, CancellationToken ct = default);
    /// <summary>Agentes de IA activos de la empresa, para elegir con cual trabaja el modulo.</summary>
    Task<IReadOnlyList<(Guid Id, string Nombre)>> AgentesIaAsync(CancellationToken ct = default);
    Task<PtResult> GuardarOpcionesEmisionAsync(int ag, long version, PtOpcionesEmision opciones, CancellationToken ct = default);
    Task<PtResult> GuardarOpcionesDespuesAsync(int ag, long version, PtOpcionesDespues opciones, CancellationToken ct = default);
    Task<PtResult> PedirReaperturaAsync(int ag, long version, string? motivo, CancellationToken ct = default);
    Task<PtResult> AutorizarReaperturaAsync(int ag, long version, CancellationToken ct = default);
    Task<PtResult> GuardarFuenteReaperturaAsync(int ag, long version, string? fuente, CancellationToken ct = default);
    /// <summary>Lista el impacto y deja constancia de que se vio (condicion para aprobar tras una reapertura).</summary>
    Task<PtImpactoDto?> VerImpactoAsync(int ag, CancellationToken ct = default);
}

public sealed class PtParametrosService : IPtParametrosService
{
    private const string Recargar = "Otra persona modific\u00f3 estos par\u00e1metros. Se recarg\u00f3 la pantalla: revise y repita el cambio.";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IPtReloj _reloj;

    public PtParametrosService(IApplicationDbContext db, ITenantContext tenant, IPtReloj reloj)
    {
        _db = db;
        _tenant = tenant;
        _reloj = reloj;
    }

    // ============================================== Personas ==============================================

    public async Task<PtYoDto> YoAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is null || _tenant.UserId is not Guid userId) { return new PtYoDto(Guid.Empty, string.Empty, null, false); }
        var u = await _db.TenantUsers.AsNoTracking()
            .Where(x => x.PlatformUserId == userId && x.Status == PlatformUserStatus.Active)
            .Select(x => new { x.Id, x.Email, Nombre = x.PlatformUser!.DisplayName, x.TenantRole })
            .FirstOrDefaultAsync(ct);
        if (u is null) { return new PtYoDto(userId, string.Empty, null, false); }
        var rol = await _db.PtMiembros.AsNoTracking().Where(m => m.TenantUserId == u.Id).Select(m => (PtRol?)m.Rol).FirstOrDefaultAsync(ct);
        return new PtYoDto(userId, string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, rol, u.TenantRole is TenantRole.Owner or TenantRole.Admin);
    }

    public async Task<IReadOnlyList<PtMiembroDto>> MiembrosAsync(CancellationToken ct = default)
    {
        var roles = await _db.PtMiembros.AsNoTracking().ToDictionaryAsync(m => m.TenantUserId, m => m.Rol, ct);
        var users = await _db.TenantUsers.AsNoTracking().Where(u => u.Status == PlatformUserStatus.Active)
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser!.DisplayName }).ToListAsync(ct);
        return users.Select(u => new PtMiembroDto(u.Id, string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, u.Email,
            roles.TryGetValue(u.Id, out var r) ? r : null)).OrderBy(m => m.Nombre).ThenBy(m => m.Email).ToList();
    }

    public async Task<PtResult> AsignarRolAsync(Guid tenantUserId, PtRol? rol, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return PtResult.Mal("No hay empresa activa."); }
        if (!(await YoAsync(ct)).PuedeAsignarRoles) { return PtResult.Mal("Solo un administrador de la empresa asigna los roles de Precios de Transferencia."); }
        if (rol is PtRol r && !Enum.IsDefined(r)) { return PtResult.Mal("Rol desconocido."); }
        if (!await _db.TenantUsers.AnyAsync(u => u.Id == tenantUserId, ct)) { return PtResult.Mal("Usuario no encontrado."); }
        var m = await _db.PtMiembros.FirstOrDefaultAsync(x => x.TenantUserId == tenantUserId, ct);
        if (rol is not PtRol nuevo) { if (m is not null) { _db.PtMiembros.Remove(m); } }
        else if (m is null) { _db.PtMiembros.Add(new PtMiembro { TenantId = tenantId, TenantUserId = tenantUserId, Rol = nuevo }); }
        else { m.Rol = nuevo; }
        // El cargo del organigrama sigue al rol: los pasos de los flujos llegan a quien lo tenga hoy.
        await using var tx = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(ct);
        await _db.SaveChangesAsync(ct);
        await PtKitService.SincronizarCargosAsync(_db, tenantId, ct);
        await _db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return PtResult.Bien("Rol actualizado.");
    }

    // ============================================== Lectura ==============================================

    public Task<bool> EstaAprobadoAsync(int anioGravable, CancellationToken ct = default)
        => _db.PtParametrosAnio.AnyAsync(p => p.AnioGravable == anioGravable && p.Estado == PtParametroEstado.Aprobado, ct);

    public async Task<IReadOnlyList<PtAnioDto>> ListarAsync(CancellationToken ct = default)
    {
        var anios = await CompletosAsync(_db.PtParametrosAnio.OrderBy(p => p.AnioGravable), ct);
        var cambios = (await _db.PtParametroCambios.AsNoTracking().ToListAsync(ct)).ToLookup(c => c.ParametroAnioId);
        var reaperturas = (await _db.PtParametroReaperturas.AsNoTracking().ToListAsync(ct)).ToLookup(r => r.ParametroAnioId);
        return anios.Select(p => ToDto(p, cambios[p.Id], reaperturas[p.Id].Where(r => r.Estado != PtReaperturaEstado.Cerrada).MaxBy(r => r.PedidaEn), anios.FirstOrDefault(x => x.AnioGravable == p.AnioGravable - 1)?.Uvt)).ToList();
    }

    private static PtAnioDto ToDto(PtParametroAnio p, IEnumerable<PtParametroCambio> cambios, PtParametroReapertura? reap, decimal? uvtPrevia)
    {
        var log = cambios.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).ToList();
        var fuentes = p.Fuentes.ToDictionary(f => f.Bloque);
        var festivos = p.Festivos.Select(f => f.Fecha).ToHashSet();
        string FuenteDe(PtCifraDef d) => d.Bloque is PtBloque b ? fuentes.GetValueOrDefault(b)?.Fuente ?? string.Empty
            : d.FuenteFija ?? (p.UvtSancion == p.Uvt
                ? "Provisional: la UVT del a\u00f1o en que se liquide la sanci\u00f3n a\u00fan no se conoce; por ahora repite la del a\u00f1o [Verificar]"
                : "UVT del a\u00f1o siguiente, cuando se liquida la sanci\u00f3n [Verificar con asesor]");
        var cifras = PtCatalogo.Cifras.Select(d => new PtCifraDto(d.Clave, d.Etiqueta, PtCatalogo.Numero(d.Leer(p)), FuenteDe(d), false)).ToList();
        // Mismo orden de la maqueta: la version del formato va despues del dia habil inicial.
        cifras.Insert(6, new PtCifraDto(PtCatalogo.Version1125Clave, "Versi\u00f3n del formato 1125", p.Version1125,
            fuentes.GetValueOrDefault(PtBloque.Formato1125)?.Fuente ?? string.Empty, true));
        return new PtAnioDto(p.AnioGravable, p.Version, p.Estado, cifras,
            PtCatalogo.Bloques.Select(b => new PtFuenteDto(b.Key, b.Value, fuentes.GetValueOrDefault(b.Key)?.Fuente ?? string.Empty, fuentes.GetValueOrDefault(b.Key)?.ConsultadaEl)).ToList(),
            festivos.Order().ToList(),
            p.Jurisdicciones.Select(j => j.Nombre).Order(StringComparer.InvariantCultureIgnoreCase).ToList(),
            PtCatalogo.TarifasDe(p), p.TarifasSinFuente, p.Recordatorios,
            log.FirstOrDefault(c => c.EsEdicion && c.Ciclo == p.Ciclo)?.UserNombre, p.AprobadoPor, p.AprobadoEn,
            log.Select(c => new PtCambioDto(c.Texto, c.UserNombre, c.Fecha)).ToList(),
            reap is null ? null : new PtReaperturaDto(reap.Estado, reap.Motivo, reap.FuenteCambio, reap.PedidaPor, reap.PedidaEn, reap.ImpactoVistoEn),
            new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0 }.Select(d => new PtVencimientoDto(d, PtCalendario.Vencimiento(d, p.AnioGravable, p.MesVencimiento, p.DiaHabilInicial, festivos))).ToList(),
            PtCalendario.VencimientoCbc(p.AnioGravable, p.DiaHabilCbc, festivos))
        {
            Criterio = PtCriterio.De(p),
            UvtAnterior = uvtPrevia ?? p.UvtAnterior,
            UvtAnteriorDeSuAnio = uvtPrevia is not null,
            MoverSoloMismoCliente = p.MoverSoloMismoCliente ?? false,
            TiposArchivo = p.TiposArchivo ?? PtTiposArchivo.Base,
            FormulariosFijos = PtFormFijos.Lista(p.FormulariosFijos),
            SumaExigida = p.SumaExigida ?? false,
            Total1125PorPais = p.Total1125PorPais ?? false,
            CodigosPais = p.CodigosPais,
            Analisis = PtOpcionesAnalisis.De(p),
            Documento = PtOpcionesDocumento.De(p),
            Ia = PtOpcionesIa.De(p),
            Manejo = PtOpcionesManejo.De(p),
            Otras = PtOpcionesOtras.De(p),
            Emision = PtOpcionesEmision.De(p),
            Despues = PtOpcionesDespues.De(p),
        };
    }

    // ============================================== Anos ==============================================

    public async Task<PtResult> CargarBaseAsync(CancellationToken ct = default)
    {
        var (yo, error) = await ExigirAsync(PtRol.Metodologia, ct);
        if (yo is null) { return PtResult.Mal(error!); }
        if (await _db.PtParametrosAnio.AnyAsync(ct)) { return PtResult.Mal("La empresa ya tiene par\u00e1metros cargados."); }
        foreach (var ag in PtCatalogo.AniosBase)
        {
            var p = PtCatalogo.CrearBase(_tenant.TenantId!.Value, ag);
            _db.PtParametrosAnio.Add(p);
            Anotar(p, yo, "Valores base cargados: verifique cada fuente antes de aprobar");
        }
        return await GuardarAsync("Valores base cargados en Borrador: verifique las fuentes y p\u00eddale al socio que los apruebe", ct);
    }

    public async Task<PtResult> NuevoAnioAsync(CancellationToken ct = default)
    {
        var (yo, error) = await ExigirAsync(PtRol.Metodologia, ct);
        if (yo is null) { return PtResult.Mal(error!); }
        var u = (await CompletosAsync(_db.PtParametrosAnio.OrderByDescending(p => p.AnioGravable).Take(1), ct)).FirstOrDefault();
        if (u is null) { return PtResult.Mal("Cargue primero los valores base."); }
        var tenantId = _tenant.TenantId!.Value;
        var ag = u.AnioGravable + 1;
        var n = new PtParametroAnio { TenantId = tenantId, AnioGravable = ag, MesVencimiento = u.MesVencimiento, Version1125 = u.Version1125, Recordatorios = u.Recordatorios, JncSoloTopeJnc = u.JncSoloTopeJnc, NoReflejadasJncObligan = u.NoReflejadasJncObligan, Cert118Siempre = u.Cert118Siempre, CbcSoloSobreTope = u.CbcSoloSobreTope, CbcUvtAnterior = u.CbcUvtAnterior, MoverSoloMismoCliente = u.MoverSoloMismoCliente, TiposArchivo = u.TiposArchivo, Total1125PorPais = u.Total1125PorPais, CodigosPais = u.CodigosPais, MinimoComparables = u.MinimoComparables, ConsultaAntesDeCargar = u.ConsultaAntesDeCargar, AjusteRepartido = u.AjusteRepartido, RangoPrestamos1125 = u.RangoPrestamos1125, MetodoBajoTope1125 = u.MetodoBajoTope1125, ApruebaQuienEscribe = u.ApruebaQuienEscribe, DiasParaArchivar = u.DiasParaArchivar, AniosConservacion = u.AniosConservacion, CierreExigeUltima = u.CierreExigeUltima, DevolverExigeCambio = u.DevolverExigeCambio, FirmaCargaAcuse = u.FirmaCargaAcuse, FormulariosFijos = u.FormulariosFijos, SumaExigida = u.SumaExigida, AniosCorreccion = u.AniosCorreccion, MesesRequerimiento = u.MesesRequerimiento, ReduccionSancion = u.ReduccionSancion, UmbralTopeMenor = u.UmbralTopeMenor, IaRedactar = u.IaRedactar, IaMetodo = u.IaMetodo, IaEeff = u.IaEeff, IaConNombres = u.IaConNombres, IaAgenteId = u.IaAgenteId, GerenteSuspende = u.GerenteSuspende, DiasDeshacer = u.DiasDeshacer, DiasRecordatorio = u.DiasRecordatorio, DiasTraduccion = u.DiasTraduccion, XmlCbc = u.XmlCbc, EncargosAlerta = u.EncargosAlerta, HorasEnlace = u.HorasEnlace };
        foreach (var d in PtCatalogo.Cifras) { d.Escribir(n, d.Leer(u)); }
        foreach (var f in u.Fuentes)
        {
            // Sin fecha de consulta: obliga a revisar cada bloque antes de aprobar (RN-PT-02).
            n.Fuentes.Add(new PtParametroFuente { TenantId = tenantId, Bloque = f.Bloque, Fuente = f.Bloque == PtBloque.Festivos ? $"Ley 51 de 1983 y decreto de festivos {ag + 1} [Verificar]" : f.Fuente });
        }
        foreach (var f in PtCalendario.FestivosColombia(ag + 1)) { n.Festivos.Add(new PtParametroFestivo { TenantId = tenantId, Fecha = f }); }
        foreach (var j in u.Jurisdicciones) { n.Jurisdicciones.Add(new PtParametroJnc { TenantId = tenantId, Nombre = j.Nombre }); }
        foreach (var t in u.Tarifas) { n.Tarifas.Add(new PtParametroTarifa { TenantId = tenantId, Clave = t.Clave, Valor = t.Valor }); }
        _db.PtParametrosAnio.Add(n);
        Anotar(n, yo, $"A\u00f1o creado con las cifras del AG {u.AnioGravable}");
        return await GuardarAsync($"AG {ag} creado en Borrador con las cifras del AG {u.AnioGravable}: revise cada bloque y su fecha de consulta", ct);
    }

    // ============================================== Edicion ==============================================

    public Task<PtResult> GuardarCifraAsync(int ag, long version, string clave, string? valor, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (clave == PtCatalogo.Version1125Clave)
            {
                var v = Clip(valor, 80);
                if (v is null) { return Cambio.Mal("Escriba la versi\u00f3n del formato 1125."); }
                if (v == p.Version1125) { return Cambio.Nada; }
                var antes = p.Version1125;
                p.Version1125 = v;
                return Cambio.Con($"Versi\u00f3n del formato 1125: {antes} -> {v}");
            }
            var def = PtCatalogo.Cifras.FirstOrDefault(d => d.Clave == clave);
            if (def is null) { return Cambio.Mal("Par\u00e1metro desconocido."); }
            if (!PtCatalogo.TryCifra(valor, out var n) || n < def.Min || n > def.Max || (def.Entera && n != decimal.Truncate(n)) || decimal.Round(n, 2) != n)
            {
                return Cambio.Mal($"Valor inv\u00e1lido para {def.Etiqueta}: " + (def.Entera
                    ? $"debe ser un n\u00famero entero entre {def.Min:0} y {def.Max:0}" : def.Max <= 1000 ? $"debe estar entre {PtCatalogo.Numero(def.Min)} y {PtCatalogo.Numero(def.Max)}, con coma para los decimales (m\u00e1ximo 2)" : "debe ser un n\u00famero mayor que cero, con coma para los decimales (m\u00e1ximo 2)"));
            }
            var a = def.Leer(p);
            if (a == n) { return Cambio.Nada; }
            def.Escribir(p, n);
            return Cambio.Con($"{def.Etiqueta}: {PtCatalogo.Numero(a)} -> {PtCatalogo.Numero(n)}");
        }, ct);

    public Task<PtResult> GuardarTarifaAsync(int ag, long version, string clave, string? valor, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var fila = p.Tarifas.FirstOrDefault(t => t.Clave == clave);
            if (!PtCatalogo.Tarifas.TryGetValue(clave, out var def)) { return Cambio.Mal("Tarifa desconocida."); }
            var ok = PtCatalogo.EsPorcentaje(clave) ? PtCatalogo.TryPorcentaje(valor, out var n) && n <= 100 : PtCatalogo.TryCifra(valor, out n);
            if (!ok || n <= 0) { return Cambio.Mal($"Valor inv\u00e1lido para {def.Nombre}: debe ser un n\u00famero mayor que cero"); }
            var a = fila?.Valor ?? def.Base;
            if (a == n) { return Cambio.Nada; }
            if (fila is null) { _db.PtParametroTarifas.Add(fila = new PtParametroTarifa { TenantId = p.TenantId, ParametroAnioId = p.Id, Clave = clave }); }
            fila.Valor = n;
            p.TarifasSinFuente = true;
            return Cambio.Con($"Tarifa {def.Nombre}: {PtCatalogo.Numero(a)} -> {PtCatalogo.Numero(n)}");
        }, ct);

    public Task<PtResult> GuardarFuenteAsync(int ag, long version, PtBloque bloque, string? fuente, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var f = p.Fuentes.FirstOrDefault(x => x.Bloque == bloque);
            if (f is null) { return Cambio.Mal("Bloque desconocido."); }
            var v = Clip(fuente, 300);
            if (v is null) { return Cambio.Mal(bloque == PtBloque.Tarifas ? "Escriba la norma que trae la tarifa nueva" : "Escriba la fuente normativa del bloque"); }
            if (v == f.Fuente)
            {
                return p.TarifasSinFuente && bloque == PtBloque.Tarifas ? Cambio.Mal("Esa es la fuente anterior: escriba la norma que trae la tarifa nueva") : Cambio.Nada;
            }
            f.Fuente = v;
            if (bloque == PtBloque.Tarifas) { p.TarifasSinFuente = false; }
            return Cambio.Con($"Fuente de {PtCatalogo.Bloques[bloque]}: {v}");
        }, ct);

    public Task<PtResult> GuardarFechaConsultaAsync(int ag, long version, PtBloque bloque, DateOnly? fecha, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var f = p.Fuentes.FirstOrDefault(x => x.Bloque == bloque);
            if (f is null) { return Cambio.Mal("Bloque desconocido."); }
            if (fecha > Hoy()) { return Cambio.Mal("La fecha de consulta no puede ser futura."); }
            if (f.ConsultadaEl == fecha) { return Cambio.Nada; }
            f.ConsultadaEl = fecha;
            var nombre = PtCatalogo.Bloques[bloque];
            return fecha is DateOnly d ? Cambio.Con($"Fecha de consulta de {nombre}: {d:dd/MM/yyyy}")
                : Cambio.Con($"Fecha de consulta de {nombre} borrada", $"El bloque {nombre} qued\u00f3 sin fecha de consulta: la aprobaci\u00f3n del a\u00f1o se bloquea (RN-PT-02)");
        }, ct);

    public Task<PtResult> GuardarRecordatoriosAsync(int ag, long version, string? dias, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var partes = (dias ?? string.Empty).Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var ns = partes.Select(x => int.TryParse(x, out var n) ? n : 0).ToList();
            if (ns.Count is 0 or > 10 || ns.Any(n => n is < 1 or > 365)) { return Cambio.Mal("Escriba los d\u00edas separados por coma, por ejemplo 7, 3, 1 (entre 1 y 365)."); }
            var v = string.Join(",", ns.Distinct().OrderDescending());
            if (v == p.Recordatorios) { return Cambio.Nada; }
            p.Recordatorios = v;
            return Cambio.Con($"Recordatorios: {v.Replace(",", ", ")} d\u00edas antes del vencimiento (RN-PT-24)");
        }, ct);

    public async Task<PtResult> GuardarCriterioAsync(int ag, long version, PtCriterio criterio, CancellationToken ct = default)
    {
        var previa = await UvtPreviaAsync(ag, ct);
        return await EditarAsync(ag, version, p =>
        {
            var cambios = PtCriterio.De(p).Frente(criterio).ToList();
            if (cambios.Count == 0) { return Cambio.Nada; }
            if (criterio.CbcUvtAnterior && (previa ?? p.UvtAnterior) is null) { return Cambio.Mal($"Falta la UVT de {ag - 1}: escr\u00edbala antes de elegir esa opci\u00f3n"); }
            (p.JncSoloTopeJnc, p.NoReflejadasJncObligan, p.Cert118Siempre, p.Relacion118, p.CbcSoloSobreTope, p.CbcUvtAnterior) = (criterio.SoloTopeJnc, criterio.NoReflejadasObligan, criterio.Cert118Siempre, criterio.Relacion118, criterio.CbcSoloSobreTope, criterio.CbcUvtAnterior);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);
    }

    public async Task<PtResult> GuardarUvtAnteriorAsync(int ag, long version, string? valor, CancellationToken ct = default)
    {
        var previa = await UvtPreviaAsync(ag, ct);
        return await EditarAsync(ag, version, p =>
        {
            if (previa is not null) { return Cambio.Mal($"La UVT de {ag - 1} sale de los par\u00e1metros de ese a\u00f1o: corr\u00edjala all\u00ed"); }
            // Sin borrarla: un encargo activado puede estar usandola.
            if (!PtCatalogo.TryCifra(valor, out var n) || n < 1 || n > 1_000_000 || decimal.Round(n, 2) != n) { return Cambio.Mal($"Valor inv\u00e1lido para la UVT de {ag - 1}: debe ser un n\u00famero mayor que cero"); }
            if (p.UvtAnterior == n) { return Cambio.Nada; }
            var antes = p.UvtAnterior is decimal a ? PtCatalogo.Numero(a) : "sin dato";
            p.UvtAnterior = n;
            return Cambio.Con($"UVT de {ag - 1}: {antes} -> {PtCatalogo.Numero(n)}");
        }, ct);
    }

    private Task<decimal?> UvtPreviaAsync(int ag, CancellationToken ct)
        => _db.PtParametrosAnio.AsNoTracking().Where(x => x.AnioGravable == ag - 1).Select(x => (decimal?)x.Uvt).FirstOrDefaultAsync(ct);

    public Task<PtResult> GuardarMoverAsync(int ag, long version, bool soloMismoCliente, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var antes = p.MoverSoloMismoCliente ?? false;
            if (antes == soloMismoCliente) { return Cambio.Nada; }
            p.MoverSoloMismoCliente = soloMismoCliente;
            return Cambio.Con($"Mover un archivo entre encargos: {Texto(antes)} -> {Texto(soloMismoCliente)}");
            static string Texto(bool solo) => solo ? "solo del mismo cliente" : "del mismo cliente o de la misma matriz controlante";
        }, ct);

    public Task<PtResult> GuardarTiposArchivoAsync(int ag, long version, string? tipos, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var (error, lista) = PtTiposArchivo.Normalizar(tipos);
            if (error is not null) { return Cambio.Mal(error); }
            var antes = p.TiposArchivo ?? PtTiposArchivo.Base;
            if (antes == lista) { return Cambio.Nada; }
            p.TiposArchivo = lista;
            return Cambio.Con($"Tipos de archivo que carga el cliente: {antes} -> {lista}");
        }, ct);

    public Task<PtResult> GuardarSumaExigidaAsync(int ag, long version, bool exigida, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if ((p.SumaExigida ?? false) == exigida) { return Cambio.Nada; }
            p.SumaExigida = exigida;
            return Cambio.Con($"Participaciones que no suman 100 %: {(exigida ? "solo avisan -> impiden enviar el formulario" : "impiden enviar el formulario -> solo avisan")}");
        }, ct);

    public Task<PtResult> GuardarFormulariosFijosAsync(int ag, long version, IReadOnlyCollection<PtForm> formularios, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var antes = PtFormFijos.Lista(p.FormulariosFijos);
            var nuevos = formularios.Where(k => Enum.IsDefined(k)).Distinct().Order().ToList();
            if (antes.SequenceEqual(nuevos)) { return Cambio.Nada; }
            p.FormulariosFijos = string.Join(',', nuevos);
            return Cambio.Con($"Formularios que no se pueden marcar No aplica: {PtFormFijos.Texto(antes)} -> {PtFormFijos.Texto(nuevos)}");
        }, ct);

    public Task<PtResult> GuardarTotal1125Async(int ag, long version, bool porPais, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var antes = p.Total1125PorPais ?? false;
            if (antes == porPais) { return Cambio.Nada; }
            p.Total1125PorPais = porPais;
            return Cambio.Con($"Valor total del XML 1125: {Texto(antes)} -> {Texto(porPais)}");
            static string Texto(bool x) => x ? "suma de la casilla pa\u00eds, como lo describe el anexo" : "suma de los montos";
        }, ct);

    public Task<PtResult> GuardarCodigosPaisAsync(int ag, long version, string? codigos, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var (error, lista) = Pt1125.NormalizarPaises(codigos);
            if (error is not null) { return Cambio.Mal(error); }
            if (p.CodigosPais == lista) { return Cambio.Nada; }
            var (antes, texto) = (p.CodigosPais ?? "los iniciales", lista ?? "los iniciales");
            p.CodigosPais = lista;
            return Cambio.Con($"C\u00f3digos de pa\u00eds del 1125: {(antes.Length > 200 ? antes[..200] + "..." : antes)} -> {(texto.Length > 200 ? texto[..200] + "..." : texto)}");
        }, ct);

    public Task<PtResult> GuardarOpcionesAnalisisAsync(int ag, long version, PtOpcionesAnalisis opciones, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (opciones.Minimo is < 2 or > 20) { return Cambio.Mal("El m\u00ednimo de comparables va de 2 a 20: con uno solo no hay rango"); }
            var antes = PtOpcionesAnalisis.De(p);
            if (antes == opciones) { return Cambio.Nada; }
            static string Si(bool b) => b ? "s\u00ed" : "no";
            var cambios = new List<string>();
            if (antes.Minimo != opciones.Minimo) { cambios.Add($"Comparables m\u00ednimos por an\u00e1lisis: {antes.Minimo} -> {opciones.Minimo}"); }
            if (antes.ConsultaAntes != opciones.ConsultaAntes) { cambios.Add($"Autorizaci\u00f3n C-EXT antes de cargar una b\u00fasqueda: {Si(antes.ConsultaAntes)} -> {Si(opciones.ConsultaAntes)}"); }
            if (antes.AjusteRepartido != opciones.AjusteRepartido) { cambios.Add($"Casilla 86 repartida entre las filas del tipo: {Si(antes.AjusteRepartido)} -> {Si(opciones.AjusteRepartido)}"); }
            if (antes.RangoPrestamos != opciones.RangoPrestamos) { cambios.Add($"Rango de tasas de los pr\u00e9stamos en el XML 1125: {Si(antes.RangoPrestamos)} -> {Si(opciones.RangoPrestamos)}"); }
            if (antes.MetodoBajoTope != opciones.MetodoBajoTope) { cambios.Add($"Operaciones bajo el tope con m\u00e9todo e indicador en el XML 1125: {Si(antes.MetodoBajoTope)} -> {Si(opciones.MetodoBajoTope)}"); }
            (p.MinimoComparables, p.ConsultaAntesDeCargar, p.AjusteRepartido, p.RangoPrestamos1125, p.MetodoBajoTope1125) = (opciones.Minimo, opciones.ConsultaAntes, opciones.AjusteRepartido, opciones.RangoPrestamos, opciones.MetodoBajoTope);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);

    public Task<PtResult> GuardarOpcionesDocumentoAsync(int ag, long version, PtOpcionesDocumento opciones, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (PtOpcionesDocumento.De(p) == opciones) { return Cambio.Nada; }
            p.ApruebaQuienEscribe = opciones.ApruebaQuienEscribe;
            return Cambio.Con($"Quien escribe una secci\u00f3n del informe local puede aprobarla: {(opciones.ApruebaQuienEscribe ? "no -> s\u00ed" : "s\u00ed -> no")}");
        }, ct);

    public async Task<IReadOnlyList<(Guid Id, string Nombre)>> AgentesIaAsync(CancellationToken ct = default)
        => (await YoAsync(ct)).Rol is null ? [] : (await _db.AiAgents.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).ThenBy(a => a.Id).Select(a => new { a.Id, a.Name, a.Provider }).ToListAsync(ct)).Select(a => (a.Id, $"{a.Name} ({a.Provider})")).ToList();

    public async Task<PtResult> GuardarOpcionesIaAsync(int ag, long version, PtOpcionesIa opciones, CancellationToken ct = default)
    {
        var agentes = (await _db.AiAgents.AsNoTracking().Select(a => new { a.Id, a.Name, a.IsActive }).ToListAsync(ct)).ToDictionary(a => a.Id);
        return await EditarAsync(ag, version, p =>
        {
            var antes = PtOpcionesIa.De(p);
            if (antes == opciones) { return Cambio.Nada; }
            if (opciones.AgenteId is Guid g && g != antes.AgenteId && agentes.GetValueOrDefault(g) is not { IsActive: true }) { return Cambio.Mal("Elija un agente de IA activo de la empresa"); }
            string Agente(Guid? id) => id is Guid x ? agentes.GetValueOrDefault(x)?.Name ?? "uno que ya no existe" : "el primero activo";
            static string Si(bool b) => b ? "s\u00ed" : "no";
            static string Datos(bool b) => b ? "con nombres" : "sin nombres ni identificaciones";
            var cambios = new List<string>();
            if (antes.Redactar != opciones.Redactar) { cambios.Add($"Usar IA para redactar los informes: {Si(antes.Redactar)} -> {Si(opciones.Redactar)}"); }
            if (antes.Metodo != opciones.Metodo) { cambios.Add($"Usar IA para revisar la elecci\u00f3n del m\u00e9todo: {Si(antes.Metodo)} -> {Si(opciones.Metodo)}"); }
            if (antes.Eeff != opciones.Eeff) { cambios.Add($"Usar IA para leer los estados financieros: {Si(antes.Eeff)} -> {Si(opciones.Eeff)}"); }
            if (antes.ConNombres != opciones.ConNombres) { cambios.Add($"Datos que salen hacia la IA: {Datos(antes.ConNombres)} -> {Datos(opciones.ConNombres)}"); }
            if (antes.AgenteId != opciones.AgenteId) { cambios.Add($"Agente de IA: {Agente(antes.AgenteId)} -> {Agente(opciones.AgenteId)}"); }
            (p.IaRedactar, p.IaMetodo, p.IaEeff, p.IaConNombres, p.IaAgenteId) = (opciones.Redactar, opciones.Metodo, opciones.Eeff, opciones.ConNombres, opciones.AgenteId);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);
    }

    public Task<PtResult> GuardarOpcionesEmisionAsync(int ag, long version, PtOpcionesEmision opciones, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (opciones.DiasArchivo is < 1 or > 365) { return Cambio.Mal("Los d\u00edas para archivar van de 1 a 365"); }
            if (opciones.Anios is < 5 or > 30) { return Cambio.Mal("La conservaci\u00f3n va de 5 a 30 a\u00f1os"); }
            var antes = PtOpcionesEmision.De(p);
            if (antes == opciones) { return Cambio.Nada; }
            var cambios = new List<string>();
            if (antes.DiasArchivo != opciones.DiasArchivo) { cambios.Add($"D\u00edas entre el cierre y el archivo: {antes.DiasArchivo} -> {opciones.DiasArchivo}"); }
            if (antes.Anios != opciones.Anios) { cambios.Add($"A\u00f1os de conservaci\u00f3n del expediente: {antes.Anios} -> {opciones.Anios}"); }
            if (antes.CierreUltima != opciones.CierreUltima) { cambios.Add($"Cerrar exige los acuses de la \u00faltima versi\u00f3n: {(antes.CierreUltima ? "s\u00ed -> no" : "no -> s\u00ed")}"); }
            if (antes.DevolverExigeCambio != opciones.DevolverExigeCambio) { cambios.Add($"Aprobar una emisi\u00f3n devuelta exige un cambio o una ronda nueva: {(antes.DevolverExigeCambio ? "s\u00ed -> no" : "no -> s\u00ed")}"); }
            if (antes.FirmaCarga != opciones.FirmaCarga) { cambios.Add($"La firma puede cargar el acuse en nombre del cliente: {(antes.FirmaCarga ? "s\u00ed -> no" : "no -> s\u00ed")}"); }
            (p.DiasParaArchivar, p.AniosConservacion, p.CierreExigeUltima, p.DevolverExigeCambio, p.FirmaCargaAcuse) = (opciones.DiasArchivo, opciones.Anios, opciones.CierreUltima, opciones.DevolverExigeCambio, opciones.FirmaCarga);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);

    public Task<PtResult> GuardarOpcionesManejoAsync(int ag, long version, PtOpcionesManejo opciones, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (opciones.DiasDeshacer is < 0 or > 365) { return Cambio.Mal("Los d\u00edas para deshacer una cancelaci\u00f3n van de 0 a 365"); }
            if (opciones.DiasRecordatorio is < 0 or > 90) { return Cambio.Mal("Los d\u00edas entre recordatorios van de 0 a 90"); }
            var antes = PtOpcionesManejo.De(p);
            if (antes == opciones) { return Cambio.Nada; }
            static string Quien(bool g) => g ? "tambi\u00e9n el gerente" : "solo el socio o su suplente";
            var cambios = new List<string>();
            if (antes.GerenteSuspende != opciones.GerenteSuspende) { cambios.Add($"Qui\u00e9n suspende y reanuda un encargo: {Quien(antes.GerenteSuspende)} -> {Quien(opciones.GerenteSuspende)}"); }
            if (antes.DiasDeshacer != opciones.DiasDeshacer) { cambios.Add($"D\u00edas para deshacer una cancelaci\u00f3n: {antes.DiasDeshacer} -> {opciones.DiasDeshacer}"); }
            if (antes.DiasRecordatorio != opciones.DiasRecordatorio) { cambios.Add($"D\u00edas entre recordatorios manuales al cliente: {antes.DiasRecordatorio} -> {opciones.DiasRecordatorio}"); }
            (p.GerenteSuspende, p.DiasDeshacer, p.DiasRecordatorio) = (opciones.GerenteSuspende, opciones.DiasDeshacer, opciones.DiasRecordatorio);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);

    public Task<PtResult> GuardarOpcionesOtrasAsync(int ag, long version, PtOpcionesOtras opciones, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (opciones.DiasTraduccion is < 1 or > 60) { return Cambio.Mal("El plazo de la traducci\u00f3n va de 1 a 60 d\u00edas h\u00e1biles"); }
            if (opciones.EncargosAlerta is < 2 or > 50) { return Cambio.Mal("La alerta de mejora continua va de 2 a 50 encargos"); }
            if (opciones.HorasEnlace is < 1 or > 168) { return Cambio.Mal("El enlace de aprobaci\u00f3n vale de 1 a 168 horas"); }
            var antes = PtOpcionesOtras.De(p);
            if (antes == opciones) { return Cambio.Nada; }
            var cambios = new List<string>();
            if (antes.DiasTraduccion != opciones.DiasTraduccion) { cambios.Add($"D\u00edas h\u00e1biles para la traducci\u00f3n oficial del informe maestro: {antes.DiasTraduccion} -> {opciones.DiasTraduccion}"); }
            if (antes.XmlCbc != opciones.XmlCbc) { cambios.Add($"XML ilustrativo del pa\u00eds por pa\u00eds: {(opciones.XmlCbc ? "se ofrece" : "no se ofrece")}"); }
            if (antes.EncargosAlerta != opciones.EncargosAlerta) { cambios.Add($"Encargos con el mismo hallazgo que encienden la alerta: {antes.EncargosAlerta} -> {opciones.EncargosAlerta}"); }
            if (antes.HorasEnlace != opciones.HorasEnlace) { cambios.Add($"Horas que vale el enlace de aprobaci\u00f3n: {antes.HorasEnlace} -> {opciones.HorasEnlace}"); }
            (p.DiasTraduccion, p.XmlCbc, p.EncargosAlerta, p.HorasEnlace) = (opciones.DiasTraduccion, opciones.XmlCbc, opciones.EncargosAlerta, opciones.HorasEnlace);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);

    public Task<PtResult> GuardarOpcionesDespuesAsync(int ag, long version, PtOpcionesDespues opciones, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (opciones.AniosCorreccion is < 1 or > 10) { return Cambio.Mal("El plazo para corregir va de 1 a 10 a\u00f1os"); }
            if (opciones.MesesRequerimiento is < 1 or > 12) { return Cambio.Mal("El plazo para responder un requerimiento va de 1 a 12 meses"); }
            if (opciones.Reduccion is < 0 or > 100) { return Cambio.Mal("La reducci\u00f3n va de 0 a 100 %"); }
            if (opciones.UmbralMenor is < 0 or > 10_000_000) { return Cambio.Mal("El umbral va de 0 a 10.000.000 de UVT"); }
            var antes = PtOpcionesDespues.De(p);
            if (antes == opciones) { return Cambio.Nada; }
            var cambios = new List<string>();
            if (antes.AniosCorreccion != opciones.AniosCorreccion) { cambios.Add($"A\u00f1os para corregir lo presentado: {antes.AniosCorreccion} -> {opciones.AniosCorreccion}"); }
            if (antes.MesesRequerimiento != opciones.MesesRequerimiento) { cambios.Add($"Meses para responder un requerimiento: {antes.MesesRequerimiento} -> {opciones.MesesRequerimiento}"); }
            if (antes.Reduccion != opciones.Reduccion) { cambios.Add($"Reducci\u00f3n de la sanci\u00f3n al subsanar (%): {PtCatalogo.Numero(antes.Reduccion)} -> {PtCatalogo.Numero(opciones.Reduccion)}"); }
            if (antes.UmbralMenor != opciones.UmbralMenor) { cambios.Add($"Operaciones bajo las que rige el tope menor por omisi\u00f3n (UVT): {PtCatalogo.Numero(antes.UmbralMenor)} -> {PtCatalogo.Numero(opciones.UmbralMenor)}"); }
            (p.AniosCorreccion, p.MesesRequerimiento, p.ReduccionSancion, p.UmbralTopeMenor) = (opciones.AniosCorreccion, opciones.MesesRequerimiento, opciones.Reduccion, opciones.UmbralMenor);
            return Cambio.Con(string.Join("; ", cambios));
        }, ct);

    public Task<PtResult> AgregarFestivoAsync(int ag, long version, DateOnly? fecha, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            if (fecha is not DateOnly d) { return Cambio.Mal("Escoja la fecha del festivo"); }
            if (d.Year != ag + 1) { return Cambio.Mal($"Rechazado: los festivos del AG {ag} son del a\u00f1o {ag + 1}, cuando vencen sus obligaciones"); }
            if (p.Festivos.Any(f => f.Fecha == d)) { return Cambio.Mal("Ese festivo ya est\u00e1 en la lista"); }
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) { return Cambio.Mal($"Rechazado: {d:dd/MM/yyyy} es fin de semana; no cambia los d\u00edas h\u00e1biles"); }
            _db.PtParametroFestivos.Add(new PtParametroFestivo { TenantId = p.TenantId, ParametroAnioId = p.Id, Fecha = d });
            return Cambio.Con($"Festivo agregado: {d:dd/MM/yyyy}");
        }, ct);

    public Task<PtResult> QuitarFestivoAsync(int ag, long version, DateOnly fecha, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var f = p.Festivos.FirstOrDefault(x => x.Fecha == fecha);
            if (f is null) { return Cambio.Nada; }
            _db.PtParametroFestivos.Remove(f);
            return Cambio.Con($"Festivo quitado: {fecha:dd/MM/yyyy}");
        }, ct);

    public Task<PtResult> AgregarJncAsync(int ag, long version, string? nombre, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var v = Clip(nombre, 120);
            if (v is null) { return Cambio.Mal("Escriba la jurisdicci\u00f3n"); }
            if (p.Jurisdicciones.Any(j => string.Equals(j.Nombre, v, StringComparison.OrdinalIgnoreCase))) { return Cambio.Mal($"Rechazado: {v} ya est\u00e1 en la lista JNC del AG {ag}"); }
            _db.PtParametroJurisdicciones.Add(new PtParametroJnc { TenantId = p.TenantId, ParametroAnioId = p.Id, Nombre = v });
            return Cambio.Con($"JNC agregada: {v}");
        }, ct);

    public Task<PtResult> QuitarJncAsync(int ag, long version, string nombre, CancellationToken ct = default)
        => EditarAsync(ag, version, p =>
        {
            var j = p.Jurisdicciones.FirstOrDefault(x => x.Nombre == nombre);
            if (j is null) { return Cambio.Nada; }
            _db.PtParametroJurisdicciones.Remove(j);
            return Cambio.Con($"JNC quitada: {nombre}");
        }, ct);

    // ============================================== Aprobacion y reapertura ==============================================

    public async Task<PtResult> AprobarAsync(int ag, long version, CancellationToken ct = default)
    {
        var (p, error) = await CargarAsync(ag, version, ct);
        if (p is null) { return PtResult.Mal(error!); }
        if (p.Estado == PtParametroEstado.Aprobado) { return PtResult.Mal($"El AG {ag} ya est\u00e1 aprobado."); }
        var yo = await YoAsync(ct);
        if (yo.Rol != PtRol.Socio) { return PtResult.Mal($"Solo el socio (T-SOC) aprueba los par\u00e1metros. Usuario actual: {RolTexto(yo.Rol)}"); }

        var sinFecha = p.Fuentes.Where(f => f.ConsultadaEl is null || string.IsNullOrWhiteSpace(f.Fuente)).OrderBy(f => f.Bloque).Select(f => PtCatalogo.Bloques[f.Bloque]).ToList();
        if (sinFecha.Count > 0) { return PtResult.Mal($"RN-PT-02: no se aprueba el AG {ag} sin la fecha de consulta de {string.Join(", ", sinFecha)}"); }

        var reap = await ReaperturaVigenteAsync(p.Id, ct);
        if (reap is not null)
        {
            if (string.IsNullOrWhiteSpace(reap.FuenteCambio)) { return PtResult.Mal("Escriba la fuente del cambio antes de aprobar"); }
            if (reap.ImpactoVistoEn is null) { return PtResult.Mal("Vea primero la lista de impacto"); }
        }
        var edito = await _db.PtParametroCambios.AnyAsync(c => c.ParametroAnioId == p.Id && c.Ciclo == p.Ciclo && c.EsEdicion && c.UserId == yo.UserId, ct);
        if (edito) { return PtResult.Mal("Segregaci\u00f3n: quien edit\u00f3 los par\u00e1metros no puede aprobarlos"); }
        if (p.TarifasSinFuente) { return PtResult.Mal("Falta la fuente del cambio de tarifas: una tarifa distinta de la que trae la ley necesita la norma que la respalda"); }
        if (p.Festivos.Count == 0) { return PtResult.Mal($"El AG {ag} no tiene festivos: sin ellos los vencimientos quedan mal calculados"); }

        p.Estado = PtParametroEstado.Aprobado;
        p.AprobadoPor = yo.Nombre;
        p.AprobadoPorUserId = yo.UserId;
        p.AprobadoEn = _reloj.Ahora();
        if (reap is not null) { reap.Estado = PtReaperturaEstado.Cerrada; reap.CerradaEn = p.AprobadoEn; }
        await RecalcularEncargosAsync(p, yo, ct);
        Anotar(p, yo, reap is null ? "Par\u00e1metros aprobados" : $"Aprobado tras reapertura ({reap.FuenteCambio})", edicion: false);
        return await GuardarAsync($"Par\u00e1metros AG {ag} aprobados: ya se pueden calcular obligaciones", ct);
    }

    public async Task<PtResult> PedirReaperturaAsync(int ag, long version, string? motivo, CancellationToken ct = default)
    {
        var (yo, errorRol) = await ExigirAsync(PtRol.Metodologia, ct);
        if (yo is null) { return PtResult.Mal(errorRol!); }
        var m = Clip(motivo, 500);
        if (m is null) { return PtResult.Mal("Escriba el motivo de la reapertura"); }
        var (p, error) = await CargarAsync(ag, version, ct);
        if (p is null) { return PtResult.Mal(error!); }
        if (p.Estado != PtParametroEstado.Aprobado) { return PtResult.Mal($"El AG {ag} est\u00e1 en Borrador: se puede editar sin reabrirlo"); }
        if (await ReaperturaVigenteAsync(p.Id, ct) is not null) { return PtResult.Mal("Ya hay una reapertura pedida para este a\u00f1o"); }
        _db.PtParametroReaperturas.Add(new PtParametroReapertura
        {
            TenantId = p.TenantId,
            ParametroAnioId = p.Id,
            Motivo = m,
            PedidaPorUserId = yo.UserId,
            PedidaPor = yo.Nombre,
            PedidaEn = _reloj.Ahora(),
        });
        Anotar(p, yo, "Reapertura pedida: " + m, edicion: false);
        return await GuardarAsync("Reapertura pedida al socio", ct);
    }

    public async Task<PtResult> AutorizarReaperturaAsync(int ag, long version, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol != PtRol.Socio) { return PtResult.Mal("Solo el socio aprueba la reapertura"); }
        var (p, error) = await CargarAsync(ag, version, ct);
        if (p is null) { return PtResult.Mal(error!); }
        var reap = await ReaperturaVigenteAsync(p.Id, ct);
        if (reap is not { Estado: PtReaperturaEstado.Solicitada }) { return PtResult.Mal("No hay una reapertura por aprobar en este a\u00f1o"); }
        if (reap.PedidaPorUserId == yo.UserId) { return PtResult.Mal("Segregaci\u00f3n: quien pidi\u00f3 la reapertura no puede aprobarla"); }
        reap.Estado = PtReaperturaEstado.Abierta;
        reap.AutorizadaPor = yo.Nombre;
        reap.AutorizadaEn = _reloj.Ahora();
        p.Estado = PtParametroEstado.Borrador;
        p.Ciclo++;
        p.AprobadoPor = null;
        p.AprobadoPorUserId = null;
        p.AprobadoEn = null;
        Anotar(p, yo, "Reapertura aprobada: el a\u00f1o vuelve a Borrador", edicion: false);
        return await GuardarAsync($"AG {ag} reabierto: corrija y vuelva a aprobar", ct);
    }

    public async Task<PtResult> GuardarFuenteReaperturaAsync(int ag, long version, string? fuente, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is not (PtRol.Metodologia or PtRol.Socio)) { return PtResult.Mal("La fuente del cambio la escribe metodolog\u00eda o el socio"); }
        var v = Clip(fuente, 300);
        if (v is null) { return PtResult.Mal("Escriba la fuente del cambio"); }
        var (p, error) = await CargarAsync(ag, version, ct);
        if (p is null) { return PtResult.Mal(error!); }
        var reap = await ReaperturaVigenteAsync(p.Id, ct);
        if (reap is not { Estado: PtReaperturaEstado.Abierta }) { return PtResult.Mal("El a\u00f1o no est\u00e1 reabierto"); }
        if (reap.FuenteCambio == v) { return PtResult.Bien("Sin cambios"); }
        reap.FuenteCambio = v;
        Anotar(p, yo, "Fuente del cambio: " + v, edicion: false);
        return await GuardarAsync("Fuente del cambio guardada", ct);
    }

    public async Task<PtImpactoDto?> VerImpactoAsync(int ag, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null) { return null; }
        var p = await _db.PtParametrosAnio.AsNoTracking().FirstOrDefaultAsync(x => x.AnioGravable == ag, ct);
        if (p is null) { return null; }
        var reap = await ReaperturaVigenteAsync(p.Id, ct);
        if (reap is { Estado: PtReaperturaEstado.Abierta })
        {
            reap.ImpactoVistoEn = _reloj.Ahora();
            await _db.SaveChangesAsync(ct);
        }
        return new PtImpactoDto(ag, await ImpactoAsync(ag, ct));
    }

    /// <summary>Que cambia en cada encargo del ano con los parametros actuales. Lo ya entregado se lista, pero no se mueve.</summary>
    private async Task<List<PtImpactoItemDto>> ImpactoAsync(int ag, CancellationToken ct)
    {
        var reglas = PtReglas.De((await CompletosAsync(_db.PtParametrosAnio.Where(x => x.AnioGravable == ag), ct)).Single(), await UvtPreviaAsync(ag, ct));
        var encargos = await PtRecalculo.CargarAsync(_db, _db.PtEncargos.Where(e => e.AnioGravable == ag).OrderBy(e => e.Codigo), ct);
        var clientes = encargos.Select(e => e.ClienteId).Distinct().ToList();
        var nombres = await _db.PtClientes.AsNoTracking().Where(c => clientes.Contains(c.Id)).Select(c => new { c.Id, c.Tercero!.Nombre }).ToDictionaryAsync(c => c.Id, c => c.Nombre, ct);
        return encargos.Select(e =>
        {
            var r = PtSujecion.Calcular(PtRecalculo.Cifras(e), reglas.TopesDe(e));
            var hoy = e.Obligaciones.Where(o => o.Exigida).Select(o => o.Obligacion).ToHashSet();
            var luego = PtObligaciones.Todas.Where(o => r.De(o).Aplica && !PtRecalculo.Fuera(e, o)).ToHashSet();
            return new PtImpactoItemDto($"{e.Codigo} \u00b7 {nombres[e.ClienteId]}", Terminado(e),
                luego.Except(hoy).Order().Select(PtObligaciones.Corto).ToList(), hoy.Except(luego).Order().Select(PtObligaciones.Corto).ToList(),
                e.Obligaciones.FirstOrDefault(o => o.Obligacion == PtObligacion.DI)?.Vence, PtRecalculo.Vence(e, reglas, PtObligacion.DI, e.Cliente!.Nit, false))
            { Estado = e.Estado, PorAplicar = PtRecalculo.OpcionPorAplicar(e, reglas) };
        }).ToList();
    }

    /// <summary>Al aprobar el ano, los encargos abiertos toman las cifras nuevas en el mismo guardado.</summary>
    private async Task RecalcularEncargosAsync(PtParametroAnio p, PtYoDto yo, CancellationToken ct)
    {
        var reglas = PtReglas.De(p, await UvtPreviaAsync(p.AnioGravable, ct));
        var ahora = _reloj.Ahora();
        var abiertos = (await PtRecalculo.CargarAsync(_db, _db.PtEncargos.Where(x => x.AnioGravable == p.AnioGravable), ct)).Where(e => !Terminado(e)).ToList();
        foreach (var e in abiertos)
        {
            var antes = Vence(e);
            foreach (var t in PtRecalculo.Aplicar(_db, e, e.Cliente!.Nit, reglas, ahora)) { PtRecalculo.Anotar(_db, e, yo, ahora, $"Par\u00e1metros del AG {p.AnioGravable} aprobados. {t}"); }
            if (PtRecalculo.OpcionPorAplicar(e, reglas) is { Count: > 0 } opcion)
            {
                PtRecalculo.Anotar(_db, e, yo, ahora, $"El AG {p.AnioGravable} tiene otras opciones y este encargo conserva las suyas hasta que el gerente o el socio las aplique. {string.Join("; ", opcion)}");
                if (e.GerenteId is Guid ger) { _db.Notifications.Add(PtTareas.Aviso(e, ger, $"{e.Codigo}: opciones del a\u00f1o por aplicar", $"Los par\u00e1metros del AG {p.AnioGravable} cambiaron alguna opci\u00f3n. Revise el efecto en el resumen del encargo y decida si la aplica.")); }
            }
            if (Vence(e) is not DateOnly v || antes == v || e.Estado == PtEncargoEstado.Borrador) { continue; }
            if (e.LimiteInsumos >= v) { PtRecalculo.Anotar(_db, e, yo, ahora, $"La fecha l\u00edmite de insumos ({e.LimiteInsumos:dd/MM/yyyy}) ya no es anterior al vencimiento: c\u00e1mbiela"); }
            if (e.GerenteId is Guid g) { _db.Notifications.Add(PtTareas.Aviso(e, g, $"{e.Codigo}: el vencimiento pasa al {v:dd/MM/yyyy}", $"Se aprobaron par\u00e1metros nuevos del AG {p.AnioGravable}. Las programaciones y las tareas ya tienen la fecha nueva.")); }
        }
        // Los del ano siguiente que miden el pais por pais con la UVT de este. Si ese ano esta en borrador, se recalculan al aprobarlo.
        if ((await CompletosAsync(_db.PtParametrosAnio.Where(x => x.AnioGravable == p.AnioGravable + 1 && x.Estado == PtParametroEstado.Aprobado), ct)).FirstOrDefault() is { } siguiente)
        {
            var suyas = PtReglas.De(siguiente, p.Uvt);
            var otros = (await PtRecalculo.CargarAsync(_db, _db.PtEncargos.Where(x => x.AnioGravable == siguiente.AnioGravable), ct)).Where(e => !Terminado(e) && suyas.TopesDe(e).Criterio.CbcUvtAnterior).ToList();
            foreach (var e in otros)
            {
                foreach (var t in PtRecalculo.Aplicar(_db, e, e.Cliente!.Nit, suyas, ahora)) { PtRecalculo.Anotar(_db, e, yo, ahora, $"Par\u00e1metros del AG {p.AnioGravable} aprobados. {t}"); }
            }
            abiertos.AddRange(otros);
        }
        await PtTareas.SeguirVencimientosAsync(_db, abiertos, ct);

        static DateOnly? Vence(PtEncargo e) => e.Obligaciones.Where(o => o.Aplica).Min(o => o.Vence);
    }

    private static bool Terminado(PtEncargo e) => e.Estado is PtEncargoEstado.Entregado or PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado or PtEncargoEstado.Cancelado;

    // ============================================== Apoyo ==============================================

    /// <summary>Resultado de aplicar un cambio en memoria: error, sin efecto o con texto para la bitacora.</summary>
    private sealed record Cambio(string? Error, string? Texto, string? Aviso = null)
    {
        public static readonly Cambio Nada = new(null, null);
        public static Cambio Mal(string error) => new(error, null);
        public static Cambio Con(string texto, string? aviso = null) => new(null, texto, aviso);
    }

    private async Task<PtResult> EditarAsync(int ag, long version, Func<PtParametroAnio, Cambio> aplicar, CancellationToken ct)
    {
        var (yo, errorRol) = await ExigirAsync(PtRol.Metodologia, ct);
        if (yo is null) { return PtResult.Mal(errorRol!); }
        var (p, error) = await CargarAsync(ag, version, ct);
        if (p is null) { return PtResult.Mal(error!); }
        if (p.Estado == PtParametroEstado.Aprobado) { return PtResult.Mal($"El AG {ag} ya est\u00e1 aprobado: sus par\u00e1metros no se editan"); }
        var c = aplicar(p);
        if (c.Error is not null) { return PtResult.Mal(c.Error); }
        if (c.Texto is null) { return PtResult.Bien("Sin cambios"); }
        Anotar(p, yo, c.Texto);
        if (await ReaperturaVigenteAsync(p.Id, ct) is { ImpactoVistoEn: not null } reap) { reap.ImpactoVistoEn = null; }
        return await GuardarAsync(c.Aviso ?? c.Texto + " (queda en borrador hasta que el socio apruebe)", ct);
    }

    private async Task<(PtYoDto? Yo, string? Error)> ExigirAsync(PtRol rol, CancellationToken ct)
    {
        if (_tenant.TenantId is null) { return (null, "No hay empresa activa."); }
        var yo = await YoAsync(ct);
        return yo.Rol == rol ? (yo, null) : (null, $"Esta acci\u00f3n es de {RolTexto(rol)}. Usted entr\u00f3 como {RolTexto(yo.Rol)}.");
    }

    private async Task<(PtParametroAnio? P, string? Error)> CargarAsync(int ag, long version, CancellationToken ct)
    {
        var p = (await CompletosAsync(_db.PtParametrosAnio.Where(x => x.AnioGravable == ag), ct)).FirstOrDefault();
        if (p is null) { return (null, $"No hay par\u00e1metros para el AG {ag}."); }
        return p.Version == version ? (p, null) : (null, Recargar);
    }

    /// <summary>
    /// Trae los anos con su detalle, una consulta por tabla: un solo Include multiple multiplicaria las filas
    /// (fuentes x festivos x jurisdicciones x tarifas). EF enlaza el detalle porque todo queda rastreado.
    /// </summary>
    private async Task<List<PtParametroAnio>> CompletosAsync(IQueryable<PtParametroAnio> q, CancellationToken ct)
    {
        var anios = await q.ToListAsync(ct);
        var ids = anios.Select(p => p.Id).ToList();
        await _db.PtParametroFuentes.Where(x => ids.Contains(x.ParametroAnioId)).LoadAsync(ct);
        await _db.PtParametroFestivos.Where(x => ids.Contains(x.ParametroAnioId)).LoadAsync(ct);
        await _db.PtParametroJurisdicciones.Where(x => ids.Contains(x.ParametroAnioId)).LoadAsync(ct);
        await _db.PtParametroTarifas.Where(x => ids.Contains(x.ParametroAnioId)).LoadAsync(ct);
        return anios;
    }

    private Task<PtParametroReapertura?> ReaperturaVigenteAsync(Guid parametroId, CancellationToken ct)
        => _db.PtParametroReaperturas.FirstOrDefaultAsync(r => r.ParametroAnioId == parametroId && r.Estado != PtReaperturaEstado.Cerrada, ct);

    private void Anotar(PtParametroAnio p, PtYoDto yo, string texto, bool edicion = true)
    {
        var ahora = _reloj.Ahora();
        // Tocar la fila del ano aunque solo cambien festivos, tarifas o fuentes: el UPDATE compara la Version leida y
        // rechaza a quien guardo sobre una vieja. No se usa la hora: dos cambios con la misma hora no marcarian la fila.
        p.Version++;
        _db.PtParametroCambios.Add(new PtParametroCambio
        {
            TenantId = p.TenantId,
            ParametroAnioId = p.Id,
            Ciclo = p.Ciclo,
            EsEdicion = edicion,
            UserId = yo.UserId,
            UserNombre = yo.Nombre,
            Fecha = ahora,
            Texto = texto,
        });
    }

    private async Task<PtResult> GuardarAsync(string mensaje, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return PtResult.Bien(mensaje);
        }
        catch (DbUpdateConcurrencyException) { return PtResult.Mal(Recargar); }
    }

    public static string RolTexto(PtRol? rol) => rol switch
    {
        PtRol.Metodologia => "metodolog\u00eda",
        PtRol.Gerente => "gerente",
        PtRol.Socio => "socio",
        PtRol.Documentador => "documentador",
        PtRol.Calidad => "calidad",
        _ => "alguien sin rol en Precios de Transferencia",
    };

    private DateOnly Hoy() => _reloj.Hoy();

    private static string? Clip(string? s, int max)
    {
        var t = s?.Trim();
        if (string.IsNullOrEmpty(t)) { return null; }
        return t.Length > max ? t[..max] : t;
    }
}
