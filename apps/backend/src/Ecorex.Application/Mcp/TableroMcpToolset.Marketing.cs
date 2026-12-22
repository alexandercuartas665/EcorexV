using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Directorio;
using Ecorex.Application.Gestor;
using Ecorex.Application.Gestor.TemplateAgent;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mcp;

/// <summary>
/// MARKETING en el servidor MCP personal (ADR-0214), parte 1: FILTROS del Cargador de contactos (000740) y su MOTOR
/// DE ACCIONES (ADR-0056/0170). Capa delgada sobre los servicios REALES: <see cref="IGestorContactosService"/> (filtros
/// y vista previa del segmento) e <see cref="IContactWorkflowService"/> (pasos + ventanas, upsert que conserva ids,
/// historial y el no-repetir del dia). Pasos soportados aqui: CORREO y WHATSAPP (los demas se ven pero se configuran
/// en la pantalla).
///
/// SEGURIDAD: el motor envia correos/WhatsApp REALES. Todo nace APAGADO; encender exige confirmar=true y una revision
/// previa SIN bloqueos. Si el motor ya esta encendido, cualquier cambio que altere a quien o que se envia (criterios,
/// pasos, ventanas, orden) tambien exige confirmar=true. Encender y los cambios de filtros quedan auditados.
///
/// PERMISO: modulo "cargador-contactos" (View/Create/Edit/Delete). Aislamiento por el filtro global del servicio.
/// </summary>
public sealed partial class TableroMcpToolset
{
    private const string ContactsModuleKey = "cargador-contactos";

    private bool HasMarketing => _gestor is not null && _contactFlows is not null;

    private static readonly HashSet<string> MarketingReadOnly = new(StringComparer.Ordinal)
    {
        "campos_filtro_contactos", "listar_filtros_contactos", "probar_filtro_contactos",
        "ver_acciones_filtro", "opciones_acciones_filtro", "revisar_acciones_filtro", "ultimas_ejecuciones_filtro"
    };

    private static readonly HashSet<string> MarketingDestructive = new(StringComparer.Ordinal)
    {
        "eliminar_filtro_contactos", "quitar_paso_accion"
    };

    private static readonly HashSet<string> MarketingToolNames = new(StringComparer.Ordinal)
    {
        "campos_filtro_contactos", "listar_filtros_contactos", "probar_filtro_contactos",
        "crear_filtro_contactos", "editar_filtro_contactos", "eliminar_filtro_contactos",
        "ver_acciones_filtro", "opciones_acciones_filtro", "revisar_acciones_filtro", "ultimas_ejecuciones_filtro",
        "agregar_paso_correo", "agregar_paso_whatsapp", "editar_paso_accion", "ventanas_paso_accion",
        "ordenar_pasos_accion", "quitar_paso_accion", "encender_acciones_filtro", "apagar_acciones_filtro"
    };

    private const string MkFiltroProp = """ "filtro":{"type":"string","description":"id o nombre exacto del filtro guardado (listar_filtros_contactos)"} """;

    private const string MkPasoProp = """ "paso":{"type":"string","description":"id del paso (ver_acciones_filtro)"} """;

    private const string MkConfirmarCambio = """ "confirmar":{"type":"boolean","description":"solo si el motor del filtro esta ENCENDIDO: true cuando el usuario aprobo que el cambio aplique ya a envios reales"} """;

    private const string MkCriteriosProp = """ "criterios":{"type":"array","description":"Lista PLANA de criterios encadenados de izquierda a derecha sin parentesis (el conector del primero se ignora). Ver campos_filtro_contactos.","items":{"type":"object","properties":{"campo":{"type":"string","description":"campo fijo (ciudad, sector, cargo, perfil...) o de ficha f:clave"},"operador":{"type":"string","description":"= != LIKE NOT LIKE IN NOT IN EMPTY NOT EMPTY > <"},"valor":{"type":"string","description":"IN / NOT IN: valores separados por coma; EMPTY / NOT EMPTY sin valor"},"conector":{"type":"string","enum":["Y","O"],"description":"como se une con el criterio ANTERIOR (defecto Y)"}},"required":["campo","operador"],"additionalProperties":false}} """;

    private const string MkVentanaObj = """ {"type":"object","properties":{"ventana_id":{"type":"string","description":"solo en ventanas_paso_accion: id de una ventana existente para conservar su historial"},"desde":{"type":"string","description":"fecha de inicio yyyy-MM-dd (opcional)"},"hasta":{"type":"string","description":"fecha de fin yyyy-MM-dd (opcional)"},"hora_inicio":{"type":"string","description":"HH:mm en la zona del tenant (defecto 09:00)"},"hora_fin":{"type":"string","description":"HH:mm (defecto 18:00)"},"dias":{"type":"array","items":{"type":"integer","minimum":1,"maximum":7},"description":"1=lunes ... 7=domingo (defecto lunes a viernes)"},"repetir_cada_min":{"type":"integer","minimum":1,"description":"opcional: cada cuantos minutos vuelve a pasar dentro de la ventana"},"paquete":{"type":"integer","minimum":1,"maximum":500,"description":"maximo de contactos por pasada (defecto 50)"}},"additionalProperties":false} """;

    private const string MkVentanaProp = """ "ventana": """ + MkVentanaObj;

    private const string MkVariablesProp = """ "variables":{"type":"object","additionalProperties":{"type":"string"},"description":"token de la plantilla -> campo del contacto (nombre, empresa, cargo, ciudad, correo, telefono) o texto fijo 'txt:...'. Los tokens con esos nombres se llenan solos."} """;

    private static readonly AiToolSpec[] MarketingSpecs =
    {
        // ---- Filtros ----
        new("campos_filtro_contactos",
            "Catalogo para armar los criterios de un filtro de contactos: campos fijos, campos de ficha (f:clave), " +
            "operadores, valores de perfil/estado/naturaleza y como se encadenan los conectores. Usala antes de crear " +
            "o editar un filtro.",
            """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("listar_filtros_contactos",
            "Lista los filtros guardados del Cargador de contactos: id, nombre, conteo en vivo (terceros + prospectos), " +
            "crecimiento %, criterios y si tienen motor de acciones (y si esta encendido).",
            """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("probar_filtro_contactos",
            "Vista previa SIN enviar nada, de un filtro guardado ('filtro') o de criterios sueltos ('criterios'). " +
            "Devuelve conteo (lo que muestra el gestor), alcance_motor (SOLO terceros activos: a ellos envia el motor; " +
            "los prospectos no reciben), cuantos tienen correo, correo dado de baja y telefono valido, y una muestra.",
            Obj(MkFiltroProp + "," + MkCriteriosProp + "," + """ "muestra":{"type":"integer","minimum":0,"maximum":50,"description":"contactos de ejemplo (defecto 10)"} """)),
        new("crear_filtro_contactos",
            "Crea un filtro (segmento) en el Cargador de contactos. Los campos y operadores se VALIDAN (un campo mal " +
            "escrito se rechaza, no se ignora). Devuelve el filtro con su conteo y alcance del motor.",
            Obj(""" "nombre":{"type":"string"},"descripcion":{"type":"string"},""" + MkCriteriosProp, "nombre", "criterios")),
        new("editar_filtro_contactos",
            "Edita un filtro: lo que no envies se conserva; 'criterios' REEMPLAZA la lista completa. Si el filtro tiene " +
            "el motor ENCENDIDO, cambiar criterios cambia a quien le llegan los envios: exige confirmar=true.",
            Obj(MkFiltroProp + "," + """ "nombre":{"type":"string"},"descripcion":{"type":"string"},""" + MkCriteriosProp + "," + MkConfirmarCambio, "filtro")),
        new("eliminar_filtro_contactos",
            "Elimina un filtro. Si tiene motor de acciones se borra con el (pasos e historial): en ese caso exige " +
            "confirmar=true.",
            Obj(MkFiltroProp + "," + """ "confirmar":{"type":"boolean","description":"obligatorio true si el filtro tiene motor de acciones"} """, "filtro")),

        // ---- Motor de acciones ----
        new("ver_acciones_filtro",
            "Muestra el motor de acciones del filtro: nombre, si esta encendido, pasos en orden (tipo, etiqueta, " +
            "plantilla, remitente, linea, texto, variables) y sus ventanas con ids. Si no tiene, lo dice.",
            Obj(MkFiltroProp, "filtro")),
        new("opciones_acciones_filtro",
            "Lo necesario para preparar pasos: plantillas de correo activas, lineas WhatsApp (proveedor y estado; " +
            "YCloud/Cloud exigen plantilla APROBADA), plantillas WhatsApp con estado, linea y variables, y los campos del " +
            "contacto para mapear variables.",
            """{"type":"object","properties":{},"additionalProperties":false}"""),
        new("revisar_acciones_filtro",
            "Revision previa SIN enviar: por paso, a cuantos llegaria y que lo bloquea (plantilla inactiva o no " +
            "aprobada, verificacion fallida, linea desconectada, variable sin mapear, ventanas vencidas o invalidas) " +
            "mas advertencias. 'listo_para_encender' = sin bloqueos. Hazla siempre antes de encender.",
            Obj(MkFiltroProp, "filtro")),
        new("ultimas_ejecuciones_filtro",
            "Ultimas ejecuciones del motor del filtro (hora del tenant): contacto, paso, canal, estado " +
            "(Sent/Failed/Skipped/Pending), intentos, error y entrega del correo (abierto, clic, rebote).",
            Obj(MkFiltroProp + "," + """ "cantidad":{"type":"integer","minimum":1,"maximum":200,"description":"defecto 30"} """, "filtro")),
        new("agregar_paso_correo",
            "Agrega un paso de CORREO al final del motor del filtro (si no tiene motor, lo crea APAGADO). Envia la " +
            "plantilla a cada contacto del alcance con correo, sin repetir por dia, solo dentro de la ventana (defecto " +
            "lunes a viernes 09:00-18:00, 50 por pasada) y omite bajas. Devuelve 'paso_id'.",
            Obj(MkFiltroProp + "," + """ "plantilla":{"type":"string","description":"id o nombre de una plantilla de correo ACTIVA"},"etiqueta":{"type":"string"},"remitente_nombre":{"type":"string","description":"nombre visible del remitente (opcional)"},"remitente_correo":{"type":"string","description":"From si es del dominio del servidor de correo; si no, va como Reply-To"},"responder_a":{"type":"string","description":"correo al que llegan las respuestas"},""" + MkVentanaProp + "," + MkConfirmarCambio, "filtro", "plantilla")),
        new("agregar_paso_whatsapp",
            "Agrega un paso de WHATSAPP al final del motor del filtro (si no tiene motor, lo crea APAGADO). En lineas " +
            "YCloud/Cloud exige una plantilla de ESA linea (Meta solo acepta plantillas aprobadas fuera de 24 h); en " +
            "Evolution usa 'texto' libre. Envia a los contactos con telefono valido. Devuelve 'paso_id'.",
            Obj(MkFiltroProp + "," + """ "linea":{"type":"string","description":"id, nombre o telefono de la linea (defecto la primera conectada)"},"plantilla":{"type":"string","description":"id o nombre de la plantilla WhatsApp (obligatoria en YCloud/Cloud)"},"texto":{"type":"string","description":"solo Evolution: mensaje con {nombre} {empresa} {cargo} {ciudad} {correo}"},"etiqueta":{"type":"string"},""" + MkVariablesProp + "," + MkVentanaProp + "," + MkConfirmarCambio, "filtro")),
        new("editar_paso_accion",
            "Edita un paso de correo o WhatsApp: solo cambia lo que envies (la 'plantilla' de un paso de correo se " +
            "aplica a todas sus ventanas). Conserva el historial y el no-repetir. En cualquier paso fija tambien su " +
            "RITMO: 'tope_por_dia' (maximo de contactos por dia sumando sus ventanas; 0 = sin tope) y 'repeticion' " +
            "(cada_dia = vuelve a todos cada dia; una_vez = goteo: cada dia sigue con los que faltan hasta cubrir el " +
            "filtro; cada_n_dias = rotacion, con 'repetir_cada_dias').",
            Obj(MkPasoProp + "," + """ "etiqueta":{"type":"string"},"plantilla":{"type":"string","description":"correo: plantilla de correo; whatsapp: plantilla WhatsApp"},"remitente_nombre":{"type":"string"},"remitente_correo":{"type":"string"},"responder_a":{"type":"string"},"linea":{"type":"string"},"texto":{"type":"string"},"tope_por_dia":{"type":"integer","minimum":0,"maximum":10000,"description":"maximo de contactos por dia de este paso (0 = sin tope)"},"repeticion":{"type":"string","enum":["cada_dia","una_vez","cada_n_dias"],"description":"cuando puede volver al mismo contacto"},"repetir_cada_dias":{"type":"integer","minimum":1,"maximum":365,"description":"solo con repeticion=cada_n_dias"},""" + MkVariablesProp + "," + MkConfirmarCambio, "paso")),
        new("ventanas_paso_accion",
            "REEMPLAZA las ventanas de horario de un paso. Pasa 'ventana_id' en las que quieras conservar (mantienen " +
            "su historial); las que no esten se borran.",
            Obj(MkPasoProp + "," + """ "ventanas":{"type":"array","minItems":1,"items":""" + MkVentanaObj + "}," + MkConfirmarCambio, "paso", "ventanas")),
        new("ordenar_pasos_accion",
            "Cambia el orden de los pasos del motor del filtro. 'pasos' = TODOS los ids de paso en el orden nuevo.",
            Obj(MkFiltroProp + "," + """ "pasos":{"type":"array","items":{"type":"string"},"description":"todos los ids de paso en el orden nuevo"},""" + MkConfirmarCambio, "filtro", "pasos")),
        new("quitar_paso_accion",
            "Quita un paso del motor de acciones (su historial de ejecuciones se borra con el).",
            Obj(MkPasoProp, "paso")),
        new("encender_acciones_filtro",
            "Enciende el motor del filtro: desde ese momento envia correos/WhatsApp REALES dentro de las ventanas. " +
            "Exige confirmar=true (pregunta antes al usuario) y una revision previa sin bloqueos; si hay bloqueos NO " +
            "enciende y los lista.",
            Obj(MkFiltroProp + "," + """ "confirmar":{"type":"boolean","description":"true SOLO despues de que el usuario aprobo encender"} """, "filtro", "confirmar")),
        new("apagar_acciones_filtro",
            "Apaga el motor del filtro: deja de enviar y conserva pasos, ventanas e historial.",
            Obj(MkFiltroProp, "filtro")),
    };

    private async Task<McpToolResult> ExecuteMarketingAsync(string tool, JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (!HasMarketing) { return Err("El Cargador de contactos no esta disponible."); }

        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        var denied = tool switch
        {
            _ when MarketingReadOnly.Contains(tool) => NeedContacts(perms, PermissionAction.View, "consultar filtros y acciones de contactos"),
            "crear_filtro_contactos" => NeedContacts(perms, PermissionAction.Create, "crear filtros de contactos"),
            "eliminar_filtro_contactos" or "quitar_paso_accion" => NeedContacts(perms, PermissionAction.Delete, "borrar filtros o pasos de acciones"),
            _ => NeedContacts(perms, PermissionAction.Edit, "editar filtros y acciones de contactos")
        };
        if (denied is not null) { return Err(denied); }

        return tool switch
        {
            "campos_filtro_contactos" => await FilterFieldsAsync(ct),
            "listar_filtros_contactos" => await ListFiltersAsync(ct),
            "probar_filtro_contactos" => await PreviewFilterAsync(args, ct),
            "crear_filtro_contactos" => await CreateFilterAsync(args, actor, ct),
            "editar_filtro_contactos" => await EditFilterAsync(args, actor, ct),
            "eliminar_filtro_contactos" => await DeleteFilterAsync(args, actor, ct),
            "ver_acciones_filtro" => await ViewActionsFlowAsync(args, ct),
            "opciones_acciones_filtro" => await FlowOptionsAsync(ct),
            "revisar_acciones_filtro" => await ReviewFlowToolAsync(args, ct),
            "ultimas_ejecuciones_filtro" => await FlowRunsAsync(args, ct),
            "agregar_paso_correo" => await AddEmailStepAsync(args, ct),
            "agregar_paso_whatsapp" => await AddWhatsAppStepAsync(args, ct),
            "editar_paso_accion" => await EditStepAsync(args, ct),
            "ventanas_paso_accion" => await ReplaceWindowsAsync(args, ct),
            "ordenar_pasos_accion" => await ReorderStepsAsync(args, ct),
            "quitar_paso_accion" => await RemoveStepAsync(args, ct),
            "encender_acciones_filtro" => await SetFlowOnAsync(args, actor, true, ct),
            "apagar_acciones_filtro" => await SetFlowOnAsync(args, actor, false, ct),
            _ => Err($"Herramienta desconocida: {tool}")
        };
    }

    private static string? NeedContacts(EffectivePermissions perms, PermissionAction action, string what)
        => perms.Can(ContactsModuleKey, action) ? null : $"Tu usuario no tiene permiso para {what}.";

    // ===================== Filtros =====================

    private async Task<McpToolResult> FilterFieldsAsync(CancellationToken ct)
    {
        var fichas = _fields is null ? new List<TerceroFieldDto>() : (await _fields.ListFieldsAsync(ct)).ToList();
        return Ok(new
        {
            campos_fijos = new object[]
            {
                new { campo = "nombre", nota = "nombre del contacto" },
                new { campo = "naturaleza", nota = "Empresa o Persona" },
                new { campo = "perfil", nota = "uno de: " + string.Join(", ", Enum.GetNames<TerceroPerfil>().Where(n => n != nameof(TerceroPerfil.Ninguno))) },
                new { campo = "identificacion", nota = "NIT / cedula sin prefijo" },
                new { campo = "vendedor", nota = "asesor asignado" },
                new { campo = "estado", nota = "uno de: " + string.Join(", ", Enum.GetNames<TerceroEstado>()) + " (los Inactivo nunca reciben)" },
                new { campo = "ciudad", nota = "" },
                new { campo = "sector", nota = "" },
                new { campo = "cargo", nota = "" },
                new { campo = "correo", nota = "alias: email" },
                new { campo = "telefono", nota = "" },
                new { campo = "empresa", nota = "nombre de la empresa a la que pertenece la persona" }
            },
            campos_ficha = fichas.Select(f => new
            {
                campo = "f:" + f.FieldKey,
                etiqueta = f.Label,
                ficha = f.FichaKey,
                tipo = f.FieldType.ToString(),
                opciones = f.Options
            }),
            operadores = new object[]
            {
                new { op = "=", nota = "igual (sin mayusculas)" }, new { op = "!=", nota = "distinto" },
                new { op = "LIKE", nota = "contiene" }, new { op = "NOT LIKE", nota = "no contiene" },
                new { op = "IN", nota = "es uno de (coma)" }, new { op = "NOT IN", nota = "no es ninguno de" },
                new { op = "EMPTY", nota = "vacio (sin valor)" }, new { op = "NOT EMPTY", nota = "tiene dato (sin valor)" },
                new { op = ">", nota = "mayor (numero o fecha)" }, new { op = "<", nota = "menor (numero o fecha)" }
            },
            conectores = "Y = AND, O = OR. Se evaluan de izquierda a derecha SIN parentesis: 'a Y b O c' = ((a Y b) O c). " +
                         "El conector del primer criterio se ignora. Sin criterios = todos los contactos.",
            universo = "Terceros no inactivos del Directorio. El gestor tambien cuenta prospectos scrapeados sin promover, " +
                       "pero el motor de acciones SOLO envia a terceros."
        });
    }

    private async Task<McpToolResult> ListFiltersAsync(CancellationToken ct)
    {
        var filtros = await _gestor!.ListFiltrosAsync(ct);
        var flows = await _db.ContactWorkflows.AsNoTracking()
            .Select(w => new { w.TerceroFiltroId, w.Activo, Pasos = w.Steps.Count })
            .ToListAsync(ct);
        var byFilter = flows.ToDictionary(w => w.TerceroFiltroId);
        return Ok(new
        {
            filtros = filtros.Select(f => new
            {
                filtro_id = f.Id,
                nombre = f.Nombre,
                descripcion = f.Descripcion,
                conteo = f.Conteo,
                crecimiento_pct = f.Crecimiento,
                criterios = f.Criterios.Select(CriterioOut),
                acciones = byFilter.TryGetValue(f.Id, out var w)
                    ? new { tiene = true, encendido = w.Activo, pasos = w.Pasos }
                    : new { tiene = false, encendido = false, pasos = 0 }
            })
        });
    }

    private async Task<McpToolResult> PreviewFilterAsync(JsonElement args, CancellationToken ct)
    {
        IReadOnlyList<FiltroCriterio> criterios;
        string? nombre = null;
        var (parsed, perr) = await ParseCriteriosAsync(args, ct);
        if (perr is not null) { return Err(perr); }
        if (Str(args, "filtro") is { } key)
        {
            var (f, ferr) = await ResolveFiltroAsync(key, ct);
            if (ferr is not null) { return Err(ferr); }
            criterios = StoredCriterios(f!.CriteriosJson);
            nombre = f.Nombre;
        }
        else if (parsed is not null) { criterios = parsed; }
        else { return Err("Pasa 'filtro' (id o nombre) o 'criterios'."); }

        var preview = await _gestor!.PreviewFiltroAsync(criterios, Int(args, "muestra") ?? 10, ct);
        var bajas = await CountUnsubscribedAsync(preview.Correos, ct);
        return Ok(new
        {
            filtro = nombre,
            criterios = criterios.Select(CriterioOut),
            segmento = SegmentOut(preview, bajas),
            muestra = preview.Muestra.Select(m => new
            {
                contacto_id = m.Id,
                nombre = m.Nombre,
                empresa = m.Empresa,
                cargo = m.Cargo,
                ciudad = m.Ciudad,
                correo = m.Correo,
                telefono = m.Telefono
            })
        });
    }

    private async Task<McpToolResult> CreateFilterAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (criterios, perr) = await ParseCriteriosAsync(args, ct);
        if (perr is not null) { return Err(perr); }
        if (criterios is null) { return Err("Falta 'criterios' (lista; usa campos_filtro_contactos)."); }
        var res = await _gestor!.SaveFiltroAsync(null, new SaveFiltroRequest(Str(args, "nombre") ?? string.Empty, Str(args, "descripcion"), null, criterios), ct);
        if (!res.IsOk || res.Value is null) { return Err(res.Error ?? "No se pudo crear el filtro."); }
        await AuditMarketingAsync(actor, "mcp.marketing.filtro.crear", nameof(TerceroFiltro), res.Value.Id,
            new { res.Value.Nombre, criterios = criterios.Count }, ct);
        var preview = await _gestor.PreviewFiltroAsync(criterios, 0, ct);
        return Ok(new
        {
            filtro_id = res.Value.Id,
            nombre = res.Value.Nombre,
            criterios = res.Value.Criterios.Select(CriterioOut),
            segmento = SegmentOut(preview, await CountUnsubscribedAsync(preview.Correos, ct))
        });
    }

    private async Task<McpToolResult> EditFilterAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var (criterios, perr) = await ParseCriteriosAsync(args, ct);
        if (perr is not null) { return Err(perr); }
        if (criterios is not null)
        {
            var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
            if (flow is { Activo: true } && Bool(args, "confirmar") != true)
            {
                return Err(ActiveFlowGuard(f.Nombre));
            }
        }
        var res = await _gestor!.SaveFiltroAsync(f!.Id, new SaveFiltroRequest(
            Str(args, "nombre") ?? f.Nombre,
            args.TryGetProperty("descripcion", out _) ? Str(args, "descripcion") : f.Descripcion,
            f.Fuente,
            criterios ?? StoredCriterios(f.CriteriosJson)), ct);
        if (!res.IsOk || res.Value is null) { return Err(res.Error ?? "No se pudo editar el filtro."); }
        await AuditMarketingAsync(actor, "mcp.marketing.filtro.editar", nameof(TerceroFiltro), f.Id,
            new { res.Value.Nombre, criterios_cambiados = criterios is not null }, ct);
        var preview = await _gestor.PreviewFiltroAsync(res.Value.Criterios, 0, ct);
        return Ok(new
        {
            filtro_id = res.Value.Id,
            nombre = res.Value.Nombre,
            criterios = res.Value.Criterios.Select(CriterioOut),
            segmento = SegmentOut(preview, await CountUnsubscribedAsync(preview.Correos, ct))
        });
    }

    private async Task<McpToolResult> DeleteFilterAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        if (flow is not null && Bool(args, "confirmar") != true)
        {
            return Err($"El filtro '{f.Nombre}' tiene un motor de acciones{(flow.Activo ? " ENCENDIDO" : string.Empty)} con " +
                       $"{flow.Steps.Count} paso(s): se borraria con el (pasos e historial). Repite con confirmar=true si el usuario lo aprueba.");
        }
        var res = await _gestor!.DeleteFiltroAsync(f.Id, ct);
        if (!res.IsOk) { return Err(res.Error ?? "No se pudo eliminar el filtro."); }
        await AuditMarketingAsync(actor, "mcp.marketing.filtro.eliminar", nameof(TerceroFiltro), f.Id,
            new { f.Nombre, con_acciones = flow is not null }, ct);
        return Ok(new { eliminado = true, filtro = f.Nombre, acciones_borradas = flow is not null });
    }

    // ===================== Motor de acciones: lectura =====================

    private async Task<McpToolResult> ViewActionsFlowAsync(JsonElement args, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        if (flow is null)
        {
            return Ok(new { filtro = f.Nombre, tiene_acciones = false, nota = "Sin motor: agrega un paso con agregar_paso_correo o agregar_paso_whatsapp (nace APAGADO)." });
        }
        var names = await LookupNamesAsync(ct);
        return Ok(new
        {
            filtro = f.Nombre,
            filtro_id = f.Id,
            tiene_acciones = true,
            nombre = flow.Nombre,
            encendido = flow.Activo,
            pasos = flow.Steps.OrderBy(s => s.Orden).Select(s => StepOut(s, names))
        });
    }

    private async Task<McpToolResult> FlowOptionsAsync(CancellationToken ct)
    {
        var mails = await _db.EmailTemplates.AsNoTracking().Where(t => !t.IsDeleted && t.Activa)
            .OrderBy(t => t.Nombre).Select(t => new { t.Id, t.Nombre, t.Asunto }).ToListAsync(ct);
        var lines = await _db.WhatsAppLines.AsNoTracking()
            .OrderBy(l => l.InstanceName).Select(l => new { l.Id, l.InstanceName, l.PhoneNumber, l.Provider, l.Status }).ToListAsync(ct);
        var was = await _db.WhatsAppTemplates.AsNoTracking().Where(t => t.IsActive)
            .OrderBy(t => t.Name).Select(t => new { t.Id, t.Name, t.Language, t.Status, t.WhatsAppLineId, t.VariablesJson }).ToListAsync(ct);
        return Ok(new
        {
            plantillas_correo = mails.Select(t => new { plantilla_id = t.Id, nombre = t.Nombre, asunto = t.Asunto }),
            lineas_whatsapp = lines.Select(l => new
            {
                linea_id = l.Id,
                nombre = l.InstanceName,
                telefono = l.PhoneNumber,
                proveedor = l.Provider.ToString(),
                estado = l.Status.ToString(),
                exige_plantilla_aprobada = Ecorex.Application.Tenancy.WhatsAppProviderRules.IsMetaLine(l.Provider)
            }),
            plantillas_whatsapp = was.Select(t => new
            {
                plantilla_id = t.Id,
                nombre = t.Name,
                idioma = t.Language,
                estado = t.Status.ToString(),
                aprobada = t.Status == WhatsAppTemplateStatus.Approved,
                linea_id = t.WhatsAppLineId,
                variables = WaTokens(t.VariablesJson)
            }),
            campos_para_variables = ContactWorkflowWhatsAppFields.All.Select(x => new { campo = x.Key, etiqueta = x.Label }),
            texto_fijo = "Para un valor fijo en una variable usa 'txt:Tu texto'."
        });
    }

    private async Task<McpToolResult> ReviewFlowToolAsync(JsonElement args, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        var review = await ReviewFlowAsync(f, flow, ct);
        return Ok(review.Payload);
    }

    private async Task<McpToolResult> FlowRunsAsync(JsonElement args, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var runs = await _contactFlows!.ListRecentRunsAsync(f!.Id, Int(args, "cantidad") ?? 30, ct);
        return Ok(new
        {
            filtro = f.Nombre,
            total = runs.Count,
            resumen = runs.GroupBy(r => r.Estado.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            ejecuciones = runs.Select(r => new
            {
                fecha = r.FechaLocal.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                contacto = r.Contacto,
                paso = r.Paso,
                canal = r.Canal,
                estado = r.Estado.ToString(),
                intentos = r.Intentos,
                error = r.Error,
                entrega = r.Entrega == EmailDeliveryStatus.None ? null : r.Entrega.ToString(),
                entrega_detalle = r.EntregaDetalle,
                abierto = r.AbiertoLocal?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                clic = r.ClicLocal?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            })
        });
    }

    // ===================== Motor de acciones: escritura =====================

    private async Task<McpToolResult> AddEmailStepAsync(JsonElement args, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var (tpl, terr) = await ResolveMailTemplateAsync(Str(args, "plantilla"), ct);
        if (terr is not null) { return Err(terr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        if (flow is { Activo: true } && Bool(args, "confirmar") != true) { return Err(ActiveFlowGuard(f.Nombre)); }

        var (window, werr) = ParseWindow(args.TryGetProperty("ventana", out var v) ? v : null, tpl!.Id.ToString(), null);
        if (werr is not null) { return Err(werr); }
        var sender = EmailParams(args, null);
        var step = new SaveContactWorkflowStepRequest(ContactWorkflowStepType.Email,
            Str(args, "etiqueta") ?? $"Correo: {tpl.Nombre}", null, new[] { window! }, null, null, sender);
        var (saved, serr) = await SaveFlowAsync(f, flow, steps => steps.Add(step), ct);
        if (serr is not null) { return Err(serr); }

        var verify = EmailTemplateVerifier.Verify(tpl.Asunto, tpl.CuerpoHtml);
        var created = saved!.Steps.OrderBy(s => s.Orden).Last();
        return Ok(new
        {
            paso_id = created.Id,
            filtro = f.Nombre,
            encendido = saved.Activo,
            plantilla = tpl.Nombre,
            advertencias = verify.Errors > 0
                ? new[] { "La plantilla no pasa la verificacion (bloqueara el encendido): " + verify.ErrorDetail().Trim() }
                : Array.Empty<string>(),
            siguiente = saved.Activo
                ? "El motor ya estaba encendido: el paso queda vivo. Revisa con revisar_acciones_filtro."
                : "Queda APAGADO. Revisa con revisar_acciones_filtro y enciende con encender_acciones_filtro (confirmar=true)."
        });
    }

    private async Task<McpToolResult> AddWhatsAppStepAsync(JsonElement args, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        if (flow is { Activo: true } && Bool(args, "confirmar") != true) { return Err(ActiveFlowGuard(f.Nombre)); }

        var (wa, warnings, werr) = await BuildWhatsAppParamsAsync(args, null, ct);
        if (werr is not null) { return Err(werr); }
        var (window, verr) = ParseWindow(args.TryGetProperty("ventana", out var v) ? v : null, null, null);
        if (verr is not null) { return Err(verr); }
        var label = Str(args, "etiqueta") ?? "WhatsApp";
        var step = new SaveContactWorkflowStepRequest(ContactWorkflowStepType.WhatsApp, label, null, new[] { window! }, wa);
        var (saved, serr) = await SaveFlowAsync(f, flow, steps => steps.Add(step), ct);
        if (serr is not null) { return Err(serr); }
        var created = saved!.Steps.OrderBy(s => s.Orden).Last();
        return Ok(new
        {
            paso_id = created.Id,
            filtro = f.Nombre,
            encendido = saved.Activo,
            advertencias = warnings,
            siguiente = saved.Activo
                ? "El motor ya estaba encendido: el paso queda vivo. Revisa con revisar_acciones_filtro."
                : "Queda APAGADO. Revisa con revisar_acciones_filtro y enciende con encender_acciones_filtro (confirmar=true)."
        });
    }

    private async Task<McpToolResult> EditStepAsync(JsonElement args, CancellationToken ct)
    {
        var (f, flow, step, err) = await ResolveStepAsync(Str(args, "paso"), ct);
        if (err is not null) { return Err(err); }
        if (flow!.Activo && Bool(args, "confirmar") != true) { return Err(ActiveFlowGuard(f!.Nombre)); }

        var label = Str(args, "etiqueta") ?? step!.Label;
        SaveContactWorkflowStepRequest updated;
        var warnings = new List<string>();
        switch (step!.StepType)
        {
            case ContactWorkflowStepType.Email:
                {
                    var schedules = step.Schedules.Select(ToScheduleRequest).ToList();
                    if (Str(args, "plantilla") is { } key)
                    {
                        var (tpl, terr) = await ResolveMailTemplateAsync(key, ct);
                        if (terr is not null) { return Err(terr); }
                        schedules = schedules.Select(h => h with { TemplateId = tpl!.Id.ToString() }).ToList();
                        var verify = EmailTemplateVerifier.Verify(tpl!.Asunto, tpl.CuerpoHtml);
                        if (verify.Errors > 0) { warnings.Add("La plantilla no pasa la verificacion: " + verify.ErrorDetail().Trim()); }
                    }
                    updated = new SaveContactWorkflowStepRequest(step.StepType, label, step.Call, schedules, step.WhatsApp, step.Id,
                        EmailParams(args, step.Email));
                    break;
                }
            case ContactWorkflowStepType.WhatsApp:
                {
                    var (wa, w, werr) = await BuildWhatsAppParamsAsync(args, step.WhatsApp, ct);
                    if (werr is not null) { return Err(werr); }
                    warnings.AddRange(w);
                    updated = new SaveContactWorkflowStepRequest(step.StepType, label, step.Call,
                        step.Schedules.Select(ToScheduleRequest).ToList(), wa, step.Id, step.Email);
                    break;
                }
            default:
                if (args.EnumerateObject().Any(p => p.Name is not ("paso" or "etiqueta" or "confirmar")
                        && !PacingArgs.Contains(p.Name)))
                {
                    return Err($"El paso es de tipo {StepTypeEs(step.StepType)}: por el MCP solo se cambia su etiqueta; el resto se configura en la pantalla.");
                }
                updated = ToStepRequest(step) with { Label = label };
                break;
        }

        // Ritmo (ADR-0256): solo si se envio alguno de sus campos; si no, el paso conserva el suyo.
        var (pacing, perr) = PacingFromArgs(args, step.Pacing);
        if (perr is not null) { return Err(perr); }
        if (pacing is not null) { updated = updated with { Pacing = pacing }; }

        var (saved, serr) = await SaveFlowAsync(f!, flow, steps => steps[steps.FindIndex(s => s.Id == step.Id)] = updated, ct);
        if (serr is not null) { return Err(serr); }
        var names = await LookupNamesAsync(ct);
        return Ok(new { paso = StepOut(saved!.Steps.First(s => s.Id == step.Id), names), advertencias = warnings });
    }

    private async Task<McpToolResult> ReplaceWindowsAsync(JsonElement args, CancellationToken ct)
    {
        var (f, flow, step, err) = await ResolveStepAsync(Str(args, "paso"), ct);
        if (err is not null) { return Err(err); }
        if (flow!.Activo && Bool(args, "confirmar") != true) { return Err(ActiveFlowGuard(f!.Nombre)); }
        if (!args.TryGetProperty("ventanas", out var arr) || arr.ValueKind != JsonValueKind.Array || arr.GetArrayLength() == 0)
        {
            return Err("Falta 'ventanas' (al menos una).");
        }
        // El paso de correo lleva la plantilla en cada ventana: las nuevas heredan la del paso.
        var stepTemplate = step!.Schedules.Select(h => h.TemplateId).FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));
        var windows = new List<SaveContactWorkflowScheduleRequest>();
        foreach (var item in arr.EnumerateArray())
        {
            Guid? keepId = null;
            if (item.ValueKind == JsonValueKind.Object && Str(item, "ventana_id") is { } wid)
            {
                if (!Guid.TryParse(wid, out var g) || step.Schedules.All(h => h.Id != g))
                {
                    return Err($"La ventana '{wid}' no es de este paso (ver_acciones_filtro).");
                }
                keepId = g;
            }
            var existing = keepId is Guid k ? step.Schedules.First(h => h.Id == k) : null;
            var (w, werr) = ParseWindow(item, existing?.TemplateId ?? stepTemplate, existing?.AccountId);
            if (werr is not null) { return Err(werr); }
            windows.Add(w! with { Id = keepId });
        }
        var updated = ToStepRequest(step) with { Schedules = windows };
        var (saved, serr) = await SaveFlowAsync(f!, flow, steps => steps[steps.FindIndex(s => s.Id == step.Id)] = updated, ct);
        if (serr is not null) { return Err(serr); }
        var names = await LookupNamesAsync(ct);
        return Ok(new { paso = StepOut(saved!.Steps.First(s => s.Id == step.Id), names) });
    }

    private async Task<McpToolResult> ReorderStepsAsync(JsonElement args, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        if (flow is null) { return Err($"El filtro '{f.Nombre}' no tiene motor de acciones."); }
        if (flow.Activo && Bool(args, "confirmar") != true) { return Err(ActiveFlowGuard(f.Nombre)); }
        var order = new List<Guid>();
        if (args.TryGetProperty("pasos", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in arr.EnumerateArray())
            {
                if (e.ValueKind != JsonValueKind.String || !Guid.TryParse(e.GetString(), out var g)) { return Err("'pasos' debe ser una lista de ids de paso."); }
                order.Add(g);
            }
        }
        var current = flow.Steps.Select(s => s.Id).ToHashSet();
        if (order.Count != current.Count || !order.ToHashSet().SetEquals(current))
        {
            return Err("'pasos' debe traer TODOS los ids de paso del motor, cada uno una vez (ver_acciones_filtro).");
        }
        var (saved, serr) = await SaveFlowAsync(f, flow, steps =>
        {
            var byId = steps.ToDictionary(s => s.Id!.Value);
            steps.Clear();
            steps.AddRange(order.Select(id => byId[id]));
        }, ct);
        if (serr is not null) { return Err(serr); }
        return Ok(new { filtro = f.Nombre, pasos = saved!.Steps.OrderBy(s => s.Orden).Select(s => new { paso_id = s.Id, tipo = StepTypeEs(s.StepType), etiqueta = s.Label }) });
    }

    private async Task<McpToolResult> RemoveStepAsync(JsonElement args, CancellationToken ct)
    {
        var (f, flow, step, err) = await ResolveStepAsync(Str(args, "paso"), ct);
        if (err is not null) { return Err(err); }
        var (saved, serr) = await SaveFlowAsync(f!, flow, steps => steps.RemoveAll(s => s.Id == step!.Id), ct);
        if (serr is not null) { return Err(serr); }
        return Ok(new { quitado = true, paso = step!.Label, pasos_restantes = saved!.Steps.Count, encendido = saved.Activo });
    }

    private async Task<McpToolResult> SetFlowOnAsync(JsonElement args, McpActor actor, bool on, CancellationToken ct)
    {
        var (f, ferr) = await ResolveFiltroAsync(Str(args, "filtro"), ct);
        if (ferr is not null) { return Err(ferr); }
        var flow = await _contactFlows!.GetByFiltroAsync(f!.Id, ct);
        if (flow is null) { return Err($"El filtro '{f.Nombre}' no tiene motor de acciones: agrega un paso primero."); }
        if (!on)
        {
            if (!flow.Activo) { return Ok(new { filtro = f.Nombre, encendido = false, nota = "Ya estaba apagado." }); }
            var (off, oerr) = await SaveFlowAsync(f, flow, _ => { }, ct, activo: false);
            if (oerr is not null) { return Err(oerr); }
            await AuditMarketingAsync(actor, "mcp.marketing.acciones.apagar", nameof(ContactWorkflow), off!.Id, new { filtro = f.Nombre }, ct);
            return Ok(new { filtro = f.Nombre, encendido = false });
        }

        if (Bool(args, "confirmar") != true)
        {
            return Err("Encender envia correos/WhatsApp REALES a los contactos del filtro. Muestra al usuario la revision " +
                       "(revisar_acciones_filtro) y repite con confirmar=true solo si lo aprueba.");
        }
        var review = await ReviewFlowAsync(f, flow, ct);
        if (review.Blockers.Count > 0)
        {
            return Err("No se encendio: la revision tiene bloqueos.\n- " + string.Join("\n- ", review.Blockers));
        }
        if (flow.Activo) { return Ok(new { filtro = f.Nombre, encendido = true, nota = "Ya estaba encendido.", revision = review.Payload }); }
        var (saved, serr) = await SaveFlowAsync(f, flow, _ => { }, ct, activo: true);
        if (serr is not null) { return Err(serr); }
        await AuditMarketingAsync(actor, "mcp.marketing.acciones.encender", nameof(ContactWorkflow), saved!.Id,
            new { filtro = f.Nombre, pasos = saved.Steps.Count, alcance = review.Reach }, ct);
        return Ok(new
        {
            filtro = f.Nombre,
            encendido = true,
            alcance_motor = review.Reach,
            nota = "El motor revisa cada minuto y solo envia dentro de las ventanas abiertas; no repite a un contacto en el " +
                   "mismo paso y ventana el mismo dia. Sigue los envios con ultimas_ejecuciones_filtro; para parar, apagar_acciones_filtro.",
            revision = review.Payload
        });
    }

    // ===================== Revision previa =====================

    private sealed record FlowReview(object Payload, List<string> Blockers, int Reach);

    private async Task<FlowReview> ReviewFlowAsync(TerceroFiltro f, ContactWorkflowDto? flow, CancellationToken ct)
    {
        var preview = await _gestor!.PreviewFiltroAsync(StoredCriterios(f.CriteriosJson), 0, ct);
        var bajas = await CountUnsubscribedAsync(preview.Correos, ct);
        var blockers = new List<string>();
        if (flow is null || flow.Steps.Count == 0)
        {
            blockers.Add("El filtro no tiene pasos: agrega uno con agregar_paso_correo o agregar_paso_whatsapp.");
        }
        if (preview.AlcanceMotor == 0)
        {
            blockers.Add("El filtro no alcanza a ningun tercero activo: el motor no enviaria a nadie.");
        }

        var mails = await _db.EmailTemplates.AsNoTracking().Where(t => !t.IsDeleted)
            .Select(t => new { t.Id, t.Nombre, t.Asunto, t.CuerpoHtml, t.Activa }).ToListAsync(ct);
        var lines = await _db.WhatsAppLines.AsNoTracking()
            .Select(l => new { l.Id, l.InstanceName, l.Provider, l.Status }).ToListAsync(ct);
        var was = await _db.WhatsAppTemplates.AsNoTracking()
            .Select(t => new { t.Id, t.Name, t.Status, t.IsActive, t.VariablesJson, t.HeaderType, t.HeaderMediaUrl, t.WhatsAppLineId })
            .ToListAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var steps = new List<object>();
        foreach (var s in (flow?.Steps ?? Array.Empty<ContactWorkflowStepDto>()).OrderBy(x => x.Orden))
        {
            var block = new List<string>();
            var warn = new List<string>();
            int? reach = null;
            switch (s.StepType)
            {
                case ContactWorkflowStepType.Email:
                    reach = Math.Max(0, preview.ConCorreo - bajas);
                    if (bajas > 0) { warn.Add($"{bajas} contacto(s) del filtro dieron de baja su correo: se omiten."); }
                    foreach (var h in s.Schedules)
                    {
                        var tpl = Guid.TryParse(h.TemplateId, out var tid) ? mails.FirstOrDefault(m => m.Id == tid) : null;
                        if (tpl is null) { block.Add("Una ventana no tiene plantilla de correo valida."); continue; }
                        if (!tpl.Activa) { block.Add($"La plantilla '{tpl.Nombre}' esta inactiva."); continue; }
                        var v = EmailTemplateVerifier.Verify(tpl.Asunto, tpl.CuerpoHtml);
                        if (v.Errors > 0) { block.Add($"La plantilla '{tpl.Nombre}' no pasa la verificacion: {v.ErrorDetail().Trim()}"); }
                    }
                    break;
                case ContactWorkflowStepType.WhatsApp:
                    {
                        reach = preview.ConTelefonoValido;
                        var wa = s.WhatsApp;
                        var lineId = wa?.LineaId ?? s.Schedules.Select(h => h.AccountId).FirstOrDefault(a => a is not null);
                        var line = lineId is Guid lid
                            ? lines.FirstOrDefault(l => l.Id == lid)
                            : lines.FirstOrDefault(l => l.Status == WhatsAppLineStatus.Connected);
                        if (line is null) { block.Add(lineId is null ? "No hay linea WhatsApp conectada." : "La linea WhatsApp del paso ya no existe."); break; }
                        if (line.Status != WhatsAppLineStatus.Connected) { block.Add($"La linea '{line.InstanceName}' no esta conectada ({line.Status})."); }
                        if (Ecorex.Application.Tenancy.WhatsAppProviderRules.IsMetaLine(line.Provider))
                        {
                            var tpl = wa?.PlantillaId is Guid pid ? was.FirstOrDefault(t => t.Id == pid) : null;
                            if (tpl is null) { block.Add("La linea es oficial de Meta (YCloud/Gupshup/Cloud): el paso necesita una plantilla aprobada."); break; }
                            if (!tpl.IsActive) { block.Add($"La plantilla '{tpl.Name}' esta archivada."); }
                            if (tpl.Status != WhatsAppTemplateStatus.Approved) { block.Add($"La plantilla '{tpl.Name}' no esta aprobada por Meta ({tpl.Status})."); }
                            if (WhatsAppTemplateComponents.MediaHeaderFormat(tpl.HeaderType) is not null && string.IsNullOrWhiteSpace(tpl.HeaderMediaUrl))
                            {
                                block.Add($"La plantilla '{tpl.Name}' tiene encabezado de {tpl.HeaderType} sin archivo.");
                            }
                            foreach (var token in WaTokens(tpl.VariablesJson))
                            {
                                var source = wa!.Variables is not null && wa.Variables.TryGetValue(token, out var mapped)
                                    ? mapped
                                    : ContactWorkflowWhatsAppFields.DefaultFor(token);
                                if (string.IsNullOrWhiteSpace(source)) { block.Add($"La variable '{token}' de la plantilla no esta mapeada."); }
                            }
                            if (tpl.WhatsAppLineId != line.Id) { block.Add($"La plantilla '{tpl.Name}' es de otra linea."); }
                        }
                        else if (string.IsNullOrWhiteSpace(wa?.Texto))
                        {
                            block.Add("La linea no es oficial de Meta (YCloud/Gupshup/Cloud): el paso necesita 'texto'.");
                        }
                        break;
                    }
                default:
                    warn.Add($"Paso de tipo {StepTypeEs(s.StepType)}: este MCP no lo revisa (se configura en la pantalla).");
                    break;
            }

            if (s.Schedules.Count == 0) { block.Add("No tiene ventanas de horario."); }
            var windows = s.Schedules.Select(h =>
            {
                var state = h.EndDate is DateOnly ed && ed < today ? "vencida"
                    : h.StartDate is DateOnly sd && sd > today ? "futura" : "vigente";
                if (string.IsNullOrWhiteSpace(h.ActiveDays)) { block.Add("Una ventana no tiene dias activos."); }
                if (h.StartTime == h.EndTime) { block.Add("Una ventana tiene la misma hora de inicio y fin."); }
                return new { ventana_id = h.Id, estado = state, horario = WindowText(h) };
            }).ToList();
            if (windows.Count > 0 && windows.All(w => w.estado == "vencida")) { block.Add("Todas las ventanas estan vencidas."); }
            if (reach == 0 && s.StepType is ContactWorkflowStepType.Email or ContactWorkflowStepType.WhatsApp)
            {
                warn.Add("Ningun contacto del filtro tiene " + (s.StepType == ContactWorkflowStepType.Email ? "correo valido sin baja." : "telefono valido."));
            }

            blockers.AddRange(block.Distinct().Select(b => $"Paso {s.Orden + 1} ({s.Label}): {b}"));
            steps.Add(new
            {
                paso_id = s.Id,
                orden = s.Orden + 1,
                tipo = StepTypeEs(s.StepType),
                etiqueta = s.Label,
                alcanzables = reach,
                bloqueos = block.Distinct().ToList(),
                advertencias = warn,
                ventanas = windows
            });
        }

        var payload = new
        {
            filtro = f.Nombre,
            encendido = flow?.Activo ?? false,
            segmento = SegmentOut(preview, bajas),
            pasos = steps,
            bloqueos = blockers,
            listo_para_encender = blockers.Count == 0,
            nota = "Fechas evaluadas en UTC (puede diferir un dia de la zona del tenant cerca de medianoche). El servidor de " +
                   "correo y el saldo de WhatsApp no se verifican aqui: mira ultimas_ejecuciones_filtro despues de encender."
        };
        return new FlowReview(payload, blockers, preview.AlcanceMotor);
    }

    // ===================== Helpers =====================

    private static string ActiveFlowGuard(string filtro)
        => $"El motor de acciones del filtro '{filtro}' esta ENCENDIDO: este cambio aplica de inmediato a envios reales. " +
           "Explicale el cambio al usuario y repite con confirmar=true si lo aprueba, o apaga el motor primero (apagar_acciones_filtro).";

    private async Task<(TerceroFiltro? Filtro, string? Error)> ResolveFiltroAsync(string? key, CancellationToken ct)
    {
        if (key is null) { return (null, "Falta 'filtro' (id o nombre; ver listar_filtros_contactos)."); }
        if (Guid.TryParse(key, out var id))
        {
            var byId = await _db.TerceroFiltros.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            return byId is null ? (null, $"No existe el filtro '{key}'.") : (byId, null);
        }
        var lower = key.Trim().ToLowerInvariant();
        var matches = await _db.TerceroFiltros.AsNoTracking().Where(x => x.Nombre.ToLower() == lower).Take(2).ToListAsync(ct);
        return matches.Count switch
        {
            1 => (matches[0], null),
            0 => (null, $"No existe el filtro '{key}' (ver listar_filtros_contactos)."),
            _ => (null, $"Hay varios filtros llamados '{key}': usa el id.")
        };
    }

    private async Task<(TerceroFiltro? Filtro, ContactWorkflowDto? Flow, ContactWorkflowStepDto? Step, string? Error)> ResolveStepAsync(
        string? key, CancellationToken ct)
    {
        if (key is null || !Guid.TryParse(key, out var stepId)) { return (null, null, null, "Falta 'paso' (id; ver ver_acciones_filtro)."); }
        var filtroId = await _db.ContactWorkflows.AsNoTracking()
            .Where(w => w.Steps.Any(s => s.Id == stepId)).Select(w => (Guid?)w.TerceroFiltroId).FirstOrDefaultAsync(ct);
        if (filtroId is not Guid fid) { return (null, null, null, $"No existe el paso '{key}'."); }
        var f = await _db.TerceroFiltros.AsNoTracking().FirstOrDefaultAsync(x => x.Id == fid, ct);
        var flow = await _contactFlows!.GetByFiltroAsync(fid, ct);
        var step = flow?.Steps.FirstOrDefault(s => s.Id == stepId);
        return f is null || flow is null || step is null ? (null, null, null, $"No existe el paso '{key}'.") : (f, flow, step, null);
    }

    private async Task<(EmailTemplate? Template, string? Error)> ResolveMailTemplateAsync(string? key, CancellationToken ct)
    {
        if (key is null) { return (null, "Falta 'plantilla' (id o nombre; ver opciones_acciones_filtro)."); }
        var q = _db.EmailTemplates.AsNoTracking().Where(t => !t.IsDeleted);
        List<EmailTemplate> found;
        if (Guid.TryParse(key, out var id)) { found = await q.Where(t => t.Id == id).ToListAsync(ct); }
        else
        {
            var lower = key.Trim().ToLowerInvariant();
            found = await q.Where(t => t.Nombre.ToLower() == lower).Take(2).ToListAsync(ct);
        }
        if (found.Count == 0) { return (null, $"No existe la plantilla de correo '{key}'."); }
        if (found.Count > 1) { return (null, $"Hay varias plantillas de correo llamadas '{key}': usa el id."); }
        return found[0].Activa ? (found[0], null) : (null, $"La plantilla de correo '{found[0].Nombre}' esta inactiva.");
    }

    /// <summary>Arma los parametros de WhatsApp de un paso (nuevo o sobre los actuales) y valida linea/plantilla/variables.</summary>
    private async Task<(ContactWorkflowWhatsAppParams? Params, List<string> Warnings, string? Error)> BuildWhatsAppParamsAsync(
        JsonElement args, ContactWorkflowWhatsAppParams? current, CancellationToken ct)
    {
        var warnings = new List<string>();
        var lines = await _db.WhatsAppLines.AsNoTracking()
            .Select(l => new { l.Id, l.InstanceName, l.PhoneNumber, l.Provider, l.Status }).ToListAsync(ct);

        var lineKey = Str(args, "linea");
        var line = lines.FirstOrDefault(l => l.Status == WhatsAppLineStatus.Connected);
        if (current?.LineaId is Guid cur) { line = lines.FirstOrDefault(l => l.Id == cur); }
        if (lineKey is not null)
        {
            var keyDigits = PhoneDigits(lineKey);
            var hits = lines.Where(l => string.Equals(l.Id.ToString(), lineKey, StringComparison.OrdinalIgnoreCase)
                || string.Equals(l.InstanceName, lineKey, StringComparison.OrdinalIgnoreCase)
                || (keyDigits.Length >= 7 && l.PhoneNumber is not null && PhoneDigits(l.PhoneNumber).EndsWith(keyDigits, StringComparison.Ordinal)))
                .Take(2).ToList();
            line = hits.Count == 1 ? hits[0] : null;
        }
        if (line is null)
        {
            return (null, warnings, lineKey is not null ? $"No encontre una (sola) linea '{lineKey}' (opciones_acciones_filtro)."
                : "No hay linea WhatsApp conectada: pasa 'linea'.");
        }
        if (line.Status != WhatsAppLineStatus.Connected) { warnings.Add($"La linea '{line.InstanceName}' no esta conectada: bloqueara el encendido."); }

        var templateId = current?.PlantillaId;
        var texto = args.TryGetProperty("texto", out _) ? Str(args, "texto") : current?.Texto;
        var variables = current?.Variables is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(current.Variables, StringComparer.OrdinalIgnoreCase);
        if (args.TryGetProperty("variables", out var vars) && vars.ValueKind == JsonValueKind.Object)
        {
            variables.Clear();
            foreach (var p in vars.EnumerateObject())
            {
                var src = p.Value.ValueKind == JsonValueKind.String ? (p.Value.GetString() ?? string.Empty).Trim() : string.Empty;
                if (src.Length == 0) { continue; }
                var known = src.StartsWith(ContactWorkflowWhatsAppFields.FixedPrefix, StringComparison.Ordinal)
                    || ContactWorkflowWhatsAppFields.All.Any(x => x.Key == src.ToLowerInvariant());
                if (!known) { return (null, warnings, $"Variable '{p.Name}': '{src}' no es un campo (nombre, empresa, cargo, ciudad, correo, telefono) ni 'txt:...'."); }
                variables[p.Name] = src.StartsWith(ContactWorkflowWhatsAppFields.FixedPrefix, StringComparison.Ordinal) ? src : src.ToLowerInvariant();
            }
        }

        var meta = Ecorex.Application.Tenancy.WhatsAppProviderRules.IsMetaLine(line.Provider);
        if (Str(args, "plantilla") is { } tkey)
        {
            var tpls = await _db.WhatsAppTemplates.AsNoTracking()
                .Select(t => new { t.Id, t.Name, t.Language, t.Status, t.IsActive, t.WhatsAppLineId, t.VariablesJson }).ToListAsync(ct);
            var match = Guid.TryParse(tkey, out var tid)
                ? tpls.Where(t => t.Id == tid).ToList()
                : tpls.Where(t => string.Equals(t.Name, tkey, StringComparison.OrdinalIgnoreCase) && t.WhatsAppLineId == line.Id && t.IsActive).ToList();
            if (match.Count != 1)
            {
                return (null, warnings, match.Count == 0
                    ? $"No encontre la plantilla WhatsApp '{tkey}' activa en la linea '{line.InstanceName}'."
                    : $"La plantilla '{tkey}' existe en varios idiomas: usa el id.");
            }
            var tpl = match[0];
            if (tpl.WhatsAppLineId != line.Id) { return (null, warnings, $"La plantilla '{tpl.Name}' es de otra linea: elige una de '{line.InstanceName}'."); }
            if (tpl.Status != WhatsAppTemplateStatus.Approved) { warnings.Add($"La plantilla '{tpl.Name}' no esta aprobada ({tpl.Status}): no se enviara y bloqueara el encendido."); }
            var tokens = WaTokens(tpl.VariablesJson);
            var unknown = variables.Keys.Where(k => !tokens.Contains(k, StringComparer.OrdinalIgnoreCase)).ToList();
            if (unknown.Count > 0) { return (null, warnings, $"La plantilla '{tpl.Name}' no tiene las variables: {string.Join(", ", unknown)} (tiene: {string.Join(", ", tokens)})."); }
            foreach (var t in tokens.Where(t => !variables.ContainsKey(t) && string.IsNullOrEmpty(ContactWorkflowWhatsAppFields.DefaultFor(t))))
            {
                warnings.Add($"La variable '{t}' no esta mapeada: mapeala con 'variables' o el paso no enviara.");
            }
            templateId = tpl.Id;
        }

        if (meta && templateId is null)
        {
            return (null, warnings, $"La linea '{line.InstanceName}' es {line.Provider}: Meta solo acepta plantillas APROBADAS fuera de 24 h. Pasa 'plantilla'.");
        }
        if (!meta && string.IsNullOrWhiteSpace(texto))
        {
            return (null, warnings, $"La linea '{line.InstanceName}' es {line.Provider}: pasa 'texto' (mensaje con {{nombre}}, {{empresa}}...).");
        }
        return (new ContactWorkflowWhatsAppParams(line.Id, meta ? null : texto, meta ? templateId : null,
            variables.Count > 0 ? variables : null), warnings, null);
    }

    private static ContactWorkflowEmailParams? EmailParams(JsonElement args, ContactWorkflowEmailParams? current)
    {
        string? Pick(string name, string? cur) => args.TryGetProperty(name, out _) ? Str(args, name) : cur;
        var nombre = Pick("remitente_nombre", current?.RemitenteNombre);
        var correo = Pick("remitente_correo", current?.RemitenteCorreo);
        var responder = Pick("responder_a", current?.ResponderA);
        return nombre is null && correo is null && responder is null ? null : new ContactWorkflowEmailParams(nombre, correo, responder);
    }

    /// <summary>Lee una ventana del argumento (o la de por defecto si no viene).</summary>
    private static (SaveContactWorkflowScheduleRequest? Window, string? Error) ParseWindow(JsonElement? el, string? templateId, Guid? accountId)
    {
        DateOnly? desde = null, hasta = null;
        var inicio = new TimeOnly(9, 0);
        var fin = new TimeOnly(18, 0);
        var dias = "1,2,3,4,5";
        int? repetir = null, paquete = null;
        if (el is JsonElement w && w.ValueKind == JsonValueKind.Object)
        {
            if (Str(w, "desde") is { } d)
            {
                if (!DateOnly.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dd)) { return (null, $"'desde' no es una fecha yyyy-MM-dd: {d}"); }
                desde = dd;
            }
            if (Str(w, "hasta") is { } h)
            {
                if (!DateOnly.TryParseExact(h, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var hh)) { return (null, $"'hasta' no es una fecha yyyy-MM-dd: {h}"); }
                hasta = hh;
            }
            if (desde is DateOnly a && hasta is DateOnly b && b < a) { return (null, "'hasta' es anterior a 'desde'."); }
            if (Str(w, "hora_inicio") is { } hi)
            {
                if (!TryTime(hi, out inicio)) { return (null, $"'hora_inicio' no es HH:mm: {hi}"); }
            }
            if (Str(w, "hora_fin") is { } hf)
            {
                if (!TryTime(hf, out fin)) { return (null, $"'hora_fin' no es HH:mm: {hf}"); }
            }
            if (w.TryGetProperty("dias", out var ds))
            {
                var list = new SortedSet<int>();
                if (ds.ValueKind == JsonValueKind.Array)
                {
                    foreach (var x in ds.EnumerateArray())
                    {
                        if (!x.TryGetInt32(out var n) || n is < 1 or > 7) { return (null, "'dias' son numeros 1 (lunes) a 7 (domingo)."); }
                        list.Add(n);
                    }
                }
                else if (ds.ValueKind == JsonValueKind.String)
                {
                    foreach (var part in (ds.GetString() ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        if (!int.TryParse(part, out var n) || n is < 1 or > 7) { return (null, "'dias' son numeros 1 (lunes) a 7 (domingo)."); }
                        list.Add(n);
                    }
                }
                if (list.Count == 0) { return (null, "'dias' necesita al menos un dia."); }
                dias = string.Join(",", list);
            }
            repetir = Int(w, "repetir_cada_min");
            if (repetir is < 1) { return (null, "'repetir_cada_min' debe ser 1 o mas."); }
            paquete = Int(w, "paquete");
            if (paquete is < 1 or > 500) { return (null, "'paquete' va de 1 a 500."); }
        }
        if (inicio == fin) { return (null, "La hora de inicio y fin de la ventana no pueden ser iguales."); }
        return (new SaveContactWorkflowScheduleRequest(desde, hasta, inicio, fin, dias, templateId, accountId, repetir, paquete), null);
    }

    private static bool TryTime(string s, out TimeOnly t)
        => TimeOnly.TryParseExact(s.Trim(), new[] { "HH:mm", "H:mm" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out t);

    /// <summary>Guarda el motor del filtro aplicando <paramref name="mutate"/> a la lista de pasos (crea el motor APAGADO si no existe).</summary>
    private async Task<(ContactWorkflowDto? Flow, string? Error)> SaveFlowAsync(TerceroFiltro f, ContactWorkflowDto? flow,
        Action<List<SaveContactWorkflowStepRequest>> mutate, CancellationToken ct, bool? activo = null)
    {
        var steps = flow?.Steps.OrderBy(s => s.Orden).Select(ToStepRequest).ToList() ?? new List<SaveContactWorkflowStepRequest>();
        mutate(steps);
        var name = flow?.Nombre ?? $"Acciones - {f.Nombre}";
        var res = await _contactFlows!.SaveAsync(f.Id, new SaveContactWorkflowRequest(name, activo ?? flow?.Activo ?? false, steps), ct);
        return res.IsOk && res.Value is not null ? (res.Value, null) : (null, res.Error ?? "No se pudo guardar el motor de acciones.");
    }

    private static SaveContactWorkflowStepRequest ToStepRequest(ContactWorkflowStepDto s)
        => new(s.StepType, s.Label, s.Call, s.Schedules.Select(ToScheduleRequest).ToList(), s.WhatsApp, s.Id, s.Email,
            s.Enrich);

    private static readonly HashSet<string> PacingArgs = new(StringComparer.Ordinal)
    {
        "tope_por_dia", "repeticion", "repetir_cada_dias"
    };

    /// <summary>
    /// Ritmo pedido por el MCP (ADR-0256) sobre el actual del paso. Null si no se envio ninguno de sus campos.
    /// tope_por_dia 0 = sin tope.
    /// </summary>
    private static (ContactWorkflowPacing? Pacing, string? Error) PacingFromArgs(JsonElement args, ContactWorkflowPacing? current)
    {
        if (!args.EnumerateObject().Any(p => PacingArgs.Contains(p.Name))) { return (null, null); }
        var cur = current ?? new ContactWorkflowPacing();
        var tope = cur.TopePorDia;
        if (Int(args, "tope_por_dia") is int t) { tope = t <= 0 ? null : t; }
        var mode = cur.Repeticion;
        if (Str(args, "repeticion") is { } r)
        {
            switch (r.Trim().ToLowerInvariant())
            {
                case "cada_dia": mode = ContactRepeatMode.Daily; break;
                case "una_vez": mode = ContactRepeatMode.Once; break;
                case "cada_n_dias": mode = ContactRepeatMode.AfterDays; break;
                default: return (null, "'repeticion' debe ser cada_dia, una_vez o cada_n_dias.");
            }
        }
        var dias = Int(args, "repetir_cada_dias") ?? cur.RepetirCadaDias;
        var (value, error) = ContactWorkflowPacing.Normalize(new ContactWorkflowPacing(tope, mode, dias));
        return (value, error);
    }

    private static string RepeticionEs(ContactRepeatMode mode) => mode switch
    {
        ContactRepeatMode.Once => "una_vez",
        ContactRepeatMode.AfterDays => "cada_n_dias",
        _ => "cada_dia"
    };

    private static SaveContactWorkflowScheduleRequest ToScheduleRequest(ContactWorkflowScheduleDto h)
        => new(h.StartDate, h.EndDate, h.StartTime, h.EndTime, h.ActiveDays, h.TemplateId, h.AccountId, h.RepeatEvery, h.PackageSize, h.Id);

    private async Task<(Dictionary<Guid, string> Mails, Dictionary<Guid, string> Lines, Dictionary<Guid, (string Name, string Status)> Was)> LookupNamesAsync(CancellationToken ct)
    {
        var mails = await _db.EmailTemplates.AsNoTracking().Select(t => new { t.Id, t.Nombre }).ToListAsync(ct);
        var lines = await _db.WhatsAppLines.AsNoTracking().Select(l => new { l.Id, l.InstanceName }).ToListAsync(ct);
        var was = await _db.WhatsAppTemplates.AsNoTracking().Select(t => new { t.Id, t.Name, t.Status }).ToListAsync(ct);
        return (mails.ToDictionary(x => x.Id, x => x.Nombre), lines.ToDictionary(x => x.Id, x => x.InstanceName),
            was.ToDictionary(x => x.Id, x => (x.Name, x.Status.ToString())));
    }

    private static object StepOut(ContactWorkflowStepDto s,
        (Dictionary<Guid, string> Mails, Dictionary<Guid, string> Lines, Dictionary<Guid, (string Name, string Status)> Was) n)
        => new
        {
            paso_id = s.Id,
            orden = s.Orden + 1,
            tipo = StepTypeEs(s.StepType),
            etiqueta = s.Label,
            ritmo = new
            {
                tope_por_dia = s.Pacing?.TopePorDia,
                repeticion = RepeticionEs(s.Pacing?.Repeticion ?? ContactRepeatMode.Daily),
                repetir_cada_dias = s.Pacing?.RepetirCadaDias
            },
            correo = s.StepType == ContactWorkflowStepType.Email
                ? new
                {
                    remitente_nombre = s.Email?.RemitenteNombre,
                    remitente_correo = s.Email?.RemitenteCorreo,
                    responder_a = s.Email?.ResponderA
                }
                : null,
            whatsapp = s.WhatsApp is { } wa
                ? new
                {
                    linea_id = wa.LineaId,
                    linea = wa.LineaId is Guid l && n.Lines.TryGetValue(l, out var ln) ? ln : null,
                    plantilla_id = wa.PlantillaId,
                    plantilla = wa.PlantillaId is Guid p && n.Was.TryGetValue(p, out var pn) ? pn.Name : null,
                    plantilla_estado = wa.PlantillaId is Guid p2 && n.Was.TryGetValue(p2, out var ps) ? ps.Status : null,
                    texto = wa.Texto,
                    variables = wa.Variables
                }
                : null,
            ventanas = s.Schedules.Select(h => new
            {
                ventana_id = h.Id,
                desde = h.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                hasta = h.EndDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                hora_inicio = h.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                hora_fin = h.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture),
                dias = h.ActiveDays,
                repetir_cada_min = h.RepeatEvery,
                paquete = h.PackageSize ?? 50,
                plantilla_correo = s.StepType == ContactWorkflowStepType.Email && Guid.TryParse(h.TemplateId, out var t) && n.Mails.TryGetValue(t, out var tn) ? tn : null
            })
        };

    private static string WindowText(ContactWorkflowScheduleDto h)
        => $"{h.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture)}-{h.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture)} dias {h.ActiveDays}" +
           (h.StartDate is DateOnly a ? $" desde {a.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}" : string.Empty) +
           (h.EndDate is DateOnly b ? $" hasta {b.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}" : string.Empty);

    private static string StepTypeEs(ContactWorkflowStepType t) => t switch
    {
        ContactWorkflowStepType.Email => "correo",
        ContactWorkflowStepType.WhatsApp => "whatsapp",
        ContactWorkflowStepType.Llamada => "llamada",
        ContactWorkflowStepType.Conectar => "conectar",
        ContactWorkflowStepType.MensajeRed => "mensaje_red",
        _ => t.ToString().ToLowerInvariant()
    };

    private static object CriterioOut(FiltroCriterio c)
        => new { campo = c.Campo, operador = c.Operador, valor = c.Valor, conector = c.Conector };

    private static object SegmentOut(FiltroPreviewDto p, int bajas) => new
    {
        conteo = p.Conteo,
        alcance_motor = p.AlcanceMotor,
        prospectos_sin_promover = p.ProspectosSinPromover,
        con_correo = p.ConCorreo,
        con_correo_de_baja = bajas,
        con_telefono_valido = p.ConTelefonoValido,
        nota = p.ProspectosSinPromover > 0
            ? $"{p.ProspectosSinPromover} prospecto(s) cuentan en el gestor pero el motor no les envia (solo terceros)."
            : null
    };

    private async Task<int> CountUnsubscribedAsync(IReadOnlyList<string> correos, CancellationToken ct)
    {
        if (_unsubscribes is null || correos.Count == 0) { return 0; }
        var set = await _unsubscribes.GetUnsubscribedSetAsync(ct);
        return correos.Count(c => set.Contains(c));
    }

    private static readonly JsonSerializerOptions CriteriosJson = new(JsonSerializerDefaults.Web);

    private static IReadOnlyList<FiltroCriterio> StoredCriterios(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<FiltroCriterio>(); }
        try { return JsonSerializer.Deserialize<List<FiltroCriterio>>(json, CriteriosJson) ?? new List<FiltroCriterio>(); }
        catch (JsonException) { return Array.Empty<FiltroCriterio>(); }
    }

    /// <summary>Lee y VALIDA 'criterios' (campo conocido, operador soportado, valor cuando hace falta). null = no vino.</summary>
    private async Task<(List<FiltroCriterio>? Criterios, string? Error)> ParseCriteriosAsync(JsonElement args, CancellationToken ct)
    {
        if (!args.TryGetProperty("criterios", out var arr)) { return (null, null); }
        if (arr.ValueKind != JsonValueKind.Array) { return (null, "'criterios' debe ser una lista."); }
        HashSet<string>? fichaKeys = null;
        var list = new List<FiltroCriterio>();
        var i = 0;
        foreach (var c in arr.EnumerateArray())
        {
            i++;
            if (c.ValueKind != JsonValueKind.Object) { return (null, $"Criterio {i}: debe ser un objeto {{campo, operador, valor, conector}}."); }
            var campo = Str(c, "campo");
            if (campo is null) { return (null, $"Criterio {i}: falta 'campo'."); }
            string campoNorm;
            if (TerceroFichaValues.FieldKeyOf(campo) is { } key)
            {
                if (_fields is not null)
                {
                    fichaKeys ??= (await _fields.ListFieldsAsync(ct)).Select(f => f.FieldKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (!fichaKeys.Contains(key)) { return (null, $"Criterio {i}: el campo de ficha '{key}' no existe (campos_filtro_contactos)."); }
                }
                campoNorm = "f:" + key;
            }
            else
            {
                var low = campo.Trim().ToLowerInvariant();
                if (low == "email") { low = "correo"; }
                if (!ContactFilterEvaluator.CamposFijos.Contains(low))
                {
                    return (null, $"Criterio {i}: campo desconocido '{campo}'. Campos fijos: {string.Join(", ", ContactFilterEvaluator.CamposFijos)}; de ficha: f:clave.");
                }
                campoNorm = low;
            }
            var opRaw = Str(c, "operador");
            var op = ContactFilterEvaluator.NormalizeOp(opRaw);
            if (!ContactFilterEvaluator.Operadores.Contains(op))
            {
                return (null, $"Criterio {i}: operador no valido '{opRaw}'. Usa: {string.Join(" | ", ContactFilterEvaluator.Operadores)}.");
            }
            var valor = Str(c, "valor") ?? string.Empty;
            if (!ContactFilterEvaluator.SinValor(op) && valor.Length == 0) { return (null, $"Criterio {i}: el operador {op} necesita 'valor'."); }
            var conector = (Str(c, "conector") ?? "Y").Trim().ToUpperInvariant() switch
            {
                "Y" or "AND" => "Y",
                "O" or "OR" => "O",
                _ => null
            };
            if (conector is null) { return (null, $"Criterio {i}: 'conector' es Y u O."); }
            list.Add(new FiltroCriterio(campoNorm, op, ContactFilterEvaluator.SinValor(op) ? string.Empty : valor, conector));
        }
        return (list, null);
    }

    /// <summary>Tokens de una plantilla de WhatsApp (VariablesJson guarda [{Token, Example}] en PascalCase o camelCase).</summary>
    private static List<string> WaTokens(string? variablesJson)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(variablesJson)) { return result; }
        try
        {
            using var doc = JsonDocument.Parse(variablesJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) { return result; }
            foreach (var v in doc.RootElement.EnumerateArray())
            {
                if (v.ValueKind != JsonValueKind.Object) { continue; }
                foreach (var p in v.EnumerateObject())
                {
                    if (string.Equals(p.Name, "token", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(p.Value.GetString()))
                    {
                        result.Add(p.Value.GetString()!.Trim());
                    }
                }
            }
        }
        catch (JsonException) { }
        return result;
    }

    private static string PhoneDigits(string s) => new(s.Where(char.IsDigit).ToArray());

    private async Task AuditMarketingAsync(McpActor actor, string action, string entity, Guid? entityId, object data, CancellationToken ct)
    {
        if (_audit is null) { return; }
        _audit.Write(actor.PlatformUserId, action, entity, entityId, previousValue: null, newValue: data,
            tenantId: actor.TenantId, reason: "mcp-marketing");
        await _db.SaveChangesAsync(ct);
    }
}
