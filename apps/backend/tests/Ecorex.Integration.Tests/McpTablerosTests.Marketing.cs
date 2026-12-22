using System.Reflection;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Crm;
using Ecorex.Application.DataContainers;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Directorio;
using Ecorex.Application.Gestor;
using Ecorex.Application.Gestor.TemplateAgent;
using Ecorex.Application.Mcp;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// MCP de MARKETING (ADR-0214) en matriz dual: filtros del Cargador de contactos (criterios VALIDADOS, vista previa con
/// el alcance real del motor), motor de acciones con sus guardas (nace apagado, revision previa, encender solo con
/// confirmar y sin bloqueos, cambios sobre un motor encendido exigen confirmar, archivar plantilla en uso y eliminar
/// filtro con motor exigen confirmar) y plantillas de correo/WhatsApp por el agente de plantillas real.
/// </summary>
public abstract partial class McpTablerosTestsBase
{
    private static readonly string[] MarketingTools =
    {
        "campos_filtro_contactos", "listar_filtros_contactos", "probar_filtro_contactos", "crear_filtro_contactos",
        "editar_filtro_contactos", "eliminar_filtro_contactos", "ver_acciones_filtro", "opciones_acciones_filtro",
        "revisar_acciones_filtro", "ultimas_ejecuciones_filtro", "agregar_paso_correo", "agregar_paso_whatsapp",
        "editar_paso_accion", "ventanas_paso_accion", "ordenar_pasos_accion", "quitar_paso_accion",
        "encender_acciones_filtro", "apagar_acciones_filtro",
        "listar_plantillas_correo", "ver_plantilla_correo", "recursos_plantilla_correo", "verificar_plantilla_correo",
        "vista_previa_plantilla_correo", "crear_plantilla_correo", "editar_plantilla_correo", "prueba_plantilla_correo",
        "archivar_plantilla_correo",
        "listar_plantillas_whatsapp", "ver_plantilla_whatsapp", "contexto_plantillas_whatsapp", "verificar_plantilla_whatsapp",
        "crear_plantilla_whatsapp", "editar_plantilla_whatsapp", "someter_plantilla_whatsapp", "estado_meta_plantilla_whatsapp",
        "importar_plantillas_whatsapp", "prueba_plantilla_whatsapp", "restaurar_plantilla_whatsapp", "archivar_plantilla_whatsapp"
    };

    private const string CuerpoConBaja = "<p>Hola {nombre}, tenemos una propuesta para {empresa}.</p><p><a href=\"{enlace_baja}\">Darme de baja</a></p>";

    [Fact]
    public async Task McpCatalog_ConMarketing_EsConsistente_YDespacha()
    {
        var seed = await SeedTenantAsync("Mcp Marketing Catalogo");
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.OwnerPlatformId);
        var (_, _, toolset) = Build(ctx, tenantCtx, withMarketing: true);
        var owner = Actor(seed, owner: true);

        var specs = toolset.GetSpecs();
        var names = specs.Select(s => s.Name).ToList();
        Assert.Equal(names.Count, names.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(39, MarketingTools.Length);
        foreach (var n in MarketingTools) { Assert.Contains(n, names); }
        Assert.Contains("probar_filtro_contactos", toolset.ReadOnlyTools);
        Assert.Contains("revisar_acciones_filtro", toolset.ReadOnlyTools);
        Assert.DoesNotContain("encender_acciones_filtro", toolset.ReadOnlyTools);
        Assert.Contains("eliminar_filtro_contactos", toolset.DestructiveTools);
        Assert.Contains("archivar_plantilla_whatsapp", toolset.DestructiveTools);
        Assert.Empty(toolset.ReadOnlyTools.Intersect(toolset.DestructiveTools));
        Assert.True(toolset.ReadOnlyTools.IsSubsetOf(names));

        foreach (var s in specs.Where(x => MarketingTools.Contains(x.Name)))
        {
            Assert.True(s.Description!.Length >= 25, $"{s.Name}: descripcion corta");
            using var schema = JsonDocument.Parse(s.ParametersJsonSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
        }

        // Todas despachan con "{}" sin "Herramienta desconocida"; las que exigen argumentos fallan limpio (ok:false = error).
        foreach (var name in MarketingTools)
        {
            var r = await toolset.ExecuteAsync(name, "{}", owner);
            Assert.DoesNotContain("Herramienta desconocida", r.Json);
            using var doc = JsonDocument.Parse(r.Json);
            if (doc.RootElement.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.False)
            {
                Assert.True(r.IsError, $"{name}: ok=false sin marcar error");
            }
        }
    }

    [Fact]
    public async Task Marketing_Filtro_Motor_YGuardas()
    {
        var seed = await SeedTenantAsync("Mcp Marketing Motor");
        await using (var c = _fixture.CreateContext(seed.TenantId))
        {
            c.Terceros.AddRange(
                new Tercero { TenantId = seed.TenantId, Nombre = "Ana Bogota", Tipo = TerceroTipo.Persona, Ciudad = "Bogota", Email = "ana@cliente.test" },
                new Tercero { TenantId = seed.TenantId, Nombre = "Beto Bogota", Tipo = TerceroTipo.Persona, Ciudad = "Bogota", Email = "beto@cliente.test", Telefono = "3001234567" },
                new Tercero { TenantId = seed.TenantId, Nombre = "Caro Bogota", Tipo = TerceroTipo.Persona, Ciudad = "Bogota" },
                new Tercero { TenantId = seed.TenantId, Nombre = "Dani Cali", Tipo = TerceroTipo.Persona, Ciudad = "Cali", Email = "dani@cliente.test" },
                new Tercero { TenantId = seed.TenantId, Nombre = "Eva Inactiva", Tipo = TerceroTipo.Persona, Ciudad = "Bogota", Email = "eva@cliente.test", Estado = TerceroEstado.Inactivo });
            await c.SaveChangesAsync();
        }
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.OwnerPlatformId);
        var (_, _, toolset) = Build(ctx, tenantCtx, withMarketing: true);
        var owner = Actor(seed, owner: true);

        // Criterios validados: un campo mal escrito se rechaza (no se ignora en silencio).
        Assert.Contains("campo desconocido", ErrorText(await toolset.ExecuteAsync("crear_filtro_contactos",
            Args(new { nombre = "Mal", criterios = new[] { new { campo = "ciudd", operador = "=", valor = "Bogota" } } }), owner)));
        Assert.Contains("operador no valido", ErrorText(await toolset.ExecuteAsync("crear_filtro_contactos",
            Args(new { nombre = "Mal", criterios = new[] { new { campo = "ciudad", operador = "parecido", valor = "Bogota" } } }), owner)));

        var filtro = Payload(await toolset.ExecuteAsync("crear_filtro_contactos",
            Args(new { nombre = "Bogota MCP", criterios = new[] { new { campo = "ciudad", operador = "=", valor = "bogota" } } }), owner));
        Assert.Equal(3, filtro.GetProperty("segmento").GetProperty("alcance_motor").GetInt32()); // la inactiva no cuenta

        var probar = Payload(await toolset.ExecuteAsync("probar_filtro_contactos", Args(new { filtro = "Bogota MCP" }), owner));
        Assert.Equal(2, probar.GetProperty("segmento").GetProperty("con_correo").GetInt32());
        Assert.Equal(1, probar.GetProperty("segmento").GetProperty("con_telefono_valido").GetInt32());
        Assert.Equal(3, probar.GetProperty("muestra").GetArrayLength());

        // Plantilla de correo: sin {enlace_baja} NO se guarda; con ella si.
        Assert.Contains("No se guardo", ErrorText(await toolset.ExecuteAsync("crear_plantilla_correo",
            Args(new { nombre = "Sin baja", asunto = "Hola {nombre}", cuerpo_html = "<p>Hola {nombre}</p>" }), owner)));
        var tpl = Payload(await toolset.ExecuteAsync("crear_plantilla_correo",
            Args(new { nombre = "Propuesta MCP", asunto = "Propuesta para {empresa}", cuerpo_html = CuerpoConBaja }), owner));
        Assert.True(tpl.GetProperty("guardada").GetBoolean());

        // Paso de correo: crea el motor APAGADO con la ventana por defecto.
        var paso = Payload(await toolset.ExecuteAsync("agregar_paso_correo",
            Args(new { filtro = "Bogota MCP", plantilla = "Propuesta MCP" }), owner));
        Assert.False(paso.GetProperty("encendido").GetBoolean());
        var pasoId = paso.GetProperty("paso_id").GetString()!;
        var ver = Payload(await toolset.ExecuteAsync("ver_acciones_filtro", Args(new { filtro = "Bogota MCP" }), owner));
        var ventana = ver.GetProperty("pasos")[0].GetProperty("ventanas")[0];
        Assert.Equal("09:00", ventana.GetProperty("hora_inicio").GetString());
        Assert.Equal("1,2,3,4,5", ventana.GetProperty("dias").GetString());
        Assert.Equal("Propuesta MCP", ventana.GetProperty("plantilla_correo").GetString());

        // Ritmo (ADR-0256): "cada N dias" exige los dias; tope por dia + "una sola vez" quedan en el paso.
        Assert.Contains("cada cuantos dias", ErrorText(await toolset.ExecuteAsync("editar_paso_accion",
            Args(new { paso = pasoId, repeticion = "cada_n_dias" }), owner)));
        var ritmo = Payload(await toolset.ExecuteAsync("editar_paso_accion",
            Args(new { paso = pasoId, tope_por_dia = 500, repeticion = "una_vez" }), owner)).GetProperty("paso").GetProperty("ritmo");
        Assert.Equal(500, ritmo.GetProperty("tope_por_dia").GetInt32());
        Assert.Equal("una_vez", ritmo.GetProperty("repeticion").GetString());

        // Ventana invalida se rechaza; reemplazo valido conserva la ventana por id.
        Assert.Contains("HH:mm", ErrorText(await toolset.ExecuteAsync("ventanas_paso_accion",
            Args(new { paso = pasoId, ventanas = new[] { new { hora_inicio = "8am" } } }), owner)));
        var ventanaId = ventana.GetProperty("ventana_id").GetString()!;
        var vent = Payload(await toolset.ExecuteAsync("ventanas_paso_accion",
            Args(new { paso = pasoId, ventanas = new object[] { new { ventana_id = ventanaId, hora_inicio = "08:00", hora_fin = "12:00", dias = new[] { 1, 3, 5 }, paquete = 20 } } }), owner));
        var v0 = vent.GetProperty("paso").GetProperty("ventanas")[0];
        Assert.Equal(ventanaId, v0.GetProperty("ventana_id").GetString());
        Assert.Equal("1,3,5", v0.GetProperty("dias").GetString());
        Assert.Equal("Propuesta MCP", v0.GetProperty("plantilla_correo").GetString());
        // Cambiar las ventanas (un guardado que no menciona el ritmo) no lo borra.
        Assert.Equal(500, vent.GetProperty("paso").GetProperty("ritmo").GetProperty("tope_por_dia").GetInt32());
        var stepRow = await ctx.ContactWorkflowSteps.AsNoTracking().SingleAsync(s => s.Id == Guid.Parse(pasoId));
        Assert.Equal(ContactRepeatMode.Once, stepRow.RepeatMode);
        Assert.Equal(500, stepRow.DailyCap);
        var filtroId = (await ctx.ContactWorkflows.AsNoTracking().SingleAsync(w => w.Id == stepRow.ContactWorkflowId)).TerceroFiltroId;
        var progreso = await new ContactWorkflowService(ctx, tenantCtx, new AuditWriter(ctx)).GetProgressAsync(filtroId);
        var pg = Assert.Single(progreso);
        Assert.Equal(0, pg.Hoy);
        Assert.Equal(500, pg.TopePorDia);

        var review = Payload(await toolset.ExecuteAsync("revisar_acciones_filtro", Args(new { filtro = "Bogota MCP" }), owner));
        Assert.True(review.GetProperty("listo_para_encender").GetBoolean(), review.ToString());
        Assert.Equal(2, review.GetProperty("pasos")[0].GetProperty("alcanzables").GetInt32());

        // Encender exige confirmar=true.
        Assert.Contains("confirmar=true", ErrorText(await toolset.ExecuteAsync("encender_acciones_filtro", Args(new { filtro = "Bogota MCP" }), owner)));
        var on = Payload(await toolset.ExecuteAsync("encender_acciones_filtro", Args(new { filtro = "Bogota MCP", confirmar = true }), owner));
        Assert.True(on.GetProperty("encendido").GetBoolean());
        Assert.True(await ctx.SuperAdminAuditLogs.AnyAsync(l => l.ActionName == "mcp.marketing.acciones.encender"));

        // Con el motor ENCENDIDO, todo cambio que altera a quien o que se envia exige confirmar.
        Assert.Contains("ENCENDIDO", ErrorText(await toolset.ExecuteAsync("agregar_paso_correo",
            Args(new { filtro = "Bogota MCP", plantilla = "Propuesta MCP" }), owner)));
        Assert.Contains("ENCENDIDO", ErrorText(await toolset.ExecuteAsync("editar_filtro_contactos",
            Args(new { filtro = "Bogota MCP", criterios = new[] { new { campo = "ciudad", operador = "=", valor = "Cali" } } }), owner)));
        Assert.Contains("ENCENDIDO", ErrorText(await toolset.ExecuteAsync("editar_plantilla_correo",
            Args(new { plantilla = "Propuesta MCP", asunto = "Nuevo asunto {nombre}" }), owner)));
        // Renombrar el filtro no cambia el envio: no exige confirmar.
        Assert.False((await toolset.ExecuteAsync("editar_filtro_contactos", Args(new { filtro = "Bogota MCP", descripcion = "Clientes de Bogota" }), owner)).IsError);

        // Archivar una plantilla en uso exige confirmar; archivada, la revision bloquea y no se puede encender.
        var off = Payload(await toolset.ExecuteAsync("apagar_acciones_filtro", Args(new { filtro = "Bogota MCP" }), owner));
        Assert.False(off.GetProperty("encendido").GetBoolean());
        Assert.Contains("confirmar=true", ErrorText(await toolset.ExecuteAsync("archivar_plantilla_correo", Args(new { plantilla = "Propuesta MCP" }), owner)));
        Assert.True(Payload(await toolset.ExecuteAsync("archivar_plantilla_correo", Args(new { plantilla = "Propuesta MCP", confirmar = true }), owner))
            .GetProperty("archivada").GetBoolean());
        var blocked = Payload(await toolset.ExecuteAsync("revisar_acciones_filtro", Args(new { filtro = "Bogota MCP" }), owner));
        Assert.False(blocked.GetProperty("listo_para_encender").GetBoolean());
        Assert.Contains("No se encendio", ErrorText(await toolset.ExecuteAsync("encender_acciones_filtro",
            Args(new { filtro = "Bogota MCP", confirmar = true }), owner)));

        // Eliminar un filtro con motor exige confirmar; con confirmar se borra con su motor.
        Assert.Contains("confirmar=true", ErrorText(await toolset.ExecuteAsync("eliminar_filtro_contactos", Args(new { filtro = "Bogota MCP" }), owner)));
        Assert.True(Payload(await toolset.ExecuteAsync("eliminar_filtro_contactos", Args(new { filtro = "Bogota MCP", confirmar = true }), owner))
            .GetProperty("acciones_borradas").GetBoolean());
        Assert.False(await ctx.ContactWorkflows.AnyAsync());
    }

    [Fact]
    public async Task Marketing_PlantillaWhatsApp_YPasoWhatsApp()
    {
        var seed = await SeedTenantAsync("Mcp Marketing WhatsApp");
        var lineId = Guid.CreateVersion7();
        await using (var c = _fixture.CreateContext(seed.TenantId))
        {
            c.WhatsAppLines.Add(new WhatsAppLine
            {
                Id = lineId,
                TenantId = seed.TenantId,
                InstanceName = "Linea Evo MCP",
                Provider = WhatsAppProvider.Evolution,
                Status = WhatsAppLineStatus.Connected
            });
            c.Terceros.Add(new Tercero { TenantId = seed.TenantId, Nombre = "Fer Pereira", Tipo = TerceroTipo.Persona, Ciudad = "Pereira", Telefono = "3109876543" });
            await c.SaveChangesAsync();
        }
        await using var ctx = _fixture.CreateContext(seed.TenantId);
        var tenantCtx = new TestTenantContext(seed.TenantId, seed.OwnerPlatformId);
        var (_, _, toolset) = Build(ctx, tenantCtx, withMarketing: true);
        var owner = Actor(seed, owner: true);

        var crear = Payload(await toolset.ExecuteAsync("crear_plantilla_whatsapp", Args(new
        {
            nombre = "aviso_pedido_mcp",
            categoria = "Utility",
            cuerpo = "Hola {{cliente}}, tu pedido ya esta listo para recoger en nuestra sede principal de lunes a viernes.",
            variables = new[] { new { token = "cliente", ejemplo = "Ana" } }
        }), owner));
        Assert.Equal("Draft", crear.GetProperty("estado").GetString());
        var lista = Payload(await toolset.ExecuteAsync("listar_plantillas_whatsapp", "{}", owner));
        Assert.Contains(lista.GetProperty("plantillas").EnumerateArray(), p => p.GetProperty("nombre").GetString() == "aviso_pedido_mcp");

        // Someter y probar exigen confirmar; en una linea Evolution someter no sale a Meta (queda aprobada).
        Assert.Contains("confirmar=true", ErrorText(await toolset.ExecuteAsync("someter_plantilla_whatsapp", Args(new { plantilla = "aviso_pedido_mcp" }), owner)));
        Assert.Contains("confirmar=true", ErrorText(await toolset.ExecuteAsync("prueba_plantilla_whatsapp",
            Args(new { plantilla = "aviso_pedido_mcp", telefono = "3001112233" }), owner)));
        var sub = Payload(await toolset.ExecuteAsync("someter_plantilla_whatsapp", Args(new { plantilla = "aviso_pedido_mcp", confirmar = true }), owner));
        Assert.Equal("Approved", sub.GetProperty("estado").GetString());

        // Paso de WhatsApp en una linea Evolution: exige 'texto'.
        var filtro = Payload(await toolset.ExecuteAsync("crear_filtro_contactos",
            Args(new { nombre = "Pereira MCP", criterios = new[] { new { campo = "ciudad", operador = "=", valor = "Pereira" } } }), owner));
        Assert.Contains("texto", ErrorText(await toolset.ExecuteAsync("agregar_paso_whatsapp", Args(new { filtro = "Pereira MCP" }), owner)));
        var paso = Payload(await toolset.ExecuteAsync("agregar_paso_whatsapp",
            Args(new { filtro = "Pereira MCP", texto = "Hola {nombre}, te escribimos de la empresa." }), owner));
        Assert.False(paso.GetProperty("encendido").GetBoolean());
        var review = Payload(await toolset.ExecuteAsync("revisar_acciones_filtro", Args(new { filtro = "Pereira MCP" }), owner));
        Assert.True(review.GetProperty("listo_para_encender").GetBoolean(), review.ToString());
        Assert.Equal(1, review.GetProperty("pasos")[0].GetProperty("alcanzables").GetInt32());
        Assert.Equal(1, filtro.GetProperty("segmento").GetProperty("con_telefono_valido").GetInt32());

        // Archivar / restaurar.
        Assert.False(Payload(await toolset.ExecuteAsync("archivar_plantilla_whatsapp", Args(new { plantilla = "aviso_pedido_mcp" }), owner))
            .GetProperty("activa").GetBoolean());
        Assert.True(Payload(await toolset.ExecuteAsync("restaurar_plantilla_whatsapp", Args(new { plantilla = "aviso_pedido_mcp" }), owner))
            .GetProperty("activa").GetBoolean());
    }

    // ---- Servicios reales del modulo de marketing ----

    private static (IGestorContactosService? Gestor, IContactWorkflowService? Flows, IEmailTemplateService? Mails,
        IWhatsAppTemplateService? Was, IReadOnlyList<ITemplateAgentToolset>? Agents) MarketingServices(EcorexDbContext ctx, ITenantContext tenant)
    {
        var links = new MkLinks();
        var was = new WhatsAppTemplateService(ctx, tenant, new AuditWriter(ctx), TimeProvider.System,
            Unused<IYCloudApiClient>(), new PlainSecrets(), Unused<IWhatsAppConnectorService>(), Unused<IGupshupApiClient>());
        var agents = new ITemplateAgentToolset[]
        {
            new EmailTemplateAgentToolset(ctx, tenant, new NoOpEmailSender(), links, new EmailBrandService(ctx, tenant, links)),
            new WhatsAppTemplateAgentToolset(ctx, was, links)
        };
        return (new GestorContactosService(ctx, tenant, new OportunidadEstadoService(ctx, tenant),
                new TerceroDefaultsService(ctx, new DataLookupService(ctx, new DataContainerService(ctx, tenant)))),
            new ContactWorkflowService(ctx, tenant, new AuditWriter(ctx)),
            new EmailTemplateService(ctx, tenant), was, agents);
    }

    private sealed class MkLinks : INotifyLinkBuilder
    {
        public string? BuildTaskLink(Guid taskId) => null;
        public string? BuildDecisionLink(string token) => null;
        public string? BuildSignatureLink(string token) => null;
        public string? ToAbsoluteUrl(string? pathOrUrl) => pathOrUrl is null ? null : "https://app.test" + pathOrUrl;
    }

    /// <summary>Doble que falla si se llama: YCloud y el conector no deben usarse en estas pruebas (linea Evolution).</summary>
    private static T Unused<T>() where T : class => DispatchProxy.Create<T, UnusedProxy>();

    public class UnusedProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
            => throw new NotSupportedException($"{targetMethod?.Name} no debe llamarse en esta prueba.");
    }
}
