using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// La firma solo ve lo que el cliente envia. De un formulario que el cliente tiene en sus manos conoce el avance y la fecha del
/// ultimo cambio; las respuestas, las brechas y los archivos son los de la ultima version enviada.
/// </summary>
public sealed partial class PtFormulariosService
{
    private static bool EnManosDelCliente(PtFormEstado e) => e is PtFormEstado.Pendiente or PtFormEstado.EnDiligenciamiento or PtFormEstado.Devuelto;

    /// <summary>Cambia los borradores por la ultima version que la firma conoce. Solo con insumos cargados sin rastreo: lo que queda no es lo guardado.</summary>
    private async Task OcultarBorradoresAsync(PtInsumos ins, CancellationToken ct)
    {
        var borradores = ins.Formularios.Where(f => f.Fila is not null && EnManosDelCliente(f.Estado)).ToList();
        if (borradores.Count == 0) { return; }
        var ids = borradores.Select(f => f.Fila!.Id).ToList();
        var versiones = (await db.PtFormularioVersiones.AsNoTracking().Where(v => ids.Contains(v.FormularioId)).ToListAsync(ct)).ToLookup(v => v.FormularioId);
        // Tambien las retiradas: el cliente pudo quitar en su borrador una brecha que la firma ya conoce.
        var tenantId = tenant.TenantId;
        var brechas = (await db.PtBrechas.AsNoTracking().IgnoreQueryFilters().Where(b => b.TenantId == tenantId && ids.Contains(b.FormularioId)).ToListAsync(ct)).ToLookup(b => b.FormularioId);
        foreach (var f in borradores)
        {
            f.AvanceBorrador = PtFormReglas.Avance(f.Def, f.Datos(), f.EstadoBrechas, f.Control);
            var v = f.Conocida = versiones[f.Fila!.Id].MaxBy(x => x.Numero);
            f.Fila.DatosJson = v?.DatosJson ?? "{}";
            f.BrechasFila.Clear();
            if (v is null) { continue; }
            foreach (var (campo, motivo) in PtFormReglas.Leer(v.BrechasJson))
            {
                var texto = motivo?.ToString() ?? "";
                var b = brechas[f.Fila.Id].Where(x => x.Campo == campo && x.Motivo == texto && x.Fecha <= v.Fecha).MaxBy(x => x.Fecha);
                if (b is null) { continue; }
                b.IsDeleted = false;
                f.BrechasFila.Add(b);
            }
        }
    }

    /// <summary>Una respuesta escrita despues de la ultima version enviada todavia no la ha mandado el cliente.</summary>
    private static PtObservacionDto ParaLaFirma(PtFormVivo f, PtObservacionDto o, DateTimeOffset? respondidaEn)
        => f.AvanceBorrador is not null && o.Estado == PtObservacionEstado.Respondida && (f.Conocida is null || respondidaEn > f.Conocida.Fecha)
            ? o with { Estado = PtObservacionEstado.Abierta, Respuesta = null, RespondidaPor = null, SinCambio = false } : o;

    /// <summary>Archivos que el cliente ha enviado alguna vez. Los que cargo y cambio antes de enviar no estan.</summary>
    private async Task<IReadOnlySet<Guid>> ArchivosEnviadosAsync(Guid encargoId, CancellationToken ct)
    {
        var datos = await db.PtFormularioVersiones.AsNoTracking().Where(v => v.Formulario!.EncargoId == encargoId).Select(v => new { v.Formulario!.Clave, v.DatosJson }).ToListAsync(ct);
        datos.AddRange(await db.PtFormularios.AsNoTracking().Where(f => f.EncargoId == encargoId && (f.Estado == PtFormEstado.Enviado || f.Estado == PtFormEstado.Aceptado)).Select(f => new { f.Clave, f.DatosJson }).ToListAsync(ct));
        return datos.SelectMany(x => Adjuntos(PtFormCatalogo.De(x.Clave), PtFormReglas.Leer(x.DatosJson)).Select(a => a.Id)).ToHashSet();
    }

    private static IEnumerable<(string Campo, Guid Id)> Adjuntos(PtFormDef def, JsonObject datos)
    {
        foreach (var c in def.Campos.Where(c => c.Tipo == PtCampoTipo.Archivo))
        {
            if (Guid.TryParse(PtFormReglas.Texto(datos, c.Clave), out var id)) { yield return (c.Clave, id); }
        }
    }

    /// <summary>Lo que llego de otro encargo ya lo conocia la firma: ella lo movio.</summary>
    private static bool LoVeLaFirma(PtArchivo a, IReadOnlySet<Guid> enviados) => !a.DelCliente || PtEmisionReglas.EsSuelto(a) || a.MovidoDeArchivoId is not null || enviados.Contains(a.Id);

    /// <summary>
    /// Deja en la bitacora el detalle de lo que llega con el envio. Mientras era borrador solo se anoto que hubo un cambio, porque la
    /// bitacora la lee la firma.
    /// </summary>
    private async Task AnotarEntregaAsync(Sesion s, PtFormularioVersion? previa, CancellationToken ct)
    {
        var antes = previa is null ? [] : Adjuntos(s.F.Def, PtFormReglas.Leer(previa.DatosJson)).Select(a => a.Id).ToHashSet();
        var nuevos = Adjuntos(s.F.Def, s.F.Datos()).Where(a => !antes.Contains(a.Id)).Select(a => a.Id).ToList();
        foreach (var a in await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == s.E.Id && nuevos.Contains(a.Id)).OrderBy(a => a.Numero).ToListAsync(ct))
        {
            Anotar(s, $"{s.K} \u00b7 recibido RI-{a.Numero:00} v{a.VersionArchivo} en \"{Lbl(s.F, a.Campo!)}\": {a.Nombre}, SHA-256 {a.Sha256[..8]}{(a.Alertas is null ? "" : ". Alerta RN-PT-44: " + a.Alertas.Replace("\n", "; "))}");
        }
        if (s.F.Clave == PtForm.MAT && Guid.TryParse(PtFormReglas.Texto(s.F.Datos(), CampoMatriz), out var libro) && nuevos.Contains(libro))
        {
            foreach (var a in PtMatrizReglas.Aparte(s.F.Def, s.F.Datos())) { Anotar(s, $"{s.K} \u00b7 el archivo trae otra cifra en \"{a.Nombre}\": {a.Archivo}. En el formulario queda {a.Formulario}"); }
        }
        foreach (var b in s.F.Brechas.Where(b => previa is null || b.Fecha > previa.Fecha))
        {
            Anotar(s, $"{s.K} \u00b7 brecha propuesta en \"{Lbl(s.F, b.Campo)}\" (la firma decide si la admite): {b.Motivo}");
        }
        foreach (var o in (await ObservacionesAsync(s.F, ct)).Where(o => o.Estado == PtObservacionEstado.Respondida && (previa is null || o.RespondidaEn > previa.Fecha)))
        {
            Anotar(s, $"{s.K} \u00b7 observaci\u00f3n de \"{Lbl(s.F, o.Campo)}\" respondida: {o.Respuesta}");
        }
    }
}
