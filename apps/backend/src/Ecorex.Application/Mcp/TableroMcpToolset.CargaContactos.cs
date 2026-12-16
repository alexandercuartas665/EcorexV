using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Directorio;
using Ecorex.Application.Directorio.CargaMasiva;
using Ecorex.Application.Roles;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Mcp;

/// <summary>
/// Carga masiva de contactos del Directorio (ADR-0247). Uno por uno, la IA tarda una llamada por contacto; aqui solo pide un
/// enlace, los datos van directo a la API y ella consulta la simulacion, confirma y ve el resultado.
/// Permisos: los del Directorio (ver, crear empresa/persona, editar y, para deshacer, dar de baja).
/// </summary>
public sealed partial class TableroMcpToolset
{
    private bool HasCarga => _carga is not null;

    private static readonly HashSet<string> CargaReadOnly = new(StringComparer.Ordinal) { "estado_carga_contactos" };
    private static readonly HashSet<string> CargaDestructive = new(StringComparer.Ordinal) { "deshacer_carga_contactos" };
    private static readonly HashSet<string> CargaToolNames = new(StringComparer.Ordinal)
    {
        "preparar_carga_contactos", "estado_carga_contactos", "confirmar_carga_contactos", "deshacer_carga_contactos"
    };

    private static readonly AiToolSpec[] CargaSpecs =
    {
        new("preparar_carga_contactos",
            "CARGA MASIVA de contactos del Directorio: crear o actualizar muchos a la vez (hasta 20.000 filas por archivo). Usala " +
            "SIEMPRE que sean mas de unos 10, en vez de repetir crear_contacto o editar_contacto. Devuelve 'enlace' (la persona lo " +
            "abre y sube su Excel o CSV) y 'api_url' (si TU ejecutas codigo con internet, sube tu mismo: curl -X PUT --data-binary " +
            "@contactos.csv \"<api_url>\"; tambien recibe JSON: [{\"nombre\":\"...\",\"telefono\":\"...\"}]), y la lista de 'campos' " +
            "validos, incluidos los propios de la ficha. Al subir se SIMULA y no se guarda nada; luego confirmar_carga_contactos. " +
            "'modo': llenar_vacios (defecto: en los que ya existen solo completa lo que esta en blanco) o reemplazar (los datos del " +
            "archivo mandan; confirmalo antes con la persona). Una celda vacia nunca borra.",
            Obj(""" "modo":{"type":"string","enum":["llenar_vacios","reemplazar"]},"crear":{"type":"boolean","description":"crear los que no existen (defecto true)"},"actualizar":{"type":"boolean","description":"actualizar los que ya existen (defecto true)"},"columnas":{"type":"object","description":"solo si un encabezado no se reconoce: {\"Encabezado del archivo\":\"campo\"}; \"ignorar\" para saltar la columna","additionalProperties":{"type":"string"}},"valores_fijos":{"type":"object","description":"datos iguales para las filas que no los traen, ej. {\"tipo\":\"persona\",\"perfiles\":\"cliente\",\"ciudad\":\"Bogota\"}","additionalProperties":{"type":"string"}},"minutos":{"type":"integer","minimum":5,"maximum":120,"description":"vigencia del enlace (defecto 60)"} """)),
        new("estado_carga_contactos",
            "En que va una carga masiva: simulacion (cuantos se crean, se actualizan, quedan igual, estan repetidos, hay que revisar o " +
            "tienen error), avance al guardar y resultado. Sin 'carga_id' lista las ultimas. Con 'ver' trae filas: problemas (error, " +
            "revisar, repetida, omitida), avisos, crear o actualizar (con el antes y el despues); pagina con 'desde'. 'reporte_url' " +
            "descarga en CSV las filas que no entran, listas para corregir.",
            Obj(""" "carga_id":{"type":"string"},"ver":{"type":"string","enum":["problemas","avisos","crear","actualizar"]},"desde":{"type":"integer","minimum":0},"cuantas":{"type":"integer","minimum":1,"maximum":100} """)),
        new("confirmar_carga_contactos",
            "GUARDA en el Directorio una carga ya simulada, en segundo plano. Muestra antes la simulacion (estado_carga_contactos) y exige " +
            "la 'huella' de ESA simulacion (viene ahi; cambia si suben otro archivo, y entonces hay que mostrarla de nuevo) y confirmar=true " +
            "con la aprobacion de la persona. Solo entran las filas por crear o actualizar; las de error, revisar y " +
            "repetidas no. Despues consulta estado_carga_contactos hasta 'terminada'.",
            Obj(""" "carga_id":{"type":"string"},"huella":{"type":"string","description":"la de estado_carga_contactos que se le mostro a la persona"},"confirmar":{"type":"boolean"} """, "carga_id", "huella", "confirmar")),
        new("deshacer_carga_contactos",
            "Deshace una carga ya guardada (hasta 30 dias despues): da de baja los contactos que creo y devuelve los datos que cambio. Lo " +
            "que alguien modifico despues, o ya tiene tareas, se conserva. Exige confirmar=true con la aprobacion de la persona.",
            Obj(""" "carga_id":{"type":"string"},"confirmar":{"type":"boolean"} """, "carga_id", "confirmar")),
    };

    private async Task<McpToolResult> ExecuteCargaAsync(string tool, JsonElement args, McpActor actor, CancellationToken ct)
    {
        var perms = _roles is null ? EffectivePermissions.UnrestrictedAccess()
            : await _roles.ResolveEffectivePermissionsAsync(actor.PlatformUserId, ct);
        if (Need(perms, PermissionAction.View, "consultar el Directorio") is { } no) { return Err(no); }
        return tool switch
        {
            "preparar_carga_contactos" => await PrepararCargaAsync(args, actor, perms, ct),
            "estado_carga_contactos" => await EstadoCargaAsync(args, actor, ct),
            "confirmar_carga_contactos" => await ConfirmarCargaAsync(args, perms, ct),
            "deshacer_carga_contactos" => await DeshacerCargaAsync(args, perms, ct),
            _ => Err($"Herramienta desconocida: {tool}")
        };
    }

    private async Task<McpToolResult> PrepararCargaAsync(JsonElement args, McpActor actor, EffectivePermissions perms, CancellationToken ct)
    {
        var modo = Str(args, "modo") ?? "llenar_vacios";
        if (modo is not ("llenar_vacios" or "reemplazar")) { return Err("'modo' es llenar_vacios o reemplazar."); }
        var crear = Bool(args, "crear") ?? true;
        var actualizar = Bool(args, "actualizar") ?? true;
        if (crear && !CanCreatePerson(perms) && !perms.Can(DirectorioSubPermisos.CrearEmpresa, PermissionAction.Create))
        {
            return Err("Tu usuario no tiene permiso para crear contactos en el Directorio. Para solo actualizar usa crear=false.");
        }
        if (actualizar && Need(perms, PermissionAction.Edit, "editar contactos del Directorio") is { } no) { return Err(no + " Para solo crear usa actualizar=false."); }

        var (carga, error) = await _carga!.PrepararAsync(new ContactBulkPedido(modo == "reemplazar", crear, actualizar,
            TextMap(args, "columnas"), TextMap(args, "valores_fijos"), Int(args, "minutos") ?? 60), actor.PlatformUserId, ct);
        if (carga is null) { return Err(error!); }
        return Ok(new
        {
            ok = true,
            carga_id = carga.Id,
            enlace = carga.Url,
            api_url = carga.ApiUrl,
            vence_utc = carga.VenceUtc.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
            modo,
            crear,
            actualizar,
            archivo = $"Excel (.xlsx, hasta {ContactBulkArchivo.TopeBytesExcel / (1024 * 1024)} MB), CSV o JSON (hasta {ContactBulkArchivo.TopeBytes / (1024 * 1024)} MB), " +
                $"maximo {ContactBulkArchivo.TopeFilas} filas. La primera fila son los encabezados.",
            campos = carga.Campos,
            reglas = new[]
            {
                "A cada fila se le busca su contacto por id, documento, telefono o correo y, si no trae ninguno que coincida, por el nombre exacto. Si hay duda, la fila queda en 'revisar' y no se guarda.",
                "tipo = empresa o persona. Obligatorio para los nuevos cuando no se deduce; se puede fijar con valores_fijos.",
                "empresa = nombre, NIT o id de la empresa de esa persona; debe existir o venir como otra fila del mismo archivo.",
                "Un telefono, correo, fecha, numero u opcion de lista que no se entiende es un error de esa fila, no se adivina."
            },
            siguiente = "Dale el 'enlace' a la persona (o sube tu con 'api_url', que ya responde la simulacion; con miles de filas puede tardar: si se corta la espera, no subas de nuevo) y llama estado_carga_contactos con este carga_id.",
            nota = "Quien tenga el enlace puede subir un archivo a esta carga: no lo publiques. Nada se guarda sin confirmar."
        }) with
        {
            AuditAfter = new { carga_id = carga.Id, modo, crear, actualizar, vence = carga.VenceUtc }
        };
    }

    private async Task<McpToolResult> EstadoCargaAsync(JsonElement args, McpActor actor, CancellationToken ct)
    {
        if (Str(args, "carga_id") is null)
        {
            var ultimas = await _carga!.UltimasAsync(10, ct);
            return Ok(new { total = ultimas.Count, cargas = ultimas.Select(ContactBulkSalida.Estado) });
        }
        if (GuidArg(args, "carga_id") is not Guid id || await _carga!.VerAsync(id, ct) is not { } v) { return Err("No existe esa carga. Sin carga_id se listan las ultimas."); }

        var ver = Str(args, "ver");
        ContactBulkAccion[]? acciones = ver switch
        {
            "problemas" => [ContactBulkAccion.Error, ContactBulkAccion.Revisar, ContactBulkAccion.Repetida, ContactBulkAccion.Omitida],
            "crear" => [ContactBulkAccion.Crear],
            "actualizar" => [ContactBulkAccion.Actualizar],
            _ => null
        };
        if (ver is not (null or "problemas" or "avisos" or "crear" or "actualizar")) { return Err("'ver' es problemas, avisos, crear o actualizar."); }
        // Sin pedir nada se adelantan los primeros problemas: es lo que hay que corregir.
        var desde = Math.Max(0, Int(args, "desde") ?? 0);
        var (total, filas) = await _carga.FilasAsync(id, ver is null ? [ContactBulkAccion.Error, ContactBulkAccion.Revisar] : acciones, ver == "avisos", desde,
            Math.Clamp(Int(args, "cuantas") ?? (ver is null ? 10 : 40), 1, 100), ct);
        var conProblemas = v.Resumen.Filas.Any(p => p.Key is nameof(ContactBulkAccion.Error) or nameof(ContactBulkAccion.Revisar) or nameof(ContactBulkAccion.Repetida) or nameof(ContactBulkAccion.Omitida));
        return Ok(new
        {
            carga = ContactBulkSalida.Estado(v),
            filas = v.Total == 0 ? null : new
            {
                ver = ver ?? "errores y por revisar",
                total,
                desde,
                lista = filas.Select(f => new
                {
                    fila = f.Fila,
                    resultado = ContactBulkSalida.Clave(f.Accion),
                    nombre = f.Nombre,
                    contacto_id = f.ContactoId,
                    motivo = f.Mensaje,
                    aviso = f.Aviso,
                    cambios = f.Despues.Count == 0 ? null : f.Despues.ToDictionary(p => p.Key, p => new { antes = f.Antes.GetValueOrDefault(p.Key), despues = p.Value })
                })
            },
            reporte_url = conProblemas ? _carga.EnlaceReporte(id, actor.PlatformUserId) : null
        });
    }

    private async Task<McpToolResult> ConfirmarCargaAsync(JsonElement args, EffectivePermissions perms, CancellationToken ct)
    {
        if (GuidArg(args, "carga_id") is not Guid id || await _carga!.VerAsync(id, ct) is not { } v) { return Err("No existe esa carga."); }
        var nuevos = v.Resumen.Filas.GetValueOrDefault(nameof(ContactBulkAccion.Crear));
        var cambian = v.Resumen.Filas.GetValueOrDefault(nameof(ContactBulkAccion.Actualizar));
        if (Bool(args, "confirmar") != true)
        {
            return Err($"Falta confirmar=true. Esta carga crea {nuevos} contacto(s) y actualiza {cambian}: muestrale la simulacion a la persona y espera su aprobacion.");
        }
        if (Str(args, "huella") is not { } huella) { return Err("Falta 'huella': la trae estado_carga_contactos junto a la simulacion que se le mostro a la persona."); }
        if (v.Resumen.NuevasEmpresas > 0 && !perms.Can(DirectorioSubPermisos.CrearEmpresa, PermissionAction.Create)) { return Err("Tu usuario no tiene permiso para crear empresas en el Directorio."); }
        if (v.Resumen.NuevasPersonas > 0 && !CanCreatePerson(perms)) { return Err("Tu usuario no tiene permiso para crear personas en el Directorio."); }
        if (cambian > 0 && Need(perms, PermissionAction.Edit, "editar contactos del Directorio") is { } no) { return Err(no); }
        if (await _carga.ConfirmarAsync(id, huella, ct) is { } error) { return Err(error); }
        return Ok(new
        {
            ok = true,
            carga_id = id,
            estado = "guardando",
            por_crear = nuevos,
            por_actualizar = cambian,
            siguiente = "Se guarda en segundo plano (unos segundos por cada mil filas). Consulta estado_carga_contactos hasta que diga 'terminada'."
        }) with
        {
            AuditAfter = new { carga_id = id, huella, archivo = v.Archivo, por_crear = nuevos, por_actualizar = cambian }
        };
    }

    private async Task<McpToolResult> DeshacerCargaAsync(JsonElement args, EffectivePermissions perms, CancellationToken ct)
    {
        if (Need(perms, PermissionAction.Edit, "editar contactos del Directorio") is { } no) { return Err(no); }
        if (Need(perms, PermissionAction.Delete, "dar de baja contactos del Directorio") is { } noBaja) { return Err(noBaja); }
        if (GuidArg(args, "carga_id") is not Guid id || await _carga!.VerAsync(id, ct) is not { } v) { return Err("No existe esa carga."); }
        if (Bool(args, "confirmar") != true)
        {
            return Err("Falta confirmar=true: se dan de baja los contactos que creo esta carga y se devuelven los datos que cambio. Pide la aprobacion de la persona.");
        }
        if (await _carga.DeshacerAsync(id, ct) is { } error) { return Err(error); }
        return Ok(new { ok = true, carga_id = id, estado = "deshaciendo", siguiente = "Consulta estado_carga_contactos hasta que diga 'deshecha'." }) with
        {
            AuditAfter = new { carga_id = id, archivo = v.Archivo }
        };
    }

    /// <summary>Objeto de textos ({"clave":"valor"}). Los numeros y si/no se aceptan como texto.</summary>
    private static Dictionary<string, string>? TextMap(JsonElement args, string name)
    {
        if (!args.TryGetProperty(name, out var o) || o.ValueKind != JsonValueKind.Object) { return null; }
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var p in o.EnumerateObject())
        {
            var v = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.ValueKind == JsonValueKind.Null ? null : p.Value.GetRawText();
            if (!string.IsNullOrWhiteSpace(v)) { d[p.Name] = v.Trim(); }
        }
        return d;
    }
}
