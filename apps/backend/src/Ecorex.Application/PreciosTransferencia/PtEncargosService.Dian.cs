using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Un error del XML rechazado, como lo ve la firma. <paramref name="Celda"/>: fila y casilla de la matriz.</summary>
public sealed record PtErrorPorCorregirDto(int Indice, string Celda, string Texto, bool Pendiente, string Como);

public sealed record PtRechazoDianDto(int Orden, int VersionPublicada, string Por, DateTimeOffset Fecha, IReadOnlyList<PtErrorPorCorregirDto> Errores)
{
    public int Pendientes => Errores.Count(e => e.Pendiente);
}

/// <summary>Lo que traeria a la matriz un Excel, antes de importarlo. Las filas que el archivo no trae se conservan.</summary>
public sealed record PtImportacionDto(IReadOnlyList<string> Errores, IReadOnlyList<string> Cambios, int SeConservan);

public partial interface IPtEncargosService
{
    /// <summary>Rechazo vigente del XML 1125; null si no hay o si quien pide no es de la firma.</summary>
    Task<PtRechazoDianDto?> RechazoDianAsync(Guid id, CancellationToken ct = default);
    /// <summary>Da por atendido un error que no se corrige cambiando la casilla.</summary>
    Task<PtResult> AtenderErrorDianAsync(Guid id, long version, int indice, string? nota, CancellationToken ct = default);
    Task<PtImportacionDto?> VerImportacionAsync(Guid id, byte[] archivo, CancellationToken ct = default);
    Task<PtResult> ImportarMatrizAsync(Guid id, long version, string? motivo, string nombre, byte[] archivo, CancellationToken ct = default);
}

/// <summary>Correccion de un XML rechazado por la DIAN e importacion de la matriz desde Excel.</summary>
public sealed partial class PtEncargosService
{
    // ============================================== XML rechazado ==============================================

    /// <summary>Un error ubicado se corrige solo, cuando la casilla deja de decir lo que rechazo la DIAN. Los demas los atiende una persona.</summary>
    internal static PtRechazoDianDto Rechazo(PtRespuestaDian r, IReadOnlyList<Pt1125Registro> hoy) => new(r.Orden, r.VersionPublicada, r.Por, r.Fecha,
        PtFormulariosService.Errores(r).Select((x, i) =>
        {
            var celda = x.Registro is int n ? $"Registro {n}{(x.Casilla is int c ? $", casilla {c}" : "")}{(hoy.Count >= n ? $" (fila {hoy[n - 1].Fila} de la matriz)" : "")}" : x.Casilla is int s ? $"Casilla {s}" : "Todo el archivo";
            if (x.Atendido is string nota) { return new PtErrorPorCorregirDto(i, celda, x.Texto, false, $"Atendido: {nota}"); }
            if (x.Registro is not int k || x.Casilla is not int cas || x.Era is null) { return new PtErrorPorCorregirDto(i, celda, x.Texto, true, "Corr\u00edjalo y m\u00e1rquelo como atendido"); }
            if (hoy.Count < k) { return new PtErrorPorCorregirDto(i, celda, x.Texto, false, "Esa operaci\u00f3n ya no est\u00e1 en la matriz"); }
            var (era, es) = (x.Era.Length == 0 ? "sin dato" : x.Era, Pt1125.Valor(hoy[k - 1], cas) is { Length: > 0 } v ? v : "sin dato");
            return era == es ? new PtErrorPorCorregirDto(i, celda, x.Texto, true, $"Sigue en {es}") : new PtErrorPorCorregirDto(i, celda, x.Texto, false, $"Corregida: de {era} a {es}");
        }).ToList());

    private Task<PtRespuestaDian?> UltimoRechazoAsync(PtEncargo e, CancellationToken ct) => e.XmlRechazadoEn is null ? Task.FromResult<PtRespuestaDian?>(null)
        : db.PtRespuestasDian.AsNoTracking().Where(r => r.EncargoId == e.Id).OrderByDescending(r => r.Orden).FirstOrDefaultAsync(ct);

    public async Task<PtRechazoDianDto?> RechazoDianAsync(Guid id, CancellationToken ct = default)
        => (await YoAsync(ct)).Rol is null || await FotoAsync(id, ct) is not { Rechazo: { } r } f ? null : Rechazo(r, f.Registros());

    public async Task<PtResult> AtenderErrorDianAsync(Guid id, long version, int indice, string? nota, CancellationToken ct = default)
    {
        if (Clip(nota, 300) is not string m) { return PtResult.Mal("Escriba c\u00f3mo se atendi\u00f3"); }
        if (await FotoAsync(id, ct) is not { Rechazo: { } r } f) { return PtResult.Mal("No hay un rechazo de la DIAN por corregir"); }
        if (Rechazo(r, f.Registros()).Errores.FirstOrDefault(x => x.Indice == indice) is not { Pendiente: true } er) { return PtResult.Mal("Ese error ya no est\u00e1 pendiente"); }
        var todos = PtFormulariosService.Errores(r).ToList();
        todos[indice] = todos[indice] with { Atendido = m };
        db.SoltarRastreo();
        var fila = await db.PtRespuestasDian.FirstAsync(x => x.Id == r.Id, ct);
        return await CapturaAsync(id, version, (_, _) =>
        {
            fila.ErroresJson = JsonSerializer.Serialize(todos);
            return Cambio.Con($"Error de la DIAN atendido, {er.Celda}: {er.Texto}. C\u00f3mo: {m}");
        }, ct, calcula: false);
    }

    // ============================================== Importar la matriz ==============================================

    public async Task<PtImportacionDto?> VerImportacionAsync(Guid id, byte[] archivo, CancellationToken ct = default)
    {
        if (!Puede(await YoAsync(ct), Captura) || await FotoAsync(id, ct) is not { } f) { return null; }
        var libro = PtFormulariosService.LeerDe(f.E, archivo);
        if (libro.Errores.Count > 0) { return new(libro.Errores, [], 0); }
        var c = PtFormulariosService.Cruzar(f.E, libro);
        return new([], c.Cambios, c.Sobran.Count);
    }

    public async Task<PtResult> ImportarMatrizAsync(Guid id, long version, string? motivo, string nombre, byte[] archivo, CancellationToken ct = default)
    {
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo de la importaci\u00f3n: queda en la bit\u00e1cora"); }
        db.SoltarRastreo();
        var arr = await db.PtCompuertaEventos.AsNoTracking().Where(x => x.EncargoId == id && x.Compuerta == PtCompuerta.ARR).OrderByDescending(x => x.Orden).Select(x => new { x.Orden, x.Accion }).FirstOrDefaultAsync(ct);
        var reaprobar = arr?.Accion == PtCompuertaAccion.Aprobada;
        return await CapturaAsync(id, version, (e, _) =>
        {
            var libro = PtFormulariosService.LeerDe(e, archivo);
            if (libro.Errores.Count > 0) { return Cambio.Mal($"La plantilla tiene datos por corregir: {string.Join("; ", libro.Errores.Take(3))}"); }
            var c = PtFormulariosService.Cruzar(e, libro);
            if (c.Cambios.Count == 0) { return Cambio.Nada; }
            PtFormulariosService.Volcar(db, e, libro, c, PtOrigen.Firma);
            var lista = string.Join("; ", c.Cambios.Take(10)) + (c.Cambios.Count > 10 ? $"; y {c.Cambios.Count - 10} m\u00e1s" : "");
            return Cambio.Con($"Matriz importada desde {nombre}: {c.Cambios.Count} cambio(s) ({lista}). {(c.Sobran.Count == 0 ? "" : $"{c.Sobran.Count} fila(s) que el archivo no trae se conservan. ")}Motivo: {m}{(reaprobar ? ". C-ARR requiere re-aprobaci\u00f3n" : "")}");
        }, ct, alGuardar: (e, yo) =>
        {
            if (!reaprobar) { return; }
            Decidir(e, PtCompuerta.ARR, arr!.Orden, yo, PtCompuertaAccion.RequiereReaprobacion, "Importaci\u00f3n de la matriz: " + m);
            AvisarA(e, [e.SocioId], $"{e.Codigo}: hay que volver a aprobar el arranque", $"{yo.Nombre} import\u00f3 la matriz desde Excel: {m}");
        });
    }
}
