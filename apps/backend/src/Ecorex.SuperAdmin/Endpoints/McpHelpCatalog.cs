using Ecorex.Application.Tenancy;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Ayuda general de /conectar-ia: agrupa por AREA las herramientas REALES que expone cada servidor MCP de ECOREX
/// (tableros, maquetas, WhatsApp). Los nombres y descripciones salen del catalogo vivo (GetSpecs), asi la ayuda no se
/// desactualiza cuando se agregan herramientas: lo que no encaje en un area conocida cae en "Otras herramientas".
/// </summary>
public static class McpHelpCatalog
{
    /// <summary>Area de la ayuda: titulo, resumen en lenguaje de negocio y ejemplos para pedirle a la IA.</summary>
    public sealed record Area(string Key, string Title, string Icon, string Summary, IReadOnlyList<string> Examples);

    /// <summary>Herramienta de un area, con su descripcion corta y si solo lee o pide confirmacion.</summary>
    public sealed record Tool(string Name, string Description, bool ReadOnly, bool Destructive);

    /// <summary>Area con sus herramientas, lista para pintar.</summary>
    public sealed record Group(Area Area, string Server, IReadOnlyList<Tool> Tools);

    public const string Other = "otras";

    public static readonly IReadOnlyList<Area> TableroAreas =
    [
        new("guia", "Manual para la IA", "fa-book-open",
            "La IA lee el manual de ECOREX (reglas, trampas conocidas y recetas paso a paso) antes de construir algo nuevo.",
            ["Antes de empezar, lee guia_ecorex y dime que recetas aplican para lo que te voy a pedir."]),
        new("tareas", "Tareas y tableros", "fa-table-columns",
            "Consultar tableros y tareas, crear, mover, asignar y terminar tareas, comentar, checklist, registrar tiempo y avanzar tus pasos de flujo.",
            ["Que tareas tengo vencidas o para hoy en todos mis tableros? Ordenalas por prioridad.",
             "Crea una tarea en el tablero COMERCIAL para llamar a Soldarco manana, asignada a mi, con un checklist de 3 pasos.",
             "Revisa mis pasos de flujo pendientes y completa los que solo requieren aprobacion, contandome cada uno."]),
        new("directorio", "Directorio de contactos", "fa-address-book",
            "Buscar, crear y editar contactos (empresas y personas), vincular personas a empresas, notas y tareas del contacto. Cargar o actualizar miles de una vez desde Excel, CSV o JSON, con simulacion y opcion de deshacer.",
            ["Busca la empresa AGROMAQUINAS en el directorio y muestrame sus contactos y tareas abiertas.",
             "Crea el contacto Juan Perez, gerente de compras de FABRICABA, y vinculalo a la empresa.",
             "Tengo un Excel con 3.000 contactos: dame el enlace para subirlo, muestrame la simulacion y no guardes nada sin mi aprobacion."]),
        new("flujos", "Flujos de proceso (BPMN)", "fa-diagram-project",
            "Disenar flujos: nodos, conexiones, condiciones, encargados, formularios por paso, plazos, notificaciones, reglas y agentes IA en los nodos; publicar y enganchar a un concepto.",
            ["Disena un flujo de aprobacion de compras: solicitud, aprobacion del jefe (si supera 5 millones va a gerencia) y orden de compra. Muestramelo antes de publicar.",
             "En el flujo de soporte, pon un agente IA en el nodo de diagnostico que responda por WhatsApp."]),
        new("formularios", "Formularios y reglas", "fa-rectangle-list",
            "Crear y editar formularios dinamicos (secciones, preguntas, temas, plantillas de impresion, enlaces publicos) y sus reglas de negocio, permisos por campo y versiones.",
            ["Crea un formulario de visita tecnica con datos del cliente, fotos, firma y un campo de observaciones obligatorio.",
             "Agrega una regla al enviar el formulario de pedido que cree una tarea en el tablero de DESPACHOS."]),
        new("contenedores", "Contenedores de datos e importaciones", "fa-database",
            "Modelar tablas, columnas y relaciones; conectores a fuentes externas, programaciones de importacion, filas y publicacion del contenedor.",
            ["Crea un contenedor 'Inventario' con tablas Producto y Bodega relacionadas, y muestrame el modelo.",
             "Programa la importacion diaria del conector de Siigo a las 6 a.m. y dime como le fue a la ultima corrida."]),
        new("clasificacion", "Clasificacion con IA", "fa-wand-magic-sparkles",
            "Clasificar o rellenar columnas de un contenedor con IA, por lotes o como paso automatico de la importacion.",
            ["Clasifica por sector las empresas del contenedor Directorio que aun no tienen sector."]),
        new("drones", "Drones de extraccion web", "fa-robot",
            "Crear y ajustar drones que navegan portales (DIAN, proveedores, SECOP...) paso a paso, con variables, programaciones y corridas.",
            ["Muestrame las ultimas corridas del dron DIAN y, si alguna fallo, en que paso y por que."]),
        new("agentes", "Agentes de IA", "fa-user-astronaut",
            "Crear, editar, encender o apagar agentes de IA, sus prompts (con historial y restauracion) y sus recursos.",
            ["Duplica el agente SARA como 'SARA pruebas', apagado, y muestrame su prompt actual."]),
        new("reportes", "Reportes e indicadores", "fa-chart-column",
            "Crear y editar reportes sobre las fuentes de datos y armar libros de indicadores.",
            ["Arma un reporte de tareas cerradas por usuario en el ultimo mes y agregalo como indicador al libro COMERCIAL."]),
        new("marketing", "Marketing: filtros y acciones", "fa-bullhorn",
            "Filtros de contactos y secuencias de acciones (correo y WhatsApp) con ventanas, orden y encendido.",
            ["Crea un filtro de contactos de Antioquia sin compras en 90 dias y prueba cuantos trae, sin encender acciones."]),
        new("estudio", "Estudio de contenido (redes)", "fa-photo-film",
            "Preparar piezas y campanas, subir fotos y videos, publicar o programar en Facebook, Instagram, TikTok y estados de WhatsApp, y leer vistas y reacciones.",
            ["Prepara una publicacion para Instagram con las fotos que te voy a subir, simulala y muestramela antes de publicar.",
             "Que publicaciones tuvieron mas vistas este mes en cada red?"]),
        new("plantillas", "Plantillas de correo y WhatsApp", "fa-envelope-open-text",
            "Crear, verificar, previsualizar y probar plantillas de correo y de WhatsApp; someterlas a Meta e importar su estado.",
            ["Crea una plantilla de WhatsApp de recordatorio de pago, verificala y dime si cumple las reglas de Meta antes de someterla."]),
        new(Other, "Otras herramientas", "fa-toolbox",
            "Herramientas nuevas o que no encajan en las areas anteriores.",
            [])
    ];

    public static readonly Area MaquetasArea = new("maquetas", "Maquetas y cerebro digital", "fa-brain",
        "Leer y gestionar las solicitudes anotadas en las maquetas (con su captura), publicar versiones nuevas y pensar con el cerebro digital del proyecto (notas enlazadas y su grafo).",
        ["Usa ecorex-maquetas: lista las solicitudes abiertas del proyecto {proyecto} y aplica en mis archivos las que sean de texto o color.",
         "Resumeme el cerebro {cerebro}: que decidimos y que quedo pendiente."]);

    public static readonly Area WhatsAppArea = new("whatsapp", "WhatsApp por linea", "fa-whatsapp",
        "Operar UNA linea de WhatsApp (Evolution): leer chats, enviar texto, media, encuestas y listas, publicar estados, gestionar grupos, etiquetas y contactos, y pausar o reanudar el agente.",
        ["Leeme los ultimos chats sin responder de la linea y redactame respuestas; no envies nada sin mi OK.",
         "Publica un estado con esta imagen y el texto 'Nuevos horarios de atencion'."]);

    private static readonly HashSet<string> TareasNames = new(StringComparer.Ordinal)
    {
        "listar_tableros", "ver_tablero", "buscar_tareas", "ver_tarea", "mis_pasos_pendientes", "listar_conceptos",
        "listar_usuarios", "crear_tarea", "mover_tarea", "terminar_tarea", "comentar", "asignar_tarea", "checklist",
        "registrar_tiempo", "tomar_paso", "completar_paso"
    };

    private static readonly HashSet<string> FlujosNames = new(StringComparer.Ordinal)
    {
        "nombre_salida", "condicion_ruta", "eliminar_conexion", "importar_bpmn", "formulario_obligatorio_por_salida",
        "formulario_crear_al_llegar", "listar_reglas_disponibles"
    };

    private static readonly HashSet<string> DronesNames = new(StringComparer.Ordinal)
    {
        "listar_destinos_extraccion", "listar_reglas_extraccion", "listar_corridas", "listar_programaciones", "agregar_paso",
        "editar_paso", "reordenar_pasos", "definir_variable", "guardar_programacion", "eliminar_paso", "eliminar_variable",
        "eliminar_programacion"
    };

    private static readonly HashSet<string> FormulariosNames = new(StringComparer.Ordinal)
    {
        "ocultar_barra_envio", "registro_editable", "activate", "deactivate", "archive",
        "valor_por_defecto_dinamico", "diseno_seccion"
    };

    private static readonly string[] EnglishFormPrefixes =
        ["add_", "apply_", "create_", "delete_", "describe_", "export_", "get_", "import_", "list_", "move_", "set_", "update_", "verify_", "wire_"];

    /// <summary>Area (Key) de una herramienta del MCP de tableros. Lo desconocido va a <see cref="Other"/>.</summary>
    public static string AreaOf(string tool)
    {
        if (tool == "guia_ecorex") { return "guia"; }
        if (TareasNames.Contains(tool)) { return "tareas"; }
        if (tool.StartsWith("estudio_", StringComparison.Ordinal) || tool is "solicitar_subida" or "estado_subida" or "copiar_a_galeria") { return "estudio"; }
        if (tool.Contains("filtro", StringComparison.Ordinal) || tool.Contains("paso_accion", StringComparison.Ordinal)
            || tool.Contains("pasos_accion", StringComparison.Ordinal) || tool is "agregar_paso_correo" or "agregar_paso_whatsapp")
        {
            return "marketing";
        }
        if (tool.Contains("plantilla", StringComparison.Ordinal)) { return "plantillas"; }
        if (tool.Contains("nodo", StringComparison.Ordinal) || tool.Contains("flujo", StringComparison.Ordinal) || FlujosNames.Contains(tool))
        {
            return "flujos";
        }
        if (tool.Contains("agente", StringComparison.Ordinal) || tool == "restaurar_version_prompt") { return "agentes"; }
        if (tool.Contains("clasifica", StringComparison.Ordinal) || tool is "limpiar_marca" or "rellenar_columna") { return "clasificacion"; }
        if (tool.Contains("dron", StringComparison.Ordinal) || DronesNames.Contains(tool)) { return "drones"; }
        if (tool.Contains("contacto", StringComparison.Ordinal) || tool == "vincular_persona_empresa") { return "directorio"; }
        if (tool.Contains("contenedor", StringComparison.Ordinal) || tool.Contains("tabla", StringComparison.Ordinal)
            || tool.Contains("columna", StringComparison.Ordinal) || tool.Contains("relacion", StringComparison.Ordinal)
            || tool.Contains("conector", StringComparison.Ordinal) || tool.Contains("importacion", StringComparison.Ordinal)
            || tool.Contains("filas", StringComparison.Ordinal))
        {
            return "contenedores";
        }
        if (tool.Contains("reporte", StringComparison.Ordinal) || tool.Contains("indicador", StringComparison.Ordinal)) { return "reportes"; }
        if (tool.Contains("formulario", StringComparison.Ordinal) || tool.Contains("regla", StringComparison.Ordinal)
            || tool.Contains("campo", StringComparison.Ordinal) || tool.Contains("verbos", StringComparison.Ordinal)
            || FormulariosNames.Contains(tool)
            || EnglishFormPrefixes.Any(p => tool.StartsWith(p, StringComparison.Ordinal)))
        {
            return "formularios";
        }
        return Other;
    }

    /// <summary>Agrupa el catalogo del MCP de tableros por area, en el orden de <see cref="TableroAreas"/> (vacias fuera).</summary>
    public static IReadOnlyList<Group> GroupTableros(IReadOnlyList<AiToolSpec> specs, IReadOnlySet<string> readOnly, IReadOnlySet<string> destructive)
    {
        var byArea = specs.GroupBy(s => AreaOf(s.Name)).ToDictionary(g => g.Key, g => g.ToList());
        return TableroAreas
            .Where(a => byArea.ContainsKey(a.Key))
            .Select(a => new Group(a, "tableros", byArea[a.Key].Select(s => ToTool(s, readOnly, destructive)).ToList()))
            .ToList();
    }

    /// <summary>Un servidor entero como una sola area (maquetas, WhatsApp).</summary>
    public static Group Single(Area area, string server, IReadOnlyList<AiToolSpec> specs, IReadOnlySet<string> readOnly, IReadOnlySet<string> destructive)
        => new(area, server, specs.Select(s => ToTool(s, readOnly, destructive)).ToList());

    private static Tool ToTool(AiToolSpec s, IReadOnlySet<string> readOnly, IReadOnlySet<string> destructive)
        => new(s.Name, Short(s.Description), readOnly.Contains(s.Name), destructive.Contains(s.Name));

    /// <summary>Primera frase de la descripcion (maximo 220 caracteres) para la lista de herramientas.</summary>
    public static string Short(string? description)
    {
        var d = (description ?? string.Empty).Trim();
        if (d.Length == 0) { return string.Empty; }
        var cut = d.IndexOf(". ", StringComparison.Ordinal);
        if (cut > 0 && cut < 220) { return d[..(cut + 1)]; }
        return d.Length <= 220 ? d : d[..217].TrimEnd() + "...";
    }
}
