using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Gestor.TemplateAgent;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mcp;

/// <summary>
/// MARKETING en el servidor MCP personal (ADR-0214), parte 2: PLANTILLAS DE CORREO y PLANTILLAS WHATSAPP. No duplica
/// logica: delega en los toolsets del agente de plantillas (ADR-0175, <see cref="ITemplateAgentToolset"/>) para leer,
/// verificar, guardar, someter a Meta y enviar pruebas, y en <see cref="IEmailTemplateService"/> /
/// <see cref="IWhatsAppTemplateService"/> para listar, archivar, importar y probar.
///
/// GUARDAS: una plantilla de correo que no pasa la verificacion (p.ej. sin {enlace_baja}) NO se guarda. Someter a Meta
/// (crea la plantilla en la WABA real) y las pruebas (mensaje/correo real) exigen confirmar=true; la prueba de correo
/// va SOLO al correo del propio usuario. Editar una plantilla de correo que usa un motor ENCENDIDO exige confirmar=true.
/// Archivar una plantilla que usa algun motor exige confirmar=true.
///
/// PERMISOS: "plantillas-correo" y "plantillas-whatsapp" (View/Create/Edit/Delete).
/// </summary>
public sealed partial class TableroMcpToolset
{
    private const string MailTemplatesModuleKey = "plantillas-correo";

    /// <summary>ADR-0228: como entra una imagen nueva a la galeria desde el MCP (la IA no puede mandar archivos).</summary>
    private const string SubirImagenesHint =
        "Para agregar una imagen a la galeria: si el usuario la tiene en su equipo o te la pego en el chat, " +
        "solicitar_subida(destino=galeria_plantillas) y luego estado_subida; si ya esta en ECOREX (adjunto de tarea, " +
        "WhatsApp, Estudio) o en una URL https, copiar_a_galeria(destino=galeria_plantillas). Nunca la pidas en base64.";
    private const string WaTemplatesModuleKey = "plantillas-whatsapp";

    private ITemplateAgentToolset? TemplateAgentFor(TemplateAgentKind kind) => _templateAgents?.FirstOrDefault(t => t.Kind == kind);

    private bool HasMailTemplates => _mailTemplates is not null && TemplateAgentFor(TemplateAgentKind.Email) is not null;

    private bool HasWaTemplates => _waTemplates is not null && TemplateAgentFor(TemplateAgentKind.WhatsApp) is not null;

    private static readonly HashSet<string> MailTplToolNames = new(StringComparer.Ordinal)
    {
        "listar_plantillas_correo", "ver_plantilla_correo", "recursos_plantilla_correo", "verificar_plantilla_correo",
        "vista_previa_plantilla_correo", "crear_plantilla_correo", "editar_plantilla_correo", "prueba_plantilla_correo",
        "archivar_plantilla_correo"
    };

    private static readonly HashSet<string> MailTplReadOnly = new(StringComparer.Ordinal)
    {
        "listar_plantillas_correo", "ver_plantilla_correo", "recursos_plantilla_correo", "verificar_plantilla_correo",
        "vista_previa_plantilla_correo"
    };

    private static readonly HashSet<string> MailTplDestructive = new(StringComparer.Ordinal) { "archivar_plantilla_correo" };

    private static readonly HashSet<string> WaTplToolNames = new(StringComparer.Ordinal)
    {
        "listar_plantillas_whatsapp", "ver_plantilla_whatsapp", "contexto_plantillas_whatsapp", "verificar_plantilla_whatsapp",
        "crear_plantilla_whatsapp", "editar_plantilla_whatsapp", "someter_plantilla_whatsapp", "estado_meta_plantilla_whatsapp",
        "importar_plantillas_whatsapp", "prueba_plantilla_whatsapp", "restaurar_plantilla_whatsapp", "archivar_plantilla_whatsapp"
    };

    private static readonly HashSet<string> WaTplReadOnly = new(StringComparer.Ordinal)
    {
        "listar_plantillas_whatsapp", "ver_plantilla_whatsapp", "contexto_plantillas_whatsapp", "verificar_plantilla_whatsapp"
    };

    private static readonly HashSet<string> WaTplDestructive = new(StringComparer.Ordinal) { "archivar_plantilla_whatsapp" };

    private const string MkMailProp = """ "plantilla":{"type":"string","description":"id o nombre de la plantilla de correo (listar_plantillas_correo)"} """;

    private const string MkWaProp = """ "plantilla":{"type":"string","description":"id o nombre de la plantilla WhatsApp (listar_plantillas_whatsapp); si hay varios idiomas usa el id"} """;

    private const string MkMailContent = """ "asunto":{"type":"string","description":"asunto con variables {nombre} {empresa}..."},"preheader":{"type":"string","description":"texto corto que el buzon muestra junto al asunto (opcional)"},"cuerpo_html":{"type":"string","description":"HTML del correo; DEBE llevar {enlace_baja}"},"estilo":{"type":"string","description":"clave de estilo de diseno (recursos_plantilla_correo)"} """;

    private const string MkWaDraft = """ "idioma":{"type":"string","description":"es, es_CO, en_US... (defecto es)"},"categoria":{"type":"string","enum":["Utility","Marketing"]},"encabezado":{"type":"string","description":"encabezado de TEXTO opcional (max 60, sin variables)"},"cuerpo":{"type":"string","description":"cuerpo con variables {{nombre_variable}} (max 1024)"},"pie":{"type":"string","description":"pie opcional (max 60, sin variables)"},"imagen_url":{"type":"string","description":"encabezado de IMAGEN: URL https JPG/PNG de la galeria (contexto_plantillas_whatsapp); cadena vacia la quita"},"botones":{"type":"array","description":"max 10; omitelo para conservar los actuales; lista vacia los quita","items":{"type":"object","properties":{"tipo":{"type":"string","enum":["respuesta_rapida","sitio_web","llamar"]},"texto":{"type":"string","description":"max 25, sin variables"},"url":{"type":"string","description":"solo sitio_web: https fija"},"telefono":{"type":"string","description":"solo llamar: +57..."}},"required":["tipo","texto"]}},"variables":{"type":"array","items":{"type":"object","properties":{"token":{"type":"string"},"ejemplo":{"type":"string"}},"required":["token","ejemplo"]},"description":"cada {{variable}} del cuerpo con un ejemplo realista (Meta lo exige)"},"linea":{"type":"string","description":"id o nombre de la linea; obligatorio si hay varias"} """;

    private static readonly AiToolSpec[] MailTplSpecs =
    {
        new("listar_plantillas_correo",
            "Lista las plantillas de correo: id, nombre, asunto, activa, estilo y cuantos pasos de motor la usan.",
            Obj(""" "incluir_inactivas":{"type":"boolean","description":"defecto false"} """)),
        new("ver_plantilla_correo",
            "Lee una plantilla de correo completa (asunto y HTML).",
            Obj(MkMailProp, "plantilla")),
        new("recursos_plantilla_correo",
            "Lo necesario para redactar un correo: variables ({nombre} {empresa} {cargo} {ciudad} {correo} {vendedor} " +
            "{telefono} {sector} {firma} {enlace_baja}), la marca de la empresa (logo, colores, pie), las imagenes de la " +
            "galeria y los estilos de diseno.",
            """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("verificar_plantilla_correo",
            "Verifica una plantilla guardada ('plantilla') o un borrador (asunto + cuerpo_html): errores (bloquean, p.ej. " +
            "falta {enlace_baja}) y advertencias de entregabilidad.",
            Obj(MkMailProp + "," + MkMailContent)),
        new("vista_previa_plantilla_correo",
            "Renderiza una plantilla guardada o un borrador con datos de ejemplo (asunto y HTML finales) sin enviar nada.",
            Obj(MkMailProp + "," + MkMailContent)),
        new("crear_plantilla_correo",
            "Crea una plantilla de correo ACTIVA. Se verifica antes: si tiene errores (p.ej. sin {enlace_baja}) NO se " +
            "guarda y se explican. Devuelve 'template_id'.",
            Obj(""" "nombre":{"type":"string"},""" + MkMailContent, "nombre", "asunto", "cuerpo_html")),
        new("editar_plantilla_correo",
            "Edita una plantilla de correo: lo que no envies se conserva. 'activa' la activa/desactiva. Si la usa un motor " +
            "ENCENDIDO, el cambio llega a envios reales: exige confirmar=true. Se verifica antes de guardar.",
            Obj(MkMailProp + "," + """ "nombre":{"type":"string"},"activa":{"type":"boolean"},""" + MkMailContent + "," + MkConfirmarCambio, "plantilla")),
        new("prueba_plantilla_correo",
            "Envia la plantilla con datos de ejemplo SOLO al correo de tu propio usuario (asunto con [PRUEBA]). Exige " +
            "confirmar=true.",
            Obj(MkMailProp + "," + """ "confirmar":{"type":"boolean","description":"true para enviar la prueba"} """, "plantilla", "confirmar")),
        new("archivar_plantilla_correo",
            "Archiva (desactiva y oculta) una plantilla de correo. Si algun motor de acciones la usa, sus pasos dejaran de " +
            "enviar: en ese caso exige confirmar=true.",
            Obj(MkMailProp + "," + """ "confirmar":{"type":"boolean"} """, "plantilla")),
    };

    private static readonly AiToolSpec[] WaTplSpecs =
    {
        new("listar_plantillas_whatsapp",
            "Lista las plantillas WhatsApp (HSM): id, nombre, idioma, categoria, estado (Draft/Submitted/Approved/Rejected...), " +
            "linea, motivo de rechazo y variables.",
            Obj(""" "incluir_archivadas":{"type":"boolean","description":"defecto false"} """)),
        new("ver_plantilla_whatsapp",
            "Lee una plantilla WhatsApp completa (cuerpo, variables, botones, encabezado, estado, si es editable) con su " +
            "verificacion contra las reglas de Meta y vista previa.",
            Obj(MkWaProp, "plantilla")),
        new("contexto_plantillas_whatsapp",
            "Lineas WhatsApp (proveedor, estado, si someten a Meta), variables que el motor llena solo, imagenes de la " +
            "galeria y reglas clave de Meta. Usala antes de crear una plantilla.",
            """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("verificar_plantilla_whatsapp",
            "Verifica contra las reglas de Meta una plantilla guardada ('plantilla') o un borrador (nombre, categoria, " +
            "cuerpo, variables...). Devuelve errores, advertencias y vista previa.",
            Obj(MkWaProp + "," + """ "nombre":{"type":"string"},""" + MkWaDraft)),
        new("crear_plantilla_whatsapp",
            "Guarda un BORRADOR de plantilla WhatsApp (no la envia a Meta). 'nombre' en snake_case minusculas. Devuelve " +
            "'template_id' y la verificacion. Para que Meta la revise: someter_plantilla_whatsapp.",
            Obj(""" "nombre":{"type":"string","description":"nombre tecnico snake_case en minusculas"},""" + MkWaDraft, "nombre", "categoria", "cuerpo", "variables")),
        new("editar_plantilla_whatsapp",
            "Edita un borrador (o una rechazada) de plantilla WhatsApp: lo que no envies se conserva. Las aprobadas o en " +
            "revision no se editan (crea otra).",
            Obj(MkWaProp + "," + """ "nombre":{"type":"string"},""" + MkWaDraft, "plantilla")),
        new("someter_plantilla_whatsapp",
            "Somete la plantilla a revision de Meta (en lineas YCloud la CREA en la WABA real de la empresa; irreversible). " +
            "Se niega si la verificacion tiene errores. Exige confirmar=true.",
            Obj(MkWaProp + "," + """ "confirmar":{"type":"boolean","description":"true SOLO despues de que el usuario aprobo someterla"} """, "plantilla", "confirmar")),
        new("estado_meta_plantilla_whatsapp",
            "Consulta YA el estado de aprobacion en Meta (el sistema lo revisa solo cada 10 minutos) y lo actualiza.",
            Obj(MkWaProp, "plantilla")),
        new("importar_plantillas_whatsapp",
            "Importa (o actualiza) las plantillas que ya existen en la WABA de una linea YCloud.",
            Obj(""" "linea":{"type":"string","description":"id o nombre de la linea YCloud"} """, "linea")),
        new("prueba_plantilla_whatsapp",
            "Envia la plantilla (debe estar APROBADA en YCloud) a UN telefono de prueba. Mensaje real: exige confirmar=true.",
            Obj(MkWaProp + "," + """ "telefono":{"type":"string","description":"telefono destino (10 digitos o +57...)"},"valores":{"type":"array","items":{"type":"string"},"description":"valor de cada variable en orden (defecto: los ejemplos)"},"confirmar":{"type":"boolean"} """, "plantilla", "telefono", "confirmar")),
        new("restaurar_plantilla_whatsapp",
            "Restaura una plantilla WhatsApp archivada.",
            Obj(MkWaProp, "plantilla")),
        new("archivar_plantilla_whatsapp",
            "Archiva una plantilla WhatsApp (deja de ofrecerse y los pasos que la usan dejan de enviar). Si algun motor la " +
            "usa, exige confirmar=true.",
            Obj(MkWaProp + "," + """ "confirmar":{"type":"boolean"} """, "plantilla")),
    };

    private async Task<McpToolResult> ExecuteTemplatesAsync(string tool, JsonElement args, McpActor actor, CancellationToken ct)
    {
        var mail = MailTplToolNames.Contains(tool);
        if (mail ? !HasMailTemplates : !HasWaTemplates) { return Err("Las plantillas no estan disponibles."); }

        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        var key = mail ? MailTemplatesModuleKey : WaTemplatesModuleKey;
        var (action, what) = tool switch
        {
            _ when MailTplReadOnly.Contains(tool) || WaTplReadOnly.Contains(tool) => (PermissionAction.View, "consultar plantillas"),
            "crear_plantilla_correo" or "crear_plantilla_whatsapp" or "importar_plantillas_whatsapp" => (PermissionAction.Create, "crear plantillas"),
            "archivar_plantilla_correo" or "archivar_plantilla_whatsapp" => (PermissionAction.Delete, "archivar plantillas"),
            _ => (PermissionAction.Edit, "editar plantillas")
        };
        if (!perms.Can(key, action)) { return Err($"Tu usuario no tiene permiso para {what} ({key})."); }

        return tool switch
        {
            "listar_plantillas_correo" => await ListMailTemplatesAsync(args, ct),
            "ver_plantilla_correo" => await WithMailTemplateAsync(args, ct, (id, _) => RunAgentAsync(TemplateAgentKind.Email, "get_template", id, "{}", actor, ct)),
            "recursos_plantilla_correo" => await MailResourcesAsync(actor, ct),
            "verificar_plantilla_correo" => await VerifyMailAsync(args, actor, ct),
            "vista_previa_plantilla_correo" => await PreviewMailAsync(args, ct),
            "crear_plantilla_correo" => await SaveMailAsync(args, actor, create: true, ct),
            "editar_plantilla_correo" => await SaveMailAsync(args, actor, create: false, ct),
            "prueba_plantilla_correo" => await TestMailAsync(args, actor, ct),
            "archivar_plantilla_correo" => await ArchiveMailAsync(args, actor, ct),
            "listar_plantillas_whatsapp" => await ListWaTemplatesAsync(args, ct),
            "ver_plantilla_whatsapp" => await ViewWaAsync(args, actor, ct),
            "contexto_plantillas_whatsapp" => await WaContextAsync(actor, ct),
            "verificar_plantilla_whatsapp" => await VerifyWaAsync(args, actor, ct),
            "crear_plantilla_whatsapp" => await SaveWaAsync(args, actor, create: true, ct),
            "editar_plantilla_whatsapp" => await SaveWaAsync(args, actor, create: false, ct),
            "someter_plantilla_whatsapp" => await SubmitWaAsync(args, actor, ct),
            "estado_meta_plantilla_whatsapp" => await WithWaTemplateAsync(args, ct, (id, _) => RunAgentAsync(TemplateAgentKind.WhatsApp, "check_meta_status", id, "{}", actor, ct)),
            "importar_plantillas_whatsapp" => await ImportWaAsync(args, ct),
            "prueba_plantilla_whatsapp" => await TestWaAsync(args, actor, ct),
            "restaurar_plantilla_whatsapp" => await SetWaActiveAsync(args, actor, true, ct),
            "archivar_plantilla_whatsapp" => await SetWaActiveAsync(args, actor, false, ct),
            _ => Err($"Herramienta desconocida: {tool}")
        };
    }

    // ===================== Correo =====================

    private async Task<McpToolResult> ListMailTemplatesAsync(JsonElement args, CancellationToken ct)
    {
        var list = await _mailTemplates!.ListAsync(soloActivas: Bool(args, "incluir_inactivas") != true, ct);
        var usage = await _db.ContactWorkflowSchedules.AsNoTracking()
            .Where(h => h.TemplateId != null)
            .GroupBy(h => h.TemplateId!)
            .Select(g => new { g.Key, N = g.Count() })
            .ToListAsync(ct);
        var byId = usage.ToDictionary(u => u.Key, u => u.N, StringComparer.OrdinalIgnoreCase);
        return Ok(new
        {
            plantillas = list.Select(t => new
            {
                plantilla_id = t.Id,
                nombre = t.Nombre,
                asunto = t.Asunto,
                activa = t.Activa,
                estilo = t.Estilo,
                actualizada = t.UpdatedAt,
                ventanas_de_motor_que_la_usan = byId.TryGetValue(t.Id.ToString(), out var n) ? n : 0
            })
        });
    }

    private async Task<McpToolResult> MailResourcesAsync(McpActor actor, CancellationToken ct)
    {
        var vars = await RunAgentRawAsync(TemplateAgentKind.Email, "list_variables", null, "{}", actor, ct);
        var imgs = await RunAgentRawAsync(TemplateAgentKind.Email, "list_images", null, "{}", actor, ct);
        var node = new JsonObject
        {
            ["variables"] = vars.Node?["variables"]?.DeepClone(),
            ["marca"] = vars.Node?["marca"]?.DeepClone(),
            ["imagenes"] = imgs.Node?["images"]?.DeepClone(),
            ["nota_imagenes"] = imgs.Node?["note"]?.DeepClone(),
            ["subir_imagenes"] = HasMedios ? SubirImagenesHint : null,
            ["estilos"] = new JsonArray(EmailDesignStyles.All.Select(s => (JsonNode)new JsonObject
            {
                ["clave"] = s.Key,
                ["nombre"] = s.Nombre,
                ["descripcion"] = s.Descripcion
            }).ToArray()),
            ["reglas"] = "Todo correo de marketing DEBE llevar {enlace_baja}. {firma} es HTML de la firma del vendedor. " +
                         "Usa tablas y estilos en linea (los buzones ignoran CSS externo)."
        };
        return Ok(node);
    }

    private async Task<McpToolResult> VerifyMailAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (Str(args, "plantilla") is { } key && Str(args, "asunto") is null && Str(args, "cuerpo_html") is null)
        {
            var (t, err) = await ResolveMailAnyAsync(key, ct);
            if (err is not null) { return Err(err); }
            return await RunAgentAsync(TemplateAgentKind.Email, "verify_email", t!.Id, "{}", actor, ct);
        }
        var asunto = Str(args, "asunto");
        var cuerpo = Str(args, "cuerpo_html");
        if (asunto is null || cuerpo is null) { return Err("Pasa 'plantilla' o 'asunto' y 'cuerpo_html'."); }
        var v = EmailTemplateVerifier.Verify(asunto, EmailTemplateAgentToolset.WithPreheader(cuerpo, Str(args, "preheader")));
        return Ok(new { errors = v.Errors, warnings = v.Warnings, issues = v.Issues });
    }

    private async Task<McpToolResult> PreviewMailAsync(JsonElement args, CancellationToken ct)
    {
        string asunto, cuerpo;
        if (Str(args, "plantilla") is { } key && Str(args, "cuerpo_html") is null)
        {
            var (t, err) = await ResolveMailAnyAsync(key, ct);
            if (err is not null) { return Err(err); }
            asunto = t!.Asunto;
            cuerpo = t.CuerpoHtml;
        }
        else
        {
            asunto = Str(args, "asunto") ?? string.Empty;
            cuerpo = Str(args, "cuerpo_html") ?? string.Empty;
            if (cuerpo.Length == 0) { return Err("Pasa 'plantilla' o 'cuerpo_html'."); }
            cuerpo = EmailTemplateAgentToolset.WithPreheader(cuerpo, Str(args, "preheader"));
        }
        var sample = EmailTemplateService.SampleFields;
        var v = EmailTemplateVerifier.Verify(asunto, cuerpo);
        return Ok(new
        {
            asunto = EmailTemplateService.RenderTemplate(asunto, sample, htmlEscapeValues: false),
            html = EmailTemplateService.RenderTemplate(cuerpo, sample, htmlEscapeValues: true),
            datos_de_ejemplo = sample,
            verificacion = new { errores = v.Errors, advertencias = v.Warnings }
        });
    }

    private async Task<McpToolResult> SaveMailAsync(JsonElement args, McpActor actor, bool create, CancellationToken ct)
    {
        EmailTemplateDto? current = null;
        if (!create)
        {
            var (t, err) = await ResolveMailAnyAsync(Str(args, "plantilla"), ct);
            if (err is not null) { return Err(err); }
            current = t;
        }
        var contentKeys = new[] { "nombre", "asunto", "cuerpo_html", "preheader", "estilo" };
        var touchesContent = create || contentKeys.Any(k => args.TryGetProperty(k, out _));
        var activa = Bool(args, "activa");
        if (!create && !touchesContent && activa is null) { return Err("No hay nada que cambiar."); }

        if (current is not null)
        {
            var live = await MailTemplateUsageAsync(current.Id, onlyActive: true, ct);
            if (live.Count > 0 && (touchesContent || activa == false) && Bool(args, "confirmar") != true)
            {
                return Err($"La plantilla '{current.Nombre}' la usan motores ENCENDIDOS ({string.Join(", ", live)}): el cambio aplica ya a " +
                           "envios reales. Repite con confirmar=true si el usuario lo aprueba.");
            }
        }

        Guid id;
        string? agentJson = null;
        if (touchesContent)
        {
            var asunto = Str(args, "asunto") ?? current?.Asunto;
            var cuerpo = Str(args, "cuerpo_html") ?? current?.CuerpoHtml;
            if (string.IsNullOrWhiteSpace(asunto) || string.IsNullOrWhiteSpace(cuerpo)) { return Err("Faltan 'asunto' y 'cuerpo_html'."); }
            var v = EmailTemplateVerifier.Verify(asunto, EmailTemplateAgentToolset.WithPreheader(cuerpo, Str(args, "preheader")));
            if (v.Errors > 0)
            {
                return Err("No se guardo: la verificacion tiene errores.\n" + v.ErrorDetail().Trim() + "\nCorrigelos (verificar_plantilla_correo).");
            }
            var body = new JsonObject { ["asunto"] = asunto, ["cuerpo_html"] = cuerpo };
            if (Str(args, "nombre") is { } nombre) { body["nombre"] = nombre; }
            if (Str(args, "preheader") is { } pre) { body["preheader"] = pre; }
            if (Str(args, "estilo") is { } estilo) { body["estilo"] = estilo; }
            var r = await RunAgentRawAsync(TemplateAgentKind.Email, "save_template", current?.Id, body.ToJsonString(), actor, ct);
            if (!r.Ok || r.TemplateId is not Guid saved) { return new McpToolResult(r.Json, true); }
            id = saved;
            agentJson = r.Json;
        }
        else
        {
            id = current!.Id;
        }

        if (activa is bool a)
        {
            var now = await _mailTemplates!.GetAsync(id, ct);
            if (now is null) { return Err("La plantilla ya no existe."); }
            var upd = await _mailTemplates.UpdateAsync(id, new SaveEmailTemplateRequest(now.Nombre, now.Asunto, now.CuerpoHtml, a, now.Estilo), ct);
            if (upd is null) { return Err("No se pudo cambiar el estado de la plantilla."); }
        }

        await AuditMarketingAsync(actor, create ? "mcp.marketing.correo.crear" : "mcp.marketing.correo.editar", nameof(EmailTemplate), id,
            new { contenido = touchesContent, activa }, ct);
        var final = await _mailTemplates!.GetAsync(id, ct);
        var check = final is null ? null : EmailTemplateVerifier.Verify(final.Asunto, final.CuerpoHtml);
        return Ok(new
        {
            template_id = id,
            nombre = final?.Nombre,
            activa = final?.Activa,
            guardada = true,
            verificacion = check is null ? null : new { errores = check.Errors, advertencias = check.Warnings, detalle = check.Issues },
            agente = agentJson is null ? null : JsonNode.Parse(agentJson)
        });
    }

    private async Task<McpToolResult> TestMailAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (Bool(args, "confirmar") != true) { return Err("La prueba envia un correo real a tu usuario: repite con confirmar=true."); }
        var (t, err) = await ResolveMailAnyAsync(Str(args, "plantilla"), ct);
        if (err is not null) { return Err(err); }
        var r = await RunAgentAsync(TemplateAgentKind.Email, "send_test", t!.Id, "{}", actor, ct);
        if (!r.IsError) { await AuditMarketingAsync(actor, "mcp.marketing.correo.prueba", nameof(EmailTemplate), t.Id, new { t.Nombre }, ct); }
        return r;
    }

    private async Task<McpToolResult> ArchiveMailAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (t, err) = await ResolveMailAnyAsync(Str(args, "plantilla"), ct);
        if (err is not null) { return Err(err); }
        var used = await MailTemplateUsageAsync(t!.Id, onlyActive: false, ct);
        if (used.Count > 0 && Bool(args, "confirmar") != true)
        {
            return Err($"La plantilla '{t.Nombre}' la usan los motores: {string.Join(", ", used)}. Sus pasos de correo dejaran de " +
                       "enviar. Repite con confirmar=true si el usuario lo aprueba.");
        }
        if (!await _mailTemplates!.DeleteAsync(t.Id, ct)) { return Err("No se pudo archivar la plantilla."); }
        await AuditMarketingAsync(actor, "mcp.marketing.correo.archivar", nameof(EmailTemplate), t.Id, new { t.Nombre, motores = used.Count }, ct);
        return Ok(new { archivada = true, plantilla = t.Nombre, motores_afectados = used });
    }

    private async Task<(EmailTemplateDto? Template, string? Error)> ResolveMailAnyAsync(string? key, CancellationToken ct)
    {
        if (key is null) { return (null, "Falta 'plantilla' (id o nombre; listar_plantillas_correo)."); }
        var all = await _mailTemplates!.ListAsync(soloActivas: false, ct);
        var hits = Guid.TryParse(key, out var id)
            ? all.Where(t => t.Id == id).ToList()
            : all.Where(t => string.Equals(t.Nombre.Trim(), key.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        return hits.Count switch
        {
            1 => (hits[0], null),
            0 => (null, $"No existe la plantilla de correo '{key}'."),
            _ => (null, $"Hay varias plantillas de correo llamadas '{key}': usa el id.")
        };
    }

    private async Task<McpToolResult> WithMailTemplateAsync(JsonElement args, CancellationToken ct, Func<Guid, EmailTemplateDto, Task<McpToolResult>> run)
    {
        var (t, err) = await ResolveMailAnyAsync(Str(args, "plantilla"), ct);
        return err is not null ? Err(err) : await run(t!.Id, t);
    }

    /// <summary>Nombres de los motores de acciones que usan la plantilla de correo (las ventanas guardan su id como texto).</summary>
    private async Task<List<string>> MailTemplateUsageAsync(Guid id, bool onlyActive, CancellationToken ct)
    {
        var idText = id.ToString();
        var q = _db.ContactWorkflows.AsNoTracking()
            .Where(w => w.Steps.Any(s => s.StepType == ContactWorkflowStepType.Email && s.Schedules.Any(h => h.TemplateId == idText)));
        if (onlyActive) { q = q.Where(w => w.Activo); }
        return await q.Select(w => w.Nombre).ToListAsync(ct);
    }

    // ===================== WhatsApp =====================

    private async Task<McpToolResult> ListWaTemplatesAsync(JsonElement args, CancellationToken ct)
    {
        var list = await _waTemplates!.ListAsync(includeInactive: Bool(args, "incluir_archivadas") == true, ct);
        return Ok(new
        {
            plantillas = list.Select(t => new
            {
                plantilla_id = t.Id,
                nombre = t.Name,
                idioma = t.Language,
                categoria = t.Category.ToString(),
                estado = t.Status.ToString(),
                aprobada = t.Status == WhatsAppTemplateStatus.Approved,
                linea_id = t.WhatsAppLineId,
                linea = t.WhatsAppLineName,
                proveedor = t.Provider?.ToString(),
                motivo_rechazo = t.RejectionReason,
                activa = t.IsActive,
                editable = WhatsAppTemplateCalculations.CanEdit(t.Status) || t.Provider == WhatsAppProvider.Evolution,
                variables = t.Variables.Select(v => v.Token)
            })
        });
    }

    private async Task<McpToolResult> ViewWaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (t, err) = await ResolveWaAsync(Str(args, "plantilla"), ct);
        if (err is not null) { return Err(err); }
        var get = await RunAgentRawAsync(TemplateAgentKind.WhatsApp, "get_whatsapp_template", t!.Id, "{}", actor, ct);
        if (!get.Ok || get.Node is null) { return new McpToolResult(get.Json, true); }
        var verify = await RunAgentRawAsync(TemplateAgentKind.WhatsApp, "verify_whatsapp", t.Id, "{}", actor, ct);
        get.Node["verificacion"] = verify.Node?.DeepClone();
        return new McpToolResult(get.Node.ToJsonString(), false);
    }

    private async Task<McpToolResult> WaContextAsync(McpActor actor, CancellationToken ct)
    {
        var ctx = await RunAgentRawAsync(TemplateAgentKind.WhatsApp, "list_whatsapp_context", null, "{}", actor, ct);
        var imgs = await RunAgentRawAsync(TemplateAgentKind.WhatsApp, "list_images", null, "{}", actor, ct);
        var node = new JsonObject
        {
            ["lineas"] = ctx.Node?["lineas"]?.DeepClone(),
            ["variables_motor"] = ctx.Node?["variables_motor"]?.DeepClone(),
            ["nota_variables"] = ctx.Node?["nota"]?.DeepClone(),
            ["imagenes"] = imgs.Node?["images"]?.DeepClone(),
            ["nota_imagenes"] = imgs.Node?["note"]?.DeepClone(),
            ["subir_imagenes"] = HasMedios ? SubirImagenesHint : null,
            ["reglas_meta"] = new JsonArray(
                "Nombre en snake_case minusculas; cada {{variable}} con un ejemplo realista.",
                "Utility = avisos transaccionales; Marketing = promociones (Meta re-clasifica si no cuadra).",
                "Pocas variables y bastante texto fijo (si no, 'Params Words Ratio Exceeds Limit').",
                "El cuerpo no puede empezar ni terminar con una variable; encabezado y pie sin variables.",
                "Fuera de la ventana de 24 h solo se pueden enviar plantillas APROBADAS.")
        };
        return Ok(node);
    }

    private async Task<McpToolResult> VerifyWaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var draftKeys = new[] { "nombre", "idioma", "categoria", "encabezado", "cuerpo", "pie", "imagen_url", "botones", "variables" };
        if (Str(args, "plantilla") is { } key && !draftKeys.Any(k => args.TryGetProperty(k, out _)))
        {
            var (t, err) = await ResolveWaAsync(key, ct);
            if (err is not null) { return Err(err); }
            return await RunAgentAsync(TemplateAgentKind.WhatsApp, "verify_whatsapp", t!.Id, "{}", actor, ct);
        }
        var draft = new JsonObject();
        foreach (var k in draftKeys) { if (args.TryGetProperty(k, out var v)) { draft[k] = JsonNode.Parse(v.GetRawText()); } }
        if (draft.Count == 0) { return Err("Pasa 'plantilla' o el borrador (nombre, categoria, cuerpo, variables...)."); }
        return await RunAgentAsync(TemplateAgentKind.WhatsApp, "verify_whatsapp", null, draft.ToJsonString(), actor, ct);
    }

    private async Task<McpToolResult> SaveWaAsync(JsonElement args, McpActor actor, bool create, CancellationToken ct)
    {
        WhatsAppTemplateDto? current = null;
        var draft = new JsonObject();
        if (!create)
        {
            var (t, err) = await ResolveWaAsync(Str(args, "plantilla"), ct);
            if (err is not null) { return Err(err); }
            current = t;
            // Base = la plantilla actual (lo que no venga se conserva). Botones e imagen se omiten: el agente los conserva.
            draft["nombre"] = t!.Name;
            draft["idioma"] = t.Language;
            draft["categoria"] = t.Category == WhatsAppTemplateCategory.Marketing ? "Marketing" : "Utility";
            if (t.HeaderType == WhatsAppTemplateHeaderType.Text && !string.IsNullOrWhiteSpace(t.HeaderText)) { draft["encabezado"] = t.HeaderText; }
            draft["cuerpo"] = t.BodyText;
            if (!string.IsNullOrWhiteSpace(t.FooterText)) { draft["pie"] = t.FooterText; }
            draft["variables"] = new JsonArray(t.Variables.Select(v => (JsonNode)new JsonObject { ["token"] = v.Token, ["ejemplo"] = v.Example }).ToArray());
            draft["linea_id"] = t.WhatsAppLineId.ToString();
        }
        foreach (var k in new[] { "nombre", "idioma", "categoria", "encabezado", "cuerpo", "pie", "imagen_url", "botones", "variables" })
        {
            if (args.TryGetProperty(k, out var v)) { draft[k] = JsonNode.Parse(v.GetRawText()); }
        }
        if (Str(args, "linea") is { } lineKey)
        {
            var (lineId, lerr) = await ResolveWaLineAsync(lineKey, ct);
            if (lerr is not null) { return Err(lerr); }
            draft["linea_id"] = lineId!.Value.ToString();
        }
        var r = await RunAgentRawAsync(TemplateAgentKind.WhatsApp, "save_whatsapp_draft", current?.Id, draft.ToJsonString(), actor, ct);
        if (r.Ok && r.TemplateId is Guid id)
        {
            await AuditMarketingAsync(actor, create ? "mcp.marketing.whatsapp.crear" : "mcp.marketing.whatsapp.editar",
                nameof(WhatsAppTemplate), id, new { nombre = draft["nombre"]?.ToString() }, ct);
        }
        return new McpToolResult(r.Json, !r.Ok);
    }

    private async Task<McpToolResult> SubmitWaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (Bool(args, "confirmar") != true)
        {
            return Err("Someter crea la plantilla en la cuenta de WhatsApp (WABA) real de la empresa y la manda a revision de Meta. " +
                       "Muestrale al usuario la plantilla (ver_plantilla_whatsapp) y repite con confirmar=true si lo aprueba.");
        }
        var (t, err) = await ResolveWaAsync(Str(args, "plantilla"), ct);
        if (err is not null) { return Err(err); }
        return await RunAgentAsync(TemplateAgentKind.WhatsApp, "submit_to_meta", t!.Id, "{}", actor, ct);
    }

    private async Task<McpToolResult> ImportWaAsync(JsonElement args, CancellationToken ct)
    {
        var (lineId, lerr) = await ResolveWaLineAsync(Str(args, "linea"), ct);
        if (lerr is not null) { return Err(lerr); }
        var r = await _waTemplates!.ImportFromProviderAsync(lineId!.Value, ct);
        if (!r.IsOk || r.Value is null) { return Err(r.Error ?? "No se pudo importar."); }
        return Ok(new
        {
            importadas = r.Value.Imported,
            actualizadas = r.Value.Updated,
            sin_cambios = r.Value.Unchanged,
            omitidas = r.Value.Skipped,
            mensajes = r.Value.Messages
        });
    }

    private async Task<McpToolResult> TestWaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (Bool(args, "confirmar") != true) { return Err("La prueba envia un WhatsApp real: confirma el telefono con el usuario y repite con confirmar=true."); }
        var (t, err) = await ResolveWaAsync(Str(args, "plantilla"), ct);
        if (err is not null) { return Err(err); }
        var phone = PhoneNumber.ToE164(Str(args, "telefono"));
        if (phone is null) { return Err("'telefono' no es valido (10 digitos o +57...)."); }
        List<string>? values = null;
        if (args.TryGetProperty("valores", out var vals) && vals.ValueKind == JsonValueKind.Array)
        {
            values = vals.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : v.GetRawText()).ToList();
        }
        var r = await _waTemplates!.TestSendAsync(t!.Id, phone, values, null, null, ct);
        if (!r.IsOk) { return Err(r.Error ?? "No se pudo enviar la prueba."); }
        var tail = phone.Length > 4 ? phone[^4..] : phone;
        await AuditMarketingAsync(actor, "mcp.marketing.whatsapp.prueba", nameof(WhatsAppTemplate), t.Id, new { t.Name, telefono_final = tail }, ct);
        return Ok(new { enviada = true, plantilla = t.Name, telefono = phone });
    }

    private async Task<McpToolResult> SetWaActiveAsync(JsonElement args, McpActor actor, bool active, CancellationToken ct)
    {
        var (t, err) = await ResolveWaAsync(Str(args, "plantilla"), ct);
        if (err is not null) { return Err(err); }
        if (!active)
        {
            var used = await WaTemplateUsageAsync(t!.Id, ct);
            if (used.Count > 0 && Bool(args, "confirmar") != true)
            {
                return Err($"La plantilla '{t.Name}' la usan los motores: {string.Join(", ", used)}. Sus pasos dejaran de enviar. " +
                           "Repite con confirmar=true si el usuario lo aprueba.");
            }
        }
        var r = await _waTemplates!.SetActiveAsync(t!.Id, active, ct);
        if (!r.IsOk) { return Err(r.Error ?? "No se pudo cambiar el estado."); }
        await AuditMarketingAsync(actor, active ? "mcp.marketing.whatsapp.restaurar" : "mcp.marketing.whatsapp.archivar",
            nameof(WhatsAppTemplate), t.Id, new { t.Name }, ct);
        return Ok(new { plantilla = t.Name, activa = active });
    }

    private async Task<(WhatsAppTemplateDto? Template, string? Error)> ResolveWaAsync(string? key, CancellationToken ct)
    {
        if (key is null) { return (null, "Falta 'plantilla' (id o nombre; listar_plantillas_whatsapp)."); }
        var all = await _waTemplates!.ListAsync(includeInactive: true, ct);
        var hits = Guid.TryParse(key, out var id)
            ? all.Where(t => t.Id == id).ToList()
            : all.Where(t => string.Equals(t.Name, key.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count > 1 && !Guid.TryParse(key, out _))
        {
            var active = hits.Where(t => t.IsActive).ToList();
            if (active.Count == 1) { return (active[0], null); }
        }
        return hits.Count switch
        {
            1 => (hits[0], null),
            0 => (null, $"No existe la plantilla WhatsApp '{key}'."),
            _ => (null, $"La plantilla '{key}' existe en varias lineas o idiomas: usa el id (listar_plantillas_whatsapp).")
        };
    }

    /// <summary>
    /// Motores que usan la plantilla WhatsApp. La plantilla va en ParamsJson del paso (jsonb en PostgreSQL, texto en SQL
    /// Server): se leen solo los pasos de WhatsApp y se compara el PlantillaId ya deserializado (portable entre motores).
    /// </summary>
    private async Task<List<string>> WaTemplateUsageAsync(Guid templateId, CancellationToken ct)
    {
        var steps = await _db.ContactWorkflowSteps.AsNoTracking()
            .Where(s => s.StepType == ContactWorkflowStepType.WhatsApp && s.ParamsJson != null)
            .Select(s => new { s.ContactWorkflowId, s.ParamsJson })
            .ToListAsync(ct);
        var flowIds = steps.Where(s => WaParamsTemplate(s.ParamsJson) == templateId).Select(s => s.ContactWorkflowId).Distinct().ToList();
        if (flowIds.Count == 0) { return new List<string>(); }
        return await _db.ContactWorkflows.AsNoTracking().Where(w => flowIds.Contains(w.Id)).Select(w => w.Nombre).ToListAsync(ct);
    }

    private static Guid? WaParamsTemplate(string? paramsJson)
    {
        if (string.IsNullOrWhiteSpace(paramsJson)) { return null; }
        try
        {
            return JsonSerializer.Deserialize<ContactWorkflowWhatsAppParams>(paramsJson, CriteriosJson)?.PlantillaId;
        }
        catch (JsonException) { return null; }
    }

    private async Task<McpToolResult> WithWaTemplateAsync(JsonElement args, CancellationToken ct, Func<Guid, WhatsAppTemplateDto, Task<McpToolResult>> run)
    {
        var (t, err) = await ResolveWaAsync(Str(args, "plantilla"), ct);
        return err is not null ? Err(err) : await run(t!.Id, t);
    }

    private async Task<(Guid? LineId, string? Error)> ResolveWaLineAsync(string? key, CancellationToken ct)
    {
        if (key is null) { return (null, "Falta 'linea' (id o nombre; contexto_plantillas_whatsapp)."); }
        var lines = await _db.WhatsAppLines.AsNoTracking().Select(l => new { l.Id, l.InstanceName }).ToListAsync(ct);
        var hits = lines.Where(l => string.Equals(l.Id.ToString(), key, StringComparison.OrdinalIgnoreCase)
            || string.Equals(l.InstanceName, key, StringComparison.OrdinalIgnoreCase)).ToList();
        return hits.Count == 1 ? (hits[0].Id, null) : (null, $"No encontre una (sola) linea '{key}'.");
    }

    // ===================== Puente al agente de plantillas =====================

    private sealed record AgentRun(bool Ok, string Json, JsonNode? Node, Guid? TemplateId);

    private async Task<AgentRun> RunAgentRawAsync(TemplateAgentKind kind, string tool, Guid? templateId, string argsJson, McpActor actor,
        CancellationToken ct)
    {
        var agent = TemplateAgentFor(kind);
        if (agent is null) { return new AgentRun(false, JsonSerializer.Serialize(new { ok = false, error = "Agente de plantillas no disponible." }), null, null); }
        var context = new TemplateAgentToolContext { ConversationId = Guid.Empty, TemplateId = templateId, ActorUserId = actor.PlatformUserId };
        var json = await agent.ExecuteAsync(context, tool, argsJson, ct);
        JsonNode? node = null;
        try { node = JsonNode.Parse(json); }
        catch (JsonException) { }
        var ok = node is JsonObject o && o["ok"] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
        return new AgentRun(ok, json, node, context.TemplateId);
    }

    private async Task<McpToolResult> RunAgentAsync(TemplateAgentKind kind, string tool, Guid? templateId, string argsJson, McpActor actor,
        CancellationToken ct)
    {
        var r = await RunAgentRawAsync(kind, tool, templateId, argsJson, actor, ct);
        return new McpToolResult(r.Json, !r.Ok);
    }
}
