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
        return _simulada is DateOnly d ? real.AddDays(d.DayNumber - Local(real).DayNumber) : real;
    }

    public DateOnly Hoy() => Local(Ahora());

    private static DateOnly Local(DateTimeOffset utc)
    {
        try { return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(utc, "America/Bogota").DateTime); }
        catch (TimeZoneNotFoundException) { return DateOnly.FromDateTime(utc.UtcDateTime.AddHours(-5)); }
    }
}

/// <summary>Parametros de un ano gravable listos para calcular: topes, festivos y plazos.</summary>
public sealed record PtReglas(int AnioGravable, bool Aprobado, PtTopes Topes, IReadOnlySet<DateOnly> Festivos,
    int MesVencimiento, int DiaHabilInicial, int DiaHabilCbc, string FuenteUvt, string FuenteTopes)
{
    public static PtReglas De(PtParametroAnio p) => new(p.AnioGravable, p.Estado == PtParametroEstado.Aprobado,
        new PtTopes(p.Uvt, p.TopePatrimonio, p.TopeIngresos, p.TopeTipoOperacion, p.TopeJnc, p.TopeCbc,
            p.Jurisdicciones.Select(j => j.Nombre).ToHashSet(StringComparer.OrdinalIgnoreCase)),
        p.Festivos.Select(f => f.Fecha).ToHashSet(), p.MesVencimiento, p.DiaHabilInicial, p.DiaHabilCbc,
        p.Fuentes.FirstOrDefault(f => f.Bloque == PtBloque.Uvt)?.Fuente ?? string.Empty,
        p.Fuentes.FirstOrDefault(f => f.Bloque == PtBloque.Topes)?.Fuente ?? string.Empty);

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

    /// <summary>
    /// Actualiza obligaciones, vencimientos y programaciones de un encargo rastreado por <paramref name="db"/>. No guarda.
    /// Devuelve los textos de lo que cambio, para la bitacora.
    /// </summary>
    public static IReadOnlyList<string> Aplicar(IApplicationDbContext db, PtEncargo e, string nit, PtReglas reglas, DateTimeOffset ahora)
    {
        var nuevo = e.CalculadoEn is null;
        var r = PtSujecion.Calcular(Cifras(e), reglas.Topes);
        var log = new List<string>();
        foreach (var o in PtObligaciones.Todas)
        {
            var c = r.De(o);
            var fila = e.Obligaciones.FirstOrDefault(x => x.Obligacion == o);
            if (fila is null) { db.PtEncargoObligaciones.Add(fila = new PtEncargoObligacion { TenantId = e.TenantId, EncargoId = e.Id, Obligacion = o }); }
            var antes = fila.Exigida;
            var venceAntes = fila.Vence;
            fila.Exigida = c.Aplica;
            fila.Presenta = o == PtObligacion.CBC && r.PresentaPaisPorPais;
            fila.Regla = c.Regla;
            fila.Motivo = Corta(c.Motivo, 500);
            fila.Cifra = Corta(c.Cifra, 2000);
            fila.Fuente = c.Fuente;
            fila.Vence = reglas.Vence(o, nit, fila.Presenta);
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
            if (antes != fila.Exigida) { log.Add($"{PtObligaciones.Nombre(o)}: {(fila.Exigida ? "ahora la exige la ley" : "la ley ya no la exige")}. {c.Motivo} ({c.Regla})"); }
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
            Texto = Corta(texto, 1000),
        });
    }

    private static string Corta(string s, int max) => s.Length > max ? s[..max] : s;
}
