using System.Globalization;
using Ecorex.Application.Common;
using Ecorex.Application.Directorio;
using Ecorex.Domain.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Clientes y encargos de la firma (ADR-0266): alta con el asistente, sujecion, vinculados, matriz de operaciones, alcance
/// contratado y bitacora. Reglas RN-PT-01, 10 a 18 y 30 a 32. Tenant-scoped por el filtro global.
/// </summary>
public partial interface IPtEncargosService
{
    Task<PtYoDto> YoAsync(CancellationToken ct = default);
    DateOnly Hoy();
    /// <summary>Anos con parametros, del mas viejo al mas nuevo.</summary>
    Task<IReadOnlyList<PtReglas>> ReglasAsync(CancellationToken ct = default);
    /// <summary>Personas con rol de PT.</summary>
    Task<IReadOnlyList<PtMiembroDto>> EquipoAsync(CancellationToken ct = default);

    Task<IReadOnlyList<PtEncargoRowDto>> ListarAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PtClienteRowDto>> ClientesAsync(CancellationToken ct = default);
    Task<PtEncargoFichaDto?> FichaAsync(Guid id, CancellationToken ct = default);
    Task<PtEquipoDto> EquipoYSuplenciasAsync(CancellationToken ct = default);
    /// <summary>Un socio delega su aprobacion de la emision en otro socio, por fechas.</summary>
    Task<PtResult> RegistrarSuplenciaAsync(Guid? suplenteId, DateOnly? desde, DateOnly? hasta, string? motivo, CancellationToken ct = default);
    Task<PtResult> RevocarSuplenciaAsync(Guid id, long version, CancellationToken ct = default);

    /// <summary>Error del NIT para un encargo nuevo (formato, digito de verificacion, cliente o encargo repetido); null si sirve.</summary>
    Task<string?> ValidarNitAsync(Guid? clienteId, string? nit, string? dv, int anioGravable, CancellationToken ct = default);
    Task<PtCrearResult> CrearAsync(PtNuevoEncargo n, CancellationToken ct = default);

    /// <summary>campo: patrimonio, ingresos, consolidados, matriz, grupo o rolCbc.</summary>
    Task<PtResult> GuardarCifraAsync(Guid id, long version, string campo, string? valor, CancellationToken ct = default);
    Task<PtResult> CambiarAlcanceAsync(Guid id, long version, PtObligacion obligacion, bool contratada, CancellationToken ct = default);
    Task<PtResult> AsignarAsync(Guid id, long version, PtRol rol, Guid? tenantUserId, CancellationToken ct = default);
    Task<PtResult> RecalcularAsync(Guid id, long version, CancellationToken ct = default);
    /// <summary>Un encargo activado toma la opcion de sujecion que hoy tiene el ano. Solo el gerente y con motivo.</summary>
    Task<PtResult> AplicarOpcionAsync(Guid id, long version, string? motivo, CancellationToken ct = default);

    Task<PtResult> AgregarVinculadoAsync(Guid id, long version, CancellationToken ct = default);
    /// <summary>campo: nombre, pais, tipo, taxId, ciudad, persona, apellido1, apellido2, nombre1 o nombre2.</summary>
    Task<PtResult> GuardarVinculadoAsync(Guid id, long version, Guid vinculadoId, string campo, string? valor, CancellationToken ct = default);
    Task<PtResult> QuitarVinculadoAsync(Guid id, long version, Guid vinculadoId, CancellationToken ct = default);
    /// <summary>Une dos vinculados con el mismo Tax ID: las operaciones pasan al que queda y el otro se conserva borrado.</summary>
    Task<PtResult> UnirVinculadosAsync(Guid id, long version, Guid quedaId, Guid sobraId, CancellationToken ct = default);
    Task<PtResult> AgregarDireccionAsync(Guid id, long version, Guid vinculadoId, string? direccion, string? fuente, CancellationToken ct = default);

    Task<PtResult> AgregarOperacionAsync(Guid id, long version, CancellationToken ct = default);
    /// <summary>campo: tipo, vinculado, monto, principal, saldo, tasa, metodo, pli, deducible o naturaleza.</summary>
    Task<PtResult> GuardarOperacionAsync(Guid id, long version, Guid operacionId, string campo, string? valor, CancellationToken ct = default);
    Task<PtResult> QuitarOperacionAsync(Guid id, long version, Guid operacionId, CancellationToken ct = default);

    /// <summary>Todas las programaciones de los encargos, en el orden en que disparan.</summary>
    Task<IReadOnlyList<PtProgramaRowDto>> ProgramadorAsync(CancellationToken ct = default);
    /// <summary>Pasos del flujo: si ya salio, los de su tarea; si no, los del flujo vigente.</summary>
    Task<IReadOnlyList<PtPasoDto>> PasosAsync(Guid programacionId, CancellationToken ct = default);
    /// <summary>Vencimientos, disparos y avisos entre dos fechas.</summary>
    Task<IReadOnlyList<PtEventoDto>> CalendarioAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
    Task<PtActivacionDto?> PropuestaActivacionAsync(Guid id, CancellationToken ct = default);
    /// <summary>Activa el encargo y crea las tareas de los flujos que ya llegaron a su fecha.</summary>
    Task<PtResult> ActivarAsync(Guid id, long version, DateOnly? limite, CancellationToken ct = default);
    /// <summary>Si no es gerente ni socio, responde que no y deja el intento en la bitacora.</summary>
    Task<PtResult> PuedeCambiarLimiteAsync(Guid id, CancellationToken ct = default);
    Task<PtResult> CambiarLimiteAsync(Guid id, long version, DateOnly? fecha, string? motivo, CancellationToken ct = default);
    Task<PtResult> GuardarProgramacionAsync(Guid id, long version, PtObligacion obligacion, int diasAntes, Guid? responsableId, CancellationToken ct = default);
    Task<PtResult> PausarProgramacionAsync(Guid id, long version, PtObligacion obligacion, bool activa, CancellationToken ct = default);
    Task<PtResult> OmitirProgramacionAsync(Guid id, long version, PtObligacion obligacion, string? motivo, CancellationToken ct = default);
    /// <summary>Repetirlo no crea otra tarea.</summary>
    Task<PtResult> DispararProgramacionAsync(Guid programacionId, CancellationToken ct = default);
    /// <summary>Corre ahora el proceso diario de la empresa.</summary>
    Task<PtResult> RevisarVencidasAsync(CancellationToken ct = default);
    /// <summary>Encargo nuevo en otro ano con la configuracion de este, sin su contenido (RN-PT-99).</summary>
    Task<PtCrearResult> CopiarAsync(Guid id, int anioGravable, CancellationToken ct = default);
}

public sealed partial class PtEncargosService(IApplicationDbContext db, ITenantContext tenant, IPtParametrosService parametros, ITerceroService terceros, IPtReloj reloj, IPtDisparador disparador,
    IFileStorageService archivos, IPtFlujos flujos, IQuotePdfRenderer pdf, IPtIa ia)
    : IPtEncargosService
{
    private const string Recargar = "Otra persona modific\u00f3 este encargo. Se recarg\u00f3 la ficha: revise y repita el cambio.";
    private const decimal MaxPesos = 100_000_000_000_000_000m;
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");
    private static readonly PtRol[] Gestion = [PtRol.Gerente, PtRol.Socio];
    private static readonly PtRol[] Captura = [PtRol.Documentador, PtRol.Gerente];

    // ============================================== Lectura ==============================================

    public Task<PtYoDto> YoAsync(CancellationToken ct = default) => parametros.YoAsync(ct);

    public DateOnly Hoy() => reloj.Hoy();

    public Task<IReadOnlyList<PtReglas>> ReglasAsync(CancellationToken ct = default) => PtReglas.TodasAsync(db, ct);

    public async Task<IReadOnlyList<PtMiembroDto>> EquipoAsync(CancellationToken ct = default)
        => (await parametros.MiembrosAsync(ct)).Where(m => m.Rol is not null).ToList();

    public async Task<IReadOnlyList<PtEncargoRowDto>> ListarAsync(CancellationToken ct = default)
    {
        var reglas = (await ReglasAsync(ct)).ToDictionary(r => r.AnioGravable);
        var obl = (await db.PtEncargoObligaciones.AsNoTracking().ToListAsync(ct)).ToLookup(o => o.EncargoId);
        var vinc = (await db.PtEncargoVinculados.AsNoTracking().Select(v => new { v.EncargoId, v.Pais }).ToListAsync(ct)).ToLookup(v => v.EncargoId, v => v.Pais);
        var ops = await db.PtEncargoOperaciones.AsNoTracking().GroupBy(o => o.EncargoId).Select(g => new { g.Key, Total = g.Sum(o => o.Monto) }).ToDictionaryAsync(g => g.Key, g => g.Total, ct);
        var filas = await db.PtEncargos.AsNoTracking().Select(e => new
        {
            e.Id,
            e.Codigo,
            e.ClienteId,
            Cliente = e.Cliente!.Tercero!.Nombre,
            e.Cliente.Nit,
            e.AnioGravable,
            e.Estado,
            e.Patrimonio,
            e.Ingresos,
            e.XmlRechazadoEn,
            Gerente = e.Gerente == null ? null : e.Gerente.PlatformUser!.DisplayName ?? e.Gerente.Email,
            Socio = e.Socio == null ? null : e.Socio.PlatformUser!.DisplayName ?? e.Socio.Email,
        }).ToListAsync(ct);
        var reaprobar = (await db.PtCompuertaEventos.AsNoTracking().Where(v => v.Compuerta == PtCompuerta.ARR).Select(v => new { v.EncargoId, v.Orden, v.Accion }).ToListAsync(ct))
            .GroupBy(v => v.EncargoId).Where(g => g.MaxBy(v => v.Orden)!.Accion == PtCompuertaAccion.RequiereReaprobacion).Select(g => g.Key).ToHashSet();
        var hoy = reloj.Hoy();
        var vencidos = await PtSemaforo.VencidosAsync(db, reglas, hoy, null, ct);
        return filas.Select(e =>
        {
            var r = reglas.GetValueOrDefault(e.AnioGravable);
            var os = Obligaciones(obl[e.Id]);
            return new PtEncargoRowDto(e.Id, e.Codigo, e.ClienteId, e.Cliente, e.Nit, e.AnioGravable, e.Estado, os,
                os.FirstOrDefault(o => o.Obligacion == PtObligacion.DI)?.Vence, r?.Ordinal(e.Nit), ops.GetValueOrDefault(e.Id), vinc[e.Id].Count(),
                r is not null && vinc[e.Id].Any(r.EsJnc), r?.EnUvt(e.Patrimonio) ?? 0, r?.EnUvt(e.Ingresos) ?? 0, e.Gerente, e.Socio)
            {
                Semaforo = Semaforo(e.Id, e.Estado, os, r, vencidos, hoy, e.XmlRechazadoEn),
                Reaprobar = reaprobar.Contains(e.Id) && !PtEncargoTextos.Terminado(e.Estado),
            };
        }).OrderBy(e => e.Vence ?? DateOnly.MaxValue).ThenBy(e => e.Codigo, StringComparer.Ordinal).ToList();
    }

    private static PtSemaforoDto Semaforo(Guid id, PtEncargoEstado estado, IReadOnlyList<PtObligacionDto> os, PtReglas? r, ILookup<Guid, PtVencidoDto> vencidos, DateOnly hoy, DateTimeOffset? rechazado)
        => r is null ? new(PtColor.Amarillo, "Sin par\u00e1metros del a\u00f1o", null, []) : PtSemaforo.Calcular(estado, Primera(os), hoy, r, vencidos[id].ToList(), VenceXml(os, rechazado));

    private static DateOnly? VenceXml(IEnumerable<PtObligacionDto> os, DateTimeOffset? rechazado) => rechazado is null ? null : os.FirstOrDefault(o => o.Obligacion == PtObligacion.DI && !PtEncargoTextos.Lista(o.Estado))?.Vence;

    public async Task<IReadOnlyList<PtClienteRowDto>> ClientesAsync(CancellationToken ct = default)
    {
        var encargos = (await ListarAsync(ct)).ToLookup(e => e.ClienteId);
        var filas = await db.PtClientes.AsNoTracking()
            .Select(c => new { c.Id, c.Tercero!.Nombre, c.Nit, c.Actividad, c.Tercero.Ciudad, Contacto = c.AdminCorreo ?? c.Tercero.Email }).ToListAsync(ct);
        return filas.OrderBy(c => c.Nombre, StringComparer.Create(Co, true)).Select(c => new PtClienteRowDto(c.Id, c.Nombre, c.Nit, c.Actividad, c.Ciudad, c.Contacto,
            encargos[c.Id].OrderByDescending(e => e.AnioGravable).Select(e => new PtClienteEncargoDto(e.Id, e.Codigo, e.AnioGravable, e.Estado, e.Vence, e.Obligaciones)).ToList())).ToList();
    }

    public async Task<PtEncargoFichaDto?> FichaAsync(Guid id, CancellationToken ct = default)
    {
        var e = await db.PtEncargos.AsNoTracking().Include(x => x.Cliente).ThenInclude(c => c!.Tercero).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable) is not { } reglas) { return null; }
        e.Obligaciones = await db.PtEncargoObligaciones.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        e.Vinculados = await db.PtEncargoVinculados.AsNoTracking().Where(x => x.EncargoId == id).OrderBy(x => x.Orden).ThenBy(x => x.Id).ToListAsync(ct);
        e.Operaciones = await db.PtEncargoOperaciones.AsNoTracking().Where(x => x.EncargoId == id).OrderBy(x => x.Orden).ThenBy(x => x.Id).ToListAsync(ct);
        var idsV = e.Vinculados.Select(v => v.Id).ToList();
        var dirs = (await db.PtVinculadoDirecciones.AsNoTracking().Where(d => idsV.Contains(d.VinculadoId)).OrderBy(d => d.Id).ToListAsync(ct)).ToLookup(d => d.VinculadoId);
        var progs = await db.PtEncargoProgramaciones.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        var bit = await db.PtEncargoBitacora.AsNoTracking().Where(x => x.EncargoId == id).OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Fecha).ThenByDescending(x => x.Id).ToListAsync(ct);
        var limites = await db.PtEncargoLimites.AsNoTracking().Where(x => x.EncargoId == id).OrderByDescending(x => x.Fecha).ToListAsync(ct);
        var avisos = await db.PtEncargoAvisos.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        var formularios = await db.PtFormularios.AsNoTracking().Where(x => x.EncargoId == id && (x.Clave == PtForm.F1 || x.Clave == PtForm.MAT)).ToListAsync(ct);
        var hoja = await db.PtEncargoCifras.AsNoTracking().Where(x => x.EncargoId == id).ToListAsync(ct);
        var cerradas = await CerradasAsync(progs.Select(p => p.TaskItemId), ct);
        var pasos = await PasosAsync(progs, ct);
        var personas = (await parametros.MiembrosAsync(ct)).ToDictionary(m => m.TenantUserId, m => m.Nombre);
        string? Nombre(Guid? u) => u is Guid g ? personas.GetValueOrDefault(g, "Usuario inactivo") : null;

        var vencidos = await PtSemaforo.VencidosAsync(db, new Dictionary<int, PtReglas> { [e.AnioGravable] = reglas }, reloj.Hoy(), id, ct);
        var obligaciones = Obligaciones(e.Obligaciones);
        var derivados = await DerivadosAsync(db, id, ct);
        var escribieron = await db.PtDocumentoTextos.AsNoTracking().Where(t => t.Seccion!.EncargoId == id).Select(t => t.Por).Distinct().OrderBy(n => n).ToListAsync(ct);
        var revisaron = await db.PtRevisionesCalidad.AsNoTracking().Where(q => q.EncargoId == id).Select(q => q.Por).Distinct().OrderBy(n => n).ToListAsync(ct);
        var noAplica = new Dictionary<PtObligacion, PtNoAplicaDto>();
        foreach (var o in e.Obligaciones.Where(o => o.NaPedidaEn is not null)) { noAplica[o.Obligacion] = new(o.NaMotivo!, await NombreRiAsync(o.NaArchivoId, ct), o.NaPedidaPor!, o.NaPedidaEn, o.NaAprobadaPor, o.NaAprobadaEn); }
        var hoy = PtSujecion.Calcular(PtRecalculo.Cifras(e), reglas.TopesDe(e));
        return new PtEncargoFichaDto(e.Id, e.Version, e.Codigo, e.Cliente!.Tercero!.Nombre, e.Cliente.Nit, e.Cliente.Tercero.Ciudad, e.AnioGravable, e.Estado,
            e.Patrimonio, e.Ingresos, e.GrupoMultinacional, e.RolCbc, e.IngresosConsolidados, e.Matriz, reglas, obligaciones,
            hoy.Tipos,
            e.Vinculados.Select(v => new PtVinculadoDto(v.Id, v.Nombre, v.Pais, v.TipoVinculacion, v.TaxId, v.Ciudad, reglas.EsJnc(v.Pais),
                dirs[v.Id].Select(d => new PtDireccionDto(d.Direccion, d.Fuente)).Prepend(new PtDireccionDto(DireccionFicha(v), "Ficha del vinculado")).ToList(),
                ClaveTaxId(v.TaxId) is string k ? e.Vinculados.TakeWhile(x => x.Id != v.Id).FirstOrDefault(x => ClaveTaxId(x.TaxId) == k)?.Id : null)
            {
                SinIdMotivo = Pt1125.DeclaradoSinId(v) ? v.SinIdMotivo : null,
                SinIdNumero = v.SinIdNumero,
                Persona = v.Persona ?? PtPersona.Juridica,
                PrimerApellido = v.PrimerApellido,
                SegundoApellido = v.SegundoApellido,
                PrimerNombre = v.PrimerNombre,
                OtrosNombres = v.OtrosNombres,
            }).ToList(),
            e.Operaciones.Select(o => new PtOperacionDto(o.Id, o.Tipo, o.VinculadoId, o.Monto, o.Principal, o.Tasa, o.Metodo, o.Pli, o.Deducible) { Saldo = o.Saldo, Naturaleza = o.Naturaleza }).ToList(),
            progs.Where(p => obligaciones.Any(o => o.Obligacion == p.Obligacion && o.Aplica)).OrderBy(p => p.Obligacion)
                .Select(p => ToDto(p, obligaciones.First(o => o.Obligacion == p.Obligacion).Vence, e.Estado, Nombre(p.ResponsableId), cerradas, p.TaskItemId is Guid t ? pasos[t].ToList() : [])).ToList(),
            [
                new(PtRol.Gerente, e.GerenteId, Nombre(e.GerenteId)), new(PtRol.Socio, e.SocioId, Nombre(e.SocioId)),
                new(PtRol.Documentador, e.DocumentadorId, Nombre(e.DocumentadorId)) { Actuaron = escribieron.Where(n => n != Nombre(e.DocumentadorId)).ToList() },
                new(PtRol.Calidad, e.CalidadId, Nombre(e.CalidadId)) { Actuaron = revisaron.Where(n => n != Nombre(e.CalidadId)).ToList() },
            ],
            bit.Select(b => new PtBitacoraDto(b.Texto, b.UserNombre, b.Rol, b.Fecha)).ToList())
        {
            Semaforo = PtSemaforo.Calcular(e.Estado, Primera(obligaciones), reloj.Hoy(), reglas, vencidos[id].ToList(), VenceXml(obligaciones, e.XmlRechazadoEn)),
            NoAplica = noAplica,
            Lateral = Lateral(e, reglas),
            Derivados = derivados,
            Derivado = e.Derivado,
            SoloObligacion = e.SoloObligacion,
            Situacion = e.Situacion,
            Notificado = e.Notificado,
            Plazo = e.Plazo,
            Origen = e.OrigenId is Guid g ? (g, await db.PtEncargos.AsNoTracking().Where(x => x.Id == g).Select(x => x.Codigo).FirstAsync(ct)) : null,
            LimiteInsumos = e.LimiteInsumos,
            ActivadoEn = e.ActivadoEn,
            ActivadoPor = e.ActivadoPor,
            Limites = limites.Select(l => new PtLimiteDto(l.Anterior, l.Nueva, l.Motivo, l.UserNombre, l.Fecha)).ToList(),
            Avisos = Avisos(avisos, obligaciones, reglas, reloj.Hoy()),
            Alertas = PtMatrizReglas.Validar(PtMatrizReglas.Filas(e), PtMatrizReglas.Cruce(formularios, hoja), delCliente: false, reglas.Control(e)),
            FaltaFirme = new[] { PtForm.F1, PtForm.MAT }.Where(k => !formularios.Any(x => x.Clave == k && x.Estado == PtFormEstado.Aceptado)).ToList(),
            FaltaArr = await FaltaArrAsync(e, ct),
            Reaprobar = !PtEncargoTextos.Terminado(e.Estado) && await db.PtCompuertaEventos.AsNoTracking().Where(x => x.EncargoId == e.Id && x.Compuerta == PtCompuerta.ARR)
                .OrderByDescending(x => x.Orden).Select(x => (PtCompuertaAccion?)x.Accion).FirstOrDefaultAsync(ct) == PtCompuertaAccion.RequiereReaprobacion,
            Criterio = reglas.TopesDe(e).Criterio,
            OpcionPorAplicar = reglas.Aprobado ? PtRecalculo.OpcionPorAplicar(e, reglas) : [],
            CambiosTrasCierre = PtEncargoTextos.SoloLectura(e.Estado) ? Cambios(e, hoy, reglas) : [],
        };
    }

    private async Task<string?> FaltaArrAsync(PtEncargo e, CancellationToken ct)
    {
        if (e.Estado is not (PtEncargoEstado.Activo or PtEncargoEstado.EnRecoleccion or PtEncargoEstado.EnValidacion)) { return null; }
        var yo = await YoAsync(ct);
        if (yo.Rol != PtRol.Socio) { return null; }
        // La suplencia cubre la emision, no esta compuerta: la decide el socio del encargo.
        if (e.SocioId is null) { return "Asigne primero el socio del encargo"; }
        if (await MiIdAsync(yo, ct) != e.SocioId) { return "La decide el socio de este encargo"; }
        return (await PtInsumos.CargarAsync(db, e.Id, false, ct))?.FaltaArr();
    }

    /// <summary>Un encargo cerrado conserva lo que se calculo al entregarlo. Aqui se dice que daria distinto con los parametros vigentes.</summary>
    private static List<string> Cambios(PtEncargo e, PtSujecionResultado hoy, PtReglas reglas)
    {
        var r = new List<string>();
        foreach (var o in e.Obligaciones.Where(o => e.SoloObligacion is null && !PtRecalculo.Fuera(e, o.Obligacion)).OrderBy(o => o.Obligacion))
        {
            var nombre = PtObligaciones.Nombre(o.Obligacion);
            var exigida = hoy.De(o.Obligacion).Aplica;
            var presenta = o.Obligacion == PtObligacion.CBC && hoy.PresentaPaisPorPais;
            if (exigida != o.Exigida) { r.Add($"{nombre}: {(exigida ? "hoy la exigir\u00eda la ley" : "hoy la ley no la exigir\u00eda")}"); }
            else if (presenta != o.Presenta) { r.Add($"{nombre}: {(presenta ? "hoy presentar\u00eda el informe, no solo notificar\u00eda" : "hoy solo notificar\u00eda")}"); }
            var vence = reglas.Vence(o.Obligacion, e.Cliente!.Nit, presenta);
            if ((o.Aplica || exigida) && vence != o.Vence) { r.Add($"{nombre}: el vencimiento ser\u00eda {vence:dd/MM/yyyy}, no {o.Vence:dd/MM/yyyy}"); }
        }
        return r;
    }

    private static List<PtObligacionDto> Obligaciones(IEnumerable<PtEncargoObligacion> xs) => xs.OrderBy(o => o.Obligacion)
        .Select(o => new PtObligacionDto(o.Obligacion, o.Exigida, o.Contratada, o.Presenta, o.Estado, o.Regla, o.Motivo, o.Cifra, o.Fuente, o.Vence)).ToList();

    private static string DireccionFicha(PtEncargoVinculado v) => string.IsNullOrWhiteSpace(v.Ciudad) ? v.Pais : $"{v.Ciudad}, {v.Pais}";

    internal static string? ClaveTaxId(string? taxId)
    {
        var s = string.Concat((taxId ?? string.Empty).Where(char.IsLetterOrDigit)).ToUpperInvariant();
        return s.Length == 0 ? null : s;
    }

    // ============================================== Alta ==============================================

    public async Task<string?> ValidarNitAsync(Guid? clienteId, string? nit, string? dv, int anioGravable, CancellationToken ct = default)
    {
        nit = nit?.Trim() ?? string.Empty;
        if (nit.Length is < 6 or > 10 || !nit.All(char.IsAsciiDigit)) { return "El NIT lleva solo d\u00edgitos (6 a 10), sin d\u00edgito de verificaci\u00f3n"; }
        var bueno = PtCalendario.DigitoVerificacion(nit)!.Value;
        if (dv?.Trim() != bueno.ToString(CultureInfo.InvariantCulture)) { return $"DV inv\u00e1lido: el m\u00f3dulo 11 da {bueno} (RN-PT-30)"; }
        var cliente = await db.PtClientes.AsNoTracking().FirstOrDefaultAsync(c => c.Nit == nit, ct);
        if (clienteId is null && cliente is not null) { return "Ya existe un cliente con este NIT: el\u00edjalo en la lista"; }
        if (clienteId is Guid id && cliente?.Id != id) { return "El NIT no corresponde al cliente elegido"; }
        return cliente is not null && await db.PtEncargos.AnyAsync(e => e.ClienteId == cliente.Id && e.AnioGravable == anioGravable && e.NumeroCorreccion == 0, ct)
            ? $"Ya hay un encargo para este NIT y AG {anioGravable}" : null;
    }

    public async Task<PtCrearResult> CrearAsync(PtNuevoEncargo n, CancellationToken ct = default)
    {
        static PtCrearResult Mal(string m) => new(false, m);
        if (tenant.TenantId is not Guid tenantId) { return Mal("No hay empresa activa."); }
        var yo = await YoAsync(ct);
        if (!Puede(yo, Gestion)) { return Mal($"Solo el gerente o el socio crean encargos. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }

        var nit = n.Nit?.Trim() ?? string.Empty;
        if (await ValidarNitAsync(n.ClienteId, nit, n.Dv, n.AnioGravable, ct) is string errorNit) { return Mal(errorNit); }
        if (n.ClienteId is null && Clip(n.Nombre, 200) is null) { return Mal("Escriba la raz\u00f3n social"); }
        var reglas = (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == n.AnioGravable);
        if (reglas is not { Aprobado: true }) { return Mal(SinAprobar(n.AnioGravable)); }
        if (n.Patrimonio is <= 0 or > MaxPesos || n.Ingresos is <= 0 or > MaxPesos) { return Mal("Escriba el patrimonio y los ingresos del a\u00f1o"); }
        if (n.IngresosConsolidados is < 0 or > MaxPesos) { return Mal("Revise los ingresos consolidados del grupo"); }
        if (!Enum.IsDefined(n.RolCbc)) { return Mal("Rol desconocido."); }
        if (n.Vinculados.Count == 0) { return Mal("Registre al menos un vinculado"); }
        if (n.Vinculados.Any(v => Clip(v.Nombre, 200) is null || Clip(v.Pais, 120) is null || !PtEncargoTextos.Vinculaciones.ContainsKey(v.TipoVinculacion))) { return Mal("Complete el nombre, el pa\u00eds y el tipo de cada vinculado"); }
        if (n.Vinculados.Any(v => Clip(v.TaxId, 60) is null)) { return Mal("Todos los vinculados requieren Tax ID (RN-PT-31)"); }
        if (n.Operaciones.Count == 0 || n.Operaciones.Any(o => o.Monto is <= 0 or > MaxPesos)) { return Mal("Cada operaci\u00f3n necesita monto mayor que cero"); }
        if (n.Operaciones.Any(o => PtSujecion.Tipo(o.Tipo) is null || o.Vinculado < 0 || o.Vinculado >= n.Vinculados.Count)) { return Mal("Revise el tipo y el vinculado de cada operaci\u00f3n"); }
        if (n.Operaciones.Any(o => PtSujecion.Tipo(o.Tipo)!.EsPrestamo && !(o.Principal is > 0 and <= MaxPesos)))
        {
            return Mal("Un pr\u00e9stamo (tipos 13 y 42) necesita el principal: con \u00e9l se mide el tope (RN-PT-12)");
        }
        if (n.Programaciones.Any(p => p.DiasAntes is < 0 or > 365)) { return Mal("Los d\u00edas antes del vencimiento van de 0 a 365"); }
        var equipo = await EquipoAsync(ct);
        if (n.Programaciones.Any(p => p.ResponsableId is Guid u && equipo.All(m => m.TenantUserId != u))) { return Mal("El responsable de cada flujo debe tener un rol de Precios de Transferencia"); }

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var clienteId = n.ClienteId;
        if (clienteId is null)
        {
            var (terceroId, error) = await TerceroAsync(n, nit, ct);
            if (terceroId is not Guid t) { return Mal(error!); }
            var cliente = new PtCliente { TenantId = tenantId, TerceroId = t, Nit = nit, Actividad = Clip(n.Actividad, 200), AdminNombre = Clip(n.AdminNombre, 200), AdminCorreo = Clip(n.AdminCorreo, 200) };
            db.PtClientes.Add(cliente);
            clienteId = cliente.Id;
        }

        // Queda quien crea en su rol y, en los demas, la unica persona que lo tenga; si hay varias, se escoge en la ficha.
        var miId = await db.TenantUsers.AsNoTracking().Where(u => u.PlatformUserId == yo.UserId).Select(u => u.Id).FirstOrDefaultAsync(ct);
        Guid? De(PtRol r)
        {
            var con = equipo.Where(m => m.Rol == r).Select(m => m.TenantUserId).ToList();
            return con.Contains(miId) ? miId : con.Count == 1 ? con[0] : null;
        }
        var ahora = reloj.Ahora();
        var e = new PtEncargo
        {
            TenantId = tenantId,
            Codigo = await SiguienteCodigoAsync(n.AnioGravable, ct),
            ClienteId = clienteId.Value,
            AnioGravable = n.AnioGravable,
            Patrimonio = n.Patrimonio,
            Ingresos = n.Ingresos,
            GrupoMultinacional = n.GrupoMultinacional,
            RolCbc = n.GrupoMultinacional ? n.RolCbc : PtRolCbc.Notifica,
            IngresosConsolidados = n.IngresosConsolidados,
            Matriz = Clip(n.Matriz, 200),
            GerenteId = De(PtRol.Gerente),
            SocioId = De(PtRol.Socio),
            DocumentadorId = De(PtRol.Documentador),
            CalidadId = De(PtRol.Calidad),
        };
        db.PtEncargos.Add(e);
        var vincs = n.Vinculados.Select((v, i) => new PtEncargoVinculado
        {
            TenantId = tenantId,
            EncargoId = e.Id,
            Orden = i + 1,
            Nombre = Clip(v.Nombre, 200)!,
            Pais = Clip(v.Pais, 120)!,
            TipoVinculacion = v.TipoVinculacion,
            TaxId = Clip(v.TaxId, 60),
            Ciudad = Clip(v.Ciudad, 120),
        }).ToList();
        db.PtEncargoVinculados.AddRange(vincs);
        db.PtEncargoOperaciones.AddRange(n.Operaciones.Select((o, i) => new PtEncargoOperacion
        {
            TenantId = tenantId,
            EncargoId = e.Id,
            VinculadoId = vincs[o.Vinculado].Id,
            Orden = i + 1,
            Tipo = o.Tipo,
            Monto = o.Monto,
            Principal = PtSujecion.Tipo(o.Tipo)!.EsPrestamo ? o.Principal : null,
            Metodo = o.Metodo,
            Pli = o.Pli,
        }));
        foreach (var o in PtObligaciones.Todas)
        {
            db.PtEncargoObligaciones.Add(new PtEncargoObligacion { TenantId = tenantId, EncargoId = e.Id, Obligacion = o, Contratada = n.Contratadas.Contains(o) });
        }
        PtRecalculo.Aplicar(db, e, nit, reglas, ahora);
        foreach (var p in n.Programaciones)
        {
            if (e.Programaciones.FirstOrDefault(x => x.Obligacion == p.Obligacion) is not { } fila) { continue; }
            fila.DiasAntes = p.DiasAntes;
            fila.Activa = p.Activa;
            fila.ResponsableId = p.ResponsableId ?? fila.ResponsableId;
        }
        PtRecalculo.Anotar(db, e, yo, ahora, "Encargo creado en Borrador desde el asistente: " + ListaAlcance(e));
        try
        {
            await db.SaveChangesAsync(ct);
            if (tx is not null) { await tx.CommitAsync(ct); }
        }
        catch (DbUpdateException) { return Mal("No se pudo crear: otra persona acaba de crear un encargo o un cliente con los mismos datos. Intente de nuevo."); }
        return new PtCrearResult(true, $"Encargo {e.Codigo} creado en Borrador \u00b7 {e.Programaciones.Count} programaci\u00f3n(es) \u00b7 el socio debe activarlo", e.Id, e.Codigo);
    }

    /// <summary>Usa el tercero del Directorio con ese NIT; si no existe, lo crea por el alta normal del Directorio.</summary>
    private async Task<(Guid? Id, string? Error)> TerceroAsync(PtNuevoEncargo n, string nit, CancellationToken ct)
    {
        var conDv = nit + PtCalendario.DigitoVerificacion(nit);
        var existente = await db.Terceros.AsNoTracking().Where(t => t.IdTipo == TerceroIdTipo.Nit && t.IdValor != null)
            .Select(t => new { t.Id, Num = t.IdValor!.Replace(".", "").Replace("-", "").Replace(" ", "") })
            .Where(t => t.Num == nit || t.Num == conDv).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
        if (existente is not null) { return (existente, null); }
        var r = await terceros.CreateAsync(new SaveTerceroRequest(Clip(n.Nombre, 200)!.ToUpper(Co), TerceroTipo.Empresa, TerceroPerfil.Cliente,
            Ciudad: Clip(n.Ciudad, 120), IdTipo: TerceroIdTipo.Nit, IdValor: PtEncargoTextos.NitConDv(nit), Email: Clip(n.AdminCorreo, 200)), ct);
        return r.IsOk ? (r.Value!.Id, null) : (null, r.Error ?? "No se pudo crear el cliente en el Directorio");
    }

    private async Task<string> SiguienteCodigoAsync(int ag, CancellationToken ct)
    {
        var codigos = await db.PtEncargos.AsNoTracking().Select(e => e.Codigo).ToListAsync(ct);
        var max = codigos.Select(c => int.TryParse(c[(c.LastIndexOf('-') + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : 0).DefaultIfEmpty().Max();
        return $"ENC-{ag % 100:00}-{max + 1:000}";
    }

    // ============================================== Cifras, alcance y equipo ==============================================

    public async Task<PtResult> GuardarCifraAsync(Guid id, long version, string campo, string? valor, CancellationToken ct = default)
    {
        if (campo == "matriz") { return await GuardarGrupoAsync(id, version, campo, valor, ct); }
        PtCifra? clave = campo switch { "patrimonio" => PtCifra.Patrimonio, "ingresos" => PtCifra.Ingresos, _ => null };
        var fila = clave is null ? null : await db.PtEncargoCifras.FirstOrDefaultAsync(x => x.EncargoId == id && x.Clave == clave, ct);
        return await EditarAsync(id, version, Gestion, "Solo el gerente o el socio cambian las cifras y el grupo", true, (e, _) =>
        {
            switch (campo)
            {
                case "grupo":
                    var g = valor == "true";
                    if (g == e.GrupoMultinacional) { return Cambio.Nada; }
                    e.GrupoMultinacional = g;
                    if (!g) { e.RolCbc = PtRolCbc.Notifica; }
                    return Cambio.Con(g ? "La entidad pertenece a un grupo multinacional" : "La entidad no pertenece a un grupo multinacional");
                case "rolCbc":
                    if (!Enum.TryParse<PtRolCbc>(valor, out var rol) || !Enum.IsDefined(rol)) { return Cambio.Mal("Rol desconocido."); }
                    if (!e.GrupoMultinacional) { return Cambio.Mal("Marque primero que pertenece a un grupo multinacional"); }
                    if (rol == e.RolCbc) { return Cambio.Nada; }
                    e.RolCbc = rol;
                    return Cambio.Con($"Pa\u00eds por pa\u00eds, rol en el grupo: {PtEncargoTextos.RolCbc(rol)} (RN-PT-15)");
            }
            if (!TryPesos(valor, out var n)) { return Cambio.Mal("Escriba un valor en pesos, sin decimales"); }
            var (nombre, antes) = campo switch
            {
                "patrimonio" => ("Patrimonio bruto", e.Patrimonio),
                "ingresos" => ("Ingresos brutos", e.Ingresos),
                "consolidados" => ("Ingresos consolidados del grupo", e.IngresosConsolidados),
                _ => (string.Empty, 0m),
            };
            if (nombre.Length == 0) { return Cambio.Mal("Campo desconocido."); }
            if (n == 0 && campo != "consolidados") { return Cambio.Mal($"{nombre}: debe ser mayor que cero"); }
            if (n == antes) { return Cambio.Nada; }
            if (clave is PtCifra k) { fila = PtPaquetes.PonerCifra(db, e, fila, k, n, FuenteFirma, null); } else { e.IngresosConsolidados = n; }
            return Cambio.Con($"{nombre}: {Pesos(antes)} -> {Pesos(n)}");
        }, ct, alGuardar: (_, yo) => { if (clave is not null && fila is not null) { Firmar(fila, yo); } });
    }

    public Task<PtResult> CambiarAlcanceAsync(Guid id, long version, PtObligacion obligacion, bool contratada, CancellationToken ct = default)
        => EditarAsync(id, version, Gestion, "Solo el gerente o el socio cambian el alcance contratado", true, (e, _) =>
        {
            var o = e.Obligaciones.FirstOrDefault(x => x.Obligacion == obligacion);
            if (o is null) { return Cambio.Mal("Obligaci\u00f3n desconocida."); }
            if (!contratada && o.Exigida) { return Cambio.Mal($"{PtObligaciones.Nombre(obligacion)}: lo exige la ley, no se puede quitar del alcance"); }
            if (o.Contratada == contratada) { return Cambio.Nada; }
            if (contratada && PtRecalculo.Fuera(e, obligacion)) { return Cambio.Mal(e.SoloObligacion is null ? "El socio aprob\u00f3 que no aplica: primero debe revertirlo (RN-PT-108)" : "Este encargo se abri\u00f3 por una sola obligaci\u00f3n"); }
            if (!contratada && PtEncargoTextos.Lista(o.Estado)) { return Cambio.Mal("Esa obligaci\u00f3n ya se present\u00f3"); }
            o.Contratada = contratada;
            var alerta = contratada && !o.Exigida ? ". La sujeci\u00f3n calculada no lo exige: alerta al gerente (RN-PT-17)" : string.Empty;
            return Cambio.Con($"Alcance contratado: {PtObligaciones.Corto(obligacion)} {(contratada ? "agregado" : "retirado")}{alerta}");
        }, ct);

    public async Task<PtResult> AsignarAsync(Guid id, long version, PtRol rol, Guid? tenantUserId, CancellationToken ct = default)
    {
        var persona = tenantUserId is Guid u ? (await EquipoAsync(ct)).FirstOrDefault(m => m.TenantUserId == u) : null;
        if (tenantUserId is not null && persona?.Rol != rol) { return PtResult.Mal($"Esa persona no tiene el rol de {PtParametrosService.RolTexto(rol)}"); }
        return await EditarAsync(id, version, Gestion, "Solo el gerente o el socio asignan el equipo", false, (e, _) =>
        {
            Guid? antes;
            switch (rol)
            {
                case PtRol.Gerente: antes = e.GerenteId; e.GerenteId = tenantUserId; break;
                case PtRol.Socio: antes = e.SocioId; e.SocioId = tenantUserId; break;
                case PtRol.Documentador: antes = e.DocumentadorId; e.DocumentadorId = tenantUserId; break;
                case PtRol.Calidad: antes = e.CalidadId; e.CalidadId = tenantUserId; break;
                default: return Cambio.Mal("Ese rol no se asigna por encargo");
            }
            if (antes == tenantUserId) { return Cambio.Nada; }
            foreach (var p in e.Programaciones.Where(p => p.ResponsableId is null || p.ResponsableId == antes))
            {
                var delDocumentador = p.Obligacion is PtObligacion.IL or PtObligacion.IM;
                if (rol == (delDocumentador ? PtRol.Documentador : PtRol.Gerente)) { p.ResponsableId = tenantUserId; }
            }
            var texto = PtParametrosService.RolTexto(rol);
            return Cambio.Con($"Equipo: {char.ToUpper(texto[0], Co)}{texto[1..]} = {persona?.Nombre ?? "sin asignar"}");
        }, ct);
    }

    public Task<PtResult> RecalcularAsync(Guid id, long version, CancellationToken ct = default)
        => EditarAsync(id, version, [.. Enum.GetValues<PtRol>()], "Necesita un rol de Precios de Transferencia", true,
            (e, _) => Cambio.Con($"Obligaciones recalculadas con los par\u00e1metros del AG {e.AnioGravable}"), ct);

    // ============================================== Vinculados ==============================================

    public Task<PtResult> AgregarVinculadoAsync(Guid id, long version, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            db.PtEncargoVinculados.Add(new PtEncargoVinculado
            {
                TenantId = e.TenantId,
                EncargoId = e.Id,
                Orden = Siguiente(e.Vinculados.Select(v => v.Orden)),
                Nombre = "Nuevo vinculado",
                Pais = "Estados Unidos",
                TipoVinculacion = 5,
            });
            return Cambio.Con("Vinculado agregado: complete su nombre, pa\u00eds y Tax ID");
        }, ct);

    public Task<PtResult> GuardarVinculadoAsync(Guid id, long version, Guid vinculadoId, string campo, string? valor, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, reglas) =>
        {
            var v = e.Vinculados.FirstOrDefault(x => x.Id == vinculadoId);
            if (v is null) { return Cambio.Mal("Vinculado no encontrado."); }
            var s = Clip(valor, campo switch { "nombre" => 200, "taxId" or "apellido1" or "apellido2" or "nombre1" or "nombre2" => 60, _ => 120 });
            string? antes;
            switch (campo)
            {
                case "nombre":
                    if (s is null) { return Cambio.Mal("Escriba el nombre del vinculado"); }
                    antes = v.Nombre; v.Nombre = s;
                    return antes == s ? Cambio.Nada : Cambio.Con($"Vinculado {antes}: nombre = {s}");
                case "pais":
                    if (s is null) { return Cambio.Mal("Escoja el pa\u00eds"); }
                    if (v.Pais == s) { return Cambio.Nada; }
                    v.Pais = s;
                    return Cambio.Con($"Vinculado {v.Nombre}: pa\u00eds = {s}" + (reglas.EsJnc(s) ? $" (jurisdicci\u00f3n no cooperante del AG {e.AnioGravable}, RN-PT-18)" : ""));
                case "tipo":
                    if (!int.TryParse(s, out var t) || !PtEncargoTextos.Vinculaciones.TryGetValue(t, out var nombre)) { return Cambio.Mal("Tipo de vinculaci\u00f3n desconocido"); }
                    if (v.TipoVinculacion == t) { return Cambio.Nada; }
                    v.TipoVinculacion = t;
                    if (t == 6) { QuitarSinId(v); } // una entidad de zona franca siempre tiene NIT
                    return Cambio.Con($"Vinculado {v.Nombre}: tipo = {t} {nombre}");
                case "taxId":
                    if (v.TaxId == s) { return Cambio.Nada; }
                    // Una entidad de zona franca se identifica con NIT colombiano: si trae DV, debe ser el correcto.
                    if (s is not null && v.TipoVinculacion == 6 && DvErrado(s) is string mal) { return Cambio.Mal(mal); }
                    v.TaxId = s;
                    if (s is not null) { QuitarSinId(v); }
                    return Cambio.Con($"Vinculado {v.Nombre}: Tax ID = {s ?? "sin dato"}");
                case "ciudad":
                    if (v.Ciudad == s) { return Cambio.Nada; }
                    v.Ciudad = s;
                    return Cambio.Con($"Vinculado {v.Nombre}: ciudad = {s ?? "sin dato"}");
                case "persona":
                    var natural = s == "2";
                    if (natural == (v.Persona == PtPersona.Natural)) { return Cambio.Nada; }
                    v.Persona = natural ? PtPersona.Natural : PtPersona.Juridica;
                    if (!natural) { (v.PrimerApellido, v.SegundoApellido, v.PrimerNombre, v.OtrosNombres) = (null, null, null, null); }
                    return Cambio.Con($"Vinculado {v.Nombre}: persona {(natural ? "natural" : "jur\u00eddica")}");
                case "apellido1" or "apellido2" or "nombre1" or "nombre2":
                    if (v.Persona != PtPersona.Natural) { return Cambio.Mal("Los apellidos y nombres son de las personas naturales"); }
                    antes = campo switch { "apellido1" => v.PrimerApellido, "apellido2" => v.SegundoApellido, "nombre1" => v.PrimerNombre, _ => v.OtrosNombres };
                    if (antes == s) { return Cambio.Nada; }
                    switch (campo) { case "apellido1": v.PrimerApellido = s; break; case "apellido2": v.SegundoApellido = s; break; case "nombre1": v.PrimerNombre = s; break; default: v.OtrosNombres = s; break; }
                    return Cambio.Con($"Vinculado {v.Nombre}: {campo switch { "apellido1" => "primer apellido", "apellido2" => "segundo apellido", "nombre1" => "primer nombre", _ => "otros nombres" }} = {s ?? "sin dato"}");
                default: return Cambio.Mal("Campo desconocido.");
            }
        }, ct);

    private static void QuitarSinId(PtEncargoVinculado v) => (v.SinIdMotivo, v.SinIdPor, v.SinIdEn, v.SinIdNumero) = (null, null, null, null);

    public Task<PtResult> QuitarVinculadoAsync(Guid id, long version, Guid vinculadoId, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            var v = e.Vinculados.FirstOrDefault(x => x.Id == vinculadoId);
            if (v is null) { return Cambio.Nada; }
            if (e.Operaciones.Any(o => o.VinculadoId == v.Id)) { return Cambio.Mal("No se puede quitar: tiene operaciones en la matriz"); }
            Borrar(v);
            return Cambio.Con($"Vinculado quitado: {v.Nombre}");
        }, ct);

    public Task<PtResult> UnirVinculadosAsync(Guid id, long version, Guid quedaId, Guid sobraId, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            var queda = e.Vinculados.FirstOrDefault(x => x.Id == quedaId);
            var sobra = e.Vinculados.FirstOrDefault(x => x.Id == sobraId);
            if (queda is null || sobra is null || quedaId == sobraId) { return Cambio.Mal("Vinculado no encontrado."); }
            if (ClaveTaxId(queda.TaxId) is not string k || k != ClaveTaxId(sobra.TaxId)) { return Cambio.Mal("Solo se unen vinculados con el mismo Tax ID, nunca por el nombre (RN-PT-47)"); }
            var ops = e.Operaciones.Where(o => o.VinculadoId == sobra.Id).ToList();
            foreach (var o in ops) { o.VinculadoId = queda.Id; }
            sobra.UnidoAId = queda.Id;
            Borrar(sobra);
            return Cambio.Con($"Vinculados unidos por Tax ID {queda.TaxId}: {sobra.Nombre} -> {queda.Nombre}; {ops.Count} operaci\u00f3n(es) reasignada(s). El registro original se conserva");
        }, ct);

    public Task<PtResult> AgregarDireccionAsync(Guid id, long version, Guid vinculadoId, string? direccion, string? fuente, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            var v = e.Vinculados.FirstOrDefault(x => x.Id == vinculadoId);
            if (v is null) { return Cambio.Mal("Vinculado no encontrado."); }
            if (Clip(direccion, 300) is not string d) { return Cambio.Mal("Escriba la direcci\u00f3n"); }
            if (Clip(fuente, 120) is not string f) { return Cambio.Mal("Escriba de d\u00f3nde sali\u00f3 la direcci\u00f3n"); }
            db.PtVinculadoDirecciones.Add(new PtVinculadoDireccion { TenantId = e.TenantId, VinculadoId = v.Id, Direccion = d, Fuente = f });
            var distinta = !string.Equals(d, DireccionFicha(v), StringComparison.OrdinalIgnoreCase);
            return Cambio.Con($"Vinculado {v.Nombre}: direcci\u00f3n seg\u00fan {f}: \"{d}\"" + (distinta ? ". No coincide con la ficha: alerta (RN-PT-32)" : " (coincide con la ficha)"));
        }, ct, calcula: false);

    // ============================================== Operaciones ==============================================

    public Task<PtResult> AgregarOperacionAsync(Guid id, long version, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            if (e.Vinculados.OrderBy(v => v.Orden).FirstOrDefault() is not { } v) { return Cambio.Mal("Primero registre un vinculado"); }
            db.PtEncargoOperaciones.Add(new PtEncargoOperacion { TenantId = e.TenantId, EncargoId = e.Id, VinculadoId = v.Id, Orden = Siguiente(e.Operaciones.Select(o => o.Orden)), Tipo = "36", Metodo = "TU", Pli = "MCG" });
            return Cambio.Con("Matriz: fila agregada");
        }, ct);

    public Task<PtResult> GuardarOperacionAsync(Guid id, long version, Guid operacionId, string campo, string? valor, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            var o = e.Operaciones.FirstOrDefault(x => x.Id == operacionId);
            if (o is null) { return Cambio.Mal("Operaci\u00f3n no encontrada."); }
            var tipo = PtSujecion.Tipo(o.Tipo)!;
            var fila = $"Matriz: {PtEncargoTextos.Tipo(o.Tipo)}, ";
            var s = Clip(valor, 60);
            switch (campo)
            {
                case "tipo":
                    if (PtSujecion.Tipo(s) is not { } nuevo) { return Cambio.Mal("Tipo de operaci\u00f3n desconocido"); }
                    if (nuevo == tipo) { return Cambio.Nada; }
                    o.Tipo = nuevo.Codigo;
                    if (!nuevo.EsPrestamo) { o.Principal = null; o.Saldo = null; o.Tasa = null; }
                    if (nuevo.Naturaleza == PtNaturaleza.NoReflejada) { o.Metodo = null; o.Pli = null; } else { o.Naturaleza = null; } // R1125-01 y 02
                    if (nuevo.Naturaleza != PtNaturaleza.Egreso) { o.Deducible = null; }
                    return Cambio.Con($"Matriz: tipo {tipo.Codigo} -> {PtEncargoTextos.Tipo(nuevo.Codigo)}");
                case "vinculado":
                    if (!Guid.TryParse(s, out var vid) || e.Vinculados.FirstOrDefault(v => v.Id == vid) is not { } vinc) { return Cambio.Mal("Vinculado no encontrado."); }
                    if (o.VinculadoId == vid) { return Cambio.Nada; }
                    o.VinculadoId = vid;
                    return Cambio.Con(fila + $"vinculado = {vinc.Nombre}");
                case "monto":
                    if (!TryPesos(s, out var monto)) { return Cambio.Mal("Escriba el monto en pesos, sin decimales"); }
                    if (o.Monto == monto) { return Cambio.Nada; }
                    o.Monto = monto;
                    return Cambio.Con(fila + $"monto = {Pesos(monto)}");
                case "principal":
                    if (!tipo.EsPrestamo) { return Cambio.Mal("El principal solo aplica a pr\u00e9stamos (tipos 13 y 42)"); }
                    decimal? principal = null;
                    if (s is not null) { if (!TryPesos(s, out var p)) { return Cambio.Mal("Escriba el principal en pesos, sin decimales"); } principal = p == 0 ? null : p; }
                    if (o.Principal == principal) { return Cambio.Nada; }
                    o.Principal = principal;
                    return Cambio.Con(fila + $"principal = {(principal is decimal pr ? Pesos(pr) : "sin dato")}");
                case "saldo":
                    if (!tipo.EsPrestamo) { return Cambio.Mal("El saldo solo aplica a pr\u00e9stamos (tipos 13 y 42)"); }
                    decimal? saldo = null; // cero es un saldo valido: el prestamo se pago en el ano
                    if (s is not null) { if (!TryPesos(s, out var sa)) { return Cambio.Mal("Escriba el saldo en pesos, sin decimales; si se pag\u00f3 todo, 0"); } saldo = sa; }
                    if (o.Saldo == saldo) { return Cambio.Nada; }
                    o.Saldo = saldo;
                    return Cambio.Con(fila + $"saldo a 31 de diciembre = {(saldo is decimal sd ? Pesos(sd) : "sin dato")}");
                case "naturaleza":
                    if (tipo.Naturaleza != PtNaturaleza.NoReflejada) { return Cambio.Mal("La casilla 64 solo aplica a los tipos 61 a 63"); }
                    int? nat = s switch { "1" => 1, "2" => 2, _ => null };
                    if (o.Naturaleza == nat) { return Cambio.Nada; }
                    o.Naturaleza = nat;
                    return Cambio.Con(fila + $"naturaleza = {nat switch { 1 => "cr\u00e9dito", 2 => "d\u00e9bito", _ => "sin dato" }}");
                case "tasa":
                    if (!tipo.EsPrestamo) { return Cambio.Mal("La tasa solo aplica a pr\u00e9stamos (tipos 13 y 42)"); }
                    decimal? tasa = null;
                    if (s is not null) { if (!PtCatalogo.TryPorcentaje(s, out var t) || t < 0 || t > 1000) { return Cambio.Mal("Escriba la tasa en %, por ejemplo 6,8"); } tasa = t; }
                    if (o.Tasa == tasa) { return Cambio.Nada; }
                    o.Tasa = tasa;
                    return Cambio.Con(fila + $"tasa = {(tasa is decimal ta ? ta.ToString("0.####", Co) + " %" : "sin dato")}");
                case "metodo":
                    if (s is not null && !PtEncargoTextos.Metodos.ContainsKey(s)) { return Cambio.Mal("M\u00e9todo desconocido"); }
                    if (o.Metodo == s) { return Cambio.Nada; }
                    if (Analizado(e, o)) { return Cambio.Mal(DelAnalisis); }
                    o.Metodo = s;
                    return Cambio.Con(fila + $"m\u00e9todo = {s ?? "sin dato"}");
                case "pli":
                    if (s is not null && !PtEncargoTextos.Indicadores.ContainsKey(s)) { return Cambio.Mal("Indicador desconocido"); }
                    if (o.Pli == s) { return Cambio.Nada; }
                    if (Analizado(e, o)) { return Cambio.Mal(DelAnalisis); }
                    o.Pli = s;
                    return Cambio.Con(fila + $"indicador = {s ?? "sin dato"}");
                case "deducible":
                    if (tipo.Naturaleza != PtNaturaleza.Egreso) { return Cambio.Mal("La casilla 66 solo aplica a egresos"); }
                    bool? ded = s switch { "SI" => true, "NO" => false, _ => null };
                    if (o.Deducible == ded) { return Cambio.Nada; }
                    o.Deducible = ded;
                    var sobra = ded == false && (o.Metodo is not null || o.Pli is not null); // R1125-04: sin casillas 67 a 86
                    if (sobra) { o.Metodo = null; o.Pli = null; }
                    return Cambio.Con(fila + $"costo o deducci\u00f3n = {(ded is bool b ? (b ? "s\u00ed" : "no") : "sin dato")}" + (sobra ? "; se retiran el m\u00e9todo y el indicador" : ""));
                default: return Cambio.Mal("Campo desconocido.");
            }
        }, ct);

    public Task<PtResult> QuitarOperacionAsync(Guid id, long version, Guid operacionId, CancellationToken ct = default)
        => CapturaAsync(id, version, (e, _) =>
        {
            var o = e.Operaciones.FirstOrDefault(x => x.Id == operacionId);
            if (o is null) { return Cambio.Nada; }
            Borrar(o);
            return Cambio.Con($"Matriz: fila quitada, {PtEncargoTextos.Tipo(o.Tipo)} por {Pesos(o.Monto)}");
        }, ct);

    // ============================================== Apoyo ==============================================

    private sealed record Cambio(string? Error, string? Texto)
    {
        public static readonly Cambio Nada = new(null, null);
        public static Cambio Mal(string error) => new(error, null);
        public static Cambio Con(string texto) => new(null, texto);
    }

    private Task<PtResult> CapturaAsync(Guid id, long version, Func<PtEncargo, PtReglas, Cambio> aplicar, CancellationToken ct, bool calcula = true, Action<PtEncargo, PtYoDto>? alGuardar = null)
        => EditarAsync(id, version, Captura, "Solo el documentador o el gerente cambian los vinculados y la matriz", calcula, aplicar, ct, alGuardar);

    private async Task<PtResult> EditarAsync(Guid id, long version, PtRol[] roles, string quien, bool calcula, Func<PtEncargo, PtReglas, Cambio> aplicar, CancellationToken ct, Action<PtEncargo, PtYoDto>? alGuardar = null, bool matriz = true)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, roles)) { return PtResult.Mal($"{quien}. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        var e = (await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(x => x.Id == id), ct)).FirstOrDefault();
        if (e is null) { return PtResult.Mal("Encargo no encontrado."); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        if (PtEncargoTextos.SoloLectura(e.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: queda en solo consulta"); }
        var reglas = (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == e.AnioGravable);
        if (reglas is null || (calcula && !reglas.Aprobado)) { return PtResult.Mal(SinAprobar(e.AnioGravable)); }

        await PtPaquetes.CargarAnalisisAsync(db, id, ct);
        var firmes = PtPaquetes.Analizados(db, e, reglas).Where(z => z.R.Confirmado).Select(z => z.Clave).ToHashSet();
        var antes = !matriz || e.MatrizConfirmadaEn is null ? null : Pt1125.Huella(Pt1125.Registros(e, null, reglas.CodigosPais));
        var c = aplicar(e, reglas);
        if (c.Error is not null) { return PtResult.Mal(c.Error); }
        if (c.Texto is null) { return PtResult.Bien("Sin cambios"); }
        Pt1125.Numerar(e);
        PtAnalisisReglas.Sincronizar(e, db.PtAnalisisEconomicos.Local.Where(a => a.EncargoId == id));
        alGuardar?.Invoke(e, yo);
        var ahora = reloj.Ahora();
        PtRecalculo.Anotar(db, e, yo, ahora, c.Texto);
        var avisos = calcula ? PtRecalculo.Aplicar(db, e, e.Cliente!.Nit, reglas, ahora).ToList() : [];
        if (antes is not null && antes != Pt1125.Huella(Pt1125.Registros(e, null, reglas.CodigosPais)))
        {
            (e.MatrizConfirmadaEn, e.MatrizConfirmadaPor) = (null, null);
            avisos.Add("La matriz queda otra vez sin confirmar");
        }
        foreach (var z in PtPaquetes.Analizados(db, e, reglas).Where(z => z.R.Estado == PtAnalisisEstado.Desactualizado && firmes.Contains(z.Clave)))
        {
            avisos.Add($"El an\u00e1lisis de {Titulo(e, z)} se confirm\u00f3 con otras cifras: hay que confirmarlo de nuevo");
        }
        if (await PtPaquetes.RevisarAsync(db, e, reglas, ahora, c.Texto, ct) is string viejo) { avisos.Add(viejo); }
        foreach (var a in avisos) { PtRecalculo.Anotar(db, e, yo, ahora, a); }
        if (calcula) { await PtTareas.SeguirVencimientosAsync(db, [e], ct); }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException) { return PtResult.Mal(Recargar); }
        if (e.EmisionHuellaJson is not null && await RevocarSiCambioAsync(id, yo, ct) is string revocada) { avisos.Add(revocada); }
        return PtResult.Bien(string.Join(". ", avisos.Prepend(c.Texto)));
    }

    private void Borrar(ISoftDeletable fila)
    {
        fila.IsDeleted = true;
        fila.DeletedAt = reloj.Ahora();
    }

    private static bool Puede(PtYoDto yo, PtRol[] roles) => yo.Rol is PtRol r && roles.Contains(r);

    private static string SinAprobar(int ag) => $"Bloqueado (RN-PT-01): los par\u00e1metros del AG {ag} est\u00e1n sin aprobar. El socio debe aprobarlos en Par\u00e1metros del a\u00f1o antes de calcular obligaciones";

    private static string ListaAlcance(PtEncargo e)
    {
        var xs = e.Obligaciones.Where(o => o.Aplica).OrderBy(o => o.Obligacion).Select(o => PtObligaciones.Corto(o.Obligacion)).ToList();
        return xs.Count == 0 ? "sin obligaciones" : string.Join(", ", xs);
    }

    private static int Siguiente(IEnumerable<int> ordenes) => ordenes.DefaultIfEmpty().Max() + 1;

    private static string? DvErrado(string nit)
    {
        var i = nit.LastIndexOf('-');
        if (i < 0) { return null; }
        var bueno = PtCalendario.DigitoVerificacion(nit[..i]);
        return bueno is int d && nit[(i + 1)..].Trim() != d.ToString(CultureInfo.InvariantCulture) ? $"El NIT {nit} tiene el DV errado: el correcto es {d} (RN-PT-30). No se acepta" : null;
    }

    /// <summary>Pesos enteros: admite "$", espacios y puntos de miles.</summary>
    public static bool TryPesos(string? s, out decimal n)
    {
        var t = (s ?? string.Empty).Replace("$", "").Replace(" ", "").Replace("\u00a0", "").Replace(".", "");
        return decimal.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out n) && n <= MaxPesos;
    }

    public static string Pesos(decimal n) => "$ " + n.ToString("N0", Co);

    private static string? Clip(string? s, int max)
    {
        var t = s?.Trim();
        return string.IsNullOrEmpty(t) ? null : t.Length > max ? t[..max].TrimEnd() : t;
    }
}
