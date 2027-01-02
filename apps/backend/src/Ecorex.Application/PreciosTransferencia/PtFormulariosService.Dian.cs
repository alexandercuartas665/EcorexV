using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Un error que devolvio la DIAN, copiado a mano. <paramref name="Registro"/>: posicion en el XML, desde 1.</summary>
/// <param name="Era">Lo que decia esa casilla en el XML rechazado. Null: no se pudo ubicar.</param>
/// <param name="Atendido">Nota de la firma cuando no se corrige cambiando la casilla.</param>
public sealed record PtErrorDian(int? Registro, int? Casilla, string Texto, string? Era = null, string? Atendido = null);

public sealed record PtRespuestaDianDto(int Orden, int VersionPublicada, string Xml, bool Aceptada, IReadOnlyList<PtErrorDian> Errores, string Por, DateTimeOffset Fecha, string Url);

/// <param name="NoPuede">Por que quien mira no carga una respuesta; null si puede.</param>
public sealed record PtDianDto(IReadOnlyList<PtRespuestaDianDto> Respuestas, int? VersionPublicada, DateTimeOffset? PublicadaEn, bool Carga, string? NoPuede);

public partial interface IPtFormulariosService
{
    /// <summary>Respuestas de la DIAN al XML 1125. Null si el encargo no lleva ese XML o quien pide no lo ve.</summary>
    Task<PtDianDto?> DianAsync(Guid encargoId, CancellationToken ct = default);
    /// <summary>La carga el cliente, que es quien envia el XML.</summary>
    Task<PtResult> CargarRespuestaDianAsync(Guid encargoId, bool? aceptada, IReadOnlyList<PtErrorDian> errores, string nombre, Stream contenido, CancellationToken ct = default);
    /// <summary>Archivo suelto para la firma, fuera de los formularios.</summary>
    Task<PtResult> CargarParaFirmaAsync(Guid encargoId, string nombre, Stream contenido, CancellationToken ct = default);
}

/// <summary>Respuestas de la DIAN al XML 1125 y archivos sueltos del cliente para la firma.</summary>
public sealed partial class PtFormulariosService
{
    private const int MaxErroresDian = 50;
    private static readonly string[] TiposRespuesta = ["pdf", "jpg", "png", "txt", "xml"];
    private sealed record Suelto(StoredFileDto Archivo, long Bytes, string Sha256);

    /// <summary>Guarda un archivo que no responde un campo. Devuelve el error, sin dejar nada en el almacenamiento.</summary>
    private async Task<(Suelto? S, string? Error)> GuardarSueltoAsync(Guid encargoId, string nombre, Stream contenido, IReadOnlyList<string> tipos, CancellationToken ct)
    {
        if (PtTiposArchivo.Rechazo(nombre, tipos) is string rechazo) { return (null, rechazo); }
        db.SoltarRastreo();
        StoredFileDto guardado;
        await using var medido = new PtFlujoMedido(contenido, opciones.MaxBytes);
        try { guardado = await archivos.SaveStreamAsync(new FileStorageStreamSaveRequest(Modulo, encargoId.ToString("N"), RefUnica(), nombre, TipoDe(nombre), medido), ct); }
        catch (PtArchivoGrandeException) { return (null, $"El archivo supera el tope de {opciones.MaxMb} MB"); }
        var error = medido.Bytes == 0 ? "El archivo est\u00e1 vac\u00edo"
            : nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) && !medido.Inicio.SequenceEqual("%PDF"u8) ? "El archivo no es un PDF, aunque el nombre lo diga"
            : PtTiposArchivo.EsPrograma(medido.Inicio) ? "El contenido es el de un programa o un script: no se recibe"
            : await ProgramaEnZipAsync(guardado.Id, nombre, ct) is string dentro ? $"El .zip trae un ejecutable o un script (\"{dentro}\"): qu\u00edtelo y vuelva a cargarlo" : null;
        if (error is not null) { await archivos.DeleteAsync(guardado.Id, CancellationToken.None); return (null, error); }
        return (new Suelto(guardado, medido.Bytes, medido.Huella()), null);
    }

    private static string? NombreDe(string? nombre) => Path.GetFileName((nombre ?? string.Empty).Replace('\\', '/')).Trim() is { Length: > 0 and <= 200 } n ? n : null;

    private async Task<PtArchivo> ArchivoSueltoAsync(PtEncargo e, Quien q, string campo, bool versiones, string nombre, Suelto s, CancellationToken ct)
    {
        var previos = await db.PtArchivos.AsNoTracking().Where(x => x.EncargoId == e.Id).Select(x => new { x.Numero, x.VersionArchivo, x.Formulario, x.Campo }).ToListAsync(ct);
        var mismo = versiones ? previos.Where(x => x.Formulario == null && x.Campo == campo).MaxBy(x => x.VersionArchivo) : null;
        var a = new PtArchivo
        {
            TenantId = e.TenantId,
            EncargoId = e.Id,
            Numero = mismo?.Numero ?? previos.Select(x => x.Numero).DefaultIfEmpty().Max() + 1,
            VersionArchivo = (mismo?.VersionArchivo ?? 0) + 1,
            Campo = campo,
            Nombre = nombre,
            Bytes = s.Bytes,
            Sha256 = s.Sha256,
            StoredFileId = s.Archivo.Id,
            PorNombre = q.Yo.Nombre,
            PorUserId = q.Yo.UserId,
            Fecha = reloj.Ahora(),
        };
        db.PtArchivos.Add(a);
        return a;
    }

    /// <summary>Guarda; si no se puede, retira el archivo.</summary>
    private async Task<PtResult> CerrarSueltoAsync(Suelto s, string ok, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return PtResult.Bien(ok); }
        catch (DbUpdateException) { db.SoltarRastreo(); await archivos.DeleteAsync(s.Archivo.Id, CancellationToken.None); return PtResult.Mal(Recargar); }
        catch { await archivos.DeleteAsync(s.Archivo.Id, CancellationToken.None); throw; }
    }

    // ============================================== Respuestas de la DIAN ==============================================

    internal static IReadOnlyList<PtErrorDian> Errores(PtRespuestaDian r) => JsonSerializer.Deserialize<List<PtErrorDian>>(r.ErroresJson) ?? [];

    internal static PtRespuestaDianDto RespuestaDto(PtRespuestaDian r) => new(r.Orden, r.VersionPublicada, r.NombreXml, r.Aceptada, Errores(r).Select(x => x with { Atendido = null }).ToList(), r.Por, r.Fecha, $"/pt-portal/archivo/{r.ArchivoId}");

    public async Task<PtDianDto?> DianAsync(Guid encargoId, CancellationToken ct = default)
    {
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || !VeEntregables(q, encargoId)) { return null; }
        var (pub, paquete, no) = await ParaDianAsync(e, q, ct);
        var rs = (await db.PtRespuestasDian.AsNoTracking().Where(r => r.EncargoId == encargoId).OrderByDescending(r => r.Orden).ToListAsync(ct)).Select(RespuestaDto).ToList();
        return paquete is null && rs.Count == 0 ? null : new PtDianDto(rs, pub?.Numero, pub?.PublicadaEn, no is null, no);
    }

    /// <summary>La version publicada y el paquete que llevaba; y por que no se puede cargar una respuesta.</summary>
    private async Task<(PtPublicacion? Pub, PtPaquete1125? Paquete, string? No)> ParaDianAsync(PtEncargo e, Quien q, CancellationToken ct)
    {
        var pub = await db.PtPublicaciones.AsNoTracking().Where(p => p.EncargoId == e.Id).OrderByDescending(p => p.Numero).FirstOrDefaultAsync(ct);
        var xml = pub is null ? null : await db.PtEntregables.AsNoTracking().Where(x => x.PublicacionId == pub.Id && x.Tipo == PtEntregableTipo.Paquete1125).Select(x => x.Nombre).FirstOrDefaultAsync(ct);
        if (xml is null) { return (pub, null, "A\u00fan no hay un XML publicado para enviar"); }
        var paquete = await db.PtPaquetes1125.AsNoTracking().Where(p => p.EncargoId == e.Id && p.NombreXml == xml).OrderByDescending(p => p.Numero).FirstOrDefaultAsync(ct);
        if (!Carga(q, e.Id)) { return (pub, paquete, q.EsCliente ? "La respuesta de la DIAN la cargan el administrador o un colaborador de su empresa" : "La respuesta de la DIAN la carga el cliente, que es quien env\u00eda el XML"); }
        if (await PtEncargosService.CongeladoAsync(db, e.Id, ct) is not null) { return (pub, paquete, "Hay un requerimiento de la DIAN sobre este a\u00f1o: el expediente est\u00e1 congelado hasta responderlo"); }
        if (e.Estado != PtEncargoEstado.Entregado)
        {
            return (pub, paquete, PtEncargoTextos.SoloLectura(e.Estado) ? $"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLowerInvariant()}" : "La firma est\u00e1 preparando una versi\u00f3n nueva: espere a que la publique");
        }
        var di = await db.PtEncargoObligaciones.AsNoTracking().FirstOrDefaultAsync(o => o.EncargoId == e.Id && o.Obligacion == PtObligacion.DI, ct);
        if (di is null || PtEncargoTextos.Lista(di.Estado)) { return (pub, paquete, "La declaraci\u00f3n informativa ya est\u00e1 presentada"); }
        var ultima = await db.PtRespuestasDian.AsNoTracking().Where(r => r.EncargoId == e.Id).OrderByDescending(r => r.Orden).FirstOrDefaultAsync(ct);
        return ultima is { Aceptada: false } && ultima.VersionPublicada == pub!.Numero
            ? (pub, paquete, $"El XML de la versi\u00f3n {pub.Numero} ya fue rechazado: no lo reenv\u00ede. Espere la versi\u00f3n corregida que publicar\u00e1 la firma") : (pub, paquete, null);
    }

    public async Task<PtResult> CargarRespuestaDianAsync(Guid encargoId, bool? aceptada, IReadOnlyList<PtErrorDian> errores, string nombre, Stream contenido, CancellationToken ct = default)
    {
        async Task<(PtEncargo? E, Quien? Q, PtPublicacion? Pub, PtPaquete1125? P, string? Error)> Puede()
        {
            db.SoltarRastreo();
            var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
            if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || !VeEntregables(q, encargoId)) { return (null, null, null, null, "Encargo no encontrado."); }
            var (pub, p, no) = await ParaDianAsync(e, q, ct);
            return (e, q, pub, p, no);
        }

        if ((await Puede()).Error is string antes) { return PtResult.Mal(antes); }
        if (aceptada is not bool ok) { return PtResult.Mal("Diga si la DIAN acept\u00f3 o rechaz\u00f3 el XML"); }
        if (NombreDe(nombre) is not string limpio) { return PtResult.Mal("Adjunte el archivo de respuesta de la DIAN"); }
        var lista = ok ? [] : errores.Select(x => x with { Texto = Clip(x.Texto, 300) ?? "", Era = null, Atendido = null }).Where(x => x.Texto.Length > 0 || x.Registro is not null || x.Casilla is not null).ToList();
        if (!ok && lista.Count == 0) { return PtResult.Mal("Copie al menos un error del archivo: la firma corrige con esa lista"); }
        if (lista.Count > MaxErroresDian) { return PtResult.Mal($"Copie hasta {MaxErroresDian} errores; los dem\u00e1s los lee la firma en el archivo"); }
        if (lista.Any(x => x.Texto.Length == 0)) { return PtResult.Mal("Escriba el texto de cada error, tal como lo dice la DIAN"); }

        var (s, rechazo) = await GuardarSueltoAsync(encargoId, limpio, contenido, TiposRespuesta, ct);
        if (s is null) { return PtResult.Mal(rechazo!); }
        async Task<PtResult> Desechar(string m) { await archivos.DeleteAsync(s.Archivo.Id, CancellationToken.None); return PtResult.Mal(m); }
        var (e, q, pub, p, error) = await Puede(); // pudo cambiar mientras subia
        if (error is not null) { return await Desechar(error); }

        var registros = Pt1125.Leer(p!.TablaJson);
        for (var i = 0; i < lista.Count; i++)
        {
            var x = lista[i];
            if (x.Registro is int r && (r < 1 || r > registros.Count)) { return await Desechar($"Error {i + 1}: el XML tiene {registros.Count} registro(s) y usted escribi\u00f3 el {r}"); }
            if (x.Registro is int n && x.Casilla is int c) { lista[i] = x with { Era = Pt1125.Valor(registros[n - 1], c) }; }
        }
        var archivo = await ArchivoSueltoAsync(e!, q!, PtEmisionReglas.CampoRespuesta, true, limpio, s, ct);
        var orden = (await db.PtRespuestasDian.Where(x => x.EncargoId == encargoId).MaxAsync(x => (int?)x.Orden, ct) ?? 0) + 1;
        db.PtRespuestasDian.Add(new PtRespuestaDian
        {
            TenantId = e!.TenantId,
            EncargoId = encargoId,
            Orden = orden,
            VersionPublicada = pub!.Numero,
            PaqueteId = p.Id,
            NombreXml = p.NombreXml,
            Aceptada = ok,
            ErroresJson = JsonSerializer.Serialize(lista),
            ArchivoId = archivo.Id,
            Por = q!.Yo.Nombre,
            Fecha = archivo.Fecha,
        });
        e.XmlRechazadoEn = ok ? null : archivo.Fecha;
        PtRecalculo.Anotar(db, e, q.Yo, archivo.Fecha, $"Respuesta de la DIAN al XML 1125, intento {orden}, versi\u00f3n {pub.Numero}: {(ok ? "aceptado. La declaraci\u00f3n sigue pendiente hasta cargar el acuse del Formulario 120"
            : $"RECHAZADO con {lista.Count} error(es). La declaraci\u00f3n no cambia de estado")}. La carg\u00f3 {q.Yo.Nombre}");
        foreach (var u in new[] { e.GerenteId, e.DocumentadorId }.OfType<Guid>().Distinct())
        {
            db.Notifications.Add(PtTareas.Aviso(e, u, $"{e.Codigo}: la DIAN {(ok ? "acept\u00f3" : "rechaz\u00f3")} el XML 1125", ok ? "El cliente carg\u00f3 la respuesta. Falta el acuse del Formulario 120."
                : $"{lista.Count} error(es) por corregir. Abra una versi\u00f3n nueva en Emisi\u00f3n y entregables y corrija la matriz."));
        }
        return await CerrarSueltoAsync(s, ok ? "Respuesta cargada. Falta presentar el Formulario 120 y cargar su acuse"
            : "La firma ya recibi\u00f3 este aviso. No vuelva a enviar este XML: cuando la firma publique la versi\u00f3n corregida, env\u00ede el XML nuevo y cargue aqu\u00ed su respuesta", ct);
    }

    // ============================================== Archivos para la firma ==============================================

    public async Task<PtResult> CargarParaFirmaAsync(Guid encargoId, string nombre, Stream contenido, CancellationToken ct = default)
    {
        async Task<(PtEncargo? E, Quien? Q, string? Error)> Puede()
        {
            db.SoltarRastreo();
            var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
            if (e is null || e.Estado == PtEncargoEstado.Borrador || await QuienAsync(e.ClienteId, ct) is not { } q || (q.EsCliente && !q.Entra(encargoId))) { return (null, null, "Encargo no encontrado."); }
            return (e, q, !Carga(q, encargoId) ? q.EsCliente ? "Los archivos para la firma los cargan el administrador o un colaborador de la empresa" : "Estos archivos los carga el cliente desde su portal"
                : PtEncargoTextos.SoloLectura(e.Estado) ? $"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLowerInvariant()}: no recibe archivos" : null);
        }

        var (e0, _, antes) = await Puede();
        if (antes is not null) { return PtResult.Mal(antes); }
        if (NombreDe(nombre) is not string limpio) { return PtResult.Mal("El nombre del archivo debe tener entre 1 y 200 caracteres"); }
        var ag = e0!.AnioGravable;
        var tipos = PtTiposArchivo.Lista(await db.PtParametrosAnio.AsNoTracking().Where(p => p.AnioGravable == ag).Select(p => p.TiposArchivo).FirstOrDefaultAsync(ct));
        var (s, rechazo) = await GuardarSueltoAsync(encargoId, limpio, contenido, tipos, ct);
        if (s is null) { return PtResult.Mal(rechazo!); }
        async Task<PtResult> Desechar(string m) { await archivos.DeleteAsync(s.Archivo.Id, CancellationToken.None); return PtResult.Mal(m); }
        var alertas = await RevisarExcelAsync(encargoId, s.Archivo.Id, limpio, s.Bytes, ct);
        var (e, q, error) = await Puede();
        if (error is not null) { return await Desechar(error); }
        if (await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == encargoId && a.Sha256 == s.Sha256 && a.MovidoAArchivoId == null).OrderBy(a => a.Numero).FirstOrDefaultAsync(ct) is { } igual)
        {
            // Un colaborador no se entera por aqui de lo que cargo otra persona en un formulario que el no ve.
            var loVe = PtEmisionReglas.EsSuelto(igual) || (igual.DelCliente && igual.Formulario is PtForm k && q!.Abre(encargoId, k));
            return await Desechar(loVe ? $"Ese archivo ya est\u00e1 en el expediente: RI-{igual.Numero:00} {igual.Nombre}" : "Ese mismo archivo ya est\u00e1 en el expediente del encargo");
        }
        var a = await ArchivoSueltoAsync(e!, q!, PtEmisionReglas.CampoSuelto, false, limpio, s, ct);
        (a.DelCliente, a.Alertas, a.AvisoCliente) = (true, Clip(string.Join('\n', alertas), 2000), PtAnexoExcel.ParaCliente(alertas));
        PtRecalculo.Anotar(db, e!, q!.Yo, a.Fecha, $"Archivo para la firma cargado por {q.Yo.Nombre}: RI-{a.Numero:00} {a.Nombre}, SHA-256 {a.Sha256[..8]}");
        foreach (var u in new[] { e!.GerenteId, e.DocumentadorId }.OfType<Guid>().Distinct()) { db.Notifications.Add(PtTareas.Aviso(e, u, $"{e.Codigo}: archivo nuevo del cliente", $"{q.Yo.Nombre} carg\u00f3 {a.Nombre} (RI-{a.Numero:00}).")); }
        return await CerrarSueltoAsync(s, $"Archivo recibido: RI-{a.Numero:00} {a.Nombre}{(a.AvisoCliente is string av ? ". " + av : "")}", ct);
    }
}
