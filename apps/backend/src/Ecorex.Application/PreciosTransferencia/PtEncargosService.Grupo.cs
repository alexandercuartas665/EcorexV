using System.Globalization;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

public sealed record PtCbcJurisdiccionDto(Guid Id, string Pais, IReadOnlyDictionary<string, decimal?> Cifras);
public sealed record PtCbcEntidadDto(Guid Id, string Pais, string Nombre, string? TaxId, IReadOnlyList<int> Actividades);

/// <param name="Bloqueo">Que falta para aprobar C-AM; vacio si se puede.</param>
/// <param name="NoDecide">Por que quien mira no puede decidir C-AM; null si puede.</param>
/// <param name="FaltasCbc">Lo que falta del pais por pais, o de su notificacion.</param>
public sealed record PtGrupoDto(bool Maestro, bool AmAprobada, IReadOnlyList<string> Bloqueo, string? NoDecide, IReadOnlyList<PtCompuertaEvento> Decisiones, string? MatrizDirecta, string? MatrizSoporte,
    bool Cbc, bool Presenta, string? CbcEntidad, string? CbcPais, string? CbcTaxId, string? CbcMoneda, IReadOnlyList<PtCbcJurisdiccionDto> Jurisdicciones, IReadOnlyList<PtCbcEntidadDto> Entidades, IReadOnlyList<string> FaltasCbc)
{
    /// <summary>Pais de la matriz que dio el cliente en el F6 aceptado; null si no hay.</summary>
    public string? PaisF6 { get; init; }
    /// <summary>El pais del F6 no es el que la firma escribio junto a la matriz: lo aclara una persona.</summary>
    public bool PaisDistinto { get; init; }
    /// <summary>Ingresos consolidados del grupo que dio el cliente en el F6 aceptado.</summary>
    public decimal? ConsolidadosF6 { get; init; }
    public bool Ingles { get; init; }
    public DateOnly? TraduccionPedida { get; init; }
    public DateOnly? TraduccionVence { get; init; }
}

public partial interface IPtEncargosService
{
    /// <summary>Compuerta C-AM e informe pais por pais. Null si quien pide no es de la firma.</summary>
    Task<PtGrupoDto?> GrupoAsync(Guid id, CancellationToken ct = default);
    Task<PtResult> AprobarAmAsync(Guid id, long version, CancellationToken ct = default);
    Task<PtResult> DevolverAmAsync(Guid id, long version, string? motivo, CancellationToken ct = default);
    /// <summary>Datos de texto del grupo: matriz ultima y directa, y la entidad que presenta el pais por pais.</summary>
    Task<PtResult> GuardarGrupoAsync(Guid id, long version, string campo, string? valor, CancellationToken ct = default);
    Task<PtResult> SoporteMatrizAsync(Guid id, long version, string nombre, byte[] archivo, CancellationToken ct = default);
    Task<PtResult> AgregarJurisdiccionAsync(Guid id, long version, string? pais, CancellationToken ct = default);
    Task<PtResult> GuardarJurisdiccionAsync(Guid id, long version, Guid jurisdiccionId, string campo, string? valor, CancellationToken ct = default);
    Task<PtResult> QuitarJurisdiccionAsync(Guid id, long version, Guid jurisdiccionId, CancellationToken ct = default);
    /// <param name="entidadId">Null: entidad nueva.</param>
    Task<PtResult> GuardarEntidadCbcAsync(Guid id, long version, Guid? entidadId, string? pais, string? nombre, string? taxId, IReadOnlyList<int> actividades, CancellationToken ct = default);
    Task<PtResult> QuitarEntidadCbcAsync(Guid id, long version, Guid entidadId, CancellationToken ct = default);
    Task<FileStorageStream?> CbcExcelAsync(Guid id, CancellationToken ct = default);
}

/// <summary>Informe maestro (compuerta C-AM) e informe pais por pais (RN-PT-15, 33 y 90).</summary>
public sealed partial class PtEncargosService
{
    public async Task<PtGrupoDto?> GrupoAsync(Guid id, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (yo.Rol is null || await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e || await PtInsumos.CargarAsync(db, id, false, ct) is not { } ins) { return null; }
        var os = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == id && (o.Exigida || o.Contratada)).ToListAsync(ct);
        var (js, es) = await CbcAsync(id, ct);
        var cbc = os.FirstOrDefault(o => o.Obligacion == PtObligacion.CBC);
        var f6 = ins.De(PtForm.F6) is { Estado: PtFormEstado.Aceptado } f ? f.Datos() : null;
        var pais = f6 is null ? null : Clip(PtFormReglas.Texto(f6, "paisMatriz"), 60);
        return new PtGrupoDto(os.Any(o => o.Obligacion == PtObligacion.IM), ins.AmAprobada, ins.FaltasAm(e), await NoSocioAsync(e, yo, "decide el informe maestro (C-AM)", ct), ins.Am.AsEnumerable().Reverse().ToList(), e.MatrizDirecta, await NombreRiAsync(e.MatrizSoporteId, ct),
            cbc is not null, cbc?.Presenta == true, e.CbcEntidad, e.CbcPais, e.CbcTaxId, e.CbcMoneda,
            js.Select(j => new PtCbcJurisdiccionDto(j.Id, j.Pais, PtCbc.Cifras.ToDictionary(c => c.Campo, c => PtCbc.Valor(j, c.Campo)))).ToList(),
            es.Select(x => new PtCbcEntidadDto(x.Id, x.Pais, x.Nombre, x.TaxId, PtCbc.Codigos(x.Actividades))).ToList(),
            cbc is null ? [] : PtCbc.Faltas(e, cbc.Presenta, js, es))
        {
            PaisF6 = pais,
            Ingles = e.MaestroIngles == true,
            TraduccionPedida = e.TraduccionPedida,
            TraduccionVence = e.TraduccionVence,
            PaisDistinto = pais is not null && (e.Matriz ?? "").Contains('(') && !PtAnexoExcel.Plano(e.Matriz!).Contains(PtAnexoExcel.Plano(pais), StringComparison.Ordinal),
            ConsolidadosF6 = f6 is not null && TryPesos(PtFormReglas.Texto(f6, "ingresosConsol"), out var c) && c > 0 ? c : null,
        };
    }

    private async Task<(List<PtCbcJurisdiccion> J, List<PtCbcEntidad> E)> CbcAsync(Guid id, CancellationToken ct)
        => (await db.PtCbcJurisdicciones.AsNoTracking().Where(x => x.EncargoId == id).OrderBy(x => x.Pais).ToListAsync(ct), await db.PtCbcEntidades.AsNoTracking().Where(x => x.EncargoId == id).OrderBy(x => x.Pais).ThenBy(x => x.Nombre).ToListAsync(ct));

    private async Task<string?> NombreRiAsync(Guid? archivo, CancellationToken ct)
        => archivo is Guid a && await db.PtArchivos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == a, ct) is { } f ? $"RI-{f.Numero:00} {f.Nombre}" : null;

    // ============================================== C-AM ==============================================

    private void Decidir(PtEncargo e, PtCompuerta c, int ultimo, PtYoDto yo, PtCompuertaAccion accion, string? nota) => db.PtCompuertaEventos.Add(new PtCompuertaEvento
    {
        TenantId = e.TenantId,
        EncargoId = e.Id,
        Compuerta = c,
        Orden = ultimo + 1,
        Accion = accion,
        Nota = Clip(nota, 1000),
        UserId = yo.UserId,
        UserNombre = yo.Nombre,
        Fecha = reloj.Ahora(),
    });

    private async Task<(PtEncargo? E, PtInsumos? Ins, PtYoDto Yo, string? Error)> ParaAmAsync(Guid id, CancellationToken ct)
    {
        var yo = await YoAsync(ct);
        db.SoltarRastreo();
        if (yo.Rol is null || await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return (null, null, yo, "Encargo no encontrado."); }
        if (await NoSocioAsync(e, yo, "decide el informe maestro (C-AM)", ct) is string no) { return (null, null, yo, no); }
        if (e.Estado == PtEncargoEstado.Borrador || PtEncargoTextos.SoloLectura(e.Estado)) { return (null, null, yo, $"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}"); }
        if (!await db.PtEncargoObligaciones.AnyAsync(o => o.EncargoId == id && o.Obligacion == PtObligacion.IM && (o.Exigida || o.Contratada), ct)) { return (null, null, yo, "Este encargo no est\u00e1 obligado a informe maestro"); }
        return (e, await PtInsumos.CargarAsync(db, id, false, ct), yo, null);
    }

    public async Task<PtResult> AprobarAmAsync(Guid id, long version, CancellationToken ct = default)
    {
        var (e, ins, yo, error) = await ParaAmAsync(id, ct);
        if (e is null || ins is null) { return PtResult.Mal(error!); }
        if (ins.AmAprobada) { return PtResult.Bien($"C-AM ya fue aprobada por {ins.Am[^1].UserNombre}"); } // doble clic
        if (ins.FaltasAm(e) is { Count: > 0 } faltas) { return PtResult.Mal($"C-AM bloqueada: {string.Join("; ", faltas)}"); }
        return await MoverAsync(id, version, yo, x =>
        {
            Decidir(x, PtCompuerta.AM, ins.Am.Count == 0 ? 0 : ins.Am[^1].Orden, yo, PtCompuertaAccion.Aprobada, $"Matriz \u00faltima {x.Matriz}; matriz directa {x.MatrizDirecta}");
            AvisarA(x, [x.DocumentadorId, x.GerenteId], $"{x.Codigo}: ya se puede redactar el informe maestro", $"{yo.Nombre} aprob\u00f3 la compuerta C-AM.");
            return Cambio.Con($"Compuerta C-AM aprobada: matriz \u00faltima {x.Matriz}, matriz directa {x.MatrizDirecta}. Se puede redactar el informe maestro");
        }, null, ct);
    }

    public async Task<PtResult> DevolverAmAsync(Guid id, long version, string? motivo, CancellationToken ct = default)
    {
        var (e, ins, yo, error) = await ParaAmAsync(id, ct);
        if (e is null || ins is null) { return PtResult.Mal(error!); }
        if (e.Estado == PtEncargoEstado.EmisionAprobada) { return PtResult.Mal("La emisi\u00f3n ya est\u00e1 aprobada: devuelva primero C-EMI"); }
        if (Clip(motivo, 1000) is not string m) { return PtResult.Mal("Escriba el motivo de la devoluci\u00f3n: lo ven el gerente y el documentador"); }
        return await MoverAsync(id, version, yo, x =>
        {
            Decidir(x, PtCompuerta.AM, ins.Am.Count == 0 ? 0 : ins.Am[^1].Orden, yo, ins.AmAprobada ? PtCompuertaAccion.Revertida : PtCompuertaAccion.Rechazada, m);
            AvisarA(x, [x.GerenteId, x.DocumentadorId], $"{x.Codigo}: insumos del grupo devueltos", $"{yo.Nombre} devolvi\u00f3 C-AM: {m}");
            return Cambio.Con($"Compuerta C-AM devuelta por el socio: {m}");
        }, null, ct, ins.AmAprobada ? "C-AM devuelta: " + m : null);
    }

    /// <summary>Cambio la propiedad del grupo despues de aprobar C-AM: la aprobacion deja de valer.</summary>
    private async Task<PtResult> RevisarAmAsync(Guid id, PtResult r, string que, CancellationToken ct)
    {
        if (!r.Ok || r.Mensaje == "Sin cambios") { return r; }
        db.SoltarRastreo();
        if (await PtInsumos.CargarAsync(db, id, false, ct) is not { AmAprobada: true } ins) { return r; }
        var yo = await YoAsync(ct);
        var version = await db.PtEncargos.AsNoTracking().Where(e => e.Id == id).Select(e => e.Version).FirstAsync(ct);
        var m = await MoverAsync(id, version, yo, x =>
        {
            Decidir(x, PtCompuerta.AM, ins.Am[^1].Orden, yo, PtCompuertaAccion.RequiereReaprobacion, que);
            AvisarA(x, [x.SocioId], $"{x.Codigo}: hay que volver a aprobar C-AM", $"La aprobaci\u00f3n qued\u00f3 sin efecto: {que}.");
            return Cambio.Con($"C-AM vuelve a Pendiente: {que}");
        }, null, ct, "C-AM sin efecto: " + que);
        return PtResult.Bien($"{r.Mensaje}. {m.Mensaje}");
    }

    // ============================================== Datos del grupo ==============================================

    private const string DelGrupoQuien = "Los datos del grupo los escriben el documentador, el gerente o el socio";
    private static readonly PtRol[] EscribenGrupo = [PtRol.Documentador, PtRol.Gerente, PtRol.Socio];

    public async Task<PtResult> GuardarGrupoAsync(Guid id, long version, string campo, string? valor, CancellationToken ct = default)
    {
        var r = await EditarAsync(id, version, EscribenGrupo, DelGrupoQuien, false, (e, _) =>
        {
            var s = Clip(valor, campo switch { "cbcPais" => 60, "cbcTaxId" => 40, "cbcMoneda" => 10, _ => 200 });
            var (nombre, antes) = campo switch
            {
                "matriz" => ("Matriz \u00faltima", e.Matriz),
                "matrizDirecta" => ("Matriz directa", e.MatrizDirecta),
                "cbcEntidad" => ("Pa\u00eds por pa\u00eds, entidad que presenta", e.CbcEntidad),
                "cbcPais" => ("Pa\u00eds por pa\u00eds, pa\u00eds de quien presenta", e.CbcPais),
                "cbcTaxId" => ("Pa\u00eds por pa\u00eds, identificaci\u00f3n de quien presenta", e.CbcTaxId),
                "cbcMoneda" => ("Pa\u00eds por pa\u00eds, moneda", e.CbcMoneda),
                _ => ("", null),
            };
            if (nombre.Length == 0) { return Cambio.Mal("Campo desconocido."); }
            if (antes == s) { return Cambio.Nada; }
            switch (campo)
            {
                case "matriz": e.Matriz = s; break;
                case "matrizDirecta": e.MatrizDirecta = s; break;
                case "cbcEntidad": e.CbcEntidad = s; break;
                case "cbcPais": e.CbcPais = s; break;
                case "cbcTaxId": e.CbcTaxId = s; break;
                default: e.CbcMoneda = s?.ToUpperInvariant(); break;
            }
            return Cambio.Con($"{nombre}: {antes ?? "sin dato"} -> {s ?? "sin dato"}");
        }, ct, matriz: false);
        return campo is "matriz" or "matrizDirecta" ? await RevisarAmAsync(id, r, campo == "matriz" ? "cambi\u00f3 la matriz \u00faltima" : "cambi\u00f3 la matriz directa", ct) : r;
    }

    public async Task<PtResult> SoporteMatrizAsync(Guid id, long version, string nombre, byte[] archivo, CancellationToken ct = default)
        => await RevisarAmAsync(id, await ConArchivoAsync(id, version, PtEmisionReglas.CampoMatriz, nombre, archivo, (f, g) => EditarAsync(id, version, Captura, DelGrupoQuien, false, (e, _) =>
        {
            e.MatrizSoporteId = f.Id;
            return Cambio.Con($"Soporte de la propiedad del grupo: RI-{f.Numero:00} v{f.VersionArchivo} {f.Nombre}, SHA-256 {f.Sha256[..8]}");
        }, ct, g, matriz: false), ct), "cambi\u00f3 el soporte de la propiedad", ct);

    // ============================================== Pais por pais ==============================================

    /// <summary>Solo quien presenta llena las tablas.</summary>
    private Task<PtResult> EnCbcAsync(Guid id, long version, Func<PtEncargo, Cambio> aplicar, CancellationToken ct) => EditarAsync(id, version, Captura, "Solo el documentador o el gerente llenan el informe pa\u00eds por pa\u00eds", false, (e, _)
        => e.Obligaciones.Any(o => o is { Obligacion: PtObligacion.CBC, Aplica: true, Presenta: true }) ? aplicar(e) : Cambio.Mal("Este encargo solo notifica: el informe lo presenta otra entidad del grupo"), ct, matriz: false);

    public async Task<PtResult> AgregarJurisdiccionAsync(Guid id, long version, string? pais, CancellationToken ct = default)
    {
        if (Clip(pais, 60) is not string p) { return PtResult.Mal("Elija el pa\u00eds de la jurisdicci\u00f3n"); }
        if (await db.PtCbcJurisdicciones.AnyAsync(j => j.EncargoId == id && j.Pais == p, ct)) { return PtResult.Mal($"{p} ya est\u00e1 en la tabla"); }
        return await EnCbcAsync(id, version, e => { db.PtCbcJurisdicciones.Add(new PtCbcJurisdiccion { TenantId = e.TenantId, EncargoId = id, Pais = p }); return Cambio.Con($"Pa\u00eds por pa\u00eds: se agrega {p}"); }, ct);
    }

    public async Task<PtResult> GuardarJurisdiccionAsync(Guid id, long version, Guid jurisdiccionId, string campo, string? valor, CancellationToken ct = default)
    {
        var j = await db.PtCbcJurisdicciones.FirstOrDefaultAsync(x => x.Id == jurisdiccionId && x.EncargoId == id, ct);
        return await EnCbcAsync(id, version, _ =>
        {
            if (j is null || PtCbc.Cifras.FirstOrDefault(c => c.Campo == campo) is not { Nombre: string nombre }) { return Cambio.Mal("Jurisdicci\u00f3n no encontrada."); }
            decimal? n = null;
            if (Clip(valor, 40) is string s)
            {
                // Una perdida se escribe con signo menos o entre parentesis.
                var menos = s.StartsWith('-') || (s.StartsWith('(') && s.EndsWith(')'));
                if (!TryPesos(s.Trim('-', '(', ')'), out var v)) { return Cambio.Mal("Escriba un n\u00famero sin decimales; una p\u00e9rdida, con signo menos"); }
                if (menos && campo is "noVinculados" or "vinculados" or "empleados" or "activos" && v != 0) { return Cambio.Mal($"{nombre}: no puede ser negativo"); }
                if (campo == "empleados" && v > 10_000_000) { return Cambio.Mal("Revise el n\u00famero de empleados"); }
                n = menos ? -v : v;
            }
            var antes = PtCbc.Valor(j, campo);
            if (antes == n) { return Cambio.Nada; }
            PtCbc.Poner(j, campo, n);
            static string T(decimal? x) => x is decimal d ? d.ToString("N0", Co) : "sin dato";
            return Cambio.Con($"Pa\u00eds por pa\u00eds, {j.Pais}: {nombre} {T(antes)} -> {T(n)}");
        }, ct);
    }

    public async Task<PtResult> QuitarJurisdiccionAsync(Guid id, long version, Guid jurisdiccionId, CancellationToken ct = default)
    {
        var j = await db.PtCbcJurisdicciones.FirstOrDefaultAsync(x => x.Id == jurisdiccionId && x.EncargoId == id, ct);
        var suyas = j is null ? 0 : await db.PtCbcEntidades.CountAsync(x => x.EncargoId == id && x.Pais == j.Pais, ct);
        return await EnCbcAsync(id, version, _ =>
        {
            if (j is null) { return Cambio.Nada; }
            if (suyas > 0) { return Cambio.Mal($"{j.Pais} tiene {suyas} entidad(es): qu\u00edtelas primero"); }
            db.PtCbcJurisdicciones.Remove(j);
            return Cambio.Con($"Pa\u00eds por pa\u00eds: se quita {j.Pais}. Ten\u00eda {string.Join(", ", PtCbc.Cifras.Where(c => PtCbc.Valor(j, c.Campo) is not null).Select(c => $"{c.Nombre} {PtCbc.Valor(j, c.Campo)!.Value.ToString("N0", Co)}").DefaultIfEmpty("la fila vac\u00eda"))}");
        }, ct);
    }

    public async Task<PtResult> GuardarEntidadCbcAsync(Guid id, long version, Guid? entidadId, string? pais, string? nombre, string? taxId, IReadOnlyList<int> actividades, CancellationToken ct = default)
    {
        var x = entidadId is Guid g ? await db.PtCbcEntidades.FirstOrDefaultAsync(y => y.Id == g && y.EncargoId == id, ct) : null;
        if (entidadId is not null && x is null) { return PtResult.Mal("Entidad no encontrada."); }
        if (Clip(nombre, 200) is not string n) { return PtResult.Mal("Escriba el nombre de la entidad"); }
        if (Clip(pais, 60) is not string p || !await db.PtCbcJurisdicciones.AnyAsync(j => j.EncargoId == id && j.Pais == p, ct)) { return PtResult.Mal("Elija una jurisdicci\u00f3n de la tabla"); }
        if (actividades.Count == 0 || actividades.Any(a => a < 1 || a > PtCbc.Actividades.Count)) { return PtResult.Mal("Marque al menos una actividad de la entidad"); }
        return await EnCbcAsync(id, version, e =>
        {
            if (x is null) { db.PtCbcEntidades.Add(x = new PtCbcEntidad { TenantId = e.TenantId, EncargoId = id }); }
            (x.Pais, x.Nombre, x.TaxId, x.Actividades) = (p, n, Clip(taxId, 40), string.Join(',', actividades.Distinct().Order().Select(a => a.ToString(CultureInfo.InvariantCulture))));
            return Cambio.Con($"Pa\u00eds por pa\u00eds, {p}: {(entidadId is null ? "se agrega" : "cambia")} la entidad {n}");
        }, ct);
    }

    public async Task<PtResult> QuitarEntidadCbcAsync(Guid id, long version, Guid entidadId, CancellationToken ct = default)
    {
        var x = await db.PtCbcEntidades.FirstOrDefaultAsync(y => y.Id == entidadId && y.EncargoId == id, ct);
        return await EnCbcAsync(id, version, _ =>
        {
            if (x is null) { return Cambio.Nada; }
            db.PtCbcEntidades.Remove(x);
            return Cambio.Con($"Pa\u00eds por pa\u00eds, {x.Pais}: se quita la entidad {x.Nombre}");
        }, ct);
    }

    public async Task<FileStorageStream?> CbcExcelAsync(Guid id, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null || await db.PtEncargos.AsNoTracking().Include(x => x.Cliente).ThenInclude(c => c!.Tercero).FirstOrDefaultAsync(x => x.Id == id, ct) is not { } e) { return null; }
        var (js, es) = await CbcAsync(id, ct);
        if (js.Count == 0) { return null; }
        var bytes = PtCbc.Excel(e.Cliente!.Tercero!.Nombre, PtEncargoTextos.NitConDv(e.Cliente.Nit), e, js, es);
        return new FileStorageStream(new MemoryStream(bytes), TipoExcel, $"Pais por pais {e.Codigo} BORRADOR.xlsx", bytes.Length);
    }
}
