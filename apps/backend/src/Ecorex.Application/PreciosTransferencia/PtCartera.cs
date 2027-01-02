using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

public enum PtColor
{
    Rojo = 1,
    Amarillo = 2,
    Verde = 3
}

/// <summary>Formulario que sigue en manos del cliente despues de su fecha limite.</summary>
public sealed record PtVencidoDto(PtForm Clave, DateOnly Limite, int DiasAtraso);

/// <param name="Holgura">Dias al vencimiento menos los de elaboracion; null si no hay vencimiento o ya se entrego.</param>
public sealed record PtSemaforoDto(PtColor Color, string Motivo, int? Holgura, IReadOnlyList<PtVencidoDto> Vencidos)
{
    public int Atraso => Vencidos.Count == 0 ? 0 : Vencidos.Max(v => v.DiasAtraso);
}

/// <summary>
/// Semaforo del encargo (nota 13, seccion 9; RF-RPT-05). Calculo puro. Los hallazgos de calidad (RN-PT-92) entran con la entrega de calidad.
/// </summary>
public static class PtSemaforo
{
    public const int DiasXmlRechazado = 5;

    public static PtSemaforoDto Calcular(PtEncargoEstado estado, DateOnly? vence, DateOnly hoy, PtReglas r, IReadOnlyList<PtVencidoDto> vencidos, DateOnly? xmlRechazadoVence = null)
    {
        // Un XML rechazado pone en rojo tambien lo entregado: la declaracion sigue sin presentar.
        if (xmlRechazadoVence is DateOnly x && estado is not (PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado or PtEncargoEstado.Cancelado or PtEncargoEstado.Suspendido)
            && (x < hoy ? 0 : PtCalendario.HabilesEntre(hoy, x, r.Festivos)) is var h5 and <= DiasXmlRechazado)
        {
            return new(PtColor.Rojo, x < hoy ? "XML 1125 rechazado y ya venci\u00f3" : $"XML 1125 rechazado y vence en {h5} d\u00eda(s) h\u00e1bil(es)", null, vencidos);
        }
        if (PtEncargoTextos.Terminado(estado)) { return new(PtColor.Verde, PtEncargoTextos.Estado(estado), null, []); }
        // Mientras no se mida el avance del documento, lo que falta por elaborar son todos los dias que la firma se reserva.
        int? holgura = vence is DateOnly v ? v.DayNumber - hoy.DayNumber - r.DiasElaboracion : null;
        var graves = vencidos.Count(x => x.DiasAtraso > r.AtrasoRojo);
        var maximo = vencidos.Count == 0 ? 0 : vencidos.Max(x => x.DiasAtraso);

        var motivos = new List<string>();
        if (holgura < 0) { motivos.Add($"Holgura negativa ({holgura} d)"); }
        if (graves > 0) { motivos.Add($"{graves} {(graves == 1 ? "pendiente" : "pendientes")} del cliente con m\u00e1s de {r.AtrasoRojo} d\u00edas de atraso ({maximo} d)"); }
        if (motivos.Count > 0) { return new(PtColor.Rojo, string.Join(" \u00b7 ", motivos), holgura, vencidos); }

        if (holgura < r.HolguraAmarilla) { motivos.Add($"Holgura de {holgura} d"); }
        if (vencidos.Count > 0) { motivos.Add($"{vencidos.Count} {(vencidos.Count == 1 ? "pendiente del cliente vencido" : "pendientes del cliente vencidos")} ({maximo} d de atraso)"); }
        return motivos.Count > 0 ? new(PtColor.Amarillo, string.Join(" \u00b7 ", motivos), holgura, vencidos)
            : new(PtColor.Verde, holgura is int h ? $"Holgura de {h} d" : "Sin vencimiento", holgura, vencidos);
    }

    /// <summary>
    /// Fecha limite de un formulario que sigue en manos del cliente; null si ya no lo esta. El devuelto tiene su propio plazo de correccion,
    /// para no nacer vencido.
    /// </summary>
    public static DateOnly? Limite(PtEncargoEstado encargo, DateOnly? delEncargo, PtFormEstado estado, DateOnly? correccionDesde, PtReglas? r)
    {
        if (delEncargo is not DateOnly limite || PtEncargoTextos.SoloLectura(encargo) || estado is not (PtFormEstado.Pendiente or PtFormEstado.EnDiligenciamiento or PtFormEstado.Devuelto)) { return null; }
        return r is not null && correccionDesde is DateOnly d && PtCalendario.SumarHabiles(d, r.PlazoCorreccion, r.Festivos) is var c && c > limite ? c : limite;
    }

    /// <summary>Formularios vencidos de todos los encargos, o de uno, en pocas consultas.</summary>
    public static async Task<ILookup<Guid, PtVencidoDto>> VencidosAsync(IApplicationDbContext db, IReadOnlyDictionary<int, PtReglas> reglas, DateOnly hoy, Guid? encargoId, CancellationToken ct)
    {
        var encargos = await db.PtEncargos.AsNoTracking()
            .Where(e => e.Estado != PtEncargoEstado.Borrador && e.LimiteInsumos < hoy && (encargoId == null || e.Id == encargoId))
            .Select(e => new
            {
                e.Id,
                e.Estado,
                e.AnioGravable,
                e.LimiteInsumos,
                Cliente = e.Cliente!.Tercero!.Nombre,
                e.Cliente.Nit,
                e.Cliente.Actividad,
                e.Cliente.AdminCorreo,
                e.GrupoMultinacional,
                e.Matriz,
                e.Ingresos,
                e.Patrimonio,
                e.IngresosConsolidados,
            }).ToListAsync(ct);
        encargos.RemoveAll(e => PtEncargoTextos.SoloLectura(e.Estado));
        if (encargos.Count == 0) { return Array.Empty<PtVencidoDto>().ToLookup(_ => Guid.Empty); }
        var ids = encargos.Select(e => e.Id).ToList();
        var tipos = (await db.PtEncargoOperaciones.AsNoTracking().Where(o => ids.Contains(o.EncargoId)).Select(o => new { o.EncargoId, o.Tipo }).ToListAsync(ct)).ToLookup(o => o.EncargoId, o => o.Tipo);
        var vinculados = (await db.PtEncargoOperaciones.AsNoTracking().Where(o => ids.Contains(o.EncargoId)).Select(o => new { o.EncargoId, o.VinculadoId }).Distinct().ToListAsync(ct)).ToLookup(o => o.EncargoId);
        // Sin el contenido: aqui solo importa en que estado va cada uno.
        var filas = (await db.PtFormularios.AsNoTracking().Where(f => ids.Contains(f.EncargoId))
            .Select(f => new { f.EncargoId, f.Clave, f.Estado, f.AplicaManual, f.CorreccionDesde }).ToListAsync(ct)).ToLookup(f => f.EncargoId);

        return encargos.SelectMany(e =>
        {
            var x = new PtFormContexto(e.Cliente, e.Nit, e.Actividad, e.AdminCorreo, e.GrupoMultinacional, e.Matriz, tipos[e.Id].ToList(), vinculados[e.Id].Count(), e.Ingresos, e.Patrimonio, e.IngresosConsolidados, 0, 0);
            return PtFormCatalogo.Todos.Select(d =>
            {
                var fila = filas[e.Id].FirstOrDefault(f => f.Clave == d.Clave);
                var vivo = new PtFormVivo(d, x) { Fila = fila is null ? null : new PtFormulario { Clave = fila.Clave, Estado = fila.Estado, AplicaManual = fila.AplicaManual, CorreccionDesde = fila.CorreccionDesde } };
                var limite = Limite(e.Estado, e.LimiteInsumos, vivo.Estado, fila?.CorreccionDesde, reglas.GetValueOrDefault(e.AnioGravable));
                return (e.Id, Clave: d.Clave, Limite: limite);
            });
        }).Where(v => v.Limite < hoy).ToLookup(v => v.Id, v => new PtVencidoDto(v.Clave, v.Limite!.Value, hoy.DayNumber - v.Limite.Value.DayNumber));
    }
}
