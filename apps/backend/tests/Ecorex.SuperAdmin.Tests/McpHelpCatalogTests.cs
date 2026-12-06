using Ecorex.Application.Tenancy;
using Ecorex.SuperAdmin.Endpoints;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Ayuda general de Conectar IA: agrupacion por area del catalogo real del MCP de tableros.</summary>
public class McpHelpCatalogTests
{
    // Foto del catalogo del MCP de tableros (2026-12-06). Si una herramienta nueva cae en "Otras", la ayuda igual la
    // muestra; esta prueba solo avisa que conviene ubicarla en su area.
    private static readonly string[] TablerosTools =
    [
        "activate", "add_container", "add_question", "agente_lector_medios", "agente_nodo", "agregar_columna",
        "agregar_filas", "agregar_indicador", "agregar_nodo", "agregar_notificacion_nodo", "agregar_paso",
        "agregar_paso_correo", "agregar_paso_whatsapp", "agregar_prompt_agente", "agregar_recurso_agente",
        "agregar_regla_nodo", "agregar_relacion", "agregar_tabla", "apagar_acciones_filtro", "apagar_agente",
        "apply_form_spec", "archivar_plantilla_correo", "archivar_plantilla_whatsapp", "archivar_reporte", "archive",
        "asignar_cargo_nodo", "asignar_encargado_nodo", "asignar_tarea", "buscar_contacto", "buscar_tareas",
        "campo_bloqueado", "campo_oculto", "campos_filtro_contactos", "canales_agente_nodo", "checklist",
        "cierre_automatico_formulario", "clasificar_lote", "codigo_automatico_formulario", "color_nodo", "comentar",
        "completar_paso", "concepto_cierre_nodo", "condicion_entre_campos", "condicion_ruta", "conectar_nodos",
        "configurar_paso_clasificacion", "contacto_interno", "contexto_plantillas_whatsapp", "correo_agente_nodo",
        "crear_agente", "crear_contacto", "crear_contenedor_datos", "crear_dron", "crear_filtro_contactos",
        "crear_flujo", "crear_libro_indicadores", "crear_plantilla_correo", "crear_plantilla_whatsapp", "crear_regla",
        "crear_reporte", "crear_tarea", "create_form", "create_record", "create_share_link", "create_template",
        "deactivate", "decision_humana_nodo", "definir_variable", "delete_container", "delete_question",
        "describe_components", "describe_data_container", "desenganchar_flujo_de_concepto", "despublicar_contenedor",
        "diseno_campo", "duplicar_agente", "editar_agente", "editar_columna", "editar_contacto",
        "editar_contenedor_datos", "editar_dron", "editar_filtro_contactos", "editar_flujo", "editar_paso",
        "editar_paso_accion", "editar_plantilla_correo", "editar_plantilla_whatsapp", "editar_prompt_agente",
        "editar_recurso_agente", "editar_reporte", "editar_tabla", "ejecutar_clasificacion_ahora", "eliminar_agente",
        "eliminar_columna", "eliminar_conector", "eliminar_conexion", "eliminar_contenedor_datos", "eliminar_dron",
        "eliminar_filtro_contactos", "eliminar_indicador", "eliminar_libro_indicadores", "eliminar_nodo",
        "eliminar_paso", "eliminar_programacion", "eliminar_programacion_importacion", "eliminar_prompt_agente",
        "eliminar_recurso_agente", "eliminar_regla", "eliminar_relacion", "eliminar_tabla", "eliminar_variable",
        "encender_acciones_filtro", "encender_agente", "enganchar_flujo_a_concepto", "estado_meta_plantilla_whatsapp",
        "estado_regla", "export_form", "fallo_agente_nodo", "formulario_crear_al_llegar",
        "formulario_obligatorio_por_salida", "formulario_reportable", "get_form", "get_render_urls",
        "guardar_conector", "guardar_programacion", "guardar_programacion_importacion", "guardar_version_formulario",
        "guia_ecorex", "historial_prompts_agente", "historial_regla", "import_form", "importar_bpmn",
        "importar_plantillas_whatsapp", "inactivar_contacto", "instrucciones_agente_nodo", "limpiar_marca",
        "list_activity_types", "list_data_containers", "list_forms", "list_org_units", "list_templates",
        "list_tercero_fields", "listar_agentes", "listar_campos_contacto", "listar_conceptos", "listar_conectores",
        "listar_contenedores_datos", "listar_corridas", "listar_corridas_importacion", "listar_destinos_extraccion",
        "listar_drones", "listar_enlaces_formulario", "listar_filtros_contactos", "listar_flujos",
        "listar_fuentes_reporte", "listar_libros_indicadores", "listar_plantillas_correo",
        "listar_plantillas_whatsapp", "listar_programaciones", "listar_programaciones_importacion", "listar_reglas",
        "listar_reglas_disponibles", "listar_reglas_extraccion", "listar_reportes", "listar_tableros",
        "listar_usuarios", "listar_verbos_regla", "listar_versiones_formulario", "mis_pasos_pendientes",
        "move_container", "move_question", "mover_tarea", "nombre_salida", "nota_contacto", "nota_nodo",
        "nueva_version_flujo", "ocultar_barra_envio", "opciones_acciones_filtro", "opciones_agente_nodo",
        "ordenar_pasos_accion", "parametros_regla", "parametros_regla_en_campo", "pausar_flujo",
        "permisos_campo_por_rol", "plazo_nodo", "poner_formulario_a_nodo", "probar_filtro_contactos",
        "prueba_plantilla_correo", "prueba_plantilla_whatsapp", "publicar_contenedor", "publicar_flujo",
        "quitar_agente_nodo", "quitar_formulario_nodo", "quitar_notificacion_nodo", "quitar_paso_accion",
        "quitar_paso_clasificacion", "quitar_regla_al_enviar", "quitar_regla_de_campo", "quitar_regla_nodo",
        "reactivar_contacto", "reanudar_flujo", "recursos_plantilla_correo", "registrar_tiempo", "registro_editable",
        "regla_al_enviar", "regla_autonoma_nodo", "regla_en_campo", "reglas_de_formulario", "reinicio_nodo",
        "rellenar_columna", "renombrar_campo", "renombrar_nodo", "renombrar_regla", "reordenar_pasos",
        "restaurar_plantilla_whatsapp", "restaurar_version_formulario", "restaurar_version_prompt",
        "revisar_acciones_filtro", "revocar_enlace_formulario", "salto_a_flujo_nodo", "seguimiento_agente_nodo",
        "set_custom_css", "set_default_template", "set_sequence_next", "set_status_ladder", "set_theme",
        "set_transactional", "someter_plantilla_whatsapp", "subformulario_de_campo", "tablero_destino_nodo",
        "tareas_del_contacto", "terminar_tarea", "tiempo_arranque_nodo", "tomar_paso", "tope_preguntas_agente_nodo",
        "traspaso_salida_agente_nodo", "ultimas_ejecuciones_filtro", "update_container", "update_form_header",
        "update_question", "update_template", "valor_por_defecto_dinamico", "ventanas_paso_accion",
        "ver_acciones_filtro", "ver_agente", "ver_agente_nodo", "ver_conector", "ver_contacto",
        "ver_contenedor_datos", "ver_dron", "ver_filas", "ver_flujo", "ver_fuente_reporte", "ver_libro_indicadores",
        "ver_plantilla_correo", "ver_plantilla_whatsapp", "ver_publicacion_contenedor", "ver_regla", "ver_reporte",
        "ver_tablero", "ver_tarea", "verificar_plantilla_correo", "verificar_plantilla_whatsapp", "verify_form",
        "vincular_contacto", "vincular_persona_empresa", "vista_previa_plantilla_correo", "voz_agente_nodo",
        "web_agente_nodo", "whatsapp_agente_nodo", "wire_convert_button", "wire_print_button",
        "wire_submit_task_rule"
    ];

    [Fact]
    public void Catalogo_Actual_NingunaHerramientaQuedaEnOtras()
    {
        var sueltas = TablerosTools.Where(t => McpHelpCatalog.AreaOf(t) == McpHelpCatalog.Other).ToList();
        Assert.Empty(sueltas);
    }

    [Theory]
    [InlineData("crear_tarea", "tareas")]
    [InlineData("listar_campos_contacto", "directorio")]
    [InlineData("campos_filtro_contactos", "marketing")]
    [InlineData("agregar_paso_whatsapp", "marketing")]
    [InlineData("agregar_paso", "drones")]
    [InlineData("listar_corridas_importacion", "contenedores")]
    [InlineData("tablero_destino_nodo", "flujos")]
    [InlineData("agregar_regla_nodo", "flujos")]
    [InlineData("listar_reglas_disponibles", "flujos")]
    [InlineData("crear_regla", "formularios")]
    [InlineData("create_form", "formularios")]
    [InlineData("rellenar_columna", "clasificacion")]
    [InlineData("estado_meta_plantilla_whatsapp", "plantillas")]
    [InlineData("restaurar_version_prompt", "agentes")]
    [InlineData("agregar_indicador", "reportes")]
    [InlineData("herramienta_del_futuro", McpHelpCatalog.Other)]
    public void AreaOf_UbicaCadaHerramienta(string tool, string area)
        => Assert.Equal(area, McpHelpCatalog.AreaOf(tool));

    [Fact]
    public void GroupTableros_RespetaOrdenDeAreasYMarcas()
    {
        var specs = new List<AiToolSpec>
        {
            new("crear_dron", "Crea un dron. Detalle largo.", "{}"),
            new("ver_tarea", "Ve una tarea.", "{}"),
            new("eliminar_dron", "Elimina un dron.", "{}")
        };
        var ro = new HashSet<string> { "ver_tarea" };
        var de = new HashSet<string> { "eliminar_dron" };

        var groups = McpHelpCatalog.GroupTableros(specs, ro, de);

        Assert.Equal(["tareas", "drones"], groups.Select(g => g.Area.Key));
        Assert.True(groups[0].Tools[0].ReadOnly);
        Assert.True(groups[1].Tools.Single(t => t.Name == "eliminar_dron").Destructive);
        Assert.Equal("Crea un dron.", groups[1].Tools.Single(t => t.Name == "crear_dron").Description);
    }
}
