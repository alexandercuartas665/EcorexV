using System.Globalization;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Directorio.CargaMasiva;

/// <summary>Como se cuenta una carga hacia afuera: la misma respuesta en el enlace (API) y en las herramientas de la IA.</summary>
public static class ContactBulkSalida
{
    public static string Clave(ContactBulkEstado e) => e switch
    {
        ContactBulkEstado.EsperandoArchivo => "esperando_archivo",
        _ => e.ToString().ToLowerInvariant()
    };

    public static string Clave(ContactBulkAccion a) => a switch
    {
        ContactBulkAccion.SinCambios => "sin_cambios",
        _ => a.ToString().ToLowerInvariant()
    };

    private static Dictionary<string, int> Cuentas(Dictionary<string, int> c)
        => c.ToDictionary(p => Enum.TryParse<ContactBulkAccion>(p.Key, out var a) ? Clave(a) : p.Key == "SinGuardar" ? "sin_guardar" : p.Key, p => p.Value);

    public static object Estado(ContactBulkVista v) => new
    {
        carga_id = v.Id,
        estado = Clave(v.Estado),
        huella = v.Huella,
        archivo = v.Archivo,
        modo = v.Reemplazar ? "reemplazar" : "llenar_vacios",
        filas = v.Total,
        avance = v.Estado is ContactBulkEstado.Guardando or ContactBulkEstado.Deshaciendo ? $"{v.Procesadas} de {v.Total}" : null,
        simulacion = v.Total == 0 ? null : new
        {
            filas = Cuentas(v.Resumen.Filas),
            empresas_nuevas = v.Resumen.NuevasEmpresas,
            personas_nuevas = v.Resumen.NuevasPersonas,
            datos_que_no_se_tocan = v.Resumen.Conservados == 0 ? (int?)null : v.Resumen.Conservados,
            con_aviso = v.Resumen.ConAviso
        },
        columnas_leidas = v.Resumen.Columnas.Count == 0 ? null : v.Resumen.Columnas.Select(p => p.Key == p.Value ? p.Key : $"{p.Value} -> {p.Key}"),
        columnas_ignoradas = v.Resumen.Ignoradas.Count == 0 ? null : v.Resumen.Ignoradas.Select(i => new { columna = i.Columna, motivo = i.Motivo }),
        guardado = v.Resumen.Guardado is null ? null : Cuentas(v.Resumen.Guardado),
        deshecho = v.Resumen.Deshecho,
        alerta_envios = v.Resumen.MotoresEncendidos.Count == 0 || v.Estado != ContactBulkEstado.Revisada ? null
            : "Estos filtros tienen encendido el envio automatico; un contacto nuevo o cambiado que los cumpla puede recibir mensajes: " + string.Join(", ", v.Resumen.MotoresEncendidos),
        detalle = v.Detalle,
        creada_utc = Fecha(v.CreadaAt),
        terminada_utc = v.TerminadaAt is { } t ? Fecha(t) : null,
        se_puede_deshacer = v.SePuedeDeshacer,
        siguiente = Siguiente(v)
    };

    private static string Fecha(DateTimeOffset d) => d.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static string Siguiente(ContactBulkVista v) => v.Estado switch
    {
        ContactBulkEstado.EsperandoArchivo => "Falta subir el archivo con el enlace.",
        ContactBulkEstado.Revisando => "Se esta revisando el archivo: consulta de nuevo en unos segundos.",
        ContactBulkEstado.Revisada => "Nada se ha guardado. Muestra la simulacion a la persona y, con su aprobacion, confirma la carga (confirmar_carga_contactos con su 'huella'). " +
            "Para corregir, sube el archivo otra vez con el mismo enlace.",
        ContactBulkEstado.Guardando => "Se esta guardando en segundo plano: consulta de nuevo en un rato.",
        ContactBulkEstado.Terminada => "Lista. Las filas con error, por revisar o repetidas no se guardaron: descarga el reporte, corrigelas y sube solo esas en otra carga.",
        ContactBulkEstado.Fallida => "Se detuvo. Se puede deshacer lo que alcanzo a guardarse, o preparar otra carga con el mismo archivo (no duplica).",
        ContactBulkEstado.Deshaciendo => "Se esta deshaciendo: consulta de nuevo en un rato.",
        ContactBulkEstado.Deshecha => "Se deshizo. Los contactos con cambios o tareas posteriores se conservaron.",
        _ => "La carga vencio sin confirmarse: prepara otra."
    };
}
