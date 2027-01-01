using System.Globalization;
using Ecorex.Application.Common;
using System.Security.Cryptography;
using System.Text.Json;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

public sealed record PtHallazgoDto(Guid Id, string Codigo, int? Capa, PtSeveridad Severidad, PtHallazgoTipo Tipo, string? Soporte, string Ubicacion, string Dice, string? Evidencia, string? Efecto,
    string? Correccion, PtHallazgoEstado Estado, string? Resolucion, string? Falta, bool DelSistema, string Por, DateTimeOffset Fecha, string? ResueltoPor, DateTimeOffset? ResueltoEn);

public sealed record PtRondaDto(int Ronda, int ParaVersion, string Conclusion, string Por, DateTimeOffset Fecha, Guid InformeId, Guid MatrizId, bool Vigente);
public sealed record PtEntregableDto(Guid Id, PtEntregableTipo Tipo, string Nombre, long Bytes, string Sha256);
public sealed record PtPublicacionDto(int Numero, string? Motivo, string AprobadaPor, string Por, DateTimeOffset Fecha, bool Reemplazada, IReadOnlyList<PtEntregableDto> Entregables, decimal Ajuste, string? AjusteVistoPor, DateTimeOffset? AjusteVistoEn);

/// <param name="Formulario">Que soporte se espera. Null: va dentro del Formulario 120, sin acuse aparte.</param>
/// <param name="Estado">Texto con los pasos intermedios: Documentada, Entregada al cliente.</param>
public sealed record PtObligacionAcuseDto(PtObligacion Obligacion, string Nombre, string? Formulario, string? Codigo, bool Lista, string Estado, PtAcuseDto? Ultimo);
public sealed record PtAcuseDto(string Texto, DateOnly Presentada, bool Extemporanea, int Version, string Soporte, Guid ArchivoId, string Por, bool DeLaFirma);

/// <param name="Faltas">Lo que impide aprobar o publicar.</param>
/// <param name="FaltasRevision">Lo que impide emitir otra ronda de calidad.</param>
/// <param name="Vencio">Que cambio despues de aprobar C-EMI; vacio si la aprobacion vale.</param>
/// <param name="NoFirma">Por que quien mira no puede decidir C-EMI; null si puede.</param>
public sealed record PtEmisionDto(PtColor Semaforo, string Conteo, IReadOnlyList<PtHallazgoDto> Hallazgos, IReadOnlyList<PtRondaDto> Rondas, bool ExigeRevision, IReadOnlyList<string> FaltasRevision,
    IReadOnlyList<string> Faltas, bool Aprobada, IReadOnlyList<string> Vencio, IReadOnlyList<PtCompuertaEvento> Decisiones, string? NoFirma, string? NoRevisa, int Siguiente, string? MotivoVersion,
    IReadOnlyList<PtPublicacionDto> Publicaciones, IReadOnlyList<PtObligacionAcuseDto> Obligaciones, IReadOnlyList<string> FaltasCierre, DateTimeOffset? CerradoEn, string? CerradoPor, DateOnly? SeArchiva,
    DateOnly? SeConserva, IReadOnlyList<(Guid Id, string Nombre)> Soportes, bool HuboConsulta)
{
    /// <summary>Lo que saldria al publicar ahora; null si la emision no esta aprobada y vigente.</summary>
    public PtPorPublicarDto? PorPublicar { get; init; }
    /// <summary>Quien mira puede cargar el acuse en nombre del cliente: opcion del ano, gerente o socio, y ya entregado.</summary>
    public bool CargaAcuses { get; init; }
}

/// <param name="Personas">Cuantas personas del portal reciben el aviso.</param>
public sealed record PtPorPublicarDto(string Cliente, int Personas, IReadOnlyList<string> Archivos);

public sealed record PtHallazgoNuevo(int? Capa, PtSeveridad? Severidad, PtHallazgoTipo? Tipo, Guid? ArchivoId, string? Ubicacion, string? Dice, string? Evidencia, string? Efecto, string? Correccion);
public sealed record PtRepetidoDto(PtHallazgoTipo Tipo, IReadOnlyList<string> Encargos);

public partial interface IPtEncargosService
{
    /// <summary>Calidad, C-EMI, publicacion, acuses y cierre. Null si quien pide no es de la firma.</summary>
    Task<PtEmisionDto?> EmisionAsync(Guid id, CancellationToken ct = default);
    Task<PtResult> RegistrarHallazgoAsync(Guid id, long version, PtHallazgoNuevo h, CancellationToken ct = default);
    /// <summary>Pone la capa a un hallazgo que abrio el sistema.</summary>
    Task<PtResult> AsignarCapaAsync(Guid id, long version, Guid hallazgoId, int? capa, CancellationToken ct = default);
    Task<PtResult> CerrarHallazgoAsync(Guid id, long version, Guid hallazgoId, string? evidencia, CancellationToken ct = default);
    Task<PtResult> HallazgoParcialAsync(Guid id, long version, Guid hallazgoId, string? corregido, string? falta, CancellationToken ct = default);
    Task<PtResult> AceptarHallazgoAsync(Guid id, long version, Guid hallazgoId, string? motivo, CancellationToken ct = default);
    /// <summary>Ronda de calidad: deja en el expediente el informe en Word y la matriz de hallazgos en Excel.</summary>
    Task<PtResult> EmitirRevisionAsync(Guid id, long version, string? conclusion, CancellationToken ct = default);
    Task<PtResult> AprobarEmisionAsync(Guid id, long version, CancellationToken ct = default);
    Task<PtResult> DevolverEmisionAsync(Guid id, long version, string? motivo, CancellationToken ct = default);
    Task<PtResult> PublicarAsync(Guid id, long version, CancellationToken ct = default);
    /// <summary>Reabre un encargo entregado para corregir lo publicado (RN-PT-106).</summary>
    Task<PtResult> NuevaVersionAsync(Guid id, long version, string? motivo, CancellationToken ct = default);
    Task<PtResult> CerrarEncargoAsync(Guid id, long version, CancellationToken ct = default);
    /// <summary>RN-PT-94: tipos de hallazgo que se repiten en varios encargos.</summary>
    Task<IReadOnlyList<PtRepetidoDto>> RepetidosAsync(CancellationToken ct = default);
}

/// <summary>Calidad, compuerta C-EMI, publicacion y cierre (RN-PT-89 a 97, 105 y 106).</summary>
public sealed partial class PtEncargosService
{
    private const string Segregacion = "Segregaci\u00f3n de funciones (RN-PT-93): nadie revisa ni aprueba lo que hizo";
    private const string TipoExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private sealed record Emi(Doc D, IReadOnlyList<PtDocumentoSeccion> Secciones, IReadOnlyList<PtHallazgo> Hallazgos, IReadOnlyList<PtRevisionCalidad> Rondas, IReadOnlyList<PtPublicacion> Publicaciones,
        PtPaquete1125? Paquete, IReadOnlyList<PtEncargoObligacion> Obligaciones, IReadOnlyList<PtConsultaExterna> Consultas, IReadOnlyDictionary<string, string> Huella, IReadOnlyList<PtCompuertaEvento> Decisiones)
    {
        /// <summary>Lo que falta del pais por pais; vacio si esta completo o no aplica.</summary>
        public IReadOnlyList<string> FaltasCbc { get; init; } = [];
        /// <summary>La respuesta a un requerimiento no vuelve a presentar la declaracion.</summary>
        public bool LlevaPaquete => Aplica(PtObligacion.DI) && E.Derivado != PtDerivado.Requerimiento;
        public bool Presenta => Obligaciones.Any(o => o is { Obligacion: PtObligacion.CBC, Presenta: true });
        public PtEncargo E => D.X.E;
        public int Siguiente => (Publicaciones.Count == 0 ? 0 : Publicaciones[^1].Numero) + (PtEncargoTextos.Terminado(E.Estado) ? 0 : 1);
        public bool Aplica(PtObligacion o) => Obligaciones.Any(x => x.Obligacion == o);
        /// <summary>La primera version solo la exige con informe local; una correccion, siempre (RN-PT-106).</summary>
        public bool ExigeRevision => Aplica(PtObligacion.IL) || Siguiente > 1 || E.Derivado is not null;
        public string HuellaRevision => PtEmisionReglas.HuellaRevision(Huella, Hallazgos);
        public bool RevisionVigente => Rondas.Count > 0 && Rondas[^1].ParaVersion == Siguiente && Rondas[^1].Huella == HuellaRevision;
        /// <summary>Contenido y ronda de calidad: lo que se compara despues de una devolucion.</summary>
        public IReadOnlyDictionary<string, string> HuellaDevuelta => new Dictionary<string, string>(Huella) { ["la ronda de calidad"] = Rondas.Count.ToString(CultureInfo.InvariantCulture) };
        /// <summary>El socio devolvio la emision, nada cambio desde entonces y el ano exige que cambie.</summary>
        public bool SigueDevuelta => D.F.Reglas.Emision.DevolverExigeCambio && E.DevueltaHuellaJson is not null && !PtEmisionReglas.Corrige(PtEmisionReglas.LeerHuella(E.DevueltaHuellaJson), HuellaDevuelta);
        public IReadOnlyList<string> Vencio => E.EmisionHuellaJson is null ? [] : PtEmisionReglas.Cambios(PtEmisionReglas.LeerHuella(E.EmisionHuellaJson), Huella);
    }

    private async Task<Emi?> EmiAsync(Guid id, CancellationToken ct)
    {
        if (await DocAsync(id, ct) is not { } d) { return null; }
        var secciones = await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct);
        var paquete = await db.PtPaquetes1125.AsNoTracking().Where(p => p.EncargoId == id).OrderByDescending(p => p.Numero).FirstOrDefaultAsync(ct);
        var os = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == id && (o.Exigida || o.Contratada)).OrderBy(o => o.Obligacion).ToListAsync(ct);
        var e = d.X.E;
        var huella = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["la matriz de operaciones"] = PtEmisionReglas.Sha(Pt1125.Huella(d.F.Registros()) + JsonSerializer.Serialize(e.Operaciones.OrderBy(o => o.Id).Select(o => new { o.Tipo, o.VinculadoId, o.Monto, o.Principal, o.Tasa, o.Saldo, o.Metodo, o.Pli, o.Deducible, o.Naturaleza }))),
            ["los vinculados"] = PtEmisionReglas.Sha(JsonSerializer.Serialize(e.Vinculados.OrderBy(v => v.Id).Select(v => new { v.Nombre, v.Pais, v.TipoVinculacion, v.TaxId, v.Ciudad }))),
            ["el an\u00e1lisis econ\u00f3mico"] = PtEmisionReglas.Sha(JsonSerializer.Serialize(d.F.Analisis.OrderBy(z => z.Clave, StringComparer.Ordinal).Select(z => new { z.Clave, z.R.Rango, z.R.Comparado, z.R.Confirmado, z.Analisis?.Metodo, z.Analisis?.Pli, z.Analisis?.AjusteMonto, C = z.Analisis?.Comparables.OrderBy(c => c.Id).Select(c => new { c.Nombre, c.Valor, c.Estado }) }))),
            ["el informe local"] = d.Aplica ? PtDocumentoReglas.Huella(d.Suyas(secciones)) : "",
            ["los datos del cliente"] = PtEmisionReglas.Sha($"{d.X.Cliente}|{d.X.Nit}|{e.Patrimonio}|{e.Ingresos}|{e.GrupoMultinacional}|{e.Matriz}"),
            ["las obligaciones"] = string.Join(",", os.Select(o => $"{o.Obligacion}{(o.Presenta ? "+" : "")}")),
            [PtEmisionReglas.Paquete] = paquete is null ? "" : $"{paquete.Numero}:{paquete.Estado}",
            [PtEmisionReglas.Arranque] = $"{d.X.Ins.UltimoArr?.Orden}:{d.X.Ins.UltimoArr?.Accion}",
        };
        // Estas claves solo entran cuando aplican: una aprobacion anterior a ellas sigue valiendo.
        if (d.AplicaMaestro)
        {
            huella["el informe maestro"] = PtDocumentoReglas.Huella(d.DelMaestro().Suyas(secciones));
            huella[PtEmisionReglas.Grupo] = d.X.Ins.Am.Count == 0 ? "" : $"{d.X.Ins.Am[^1].Orden}:{d.X.Ins.Am[^1].Accion}";
        }
        IReadOnlyList<string> faltasCbc = [];
        if (os.FirstOrDefault(o => o.Obligacion == PtObligacion.CBC) is { } cbc)
        {
            var (js, es) = await CbcAsync(id, ct);
            huella["el pa\u00eds por pa\u00eds"] = PtCbc.Huella(e, cbc.Presenta, js, es);
            faltasCbc = PtCbc.Faltas(e, cbc.Presenta, js, es);
        }
        return new Emi(d, secciones,
            await db.PtHallazgos.AsNoTracking().Where(h => h.EncargoId == id).OrderBy(h => h.Fecha).ThenBy(h => h.Id).ToListAsync(ct),
            await db.PtRevisionesCalidad.AsNoTracking().Where(r => r.EncargoId == id).OrderBy(r => r.Ronda).ToListAsync(ct),
            await db.PtPublicaciones.AsNoTracking().Include(p => p.Entregables).Where(p => p.EncargoId == id).OrderBy(p => p.Numero).ToListAsync(ct),
            paquete, os, await db.PtConsultasExternas.AsNoTracking().Where(c => c.EncargoId == id).ToListAsync(ct), huella,
            await db.PtCompuertaEventos.AsNoTracking().Where(c => c.EncargoId == id && c.Compuerta == PtCompuerta.EMI).OrderBy(c => c.Orden).ToListAsync(ct))
        { FaltasCbc = faltasCbc };
    }

    /// <summary>Lo que falta para emitir. Vacio: el socio puede aprobar.</summary>
    private static List<string> FaltasEmision(Emi x)
    {
        var (r, e, d) = (new List<string>(), x.E, x.D);
        if (e.Estado is PtEncargoEstado.Borrador or PtEncargoEstado.Suspendido or PtEncargoEstado.Cancelado) { return [$"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}"]; }
        if (d.X.Ins.MotivoArr() is string arr) { r.Add("Compuerta C-ARR: " + arr); }
        if (x.Hallazgos.Where(h => h.Severidad == PtSeveridad.A && !PtEmisionReglas.Resuelto(h.Estado)).Select(PtEmisionReglas.Codigo).ToList() is { Count: > 0 } graves) { r.Add($"Hallazgos cr\u00edticos sin resolver (RN-PT-92): {string.Join(", ", graves)}"); }
        if (d.F.Alertas.Count(a => a.Alta) is > 0 and var altas) { r.Add($"{altas} {(altas == 1 ? "validaci\u00f3n" : "validaciones")} de la matriz por corregir"); }
        if (e.MatrizConfirmadaEn is null) { r.Add("Falta confirmar la matriz"); }
        if (x.Consultas.Any(c => c.Estado == PtConsultaEstado.Pedida)) { r.Add("Hay una consulta externa (C-EXT) sin decidir"); }
        if (x.LlevaPaquete)
        {
            if (x.Paquete is null) { r.Add("Falta generar el paquete 1125"); }
            else if (x.D.PaqueteViejo is string viejo) { r.Add(viejo); }
        }
        if (x.Aplica(PtObligacion.IL))
        {
            Candidato(d, e.DocumentoHuella);
        }
        if (x.Aplica(PtObligacion.IM))
        {
            if (!d.X.Ins.AmAprobada) { r.Add("Compuerta C-AM: falta la aprobaci\u00f3n del socio a los insumos del grupo"); }
            Candidato(d.DelMaestro(), e.MaestroHuella);
        }
        if (x.FaltasCbc.Count > 0) { r.Add($"Pa\u00eds por pa\u00eds, falta {string.Join(", ", x.FaltasCbc.Take(4))}{(x.FaltasCbc.Count > 4 ? $" y {x.FaltasCbc.Count - 4} m\u00e1s" : "")}"); }
        if (x.Publicaciones.Count > 0 && !PtEmisionReglas.Corrige(PtEmisionReglas.LeerHuella(x.Publicaciones[^1].HuellaJson), x.Huella)) { r.Add($"No hay ninguna correcci\u00f3n frente a la versi\u00f3n {x.Publicaciones[^1].Numero} (RN-PT-106)"); }
        if (x.ExigeRevision && !x.RevisionVigente) { r.Add(x.Rondas.Any(q => q.ParaVersion == x.Siguiente) ? "La revisi\u00f3n de calidad perdi\u00f3 efecto: hubo cambios despu\u00e9s de la \u00faltima ronda" : x.Siguiente > 1 ? "Falta la revisi\u00f3n de calidad de la correcci\u00f3n (RN-PT-106)" : "Falta la revisi\u00f3n de calidad"); }
        if (x.SigueDevuelta) { r.Add($"El socio devolvi\u00f3 la emisi\u00f3n y nada ha cambiado: haga la correcci\u00f3n{(x.ExigeRevision ? " o emita una ronda nueva de calidad" : "")}"); }
        return r;

        void Candidato(Doc z, string? verificada)
        {
            var fs = Faltas(z, Secciones(z, x.Secciones));
            if (fs.Count > 0) { r.Add($"El {z.Nombre} no es Candidato (RN-PT-86): {string.Join("; ", fs.Take(3))}{(fs.Count > 3 ? $"; y {fs.Count - 3} m\u00e1s" : "")}"); }
            else if (verificada is null || verificada != PtDocumentoReglas.Huella(z.Suyas(x.Secciones))) { r.Add($"Falta verificar el {z.Nombre} para que quede en Candidato (RN-PT-86)"); }
        }
    }

    private static List<string> FaltasRevision(Emi x)
    {
        var r = new List<string>();
        if (!x.ExigeRevision) { return ["Este encargo no lleva informe local: su primera versi\u00f3n no exige revisi\u00f3n de calidad"]; }
        if (x.D.Aplica && x.D.Suyas(x.Secciones).All(s => s.Texto.Length == 0)) { r.Add("El informe local no se ha redactado"); }
        if (x.Hallazgos.Count(h => h.Capa is null) is > 0 and var n) { r.Add($"{n} {(n == 1 ? "hallazgo" : "hallazgos")} sin capa: as\u00edgnela primero"); }
        if (x.RevisionVigente && !x.SigueDevuelta) { r.Add($"Nada cambi\u00f3 desde la ronda {x.Rondas[^1].Ronda}"); }
        return r;
    }

    private static List<string> FaltasCierre(Emi x, PtOpcionesEmision op, IReadOnlyList<PtAcuse> acuses)
    {
        var r = new List<string>();
        if (x.E.Estado != PtEncargoEstado.Entregado) { return [$"{PtEncargoTextos.Actual(x.E.Estado)}. El encargo se cierra despu\u00e9s de entregado"]; }
        if (x.Publicaciones.Count == 0) { r.Add("No tiene entregables publicados en el sistema"); }
        // La notificacion del pais por pais que va dentro del Formulario 120 no lleva acuse propio: la cubre el de la declaracion.
        var faltan = x.Obligaciones.Where(o => !PtEncargoTextos.Lista(o.Estado)).ToList();
        var conDi = faltan.Any(o => o.Obligacion == PtObligacion.DI) && faltan.Any(o => o is { Obligacion: PtObligacion.CBC, Presenta: false });
        if (faltan.Where(o => !conDi || o.Obligacion != PtObligacion.CBC).Select(o => PtObligaciones.Corto(o.Obligacion)).ToList() is { Count: > 0 } sin)
        {
            r.Add($"Falta el acuse de {string.Join(", ", sin)}");
            if (conDi) { r.Add("Con el de la DI queda notificado el pa\u00eds por pa\u00eds"); }
        }
        else if (op.CierreUltima && x.Publicaciones.Count > 0)
        {
            var viejos = acuses.GroupBy(a => a.Obligacion).Where(g => g.MaxBy(a => a.Orden)!.VersionPublicada < x.Publicaciones[^1].Numero).Select(g => PtObligaciones.Corto(g.Key)).ToList();
            if (viejos.Count > 0) { r.Add($"El acuse de {string.Join(", ", viejos)} es de una versi\u00f3n anterior a la {x.Publicaciones[^1].Numero}"); }
        }
        if (x.Hallazgos.Count(h => !PtEmisionReglas.Resuelto(h.Estado)) is > 0 and var n) { r.Add($"{n} {(n == 1 ? "hallazgo" : "hallazgos")} de calidad sin resolver"); }
        return r;
    }

    // ============================================== Quien ==============================================

    private static bool Escribio(IEnumerable<PtDocumentoSeccion> ss, PtYoDto yo) => ss.Any(s => s.EscritaPorUserId == yo.UserId);

    private async Task<string?> NoRevisaAsync(PtEncargo e, IEnumerable<PtDocumentoSeccion> ss, PtYoDto yo, CancellationToken ct)
        => yo.Rol != PtRol.Calidad ? $"Los hallazgos los registra y los cierra calidad. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"
            : Escribio(ss, yo) || (e.DocumentadorId is Guid d && await MiIdAsync(yo, ct) == d) ? Segregacion : null;

    /// <summary>C-EMI: el socio del encargo o su suplente vigente, y nunca quien documento.</summary>
    private async Task<string?> NoFirmaAsync(PtEncargo e, IEnumerable<PtDocumentoSeccion> ss, PtYoDto yo, CancellationToken ct)
        => await NoSocioAsync(e, yo, "decide la emisi\u00f3n (C-EMI)", ct) is string no ? no : e.DocumentadorId == await MiIdAsync(yo, ct) || Escribio(ss, yo) ? Segregacion : null;

    /// <summary>Null si es el socio del encargo o su suplente vigente.</summary>
    private async Task<string?> NoSocioAsync(PtEncargo e, PtYoDto yo, string que, CancellationToken ct)
    {
        if (yo.Rol != PtRol.Socio) { return $"Solo el socio del encargo {que}. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"; }
        if (e.SocioId is not Guid socio) { return "Asigne primero el socio del encargo"; }
        var mi = await MiIdAsync(yo, ct);
        if (mi != socio)
        {
            var hoy = reloj.Hoy();
            var suple = (await db.PtSuplencias.AsNoTracking().Where(s => s.DeId == socio && s.SuplenteId == mi).ToListAsync(ct)).Any(s => PtSuplencias.Estado(s, hoy) == PtSuplenciaEstado.Vigente);
            if (!suple)
            {
                var nombre = (await parametros.MiembrosAsync(ct)).FirstOrDefault(m => m.TenantUserId == socio)?.Nombre ?? "el socio asignado";
                return $"Solo {nombre}, socio de este encargo, o su suplente vigente {que}";
            }
        }
        return null;
    }

    // ============================================== Lectura ==============================================

    public async Task<PtEmisionDto?> EmisionAsync(Guid id, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null || await EmiAsync(id, ct) is not { } x) { return null; }
        var e = x.E;
        var acuses = await db.PtAcuses.AsNoTracking().Include(a => a.Archivo).Where(a => a.EncargoId == id).ToListAsync(ct);
        var papeles = (await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id && a.MovidoAArchivoId == null).ToListAsync(ct)).Where(a => !PtEmisionReglas.Interno(a)).ToList();
        // Un archivo que el cliente aun no envia no se ofrece como soporte.
        var soportes = papeles.Where(a => x.D.X.Archivos.Contains($"RI-{a.Numero:00} {a.Nombre}")).OrderBy(a => a.Numero).ThenByDescending(a => a.VersionArchivo).DistinctBy(a => a.Numero).Select(a => (a.Id, $"RI-{a.Numero:00} {a.Nombre}")).ToList();
        var ri = papeles.ToDictionary(a => a.Id, a => $"RI-{a.Numero:00} v{a.VersionArchivo} {a.Nombre}");
        var op = x.D.F.Reglas.Emision;
        var terminado = PtEncargoTextos.Terminado(e.Estado);
        return new PtEmisionDto(PtEmisionReglas.Semaforo(x.Hallazgos), PtEmisionReglas.Conteo(x.Hallazgos),
            x.Hallazgos.OrderBy(h => PtEmisionReglas.Resuelto(h.Estado)).ThenBy(h => h.Severidad).ThenBy(h => h.Capa ?? 0).ThenBy(h => h.Numero)
                .Select(h => new PtHallazgoDto(h.Id, PtEmisionReglas.Codigo(h), h.Capa, h.Severidad, h.Tipo, h.ArchivoId is Guid a ? ri.GetValueOrDefault(a) : null, h.Ubicacion, h.Dice, h.Evidencia, h.Efecto, h.Correccion, h.Estado, h.Resolucion, h.Falta, h.DelSistema, h.Por, h.Fecha, h.ResueltoPor, h.ResueltoEn)).ToList(),
            x.Rondas.OrderByDescending(r => r.Ronda).Select(r => new PtRondaDto(r.Ronda, r.ParaVersion, r.Conclusion, r.Por, r.Fecha, r.InformeId, r.MatrizId, x.RevisionVigente && r.Ronda == x.Rondas[^1].Ronda)).ToList(),
            x.ExigeRevision, FaltasRevision(x), terminado ? [] : FaltasEmision(x), e.EmisionHuellaJson is not null, terminado ? [] : x.Vencio, x.Decisiones.Reverse().ToList(),
            await NoFirmaAsync(e, x.Secciones, yo, ct), await NoRevisaAsync(e, x.Secciones, yo, ct), x.Siguiente, e.MotivoVersion,
            x.Publicaciones.Reverse().Select(PublicacionDto).ToList(), Acuses(x.Obligaciones, acuses, x.Publicaciones.Count > 0, e.EmisionHuellaJson is not null, e.Derivado == PtDerivado.Requerimiento),
            FaltasCierre(x, op, acuses), e.CerradoEn, e.CerradoPor,
            e.CerradoEn is DateTimeOffset c ? PtZona.Local(c).AddDays(op.DiasArchivo) : null, e.CerradoEn is DateTimeOffset k ? PtZona.Local(k).AddYears(op.Anios) : null, soportes, x.Consultas.Count > 0)
        {
            CargaAcuses = op.FirmaCarga && Puede(yo, Gestion) && e.Estado == PtEncargoEstado.Entregado && x.Publicaciones.Count > 0,
            PorPublicar = terminado || e.EmisionHuellaJson is null || x.Vencio.Count > 0 ? null
                : new PtPorPublicarDto(x.D.X.Cliente, (await DestinatariosAsync(e.ClienteId, ct)).Count, PorPublicar(x).Select(a => a.Nombre).ToList()),
        };
    }

    private async Task<List<PtAcceso>> DestinatariosAsync(Guid clienteId, CancellationToken ct)
        => (await PtAvisosCliente.PersonasAsync(db, clienteId, reloj.Hoy(), ct)).Where(p => p.Rol != PtAccesoRol.Externo).ToList();

    /// <summary>Los archivos de la version que sigue, en orden: los mismos nombres que se guardan al publicar.</summary>
    private static List<(PtEntregableTipo Tipo, string Nombre)> PorPublicar(Emi x)
    {
        var sufijo = $"{NombreArchivo(x.D.X.Cliente)}_{x.E.AnioGravable}_v{x.Siguiente}";
        var r = new List<(PtEntregableTipo, string)>();
        if (x.D.Aplica) { r.Add((PtEntregableTipo.InformeWord, $"Informe_local_{sufijo}.docx")); r.Add((PtEntregableTipo.InformePdf, $"Informe_local_{sufijo}.pdf")); }
        if (x.D.DelMaestro().Aplica) { r.Add((PtEntregableTipo.MaestroWord, $"Informe_maestro_{sufijo}.docx")); r.Add((PtEntregableTipo.MaestroPdf, $"Informe_maestro_{sufijo}.pdf")); }
        if (x.Presenta) { r.Add((PtEntregableTipo.PaisPorPais, $"Pais_por_pais_{sufijo}.xlsx")); }
        r.Add((PtEntregableTipo.Matriz, $"Matriz_y_rango_{sufijo}.xlsx"));
        if (x.LlevaPaquete && x.Paquete is { } p) { r.Add((PtEntregableTipo.Paquete1125, p.NombreXml)); }
        return r;
    }

    internal static PtPublicacionDto PublicacionDto(PtPublicacion p) => new(p.Numero, p.Motivo, p.AprobadaPor, p.PublicadaPor, p.PublicadaEn, p.ReemplazadaEn is not null,
        p.Entregables.OrderBy(a => a.Tipo).Select(a => new PtEntregableDto(a.Id, a.Tipo, a.Nombre, a.Bytes, a.Sha256)).ToList(), p.Ajuste, p.AjusteVistoPor, p.AjusteVistoEn);

    internal static IReadOnlyList<PtObligacionAcuseDto> Acuses(IReadOnlyList<PtEncargoObligacion> os, IReadOnlyList<PtAcuse> acuses, bool publicada, bool aprobada, bool respuesta = false) => os.OrderBy(o => o.Obligacion).Select(o =>
    {
        var declara = os.Any(x => x.Obligacion == PtObligacion.DI);
        var f = PtEmisionReglas.Formulario(o.Obligacion, o.Presenta, declara, respuesta);
        var u = acuses.Where(a => a.Obligacion == o.Obligacion).MaxBy(a => a.Orden);
        return new PtObligacionAcuseDto(o.Obligacion, o is { Obligacion: PtObligacion.CBC, Presenta: false } ? "Notificaci\u00f3n del pa\u00eds por pa\u00eds" : PtObligaciones.Nombre(o.Obligacion), f?.Nombre, f?.Codigo, PtEncargoTextos.Lista(o.Estado),
            o.Estado != PtObligacionEstado.Pendiente ? o.Estado.ToString() : publicada ? "Entregada al cliente" : aprobada ? "Documentada" : "Pendiente",
            u is null ? null : new PtAcuseDto(u.Numero is null ? respuesta ? "Constancia de la respuesta" : "Constancia de correo" : $"{u.Formulario} n.\u00ba {u.Numero}", u.Presentada, u.Extemporanea, u.VersionPublicada, $"RI-{u.Archivo!.Numero:00} v{u.Archivo.VersionArchivo} {u.Archivo.Nombre}", u.ArchivoId, u.Por, u.DeLaFirma ?? false));
    }).ToList();

    public async Task<IReadOnlyList<PtRepetidoDto>> RepetidosAsync(CancellationToken ct = default)
        => (await YoAsync(ct)).Rol is null ? []
            : (await db.PtHallazgos.AsNoTracking().Select(h => new { h.Tipo, h.Encargo!.Codigo }).Distinct().ToListAsync(ct)).GroupBy(h => h.Tipo).Where(g => g.Count() >= PtEmisionReglas.Repeticiones)
                .OrderByDescending(g => g.Count()).Select(g => new PtRepetidoDto(g.Key, g.Select(h => h.Codigo).Order(StringComparer.Ordinal).ToList())).ToList();

    // ============================================== Hallazgos ==============================================

    private static string? CapaMal(int? capa, bool huboConsulta) => capa is < 1 or > PtEmisionReglas.Capas or null ? "Elija la capa del hallazgo (C1 a C6)"
        : capa == PtEmisionReglas.CapaExterna && !huboConsulta ? "C6 es la capa de consultas externas: solo aplica si el encargo tuvo una (C-EXT)" : null;

    /// <summary>Cambio de calidad sobre los hallazgos: con el encargo abierto y sin ser quien documento.</summary>
    private async Task<PtResult> EnCalidadAsync(Guid id, long version, Func<PtEncargo, PtYoDto, List<PtHallazgo>, bool, Cambio> aplicar, CancellationToken ct)
    {
        var yo = await YoAsync(ct);
        if (await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct) is not { } foto || yo.Rol is null) { return PtResult.Mal("Encargo no encontrado."); }
        if (await NoRevisaAsync(foto, await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct), yo, ct) is string no) { return PtResult.Mal(no); }
        var hs = await db.PtHallazgos.Where(h => h.EncargoId == id).ToListAsync(ct);
        var consulta = await db.PtConsultasExternas.AnyAsync(c => c.EncargoId == id, ct);
        return await EditarAsync(id, version, [PtRol.Calidad], "Los hallazgos los lleva calidad", false, (e, _) => aplicar(e, yo, hs, consulta), ct, matriz: false);
    }

    private static int SiguienteEnCapa(IEnumerable<PtHallazgo> hs, int capa) => hs.Where(h => h.Capa == capa).Select(h => h.Numero ?? 0).DefaultIfEmpty().Max() + 1;

    public async Task<PtResult> RegistrarHallazgoAsync(Guid id, long version, PtHallazgoNuevo n, CancellationToken ct = default)
    {
        var ri = n.ArchivoId is Guid a ? await db.PtArchivos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == a && x.EncargoId == id, ct) : null;
        PtHallazgo? h = null;
        var r = await EnCalidadAsync(id, version, (e, yo, hs, consulta) =>
        {
            if (e.Estado == PtEncargoEstado.Borrador) { return Cambio.Mal("Active el encargo antes de revisarlo"); }
            if (n.Severidad is not PtSeveridad s || !Enum.IsDefined(s)) { return Cambio.Mal("Elija la severidad"); }
            if (CapaMal(n.Capa, consulta) is string mal) { return Cambio.Mal(mal); }
            if (n.Tipo is not PtHallazgoTipo t || !Enum.IsDefined(t)) { return Cambio.Mal("Elija el tipo de hallazgo"); }
            if (ri is null) { return Cambio.Mal("Elija el soporte del expediente (RI-nn): sin \u00e9l el hallazgo no se guarda (RN-PT-91)"); }
            if (Clip(n.Dice, 2000) is not string dice) { return Cambio.Mal("Escriba qu\u00e9 dice el documento"); }
            if (Clip(n.Ubicacion, 200) is not string donde) { return Cambio.Mal("Escriba la ubicaci\u00f3n: secci\u00f3n, tabla o p\u00e1gina"); }
            h = new PtHallazgo
            {
                TenantId = e.TenantId,
                EncargoId = e.Id,
                Capa = n.Capa,
                Numero = SiguienteEnCapa(hs, n.Capa!.Value),
                Severidad = s,
                Tipo = t,
                ArchivoId = ri.Id,
                Ubicacion = donde,
                Dice = dice,
                Evidencia = Clip(n.Evidencia, 2000),
                Efecto = Clip(n.Efecto, 2000),
                Correccion = Clip(n.Correccion, 2000),
                Por = yo.Nombre,
                Fecha = reloj.Ahora(),
            };
            db.PtHallazgos.Add(h);
            return Cambio.Con($"Hallazgo {PtEmisionReglas.Codigo(h)} ({s}) registrado: {donde}. {dice}. Soporte RI-{ri.Numero:00}");
        }, ct);
        if (r.Ok) { await AvisarRepeticionAsync(id, n.Tipo!.Value, ct); }
        return r;
    }

    /// <summary>RN-PT-94: al llegar a tres encargos con el mismo tipo, metodologia recibe el aviso una vez.</summary>
    private async Task AvisarRepeticionAsync(Guid id, PtHallazgoTipo tipo, CancellationToken ct)
    {
        var xs = await db.PtHallazgos.AsNoTracking().Where(h => h.Tipo == tipo).Select(h => h.EncargoId).ToListAsync(ct);
        if (xs.Distinct().Count() != PtEmisionReglas.Repeticiones || xs.Count(x => x == id) != 1) { return; }
        db.SoltarRastreo();
        var e = await db.PtEncargos.AsNoTracking().FirstAsync(x => x.Id == id, ct);
        foreach (var m in (await parametros.MiembrosAsync(ct)).Where(m => m.Rol == PtRol.Metodologia))
        {
            var aviso = PtTareas.Aviso(e, m.TenantUserId, "Hallazgo repetido en la firma", $"\"{PtEmisionReglas.Tipo(tipo)}\" ya sali\u00f3 en {PtEmisionReglas.Repeticiones} encargos: revise si hay que cambiar el protocolo o la biblioteca (RN-PT-94)");
            aviso.LinkRoute = "pt-biblioteca";
            db.Notifications.Add(aviso);
        }
        await db.SaveChangesAsync(ct);
    }

    public Task<PtResult> AsignarCapaAsync(Guid id, long version, Guid hallazgoId, int? capa, CancellationToken ct = default) => EnCalidadAsync(id, version, (_, _, hs, consulta) =>
    {
        if (hs.FirstOrDefault(h => h.Id == hallazgoId) is not { } h) { return Cambio.Mal("Hallazgo no encontrado."); }
        if (h.Capa is not null) { return Cambio.Mal("Ese hallazgo ya tiene capa"); }
        if (CapaMal(capa, consulta) is string mal) { return Cambio.Mal(mal); }
        h.Numero = SiguienteEnCapa(hs, capa!.Value);
        h.Capa = capa;
        return Cambio.Con($"Hallazgo del sistema queda como {PtEmisionReglas.Codigo(h)}");
    }, ct);

    private Task<PtResult> ResolverAsync(Guid id, long version, Guid hallazgoId, PtHallazgoEstado estado, string? texto, string? falta, string pide, CancellationToken ct) => EnCalidadAsync(id, version, (_, yo, hs, _) =>
    {
        if (hs.FirstOrDefault(h => h.Id == hallazgoId) is not { } h) { return Cambio.Mal("Hallazgo no encontrado."); }
        if (PtEmisionReglas.Resuelto(h.Estado)) { return Cambio.Mal("Ese hallazgo ya est\u00e1 resuelto"); }
        if (Clip(texto, 2000) is not string t || (estado == PtHallazgoEstado.Parcial && Clip(falta, 2000) is null)) { return Cambio.Mal(pide); }
        (h.Estado, h.Resolucion, h.Falta, h.ResueltoPor, h.ResueltoEn) = (estado, t, estado == PtHallazgoEstado.Parcial ? Clip(falta, 2000) : null, yo.Nombre, reloj.Ahora());
        return Cambio.Con($"Hallazgo {PtEmisionReglas.Codigo(h)} ({h.Severidad}) {(estado == PtHallazgoEstado.Cerrado ? "cerrado con evidencia" : "corregido en parte")}: {t}{(h.Falta is null ? "" : $". Falta: {h.Falta}")}");
    }, ct);

    public Task<PtResult> CerrarHallazgoAsync(Guid id, long version, Guid hallazgoId, string? evidencia, CancellationToken ct = default)
        => ResolverAsync(id, version, hallazgoId, PtHallazgoEstado.Cerrado, evidencia, null, "Sin evidencia de la correcci\u00f3n el hallazgo no se cierra", ct);

    public Task<PtResult> HallazgoParcialAsync(Guid id, long version, Guid hallazgoId, string? corregido, string? falta, CancellationToken ct = default)
        => ResolverAsync(id, version, hallazgoId, PtHallazgoEstado.Parcial, corregido, falta, "Escriba qu\u00e9 se corrigi\u00f3 y qu\u00e9 falta", ct);

    public async Task<PtResult> AceptarHallazgoAsync(Guid id, long version, Guid hallazgoId, string? motivo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct) is not { } foto || yo.Rol is null) { return PtResult.Mal("Encargo no encontrado."); }
        if (await NoFirmaAsync(foto, await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct), yo, ct) is string no) { return PtResult.Mal(no.Replace("decide la emisi\u00f3n (C-EMI)", "acepta un hallazgo")); }
        var h = await db.PtHallazgos.FirstOrDefaultAsync(x => x.Id == hallazgoId && x.EncargoId == id, ct);
        return await EditarAsync(id, version, [PtRol.Socio], "Un hallazgo lo acepta el socio del encargo", false, (_, _) =>
        {
            if (h is null) { return Cambio.Mal("Hallazgo no encontrado."); }
            if (PtEmisionReglas.Resuelto(h.Estado)) { return Cambio.Mal("Ese hallazgo ya est\u00e1 resuelto"); }
            if (Clip(motivo, 2000) is not { Length: >= PtEmisionReglas.MinimoAceptar } m) { return Cambio.Mal($"Explique por qu\u00e9 se acepta, con al menos {PtEmisionReglas.MinimoAceptar} caracteres"); }
            (h.Estado, h.Resolucion, h.Falta, h.ResueltoPor, h.ResueltoEn) = (PtHallazgoEstado.Aceptado, m, null, yo.Nombre, reloj.Ahora());
            return Cambio.Con($"Hallazgo {PtEmisionReglas.Codigo(h)} ({h.Severidad}) aceptado por el socio: {m}");
        }, ct, matriz: false);
    }

    /// <summary>El cotejo con la declaracion no coincide: el sistema abre un hallazgo critico, uno solo mientras siga abierto.</summary>
    private void AbrirCotejo(PtEncargo e, IReadOnlyList<PtHallazgo> abiertos, string diferencias)
    {
        if (abiertos.Any(h => h.DelSistema && h.Tipo == PtHallazgoTipo.CotejoDeclaracion)) { return; }
        db.PtHallazgos.Add(new PtHallazgo { TenantId = e.TenantId, EncargoId = e.Id, Severidad = PtSeveridad.A, Tipo = PtHallazgoTipo.CotejoDeclaracion, DelSistema = true, Ubicacion = "Cotejo del informe local con la declaraci\u00f3n", Dice = Clip(diferencias, 2000)!, Por = "Sistema", Fecha = reloj.Ahora() });
    }

    // ============================================== Ronda de calidad ==============================================

    public async Task<PtResult> EmitirRevisionAsync(Guid id, long version, string? conclusion, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null || await EmiAsync(id, ct) is not { } x) { return PtResult.Mal("Encargo no encontrado."); }
        if (await NoRevisaAsync(x.E, x.Secciones, yo, ct) is string no) { return PtResult.Mal(no); }
        if (x.E.Version != version) { return PtResult.Mal(Recargar); }
        if (PtEncargoTextos.SoloLectura(x.E.Estado) || x.E.Estado == PtEncargoEstado.Borrador) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(x.E.Estado).ToLower(Co)}"); }
        if (Clip(conclusion, 2000) is not string concluye) { return PtResult.Mal("Escriba la conclusi\u00f3n de la revisi\u00f3n"); }
        if (FaltasRevision(x) is { Count: > 0 } faltas) { return PtResult.Mal(string.Join(". ", faltas)); }

        var ronda = x.Rondas.Count + 1;
        var ahora = reloj.Ahora();
        var fotos = x.Hallazgos.Select(h => new PtHallazgoFoto(h.Id, PtEmisionReglas.Codigo(h), h.Severidad, h.Estado)).ToList();
        var antes = x.Rondas.Count == 0 ? [] : JsonSerializer.Deserialize<List<PtHallazgoFoto>>(x.Rondas[^1].HallazgosJson)!;
        var ri = await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id).ToDictionaryAsync(a => a.Id, a => $"RI-{a.Numero:00} v{a.VersionArchivo}", ct);
        var bitacora = await db.PtEncargoBitacora.AsNoTracking().Where(b => b.EncargoId == id && (b.Texto.Contains("allazgo") || b.Texto.Contains("alidad"))).OrderBy(b => b.CreatedAt).ToListAsync(ct);
        string Ri(PtHallazgo h) => h.ArchivoId is Guid a ? ri.GetValueOrDefault(a, "") : "Sistema";
        var control = antes.Select(a => (A: a, H: fotos.First(f => f.Id == a.Id))).ToList();
        var (sem, conteo) = (PtEmisionReglas.Semaforo(x.Hallazgos), PtEmisionReglas.Conteo(x.Hallazgos));
        var pie = $"{x.D.X.Cliente} \u00b7 NIT {PtEncargoTextos.NitConDv(x.D.X.Nit)} \u00b7 AG {x.E.AnioGravable} \u00b7 {x.E.Codigo} \u00b7 Ronda {ronda} \u00b7 {PtZona.Local(ahora):dd/MM/yyyy}";

        var excel = PtEmisionReglas.Libro(
        [
            ("00_Resumen", ["Dato", "Valor"], [["Encargo", pie], ["Sem\u00e1foro", sem.ToString()], ["Sin resolver", conteo], ["Conclusi\u00f3n", concluye], ["Revis\u00f3", yo.Nombre]]),
            ("01_Hallazgos", ["C\u00f3digo", "Severidad", "Capa", "Tipo", "Ubicaci\u00f3n", "Soporte", "Estado"], x.Hallazgos.Select(h => new object?[] { PtEmisionReglas.Codigo(h), h.Severidad.ToString(), PtEmisionReglas.Capa(h.Capa), PtEmisionReglas.Tipo(h.Tipo), h.Ubicacion, Ri(h), PtEmisionReglas.Estado(h.Estado) })),
            ("02_Detalle", ["C\u00f3digo", "Qu\u00e9 dice el documento", "Evidencia", "Efecto", "Correcci\u00f3n propuesta"], x.Hallazgos.Select(h => new object?[] { PtEmisionReglas.Codigo(h), h.Dice, h.Evidencia, h.Efecto, h.Correccion })),
            ("03_Resolucion", ["C\u00f3digo", "Estado", "Resoluci\u00f3n", "Falta", "Por", "Fecha"], x.Hallazgos.Where(h => h.Resolucion is not null).Select(h => new object?[] { PtEmisionReglas.Codigo(h), PtEmisionReglas.Estado(h.Estado), h.Resolucion, h.Falta, h.ResueltoPor, h.ResueltoEn is DateTimeOffset f ? PtZona.Local(f).ToString("dd/MM/yyyy", Co) : null })),
            ("04_Control_cierre", ["C\u00f3digo", "Ronda anterior", "Ahora"], control.Select(c => new object?[] { c.H.Codigo, PtEmisionReglas.Estado(c.A.Estado), PtEmisionReglas.Estado(c.H.Estado) })),
            ("05_Secciones", ["Secci\u00f3n", "Estado", "Por"], x.Secciones.OrderBy(s => PtBiblioteca.Orden(s.Codigo)).Select(s => new object?[] { s.Codigo, s.Estado.ToString(), s.Por })),
            ("06_Bitacora", ["Fecha", "Por", "Texto"], bitacora.Select(b => new object?[] { PtZona.Local(b.Fecha).ToString("dd/MM/yyyy", Co), b.UserNombre, b.Texto })),
        ]);
        static string C(string? s) => (s ?? "").Replace("|", "/").ReplaceLineEndings(" ");
        var tabla = x.Hallazgos.Count == 0 ? "No se registraron hallazgos." : "| C\u00f3digo | Severidad | Ubicaci\u00f3n | Qu\u00e9 dice | Soporte | Estado |\n" + string.Join('\n', x.Hallazgos.Select(h => $"| {PtEmisionReglas.Codigo(h)} | {h.Severidad} | {C(h.Ubicacion)} | {C(h.Dice)} | {Ri(h)} | {PtEmisionReglas.Estado(h.Estado)} |"));
        var word = PtDocumentoWord.Crear("Informe de revisi\u00f3n de calidad", pie,
        [
            ("Resultado", "", $"Sem\u00e1foro {sem.ToString().ToLower(Co)}. Sin resolver: {conteo}.\nConclusi\u00f3n: {concluye}\nRevis\u00f3: {yo.Nombre}."), ("Hallazgos", "", tabla),
            ("Control de cierre frente a la ronda anterior", "", control.Count == 0 ? "Es la primera ronda." : "| C\u00f3digo | Antes | Ahora |\n" + string.Join('\n', control.Select(c => $"| {c.H.Codigo} | {PtEmisionReglas.Estado(c.A.Estado)} | {PtEmisionReglas.Estado(c.H.Estado)} |"))),
        ], null);

        var nombre = $"{NombreArchivo(x.D.X.Cliente)}_{x.E.AnioGravable}";
        var guardados = new List<Guid>();
        try
        {
            var previos = await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id).ToListAsync(ct);
            var informe = await PapelAsync(x.E, yo, previos, PtEmisionReglas.CampoInforme, $"Informe_Revision_AL_{nombre}.docx", PtDocumentoWord.Tipo, word, guardados, ct);
            previos.Add(informe);
            var matriz = await PapelAsync(x.E, yo, previos, PtEmisionReglas.CampoHallazgos, $"Matriz_Hallazgos_AL_{nombre}.xlsx", TipoExcel, excel, guardados, ct);
            var r = await EditarAsync(id, version, [PtRol.Calidad], "La revisi\u00f3n la emite calidad", false, (e, _) =>
            {
                db.PtArchivos.AddRange(informe, matriz);
                db.PtRevisionesCalidad.Add(new PtRevisionCalidad { TenantId = e.TenantId, EncargoId = e.Id, Ronda = ronda, ParaVersion = x.Siguiente, Huella = x.HuellaRevision, HallazgosJson = JsonSerializer.Serialize(fotos), Conclusion = concluye, InformeId = informe.Id, MatrizId = matriz.Id, PorUserId = yo.UserId, Por = yo.Nombre, Fecha = ahora });
                if (e.Estado is PtEncargoEstado.ArranqueAprobado or PtEncargoEstado.EnElaboracion) { e.Estado = PtEncargoEstado.EnRevisionCalidad; }
                return Cambio.Con($"Revisi\u00f3n de calidad, ronda {ronda}: sem\u00e1foro {sem.ToString().ToLower(Co)} ({conteo}). Informe RI-{informe.Numero:00} v{informe.VersionArchivo} y matriz de hallazgos RI-{matriz.Numero:00} v{matriz.VersionArchivo}");
            }, ct, matriz: false);
            if (r.Ok) { guardados.Clear(); }
            return r;
        }
        finally { foreach (var g in guardados) { await archivos.DeleteAsync(g, CancellationToken.None); } }
    }

    internal static string NombreArchivo(string s)
    {
        var limpio = string.Join('_', PtAnexoExcel.Plano(s).Split(' ', '.', ',', '/', '\\', ':', '*', '?', '"', '<', '>', '|').Where(x => x.Length > 0));
        return limpio.Length > 60 ? limpio[..60] : limpio;
    }

    /// <summary>Guarda el archivo y arma su fila del expediente, sin agregarla al contexto.</summary>
    private async Task<PtArchivo> PapelAsync(PtEncargo e, PtYoDto yo, IReadOnlyCollection<PtArchivo> previos, string campo, string nombre, string tipo, byte[] bytes, List<Guid> guardados, CancellationToken ct)
    {
        var f = await archivos.SaveAsync(new FileStorageSaveRequest(PtFormulariosService.Modulo, e.Id.ToString("N"), PtFormulariosService.RefUnica(), nombre, tipo, bytes), ct);
        guardados.Add(f.Id);
        var mismo = previos.Where(a => a.Formulario is null && a.Campo == campo).MaxBy(a => a.VersionArchivo);
        return new PtArchivo
        {
            TenantId = e.TenantId,
            EncargoId = e.Id,
            Numero = mismo?.Numero ?? previos.Select(a => a.Numero).DefaultIfEmpty().Max() + 1,
            VersionArchivo = (mismo?.VersionArchivo ?? 0) + 1,
            Campo = campo,
            Nombre = nombre,
            Bytes = bytes.Length,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)),
            StoredFileId = f.Id,
            PorNombre = yo.Nombre,
            PorUserId = yo.UserId,
            Fecha = reloj.Ahora(),
        };
    }

    // ============================================== C-EMI ==============================================

    /// <summary>Cambio de estado del encargo que ademas mueve sus flujos. Relee el encargo con rastreo.</summary>
    private async Task<PtResult> MoverAsync(Guid id, long version, PtYoDto yo, Func<PtEncargo, Cambio> aplicar, string? devolverEmi, CancellationToken ct, string? devolverAm = null)
    {
        db.SoltarRastreo();
        if (await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return PtResult.Mal("Encargo no encontrado."); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        var c = aplicar(e);
        if (c.Error is not null) { return PtResult.Mal(c.Error); }
        PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), c.Texto!);
        try { return await flujos.GuardarYMoverAsync(id, await MiIdAsync(yo, ct), null, ct, devolverEmi, devolverAm) is string error ? PtResult.Mal(error) : PtResult.Bien(c.Texto!); }
        catch (DbUpdateException) { db.SoltarRastreo(); return PtResult.Mal(Recargar); }
    }

    private void DecidirEmi(PtEncargo e, IReadOnlyList<PtCompuertaEvento> previas, PtYoDto yo, PtCompuertaAccion accion, string? nota) => db.PtCompuertaEventos.Add(new PtCompuertaEvento
    {
        TenantId = e.TenantId,
        EncargoId = e.Id,
        Compuerta = PtCompuerta.EMI,
        Orden = (previas.Count == 0 ? 0 : previas[^1].Orden) + 1,
        Accion = accion,
        Nota = Clip(nota, 1000),
        UserId = yo.UserId,
        UserNombre = yo.Nombre,
        Fecha = reloj.Ahora(),
    });

    private void AvisarA(PtEncargo e, IEnumerable<Guid?> quienes, string titulo, string texto) { foreach (var u in quienes.OfType<Guid>().Distinct()) { db.Notifications.Add(PtTareas.Aviso(e, u, titulo, texto)); } }

    public async Task<PtResult> AprobarEmisionAsync(Guid id, long version, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null || await EmiAsync(id, ct) is not { } x) { return PtResult.Mal("Encargo no encontrado."); }
        if (await NoFirmaAsync(x.E, x.Secciones, yo, ct) is string no) { return PtResult.Mal(no); }
        if (PtEncargoTextos.SoloLectura(x.E.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(x.E.Estado).ToLower(Co)}"); }
        if (x.E.EmisionHuellaJson is not null && x.Vencio.Count == 0) { return PtResult.Bien($"La emisi\u00f3n ya fue aprobada por {x.Decisiones[^1].UserNombre}"); } // doble clic
        if (FaltasEmision(x) is { Count: > 0 } faltas) { return PtResult.Mal($"C-EMI bloqueada: {string.Join(". ", faltas)}"); }
        return await MoverAsync(id, version, yo, e =>
        {
            (e.EmisionHuellaJson, e.DevueltaHuellaJson, e.Estado) = (JsonSerializer.Serialize(x.Huella), null, PtEncargoEstado.EmisionAprobada);
            DecidirEmi(e, x.Decisiones, yo, PtCompuertaAccion.Aprobada, $"Versi\u00f3n {x.Siguiente}");
            AvisarA(e, [e.GerenteId], $"{e.Codigo}: emisi\u00f3n aprobada", $"{yo.Nombre} aprob\u00f3 la emisi\u00f3n (C-EMI). Ya se pueden publicar los entregables.");
            return Cambio.Con($"Compuerta C-EMI aprobada para la versi\u00f3n {x.Siguiente}. Si algo cambia antes de publicar, la aprobaci\u00f3n se pierde (RN-PT-105)");
        }, null, ct);
    }

    public async Task<PtResult> DevolverEmisionAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null || await EmiAsync(id, ct) is not { } x) { return PtResult.Mal("Encargo no encontrado."); }
        if (await NoFirmaAsync(x.E, x.Secciones, yo, ct) is string no) { return PtResult.Mal(no); }
        if (x.E.Estado is not (PtEncargoEstado.EnElaboracion or PtEncargoEstado.EnRevisionCalidad or PtEncargoEstado.EmisionAprobada)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(x.E.Estado).ToLower(Co)}: no hay emisi\u00f3n que devolver"); }
        if (Clip(motivo, 1000) is not string m) { return PtResult.Mal("Escriba el motivo de la devoluci\u00f3n: lo ve el gerente"); }
        return await MoverAsync(id, version, yo, e =>
        {
            if (e.EmisionHuellaJson is not null) { (e.EmisionHuellaJson, e.Estado) = (null, PtEncargoEstado.EnRevisionCalidad); }
            e.DevueltaHuellaJson = JsonSerializer.Serialize(x.HuellaDevuelta);
            DecidirEmi(e, x.Decisiones, yo, PtCompuertaAccion.Rechazada, m);
            AvisarA(e, [e.GerenteId, e.DocumentadorId], $"{e.Codigo}: emisi\u00f3n devuelta", $"{yo.Nombre} devolvi\u00f3 la emisi\u00f3n: {m}");
            return Cambio.Con($"Compuerta C-EMI devuelta por el socio: {m}");
        }, "C-EMI devuelta: " + m, ct);
    }

    /// <summary>RN-PT-105: algo cambio despues de aprobar. Devuelve el aviso, o null si la aprobacion sigue valiendo.</summary>
    private async Task<string?> RevocarSiCambioAsync(Guid id, PtYoDto yo, CancellationToken ct)
    {
        db.SoltarRastreo();
        if (await EmiAsync(id, ct) is not { } x || x.E.EmisionHuellaJson is null) { return null; }
        var motivo = x.Vencio.Count > 0 ? $"cambi\u00f3 {string.Join(", ", x.Vencio)}" : FaltasEmision(x).FirstOrDefault();
        if (motivo is null) { return null; }
        var r = await MoverAsync(id, x.E.Version, yo, e =>
        {
            (e.EmisionHuellaJson, e.Estado) = (null, PtEncargoEstado.EnRevisionCalidad);
            DecidirEmi(e, x.Decisiones, yo, PtCompuertaAccion.RequiereReaprobacion, motivo);
            AvisarA(e, [e.SocioId, e.GerenteId], $"{e.Codigo}: hay que volver a aprobar la emisi\u00f3n", $"La aprobaci\u00f3n C-EMI qued\u00f3 sin efecto: {motivo}.");
            return Cambio.Con($"C-EMI vuelve a Pendiente (RN-PT-105): {motivo}");
        }, "C-EMI sin efecto: " + motivo, ct);
        return r.Mensaje;
    }

    // ============================================== Publicar y corregir ==============================================

    public async Task<PtResult> PublicarAsync(Guid id, long version, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, [PtRol.Gerente])) { return PtResult.Mal($"Los entregables los publica el gerente. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await EmiAsync(id, ct) is not { } x) { return PtResult.Mal("Encargo no encontrado."); }
        if (PtEncargoTextos.SoloLectura(x.E.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(x.E.Estado).ToLower(Co)}"); }
        if (x.E.EmisionHuellaJson is null) { return PtResult.Mal("Falta la aprobaci\u00f3n del socio (C-EMI)"); }
        if (await RevocarSiCambioAsync(id, yo, ct) is string revocada) { return PtResult.Mal(revocada); }
        if (x.E.Version != version) { return PtResult.Mal(Recargar); }

        var e0 = x.E;
        var (numero, ahora) = (x.Siguiente, reloj.Ahora());
        var nombres = PorPublicar(x).ToDictionary(a => a.Tipo, a => a.Nombre);
        var salida = new List<(PtEntregableTipo Tipo, string Nombre, string Mime, byte[] Bytes)>();
        foreach (var d in new[] { x.D, x.D.DelMaestro() }.Where(d => d.Aplica))
        {
            var ss = Secciones(d, x.Secciones).Select(s => (s.Nodo.Titulo, s.Texto)).ToList();
            var titulo = Titulo(d);
            var (word, enPdf) = d.Maestro ? (PtEntregableTipo.MaestroWord, PtEntregableTipo.MaestroPdf) : (PtEntregableTipo.InformeWord, PtEntregableTipo.InformePdf);
            var sub = $"{x.D.X.Cliente} \u00b7 NIT {PtEncargoTextos.NitConDv(x.D.X.Nit)} \u00b7 A\u00f1o gravable {e0.AnioGravable} \u00b7 Versi\u00f3n {numero}";
            salida.Add((word, nombres[word], PtDocumentoWord.Tipo, PtDocumentoWord.Crear(titulo, sub, ss.Select(s => (s.Titulo, "", s.Texto)), null)));
            byte[] impreso;
            try { impreso = await pdf.RenderHtmlToPdfAsync(PtEmisionReglas.Html(titulo, sub, ss), ct); }
            catch (Exception ex) when (ex is not OperationCanceledException) { return PtResult.Mal($"No se pudo generar el PDF del {d.Nombre}: nada se public\u00f3. Intente de nuevo y, si se repite, av\u00edsele al administrador"); }
            salida.Add((enPdf, nombres[enPdf], "application/pdf", impreso));
        }
        if (x.Presenta)
        {
            var (js, es) = await CbcAsync(id, ct);
            salida.Add((PtEntregableTipo.PaisPorPais, nombres[PtEntregableTipo.PaisPorPais], TipoExcel, PtCbc.Excel(x.D.X.Cliente, PtEncargoTextos.NitConDv(x.D.X.Nit), e0, js, es)));
        }
        salida.Add((PtEntregableTipo.Matriz, nombres[PtEntregableTipo.Matriz], TipoExcel, PtEmisionReglas.MatrizYRango(e0, x.D.F.Analisis)));
        if (x.LlevaPaquete)
        {
            if (x.Paquete?.StoredFileId is not Guid xml || await archivos.OpenReadAsync(xml, ct) is not { } f) { return PtResult.Mal("El archivo del paquete 1125 no est\u00e1 disponible: gen\u00e9relo de nuevo"); }
            using var ms = new MemoryStream();
            await using (f.Content) { await f.Content.CopyToAsync(ms, ct); }
            salida.Add((PtEntregableTipo.Paquete1125, nombres[PtEntregableTipo.Paquete1125], "application/xml", ms.ToArray()));
        }

        var guardados = new List<Guid>();
        try
        {
            var pub = new PtPublicacion
            {
                TenantId = e0.TenantId,
                EncargoId = id,
                Numero = numero,
                Motivo = e0.MotivoVersion,
                HuellaJson = e0.EmisionHuellaJson,
                AprobadaPor = x.Decisiones[^1].UserNombre,
                AprobadaEn = x.Decisiones[^1].Fecha,
                PublicadaPorUserId = yo.UserId,
                PublicadaPor = yo.Nombre,
                PublicadaEn = ahora,
                Ajuste = x.D.F.Analisis.Where(z => z.R.Confirmado).Sum(z => z.Analisis?.AjusteMonto ?? 0),
            };
            foreach (var s in salida)
            {
                var f = await archivos.SaveAsync(new FileStorageSaveRequest(PtFormulariosService.Modulo, id.ToString("N"), PtFormulariosService.RefUnica(), s.Nombre, s.Mime, s.Bytes), ct);
                guardados.Add(f.Id);
                pub.Entregables.Add(new PtEntregable { TenantId = e0.TenantId, Tipo = s.Tipo, Nombre = s.Nombre, Bytes = s.Bytes.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(s.Bytes)), StoredFileId = f.Id });
            }
            var personas = await DestinatariosAsync(e0.ClienteId, ct);
            var r = await MoverAsync(id, version, yo, e =>
            {
                foreach (var a in db.PtPublicaciones.Where(p => p.EncargoId == id && p.ReemplazadaEn == null).ToList()) { a.ReemplazadaEn = ahora; }
                db.PtPublicaciones.Add(pub);
                (e.Estado, e.XmlRechazadoEn) = (PtEncargoEstado.Entregado, null);
                PtAvisosCliente.Avisar(db, e, personas, null, numero == 1 ? "Sus entregables est\u00e1n listos" : "Hay una versi\u00f3n nueva de sus entregables",
                    $"La firma public\u00f3 los entregables de precios de transferencia del a\u00f1o gravable {e.AnioGravable}. Desc\u00e1rguelos en su portal y, cuando los presente ante la DIAN, cargue all\u00ed el acuse.", ahora);
                return Cambio.Con($"Versi\u00f3n {numero} publicada: {string.Join(", ", pub.Entregables.Select(a => $"{a.Nombre} (SHA-256 {a.Sha256[..8]})"))}{(e.MotivoVersion is null ? "" : $". Motivo: {e.MotivoVersion}")}");
            }, null, ct);
            if (r.Ok) { guardados.Clear(); }
            return r;
        }
        finally { foreach (var g in guardados) { await archivos.DeleteAsync(g, CancellationToken.None); } }
    }

    public async Task<PtResult> NuevaVersionAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, [PtRol.Gerente])) { return PtResult.Mal($"Una versi\u00f3n nueva la abre el gerente. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await EmiAsync(id, ct) is not { } x) { return PtResult.Mal("Encargo no encontrado."); }
        if (x.E.Estado != PtEncargoEstado.Entregado) { return PtResult.Mal($"{PtEncargoTextos.Actual(x.E.Estado)}. Solo se corrige lo entregado y sin cerrar"); }
        if (x.Publicaciones.Count == 0) { return PtResult.Mal("No tiene entregables publicados en el sistema"); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo de la versi\u00f3n nueva"); }
        if (await CongeladoAsync(db, id, ct) is { } req)
        {
            PtRecalculo.Anotar(db, await db.PtEncargos.FirstAsync(z => z.Id == id, ct), yo, reloj.Ahora(), $"Intento de abrir una versi\u00f3n nueva bloqueado. {Congelado(req)}");
            await db.SaveChangesAsync(ct);
            return PtResult.Mal(Congelado(req));
        }
        return await MoverAsync(id, version, yo, e =>
        {
            (e.Estado, e.EmisionHuellaJson, e.MotivoVersion) = (PtEncargoEstado.EnElaboracion, null, m);
            DecidirEmi(e, x.Decisiones, yo, PtCompuertaAccion.RequiereReaprobacion, $"Versi\u00f3n {x.Siguiente + 1}: {m}");
            AvisarA(e, [e.SocioId, e.DocumentadorId, e.CalidadId], $"{e.Codigo}: versi\u00f3n nueva", $"{yo.Nombre} abri\u00f3 la versi\u00f3n {x.Siguiente + 1}: {m}");
            return Cambio.Con($"Versi\u00f3n {x.Siguiente + 1} abierta (RN-PT-106): {m}. La versi\u00f3n {x.Siguiente} sigue disponible para el cliente hasta que se publique la nueva");
        }, $"Versi\u00f3n {x.Siguiente + 1}: {m}", ct);
    }

    public async Task<PtResult> CerrarEncargoAsync(Guid id, long version, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null || await EmiAsync(id, ct) is not { } x) { return PtResult.Mal("Encargo no encontrado."); }
        if (yo.Rol != PtRol.Socio || x.E.SocioId is null || x.E.SocioId != await MiIdAsync(yo, ct)) { return PtResult.Mal("El encargo lo cierra su socio"); }
        if (FaltasCierre(x, x.D.F.Reglas.Emision, await db.PtAcuses.AsNoTracking().Where(a => a.EncargoId == id).ToListAsync(ct)) is { Count: > 0 } faltas) { return PtResult.Mal($"No se puede cerrar: {string.Join(". ", faltas)}"); }
        var op = x.D.F.Reglas.Emision;
        return await MoverAsync(id, version, yo, e =>
        {
            (e.Estado, e.CerradoEn, e.CerradoPor) = (PtEncargoEstado.Cerrado, reloj.Ahora(), yo.Nombre);
            return Cambio.Con($"Encargo cerrado. Se archiva en {op.DiasArchivo} d\u00edas y se conserva {op.Anios} a\u00f1os");
        }, null, ct);
    }
}
