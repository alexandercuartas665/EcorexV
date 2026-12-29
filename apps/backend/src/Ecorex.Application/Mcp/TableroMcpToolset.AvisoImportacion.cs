using System.Text.Json;
using Ecorex.Application.Analisis;
using Ecorex.Application.DataContainers;
using Ecorex.Application.Notifications;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mcp;

/// <summary>
/// AVISO AL TERMINAR UNA IMPORTACION (ADR-0226) y ENLACE PUBLICO DE UN LIBRO en el servidor MCP personal (ADR-0159).
/// Capa delgada sobre <see cref="IImportProcessNotifyService"/> (config en ImportProcess.NotifyJson, mismo modelo que
/// el modal "Al terminar" de la pantalla) y <see cref="IAnalisisCompartirService"/> (Generar/Revocar enlace).
///
/// HACIA AFUERA: un aviso ACTIVO manda mensajes reales despues de cada corrida (grupo/numeros/correo/Telegram) y la
/// prueba los manda YA; generar un enlace publica el libro sin inicio de sesion (y rota el anterior). Por eso
/// guardar un aviso activo, probarlo y generar/revocar el enlace EXIGEN confirmar=true. Permisos: contenedor de datos
/// (View/Edit) para el aviso; el enlace lo genera/revoca solo un administrador (lo valida el servicio). Escrituras
/// auditadas (mcp.contenedor.aviso.*, mcp.analisis.enlace.*). Alcance por token de tenant (sin cross-tenant).
/// </summary>
public sealed partial class TableroMcpToolset
{
    private static readonly HashSet<string> ImportNotifyReadOnly = new(StringComparer.Ordinal) { "ver_aviso_importacion" };

    private static readonly HashSet<string> ImportNotifyToolNames = new(StringComparer.Ordinal)
    {
        "ver_aviso_importacion", "guardar_aviso_importacion", "probar_aviso_importacion"
    };

    private static readonly HashSet<string> BookLinkToolNames = new(StringComparer.Ordinal) { "enlace_publico_libro" };

    private bool HasImportNotify => _importNotify is not null && _dataModel is not null && _dataImport is not null;

    private bool HasBookLink => _analisisShare is not null && _analisis is not null;

    private const string AvisoTokensDoc =
        "Tokens del mensaje: {corrida.resultado} {corrida.insertadas} {corrida.actualizadas} {corrida.eliminadas} " +
        "{corrida.total} {corrida.inicio} {corrida.fin} {corrida.detalle} {proceso.nombre} {contenedor.nombre} " +
        "{libro.nombre} {libro.enlace} y {hoy} / {hoy-N} (fecha del tenant).";

    private static readonly AiToolSpec[] ImportNotifySpecs =
    {
        new("ver_aviso_importacion",
            "Muestra el aviso 'Al terminar' de una programacion de importacion (ADR-0226): si esta activo, cuando avisa " +
            "(siempre / ok / con_cambios / fallo), canal (whatsapp_grupo, whatsapp con plantilla, correo, telegram), " +
            "destinatarios, mensaje y libro cuyo enlace pone {libro.enlace}. Trae ademas las lineas de WhatsApp y los " +
            "libros elegibles (con o sin enlace publico vigente). 'contenedor' y 'programacion' = id o nombre.",
            """{"type":"object","properties":{"contenedor":{"type":"string"},"programacion":{"type":"string","description":"id o nombre de la programacion de importacion"}},"required":["contenedor","programacion"],"additionalProperties":false}"""),
        new("guardar_aviso_importacion",
            "Crea o edita el aviso 'Al terminar' de una programacion de importacion: despues de cada corrida manda un " +
            "mensaje por el canal elegido. Solo cambia lo que envies (el resto se conserva). Canales: whatsapp_grupo " +
            "(texto libre a un grupo de una linea Evolution: 'linea' + 'grupo' JID ...@g.us), whatsapp (plantilla " +
            "APROBADA de la linea a 'usuarios' y/o 'telefonos', con 'variables'), correo ('usuarios' y/o 'correos', " +
            "'asunto') y telegram ('chat_id'). 'cuando': siempre, ok, con_cambios (insertadas+actualizadas > 0) o fallo. " +
            "'libro' (id o nombre) activa {libro.enlace} con su enlace publico vigente (generalo con enlace_publico_libro). " +
            AvisoTokensDoc + " HACIA AFUERA: dejarlo ACTIVO exige confirmar=true. 'quitar'=true borra el aviso.",
            """{"type":"object","properties":{"contenedor":{"type":"string"},"programacion":{"type":"string"},"activo":{"type":"boolean","description":"defecto true"},"cuando":{"type":"string","enum":["siempre","ok","con_cambios","fallo"]},"canal":{"type":"string","enum":["whatsapp_grupo","whatsapp","correo","telegram"]},"linea":{"type":"string","description":"id, nombre de instancia o telefono de la linea de WhatsApp"},"grupo":{"type":"string","description":"whatsapp_grupo: JID del grupo (...@g.us)"},"plantilla":{"type":"string","description":"whatsapp: nombre de la plantilla aprobada"},"idioma":{"type":"string","description":"whatsapp: idioma de la plantilla (ej. es)"},"variables":{"type":"object","additionalProperties":{"type":"string"},"description":"whatsapp: variable de la plantilla -> texto con tokens"},"usuarios":{"type":"array","items":{"type":"string"},"description":"whatsapp/correo: email o nombre de usuarios del tenant"},"telefonos":{"type":"array","items":{"type":"string"},"description":"whatsapp: numeros sueltos (10 digitos que empiezan por 3 = +57)"},"correos":{"type":"array","items":{"type":"string"}},"chat_id":{"type":"string","description":"telegram: id del chat"},"asunto":{"type":"string","description":"correo: asunto con tokens"},"mensaje":{"type":"string","description":"cuerpo con tokens"},"libro":{"type":"string","description":"id o nombre del libro para {libro.enlace}; cadena vacia = ninguno"},"quitar":{"type":"boolean","description":"true = borra el aviso de la programacion"},"confirmar":{"type":"boolean","description":"true cuando el usuario aprobo que el aviso ACTIVO mande mensajes reales"}},"required":["contenedor","programacion"],"additionalProperties":false}"""),
        new("probar_aviso_importacion",
            "Manda YA el aviso guardado de una programacion con datos de ejemplo (3 insertadas, 1 actualizada), sin " +
            "tocar ninguna corrida, para verificar canal, destinatarios y enlace. HACIA AFUERA (mensaje real): exige " +
            "confirmar=true. 'contenedor' y 'programacion' = id o nombre.",
            """{"type":"object","properties":{"contenedor":{"type":"string"},"programacion":{"type":"string"},"confirmar":{"type":"boolean"}},"required":["contenedor","programacion"],"additionalProperties":false}"""),
    };

    private static readonly AiToolSpec[] BookLinkSpecs =
    {
        new("enlace_publico_libro",
            "Enlace PUBLICO de un libro de indicadores (/a/{token}, se ve sin iniciar sesion y muestra los datos en vivo). " +
            "accion=estado (defecto): si tiene enlace vigente, cuando se creo y vence. accion=generar: crea el enlace y " +
            "devuelve la URL UNA sola vez; si ya habia uno lo ROTA (el anterior deja de funcionar). accion=revocar: lo " +
            "apaga y el libro vuelve a compartido en el tenant. generar/revocar: solo administradores y exigen " +
            "confirmar=true. 'expira_dias' opcional (sin el, no vence). 'libro' = id o nombre.",
            """{"type":"object","properties":{"libro":{"type":"string"},"accion":{"type":"string","enum":["estado","generar","revocar"]},"expira_dias":{"type":"integer","minimum":1,"maximum":3650},"confirmar":{"type":"boolean"}},"required":["libro"],"additionalProperties":false}"""),
    };

    // ===================== Aviso al terminar =====================

    private async Task<McpToolResult> ExecuteImportNotifyAsync(string tool, JsonElement args, McpActor actor, CancellationToken ct)
    {
        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        var denied = tool == "ver_aviso_importacion"
            ? NeedContainer(perms, PermissionAction.View, "consultar avisos de importacion")
            : NeedContainer(perms, PermissionAction.Edit, "configurar avisos de importacion");
        if (denied is not null) { return Err(denied); }

        var (detail, error) = await ResolveModelDetailAsync(Str(args, "contenedor"), ct);
        if (error is not null) { return Err(error); }
        var procKey = Str(args, "programacion");
        var (processId, processName) = await ResolveStepProcessAsync(detail!.Id, procKey, ct);
        if (processId is not Guid pid) { return Err($"No encontre la programacion '{procKey}' en el contenedor '{detail.Name}'."); }

        return tool switch
        {
            "ver_aviso_importacion" => await ViewImportNotifyAsync(pid, processName, ct),
            "guardar_aviso_importacion" => await SaveImportNotifyAsync(pid, processName, args, actor, ct),
            "probar_aviso_importacion" => await TestImportNotifyAsync(pid, processName, args, actor, ct),
            _ => Err($"Herramienta desconocida: {tool}")
        };
    }

    private async Task<McpToolResult> ViewImportNotifyAsync(Guid pid, string? processName, CancellationToken ct)
    {
        var cfg = await _importNotify!.GetAsync(pid, ct);
        var libros = await _importNotify.LibrosAsync(ct);
        var lineas = await WaLinesAsync(ct);
        return Ok(new
        {
            programacion = processName,
            aviso = cfg is null ? null : await NotifyViewAsync(cfg, libros, lineas, ct),
            lineas_whatsapp = lineas.Select(l => new { linea_id = l.Id, nombre = l.InstanceName, telefono = l.PhoneNumber, proveedor = l.Provider.ToString() }),
            libros = libros.Select(l => new { libro_id = l.Id, nombre = l.Nombre, tiene_enlace = l.TieneEnlace }),
            tokens = AvisoTokensDoc
        });
    }

    private async Task<McpToolResult> SaveImportNotifyAsync(Guid pid, string? processName, JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (Bool(args, "quitar") == true)
        {
            var e = await _importNotify!.SaveAsync(pid, null, ct);
            if (e is not null) { return Err(e); }
            await AuditImportNotifyAsync(actor, "mcp.contenedor.aviso.quitar", pid, new { programacion = processName }, ct);
            return Ok(new { ok = true, programacion = processName, aviso = (object?)null });
        }

        var actual = await _importNotify!.GetAsync(pid, ct) ?? new ImportNotifyConfig();
        var (cfg, parseError) = await MergeNotifyAsync(actual, args, ct);
        if (parseError is not null) { return Err(parseError); }

        if (cfg!.Activo && Bool(args, "confirmar") != true)
        {
            return Err("Un aviso ACTIVO manda mensajes reales despues de cada corrida (" + CanalTexto(cfg.Canal) +
                       "). Confirma con el usuario y repite con confirmar=true, o guardalo con activo=false.");
        }

        var error = await _importNotify.SaveAsync(pid, cfg, ct);
        if (error is not null) { return Err(error); }
        await AuditImportNotifyAsync(actor, "mcp.contenedor.aviso.guardar", pid,
            new { programacion = processName, cfg.Activo, cuando = cfg.Cuando.ToString(), canal = cfg.Canal.ToString(), cfg.LibroId }, ct);

        var libros = await _importNotify.LibrosAsync(ct);
        var lineas = await WaLinesAsync(ct);
        var sinEnlace = cfg.LibroId is Guid lid && libros.FirstOrDefault(l => l.Id == lid) is { TieneEnlace: false };
        return Ok(new
        {
            ok = true,
            programacion = processName,
            aviso = await NotifyViewAsync(cfg, libros, lineas, ct),
            advertencia = sinEnlace
                ? "El libro no tiene enlace publico vigente con el token guardado: {libro.enlace} saldra vacio. Generalo con enlace_publico_libro (accion=generar)."
                : null
        });
    }

    private async Task<McpToolResult> TestImportNotifyAsync(Guid pid, string? processName, JsonElement args, McpActor actor, CancellationToken ct)
    {
        var cfg = await _importNotify!.GetAsync(pid, ct);
        if (cfg is null) { return Err("La programacion no tiene aviso 'Al terminar'. Crealo con guardar_aviso_importacion."); }
        if (Bool(args, "confirmar") != true)
        {
            return Err("La prueba manda un mensaje REAL por " + CanalTexto(cfg.Canal) + ". Confirma con el usuario y repite con confirmar=true.");
        }

        var r = await _importNotify.SendTestAsync(pid, cfg, ct);
        await AuditImportNotifyAsync(actor, "mcp.contenedor.aviso.probar", pid,
            new { programacion = processName, r.Ok, r.Enviados, r.Fallidos }, ct);
        return r.Ok
            ? Ok(new { ok = true, programacion = processName, enviados = r.Enviados, fallidos = r.Fallidos, detalle = r.Detalle })
            : Err(string.IsNullOrWhiteSpace(r.Detalle) ? "No se pudo enviar la prueba." : r.Detalle);
    }

    /// <summary>Config actual + los campos que trae el MCP (solo lo enviado cambia). Devuelve el error de parseo.</summary>
    private async Task<(ImportNotifyConfig? cfg, string? error)> MergeNotifyAsync(ImportNotifyConfig actual, JsonElement args, CancellationToken ct)
    {
        // Sin 'activo': conserva el actual (un aviso nuevo nace activo, ver ImportNotifyConfig).
        var cfg = actual with { Activo = Bool(args, "activo") ?? actual.Activo };

        if (Str(args, "cuando") is string cuando)
        {
            ImportNotifyCuando? c = cuando.Trim().ToLowerInvariant() switch
            {
                "siempre" => ImportNotifyCuando.Siempre,
                "ok" or "solo_ok" => ImportNotifyCuando.SoloOk,
                "con_cambios" or "solo_con_cambios" or "cambios" => ImportNotifyCuando.SoloConCambios,
                "fallo" or "solo_fallo" or "error" => ImportNotifyCuando.SoloFallo,
                _ => null
            };
            if (c is null) { return (null, "cuando: usa siempre, ok, con_cambios o fallo."); }
            cfg = cfg with { Cuando = c.Value };
        }

        if (Str(args, "canal") is string canal)
        {
            NotifyChannel? ch = canal.Trim().ToLowerInvariant() switch
            {
                "whatsapp_grupo" or "grupo" or "grupo_whatsapp" => NotifyChannel.WhatsAppGrupo,
                "whatsapp" or "plantilla" or "whatsapp_plantilla" => NotifyChannel.WhatsApp,
                "correo" or "email" => NotifyChannel.Correo,
                "telegram" => NotifyChannel.Telegram,
                _ => null
            };
            if (ch is null) { return (null, "canal: usa whatsapp_grupo, whatsapp, correo o telegram."); }
            cfg = cfg with { Canal = ch.Value };
        }

        if (Str(args, "linea") is string linea)
        {
            var id = await ResolveNotifyLineAsync(linea, ct);
            if (id is null) { return (null, $"No encontre la linea de WhatsApp '{linea}' (ver_aviso_importacion lista las lineas)."); }
            cfg = cfg with { LineaId = id };
        }

        if (Str(args, "grupo") is string grupo) { cfg = cfg with { GrupoJid = Blank(grupo) }; }
        if (Str(args, "plantilla") is string plantilla) { cfg = cfg with { Plantilla = Blank(plantilla) }; }
        if (Str(args, "idioma") is string idioma) { cfg = cfg with { Idioma = Blank(idioma) }; }
        if (Str(args, "chat_id") is string chat) { cfg = cfg with { ChatId = Blank(chat) }; }
        if (Str(args, "asunto") is string asunto) { cfg = cfg with { Asunto = Blank(asunto) }; }
        if (Str(args, "mensaje") is string mensaje) { cfg = cfg with { Mensaje = Blank(mensaje) }; }

        if (args.TryGetProperty("telefonos", out _))
        {
            var tels = StrList(args, "telefonos");
            var validos = ImportNotifyRules.NormalizarTelefonos(tels);
            if (tels.Count > 0 && validos.Count < tels.Count) { return (null, "Hay numeros invalidos en 'telefonos' (usa 10 digitos que empiezan por 3, o el numero con indicativo)."); }
            cfg = cfg with { Telefonos = validos.Count == 0 ? null : validos };
        }

        if (args.TryGetProperty("correos", out _))
        {
            var correos = StrList(args, "correos");
            var validos = ImportNotifyRules.NormalizarCorreos(correos);
            if (correos.Count > 0 && validos.Count < correos.Count) { return (null, "Hay correos invalidos en 'correos'."); }
            cfg = cfg with { Correos = validos.Count == 0 ? null : validos };
        }

        if (args.TryGetProperty("usuarios", out _))
        {
            var (ids, userError) = await ResolveTenantUserIdsAsync(StrList(args, "usuarios"), ct);
            if (userError is not null) { return (null, userError); }
            cfg = cfg with { UsuarioIds = ids.Count == 0 ? null : ids };
        }

        if (args.TryGetProperty("variables", out var vars))
        {
            if (vars.ValueKind != JsonValueKind.Object) { return (null, "variables: envia un objeto {variable: texto}."); }
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in vars.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(p.Name)) { map[p.Name.Trim()] = p.Value.GetString() ?? string.Empty; }
            }
            cfg = cfg with { Variables = map.Count == 0 ? null : map };
        }

        if (Str(args, "libro") is string libro)
        {
            if (string.IsNullOrWhiteSpace(libro)) { cfg = cfg with { LibroId = null }; }
            else
            {
                var libros = await _importNotify!.LibrosAsync(ct);
                var hit = Guid.TryParse(libro, out var g)
                    ? libros.FirstOrDefault(l => l.Id == g)
                    : libros.FirstOrDefault(l => string.Equals(l.Nombre, libro.Trim(), StringComparison.OrdinalIgnoreCase))
                      ?? SingleOrNull(libros.Where(l => l.Nombre.Contains(libro.Trim(), StringComparison.OrdinalIgnoreCase)));
                if (hit is null) { return (null, $"No encontre el libro '{libro}' (ver_aviso_importacion lista los libros)."); }
                cfg = cfg with { LibroId = hit.Id };
            }
        }

        if (cfg.Activo && ImportNotifyRules.Validar(cfg) is string invalida) { return (null, invalida); }
        return (cfg, null);
    }

    private async Task<object> NotifyViewAsync(ImportNotifyConfig cfg, IReadOnlyList<ImportNotifyLibroRef> libros,
        IReadOnlyList<WaLineRef> lineas, CancellationToken ct)
    {
        var ids = cfg.UsuarioIds ?? [];
        var usuarios = ids.Count == 0 ? [] : await _db.TenantUsers.AsNoTracking().Where(u => ids.Contains(u.Id))
            .Select(u => u.PlatformUser != null && u.PlatformUser.DisplayName != null ? u.PlatformUser.DisplayName : u.Email)
            .ToListAsync(ct);
        var linea = cfg.LineaId is Guid lid ? lineas.FirstOrDefault(l => l.Id == lid) : null;
        var libro = cfg.LibroId is Guid bid ? libros.FirstOrDefault(l => l.Id == bid) : null;
        return new
        {
            activo = cfg.Activo,
            cuando = cfg.Cuando switch
            {
                ImportNotifyCuando.Siempre => "siempre",
                ImportNotifyCuando.SoloOk => "ok",
                ImportNotifyCuando.SoloConCambios => "con_cambios",
                ImportNotifyCuando.SoloFallo => "fallo",
                _ => cfg.Cuando.ToString()
            },
            canal = cfg.Canal switch
            {
                NotifyChannel.WhatsAppGrupo => "whatsapp_grupo",
                NotifyChannel.WhatsApp => "whatsapp",
                NotifyChannel.Correo => "correo",
                NotifyChannel.Telegram => "telegram",
                _ => cfg.Canal.ToString()
            },
            linea = linea is null ? (cfg.LineaId is null ? null : cfg.LineaId.ToString()) : linea.InstanceName,
            grupo = cfg.GrupoJid,
            plantilla = cfg.Plantilla,
            idioma = cfg.Idioma,
            variables = cfg.Variables,
            usuarios,
            telefonos = cfg.Telefonos,
            correos = cfg.Correos,
            chat_id = cfg.ChatId,
            asunto = cfg.Asunto,
            mensaje = cfg.Mensaje ?? ImportNotifyRules.DefaultMensaje,
            libro = libro is null ? null : new { libro_id = libro.Id, nombre = libro.Nombre, tiene_enlace = libro.TieneEnlace }
        };
    }

    private sealed record WaLineRef(Guid Id, string InstanceName, string? PhoneNumber, WhatsAppProvider Provider);

    private async Task<IReadOnlyList<WaLineRef>> WaLinesAsync(CancellationToken ct)
        => await _db.WhatsAppLines.AsNoTracking().OrderBy(l => l.InstanceName)
            .Select(l => new WaLineRef(l.Id, l.InstanceName, l.PhoneNumber, l.Provider)).ToListAsync(ct);

    /// <summary>Linea por id, nombre de instancia o telefono (solo digitos).</summary>
    private async Task<Guid?> ResolveNotifyLineAsync(string key, CancellationToken ct)
    {
        var lineas = await WaLinesAsync(ct);
        if (Guid.TryParse(key, out var g)) { return lineas.FirstOrDefault(l => l.Id == g)?.Id; }
        var k = key.Trim();
        var digits = new string(k.Where(char.IsAsciiDigit).ToArray());
        return lineas.FirstOrDefault(l => string.Equals(l.InstanceName, k, StringComparison.OrdinalIgnoreCase))?.Id
            ?? (digits.Length >= 7
                ? SingleOrNull(lineas.Where(l => l.PhoneNumber is not null && new string(l.PhoneNumber.Where(char.IsAsciiDigit).ToArray()).EndsWith(digits, StringComparison.Ordinal)))?.Id
                : null)
            ?? SingleOrNull(lineas.Where(l => l.InstanceName.Contains(k, StringComparison.OrdinalIgnoreCase)))?.Id;
    }

    /// <summary>TenantUserIds (lo que guarda el aviso) a partir de email o nombre.</summary>
    private async Task<(List<Guid> ids, string? error)> ResolveTenantUserIdsAsync(IReadOnlyList<string> keys, CancellationToken ct)
    {
        var result = new List<Guid>();
        if (keys.Count == 0) { return (result, null); }
        var users = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.Status == PlatformUserStatus.Active && u.ExternalPortal == null)
            .Select(u => new { u.Id, u.Email, Name = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
            .ToListAsync(ct);
        foreach (var raw in keys)
        {
            var k = raw.Trim();
            var hit = users.FirstOrDefault(u => string.Equals(u.Email, k, StringComparison.OrdinalIgnoreCase))
                ?? users.FirstOrDefault(u => string.Equals(u.Name, k, StringComparison.OrdinalIgnoreCase))
                ?? SingleOrNull(users.Where(u => (u.Name ?? string.Empty).Contains(k, StringComparison.OrdinalIgnoreCase)));
            if (hit is null) { return (result, $"No encontre el usuario '{k}'. Usa listar_usuarios."); }
            if (!result.Contains(hit.Id)) { result.Add(hit.Id); }
        }
        return (result, null);
    }

    private static string CanalTexto(NotifyChannel c) => c switch
    {
        NotifyChannel.WhatsAppGrupo => "grupo de WhatsApp",
        NotifyChannel.WhatsApp => "WhatsApp (plantilla)",
        NotifyChannel.Correo => "correo",
        NotifyChannel.Telegram => "Telegram",
        _ => c.ToString()
    };

    private static string? Blank(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private async Task AuditImportNotifyAsync(McpActor actor, string action, Guid? entityId, object data, CancellationToken ct)
    {
        if (_audit is null) { return; }
        _audit.Write(actor.PlatformUserId, action, "ImportProcess", entityId, previousValue: null, newValue: data,
            tenantId: actor.TenantId, reason: "mcp-contenedores");
        await _db.SaveChangesAsync(ct);
    }

    // ===================== Enlace publico del libro =====================

    private async Task<McpToolResult> ExecuteBookLinkAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        if (!perms.Can(AnalisisModule, PermissionAction.View)) { return Err("Tu usuario no tiene permiso para ver libros de indicadores."); }

        var analisisActor = new AnalisisActor(actor.PlatformUserId, perms.Unrestricted);
        var (libro, error) = await ResolveBookAsync(Str(args, "libro"), analisisActor, ct);
        if (error is not null) { return Err(error); }

        var accion = (Str(args, "accion") ?? "estado").Trim().ToLowerInvariant();
        if (accion == "estado")
        {
            var estado = await _analisisShare!.EstadoAsync(libro!.Id, analisisActor, ct);
            if (estado is null) { return Err("Solo el dueno del libro o un administrador puede ver como esta compartido."); }
            return Ok(new
            {
                libro = libro.Nombre,
                libro_id = libro.Id,
                visibilidad = estado.Visibilidad.ToString(),
                enlace_activo = estado.EnlaceActivo,
                creado = estado.EnlaceCreado,
                vence = estado.EnlaceExpira,
                aviso = estado.EnlaceActivo
                    ? "La URL solo se muestra al generarla. Para usarla en un aviso pon {libro.enlace} (lo resuelve el sistema)."
                    : "Sin enlace publico vigente: generalo con accion=generar."
            });
        }

        if (accion is not ("generar" or "revocar")) { return Err("accion: usa estado, generar o revocar."); }
        if (Bool(args, "confirmar") != true)
        {
            return Err(accion == "generar"
                ? "Generar publica el libro: cualquiera con la URL lo ve sin iniciar sesion, y si ya habia un enlace el anterior deja de funcionar. Confirma con el usuario y repite con confirmar=true."
                : "Revocar apaga el enlace publico: quien lo tenga deja de ver el libro y los avisos con {libro.enlace} saldran sin enlace. Confirma con el usuario y repite con confirmar=true.");
        }

        if (accion == "revocar")
        {
            var r = await _analisisShare!.RevocarEnlaceAsync(libro!.Id, analisisActor, ct);
            if (!r.Ok) { return Err(r.Error ?? "No se pudo revocar el enlace."); }
            await AuditBookLinkAsync(actor, "mcp.analisis.enlace.revocar", libro.Id, new { libro = libro.Nombre }, ct);
            return Ok(new { ok = true, libro = libro.Nombre, enlace_activo = false });
        }

        DateTimeOffset? expira = Int(args, "expira_dias") is int dias and > 0 ? DateTimeOffset.UtcNow.AddDays(dias) : null;
        var nuevo = await _analisisShare!.GenerarEnlaceAsync(libro!.Id, expira, analisisActor, permiteRegistros: false, ct);
        if (!nuevo.Ok || string.IsNullOrWhiteSpace(nuevo.Token)) { return Err(nuevo.Error ?? "No se pudo generar el enlace."); }
        await AuditBookLinkAsync(actor, "mcp.analisis.enlace.generar", libro.Id, new { libro = libro.Nombre, vence = expira }, ct);
        var ruta = "/a/" + Uri.EscapeDataString(nuevo.Token);
        var url = _links?.ToAbsoluteUrl(ruta);
        return Ok(new
        {
            ok = true,
            libro = libro.Nombre,
            url = url ?? ruta,
            vence = expira,
            aviso = "La URL se muestra UNA sola vez. Si la rotas o revocas, la anterior deja de funcionar. En un aviso usa {libro.enlace}: siempre pone la vigente."
        });
    }

    private async Task AuditBookLinkAsync(McpActor actor, string action, Guid libroId, object data, CancellationToken ct)
    {
        if (_audit is null) { return; }
        _audit.Write(actor.PlatformUserId, action, "AnalisisLibro", libroId, previousValue: null, newValue: data,
            tenantId: actor.TenantId, reason: "mcp-analisis");
        await _db.SaveChangesAsync(ct);
    }
}
