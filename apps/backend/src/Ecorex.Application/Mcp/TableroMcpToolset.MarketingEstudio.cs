using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Marketing;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Mcp;

/// <summary>
/// ESTUDIO DE CONTENIDO (marketing, ADR-0217) en el servidor MCP personal de tableros (ADR-0159). Capa DELGADA
/// sobre <see cref="IMarketingService"/>: biblioteca de medios, piezas con estado (Idea -> En desarrollo -> Listo
/// -> Programado -> Publicado -> Archivado), campanas y la cola de publicacion (estados de WhatsApp, Facebook, Instagram y
/// TikTok; ver TableroMcpToolset.MarketingRedes.cs). No reimplementa reglas: el servicio valida transiciones,
/// concurrencia y contenido por canal.
///
/// SEGURIDAD: <c>estudio_programar</c> publica HACIA AFUERA: exige confirmar=true. Subir medios es SOLO por URL https publica, con descarga blindada anti-SSRF
/// (<see cref="McpMediaFetcher"/>); nunca binarios ni rutas locales. Escrituras auditadas (mcp.estudio.*).
///
/// PERMISO: modulo "marketing" (View/Create/Edit/Delete). Aislamiento por el filtro global del servicio (tenant
/// del token, ADR-0159): nunca cruza empresas.
/// </summary>
public sealed partial class TableroMcpToolset
{
    private const string EstudioModuleKey = "marketing";

    private bool HasEstudio => _marketing is not null;

    private static readonly HashSet<string> EstudioReadOnly = new(StringComparer.Ordinal)
    {
        "estudio_tablero", "estudio_pieza", "estudio_biblioteca", "estudio_campanas",
        "estudio_publicaciones", "estudio_opciones", "estudio_conexiones", "estudio_simular", "estudio_resultados",
        "estudio_vistas"
    };

    private static readonly HashSet<string> EstudioDestructive = new(StringComparer.Ordinal)
    {
        "estudio_eliminar_campana", "estudio_eliminar_medio", "estudio_eliminar_pieza"
    };

    private static readonly HashSet<string> EstudioToolNames = new(StringComparer.Ordinal)
    {
        "estudio_tablero", "estudio_pieza", "estudio_biblioteca", "estudio_campanas",
        "estudio_publicaciones", "estudio_opciones", "estudio_conexiones", "estudio_simular", "estudio_resultados",
        "estudio_vistas", "estudio_aprobar_revision",
        "estudio_guardar_campana", "estudio_eliminar_campana",
        "estudio_subir_medio", "estudio_actualizar_medio", "estudio_eliminar_medio",
        "estudio_guardar_pieza", "estudio_mover_pieza", "estudio_marcar_publicada", "estudio_eliminar_pieza",
        "estudio_programar", "estudio_cancelar_publicacion", "estudio_reintentar_publicacion"
    };

    private const string EstPieza = """ "pieza":{"type":"string","description":"id de la pieza (estudio_tablero / estudio_pieza)"} """;
    private const string EstVersion = """ "version":{"type":"integer","description":"version actual de la pieza (de estudio_pieza/estudio_tablero); si la omites se usa la vigente"} """;
    private const string EstCampana = """ "campana":{"type":"string","description":"id de la campana (estudio_campanas); vacio = sin campana"} """;
    private const string EstVacio = """{"type":"object","properties":{},"additionalProperties":false}""";

    private static readonly AiToolSpec[] EstudioSpecs =
    {
        // ---------------- Lectura ----------------
        new("estudio_tablero",
            "Tablero del Estudio de contenido: piezas por estado (Idea, En desarrollo, Listo, Programado, Publicado). " +
            "Devuelve id, titulo, estado, version, campana, responsable, medios y proxima publicacion. Usala primero.",
            Obj(EstCampana + "," + """ "buscar":{"type":"string","description":"filtra por titulo, texto o hashtags"},"incluir_archivadas":{"type":"boolean"} """)),
        new("estudio_pieza",
            "Detalle de una pieza: texto, hashtags, enlace, color de fondo, medios en orden, cola de publicaciones y " +
            "bitacora. Trae 'version' (necesaria para editar o mover sin chocar con otro cambio).",
            Obj(EstPieza, "pieza")),
        new("estudio_biblioteca",
            "Medios de la biblioteca: imagenes y videos con id, tipo, archivo, dimensiones, descripcion, etiquetas, " +
            "campana y cuantas piezas los usan. 'tipo' = imagen o video; 'campana' filtra por campana.",
            Obj(""" "buscar":{"type":"string"},"tipo":{"type":"string","enum":["imagen","video"]}, """ + EstCampana)),
        new("estudio_campanas",
            "Lista las campanas (id, nombre, objetivo, color, fechas, numero de piezas).",
            EstVacio),
        new("estudio_publicaciones",
            "Cola de publicaciones de todas las redes (programadas, publicando, publicadas, fallidas, canceladas, por revisar) con " +
            "pieza, canal, cuenta, formato, fecha programada (UTC), error, enlace y cifras. 'desde'/'hasta' (yyyy-MM-dd, zona del " +
            "tenant) acotan por fecha programada. Para analizar resultados usa estudio_resultados.",
            Obj(""" "desde":{"type":"string","description":"yyyy-MM-dd"},"hasta":{"type":"string","description":"yyyy-MM-dd"} """)),
        new("estudio_opciones",
            "Lo necesario para preparar y programar: canales y si estan listos (con sus cuentas), lineas de WhatsApp, usuarios " +
            "(responsables), zona horaria, estados de pieza y limites de medios por red.",
            EstVacio),
        new("estudio_conexiones",
            "Cuentas conectadas para publicar (paginas de Facebook con su Instagram, TikTok y lineas de WhatsApp): id, si esta " +
            "PAUSADA y por que, ritmo (tope diario, separacion, horario). 'diagnostico'=true revisa en vivo permisos y token de cada " +
            "una y las privacidades que permite TikTok (mas lento).",
            Obj(""" "diagnostico":{"type":"boolean"} """)),
        new("estudio_simular",
            "Ensayo SIN publicar en facebook, instagram o tiktok: valida medios, texto, cuenta y formato y muestra las llamadas que " +
            "se harian. Usala antes de estudio_programar. No sirve para estados de WhatsApp.",
            Obj(EstPieza + "," + EstCanal + "," + EstCuenta + "," + EstFormato + "," + """ "texto_canal":{"type":"string","description":"texto propio para este canal"}, """ + EstTikTok, "pieza", "canal")),
        new("estudio_resultados",
            "RESULTADOS de lo publicado: totales por red y, por publicacion, vistas, alcance, me gusta, comentarios (cantidad), " +
            "compartidos, guardados y enlace, de mayor a menor vistas. Ultimos 30 dias si no das fechas. 'actualizar'=true pide " +
            "cifras frescas a Meta ahora. Filtra por canal, pieza o campana.",
            Obj(""" "desde":{"type":"string","description":"yyyy-MM-dd"},"hasta":{"type":"string","description":"yyyy-MM-dd"},"canal":{"type":"string","enum":["whatsapp_estado","facebook","instagram","tiktok"]},"pieza":{"type":"string","description":"id de la pieza"}, """ + EstCampana + "," + """ "actualizar":{"type":"boolean"} """)),
        new("estudio_vistas",
            "Quien vio un ESTADO DE WHATSAPP (nombre, telefono y hora). Facebook, Instagram y TikTok no lo revelan.",
            Obj(""" "publicacion":{"type":"string","description":"id de la publicacion"} """, "publicacion")),

        // ---------------- Campanas ----------------
        new("estudio_guardar_campana",
            "Crea (sin 'campana') o edita (con 'campana') una campana. 'nombre' es obligatorio al crear. 'color' en " +
            "hex (#RRGGBB). Las fechas en yyyy-MM-dd.",
            Obj(""" "campana":{"type":"string","description":"id para EDITAR; vacio para crear"},"nombre":{"type":"string"},"objetivo":{"type":"string"},"color":{"type":"string","description":"#RRGGBB"},"fecha_inicio":{"type":"string","description":"yyyy-MM-dd"},"fecha_fin":{"type":"string","description":"yyyy-MM-dd"} """)),
        new("estudio_eliminar_campana",
            "Elimina una campana (borrado logico). Sus piezas y medios quedan SIN campana (no se borran).",
            Obj(""" "campana":{"type":"string","description":"id de la campana"} """, "campana")),

        // ---------------- Biblioteca ----------------
        new("estudio_subir_medio",
            "Sube un medio a la biblioteca DESCARGANDO una URL https publica (imagen JPG/PNG/GIF/WEBP hasta 20 MB, o " +
            "video MP4/M4V/MOV/WEBM hasta 500 MB). El server valida el contenido real; nada de binarios ni rutas locales. " +
            "'campana' (opcional) lo asocia a una campana. Devuelve el medio con su id para usarlo en una pieza. Si el " +
            "archivo NO esta en una URL publica usa solicitar_subida (lo sube el usuario) o copiar_a_galeria (ya esta en ECOREX).",
            Obj(""" "url":{"type":"string","description":"URL https publica del archivo"}, """ + EstCampana, "url")),
        new("estudio_actualizar_medio",
            "Actualiza descripcion, etiquetas o campana de un medio. Lo que no envies se conserva.",
            Obj(""" "medio":{"type":"string","description":"id del medio (estudio_biblioteca)"},"descripcion":{"type":"string"},"etiquetas":{"type":"string","description":"separadas por coma"}, """ + EstCampana, "medio")),
        new("estudio_eliminar_medio",
            "Elimina un medio (borrado logico). No se puede si esta en una pieza PROGRAMADA (cancela su publicacion o " +
            "quita el medio primero); las piezas publicadas conservan su historia.",
            Obj(""" "medio":{"type":"string","description":"id del medio"} """, "medio")),

        // ---------------- Piezas ----------------
        new("estudio_guardar_pieza",
            "Crea (sin 'pieza') o edita (con 'pieza') una pieza. Al editar, lo que no envies se conserva; 'medios' " +
            "REEMPLAZA la lista (ids de la biblioteca, en orden, max 10). 'estado_inicial' (idea/en_desarrollo/listo) " +
            "solo al crear. 'color_fondo' (#RRGGBB) es para estados de solo texto. Envia 'version' al editar.",
            Obj(EstPieza + "," + EstVersion + "," + """ "titulo":{"type":"string"},"texto":{"type":"string"},"hashtags":{"type":"string","description":"'marca, oferta' -> #marca #oferta"},"enlace":{"type":"string"}, """ + EstCampana + "," + """ "responsable":{"type":"string","description":"id de usuario (estudio_opciones)"},"fecha_objetivo":{"type":"string","description":"yyyy-MM-dd"},"color_fondo":{"type":"string","description":"#RRGGBB"},"medios":{"type":"array","items":{"type":"string"},"description":"ids de medios en orden (max 10)"},"estado_inicial":{"type":"string","enum":["idea","en_desarrollo","listo"]} """)),
        new("estudio_mover_pieza",
            "Mueve una pieza entre etapas MANUALES: idea, en_desarrollo, listo o archivado. Programado y Publicado los " +
            "pone el sistema (usa estudio_programar o estudio_marcar_publicada). Envia 'version' (si la omites se usa la vigente).",
            Obj(EstPieza + "," + """ "destino":{"type":"string","enum":["idea","en_desarrollo","listo","archivado"]}, """ + EstVersion, "pieza", "destino")),
        new("estudio_marcar_publicada",
            "Marca como Publicada una pieza en Listo o Programado (para lo que ya publicaste a mano en otra red). Si " +
            "estaba Programada, cancela sus publicaciones pendientes.",
            Obj(EstPieza + "," + """ "nota":{"type":"string"} """, "pieza")),
        new("estudio_eliminar_pieza",
            "Elimina una pieza (borrado logico) y cancela sus publicaciones pendientes. No se puede mientras se esta publicando.",
            Obj(EstPieza, "pieza")),

        // ---------------- Publicacion ----------------
        new("estudio_programar",
            "Publica o programa una pieza en Listo (o ya publicada, para otra red) en UN canal: whatsapp_estado, facebook, instagram " +
            "o tiktok. Repite la llamada por cada red. PUBLICA HACIA AFUERA: exige confirmar=true despues de que el usuario apruebe " +
            "texto, medios, red, cuenta y hora; sin confirmar responde lo que haria. 'cuando' (yyyy-MM-dd HH:mm, zona del tenant); " +
            "vacio = ya (el ritmo de la cuenta puede correrla). whatsapp_estado pide 'linea'; las demas 'cuenta' (si hay varias); " +
            "tiktok pide 'tiktok'. Ensaya antes con estudio_simular.",
            Obj(EstPieza + "," + EstCanal + "," + EstCuenta + "," + EstFormato + "," + """ "linea":{"type":"string","description":"solo whatsapp_estado: id de la linea Evolution (estudio_conexiones)"},"cuando":{"type":"string","description":"yyyy-MM-dd HH:mm en la zona del tenant; vacio = ahora"},"texto_canal":{"type":"string","description":"texto propio para este canal (si no, usa el de la pieza); los hashtags y el enlace de la pieza se agregan al final"}, """ + EstTikTok + "," + """ "confirmar":{"type":"boolean","description":"true SOLO despues de que el usuario aprobo publicar"} """, "pieza", "canal")),
        new("estudio_aprobar_revision",
            "Aprueba una publicacion en 'Requiere revision' (el texto promete resultados de salud) y la devuelve a la cola. Exige " +
            "confirmar=true: la decision es del usuario, no tuya.",
            Obj(""" "publicacion":{"type":"string","description":"id de la publicacion"},"confirmar":{"type":"boolean"} """, "publicacion")),
        new("estudio_cancelar_publicacion",
            "Cancela una publicacion Programada o Fallida (no una que ya se esta publicando o que ya salio).",
            Obj(""" "publicacion":{"type":"string","description":"id de la publicacion (estudio_publicaciones / estudio_pieza)"} """, "publicacion")),
        new("estudio_reintentar_publicacion",
            "Reintenta una publicacion Fallida; continua desde la parte que ya habia publicado sin repetir.",
            Obj(""" "publicacion":{"type":"string","description":"id de la publicacion fallida"} """, "publicacion")),
    };

    private async Task<McpToolResult> ExecuteEstudioAsync(string tool, JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (!HasEstudio) { return Err("El Estudio de contenido no esta disponible."); }

        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        var denied = tool switch
        {
            _ when EstudioReadOnly.Contains(tool) => NeedEstudio(perms, PermissionAction.View, "consultar el Estudio de contenido"),
            _ when EstudioDestructive.Contains(tool) => NeedEstudio(perms, PermissionAction.Delete, "eliminar campanas, medios o piezas"),
            "estudio_subir_medio" => NeedEstudio(perms, PermissionAction.Create, "subir medios al Estudio de contenido"),
            "estudio_guardar_campana" => NeedEstudio(perms, GuidArg(args, "campana") is null ? PermissionAction.Create : PermissionAction.Edit, "crear o editar campanas"),
            "estudio_guardar_pieza" => NeedEstudio(perms, GuidArg(args, "pieza") is null ? PermissionAction.Create : PermissionAction.Edit, "crear o editar piezas"),
            _ => NeedEstudio(perms, PermissionAction.Edit, "editar en el Estudio de contenido")
        };
        if (denied is not null) { return Err(denied); }

        return tool switch
        {
            "estudio_tablero" => await EstTableroAsync(args, ct),
            "estudio_pieza" => await EstPiezaAsync(args, ct),
            "estudio_biblioteca" => await EstBibliotecaAsync(args, ct),
            "estudio_campanas" => await EstCampanasAsync(ct),
            "estudio_publicaciones" => await EstPublicacionesAsync(args, ct),
            "estudio_opciones" => await EstOpcionesAsync(ct),
            "estudio_conexiones" => await EstConexionesAsync(args, ct),
            "estudio_simular" => await EstSimularAsync(args, ct),
            "estudio_resultados" => await EstResultadosAsync(args, ct),
            "estudio_vistas" => await EstVistasAsync(args, ct),
            "estudio_aprobar_revision" => await EstAprobarRevisionAsync(args, actor, ct),
            "estudio_guardar_campana" => await EstGuardarCampanaAsync(args, actor, ct),
            "estudio_eliminar_campana" => await EstEliminarCampanaAsync(args, actor, ct),
            "estudio_subir_medio" => await EstSubirMedioAsync(args, actor, ct),
            "estudio_actualizar_medio" => await EstActualizarMedioAsync(args, actor, ct),
            "estudio_eliminar_medio" => await EstEliminarMedioAsync(args, actor, ct),
            "estudio_guardar_pieza" => await EstGuardarPiezaAsync(args, actor, ct),
            "estudio_mover_pieza" => await EstMoverPiezaAsync(args, actor, ct),
            "estudio_marcar_publicada" => await EstMarcarPublicadaAsync(args, actor, ct),
            "estudio_eliminar_pieza" => await EstEliminarPiezaAsync(args, actor, ct),
            "estudio_programar" => await EstProgramarAsync(args, actor, ct),
            "estudio_cancelar_publicacion" => await EstCancelarPublicacionAsync(args, actor, ct),
            "estudio_reintentar_publicacion" => await EstReintentarPublicacionAsync(args, actor, ct),
            _ => Err($"Herramienta desconocida: {tool}")
        };
    }

    private static string? NeedEstudio(EffectivePermissions perms, PermissionAction action, string what)
        => perms.Can(EstudioModuleKey, action) ? null : $"Tu usuario no tiene permiso para {what}.";

    // ===================== Lectura =====================

    private async Task<McpToolResult> EstTableroAsync(JsonElement args, CancellationToken ct)
    {
        var cards = await _marketing!.TableroAsync(GuidArg(args, "campana"), Str(args, "buscar"), Bool(args, "incluir_archivadas") == true, ct);
        return Ok(new { total = cards.Count, piezas = cards.Select(TarjetaOut) });
    }

    private async Task<McpToolResult> EstPiezaAsync(JsonElement args, CancellationToken ct)
    {
        if (GuidArg(args, "pieza") is not Guid id) { return Err("Indica 'pieza' (id; ver estudio_tablero)."); }
        var d = await _marketing!.DetalleAsync(id, ct);
        return d is null ? Err("La pieza no existe.") : Ok(DetalleOut(d));
    }

    private async Task<McpToolResult> EstBibliotecaAsync(JsonElement args, CancellationToken ct)
    {
        var medios = await _marketing!.ListarMediosAsync(Str(args, "buscar"), TipoMedio(Str(args, "tipo")), GuidArg(args, "campana"), ct);
        return Ok(new { total = medios.Count, medios = medios.Select(MedioOut) });
    }

    private async Task<McpToolResult> EstCampanasAsync(CancellationToken ct)
    {
        var cs = await _marketing!.ListarCampanasAsync(ct);
        return Ok(new { total = cs.Count, campanas = cs.Select(CampanaOut) });
    }

    private async Task<McpToolResult> EstPublicacionesAsync(JsonElement args, CancellationToken ct)
    {
        var (desde, e1) = FechaOnly(args, "desde");
        if (e1 is not null) { return Err(e1); }
        var (hasta, e2) = FechaOnly(args, "hasta");
        if (e2 is not null) { return Err(e2); }
        DateTimeOffset? d1 = null, d2 = null;
        if (desde is not null || hasta is not null)
        {
            var zona = await _marketing!.ZonaAsync(ct);
            if (desde is DateOnly dd) { d1 = InicioDia(dd, zona); }
            if (hasta is DateOnly hh) { d2 = InicioDia(hh.AddDays(1), zona); }
        }
        var pubs = await _marketing!.ListarPublicacionesAsync(d1, d2, ct);
        return Ok(new { total = pubs.Count, publicaciones = pubs.Select(PublicacionOut) });
    }

    private async Task<McpToolResult> EstOpcionesAsync(CancellationToken ct)
    {
        var lineas = await _marketing!.LineasEstadoAsync(ct);
        var usuarios = await _marketing.UsuariosAsync(ct);
        var zona = await _marketing.ZonaAsync(ct);
        var ahora = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zona);
        var meta = _metaConns is null ? [] : await _metaConns.ListarAsync(ct);
        var tiktok = _tikTokConns is null ? [] : await _tikTokConns.ListarAsync(ct);
        return Ok(new
        {
            lineas_whatsapp_estado = lineas.Select(l => new { id = l.Id, nombre = l.Nombre, numero = l.Numero, conectada = l.Conectada }),
            usuarios = usuarios.Select(u => new { id = u.Id, nombre = u.Nombre }),
            zona = zona.Id,
            ahora_local = ahora.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            // listo = hay con que publicar hoy (cuenta o linea conectada).
            canales = new object[]
            {
                new { clave = "whatsapp_estado", nombre = "Estado de WhatsApp", listo = lineas.Any(l => l.Conectada), formatos = new[] { "estado" },
                    cuentas = lineas.Select(l => new { id = l.Id, nombre = l.Nombre, pausada = !l.Conectada }) },
                new { clave = "facebook", nombre = "Facebook", listo = meta.Any(c => !c.Pausada), formatos = new[] { "publicacion", "historia" },
                    cuentas = meta.Select(c => new { id = c.Id, nombre = c.PageName, pausada = c.Pausada }) },
                new { clave = "instagram", nombre = "Instagram", listo = meta.Any(c => c.IgUserId is not null && !c.Pausada), formatos = new[] { "publicacion", "historia", "reel" },
                    cuentas = meta.Where(c => c.IgUserId is not null).Select(c => new { id = c.Id, nombre = "@" + c.IgUsername, pausada = c.Pausada }) },
                new { clave = "tiktok", nombre = "TikTok", listo = tiktok.Any(c => !c.Pausada), formatos = new[] { "video o fotos" },
                    cuentas = tiktok.Select(c => new { id = c.Id, nombre = c.Nombre, pausada = c.Pausada }) },
                new { clave = "linkedin", nombre = "LinkedIn", listo = false, nota = "proximamente: aun no publica" }
            },
            estados_pieza = new object[]
            {
                new { clave = "idea", etiqueta = "Idea", manual = true },
                new { clave = "en_desarrollo", etiqueta = "En desarrollo", manual = true },
                new { clave = "listo", etiqueta = "Listo", manual = true },
                new { clave = "programado", etiqueta = "Programado", manual = false },
                new { clave = "publicado", etiqueta = "Publicado", manual = false },
                new { clave = "archivado", etiqueta = "Archivado", manual = true }
            },
            limites_medios = new
            {
                imagen = "JPG, PNG, GIF o WEBP, hasta 20 MB",
                video = "MP4, M4V, MOV o WEBM, hasta 500 MB",
                pieza = "maximo 10 medios por pieza",
                whatsapp_estado = "texto solo, imagen JPG/PNG o video MP4 hasta 64 MB; cada medio sale como un estado aparte, en orden",
                facebook = "publicacion: texto solo, hasta 10 fotos JPG/PNG/GIF de 4 MB o UN video MP4/MOV (no mezclar); historia: un medio por historia",
                instagram = "siempre con medio; imagenes SOLO JPG hasta 8 MB, video MP4/MOV; varios medios = carrusel; reel = un video; texto hasta 2200 caracteres y 30 hashtags",
                tiktok = "UN video MP4/MOV/WebM, o fotos JPG/WebP hasta 20 MB (no PNG, no mezclar); texto hasta 2200 en video y 4000 en fotos"
            },
            nota = "Flujo: subir medios -> crear la pieza -> Listo -> estudio_simular -> estudio_programar (confirmar) por cada red -> la cola " +
                   "publica -> estudio_resultados. Subir archivos: URL publica con estudio_subir_medio; del equipo del usuario con " +
                   "solicitar_subida; si ya esta en ECOREX con copiar_a_galeria. Ejemplos completos: guia_ecorex tema=marketing."
        });
    }

    // ===================== Campanas =====================

    private async Task<McpToolResult> EstGuardarCampanaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var id = GuidArg(args, "campana");
        var (ini, ei) = FechaOnly(args, "fecha_inicio");
        if (ei is not null) { return Err(ei); }
        var (fin, ef) = FechaOnly(args, "fecha_fin");
        if (ef is not null) { return Err(ef); }
        var req = new GuardarCampanaRequest(id, Str(args, "nombre") ?? string.Empty, Str(args, "objetivo"), Str(args, "color"), ini, fin);
        var res = await _marketing!.GuardarCampanaAsync(req, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, id is null ? "mcp.estudio.campana.crear" : "mcp.estudio.campana.editar",
            nameof(MarketingCampaign), res.Id, new { nombre = Str(args, "nombre") }, ct);
        var c = (await _marketing.ListarCampanasAsync(ct)).FirstOrDefault(x => x.Id == res.Id);
        return Ok(new { ok = true, campana = c is null ? null : CampanaOut(c) });
    }

    private async Task<McpToolResult> EstEliminarCampanaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "campana") is not Guid id) { return Err("Indica 'campana' (id; ver estudio_campanas)."); }
        var res = await _marketing!.EliminarCampanaAsync(id, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.campana.eliminar", nameof(MarketingCampaign), id, new { }, ct);
        return Ok(new { ok = true, eliminada = true });
    }

    // ===================== Biblioteca =====================

    private async Task<McpToolResult> EstSubirMedioAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (fetched, err) = await McpMediaFetcher.OpenAsync(Str(args, "url"), ct);
        if (err is not null) { return Err(err); }
        using var resp = fetched!.Response;
        var res = await _marketing!.SubirMedioAsync(fetched.Stream, fetched.FileName, fetched.ContentType, GuidArg(args, "campana"), ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.medio.subir", nameof(MarketingAsset), res.Id, new { archivo = fetched.FileName }, ct);
        var m = (await _marketing.ListarMediosAsync(null, null, null, ct)).FirstOrDefault(x => x.Id == res.Id);
        return Ok(new { ok = true, medio = m is null ? null : MedioOut(m) });
    }

    private async Task<McpToolResult> EstActualizarMedioAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "medio") is not Guid id) { return Err("Indica 'medio' (id; ver estudio_biblioteca)."); }
        var actual = (await _marketing!.ListarMediosAsync(null, null, null, ct)).FirstOrDefault(x => x.Id == id);
        if (actual is null) { return Err("El medio no existe."); }
        var descripcion = args.TryGetProperty("descripcion", out _) ? Str(args, "descripcion") : actual.Descripcion;
        var etiquetas = args.TryGetProperty("etiquetas", out _) ? Str(args, "etiquetas") : actual.Etiquetas;
        var campana = args.TryGetProperty("campana", out _) ? GuidArg(args, "campana") : actual.CampaignId;
        var res = await _marketing.ActualizarMedioAsync(id, descripcion, etiquetas, campana, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.medio.editar", nameof(MarketingAsset), id, new { }, ct);
        var m = (await _marketing.ListarMediosAsync(null, null, null, ct)).FirstOrDefault(x => x.Id == id);
        return Ok(new { ok = true, medio = m is null ? null : MedioOut(m) });
    }

    private async Task<McpToolResult> EstEliminarMedioAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "medio") is not Guid id) { return Err("Indica 'medio' (id; ver estudio_biblioteca)."); }
        var res = await _marketing!.EliminarMedioAsync(id, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.medio.eliminar", nameof(MarketingAsset), id, new { }, ct);
        return Ok(new { ok = true, eliminado = true });
    }

    // ===================== Piezas =====================

    private async Task<McpToolResult> EstGuardarPiezaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var id = GuidArg(args, "pieza");
        MarketingPostDetailDto? actual = id is Guid gid ? await _marketing!.DetalleAsync(gid, ct) : null;
        if (id is not null && actual is null) { return Err("La pieza no existe."); }

        var (fecha, ef) = FechaOnly(args, "fecha_objetivo");
        if (ef is not null) { return Err(ef); }

        MarketingPostStatus? inicial = null;
        if (id is null && Str(args, "estado_inicial") is { } si)
        {
            var (est, e) = EstadoInicial(si);
            if (e is not null) { return Err(e); }
            inicial = est;
        }

        bool Has(string n) => args.TryGetProperty(n, out _);
        var titulo = Has("titulo") ? Str(args, "titulo") : actual?.Titulo;
        var texto = Has("texto") ? Str(args, "texto") : actual?.Texto;
        var hashtags = Has("hashtags") ? Str(args, "hashtags") : actual?.Hashtags;
        var enlace = Has("enlace") ? Str(args, "enlace") : actual?.Enlace;
        var campana = Has("campana") ? GuidArg(args, "campana") : actual?.CampaignId;
        var responsable = Has("responsable") ? GuidArg(args, "responsable") : actual?.ResponsableUserId;
        var fechaObj = Has("fecha_objetivo") ? fecha : actual?.FechaObjetivo;
        var color = Has("color_fondo") ? Str(args, "color_fondo") : actual?.ColorFondo;
        var medios = Has("medios") ? GuidList(args, "medios") : actual?.Medios.Select(m => m.Id).ToList() ?? new List<Guid>();
        long? version = Int(args, "version") is int vv ? vv : actual?.Version;

        if (string.IsNullOrWhiteSpace(titulo)) { return Err("La pieza necesita un 'titulo'."); }

        var req = new GuardarPiezaRequest(id, version, titulo!, texto, hashtags, enlace, campana, responsable, fechaObj, color, medios, inicial);
        var res = await _marketing!.GuardarPiezaAsync(req, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, id is null ? "mcp.estudio.pieza.crear" : "mcp.estudio.pieza.editar",
            nameof(MarketingPost), res.Id, new { titulo }, ct);
        var d = res.Id is Guid pid ? await _marketing.DetalleAsync(pid, ct) : null;
        return Ok(new { ok = true, pieza = d is null ? null : DetalleOut(d) });
    }

    private async Task<McpToolResult> EstMoverPiezaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "pieza") is not Guid id) { return Err("Indica 'pieza' (id)."); }
        var (dest, ed) = EstadoDestino(Str(args, "destino"));
        if (ed is not null) { return Err(ed); }
        long version;
        if (Int(args, "version") is int vv) { version = vv; }
        else
        {
            var d0 = await _marketing!.DetalleAsync(id, ct);
            if (d0 is null) { return Err("La pieza no existe."); }
            version = d0.Version;
        }
        var res = await _marketing!.MoverAsync(id, dest!.Value, version, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.pieza.mover", nameof(MarketingPost), id, new { destino = dest!.Value.ToString() }, ct);
        var d = await _marketing.DetalleAsync(id, ct);
        return Ok(new { ok = true, pieza = d is null ? null : DetalleOut(d) });
    }

    private async Task<McpToolResult> EstMarcarPublicadaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "pieza") is not Guid id) { return Err("Indica 'pieza' (id)."); }
        var res = await _marketing!.MarcarPublicadaAsync(id, Str(args, "nota"), ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.pieza.marcar_publicada", nameof(MarketingPost), id, new { }, ct);
        var d = await _marketing.DetalleAsync(id, ct);
        return Ok(new { ok = true, pieza = d is null ? null : DetalleOut(d) });
    }

    private async Task<McpToolResult> EstEliminarPiezaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "pieza") is not Guid id) { return Err("Indica 'pieza' (id)."); }
        var res = await _marketing!.EliminarPiezaAsync(id, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.pieza.eliminar", nameof(MarketingPost), id, new { }, ct);
        return Ok(new { ok = true, eliminada = true });
    }

    // ===================== Publicacion =====================

    private async Task<McpToolResult> EstProgramarAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (destino, error) = await ResolverDestinoAsync(args, ct);
        if (error is not null) { return Err(error); }
        var req = destino!.Req;
        if (Bool(args, "confirmar") != true)
        {
            return Err($"Programar publica HACIA AFUERA. Se publicaria \"{destino.Titulo}\" en {destino.Donde}, {Str(args, "cuando") ?? "ahora"}. " +
                       string.Concat(destino.Avisos.Select(a => "OJO: " + a + " ")) +
                       "Muestraselo al usuario y repite con confirmar=true solo si lo aprueba.");
        }
        var res = await _marketing!.ProgramarAsync(req, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.programar", nameof(MarketingPublication), res.Id,
            new
            {
                pieza = req.PostId,
                canal = req.Channel.ToString(),
                cuenta = req.MetaConnectionId ?? req.TikTokConnectionId ?? req.WhatsAppLineId,
                formato = req.Formato?.ToString(),
                cuando = Str(args, "cuando") ?? "ahora"
            }, ct);
        var d = await _marketing.DetalleAsync(req.PostId, ct);
        var pub = d?.Publicaciones.FirstOrDefault(x => x.Id == res.Id);
        if (pub?.Status == MarketingPublicationStatus.RequiereRevision)
        {
            destino.Avisos.Add("Quedo en REVISION: el texto promete resultados de salud. No sale hasta que el usuario la apruebe (estudio_aprobar_revision) o se cancele.");
        }
        return Ok(new
        {
            ok = true,
            publicacion_id = res.Id,
            donde = destino.Donde,
            estado = pub is null ? null : MarketingRules.Etiqueta(pub.Status),
            avisos = destino.Avisos,
            pieza = d is null ? null : DetalleOut(d),
            nota = (req.FechaHoraLocal is null
                ? "En cola: el worker la publica en su proximo ciclo (aprox. 1 min; el ritmo de la cuenta puede correrla)."
                : "Programada para la fecha indicada.") + " Sigue el estado con estudio_publicaciones y los resultados con estudio_resultados."
        });
    }

    private async Task<McpToolResult> EstCancelarPublicacionAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "publicacion") is not Guid id) { return Err("Indica 'publicacion' (id; ver estudio_publicaciones o estudio_pieza)."); }
        var res = await _marketing!.CancelarPublicacionAsync(id, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.publicacion.cancelar", nameof(MarketingPublication), id, new { }, ct);
        return Ok(new { ok = true, cancelada = true });
    }

    private async Task<McpToolResult> EstReintentarPublicacionAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "publicacion") is not Guid id) { return Err("Indica 'publicacion' (id de una publicacion fallida)."); }
        var res = await _marketing!.ReintentarPublicacionAsync(id, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.publicacion.reintentar", nameof(MarketingPublication), id, new { }, ct);
        return Ok(new { ok = true, reintentada = true });
    }

    // ===================== Salidas =====================

    private static object CampanaOut(MarketingCampaignDto c) => new
    {
        id = c.Id,
        nombre = c.Nombre,
        objetivo = c.Objetivo,
        color = c.Color,
        fecha_inicio = c.FechaInicio?.ToString("yyyy-MM-dd"),
        fecha_fin = c.FechaFin?.ToString("yyyy-MM-dd"),
        piezas = c.Piezas
    };

    private static object MedioOut(MarketingAssetDto a) => new
    {
        id = a.Id,
        tipo = a.Kind == MarketingAssetKind.Imagen ? "imagen" : "video",
        archivo = a.FileName,
        mime = a.MimeType,
        bytes = a.SizeBytes,
        ancho = a.Width,
        alto = a.Height,
        descripcion = a.Descripcion,
        etiquetas = a.Etiquetas,
        campana_id = a.CampaignId,
        url_interna = a.Url,
        usos_en_piezas = a.UsosEnPiezas,
        creado = a.CreatedAt
    };

    private static object TarjetaOut(MarketingPostCardDto p) => new
    {
        id = p.Id,
        titulo = p.Titulo,
        estado = MarketingRules.Etiqueta(p.Status),
        estado_clave = p.Status.ToString(),
        version = p.Version,
        campana = p.CampaignNombre,
        campana_id = p.CampaignId,
        responsable = p.ResponsableNombre,
        fecha_objetivo = p.FechaObjetivo?.ToString("yyyy-MM-dd"),
        medios = p.Medios,
        proxima_publicacion_utc = p.ProximaPublicacionUtc,
        publicaciones_fallidas = p.PublicacionesFallidas,
        canales = p.Canales.Select(MarketingRules.Etiqueta)
    };

    private static object PublicacionOut(MarketingPublicationDto x) => new
    {
        id = x.Id,
        pieza_id = x.PostId,
        pieza = x.PostTitulo,
        canal = MarketingRules.Etiqueta(x.Channel),
        linea = x.LineaNombre,
        linea_id = x.WhatsAppLineId,
        cuenta_id = x.MetaConnectionId ?? x.TikTokConnectionId,
        formato = x.Formato is { } f ? MarketingRules.Etiqueta(f) : null,
        texto_canal = x.TextoCanal,
        enlace = x.Permalink,
        vistas_estado = x.Channel == MarketingChannel.WhatsAppEstado && x.Status == MarketingPublicationStatus.Publicada ? x.Vistas : (int?)null,
        programada_utc = x.ScheduledAtUtc,
        estado = MarketingRules.Etiqueta(x.Status),
        estado_clave = x.Status.ToString(),
        intentos = x.Intentos,
        publicada_utc = x.PublicadaAtUtc,
        partes_publicadas = x.PartesPublicadas,
        cifras = x.Cifras is null ? null : new
        {
            vistas = x.Cifras.Vistas,
            alcance = x.Cifras.Alcance,
            me_gusta = x.Cifras.MeGusta,
            comentarios = x.Cifras.Comentarios,
            compartidos = x.Cifras.Compartidos,
            guardados = x.Cifras.Guardados,
            actualizado = x.Cifras.ActualizadoAtUtc,
            aviso = x.Cifras.Error
        },
        error = x.Error
    };

    private static object DetalleOut(MarketingPostDetailDto d) => new
    {
        id = d.Id,
        titulo = d.Titulo,
        texto = d.Texto,
        hashtags = d.Hashtags,
        enlace = d.Enlace,
        estado = MarketingRules.Etiqueta(d.Status),
        estado_clave = d.Status.ToString(),
        version = d.Version,
        campana_id = d.CampaignId,
        responsable = d.ResponsableNombre,
        responsable_id = d.ResponsableUserId,
        fecha_objetivo = d.FechaObjetivo?.ToString("yyyy-MM-dd"),
        color_fondo = d.ColorFondo,
        publicado = d.PublicadoAt,
        creado_por = d.CreatedByName,
        creado = d.CreatedAt,
        medios = d.Medios.Select(MedioOut),
        publicaciones = d.Publicaciones.Select(PublicacionOut),
        bitacora = d.Bitacora.Select(e => new { fecha = e.At, tipo = e.Tipo, detalle = e.Detalle, actor = e.Actor })
    };

    // ===================== Parsers =====================

    private static Guid? GuidArg(JsonElement args, string name)
        => Str(args, name) is { } s && Guid.TryParse(s, out var g) ? g : null;

    private static List<Guid> GuidList(JsonElement args, string name)
    {
        var list = new List<Guid>();
        if (args.TryGetProperty(name, out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in arr.EnumerateArray())
            {
                if (e.ValueKind == JsonValueKind.String && Guid.TryParse(e.GetString(), out var g)) { list.Add(g); }
            }
        }
        return list;
    }

    private static (DateOnly? Date, string? Error) FechaOnly(JsonElement args, string name)
    {
        var s = Str(args, name);
        if (s is null) { return (null, null); }
        return DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? (d, null)
            : (null, $"'{name}' debe ser una fecha 'yyyy-MM-dd'.");
    }

    private static (DateTime? Local, string? Error) FechaHora(JsonElement args, string name)
    {
        var s = Str(args, name);
        if (s is null) { return (null, null); }
        string[] formatos = { "yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss" };
        return DateTime.TryParseExact(s, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
            ? (DateTime.SpecifyKind(dt, DateTimeKind.Unspecified), null)
            : (null, $"'{name}' debe ser fecha y hora 'yyyy-MM-dd HH:mm' en la zona del tenant (vacio = ahora).");
    }

    private static MarketingAssetKind? TipoMedio(string? s) => s?.Trim().ToLowerInvariant() switch
    {
        "imagen" or "image" or "img" => MarketingAssetKind.Imagen,
        "video" => MarketingAssetKind.Video,
        _ => null
    };

    private static (MarketingPostStatus? Estado, string? Error) EstadoInicial(string s)
    {
        var est = s.Trim().ToLowerInvariant().Replace(' ', '_') switch
        {
            "idea" => MarketingPostStatus.Idea,
            "en_desarrollo" or "desarrollo" => MarketingPostStatus.EnDesarrollo,
            "listo" => MarketingPostStatus.Listo,
            _ => (MarketingPostStatus?)null
        };
        return est is null ? (null, "'estado_inicial' debe ser idea, en_desarrollo o listo.") : (est, null);
    }

    private static (MarketingPostStatus? Estado, string? Error) EstadoDestino(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return (null, "Indica 'destino' (idea, en_desarrollo, listo o archivado)."); }
        var est = s.Trim().ToLowerInvariant().Replace(' ', '_') switch
        {
            "idea" => MarketingPostStatus.Idea,
            "en_desarrollo" or "desarrollo" => MarketingPostStatus.EnDesarrollo,
            "listo" => MarketingPostStatus.Listo,
            "archivado" or "archivar" => MarketingPostStatus.Archivado,
            _ => (MarketingPostStatus?)null
        };
        return est is null
            ? (null, "'destino' no valido. Movimientos manuales: idea, en_desarrollo, listo o archivado (Programado y Publicado los pone el sistema).")
            : (est, null);
    }

    private static (MarketingChannel? Canal, string? Error) CanalDe(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return (null, "Indica 'canal': whatsapp_estado, facebook, instagram o tiktok."); }
        var c = s.Trim().ToLowerInvariant().Replace(' ', '_') switch
        {
            "whatsapp_estado" or "estado" or "estado_whatsapp" or "whatsapp" => MarketingChannel.WhatsAppEstado,
            "facebook" => MarketingChannel.Facebook,
            "instagram" => MarketingChannel.Instagram,
            "linkedin" => MarketingChannel.LinkedIn,
            "tiktok" => MarketingChannel.TikTok,
            _ => (MarketingChannel?)null
        };
        return c is null ? (null, "'canal' no reconocido. Usa whatsapp_estado, facebook, instagram o tiktok.") : (c, null);
    }
}
