using Ecorex.Application.Automatizaciones.ConciliacionDian;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>
/// Pestana "Aprobados" del buzon de autorizacion: quien solicito, quien termino la actividad y la lista de
/// usuarios del proceso se arman del historial de la actividad y de los pasos del flujo.
/// </summary>
public class AutorizacionAprobadasParticipantesTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 15, 15, 28, 0, TimeSpan.Zero);

    private static AprobadaEventoDto Ev(int minutos, string actor, string texto, bool comentario = false)
        => new(T0.AddMinutes(minutos), actor, texto, comentario);

    private static AprobadaPasoDto Paso(string nombre, string? asignado, string? ejecuto)
        => new(nombre, asignado, ejecuto, WorkflowStepStatus.Completed, null, null, T0, T0.AddMinutes(10));

    [Fact]
    public void Solicitante_es_quien_creo_la_tarea()
    {
        var hist = new[]
        {
            Ev(0, "SISTEMA", "notifico a alguien"),
            Ev(1, "SAUL H. LEON", "creo la tarea T00237"),
            Ev(2, "OTRO", "adjunto el archivo"),
        };
        Assert.Equal("SAUL H. LEON", AutorizacionAprobadasService.Solicitante(hist));
    }

    [Fact]
    public void Solicitante_sin_creo_cae_al_primer_autor()
    {
        var hist = new[] { Ev(0, "", "x"), Ev(1, "ANA", "movio la tarea") };
        Assert.Equal("ANA", AutorizacionAprobadasService.Solicitante(hist));
    }

    [Fact]
    public void QuienCerro_es_el_autor_de_la_ultima_accion_hasta_el_cierre()
    {
        var hist = new[]
        {
            Ev(0, "SAUL H. LEON", "creo la tarea T00237"),
            Ev(13, "SAUL H. LEON", "eligio la ruta hacia Contabilizar documento"),
            Ev(60 * 24 * 7, "KATHERINE A. RENDON.", "cambio el estado de Active a Done"),
            Ev(60 * 24 * 8, "LUIS", "comento despues", comentario: true),
            Ev(60 * 24 * 9, "PEDRO", "archivo la tarea"),
        };
        var cierre = T0.AddMinutes(60 * 24 * 7);
        Assert.Equal("KATHERINE A. RENDON.", AutorizacionAprobadasService.QuienCerro(hist, Array.Empty<AprobadaPasoDto>(), cierre));
    }

    [Fact]
    public void QuienCerro_tolera_que_el_historial_quede_unos_segundos_despues_del_cierre()
    {
        var hist = new[] { Ev(0, "A", "creo la tarea"), Ev(5, "B", "movio a Aprobado") };
        Assert.Equal("B", AutorizacionAprobadasService.QuienCerro(hist, Array.Empty<AprobadaPasoDto>(), T0.AddMinutes(5).AddSeconds(-20)));
    }

    [Fact]
    public void QuienCerro_sin_fecha_de_cierre_es_el_ultimo_autor_y_sin_historial_null()
    {
        Assert.Equal("B", AutorizacionAprobadasService.QuienCerro(new[] { Ev(0, "A", "x"), Ev(1, "B", "y") }, Array.Empty<AprobadaPasoDto>(), null));
        Assert.Null(AutorizacionAprobadasService.QuienCerro(Array.Empty<AprobadaEventoDto>(), Array.Empty<AprobadaPasoDto>(), T0));
    }

    [Fact]
    public void Participantes_sin_repetir_en_orden_y_con_sus_roles()
    {
        var pasos = new[]
        {
            Paso("En Autorizacion", "SAUL H. LEON", "SAUL H. LEON"),
            Paso("Contabilizar documento", "Katherine A. Rendon", null),
        };
        var ps = AutorizacionAprobadasService.Participantes("SAUL H. LEON", pasos, "KATHERINE A. RENDON.", "Katherine A. Rendon");

        Assert.Equal(new[] { "SAUL H. LEON", "Katherine A. Rendon" }, ps.Select(p => p.Nombre));
        Assert.Equal(new[] { "Solicito", "Ejecuto: En Autorizacion" }, ps[0].Roles);
        Assert.Equal(new[] { "Responsable: Contabilizar documento", "Aprobo / cerro", "Responsable de la actividad" }, ps[1].Roles);
    }

    [Fact]
    public void Participantes_anota_al_responsable_del_paso_si_ejecuto_otra_persona()
    {
        var ps = AutorizacionAprobadasService.Participantes(null,
            new[] { Paso("Aprobar", "ANA", "LUIS") }, null, null);
        Assert.Equal(new[] { "LUIS", "ANA" }, ps.Select(p => p.Nombre));
        Assert.Equal(new[] { "Ejecuto: Aprobar" }, ps[0].Roles);
        Assert.Equal(new[] { "Responsable: Aprobar" }, ps[1].Roles);
    }
    [Fact]
    public void QuienCerro_si_el_flujo_cerro_solo_es_quien_ejecuto_el_ultimo_paso()
    {
        // El historial del cierre dice "Sistema" / "Usuario": no son personas.
        var hist = new[]
        {
            Ev(0, "MARIANA SOTO", "creo la tarea T00073"),
            Ev(2, "Usuario", "eligio la ruta hacia Contabilizar Factura"),
            Ev(2, "Sistema", "flujo completado"),
        };
        var pasos = new[]
        {
            new AprobadaPasoDto("Validacion", "ANA", "ANA", WorkflowStepStatus.Completed, null, null, T0, T0.AddMinutes(1)),
            new AprobadaPasoDto("Autorizar Compra", "JULIAN", "JULIAN", WorkflowStepStatus.Completed, null, null, T0.AddMinutes(1), T0.AddMinutes(2)),
        };
        Assert.Equal("JULIAN", AutorizacionAprobadasService.QuienCerro(hist, pasos, T0.AddMinutes(2)));
        Assert.Equal("MARIANA SOTO", AutorizacionAprobadasService.Solicitante(hist));
    }

    [Fact]
    public void QuienCerro_mover_la_tarjeta_despues_del_flujo_gana_al_ultimo_paso()
    {
        var hist = new[]
        {
            Ev(0, "SAUL H. LEON", "creo la tarea T00237"),
            Ev(60 * 24 * 7, "KATHERINE A. RENDON.", "movio la tarea a la columna 'Contabilizado'"),
        };
        var pasos = new[] { Paso("En Autorizacion", "SAUL H. LEON", "SAUL H. LEON") };
        Assert.Equal("KATHERINE A. RENDON.", AutorizacionAprobadasService.QuienCerro(hist, pasos, T0.AddMinutes(60 * 24 * 7)));
    }

    [Fact]
    public void Participantes_omite_autores_genericos()
    {
        var ps = AutorizacionAprobadasService.Participantes("Sistema", Array.Empty<AprobadaPasoDto>(), "Usuario", "ANA");
        Assert.Equal(new[] { "ANA" }, ps.Select(p => p.Nombre));
    }
}
