using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Marketing;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Mcp;

/// <summary>
/// REDES del Estudio de contenido en el MCP de tableros (ADR-0227 Meta, ADR-0229 TikTok): resolver la cuenta que
/// publica, simular sin enviar nada, ver las cuentas conectadas y leer los resultados de lo publicado. Los specs y el
/// despacho viven en TableroMcpToolset.MarketingEstudio.cs.
///
/// Lo que NO esta aqui a proposito (se hace en la pestana Conexiones): conectar o desconectar cuentas, pegar tokens,
/// cambiar el ritmo y reanudar una cuenta pausada. Ninguna salida lleva tokens.
/// </summary>
public sealed partial class TableroMcpToolset
{
    private const string EstCanal = """ "canal":{"type":"string","enum":["whatsapp_estado","facebook","instagram","tiktok"],"description":"red donde sale"} """;
    private const string EstCuenta = """ "cuenta":{"type":"string","description":"cuenta conectada que publica (id o nombre de estudio_conexiones): pagina de Facebook, @instagram o @tiktok. Si solo hay una, se usa esa"} """;
    private const string EstFormato = """ "formato":{"type":"string","enum":["publicacion","historia","reel"],"description":"solo Facebook (publicacion o historia) e Instagram (publicacion, historia o reel). Varias imagenes en publicacion = carrusel. Por defecto publicacion"} """;
    private const string EstTikTok = """ "tiktok":{"type":"object","description":"obligatorio si canal=tiktok. TikTok exige que el USUARIO elija la privacidad: preguntasela","properties":{"privacidad":{"type":"string","enum":["todos","amigos","seguidores","solo_yo"],"description":"quien la ve (estudio_conexiones dice cuales permite la cuenta). No hace falta en borrador"},"permitir_comentarios":{"type":"boolean"},"permitir_duo":{"type":"boolean","description":"solo video"},"permitir_stitch":{"type":"boolean","description":"solo video"},"divulgar":{"type":"boolean","description":"es contenido comercial"},"marca_propia":{"type":"boolean","description":"con divulgar: promociona el propio negocio"},"contenido_de_marca":{"type":"boolean","description":"con divulgar: colaboracion pagada con otra marca (no puede ser solo_yo)"},"contenido_ia":{"type":"boolean","description":"el video se hizo con IA"},"borrador":{"type":"boolean","description":"true = llega a la bandeja de TikTok del creador, que la termina y publica desde su app"}},"additionalProperties":false} """;

    /// <summary>Destino ya resuelto de una publicacion: la peticion al servicio, como se llama la cuenta y los avisos.</summary>
    private sealed record EstDestino(ProgramarPublicacionRequest Req, string Titulo, string Donde, List<string> Avisos);

    // ===================== Destino (canal + cuenta + formato) =====================

    private async Task<(EstDestino? Destino, string? Error)> ResolverDestinoAsync(JsonElement args, CancellationToken ct)
    {
        if (GuidArg(args, "pieza") is not Guid id) { return (null, "Indica 'pieza' (id; ver estudio_tablero)."); }
        var (canal, ec) = CanalDe(Str(args, "canal"));
        if (ec is not null) { return (null, ec); }
        var (cuando, et) = FechaHora(args, "cuando");
        if (et is not null) { return (null, et); }
        var (formato, ef) = FormatoDe(Str(args, "formato"));
        if (ef is not null) { return (null, ef); }
        var pieza = await _marketing!.DetalleAsync(id, ct);
        if (pieza is null) { return (null, "La pieza no existe."); }

        var avisos = new List<string>();
        var req = new ProgramarPublicacionRequest(id, canal!.Value, null, cuando, Str(args, "texto_canal"));
        var donde = MarketingRules.Etiqueta(canal.Value);

        if (MarketingRules.EsMeta(canal.Value))
        {
            if (_metaConns is null) { return (null, "Las cuentas de Facebook/Instagram no estan disponibles en este servidor."); }
            var conns = (await _metaConns.ListarAsync(ct))
                .Where(c => canal.Value != MarketingChannel.Instagram || c.IgUserId is not null).ToList();
            var (conn, e) = ElegirCuenta(conns, Str(args, "cuenta"), donde, c => c.Id,
                c => canal.Value == MarketingChannel.Instagram ? "@" + c.IgUsername : c.PageName,
                c => [c.PageName, c.IgUsername, c.Nombre]);
            if (e is not null) { return (null, e); }
            var f = formato ?? MarketingPublicationFormat.Feed;
            req = req with { MetaConnectionId = conn!.Id, Formato = f };
            donde = $"{donde} ({(canal.Value == MarketingChannel.Instagram ? "@" + conn.IgUsername : conn.PageName)}, {MarketingRules.Etiqueta(f).ToLowerInvariant()})";
            if (conn.Pausada) { avisos.Add(AvisoPausa(conn.PausedReason)); }
        }
        else if (MarketingRules.EsTikTok(canal.Value))
        {
            if (_tikTokConns is null) { return (null, "Las cuentas de TikTok no estan disponibles en este servidor."); }
            var conns = await _tikTokConns.ListarAsync(ct);
            var (conn, e) = ElegirCuenta(conns, Str(args, "cuenta"), donde, c => c.Id, c => c.Nombre, c => [c.DisplayName, c.Username]);
            if (e is not null) { return (null, e); }
            var (op, eo) = OpcionesTikTok(args, esFoto: pieza.Medios.Count > 0 && pieza.Medios.All(m => m.Kind == MarketingAssetKind.Imagen));
            if (eo is not null) { return (null, eo); }
            // TikTok obliga a consultar en vivo lo que la cuenta permite ANTES de aceptar la privacidad elegida.
            var info = op!.Borrador ? null : await _tikTokConns.CreatorInfoAsync(conn!.Id, ct);
            if (info?.Error is { } ei) { return (null, "TikTok: " + ei); }
            if (op.Validar(info) is { } ev) { return (null, ev); }
            var esVideo = !(pieza.Medios.Count > 0 && pieza.Medios.All(m => m.Kind == MarketingAssetKind.Imagen));
            if (esVideo && !op.Borrador && op.Privacidad != "PUBLIC_TO_EVERYONE" && await _tikTokConns.ApiNegociosAsync(ct))
            {
                // ADR-0255: la API para negocios no recibe privacidad en los videos (salen en publico).
                return (null, "Con la app de TikTok para empresas los videos salen en publico: usa privacidad todos o borrador=true.");
            }
            req = req with { TikTokConnectionId = conn!.Id, TikTok = op };
            donde = $"{donde} ({conn.Nombre}, {(op.Borrador ? "borrador para terminar en la app" : "lo ve: " + TikTokApi.EtiquetaPrivacidad(op.Privacidad))})";
            if (conn.Pausada) { avisos.Add(AvisoPausa(conn.PausedReason)); }
            if (!op.Borrador && op.Privacidad != "SELF_ONLY" && !await _tikTokConns.AppAuditadaAsync(ct))
            {
                avisos.Add("La app de TikTok de la plataforma aun no esta auditada: TikTok solo deja publicar en privado (solo_yo) o como borrador.");
            }
        }
        else if (canal.Value == MarketingChannel.WhatsAppEstado)
        {
            req = req with { WhatsAppLineId = GuidArg(args, "linea") };
            var linea = (await _marketing.LineasEstadoAsync(ct)).FirstOrDefault(l => l.Id == req.WhatsAppLineId);
            if (linea is not null)
            {
                donde = $"{donde} ({linea.Nombre}, lo ven TODOS los contactos de la linea)";
                if (!linea.Conectada) { avisos.Add("La linea de WhatsApp no esta conectada: reconectala o la publicacion va a fallar."); }
            }
        }
        return (new EstDestino(req, pieza.Titulo, donde, avisos), null);
    }

    private static string AvisoPausa(string? motivo)
        => "La cuenta esta PAUSADA" + (string.IsNullOrWhiteSpace(motivo) ? "" : $" ({motivo})") +
           ": nada sale hasta que una persona la reanude en Marketing, pestana Conexiones.";

    /// <summary>Elige la cuenta por id o nombre; sin 'cuenta' solo si hay exactamente una.</summary>
    private static (T? Cuenta, string? Error) ElegirCuenta<T>(IReadOnlyList<T> todas, string? pedida, string red, Func<T, Guid> id,
        Func<T, string> etiqueta, Func<T, string?[]> nombres) where T : class
    {
        if (todas.Count == 0) { return (null, $"No hay ninguna cuenta de {red} conectada. Se conecta en la pantalla Marketing, pestana Conexiones."); }
        var lista = string.Join("; ", todas.Select(c => $"{etiqueta(c)} = {id(c)}"));
        if (string.IsNullOrWhiteSpace(pedida))
        {
            return todas.Count == 1 ? (todas[0], null) : (null, $"Hay varias cuentas de {red}: pregunta al usuario cual y pasala en 'cuenta'. {lista}");
        }
        if (Guid.TryParse(pedida, out var g))
        {
            var porId = todas.FirstOrDefault(c => id(c) == g);
            return porId is not null ? (porId, null) : (null, $"Esa cuenta no sirve para {red}. Conectadas: {lista}");
        }
        var buscado = pedida.Trim().TrimStart('@');
        var hallados = todas.Where(c => nombres(c).Any(n => n is not null && string.Equals(n.TrimStart('@'), buscado, StringComparison.OrdinalIgnoreCase))).ToList();
        return hallados.Count == 1 ? (hallados[0], null) : (null, $"No encuentro UNA cuenta de {red} llamada '{pedida}'. Conectadas: {lista}");
    }

    private static (TikTokOpciones? Opciones, string? Error) OpcionesTikTok(JsonElement args, bool esFoto)
    {
        if (!args.TryGetProperty("tiktok", out var o) || o.ValueKind != JsonValueKind.Object)
        {
            return (null, "Para TikTok falta 'tiktok': pregunta al usuario quien la puede ver (privacidad: todos, amigos, seguidores o solo_yo) o usa borrador=true.");
        }
        string? privacidad = null;
        if (Str(o, "privacidad") is { } p)
        {
            privacidad = p.Trim().ToLowerInvariant() switch
            {
                "todos" or "public_to_everyone" => "PUBLIC_TO_EVERYONE",
                "amigos" or "mutual_follow_friends" => "MUTUAL_FOLLOW_FRIENDS",
                "seguidores" or "follower_of_creator" => "FOLLOWER_OF_CREATOR",
                "solo_yo" or "self_only" => "SELF_ONLY",
                _ => null
            };
            if (privacidad is null) { return (null, "'tiktok.privacidad' debe ser todos, amigos, seguidores o solo_yo."); }
        }
        var divulgar = Bool(o, "divulgar") == true;
        // En fotos TikTok no tiene duo, stitch ni etiqueta de IA (igual que la pantalla).
        return (new TikTokOpciones(privacidad, Bool(o, "permitir_comentarios") == true,
            !esFoto && Bool(o, "permitir_duo") == true, !esFoto && Bool(o, "permitir_stitch") == true, divulgar,
            divulgar && Bool(o, "marca_propia") == true, divulgar && Bool(o, "contenido_de_marca") == true,
            !esFoto && Bool(o, "contenido_ia") == true, Bool(o, "borrador") == true), null);
    }

    private static (MarketingPublicationFormat? Formato, string? Error) FormatoDe(string? s) => s?.Trim().ToLowerInvariant() switch
    {
        null or "" => (null, null),
        "publicacion" or "feed" or "carrusel" => (MarketingPublicationFormat.Feed, null),
        "historia" or "story" => (MarketingPublicationFormat.Historia, null),
        "reel" => (MarketingPublicationFormat.Reel, null),
        _ => (null, "'formato' debe ser publicacion, historia o reel.")
    };

    // ===================== Simular =====================

    private async Task<McpToolResult> EstSimularAsync(JsonElement args, CancellationToken ct)
    {
        if (_marketingPublish is null) { return Err("El simulacro no esta disponible en este servidor."); }
        var (d, error) = await ResolverDestinoAsync(args, ct);
        if (error is not null) { return Err(error); }
        var r = await _marketingPublish.SimularAsync(d!.Req, ct);
        return Ok(new
        {
            ok = r.Ok,
            publicado = false,
            pieza = d.Titulo,
            donde = d.Donde,
            error = r.Error,
            avisos = d.Avisos,
            detalle = r.Detalle,
            nota = r.Ok ? "Simulacro: no se publico nada. Para publicar usa estudio_programar con los mismos datos y confirmar=true."
                        : "Corrige el error antes de programar."
        });
    }

    // ===================== Conexiones =====================

    private async Task<McpToolResult> EstConexionesAsync(JsonElement args, CancellationToken ct)
    {
        var diag = Bool(args, "diagnostico") == true;
        var meta = new List<object>();
        foreach (var c in _metaConns is null ? [] : await _metaConns.ListarAsync(ct))
        {
            meta.Add(new
            {
                id = c.Id,
                pagina_facebook = c.PageName,
                instagram = c.IgUsername is null ? null : "@" + c.IgUsername,
                sirve_para = c.IgUserId is null ? new[] { "facebook" } : new[] { "facebook", "instagram" },
                pausada = c.Pausada,
                motivo_pausa = c.PausedReason,
                token_vence = c.TokenExpiresAtUtc,
                ultima_revision = c.LastValidatedAtUtc,
                ritmo = Ritmo($"hasta {c.MaxFeedPorDia} publicaciones y {c.MaxHistoriasPorDia} historias al dia por red", c.MinutosEntre, c.HoraInicio, c.HoraFin),
                revisa_promesas_de_salud = c.RevisarPromesasSalud,
                diagnostico = diag ? (await _metaConns!.DiagnosticoAsync(c.Id, ct)).Select(CheckOut) : null
            });
        }
        var tiktok = new List<object>();
        foreach (var c in _tikTokConns is null ? [] : await _tikTokConns.ListarAsync(ct))
        {
            var info = diag ? await _tikTokConns!.CreatorInfoAsync(c.Id, ct) : null;
            tiktok.Add(new
            {
                id = c.Id,
                cuenta = c.Nombre,
                sirve_para = new[] { "tiktok" },
                pausada = c.Pausada,
                motivo_pausa = c.PausedReason,
                acceso_vence = c.RefreshExpiresAtUtc,
                ritmo = Ritmo($"hasta {c.MaxPorDia} publicaciones al dia", c.MinutosEntre, c.HoraInicio, c.HoraFin),
                revisa_promesas_de_salud = c.RevisarPromesasSalud,
                privacidades_permitidas = info is null || info.Error is not null ? null : info.Privacidades.Select(PrivacidadClave),
                max_segundos_video = info?.MaxDuracionSeg,
                error_cuenta = info?.Error,
                diagnostico = diag ? (await _tikTokConns!.DiagnosticoAsync(c.Id, ct)).Select(CheckOut) : null
            });
        }
        var lineas = await _marketing!.LineasEstadoAsync(ct);
        return Ok(new
        {
            meta,
            tiktok,
            tiktok_app_auditada = tiktok.Count == 0 ? (bool?)null : await _tikTokConns!.AppAuditadaAsync(ct),
            lineas_whatsapp_estado = lineas.Select(l => new { id = l.Id, nombre = l.Nombre, numero = l.Numero, conectada = l.Conectada }),
            nota = "Conectar o desconectar cuentas, cambiar el ritmo y reanudar una pausada se hace en la pantalla Marketing, pestana Conexiones. " +
                   (diag ? "" : "Con diagnostico=true se revisan en vivo permisos, token, cupo de Instagram y privacidades de TikTok.")
        });

        static string Ritmo(string tope, int minutos, TimeOnly ini, TimeOnly fin)
            => $"{tope}, minimo {minutos} min entre una y otra, de {ini:HH\\:mm} a {fin:HH\\:mm}. Si no cabe, la cola la corre sola.";
        static object CheckOut(MetaCheckDto k) => new { revision = k.Nombre, ok = k.Ok, advertencia = k.Advertencia, detalle = k.Detalle };
    }

    private static string PrivacidadClave(string p) => p switch
    {
        "PUBLIC_TO_EVERYONE" => "todos",
        "MUTUAL_FOLLOW_FRIENDS" => "amigos",
        "FOLLOWER_OF_CREATOR" => "seguidores",
        "SELF_ONLY" => "solo_yo",
        _ => p
    };

    // ===================== Resultados =====================

    private async Task<McpToolResult> EstResultadosAsync(JsonElement args, CancellationToken ct)
    {
        MarketingChannel? canal = null;
        if (Str(args, "canal") is { } cs)
        {
            var (c, ec) = CanalDe(cs);
            if (ec is not null) { return Err(ec); }
            canal = c;
        }
        var zona = await _marketing!.ZonaAsync(ct);
        var (desde, e1) = FechaOnly(args, "desde");
        if (e1 is not null) { return Err(e1); }
        var (hasta, e2) = FechaOnly(args, "hasta");
        if (e2 is not null) { return Err(e2); }
        var pieza = GuidArg(args, "pieza");
        var campana = GuidArg(args, "campana");
        // Sin rango: los ultimos 30 dias (lo que Meta sigue actualizando). Con 'pieza' sin fechas: toda su historia.
        var hoy = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zona).DateTime);
        var ini = desde ?? (pieza is null ? hoy.AddDays(-30) : (DateOnly?)null);

        int? consultadas = null;
        if (Bool(args, "actualizar") == true && _marketingInsights is not null) { consultadas = await _marketingInsights.RefreshNowAsync(ct); }

        var todas = await _marketing.ListarPublicacionesAsync(ini is DateOnly a ? InicioDia(a, zona) : null,
            hasta is DateOnly b ? InicioDia(b.AddDays(1), zona) : null, ct);
        var pubs = todas.Where(x => x.Status == MarketingPublicationStatus.Publicada
            && (canal is null || x.Channel == canal) && (pieza is null || x.PostId == pieza)
            && (campana is null || x.CampaignId == campana)).ToList();

        return Ok(new
        {
            desde = ini?.ToString("yyyy-MM-dd"),
            hasta = hasta?.ToString("yyyy-MM-dd"),
            publicadas = pubs.Count,
            consultadas_a_meta = consultadas,
            totales = pubs.GroupBy(x => x.Channel).Select(g => new
            {
                canal = MarketingRules.Etiqueta(g.Key),
                publicaciones = g.Count(),
                con_cifras = g.Count(ConCifras),
                vistas = Suma(g, VistasDe),
                alcance = Suma(g, x => x.Cifras?.Alcance),
                me_gusta = Suma(g, x => x.Cifras?.MeGusta),
                comentarios = Suma(g, x => x.Cifras?.Comentarios),
                compartidos = Suma(g, x => x.Cifras?.Compartidos),
                guardados = Suma(g, x => x.Cifras?.Guardados)
            }),
            publicaciones = pubs.OrderByDescending(x => VistasDe(x) ?? -1).ThenByDescending(x => x.PublicadaAtUtc).Take(100).Select(x => new
            {
                publicacion_id = x.Id,
                pieza_id = x.PostId,
                pieza = x.PostTitulo,
                canal = MarketingRules.Etiqueta(x.Channel),
                formato = x.Formato is { } f ? MarketingRules.Etiqueta(f) : null,
                cuenta = x.LineaNombre,
                publicada = x.PublicadaAtUtc is DateTimeOffset p ? TimeZoneInfo.ConvertTime(p, zona).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : null,
                enlace = x.Permalink,
                vistas = VistasDe(x),
                alcance = x.Cifras?.Alcance,
                me_gusta = x.Cifras?.MeGusta,
                comentarios = x.Cifras?.Comentarios,
                compartidos = x.Cifras?.Compartidos,
                guardados = x.Cifras?.Guardados,
                actualizado = x.Cifras?.ActualizadoAtUtc,
                aviso = x.Cifras?.Error ?? SinCifras(x)
            }),
            nota = "null = la red aun no entrego el dato (no es cero). Facebook e Instagram dan totales y pueden tardar hasta 48 h; " +
                   "'comentarios' es la cantidad, el texto se lee en la red (enlace). Alcance no se suma entre piezas como personas unicas. " +
                   "De un estado de WhatsApp, quien lo vio sale con estudio_vistas."
        });

        static long? VistasDe(MarketingPublicationDto x) => x.Channel == MarketingChannel.WhatsAppEstado ? x.Vistas : x.Cifras?.Vistas;
        static bool ConCifras(MarketingPublicationDto x) => x.Channel == MarketingChannel.WhatsAppEstado || x.Cifras?.ActualizadoAtUtc is not null;
        static long? Suma(IEnumerable<MarketingPublicationDto> g, Func<MarketingPublicationDto, long?> v)
        {
            var n = g.Select(v).Where(x => x is not null).ToList();
            return n.Count == 0 ? null : n.Sum();
        }
        static string? SinCifras(MarketingPublicationDto x) => x.Channel switch
        {
            MarketingChannel.TikTok => "ECOREX todavia no trae cifras de TikTok: miralas en la app.",
            MarketingChannel.Facebook when x.Formato == MarketingPublicationFormat.Historia => "Meta no entrega cifras de historias de Facebook.",
            MarketingChannel.Facebook or MarketingChannel.Instagram when x.Cifras is null => "Aun sin cifras: se consultan solas en los primeros minutos (o pide actualizar=true).",
            _ => null
        };
    }

    private static DateTimeOffset InicioDia(DateOnly d, TimeZoneInfo zona)
        => new(TimeZoneInfo.ConvertTimeToUtc(d.ToDateTime(TimeOnly.MinValue), zona), TimeSpan.Zero);

    private async Task<McpToolResult> EstVistasAsync(JsonElement args, CancellationToken ct)
    {
        if (GuidArg(args, "publicacion") is not Guid id) { return Err("Indica 'publicacion' (id; ver estudio_resultados o estudio_publicaciones)."); }
        var pub = (await _marketing!.ListarPublicacionesAsync(null, null, ct)).FirstOrDefault(x => x.Id == id);
        if (pub is null) { return Err("La publicacion no existe."); }
        if (pub.Channel != MarketingChannel.WhatsAppEstado)
        {
            return Err($"{MarketingRules.Etiqueta(pub.Channel)} no dice quien vio, solo totales: usa estudio_resultados. Esto es para estados de WhatsApp.");
        }
        var vistas = await _marketing.ListarVistasAsync(id, ct);
        var zona = await _marketing.ZonaAsync(ct);
        return Ok(new
        {
            publicacion_id = id,
            pieza = pub.PostTitulo,
            linea = pub.LineaNombre,
            vistas = pub.Vistas,
            personas = vistas.Take(200).Select(v => new
            {
                nombre = v.Nombre,
                telefono = v.Telefono,
                privado = v.Telefono is null && v.Nombre is null ? true : (bool?)null,
                visto = TimeZoneInfo.ConvertTime(v.VistoAtUtc, zona).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            }),
            nota = "Solo cuenta a quien tiene activas las confirmaciones de lectura en WhatsApp: el numero real suele ser mayor. 'privado' = WhatsApp no revelo el telefono."
        });
    }

    // ===================== Revision de promesas de salud =====================

    private async Task<McpToolResult> EstAprobarRevisionAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (GuidArg(args, "publicacion") is not Guid id) { return Err("Indica 'publicacion' (id; ver estudio_publicaciones con estado Requiere revision)."); }
        if (Bool(args, "confirmar") != true)
        {
            return Err("Esta publicacion se detuvo porque el texto promete resultados de salud y Meta o TikTok pueden sancionar la cuenta. Muestrale el " +
                       "texto al usuario (estudio_pieza trae en la bitacora las frases halladas) y repite con confirmar=true solo si lo aprueba. Para descartarla usa estudio_cancelar_publicacion.");
        }
        var res = await _marketing!.AprobarRevisionAsync(id, ct);
        if (!res.Ok) { return Err(res.Error!); }
        await AuditMarketingAsync(actor, "mcp.estudio.publicacion.aprobar_revision", nameof(MarketingPublication), id, new { }, ct);
        return Ok(new { ok = true, aprobada = true, nota = "Volvio a la cola: sale a la hora programada (o en el proximo ciclo si ya paso)." });
    }
}
