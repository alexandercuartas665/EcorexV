using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Fecha simulada para recorrer los casos del manual. Solo la registra la app en desarrollo.</summary>
public sealed record PtFechaSimulada(DateOnly Hoy);

/// <summary>Reloj del modulo: la hora real, salvo que haya una fecha simulada (solo desarrollo).</summary>
public interface IPtReloj
{
    DateTimeOffset Ahora();
    /// <summary>Hoy en la zona horaria de la empresa.</summary>
    DateOnly Hoy();
}

public sealed class PtReloj(TimeProvider clock, IEnumerable<PtFechaSimulada> simulada) : IPtReloj
{
    private readonly DateOnly? _simulada = simulada.FirstOrDefault()?.Hoy;

    public DateTimeOffset Ahora()
    {
        var real = clock.GetUtcNow();
        return _simulada is DateOnly d ? real.AddDays(d.DayNumber - PtZona.Local(real).DayNumber) : real;
    }

    public DateOnly Hoy() => PtZona.Local(Ahora());
}

/// <summary>El regimen es colombiano: sus plazos corren en la hora legal de Colombia (UTC-5, sin cambio de hora).</summary>
public static class PtZona
{
    private static readonly TimeSpan Colombia = TimeSpan.FromHours(-5);

    public static DateOnly Local(DateTimeOffset utc) => DateOnly.FromDateTime(LocalConHora(utc));
    public static DateTime LocalConHora(DateTimeOffset utc) => utc.ToOffset(Colombia).DateTime;

    /// <summary>Ultimo minuto de ese dia, en UTC.</summary>
    public static DateTimeOffset Fin(DateOnly d) => new DateTimeOffset(d.ToDateTime(new TimeOnly(23, 59)), Colombia).ToUniversalTime();
}

/// <summary>Parametros de un ano gravable listos para calcular: topes, festivos y plazos.</summary>
public sealed record PtReglas(int AnioGravable, bool Aprobado, PtTopes Topes, IReadOnlySet<DateOnly> Festivos,
    int MesVencimiento, int DiaHabilInicial, int DiaHabilCbc, string FuenteUvt, string FuenteTopes)
{
    /// <param name="uvtPrevia">UVT de los parametros del ano anterior, si existen.</param>
    public static PtReglas De(PtParametroAnio p, decimal? uvtPrevia = null) => new(p.AnioGravable, p.Estado == PtParametroEstado.Aprobado,
        new PtTopes(p.Uvt, p.TopePatrimonio, p.TopeIngresos, p.TopeTipoOperacion, p.TopeJnc, p.TopeCbc,
            p.Jurisdicciones.Select(j => j.Nombre).ToHashSet(StringComparer.OrdinalIgnoreCase))
        {
            Criterio = PtCriterio.De(p),
            Anio = p.AnioGravable,
            UvtAnterior = uvtPrevia ?? p.UvtAnterior,
        },
        p.Festivos.Select(f => f.Fecha).ToHashSet(), p.MesVencimiento, p.DiaHabilInicial, p.DiaHabilCbc,
        p.Fuentes.FirstOrDefault(f => f.Bloque == PtBloque.Uvt)?.Fuente ?? string.Empty,
        p.Fuentes.FirstOrDefault(f => f.Bloque == PtBloque.Topes)?.Fuente ?? string.Empty)
    {
        Recordatorios = p.Recordatorios.Split(',').Select(x => int.TryParse(x, out var n) ? n : -1).Where(n => n >= 0).Distinct().OrderDescending().ToList(),
        PlazoInsumos = p.PlazoInsumos,
        PlazoCorreccion = p.PlazoCorreccion,
        AtrasoRojo = p.AtrasoRojo,
        HolguraAmarilla = p.HolguraAmarilla,
        DiasElaboracion = p.DiasElaboracion ?? PtCatalogo.DiasElaboracionBase,
        TasaAlerta = p.TasaAlerta ?? PtControl.TasaAlertaBase,
        ToleranciaEeff = p.ToleranciaEeff ?? PtControl.ToleranciaBase,
        SumaExigida = p.SumaExigida ?? false,
        ToleranciaSuma = p.ToleranciaSuma ?? 0,
        DiasRutIfe = p.DiasRutIfe ?? PtCatalogo.DiasRutIfeBase,
        Total1125PorPais = p.Total1125PorPais ?? false,
        CodigosPais = Pt1125.Paises(p.CodigosPais),
        Analisis = PtOpcionesAnalisis.De(p),
        Documento = PtOpcionesDocumento.De(p),
        Ia = PtOpcionesIa.De(p),
        Manejo = PtOpcionesManejo.De(p),
        Otras = PtOpcionesOtras.De(p),
        Emision = PtOpcionesEmision.De(p),
        Despues = PtOpcionesDespues.De(p),
        Tarifas = PtCatalogo.TarifasDe(p),
        UvtSancion = p.UvtSancion,
        SancionMinima = p.SancionMinima,
        Version1125 = p.Version1125,
    };

    /// <summary>Dias antes del vencimiento en que se avisa (RN-PT-24), de mayor a menor.</summary>
    public IReadOnlyList<int> Recordatorios { get; init; } = [];
    /// <summary>Dias habiles que tiene el cliente para entregar sus insumos.</summary>
    public int PlazoInsumos { get; init; }
    public int PlazoCorreccion { get; init; }
    /// <summary>Dias de atraso de un pendiente del cliente que ponen el semaforo en rojo.</summary>
    public int AtrasoRojo { get; init; }
    /// <summary>Por debajo de esta holgura el semaforo queda en amarillo.</summary>
    public int HolguraAmarilla { get; init; }
    /// <summary>Dias calendario que la firma se reserva para elaborar antes del vencimiento legal.</summary>
    public int DiasElaboracion { get; init; } = PtCatalogo.DiasElaboracionBase;
    /// <summary>Tasa en % desde la que se avisa un posible error de escala (RN-PT-51).</summary>
    public decimal TasaAlerta { get; init; } = PtControl.TasaAlertaBase;
    /// <summary>Diferencia en % que la V2 acepta entre la matriz y los estados financieros (RN-PT-48).</summary>
    public decimal ToleranciaEeff { get; init; } = PtControl.ToleranciaBase;
    public bool SumaExigida { get; init; }
    public decimal ToleranciaSuma { get; init; }
    /// <summary>Dias habiles antes de vencer en que se verifican el RUT y el instrumento de firma; la norma pide al menos 3.</summary>
    public int DiasRutIfe { get; init; } = PtCatalogo.DiasRutIfeBase;
    /// <summary>El valor total del XML 1125 suma la casilla "pais", como dice el anexo, y no los montos.</summary>
    public bool Total1125PorPais { get; init; }
    public IReadOnlyDictionary<string, string> CodigosPais { get; init; } = Pt1125.PaisesBase;
    public string Version1125 { get; init; } = string.Empty;
    public PtOpcionesAnalisis Analisis { get; init; } = new();
    public PtOpcionesDocumento Documento { get; init; } = new();
    public PtOpcionesIa Ia { get; init; } = new();
    public PtOpcionesManejo Manejo { get; init; } = new();
    public PtOpcionesOtras Otras { get; init; } = new();
    public PtOpcionesEmision Emision { get; init; } = new();
    public PtOpcionesDespues Despues { get; init; } = new();
    /// <summary>Tarifas y topes del art. 260-11, por clave.</summary>
    public IReadOnlyDictionary<string, decimal> Tarifas { get; init; } = PtCatalogo.Tarifas.ToDictionary(t => t.Key, t => t.Value.Base);
    /// <summary>UVT con que se liquidan las sanciones.</summary>
    public decimal UvtSancion { get; init; }
    public decimal SancionMinima { get; init; }

    /// <summary>
    /// Topes para calcular un encargo: el borrador usa la opcion del ano; el activado conserva la suya hasta que el gerente o el socio aplique la nueva.
    /// </summary>
    public PtTopes TopesDe(PtEncargo e) => e.Estado == PtEncargoEstado.Borrador ? Topes
        : Topes with { Criterio = PtCriterio.De(e) };

    public PtControl Control(PtEncargo e) => new(TopesDe(e).Criterio, TasaAlerta, ToleranciaEeff) { SumaExigida = SumaExigida, ToleranciaSuma = ToleranciaSuma };

    /// <summary>RN-PT-23: unos dias habiles antes de vencer se verifican el RUT y el instrumento de firma.</summary>
    public DateOnly HitoRut(DateOnly vence) => PtCalendario.SumarHabiles(vence, -DiasRutIfe, Festivos);

    /// <summary>Todos los anos de la empresa, del mas viejo al mas nuevo.</summary>
    public static async Task<IReadOnlyList<PtReglas>> TodasAsync(IApplicationDbContext db, CancellationToken ct = default)
    {
        var anios = await db.PtParametrosAnio.AsNoTracking().OrderBy(p => p.AnioGravable).ToListAsync(ct);
        var fuentes = (await db.PtParametroFuentes.AsNoTracking().ToListAsync(ct)).ToLookup(x => x.ParametroAnioId);
        var festivos = (await db.PtParametroFestivos.AsNoTracking().ToListAsync(ct)).ToLookup(x => x.ParametroAnioId);
        var jnc = (await db.PtParametroJurisdicciones.AsNoTracking().ToListAsync(ct)).ToLookup(x => x.ParametroAnioId);
        var tarifas = (await db.PtParametroTarifas.AsNoTracking().ToListAsync(ct)).ToLookup(x => x.ParametroAnioId);
        foreach (var p in anios)
        {
            p.Tarifas = tarifas[p.Id].ToList();
            p.Fuentes = fuentes[p.Id].ToList();
            p.Festivos = festivos[p.Id].ToList();
            p.Jurisdicciones = jnc[p.Id].ToList();
        }
        return anios.Select(p => De(p, anios.FirstOrDefault(x => x.AnioGravable == p.AnioGravable - 1)?.Uvt)).ToList();
    }

    public bool EsJnc(string? pais) => pais is not null && Topes.Jurisdicciones.Contains(pais);
    public decimal EnUvt(decimal pesos) => pesos / Topes.Uvt;

    /// <summary>Dia habil del mes en que vence segun el ultimo digito del NIT.</summary>
    public int? Ordinal(string? nit) => PtCalendario.UltimoDigito(nit) is int d ? PtCalendario.OrdinalPorDigito(d, DiaHabilInicial) : null;

    /// <summary>El pais por pais vence en diciembre solo para quien presenta; quien notifica lo hace con la declaracion.</summary>
    public DateOnly? Vence(PtObligacion o, string? nit, bool presenta)
        => o == PtObligacion.CBC && presenta ? PtCalendario.VencimientoCbc(AnioGravable, DiaHabilCbc, Festivos)
            : PtCalendario.UltimoDigito(nit) is int d ? PtCalendario.Vencimiento(d, AnioGravable, MesVencimiento, DiaHabilInicial, Festivos) : null;
}

/// <summary>Textos y valores por defecto de las obligaciones.</summary>
public static class PtObligaciones
{
    public static readonly IReadOnlyList<PtObligacion> Todas = [PtObligacion.DI, PtObligacion.IL, PtObligacion.IM, PtObligacion.CBC];

    public static string Corto(PtObligacion o) => o == PtObligacion.CBC ? "CbC" : o.ToString();

    public static string Nombre(PtObligacion o) => o switch
    {
        PtObligacion.DI => "Declaraci\u00f3n informativa",
        PtObligacion.IL => "Informe local",
        PtObligacion.IM => "Informe maestro",
        _ => "Pa\u00eds por pa\u00eds",
    };

    public static string Flujo(PtObligacion o) => "FLW-PT-" + o;

    /// <summary>Dias antes del vencimiento en que arranca el flujo, si nadie dice otra cosa.</summary>
    public static int DiasAntes(PtObligacion o, bool presenta) => o switch
    {
        PtObligacion.DI => 60,
        PtObligacion.IL => 90,
        PtObligacion.IM => 75,
        _ => presenta ? 30 : 45,
    };

    public static PtConclusion De(this PtSujecionResultado r, PtObligacion o) => o switch
    {
        PtObligacion.DI => r.Declaracion,
        PtObligacion.IL => r.InformeLocal,
        PtObligacion.IM => r.InformeMaestro,
        _ => r.PaisPorPais,
    };
}

/// <summary>Aplica el calculo de sujecion a un encargo ya cargado con su detalle. No guarda.</summary>
public static class PtRecalculo
{
    public static PtCifras Cifras(PtEncargo e)
    {
        var paises = e.Vinculados.Where(v => !v.IsDeleted).ToDictionary(v => v.Id, v => v.Pais);
        return new PtCifras(e.Patrimonio, e.Ingresos, e.GrupoMultinacional, e.RolCbc, e.IngresosConsolidados,
            e.Operaciones.Where(o => !o.IsDeleted)
                .Select(o => new PtOperacionCalculo(o.Tipo, paises.GetValueOrDefault(o.VinculadoId), o.Monto, o.Principal, o.Deducible)).ToList());
    }

    /// <summary>La obligacion no se trabaja en este encargo aunque el calculo la exija: el socio aprobo su No aplica, o el encargo deriva de otro por una sola.</summary>
    public static bool Fuera(PtEncargo e, PtObligacion o) => (e.SoloObligacion is PtObligacion sola && sola != o) || e.Obligaciones.Any(x => x.Obligacion == o && x.NaAprobadaEn is not null);

    /// <summary>En un encargo derivado manda el plazo para corregir o responder.</summary>
    public static DateOnly? Vence(PtEncargo e, PtReglas reglas, PtObligacion o, string? nit, bool presenta) => e.SoloObligacion == o ? e.Plazo : reglas.Vence(o, nit, presenta);

    /// <summary>
    /// Actualiza obligaciones, vencimientos y programaciones de un encargo rastreado por <paramref name="db"/>. No guarda.
    /// Devuelve los textos de lo que cambio, para la bitacora.
    /// </summary>
    public static IReadOnlyList<string> Aplicar(IApplicationDbContext db, PtEncargo e, string nit, PtReglas reglas, DateTimeOffset ahora)
    {
        var nuevo = e.CalculadoEn is null;
        var r = PtSujecion.Calcular(Cifras(e), reglas.TopesDe(e));
        var log = new List<string>();
        foreach (var o in PtObligaciones.Todas)
        {
            var c = r.De(o);
            var fila = e.Obligaciones.FirstOrDefault(x => x.Obligacion == o);
            if (fila is null) { db.PtEncargoObligaciones.Add(fila = new PtEncargoObligacion { TenantId = e.TenantId, EncargoId = e.Id, Obligacion = o }); }
            var antes = fila.Exigida;
            var venceAntes = fila.Vence;
            var fuera = Fuera(e, o);
            fila.Exigida = !fuera && (c.Aplica || e.SoloObligacion == o);
            if (fuera) { fila.Contratada = false; }
            fila.Presenta = o == PtObligacion.CBC && r.PresentaPaisPorPais;
            fila.Regla = c.Regla;
            fila.Motivo = Corta(c.Motivo, 500);
            fila.Cifra = Corta(c.Cifra, 2000);
            fila.Fuente = c.Fuente;
            fila.Vence = Vence(e, reglas, o, nit, fila.Presenta);
            if (fila.Aplica && fila.Estado == PtObligacionEstado.NoAplica) { fila.Estado = PtObligacionEstado.Pendiente; }
            if (!fila.Aplica && fila.Estado == PtObligacionEstado.Pendiente) { fila.Estado = PtObligacionEstado.NoAplica; }
            if (fila.Aplica && e.Programaciones.All(p => p.Obligacion != o))
            {
                db.PtEncargoProgramaciones.Add(new PtEncargoProgramacion
                {
                    TenantId = e.TenantId,
                    EncargoId = e.Id,
                    Obligacion = o,
                    DiasAntes = PtObligaciones.DiasAntes(o, fila.Presenta),
                    ResponsableId = o is PtObligacion.IL or PtObligacion.IM ? e.DocumentadorId ?? e.GerenteId : e.GerenteId,
                });
            }
            if (nuevo) { continue; }
            if (antes != fila.Exigida && !fuera) { log.Add($"{PtObligaciones.Nombre(o)}: {(fila.Exigida ? "ahora la exige la ley" : "la ley ya no la exige")}. {c.Motivo} ({c.Regla})"); }
            if (antes && !fila.Aplica && fila.NaAprobadaEn is null && e.Programaciones.FirstOrDefault(p => p.Obligacion == o)?.TaskNumber is string abierta)
            {
                log.Add($"La tarea {abierta} ({PtObligaciones.Flujo(o)}) sigue en el tablero: el gerente decide si la cierra");
            }
            if (fila.Aplica && venceAntes is DateOnly v0 && fila.Vence is DateOnly v1 && v0 != v1)
            {
                log.Add($"{PtObligaciones.Nombre(o)}: el vencimiento pasa del {v0:dd/MM/yyyy} al {v1:dd/MM/yyyy}; la programaci\u00f3n sigue esa fecha");
                // Los dias por defecto dependen de si presenta o notifica: solo se cambian si nadie los toco.
                if (o == PtObligacion.CBC && e.Programaciones.FirstOrDefault(p => p.Obligacion == o) is { } prog && prog.DiasAntes == PtObligaciones.DiasAntes(o, !fila.Presenta))
                {
                    prog.DiasAntes = PtObligaciones.DiasAntes(o, fila.Presenta);
                }
            }
        }
        var tipos = r.Tipos.Where(t => t.Documenta).Select(t => t.Tipo).ToList();
        var previos = e.TiposDocumentados.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (!nuevo && e.Estado != PtEncargoEstado.Borrador)
        {
            var entran = tipos.Except(previos).ToList();
            var salen = previos.Except(tipos).ToList();
            if (entran.Count + salen.Count > 0)
            {
                log.Add("Cambi\u00f3 el alcance del informe local: " + string.Join(" y ", new[]
                {
                    entran.Count > 0 ? $"pasa(n) a documentarse el tipo {string.Join(", ", entran)}" : null,
                    salen.Count > 0 ? $"deja(n) de documentarse el tipo {string.Join(", ", salen)}" : null,
                }.Where(x => x is not null)) + ". El gerente debe revisar el plan");
            }
        }
        e.TiposDocumentados = string.Join(",", tipos);
        e.CalculadoEn = ahora;
        return log;
    }

    /// <summary>
    /// Que cambiaria en un encargo activado si tomara las opciones del ano. Vacio si ya la tiene, si esta en borrador (la toma
    /// solo) o si ya se entrego (no se mueve).
    /// </summary>
    public static IReadOnlyList<string> OpcionPorAplicar(PtEncargo e, PtReglas reglas)
    {
        if (e.Estado == PtEncargoEstado.Borrador || PtEncargoTextos.SoloLectura(e.Estado)) { return []; }
        var suya = reglas.TopesDe(e);
        var cambios = suya.Criterio.Frente(reglas.Topes.Criterio).ToList();
        if (cambios.Count == 0) { return []; }
        var cifras = Cifras(e);
        var (hoy, luego) = (PtSujecion.Calcular(cifras, suya), PtSujecion.Calcular(cifras, reglas.Topes));
        var efecto = PtObligaciones.Todas.Where(o => hoy.De(o).Aplica != luego.De(o).Aplica)
            .Select(o => $"{PtObligaciones.Nombre(o)}: {(luego.De(o).Aplica ? "la exigir\u00eda la ley" : "la ley ya no la exigir\u00eda")}").ToList();
        var (docHoy, docLuego) = (Documentan(hoy), Documentan(luego));
        if (docLuego.Except(docHoy).ToList() is { Count: > 0 } entran) { efecto.Add($"Pasar\u00eda a documentarse el tipo {string.Join(", ", entran)}"); }
        if (docHoy.Except(docLuego).ToList() is { Count: > 0 } salen) { efecto.Add($"Dejar\u00eda de documentarse el tipo {string.Join(", ", salen)}"); }
        return [.. cambios, .. efecto.DefaultIfEmpty("No cambia las obligaciones ni los tipos que se documentan")];

        static List<string> Documentan(PtSujecionResultado r) => r.Tipos.Where(t => t.Documenta).Select(t => t.Tipo).ToList();
    }

    /// <summary>Carga encargos rastreados con su detalle, una consulta por tabla (varios Include multiplicarian las filas).</summary>
    public static async Task<List<PtEncargo>> CargarAsync(IApplicationDbContext db, IQueryable<PtEncargo> q, CancellationToken ct)
    {
        var lista = await q.Include(e => e.Cliente).ToListAsync(ct);
        var ids = lista.Select(e => e.Id).ToList();
        await db.PtEncargoObligaciones.Where(x => ids.Contains(x.EncargoId)).LoadAsync(ct);
        await db.PtEncargoVinculados.Where(x => ids.Contains(x.EncargoId)).LoadAsync(ct);
        await db.PtEncargoOperaciones.Where(x => ids.Contains(x.EncargoId)).LoadAsync(ct);
        await db.PtEncargoProgramaciones.Where(x => ids.Contains(x.EncargoId)).LoadAsync(ct);
        return lista;
    }

    /// <summary>Agrega una linea a la bitacora y marca el encargo para la concurrencia optimista.</summary>
    public static void Anotar(IApplicationDbContext db, PtEncargo e, PtYoDto yo, DateTimeOffset ahora, string texto)
    {
        e.Version++;
        db.PtEncargoBitacora.Add(new PtEncargoBitacora
        {
            TenantId = e.TenantId,
            EncargoId = e.Id,
            UserId = yo.UserId,
            UserNombre = yo.Nombre,
            Rol = yo.Rol,
            Fecha = ahora,
            Texto = Corta(PtTexto.UnPunto(texto), 1000),
        });
    }

    private static string Corta(string s, int max) => s.Length > max ? s[..max] : s;
}
