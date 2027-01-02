using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

public enum PtDocumentoEstado { NoAplica, EnConstruccion, ListoParaVerificar, Candidato }

public sealed record PtTextoDto(int Numero, string Accion, string Por, DateTimeOffset Fecha, string Texto);

public sealed record PtSeccionDto(PtNodo Nodo, PtSeccionEstado Estado, string Texto, long Version, string? Por, DateTimeOffset? En, IReadOnlyList<PtInsumoDoc> Insumos)
{
    /// <summary>RN-PT-81: datos que cambiaron desde que se escribio. Vacio: al dia.</summary>
    public IReadOnlyList<string> Cambios { get; init; } = [];
    public IReadOnlyList<string> Residuos { get; init; } = [];
    public IReadOnlyList<PtTextoDto> Historial { get; init; } = [];
    /// <summary>El texto es un borrador que escribio la IA y nadie ha aceptado.</summary>
    public bool BorradorDeIa { get; init; }
    public bool Desactualizada => Cambios.Count > 0;
    public IReadOnlyList<string> Marcas => PtDocumentoReglas.Marcas(Texto);
    public IEnumerable<PtInsumoDoc> Faltan => Insumos.Where(i => !i.Ok);
    public bool Lista => Estado == PtSeccionEstado.Aprobada && !Desactualizada;
}

/// <param name="Faltas">Lo que impide que el documento este en Candidato (RN-PT-86).</param>
public sealed record PtDocumentoDto(PtDocumentoEstado Estado, int Biblioteca, bool Anclada, int Avance, IReadOnlyList<PtSeccionDto> Secciones, IReadOnlyList<string> Faltas,
    IReadOnlyList<(Guid Id, string Nombre)> Soportes, string? VerificadoPor, DateTimeOffset? VerificadoEn, bool ApruebaQuienEscribe);

public sealed record PtBibliotecaDto(int Vigente, IReadOnlyList<PtNodo> Nodos, IReadOnlyList<PtBibliotecaVersion> Versiones, IReadOnlyList<(int? Version, int Encargos)> Anclados)
{
    public PtBibliotecaVersion? Pendiente => Versiones.FirstOrDefault(v => v.Estado == PtBibliotecaEstado.EnAprobacion);
}

public partial interface IPtEncargosService
{
    /// <param name="maestro">True: el informe maestro, con sus cinco secciones fijas. False: el informe local.</param>
    Task<PtDocumentoDto?> DocumentoAsync(Guid id, CancellationToken ct = default, bool maestro = false);
    /// <summary>Lo que cambia si el gerente reabre un formulario aceptado (RN-PT-104). Solo consulta.</summary>
    Task<IReadOnlyList<string>> ImpactoReaperturaAsync(Guid id, PtForm k, CancellationToken ct = default);
    /// <summary>Escribe el borrador desde la plantilla (RN-PT-84 y 85). Sin codigo: todas las pendientes que tengan sus insumos.</summary>
    Task<PtResult> RedactarAsync(Guid id, string? codigo, long version, CancellationToken ct = default, bool maestro = false);
    /// <param name="version">Version de la seccion que se estaba editando: si otra persona guardo antes, no se pisa.</param>
    Task<PtResult> EditarSeccionAsync(Guid id, string codigo, long version, string? texto, CancellationToken ct = default);
    /// <summary>Cierra una marca con el dato y su soporte del expediente (RN-PT-82).</summary>
    Task<PtResult> ValidarMarcaAsync(Guid id, string codigo, long version, int indice, string? dato, Guid? archivoId, CancellationToken ct = default);
    Task<PtResult> AceptarSeccionAsync(Guid id, string codigo, long version, CancellationToken ct = default);
    Task<PtResult> AprobarSeccionAsync(Guid id, string codigo, long version, CancellationToken ct = default);
    Task<PtResult> QuitarResiduosAsync(Guid id, CancellationToken ct = default, bool maestro = false);
    /// <summary>Verificacion cruzada (RN-PT-86 a 88). Sin diferencias, el documento queda en Candidato.</summary>
    Task<PtResult> VerificarDocumentoAsync(Guid id, CancellationToken ct = default, bool maestro = false);
    /// <summary>El informe en Word, con marca de agua (RN-PT-89). Null si no hay nada escrito o quien pide no es de la firma.</summary>
    Task<FileStorageStream?> DocumentoWordAsync(Guid id, CancellationToken ct = default, bool maestro = false);

    Task<PtBibliotecaDto?> BibliotecaAsync(CancellationToken ct = default);
    /// <summary>Prepara una version nueva con esta seccion agregada o cambiada. Rige cuando el socio la apruebe.</summary>
    Task<PtResult> PrepararSeccionAsync(PtNodo nodo, bool nueva, CancellationToken ct = default);
    Task<PtResult> DecidirBibliotecaAsync(int numero, bool aprobar, string? nota, CancellationToken ct = default);
}

/// <summary>Biblioteca metodologica e informe local (RN-PT-04 y 80 a 90).</summary>
public sealed partial class PtEncargosService
{
    private const int MaxTexto = 40_000;
    private const string SinSeccion = "Esa secci\u00f3n no est\u00e1 en la biblioteca de este encargo";
    private const string OtroGuardo = "Otra persona guard\u00f3 esta secci\u00f3n antes. Nada se pis\u00f3: revise el texto guardado y repita su cambio";

    // ============================================== Biblioteca ==============================================

    private async Task<int> VigenteAsync(CancellationToken ct)
        => await db.PtBibliotecaVersiones.AsNoTracking().Where(v => v.Estado == PtBibliotecaEstado.Aprobada).MaxAsync(v => (int?)v.Numero, ct) ?? PtBiblioteca.Inicial;

    private async Task<IReadOnlyList<PtNodo>> NodosAsync(int numero, CancellationToken ct)
        => numero == PtBiblioteca.Inicial ? PtBiblioteca.Base
            : PtBiblioteca.Leer(await db.PtBibliotecaVersiones.AsNoTracking().Where(v => v.Numero == numero && v.Estado == PtBibliotecaEstado.Aprobada).Select(v => v.SeccionesJson).FirstAsync(ct));

    /// <summary>RN-PT-04. Un encargo activado antes de que hubiera biblioteca usa la inicial.</summary>
    private async Task<int> AncladaAsync(PtEncargo e, CancellationToken ct)
        => e.BibliotecaVersion ?? (e.Estado == PtEncargoEstado.Borrador ? await VigenteAsync(ct) : PtBiblioteca.Inicial);

    public async Task<PtBibliotecaDto?> BibliotecaAsync(CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null) { return null; }
        var vigente = await VigenteAsync(ct);
        var anclados = (await db.PtEncargos.AsNoTracking().Select(e => new { e.Estado, e.BibliotecaVersion }).ToListAsync(ct))
            .GroupBy(e => e.Estado == PtEncargoEstado.Borrador ? (int?)null : e.BibliotecaVersion ?? PtBiblioteca.Inicial).OrderBy(g => g.Key).Select(g => (g.Key, g.Count())).ToList();
        return new PtBibliotecaDto(vigente, await NodosAsync(vigente, ct), await db.PtBibliotecaVersiones.AsNoTracking().OrderByDescending(v => v.PreparadaEn).ToListAsync(ct), anclados);
    }

    public Task<PtResult> PrepararSeccionAsync(PtNodo nodo, bool nueva, CancellationToken ct = default) => PrepararAsync(nodo, nueva, null, ct);

    private async Task<PtResult> PrepararAsync(PtNodo nodo, bool nueva, Action<PtBibliotecaVersion>? alGuardar, CancellationToken ct)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol != PtRol.Metodologia) { return PtResult.Mal($"Solo metodolog\u00eda cambia la biblioteca. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        nodo = nodo with
        {
            Codigo = (nodo.Codigo ?? "").Trim().ToUpperInvariant(),
            Titulo = Clip(nodo.Titulo, 150) ?? "",
            Norma = Clip(nodo.Norma, 500) ?? "",
            Protocolo = Clip(nodo.Protocolo, 2000) ?? "",
            Plantilla = Clip(nodo.Plantilla, 8000)?.Replace("\r", "") ?? "",
        };
        if (PtBiblioteca.Error(nodo) is string error) { return PtResult.Mal(error); }
        if (await db.PtBibliotecaVersiones.AnyAsync(v => v.Estado == PtBibliotecaEstado.EnAprobacion, ct)) { return PtResult.Mal("Ya hay una versi\u00f3n esperando la aprobaci\u00f3n del socio: decidan esa antes de preparar otra"); }
        var vigente = await VigenteAsync(ct);
        var nodos = (await NodosAsync(vigente, ct)).ToList();
        var antes = nodos.FirstOrDefault(n => n.Codigo == nodo.Codigo);
        if (nueva && antes is not null) { return PtResult.Mal($"Ya existe la secci\u00f3n {nodo.Codigo}"); }
        if (!nueva && antes is null) { return PtResult.Mal(SinSeccion); }
        // Un numero devuelto no se vuelve a usar: en el historial cada version se distingue por el suyo.
        var numero = Math.Max(vigente, await db.PtBibliotecaVersiones.MaxAsync(v => (int?)v.Numero, ct) ?? 0) + 1;
        nodo = nodo with { Desde = numero };
        if (antes is not null)
        {
            if (PtBiblioteca.Escribir([antes with { Desde = numero }]) == PtBiblioteca.Escribir([nodo])) { return PtResult.Bien("Sin cambios"); }
            nodos.Remove(antes);
        }
        nodos.Add(nodo);
        if (PtBiblioteca.SinCubrir(nodos) is { Count: > 0 } sin) { return PtResult.Mal($"Ninguna secci\u00f3n cubrir\u00eda {string.Join(", ", sin)} del contenido m\u00ednimo del informe local (RN-PT-90)"); }
        var version = new PtBibliotecaVersion
        {
            TenantId = tenant.TenantId!.Value,
            Numero = numero,
            Cambio = nueva ? $"Secci\u00f3n nueva {nodo.Codigo}: {nodo.Titulo}" : $"Cambios en la secci\u00f3n {nodo.Codigo}: {string.Join(", ", QueCambio(antes!, nodo))}",
            SeccionesJson = PtBiblioteca.Escribir(nodos),
            PreparadaPorUserId = yo.UserId,
            PreparadaPor = yo.Nombre,
            PreparadaEn = reloj.Ahora(),
        };
        alGuardar?.Invoke(version);
        db.PtBibliotecaVersiones.Add(version);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { return PtResult.Mal("Otra persona prepar\u00f3 una versi\u00f3n al mismo tiempo. Vuelva a abrir la biblioteca"); }
        return PtResult.Bien($"Versi\u00f3n {numero} preparada: falta la aprobaci\u00f3n del socio. Mientras tanto rige la {vigente}");
    }

    private static IEnumerable<string> QueCambio(PtNodo a, PtNodo b)
    {
        if (a.Titulo != b.Titulo) { yield return "t\u00edtulo"; }
        if (a.Peso != b.Peso) { yield return $"peso {a.Peso} -> {b.Peso}"; }
        if (!a.Insumos.SequenceEqual(b.Insumos)) { yield return "insumos"; }
        if (!a.Numerales.SequenceEqual(b.Numerales)) { yield return "numerales"; }
        if (a.Norma != b.Norma) { yield return "normas"; }
        if (a.Protocolo != b.Protocolo) { yield return "protocolo"; }
        if (a.Plantilla != b.Plantilla) { yield return "plantilla"; }
    }

    public async Task<PtResult> DecidirBibliotecaAsync(int numero, bool aprobar, string? nota, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol != PtRol.Socio) { return PtResult.Mal($"Solo el socio decide una versi\u00f3n de la biblioteca. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        var n = Clip(nota, 500);
        if (!aprobar && n is null) { return PtResult.Mal("Para devolver la versi\u00f3n escriba el motivo"); }
        var ahora = reloj.Ahora();
        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        // La condicion va en la misma sentencia: dos socios a la vez no deciden dos veces.
        var filas = await db.PtBibliotecaVersiones.Where(v => v.Numero == numero && v.Estado == PtBibliotecaEstado.EnAprobacion).ExecuteUpdateAsync(s => s
            .SetProperty(v => v.Estado, aprobar ? PtBibliotecaEstado.Aprobada : PtBibliotecaEstado.Devuelta).SetProperty(v => v.DecididaPor, yo.Nombre)
            .SetProperty(v => v.DecididaEn, ahora).SetProperty(v => v.Nota, n), ct);
        await db.PtPropuestasMejora.Where(p => filas > 0 && p.VersionBiblioteca == numero && p.Estado == PtPropuestaEstado.EnAprobacion).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.Estado, aprobar ? PtPropuestaEstado.Aceptada : PtPropuestaEstado.Devuelta), ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return filas == 0 ? PtResult.Mal("Esa versi\u00f3n ya se decidi\u00f3")
            : PtResult.Bien(aprobar ? $"Biblioteca versi\u00f3n {numero} aprobada: rige para los encargos que se activen desde ahora; los activos siguen con la suya (RN-PT-04)"
                : $"Versi\u00f3n {numero} devuelta a metodolog\u00eda: sigue rigiendo la anterior");
    }

    // ============================================== Lectura del documento ==============================================

    private sealed record Doc(PtDocContexto X, IReadOnlyList<PtNodo> Nodos, IReadOnlyDictionary<string, string> Datos, IReadOnlyList<string> Otros, int Biblioteca, bool Aplica, PtOpcionesDocumento Opciones, string? PaqueteViejo, Foto F)
    {
        public bool Maestro { get; init; }
        public bool AplicaMaestro { get; init; }
        public string Nombre => Maestro ? "informe maestro" : "informe local";
        /// <summary>El mismo encargo visto desde el informe maestro: sus secciones no salen de la biblioteca.</summary>
        public Doc DelMaestro() => this with { Maestro = true, Nodos = PtMaestro.Nodos, Aplica = AplicaMaestro, PaqueteViejo = null };
        /// <summary>Las secciones guardadas de este informe: los dos viven en la misma tabla.</summary>
        public IReadOnlyList<PtDocumentoSeccion> Suyas(IEnumerable<PtDocumentoSeccion> filas) => filas.Where(s => PtMaestro.Es(s.Codigo) == Maestro).ToList();
    }

    private async Task<Doc?> DocAsync(Guid id, bool maestro, CancellationToken ct) => await DocAsync(id, ct) is { } d ? maestro ? d.DelMaestro() : d : null;

    /// <param name="sin">El documento como quedaria con ese formulario devuelto al cliente.</param>
    private async Task<Doc?> DocAsync(Guid id, CancellationToken ct, PtForm? sin = null)
    {
        if (await FotoAsync(id, ct) is not { } f || await PtInsumos.CargarAsync(db, id, false, ct) is not { } ins) { return null; }
        if (sin is PtForm k && ins.De(k).Fila is { } fila) { fila.Estado = PtFormEstado.Devuelto; } // sin rastrear: no se guarda
        var cliente = await db.PtClientes.AsNoTracking().Where(c => c.Id == f.E.ClienteId).Select(c => new { c.Tercero!.Nombre, c.Nit, c.Actividad }).FirstAsync(ct);
        // Un archivo del cliente entra cuando la firma acepta el formulario con que llego.
        var aceptados = ins.Formularios.Where(x => x.Estado == PtFormEstado.Aceptado).Select(x => (PtForm?)x.Clave).ToHashSet();
        var expediente = (await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id && a.MovidoAArchivoId == null).ToListAsync(ct)).Where(a => !PtEmisionReglas.Interno(a) && !PtEmisionReglas.EsSuelto(a))
            .Where(a => a.Formulario is null || aceptados.Contains(a.Formulario)).GroupBy(a => a.Numero).Select(g => g.MaxBy(a => a.VersionArchivo)!).OrderBy(a => a.Numero).ToList();
        var nombres = expediente.ToDictionary(a => a.Id, a => $"RI-{a.Numero:00} {a.Nombre}");
        var soportes = await db.PtSoportesJnc.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct);
        var x = new PtDocContexto(f.E, cliente.Nombre, cliente.Nit, cliente.Actividad, ins, f.Analisis, Jnc(f.E, f.Reglas, soportes, nombres), nombres.Values.ToList())
        {
            MatrizSoporte = await NombreRiAsync(f.E.MatrizSoporteId, ct),
            DelGrupo = expediente.Where(a => a.Formulario == PtForm.F6 && a.Campo is not null).GroupBy(a => a.Campo!).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(a => nombres[a.Id]))),
        };
        var numero = await AncladaAsync(f.E, ct);
        var aplican = await db.PtEncargoObligaciones.Where(o => o.EncargoId == id && (o.Exigida || o.Contratada)).Select(o => o.Obligacion).ToListAsync(ct);
        return new Doc(x, await NodosAsync(numero, ct), PtDocumentoReglas.Datos(x), await OtrosClientesAsync(f.E, ct), numero,
            aplican.Contains(PtObligacion.IL), f.Reglas.Documento, await PaqueteViejoAsync(id, f, ct), f)
        { AplicaMaestro = aplican.Contains(PtObligacion.IM) };
    }

    private async Task<string?> PaqueteViejoAsync(Guid id, Foto f, CancellationToken ct)
        => await db.PtPaquetes1125.AsNoTracking().Where(p => p.EncargoId == id).OrderByDescending(p => p.Numero).FirstOrDefaultAsync(ct) is not { } p
            || (p.Estado == PtPaqueteEstado.Generado && p.Huella == Pt1125.Huella(f.Registros())) ? null
            : $"El paquete 1125 n.\u00ba {p.Numero} qued\u00f3 desactualizado (RN-PT-81): genere uno nuevo en la Matriz";

    /// <summary>Clientes de la firma que este informe no puede nombrar: se excluyen los de su grupo y sus propios vinculados.</summary>
    private async Task<IReadOnlyList<string>> OtrosClientesAsync(PtEncargo e, CancellationToken ct)
    {
        var matriz = PtAnexoExcel.Plano(e.Matriz ?? "");
        var grupo = (await db.PtEncargos.AsNoTracking().Where(x => x.Matriz != null).Select(x => new { x.ClienteId, x.Matriz }).Distinct().ToListAsync(ct))
            .Where(x => matriz.Length > 0 && PtAnexoExcel.Plano(x.Matriz!) == matriz).Select(x => x.ClienteId).ToHashSet();
        var propios = e.Vinculados.Select(v => PtAnexoExcel.Plano(v.Nombre)).Append(matriz).ToHashSet();
        var filas = await db.PtClientes.AsNoTracking().Select(c => new { c.Id, c.Tercero!.Nombre }).ToListAsync(ct);
        foreach (var c in filas.Where(c => c.Id == e.ClienteId)) { propios.Add(PtAnexoExcel.Plano(c.Nombre)); }
        return filas.Where(c => !grupo.Contains(c.Id) && c.Nombre.Count(char.IsLetterOrDigit) > 3 && !propios.Contains(PtAnexoExcel.Plano(c.Nombre))).Select(c => c.Nombre).Distinct().ToList();
    }

    public async Task<IReadOnlyList<string>> ImpactoReaperturaAsync(Guid id, PtForm k, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null || !Enum.IsDefined(k) || await PtInsumos.CargarAsync(db, id, false, ct) is not { } ins || ins.De(k).Estado != PtFormEstado.Aceptado
            || await DocAsync(id, ct) is not { } hoy || await DocAsync(id, ct, k) is not { } luego) { return []; }
        var e = hoy.X.E;
        var r = new List<string>
        {
            ins.ArrAprobada ? "C-ARR queda \"Requiere re-aprobaci\u00f3n\": el socio debe aprobar de nuevo el arranque" : $"C-ARR no se puede aprobar hasta que el {k} vuelva a estar aceptado",
        };
        if (k == PtForm.F6 && ins.AmAprobada) { r.Add("C-AM vuelve a Pendiente: el socio decide de nuevo el informe maestro"); }
        if (e.EmisionHuellaJson is not null) { r.Add("C-EMI queda sin efecto y el encargo vuelve a revisi\u00f3n de calidad"); }
        if (k is PtForm.F1 or PtForm.MAT)
        {
            if (ins.De(k == PtForm.F1 ? PtForm.MAT : PtForm.F1).Estado == PtFormEstado.Aceptado) { r.Add("La sujeci\u00f3n deja de estar en firme hasta aceptarlo otra vez"); }
            if (k == PtForm.MAT) { r.Add("Matriz de operaciones: si el cliente la cambia, se recalculan las obligaciones y sus vencimientos"); }
            if (await db.PtPaquetes1125.AsNoTracking().Where(p => p.EncargoId == id && p.Estado == PtPaqueteEstado.Generado).Select(p => (int?)p.Numero).FirstOrDefaultAsync(ct) is int n)
            {
                r.Add($"Paquete 1125 n.\u00ba {n}: queda desactualizado si cambia {(k == PtForm.F1 ? "la respuesta de la casilla 87" : "lo que se declara")}");
            }
        }
        var filas = await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id && s.Estado != PtSeccionEstado.Pendiente).ToListAsync(ct);
        foreach (var (a, b) in new[] { (hoy, luego), (hoy.DelMaestro(), luego.DelMaestro()) })
        {
            var suyas = a.Suyas(filas);
            var antes = Secciones(a, suyas).Where(s => s.Desactualizada).Select(s => s.Nodo.Codigo).ToHashSet();
            if (Secciones(b, suyas).Where(s => s.Desactualizada && !antes.Contains(s.Nodo.Codigo)).Select(s => $"{s.Nodo.Codigo} {s.Nodo.Titulo}").ToList() is { Count: > 0 } xs)
            {
                r.Add($"Secciones ya redactadas del {a.Nombre} que quedan desactualizadas: {string.Join("; ", xs)}");
            }
        }
        return r;
    }

    private static List<PtSeccionDto> Secciones(Doc d, IEnumerable<PtDocumentoSeccion> filas, ILookup<Guid, PtDocumentoTexto>? textos = null)
    {
        var por = filas.ToDictionary(s => s.Codigo);
        return d.Nodos.OrderBy(n => PtBiblioteca.Orden(n.Codigo)).Select(n =>
        {
            var s = por.GetValueOrDefault(n.Codigo);
            return new PtSeccionDto(n, s?.Estado ?? PtSeccionEstado.Pendiente, s?.Texto ?? "", s?.Numero ?? 0, s?.Por, s?.En, PtDocumentoReglas.Insumos(n, d.X))
            {
                BorradorDeIa = s is { DeIa: true, Estado: PtSeccionEstado.Borrador },
                Cambios = s is null ? [] : PtDocumentoReglas.Cambios(n, s.DatosJson, d.Datos),
                Residuos = s is null ? [] : PtDocumentoReglas.Residuos(s.Texto, d.Otros),
                Historial = s is null || textos is null ? [] : textos[s.Id].OrderByDescending(t => t.Numero).Select(t => new PtTextoDto(t.Numero, t.Accion, t.Por, t.Fecha, t.Texto)).ToList(),
            };
        }).ToList();
    }

    /// <summary>RN-PT-86 a 88: todo lo que impide el Candidato.</summary>
    private static List<string> Faltas(Doc d, IReadOnlyList<PtSeccionDto> ss)
    {
        var r = new List<string>();
        void Lista(string que, IEnumerable<PtSeccionDto> xs) { if (xs.Select(s => s.Nodo.Codigo).ToList() is { Count: > 0 } cs) { r.Add($"{que}: {string.Join(", ", cs)}"); } }
        if (ss.Where(s => s.Estado != PtSeccionEstado.Aprobada || s.Desactualizada).Select(s => s.Nodo.Codigo + (s.Estado == PtSeccionEstado.Aprobada ? " (hay que volver a aprobarla)" : "")).ToList() is { Count: > 0 } pend) { r.Add($"Faltan por aprobar: {string.Join(", ", pend)}"); }
        Lista("Desactualizadas (RN-PT-81)", ss.Where(s => s.Desactualizada));
        if (ss.SelectMany(s => s.Faltan).Select(i => i.Texto).Distinct().ToList() is { Count: > 0 } ins) { r.Add($"Insumos: {string.Join("; ", ins)}"); }
        if (ss.Sum(s => s.Marcas.Count) is > 0 and var m) { r.Add($"{m} marca(s) de validaci\u00f3n sin resolver (RN-PT-82)"); }
        if (ss.Sum(s => s.Residuos.Count) is > 0 and var q) { r.Add($"{q} residuo(s) en el texto (RN-PT-88)"); }
        if (d.Maestro) { Lista("Dicen \"No aplica\" sin motivo (RN-PT-90)", ss.Where(s => PtMaestro.SinMotivo(s.Texto))); }
        if (d.PaqueteViejo is not null) { r.Add(d.PaqueteViejo); }
        if (r.Count == 0) { r.AddRange(PtDocumentoReglas.Cotejo(d.Nodos, ss.ToDictionary(s => s.Nodo.Codigo, s => s.Texto), d.X).Select(c => $"Cotejo con la declaraci\u00f3n (RN-PT-87): {c}")); }
        return r;
    }

    public async Task<PtDocumentoDto?> DocumentoAsync(Guid id, CancellationToken ct = default, bool maestro = false)
    {
        if ((await YoAsync(ct)).Rol is null || await DocAsync(id, maestro, ct) is not { } d) { return null; }
        var e = d.X.E;
        if (!d.Aplica) { return new PtDocumentoDto(PtDocumentoEstado.NoAplica, d.Biblioteca, e.BibliotecaVersion is not null, 0, [], [], [], null, null, d.Opciones.ApruebaQuienEscribe); }
        var filas = d.Suyas(await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct));
        var (verificada, por, en) = maestro ? (e.MaestroHuella, e.MaestroVerificadoPor, e.MaestroVerificadoEn) : (e.DocumentoHuella, e.DocumentoVerificadoPor, e.DocumentoVerificadoEn);
        var textos = (await db.PtDocumentoTextos.AsNoTracking().Where(t => t.Seccion!.EncargoId == id).ToListAsync(ct)).ToLookup(t => t.SeccionId);
        var ss = Secciones(d, filas, textos);
        var faltas = Faltas(d, ss);
        var vale = faltas.Count == 0 && verificada is not null && verificada == PtDocumentoReglas.Huella(filas);
        var total = ss.Sum(s => s.Nodo.Peso);
        var soportes = await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id && a.MovidoAArchivoId == null).Select(a => new { a.Id, a.Numero, a.VersionArchivo, a.Nombre }).ToListAsync(ct);
        return new PtDocumentoDto(vale ? PtDocumentoEstado.Candidato : ss.All(s => s.Lista) ? PtDocumentoEstado.ListoParaVerificar : PtDocumentoEstado.EnConstruccion,
            d.Biblioteca, e.Estado != PtEncargoEstado.Borrador, total == 0 ? 0 : (int)Math.Round(100m * ss.Where(s => s.Lista).Sum(s => s.Nodo.Peso) / total, MidpointRounding.AwayFromZero), ss, faltas,
            soportes.Where(a => d.X.Archivos.Contains($"RI-{a.Numero:00} {a.Nombre}") || (maestro && a.Id == e.MatrizSoporteId)).GroupBy(a => a.Numero).Select(g => g.MaxBy(a => a.VersionArchivo)!).OrderBy(a => a.Numero).Select(a => (a.Id, $"RI-{a.Numero:00} {a.Nombre}")).ToList(),
            vale ? por : null, vale ? en : null, d.Opciones.ApruebaQuienEscribe);
    }

    // ============================================== Escribir ==============================================

    /// <summary>Cambio sobre el documento. Cada seccion lleva su propia version: dos personas pueden trabajar secciones distintas a la vez.</summary>
    private async Task<PtResult> EnDocumentoAsync(Guid id, PtRol[] roles, string quien, Func<Doc, IReadOnlyList<PtDocumentoSeccion>, PtYoDto, Cambio> aplicar, CancellationToken ct, Action<PtEncargo, PtYoDto>? alGuardar = null, bool maestro = false)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, roles)) { return PtResult.Mal($"{quien}. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await DocAsync(id, maestro, ct) is not { } d) { return PtResult.Mal("Encargo no encontrado."); }
        if (d.X.E.Estado == PtEncargoEstado.Borrador) { return PtResult.Mal("Active el encargo antes de escribir el documento"); }
        if (!d.Aplica) { return PtResult.Mal($"Este encargo no est\u00e1 obligado a {d.Nombre}"); }
        var filas = d.Suyas(await db.PtDocumentoSecciones.Where(s => s.EncargoId == id).ToListAsync(ct));
        return await EditarAsync(id, d.X.E.Version, roles, quien, false, (_, _) => aplicar(d, filas, yo), ct, alGuardar, matriz: false);
    }

    private Task<PtResult> EnSeccionAsync(Guid id, string codigo, long version, PtRol[] roles, string quien, Func<Doc, PtNodo, PtDocumentoSeccion, PtYoDto, Cambio> aplicar, CancellationToken ct)
        => EnDocumentoAsync(id, roles, quien, (d, filas, yo) =>
        {
            if (d.Nodos.FirstOrDefault(n => n.Codigo == codigo) is not { } n) { return Cambio.Mal(SinSeccion); }
            var s = filas.FirstOrDefault(x => x.Codigo == codigo);
            if ((s?.Numero ?? 0) != version) { return Cambio.Mal(OtroGuardo + (s is null ? "" : $". Guard\u00f3 {s.Por}")); }
            return s is null ? Cambio.Mal("Primero redacte la secci\u00f3n") : aplicar(d, n, s, yo);
        }, ct, maestro: PtMaestro.Es(codigo));

    private void Escribir(PtDocumentoSeccion s, PtSeccionEstado estado, string texto, string accion, PtYoDto yo, bool escribe = true)
    {
        var ahora = reloj.Ahora();
        (s.Estado, s.Texto, s.Por, s.En) = (estado, texto, yo.Nombre, ahora);
        if (escribe) { s.EscritaPorUserId = yo.UserId; }
        s.Numero++;
        db.PtDocumentoTextos.Add(new PtDocumentoTexto { TenantId = s.TenantId, SeccionId = s.Id, Numero = s.Numero, Estado = estado, Texto = texto, Accion = accion, Por = yo.Nombre, Fecha = ahora });
    }

    private const string Redactan = "Solo el documentador o el gerente escriben el documento";
    private static readonly PtRol[] ApruebanSeccion = [PtRol.Documentador, PtRol.Gerente, PtRol.Socio];

    public Task<PtResult> RedactarAsync(Guid id, string? codigo, long version, CancellationToken ct = default, bool maestro = false)
        => EnDocumentoAsync(id, Captura, Redactan, (d, filas, yo) =>
        {
            var (hechas, sin) = (new List<string>(), new List<string>());
            foreach (var x in Secciones(d, filas))
            {
                if (codigo is not null && x.Nodo.Codigo != codigo) { continue; }
                // En bloque no se reescribe lo que alguien ya trabajo: una desactualizada se decide de a una.
                if (codigo is null && x.Estado != PtSeccionEstado.Pendiente) { continue; }
                if (codigo is not null && x.Version != version) { return Cambio.Mal(OtroGuardo); }
                if (x.Estado != PtSeccionEstado.Pendiente && !x.Desactualizada && !x.BorradorDeIa) { return Cambio.Mal($"La secci\u00f3n {x.Nodo.Codigo} ya est\u00e1 escrita y al d\u00eda: ed\u00edtela"); }
                if (x.Faltan.Select(i => i.Texto).ToList() is { Count: > 0 } f)
                {
                    if (codigo is not null) { return Cambio.Mal($"La secci\u00f3n {x.Nodo.Codigo} no se redacta (RN-PT-85): {string.Join("; ", f)}"); }
                    sin.Add(x.Nodo.Codigo);
                    continue;
                }
                var s = filas.FirstOrDefault(y => y.Codigo == x.Nodo.Codigo);
                if (s is null) { db.PtDocumentoSecciones.Add(s = new PtDocumentoSeccion { TenantId = d.X.E.TenantId, EncargoId = id, Codigo = x.Nodo.Codigo }); }
                (s.DatosJson, s.DeIa) = (PtDocumentoReglas.Foto(x.Nodo, d.Datos), null);
                Escribir(s, PtSeccionEstado.Borrador, PtDocumentoReglas.Redactar(x.Nodo, d.Datos), x.Desactualizada || x.BorradorDeIa ? "Redactada de nuevo desde la plantilla" : "Redactada desde la plantilla", yo);
                hechas.Add(x.Nodo.Codigo);
            }
            if (hechas.Count > 0) { return Cambio.Con($"Documento: borrador autom\u00e1tico de {string.Join(", ", hechas)}{(d.Maestro ? " del informe maestro" : $" con la biblioteca v{d.Biblioteca}")}" + (sin.Count > 0 ? $". Sin insumos (RN-PT-85): {string.Join(", ", sin)}" : "")); }
            return codigo is not null ? Cambio.Mal(SinSeccion) : Cambio.Mal(sin.Count > 0 ? $"Ninguna secci\u00f3n se pudo redactar: les faltan insumos a {string.Join(", ", sin)} (RN-PT-85)" : "No quedan secciones pendientes");
        }, ct, maestro: maestro || (codigo is not null && PtMaestro.Es(codigo)));

    public Task<PtResult> EditarSeccionAsync(Guid id, string codigo, long version, string? texto, CancellationToken ct = default)
        => EnSeccionAsync(id, codigo, version, Captura, Redactan, (d, n, s, yo) =>
        {
            var t = texto?.Replace("\r", "").Trim() ?? "";
            if (t.Length == 0) { return Cambio.Mal("Escriba el texto de la secci\u00f3n"); }
            if (t.Length > MaxTexto) { return Cambio.Mal($"El texto pasa de {MaxTexto.ToString("N0", Co)} caracteres"); }
            var vieja = PtDocumentoReglas.Cambios(n, s.DatosJson, d.Datos).Count > 0;
            if (t == s.Texto && !vieja) { return Cambio.Nada; }
            s.DatosJson = PtDocumentoReglas.Foto(n, d.Datos); // quien edita ve que dato cambio: el texto queda revisado contra los de hoy
            Escribir(s, PtSeccionEstado.EnRevision, t, t == s.Texto ? "Revisada con los datos de hoy, sin cambiar el texto" : "Editada", yo);
            return Cambio.Con($"Documento: secci\u00f3n {codigo} editada (versi\u00f3n {s.Numero}); queda en revisi\u00f3n");
        }, ct);

    public async Task<PtResult> ValidarMarcaAsync(Guid id, string codigo, long version, int indice, string? dato, Guid? archivoId, CancellationToken ct = default)
    {
        if (Clip(dato, 4000) is not string v) { return PtResult.Mal("Escriba el dato validado: la marca no se cierra en blanco (RN-PT-82)"); }
        if (v.Contains("[[", StringComparison.Ordinal) || v.Contains("]]", StringComparison.Ordinal)) { return PtResult.Mal("El dato no puede llevar otra marca de validaci\u00f3n"); }
        var ri = await db.PtArchivos.AsNoTracking().Where(a => a.Id == archivoId && a.EncargoId == id && a.MovidoAArchivoId == null).Select(a => (int?)a.Numero).FirstOrDefaultAsync(ct);
        if (ri is null) { return PtResult.Mal("Elija el soporte del expediente: sin fuente el dato no queda validado (RN-PT-82)"); }
        return await EnSeccionAsync(id, codigo, version, Captura, Redactan, (_, _, s, yo) =>
        {
            var marcas = PtDocumentoReglas.Marcas(s.Texto);
            if (PtDocumentoReglas.Resolver(s.Texto, indice, $"{v.TrimEnd('.')} (RI-{ri:00})") is not string t) { return Cambio.Mal("Esa marca ya no est\u00e1 en el texto"); }
            Escribir(s, s.Estado == PtSeccionEstado.Aprobada ? PtSeccionEstado.EnRevision : s.Estado, t, $"Dato validado con RI-{ri:00}: {marcas[indice]}"[..Math.Min(200, $"Dato validado con RI-{ri:00}: {marcas[indice]}".Length)], yo);
            return Cambio.Con($"Documento: en la secci\u00f3n {codigo} se valid\u00f3 \"{marcas[indice]}\" con RI-{ri:00}");
        }, ct);
    }

    public Task<PtResult> AceptarSeccionAsync(Guid id, string codigo, long version, CancellationToken ct = default)
        => EnSeccionAsync(id, codigo, version, Captura, "Solo el documentador o el gerente aceptan un borrador", (d, n, s, yo) =>
        {
            if (s.Estado != PtSeccionEstado.Borrador) { return Cambio.Mal($"La secci\u00f3n {codigo} no es un borrador"); }
            if (PtDocumentoReglas.Cambios(n, s.DatosJson, d.Datos).Count > 0) { return Cambio.Mal($"La secci\u00f3n {codigo} est\u00e1 desactualizada: red\u00e1ctela de nuevo o ed\u00edtela"); }
            Escribir(s, PtSeccionEstado.EnRevision, s.Texto, "Borrador aceptado", yo);
            return Cambio.Con($"Documento: secci\u00f3n {codigo} aceptada como texto de la firma; queda en revisi\u00f3n (RN-PT-84)");
        }, ct);

    public Task<PtResult> AprobarSeccionAsync(Guid id, string codigo, long version, CancellationToken ct = default)
        => EnSeccionAsync(id, codigo, version, ApruebanSeccion, "Aprueban una secci\u00f3n el documentador, el gerente o el socio", (d, _, s, yo) =>
        {
            if (s.Estado != PtSeccionEstado.EnRevision) { return Cambio.Mal(s.Estado == PtSeccionEstado.Aprobada ? $"La secci\u00f3n {codigo} ya est\u00e1 aprobada" : $"Acepte primero el borrador de la secci\u00f3n {codigo} (RN-PT-84)"); }
            var x = Secciones(d, [s]).First(y => y.Nodo.Codigo == codigo);
            if (x.Desactualizada) { return Cambio.Mal($"La secci\u00f3n {codigo} no se aprueba (RN-PT-81): cambi\u00f3 {string.Join("; ", x.Cambios)}"); }
            if (x.Faltan.Select(i => i.Texto).ToList() is { Count: > 0 } f) { return Cambio.Mal($"La secci\u00f3n {codigo} no se aprueba (RN-PT-85): {string.Join("; ", f)}"); }
            if (x.Marcas.Count > 0) { return Cambio.Mal($"La secci\u00f3n {codigo} no se aprueba (RN-PT-82): tiene {x.Marcas.Count} marca(s) de validaci\u00f3n sin resolver"); }
            if (d.Maestro && PtMaestro.SinMotivo(s.Texto)) { return Cambio.Mal($"La secci\u00f3n {codigo} no se aprueba (RN-PT-90): diga por qu\u00e9 no aplica"); }
            if (x.Residuos.Count > 0) { return Cambio.Mal($"La secci\u00f3n {codigo} no se aprueba (RN-PT-88): tiene {x.Residuos.Count} residuo(s)"); }
            if (!d.Opciones.ApruebaQuienEscribe && s.EscritaPorUserId == yo.UserId) { return Cambio.Mal($"Usted escribi\u00f3 la secci\u00f3n {codigo}: la aprueba otra persona, seg\u00fan los par\u00e1metros del AG {d.X.E.AnioGravable}"); }
            Escribir(s, PtSeccionEstado.Aprobada, s.Texto, "Aprobada", yo, escribe: false);
            return Cambio.Con($"Documento: secci\u00f3n {codigo} aprobada");
        }, ct);

    public Task<PtResult> QuitarResiduosAsync(Guid id, CancellationToken ct = default, bool maestro = false)
        => EnDocumentoAsync(id, Captura, Redactan, (d, filas, yo) =>
        {
            var tocadas = new List<string>();
            foreach (var s in filas.Where(s => PtDocumentoReglas.Residuos(s.Texto, d.Otros).Count > 0))
            {
                Escribir(s, s.Estado == PtSeccionEstado.Aprobada ? PtSeccionEstado.EnRevision : s.Estado, PtDocumentoReglas.SinResiduos(s.Texto, d.Otros), "Residuos retirados", yo);
                tocadas.Add(s.Codigo);
            }
            return tocadas.Count == 0 ? Cambio.Nada : Cambio.Con($"Documento: residuos retirados en {string.Join(", ", tocadas)} (RN-PT-88)");
        }, ct, maestro: maestro);

    public async Task<PtResult> VerificarDocumentoAsync(Guid id, CancellationToken ct = default, bool maestro = false)
    {
        string? mal = null, diferencias = null;
        var abiertos = await db.PtHallazgos.AsNoTracking().Where(h => h.EncargoId == id && h.Estado != PtHallazgoEstado.Cerrado && h.Estado != PtHallazgoEstado.Aceptado).ToListAsync(ct);
        var r = await EnDocumentoAsync(id, [PtRol.Documentador, PtRol.Gerente, PtRol.Calidad], "Verifican el documento el documentador, el gerente o calidad", (d, filas, _) =>
        {
            var faltas = Faltas(d, Secciones(d, filas));
            if (faltas.Count == 0) { return Cambio.Con(d.Maestro ? "Informe maestro verificado: cinco secciones aprobadas, sin marcas ni residuos. Queda en Candidato (RN-PT-86)" : "Verificaci\u00f3n cruzada sin diferencias: cotejo con la declaraci\u00f3n, marcas y residuos en cero. El documento queda en Candidato (RN-PT-86)"); }
            mal = $"El {d.Nombre} no pasa a Candidato. {string.Join(". ", faltas.Take(4))}{(faltas.Count > 4 ? $". Y {faltas.Count - 4} m\u00e1s" : "")}";
            if (faltas.Any(f => f.Contains("RN-PT-87", StringComparison.Ordinal))) { diferencias = string.Join("; ", faltas); }
            // Solo deja rastro un cotejo con diferencias: lo demas es trabajo pendiente que ya se ve en pantalla. Sin nombres de otros clientes.
            return faltas.Any(f => f.Contains("RN-PT-87", StringComparison.Ordinal)) ? Cambio.Con($"Verificaci\u00f3n cruzada con diferencias: {string.Join("; ", faltas)}"[..Math.Min(900, $"Verificaci\u00f3n cruzada con diferencias: {string.Join("; ", faltas)}".Length)]) : Cambio.Mal(mal);
        }, ct, (e, yo) =>
        {
            if (diferencias is not null) { AbrirCotejo(e, abiertos, diferencias); }
            if (mal is not null) { return; }
            var huella = PtDocumentoReglas.Huella(db.PtDocumentoSecciones.Local.Where(s => s.EncargoId == id && PtMaestro.Es(s.Codigo) == maestro));
            if (maestro) { (e.MaestroHuella, e.MaestroVerificadoPor, e.MaestroVerificadoEn) = (huella, yo.Nombre, reloj.Ahora()); }
            else { (e.DocumentoHuella, e.DocumentoVerificadoPor, e.DocumentoVerificadoEn) = (huella, yo.Nombre, reloj.Ahora()); }
        }, maestro);
        return mal is null ? r : PtResult.Mal(mal);
    }

    public async Task<FileStorageStream?> DocumentoWordAsync(Guid id, CancellationToken ct = default, bool maestro = false)
    {
        if ((await YoAsync(ct)).Rol is null || await DocAsync(id, maestro, ct) is not { Aplica: true } d) { return null; }
        var ss = Secciones(d, await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct));
        if (ss.All(s => s.Texto.Length == 0)) { return null; }
        var bytes = PtDocumentoWord.Crear(Titulo(d), $"{d.X.Cliente} \u00b7 NIT {PtEncargoTextos.NitConDv(d.X.Nit)} \u00b7 A\u00f1o gravable {d.X.E.AnioGravable} \u00b7 {d.X.E.Codigo}",
            ss.Select(s => (s.Nodo.Titulo, s.Texto.Length == 0 ? "Secci\u00f3n sin redactar" : s.Desactualizada ? "Desactualizada" : s.Lista ? "" : s.Estado == PtSeccionEstado.Borrador ? s.BorradorDeIa ? "Borrador de IA sin aceptar" : "Borrador autom\u00e1tico sin aceptar" : "En revisi\u00f3n", s.Texto)), "BORRADOR");
        return new FileStorageStream(new MemoryStream(bytes), PtDocumentoWord.Tipo, $"{(d.Maestro ? "Informe maestro" : "Informe local")} {d.X.E.Codigo} BORRADOR.docx", bytes.Length);
    }

    private static string Titulo(Doc d) => d.Maestro ? "Informe maestro del grupo" : "Informe local de precios de transferencia";
}
