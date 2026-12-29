using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Medios;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mcp;

/// <summary>
/// Entrada de IMAGENES y VIDEOS por la IA (ADR-0228). El protocolo MCP no transporta archivos y una IA de chat solo
/// "ve" la foto que le pegan (no tiene los bytes), asi que:
/// - solicitar_subida: enlace temporal; la PERSONA sube en la pagina /subir/{token} o un AGENTE con codigo hace
///   PUT/POST a /api/subir/{token} (los bytes nunca pasan por el modelo).
/// - estado_subida: lo que se subio con ese enlace (id + URL publica para usar en plantillas/piezas).
/// - copiar_a_galeria: trae a la galeria de plantillas o a la biblioteca del Estudio un archivo que YA esta en el
///   sistema (adjunto de tarea, foto que llego por WhatsApp, medio del Estudio, imagen de la galeria) o en una URL https.
/// Permisos: el modulo del DESTINO (plantillas-correo/plantillas-whatsapp o marketing) y, para copiar, ver el ORIGEN.
/// </summary>
public sealed partial class TableroMcpToolset
{
    private bool HasMedios => _medios is not null;

    private static readonly HashSet<string> MediosReadOnly = new(StringComparer.Ordinal) { "estado_subida" };

    private static readonly HashSet<string> MediosToolNames = new(StringComparer.Ordinal)
    {
        "solicitar_subida", "estado_subida", "copiar_a_galeria"
    };

    private const string MedDestino = """ "destino":{"type":"string","enum":["galeria_plantillas","biblioteca_estudio"],"description":"galeria_plantillas = imagenes de las plantillas de correo y WhatsApp (URL publica, PNG/JPG/GIF hasta 3 MB); biblioteca_estudio = medios del Estudio de contenido (imagenes hasta 20 MB y videos hasta 500 MB)"} """;

    private static readonly AiToolSpec[] MediosSpecs =
    {
        new("solicitar_subida",
            "Crea un ENLACE TEMPORAL para subir imagenes o videos, porque por MCP no se pueden enviar archivos. Usala cuando " +
            "el usuario quiera usar una imagen que tiene en su equipo o que te pego en el chat (tu solo la ves; no tienes el " +
            "archivo). Devuelve 'enlace' (dalo al usuario: lo abre, toca y elige o toma la foto) y 'api_url' (si TU ejecutas " +
            "codigo con internet, sube tu mismo: curl -X PUT --data-binary @foto.png -H \"X-File-Name: foto.png\" <api_url>). " +
            "Despues llama estado_subida con el 'enlace_id' para obtener el id y la URL de lo subido. Vence en 'minutos' (30 por " +
            "defecto, max 120) y acepta 'max_archivos' (5 por defecto, max 10). Si la imagen ya esta en ECOREX o en una URL " +
            "publica usa copiar_a_galeria en su lugar.",
            Obj(MedDestino + """, "descripcion":{"type":"string","description":"texto alternativo / descripcion que tendran los archivos"},"campana":{"type":"string","description":"solo biblioteca_estudio: id de la campana (estudio_campanas)"},"max_archivos":{"type":"integer","minimum":1,"maximum":10},"minutos":{"type":"integer","minimum":5,"maximum":120} """, "destino")),
        new("estado_subida",
            "Lista lo que se subio con un enlace de solicitar_subida: id, nombre, tipo, ancho x alto y, en la galeria de " +
            "plantillas, la URL publica (usala como imagen_url de una plantilla WhatsApp o en el HTML de un correo). En la " +
            "biblioteca del Estudio usa el id en estudio_guardar_pieza (medios). Si aun no hay archivos, el usuario no ha " +
            "subido: espera a que te diga que termino y vuelve a consultar.",
            Obj(""" "enlace_id":{"type":"string","description":"'enlace_id' que devolvio solicitar_subida"} """, "enlace_id")),
        new("copiar_a_galeria",
            "Guarda en la galeria de plantillas o en la biblioteca del Estudio un archivo que YA existe, sin pasar los bytes por " +
            "ti. 'origen': url (https publica), adjunto_tarea ('tarea' = numero + 'adjunto' = nombre o url de ver_tarea; " +
            "incluye fotos y soportes que llegaron por WhatsApp a la tarea), mensaje_whatsapp ('id' del mensaje), " +
            "medio_estudio ('id' de estudio_biblioteca) o imagen_galeria ('url' de la imagen tal como la lista recursos_plantilla_correo / contexto_plantillas_whatsapp, o su 'id' de estado_subida). Sirve tambien " +
            "de puente entre la galeria y la biblioteca. Se valida el contenido real (formato y tamano del destino).",
            Obj(MedDestino + """, "origen":{"type":"string","enum":["url","adjunto_tarea","mensaje_whatsapp","medio_estudio","imagen_galeria"]},"url":{"type":"string","description":"origen url: https publica; origen imagen_galeria: url de la imagen en la galeria"},"tarea":{"type":"string","description":"origen adjunto_tarea: numero (ej. T00123)"},"adjunto":{"type":"string","description":"origen adjunto_tarea: nombre o url del adjunto (ver_tarea)"},"id":{"type":"string","description":"origen mensaje_whatsapp / medio_estudio / imagen_galeria: id"},"descripcion":{"type":"string"},"campana":{"type":"string","description":"solo biblioteca_estudio: id de la campana"} """, "destino", "origen")),
    };

    private async Task<McpToolResult> ExecuteMediosAsync(string tool, JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (!HasMedios) { return Err("La subida de archivos no esta disponible."); }
        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        return tool switch
        {
            "solicitar_subida" => await SolicitarSubidaAsync(args, actor, perms, ct),
            "estado_subida" => await EstadoSubidaAsync(args, perms, ct),
            "copiar_a_galeria" => await CopiarAGaleriaAsync(args, actor, perms, ct),
            _ => Err($"Herramienta desconocida: {tool}")
        };
    }

    // ---------------- solicitar_subida ----------------

    private async Task<McpToolResult> SolicitarSubidaAsync(JsonElement args, McpActor actor, EffectivePermissions perms, CancellationToken ct)
    {
        if (MediaDestinos.Parse(Str(args, "destino")) is not MediaDestino destino)
        {
            return Err("Indica 'destino': galeria_plantillas o biblioteca_estudio.");
        }
        if (NeedDestino(perms, destino, PermissionAction.Create) is { } denied) { return Err(denied); }
        var campana = destino == MediaDestino.BibliotecaEstudio ? GuidArg(args, "campana") : null;
        var issued = await _medios!.EmitirEnlaceAsync(destino, actor.PlatformUserId, campana, Str(args, "descripcion"),
            Int(args, "max_archivos") ?? 5, Int(args, "minutos") ?? 30, ct);
        if (issued is null) { return Err("No hay empresa activa."); }
        await AuditMediosAsync(actor, "mcp.medios.enlace.crear", issued.TicketId,
            new { destino = MediaDestinos.Key(destino), issued.MaxArchivos, vence = issued.ExpiresAt }, ct);
        return Ok(new
        {
            ok = true,
            enlace_id = issued.TicketId,
            destino = MediaDestinos.Key(destino),
            enlace = issued.Url,
            api_url = issued.ApiUrl,
            vence_utc = issued.ExpiresAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            max_archivos = issued.MaxArchivos,
            formatos = MediaDestinos.Formatos(destino),
            como_usarlo = new
            {
                persona = "Dale el 'enlace' al usuario: lo abre en el celular o el computador, toca y elige el archivo (o toma la foto) y vuelve a decirte que termino.",
                agente_con_codigo = "Si ejecutas codigo con internet, sube tu mismo: curl -X PUT --data-binary @foto.png -H \"X-File-Name: foto.png\" \"<api_url>\" (o POST multipart/form-data con uno o varios archivos). Responde JSON con 'subidos'.",
                despues = "Llama estado_subida con este enlace_id para obtener el id y la URL de lo subido."
            },
            nota = "El enlace es de un solo proposito: no lo publiques. Solo sube a este destino y vence solo."
        });
    }

    // ---------------- estado_subida ----------------

    private async Task<McpToolResult> EstadoSubidaAsync(JsonElement args, EffectivePermissions perms, CancellationToken ct)
    {
        if (GuidArg(args, "enlace_id") is not Guid id) { return Err("Indica 'enlace_id' (lo devolvio solicitar_subida)."); }
        var items = (await _medios!.EstadoAsync(id, ct))
            .Where(i => NeedDestino(perms, i.Destino, PermissionAction.View) is null)
            .ToList();
        return Ok(new
        {
            enlace_id = id,
            total = items.Count,
            archivos = items.Select(MediaOut),
            siguiente = items.Count == 0
                ? "Aun no hay archivos: el usuario no ha subido. Espera a que te diga que termino y vuelve a consultar."
                : "Galeria: usa 'url' como imagen_url (plantilla WhatsApp) o en el HTML del correo. Biblioteca: usa 'id' en estudio_guardar_pieza (medios)."
        });
    }

    // ---------------- copiar_a_galeria ----------------

    private async Task<McpToolResult> CopiarAGaleriaAsync(JsonElement args, McpActor actor, EffectivePermissions perms, CancellationToken ct)
    {
        if (MediaDestinos.Parse(Str(args, "destino")) is not MediaDestino destino)
        {
            return Err("Indica 'destino': galeria_plantillas o biblioteca_estudio.");
        }
        if (NeedDestino(perms, destino, PermissionAction.Create) is { } denied) { return Err(denied); }
        var origen = (Str(args, "origen") ?? string.Empty).Trim().ToLowerInvariant();
        var campana = destino == MediaDestino.BibliotecaEstudio ? GuidArg(args, "campana") : null;
        var descripcion = Str(args, "descripcion");

        MediaIntakeResult res;
        string detalle;
        if (origen == "url")
        {
            var (fetched, err) = await McpMediaFetcher.OpenAsync(Str(args, "url"), ct);
            if (err is not null) { return Err(err); }
            using var resp = fetched!.Response;
            res = await _medios!.GuardarAsync(destino, fetched.Stream, fetched.FileName, fetched.ContentType, descripcion, campana, null, ct);
            detalle = fetched.FileName;
        }
        else
        {
            var (src, err) = await LeerOrigenAsync(origen, args, actor, perms, ct);
            if (src is null) { return Err(err!); }
            using var ms = new MemoryStream(src.Content, writable: false);
            res = await _medios!.GuardarAsync(destino, ms, src.FileName, src.ContentType, descripcion, campana, null, ct);
            detalle = src.FileName;
        }
        if (!res.Ok || res.Item is null) { return Err(res.Error ?? "No se pudo copiar el archivo."); }
        await AuditMediosAsync(actor, "mcp.medios.copiar", res.Item.Id,
            new { origen, destino = MediaDestinos.Key(destino), archivo = detalle }, ct);
        return Ok(new { ok = true, archivo = MediaOut(res.Item) });
    }

    private async Task<(MediaSource? Source, string? Error)> LeerOrigenAsync(string origen, JsonElement args, McpActor actor,
        EffectivePermissions perms, CancellationToken ct)
    {
        switch (origen)
        {
            case "medio_estudio":
            case "imagen_galeria":
                {
                    var from = origen == "medio_estudio" ? MediaDestino.BibliotecaEstudio : MediaDestino.GaleriaPlantillas;
                    if (NeedDestino(perms, from, PermissionAction.View) is { } denied) { return (null, denied); }
                    // La galeria se lista por URL (/i/{archivo}): se acepta la URL en vez del id. Se lee por el gestor
                    // de archivos tenant-scoped, asi que una URL de otra empresa no se encuentra. Las antiguas (/uploads)
                    // se leen del disco sin ese filtro: se busca en la galeria y se lee la guardada, no la recibida.
                    if (origen == "imagen_galeria" && GuidArg(args, "id") is null && (Str(args, "url") ?? Str(args, "id")) is { } galUrl)
                    {
                        var ruta = !galUrl.Contains("uploads/", StringComparison.OrdinalIgnoreCase) ? galUrl
                            : await _db.TemplateAssets.AsNoTracking().Where(a => !a.IsDeleted && galUrl.EndsWith(a.Url)).Select(a => a.Url).FirstOrDefaultAsync(ct);
                        var byUrl = await _medios!.LeerRutaAsync(ruta, ct);
                        return byUrl is null ? (null, "No encontre esa imagen en la galeria de plantillas.") : (byUrl, null);
                    }
                    if (GuidArg(args, "id") is not Guid id)
                    {
                        return (null, origen == "medio_estudio" ? "Indica 'id' del medio (estudio_biblioteca)." : "Indica 'url' (o 'id') de la imagen de la galeria (recursos_plantilla_correo / contexto_plantillas_whatsapp).");
                    }
                    return await _medios!.LeerMedioAsync(from, id, ct);
                }
            case "adjunto_tarea":
                {
                    var (task, error) = await ResolveVisibleTaskAsync(Str(args, "tarea"), actor, ct);
                    if (task is null) { return (null, error); }
                    var detail = await _tasks.GetDetailAsync(task.Id, ct);
                    if (detail is null) { return (null, "Tarea no encontrada."); }
                    var key = (Str(args, "adjunto") ?? string.Empty).Trim();
                    if (key.Length == 0) { return (null, "Indica 'adjunto': nombre o url del adjunto (ver_tarea)."); }
                    var att = detail.Attachments.FirstOrDefault(a => string.Equals(a.Url, key, StringComparison.OrdinalIgnoreCase))
                              ?? detail.Attachments.FirstOrDefault(a => string.Equals(a.FileName, key, StringComparison.OrdinalIgnoreCase));
                    if (att is null)
                    {
                        var nombres = string.Join(", ", detail.Attachments.Select(a => a.FileName).Take(15));
                        return (null, detail.Attachments.Count == 0 ? $"La tarea {task.Number} no tiene adjuntos."
                            : $"No encontre ese adjunto en {task.Number}. Adjuntos: {nombres}.");
                    }
                    var src = await _medios!.LeerRutaAsync(att.Url, ct);
                    return src is null ? (null, "No se pudo leer el adjunto.") : (src with { FileName = att.FileName, ContentType = att.MimeType ?? src.ContentType }, null);
                }
            case "mensaje_whatsapp":
                {
                    if (!perms.Can("conversaciones", PermissionAction.View)) { return (null, "Tu usuario no tiene permiso para ver conversaciones."); }
                    var raw = (Str(args, "id") ?? string.Empty).Trim();
                    if (raw.Length == 0) { return (null, "Indica 'id' del mensaje."); }
                    var q = _db.Messages.AsNoTracking();
                    q = Guid.TryParse(raw, out var mid) ? q.Where(m => m.Id == mid) : q.Where(m => m.ExternalId == raw);
                    var msg = await q.Select(m => new { m.MediaType, m.MediaUrl, m.MediaMimeType, m.MediaFileName }).FirstOrDefaultAsync(ct);
                    if (msg is null) { return (null, "El mensaje no existe."); }
                    if (msg.MediaType is not (MessageMediaType.Image or MessageMediaType.Video or MessageMediaType.Document) || string.IsNullOrWhiteSpace(msg.MediaUrl))
                    {
                        return (null, "Ese mensaje no trae imagen, video ni documento.");
                    }
                    var src = await _medios!.LeerRutaAsync(msg.MediaUrl, ct);
                    if (src is null) { return (null, "No se pudo leer el archivo del mensaje."); }
                    return (src with { FileName = msg.MediaFileName ?? src.FileName, ContentType = msg.MediaMimeType ?? src.ContentType }, null);
                }
            default:
                return (null, "Indica 'origen': url, adjunto_tarea, mensaje_whatsapp, medio_estudio o imagen_galeria.");
        }
    }

    // ---------------- apoyo ----------------

    /// <summary>Galeria: permiso de plantillas de correo O de WhatsApp. Biblioteca: permiso de marketing.</summary>
    private static string? NeedDestino(EffectivePermissions perms, MediaDestino destino, PermissionAction action)
    {
        if (destino == MediaDestino.GaleriaPlantillas)
        {
            return perms.Can(MailTemplatesModuleKey, action) || perms.Can(WaTemplatesModuleKey, action)
                ? null : "Tu usuario no tiene permiso sobre la galeria de plantillas (plantillas-correo / plantillas-whatsapp).";
        }
        return perms.Can(EstudioModuleKey, action) ? null : "Tu usuario no tiene permiso sobre el Estudio de contenido (marketing).";
    }

    private static object MediaOut(MediaItem i) => new
    {
        id = i.Id,
        destino = MediaDestinos.Key(i.Destino),
        nombre = i.Nombre,
        tipo = i.Tipo,
        url = i.Url,
        mime = i.MimeType,
        kb = (i.Bytes + 1023) / 1024,
        ancho = i.Ancho,
        alto = i.Alto,
        descripcion = i.Descripcion
    };

    private async Task AuditMediosAsync(McpActor actor, string action, Guid? entityId, object data, CancellationToken ct)
    {
        if (_audit is null) { return; }
        _audit.Write(actor.PlatformUserId, action, "Medio", entityId, previousValue: null, newValue: data,
            tenantId: actor.TenantId, reason: "mcp-tableros");
        await _db.SaveChangesAsync(ct);
    }
}
