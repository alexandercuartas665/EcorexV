using System.Globalization;
using System.Security.Claims;
using Ecorex.Application;
using Ecorex.Application.Common;
using Ecorex.Application.Common.Auth;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure;
using Ecorex.Infrastructure.Persistence;
using Ecorex.SuperAdmin.Agents;
using Ecorex.SuperAdmin.Auth;
using Ecorex.SuperAdmin.Components;
using Ecorex.SuperAdmin.Maqueta;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Override local NO versionado (gitignored: appsettings.*.local.json) para apuntar el dev a una
// BD propia (p.ej. la de la nube dev/staging) sin poner la credencial en el repo publico. Si el
// archivo no existe, no pasa nada; la conexion sigue saliendo de ECOREX_DB_CONNECTION / appsettings.
builder.Configuration.AddJsonFile("appsettings.Development.local.json", optional: true, reloadOnChange: false);

// Formato numerico uniforme en todo el sistema, independiente del locale del servidor (dev o Railway):
// coma = separador de miles, punto = decimal (ej. 3,500,000.50). Evita que el host cambie como se ven los montos.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddHubOptions(options =>
    {
        // Sube el limite de mensajes del circuito SignalR: al arrastrar y soltar archivos al chat,
        // el contenido viaja como base64 por invokeMethodAsync y el limite por defecto (32 KB) lo
        // rechazaba en silencio. 32 MB cubre el tope de 16 MB del archivo (~21 MB en base64).
        options.MaximumReceiveMessageSize = 32L * 1024 * 1024;
        // R2 (estabilidad del circuito): tolerar clientes lentos y pestanas en SEGUNDO PLANO. El navegador
        // estrangula los timers en background y el keepalive del cliente baja a ~1/min; con el
        // ClientTimeoutInterval por defecto (30s) el servidor tiraba el circuito y reconectaba cada ~52s
        // (pantalla en blanco hasta reconectar). Se sube el timeout del cliente por encima de ese ~1/min.
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(90);
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);
        options.HandshakeTimeout = TimeSpan.FromSeconds(30);
    });

// R2: retiene el circuito desconectado unos minutos para que una reconexion RECUPERE el estado (sin
// re-renderizar en blanco). Complementa el auto-reconnect del cliente y el timeout de arriba.
builder.Services.Configure<Microsoft.AspNetCore.Components.Server.CircuitOptions>(o =>
{
    o.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(5);
});

// Motor de Reportes / Ola 2 (ADR-0051): editor+visor Bold Reports (RDL).
// Registro de licencia: la clave se lee de Bold:LicenseKey (user-secrets/env, NUNCA versionada).
// Sin clave, los componentes corren en modo EVALUACION (marca de agua), no fallan.
var boldLicenseKey = builder.Configuration["Bold:LicenseKey"];
if (!string.IsNullOrWhiteSpace(boldLicenseKey))
{
    Bold.Licensing.BoldLicenseProvider.RegisterLicense(boldLicenseKey);
}
// El Web Reporting API de Bold es un controller MVC (necesita Newtonsoft) + cache en memoria.
builder.Services.AddControllers().AddNewtonsoftJson();
builder.Services.AddMemoryCache();

// API REST de configuracion tenant-scoped (FASE 1, ADR-0058): almacen en memoria de corridas de
// importacion lanzadas por la API + documento OpenAPI para /api/config. El store es singleton (una
// corrida = un runId por proceso). AddOpenApi expone /openapi/v1.json (built-in de ASP.NET Core).
builder.Services.AddSingleton<Ecorex.SuperAdmin.Endpoints.ConfigRunStore>();
// Tickets de un solo uso para el PDF de un libro de indicadores (ADR-0158): singleton sobre IMemoryCache.
builder.Services.AddSingleton<Ecorex.SuperAdmin.Services.IAnalisisPdfTickets, Ecorex.SuperAdmin.Services.AnalisisPdfTickets>();
builder.Services.AddOpenApi();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();

// Nombre de cookie POR INSTANCIA (solo dev). En localhost el puerto NO forma parte del scope de una cookie,
// asi que varias instancias (distintos puertos/tenants) comparten ".AspNetCore.Cookies" y la sesion de una
// pisa la de las otras (riesgo: una pestana "cruzada" escribe en el tenant equivocado). Con un
// ECOREX_COOKIE_SUFFIX distinto por lanzamiento dev cada instancia usa su propio nombre y ya no se cruzan.
// Vacio (PROD) -> nombre DEFAULT de hoy: prod queda intacto (y ademas prod ya aisla por subdominio de tenant,
// host distinto = cookie distinta).
var cookieSuffix = Environment.GetEnvironmentVariable("ECOREX_COOKIE_SUFFIX");
var hasCookieSuffix = !string.IsNullOrWhiteSpace(cookieSuffix);
var authCookieName = hasCookieSuffix ? $".Ecorex.Auth.{cookieSuffix}" : ".AspNetCore.Cookies";

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        // 30 dias deslizantes: con "Recordar sesion" marcado la cookie es persistente (IsPersistent)
        // y dura hasta 30 dias renovandose en cada visita; sin marcar es cookie de sesion (muere al
        // cerrar el navegador). Antes eran 8h, lo que obligaba a re-loguear con frecuencia.
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
        // Nombre namespaced por instancia en dev; default identico al de hoy en prod (ver arriba).
        options.Cookie.Name = authCookieName;
        // Usuario suspendido o eliminado: pierde la sesion en un minuto, no al vencer la cookie.
        options.Events.OnValidatePrincipal = SessionRevalidator.ValidateCookieAsync;
    });
builder.Services.AddSingleton<SessionRevalidator>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler, SessionCircuitHandler>();

// Antiforgery con el MISMO sufijo para que tampoco cruce entre instancias dev. Solo se fija cuando hay
// sufijo: sin el, se respeta el nombre DEFAULT que Blazor asigna (prod intacto).
if (hasCookieSuffix)
{
    builder.Services.AddAntiforgery(o => o.Cookie.Name = $".Ecorex.Antiforgery.{cookieSuffix}");
}
builder.Services.AddAuthorizationBuilder()
    // Operador de plataforma (Super Admin / roles internos): tiene claim platform_role.
    .AddPolicy("PlatformOperator", p => p.RequireClaim("platform_role"))
    // Solo SuperAdmin (alta del equipo de plataforma).
    .AddPolicy("SuperAdminOnly", p => p.RequireClaim("platform_role", "SuperAdmin"))
    // Miembro de una agencia: tiene claim tenant_id.
    .AddPolicy("TenantMember", p => p.RequireClaim("tenant_id"))
    // Hub de maquetas (ADR-0178): usuario de un tenant (las tarjetas caen en su tenant). Solo Development/flag.
    .AddPolicy(Ecorex.SuperAdmin.Maqueta.MaquetaHub.Policy, p => p.RequireClaim("tenant_id"))
    // ---- Policies por modulo ----
    // Ola 7 (endurecimiento) PASO 2 REALIZADO para la familia Tareas: estas policies ya no son
    // placeholder de tenant_id: derivan el requisito REAL del Module Registry (PermissionRequirement
    // Modulo x Accion), sin tocar las paginas -solo cambia la definicion aqui-. El handler concede a
    // Owner/Admin y sin-rol (Unrestricted, fail-open); solo un rol limitado sin el permiso queda fuera.
    // "Formularios.Disenar" es una POLICY COMPUESTA (multi-permiso del legacy): exige VER *y* EDITAR
    // formularios (dos PermissionRequirement = AND). Route-keys del catalogo: actividades/proyectos/
    // flujos/formularios (ModuleCatalogFallback / menu Item Route).
    .AddPolicy("Tareas.Ver", p => p.RequireClaim("tenant_id")
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("actividades", Ecorex.Application.Roles.PermissionAction.View)))
    .AddPolicy("Proyectos.Ver", p => p.RequireClaim("tenant_id")
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("proyectos", Ecorex.Application.Roles.PermissionAction.View)))
    .AddPolicy("Flujos.Ver", p => p.RequireClaim("tenant_id")
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("flujos", Ecorex.Application.Roles.PermissionAction.View)))
    // Lineas WhatsApp y Conversaciones: antes solo [Authorize] (la URL directa entraba aunque el menu las ocultara).
    // Route-keys sembradas en DatabaseSeeder (seccion Infraestructura IA). Las acciones finas (crear/editar/eliminar)
    // se resuelven dentro de cada pagina con ICurrentPermissions.
    .AddPolicy("Lineas.Ver", p => p.RequireClaim("tenant_id")
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("lineas", Ecorex.Application.Roles.PermissionAction.View)))
    .AddPolicy("Conversaciones.Ver", p => p.RequireClaim("tenant_id")
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("conversaciones", Ecorex.Application.Roles.PermissionAction.View)))
    // ADR-0038: la policy "MisPasos.Ver" y la pagina /mis-pasos fueron RETIRADAS. El runtime de
    // flujos vive en el detalle de la tarea; los pasos pendientes se descubren en el tablero.
    // COMPUESTA (AND): disenar formularios exige ver Y editar el modulo formularios.
    .AddPolicy("Formularios.Disenar", p => p.RequireClaim("tenant_id")
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("formularios", Ecorex.Application.Roles.PermissionAction.View))
        .AddRequirements(new Ecorex.SuperAdmin.Auth.PermissionRequirement("formularios", Ecorex.Application.Roles.PermissionAction.Edit)))
    .AddPolicy("Reglas.Editar", p => p.RequireClaim("tenant_id"))
    .AddPolicy("Conceptos.Editar", p => p.RequireClaim("tenant_id"))
    .AddPolicy("Dependencias.Ver", p => p.RequireClaim("tenant_id"))
    .AddPolicy("ModulosWeb.Administrar", p => p.RequireClaim("tenant_id"))
    .AddPolicy("ExtraccionDatos.Editar", p => p.RequireClaim("tenant_id"))
    // Conexiones de datos externas propias del tenant (tenant-scoped, con escritura por conexion).
    .AddPolicy("Conexiones.Editar", p => p.RequireClaim("tenant_id"))
    // Inventarios (grupo Sistema - Inventarios, ADR-0027): items 000066 + catalogos
    // 000556/000502/000506/000606/000498. Paso 1: mismo requisito que TenantMember.
    .AddPolicy("Inventario.Ver", p => p.RequireClaim("tenant_id"))
    // Plantillas HSM de WhatsApp (ADR-0029): editor de plantillas del CRM heredado. Paso 1:
    // mismo requisito que TenantMember (claim tenant_id). Paso 2 (Module Registry) pendiente.
    .AddPolicy("PlantillasWhatsApp.Editar", p => p.RequireClaim("tenant_id"))
    // Administrador de Menu (menu configurable por perfil, Ola 2, ADR-0030): editor de vistas
    // y nodos del menu del workspace. Paso 1: mismo requisito que TenantMember (claim tenant_id)
    // para no cambiar el acceso. TODO (paso 2): restringir a Owner/Admin del tenant (tenant_role)
    // -es una pantalla de gobierno del tenant- derivandolo del rol del TenantUser.
    // Ola 7 (endurecimiento) - policy de GOBIERNO: el editor del menu del tenant es una pantalla de
    // gobierno, se restringe a Owner/Admin del tenant (claim tenant_role), no a cualquier miembro.
    .AddPolicy("ConfiguracionMenu.Administrar", p => p.RequireClaim("tenant_role", "Owner", "Admin"))
    // Administracion de usuarios del tenant (modulo 000073, ADR-0031): CRUD de usuarios del
    // tenant (invitar, rol, estado, clave, vista de menu). Paso 1: mismo requisito que
    // TenantMember (claim tenant_id) para no cambiar el acceso. TODO (paso 2): restringir a
    // Owner/Admin del tenant (claim tenant_role) -es gobierno del tenant- derivandolo del rol.
    .AddPolicy("AdmUsuarios.Editar", p => p.RequireClaim("tenant_id"))
    // Roles y permisos (Ola B1, ADR-0032): matriz de permisos Modulo x Accion por tenant y
    // asignacion de rol a usuario. Paso 1: mismo requisito que TenantMember (claim tenant_id)
    // para no cambiar el acceso. TODO (paso 2 / Ola B2): restringir a Owner/Admin del tenant
    // (claim tenant_role) -es gobierno del tenant- y hacer cumplir el set efectivo por modulo.
    .AddPolicy("RolesPermisos.Administrar", p => p.RequireClaim("tenant_id"))
    // Requerimientos y Compras (Capa 10, Ola 6). Ver/operar la grilla: cualquier miembro del tenant.
    // Configurar origenes + matriz de proveedores y EJECUTAR la compra (crea una actividad): gobierno
    // del modulo, restringido a Owner/Admin del tenant (claim tenant_role).
    .AddPolicy("Compras.Ver", p => p.RequireClaim("tenant_id"))
    .AddPolicy("Compras.Configurar", p => p.RequireClaim("tenant_role", "Owner", "Admin"))
    // Ficha de empresa / administracion de tenants (modulo 000072, ADR-0026). Es GOBIERNO
    // multi-tenant: vive en el area PlatformAdmin junto a /tenants y /plans, por eso exige
    // platform_role (igual que PlatformOperator), NO tenant_id. El item 000072 del NavMenu
    // se movio del menu del tenant al area de plataforma.
    .AddPolicy("AdmEmpresas.Ver", p => p.RequireClaim("platform_role"));

// Enforcement dinamico de permisos por rol (Ola B2, ADR-0033). El policy provider materializa al
// vuelo las policies con prefijo "Perm:{moduleKey}:{action}" (gate tenant_id + PermissionRequirement)
// y DELEGA el resto en el default provider, asi que las policies existentes no cambian. El handler
// consulta ICurrentPermissions (regla opt-in: Owner/Admin y sin-rol = Unrestricted; fail-open).
builder.Services.AddScoped<Ecorex.SuperAdmin.Auth.ICurrentPermissions, Ecorex.SuperAdmin.Auth.CurrentPermissions>();
// Turno unico para las consultas de la galeria de reportes y sus paneles (comparten el DbContext del circuito).
builder.Services.AddScoped<Ecorex.SuperAdmin.Components.Shared.Reporting.ReportingDbGate>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider, Ecorex.SuperAdmin.Auth.PermissionPolicyProvider>();
builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, Ecorex.SuperAdmin.Auth.PermissionAuthorizationHandler>();

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
// Guard SSRF del modulo de extraccion (ADR-0025): en Development se permite SOLO loopback
// para que la fuente demo apunte al endpoint propio /api/demo/scrape-sample sin depender
// de internet. En produccion queda el default seguro de Infrastructure (sin loopback).
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton(new Ecorex.Application.Scraping.ScrapeGuardOptions { AllowLoopback = true });
    // DataProtection en DEV segun a que BD apunta:
    //  - BD local propia (SkipDemoSeed=false): keyring en ARCHIVO local (reinicios estables, no toca la BD).
    //  - BD REAL / prod via tunel (SkipDemoSeed=true): keyring en la BD, el MISMO que usa prod, para poder
    //    DESCIFRAR los secretos cifrados por prod (API keys de IA, SMTP, credenciales de conector). Sin esto,
    //    el dev no puede validar nada que dependa de un secreto cifrado por prod. Prod ya tiene una llave
    //    activa, asi que el dev la LEE (no crea una nueva). En prod queda igual (persistencia al DbContext).
    var devSharesProdKeyring = builder.Configuration.GetValue<bool>("Ecorex:SkipDemoSeed")
        || string.Equals(Environment.GetEnvironmentVariable("ECOREX_SKIP_DEMO_SEED"), "true", StringComparison.OrdinalIgnoreCase);
    if (devSharesProdKeyring)
    {
        builder.Services.AddDataProtection()
            .SetApplicationName("Ecorex")
            .PersistKeysToDbContext<Ecorex.Infrastructure.Persistence.EcorexDbContext>();
    }
    else
    {
        builder.Services.AddDataProtection()
            .SetApplicationName("Ecorex")
            .PersistKeysToFileSystem(new System.IO.DirectoryInfo(
                System.IO.Path.Combine(builder.Environment.ContentRootPath, ".dpkeys-dev")));
    }
}
else
{
    // PRODUCCION: persiste las llaves de DataProtection en la BD (EcorexDbContext implementa
    // IDataProtectionKeyContext; la tabla data_protection_keys ya existe). SIN esto, cada recreacion
    // del contenedor en un deploy generaba llaves NUEVAS e invalidaba la cookie de TODOS los usuarios
    // (se deslogueaban en cada despliegue). Con la persistencia en BD las llaves sobreviven al deploy.
    builder.Services.AddDataProtection()
        .SetApplicationName("Ecorex")
        .PersistKeysToDbContext<Ecorex.Infrastructure.Persistence.EcorexDbContext>();
}
// Contexto de tenant con soporte ambient: por cookie en peticiones, fijable en background (webhook -> agente).
builder.Services.AddScoped<ITenantContext, Ecorex.SuperAdmin.Auth.AmbientTenantContext>();

// Chat en tiempo real (SignalR): reemplaza el broadcaster no-op por el real.
builder.Services.AddSignalR();
// Agente Conector On-Prem (doc 03): esquema bearer "Agent" (no-default), registro de presencia,
// emisor de token y endpoints. No altera la auth de cookies existente.
builder.Services.AddAgentChannel(builder.Configuration);
builder.Services.AddScoped<Ecorex.Application.Tenancy.IChatBroadcaster, Ecorex.SuperAdmin.RealTime.SignalRChatBroadcaster>();
// Nucleo de tareas en tiempo real (FASE 3): reemplaza el broadcaster no-op por el real.
builder.Services.AddScoped<Ecorex.Application.Tenancy.ITaskBroadcaster, Ecorex.SuperAdmin.RealTime.SignalRTaskBroadcaster>();
builder.Services.AddScoped<Ecorex.Application.Tenancy.IAgentProgressBroadcaster, Ecorex.SuperAdmin.RealTime.SignalRAgentProgressBroadcaster>();
// #4b: badge de notificaciones en vivo.
builder.Services.AddScoped<Ecorex.Application.Notifications.INotificationBroadcaster, Ecorex.SuperAdmin.RealTime.SignalRNotificationBroadcaster>();
// Formularios-modulo (ola F4): bandeja en vivo.
builder.Services.AddScoped<Ecorex.Application.Tenancy.IFormRecordBroadcaster, Ecorex.SuperAdmin.RealTime.SignalRFormRecordBroadcaster>();
// Radicacion real de eventos RADIAN en NEWTON (Fase 2, acto legal irreversible). Lo usa ConciliacionDianService
// (modulo /conciliacion-dian) cuando el usuario confirma el envio; el dry-run no lo necesita.
builder.Services.AddScoped<Ecorex.Application.Automatizaciones.ConciliacionDian.INewtonEventSender, Ecorex.SuperAdmin.Agents.NewtonEventSender>();
// Gestor UNIFICADO de archivos (Azure Blob / disco), transversal a todos los modulos. Registra en StoredFile.
builder.Services.AddScoped<Ecorex.Application.Storage.IFileStorageService, Ecorex.SuperAdmin.Services.FileStorageService>();
// Integracion maqueta (ADR-0176): anotaciones del admin de la maqueta -> tarjetas (usa el gestor de archivos para la captura).
builder.Services.AddScoped<Ecorex.Application.Integraciones.Maqueta.IMaquetaSolicitudService, Ecorex.Application.Integraciones.Maqueta.MaquetaSolicitudService>();
// Hub de maquetas /maqueta (ADR-0178): registro de proyectos (seccion MaquetaHub). Inactivo salvo Development/flag.
builder.Services.AddMaquetaHub(builder.Configuration, builder.Environment.IsDevelopment());
// Maquetas en la nube (ADR-0179): proyectos/versiones por ZIP + cache en disco para servirlas en /maqueta/{slug}/.
builder.Services.AddScoped<Ecorex.Application.Integraciones.Maqueta.IMockupService, Ecorex.Application.Integraciones.Maqueta.MockupService>();
// Enlaces publicos de maquetas con clave y vencimiento (ADR-0259).
builder.Services.AddScoped<Ecorex.Application.Integraciones.Maqueta.IMockupShareService, Ecorex.Application.Integraciones.Maqueta.MockupShareService>();
builder.Services.AddScoped<Ecorex.Application.Integraciones.Maqueta.IMockupSuggestionService, Ecorex.Application.Integraciones.Maqueta.MockupSuggestionService>();
// Cerebro digital de la maqueta (ADR-0183): notas enlazadas tipo Obsidian, backlinks, grafo e importacion de vault.
builder.Services.AddScoped<Ecorex.Application.Integraciones.Maqueta.IMockupBrainService, Ecorex.Application.Integraciones.Maqueta.MockupBrainService>();
// ADR-0200: catalogo de cerebros (modulo Cerebros, categorias, vinculo con maquetas).
builder.Services.AddScoped<Ecorex.Application.Integraciones.Cerebro.IBrainService, Ecorex.Application.Integraciones.Cerebro.BrainService>();
// ADR-0200 ola 3: cerebros plantilla de plataforma (Super Admin) y su siembra por tenant.
builder.Services.AddScoped<Ecorex.Application.Integraciones.Cerebro.IBrainTemplateService, Ecorex.Application.Integraciones.Cerebro.BrainTemplateService>();
builder.Services.AddScoped<Ecorex.SuperAdmin.Cerebros.BrainTemplatePublisher>();
// MCP de maquetas (ADR-0182): aqui y no en Application porque depende de IMockupService/IMockupBrainService.
builder.Services.AddScoped<Ecorex.Application.Mcp.IMaquetaMcpToolset, Ecorex.Application.Mcp.MaquetaMcpToolset>();
builder.Services.AddSingleton<MockupSiteCache>();
// Galeria de imagenes de plantillas (ADR-0177): sube al gestor unificado (por eso se registra aqui, no en Application).
builder.Services.AddScoped<Ecorex.Application.Gestor.ITemplateGalleryService, Ecorex.Application.Gestor.TemplateGalleryService>();
// Entrada de imagenes/videos por la IA (ADR-0228): enlace de subida /subir/{token} y copiar a la galeria/biblioteca.
builder.Services.AddScoped<Ecorex.Application.Medios.IMediaIntakeService, Ecorex.Application.Medios.MediaIntakeService>();
// Analizador de documentos (modulo /analizador-documentos): carga de lotes de PDF al almacenamiento unificado.
builder.Services.AddScoped<Ecorex.Application.DocumentosAnalisis.IDocumentoAnalisisService, Ecorex.SuperAdmin.Services.DocumentoAnalisisService>();
// Modulo de Analisis (ADR-0158): actor + compuerta unica de consultas por circuito (pagina, modal y embebidos).
builder.Services.AddScoped<Ecorex.SuperAdmin.Services.AnalisisSesion>();
// Aviso en proceso para el spinner por archivo (worker -> parrilla Blazor, mismo proceso).
builder.Services.AddSingleton<Ecorex.SuperAdmin.RealTime.IDocumentoAnalisisNotifier, Ecorex.SuperAdmin.RealTime.DocumentoAnalisisNotifier>();
// HttpClient dedicado para la llamada de VISION del Analizador (lotes de imagenes): timeout largo, aparte del
// de 60s del chat de agentes, porque el pipeline corre en background y una pagina de muchas imagenes tarda mas.
builder.Services.AddHttpClient(Ecorex.SuperAdmin.Services.DocumentoAnalisisService.VisionHttpClientName,
    static c => c.Timeout = TimeSpan.FromMinutes(5));

// Atencion automatica del agente de IA por lineas de WhatsApp: lector de recursos (wwwroot) +
// despachador en background con debounce (reemplaza la cola no-op de Application).
builder.Services.AddSingleton<Ecorex.Application.Tenancy.IAgentAssetReader, Ecorex.SuperAdmin.RealTime.WebRootAgentAssetReader>();
builder.Services.AddSingleton<Ecorex.SuperAdmin.RealTime.AgentReplyDispatcher>();
builder.Services.AddSingleton<Ecorex.Application.Tenancy.IAgentReplyQueue>(sp => sp.GetRequiredService<Ecorex.SuperAdmin.RealTime.AgentReplyDispatcher>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<Ecorex.SuperAdmin.RealTime.AgentReplyDispatcher>());
// ADR-0269: anota en la bitacora del encargo los avances que bloqueo el guarda. Consume una cola en memoria de
// este mismo proceso: no compite con otras instancias, por eso no depende de ECOREX_DISABLE_WORKERS.
builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.PtIntentosWorker>();
builder.Services.AddSingleton(new Ecorex.Application.PreciosTransferencia.PtArchivosOpciones(
    builder.Configuration.GetValue("PreciosTransferencia:MaxArchivoMb", 250)));
// ECOREX_DISABLE_WORKERS=true apaga los motores autonomos (programaciones, importaciones, agentes en
// nodos y acciones por filtro). Se usa cuando una instancia de DESARROLLO se conecta a la BD de PROD
// solo para ver datos: asi NO compite con los workers del contenedor de prod ni dispara acciones
// (mensajes, pasos de agente) por duplicado. En prod la variable no se define -> los motores corren.
var disableWorkers = string.Equals(
    Environment.GetEnvironmentVariable("ECOREX_DISABLE_WORKERS"), "true", StringComparison.OrdinalIgnoreCase);
if (!disableWorkers)
{
    // Motor de programaciones (modulo 000889, ola P2): dispara las programaciones vencidas. Vive AQUI y no en
    // Ecorex.Workers porque el compose de prod solo levanta este servicio (ver deploy/docker-prod).
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ScheduledJobWorker>();
    // ADR-0225 ola 2: programaciones de mantenimiento -> actividades del concepto (flujo + tablero).
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.MttoProgramacionWorker>();
    // ADR-0268: flujos y avisos con fecha de Precios de Transferencia.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.PtProgramacionWorker>();
    // Importaciones programadas (contenedor de datos): dispara los refrescos vencidos via agente y cierra
    // las peticiones colgadas. Mismo motivo para vivir aqui que el worker de arriba.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ImportSchedulerWorker>();
    // ADR-0199: paso de clasificacion con IA despues de cada importacion ok (aparte para no frenar la ingesta).
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ImportClassifyWorker>();
    // Agentes de IA en nodos (ola 2): atiende los pasos de flujo cuyo nodo tiene agente. Es el disparo
    // ASINCRONO que mantiene la llamada al proveedor de IA fuera de la transaccion del motor de flujos.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.WorkflowAgentStepWorker>();
    // Motor de acciones por filtro de contactos (ADR-0056, Fase 2): dispara las ventanas vigentes de cada
    // ContactWorkflow activo (dedupe/rate). Mismo motivo para vivir aqui que los workers de arriba.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ContactWorkflowWorker>();
    // Cola del paso "Completar datos" (ADR-0230): la Colmena busca telefono/correo de las empresas encoladas por el
    // motor, de una en una y aparte, para no frenar los envios del worker de arriba.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ContactEnrichWorker>();
    // Estado de aprobacion de plantillas WhatsApp sometidas a Meta via YCloud (ADR-0184): cada 10 min pasa las
    // que estan en revision a Aprobada/Rechazada/Pausada, para que aparezcan solas en el paso WhatsApp del motor.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.WhatsAppTemplateStatusWorker>();
    // Auto-run de las busquedas de contactos programadas (Bolsa 000740): corre las que vencieron via el
    // mismo IContactSearchRunner que "Correr ahora". Config ContactSearchScheduler:Enabled/TickSeconds.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ContactSearchScheduleWorker>();
    // Secuencia de reactivacion del agente: revive contactos dormidos (texto <=24h / plantilla >24h, regla
    // de Meta). Mismo motivo para vivir aqui que los workers de arriba (prod solo levanta ecorex-app).
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.AgentReactivationWorker>();
    // Auto-archivado de tareas cerradas por tablero (ADR-0123): archiva lo que lleva N dias cerrado en
    // una columna de cierre. Mismo motivo para vivir aqui que los workers de arriba (prod solo levanta ecorex-app).
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.TaskAutoArchiveWorker>();
    // Recordatorios de turnos de Agendas (ADR-0167): cada minuto envia los recordatorios que ya tocan.
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.AgendaRecordatorioWorker>();
}

// Analizador de documentos: procesa los PDFs encolados (rasterizar -> IA de vision -> separar), varios a la vez.
// En prod corre con los demas workers. En DESARROLLO contra la BD de prod (ECOREX_DISABLE_WORKERS=true) se puede
// habilitar SOLO este worker con ECOREX_ENABLE_DOCANALISIS_WORKER=true para probar el Analizador sin encender los
// motores que disparan acciones externas (mensajes de WhatsApp, pasos de agente, programaciones).
var enableDocAnalisisWorker = !disableWorkers || string.Equals(
    Environment.GetEnvironmentVariable("ECOREX_ENABLE_DOCANALISIS_WORKER"), "true", StringComparison.OrdinalIgnoreCase);
if (enableDocAnalisisWorker)
{
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.DocumentoAnalisisProcesadorWorker>();
}
// ADR-0217: cola de publicacion del Estudio de contenido (estados de WhatsApp y, despues, redes). En prod corre con
// los demas workers; en DESARROLLO (ECOREX_DISABLE_WORKERS=true) se habilita SOLO este con
// ECOREX_ENABLE_MARKETING_WORKER=true, para probar la publicacion sin encender los motores que disparan otras acciones.
if (!disableWorkers || string.Equals(
    Environment.GetEnvironmentVariable("ECOREX_ENABLE_MARKETING_WORKER"), "true", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.MarketingPublishWorker>();
}
// ADR-0232: cargas de los Historicos. Igual que el anterior, en DESARROLLO se enciende solo con su propia variable.
if (!disableWorkers || string.Equals(
    Environment.GetEnvironmentVariable("ECOREX_ENABLE_HISTORICOS_WORKER"), "true", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.HistoricoCargaWorker>();
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.PronosticoWorker>(); // ADR-0234
}
// ADR-0247: cargas masivas de contactos ya confirmadas.
if (!disableWorkers || string.Equals(
    Environment.GetEnvironmentVariable("ECOREX_ENABLE_CARGA_CONTACTOS_WORKER"), "true", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddHostedService<Ecorex.SuperAdmin.RealTime.ContactBulkImportWorker>();
}
// Tunel de desarrollo real (cloudflared); reemplaza el no-op de Application.
builder.Services.AddSingleton<Ecorex.Application.Tenancy.IDevTunnel, Ecorex.SuperAdmin.RealTime.CloudflaredTunnel>();
// Gate por circuito que serializa el acceso al DbContext desde todos los DynamicFormRenderer del
// mismo circuito (evita "second operation on this context" cuando dos formularios cargan a la vez).
builder.Services.AddScoped<Ecorex.SuperAdmin.Services.CircuitFormGate>();
// Titulo de pantalla = nombre del elemento en el menu del tenant (Administrador de Menu).
builder.Services.AddScoped<Ecorex.SuperAdmin.Services.MenuTitleService>();
// Almacen de los binarios del Gestor Documental. Se registra AQUI y no en Application porque es
// la unica capa que conoce WebRootPath; el servicio documental solo ve la interfaz.
builder.Services.AddScoped<Ecorex.Application.Documentos.IDocumentoFileStore,
    Ecorex.SuperAdmin.Services.DocumentoFileStore>();
// Publica el PDF de una cotizacion como MEDIA del header de una plantilla HSM (YCloud). Se registra AQUI
// porque es la unica capa que conoce WebRootPath; NodeNotifyService solo ve la interfaz.
builder.Services.AddScoped<Ecorex.Application.Notifications.ITemplateMediaStore,
    Ecorex.SuperAdmin.Services.TemplateMediaStore>();
// Config global de almacenamiento (Azure Blob), editable desde el Super Admin. Usa el SDK de Azure,
// por eso su implementacion vive en presentacion.
builder.Services.AddScoped<Ecorex.Application.Admin.IStorageConfigService,
    Ecorex.SuperAdmin.Services.StorageConfigService>();
// Sembrador one-shot del agente TravelFans (ver /admin/seed-travelfans).
builder.Services.AddScoped<Ecorex.SuperAdmin.Seeders.TravelFansAgentSeeder>();
// Plantillas de arranque del marketplace (ADR-0097): siembra formularios genericos publicados si el
// catalogo esta vacio. Idempotente por catalogo (no resucita lo que el usuario borre).
builder.Services.AddScoped<Ecorex.SuperAdmin.Seeders.MarketplaceStarterSeeder>();
// Onboarding one-shot desde db3dev (crea tenants cliente + usuarios). Se dispara con
// ECOREX_RUN_ONBOARDING=true al arrancar; los datos sensibles (cadena db3dev, cedulas) van en
// configuracion NO versionada (appsettings.Development.local.json).
builder.Services.AddScoped<Ecorex.SuperAdmin.Seeders.LegacyOnboardingSeeder>();

// Tope de aperturas del enlace publico /a/{token} (ADR-0158 D7): 30 por minuto por IP, para que el token
// no se pueda tantear a fuerza bruta. Igual para los enlaces de subida de la IA: archivos (ADR-0228) y contactos (ADR-0247),
// en su propia particion. Fuera de esas rutas no hay limite.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        var prefix = ctx.Request.Path.StartsWithSegments("/a") ? "a:"
            : ctx.Request.Path.StartsWithSegments("/subir") || ctx.Request.Path.StartsWithSegments("/api/subir") ? "s:"
            : ctx.Request.Path.StartsWithSegments("/subir-contactos") || ctx.Request.Path.StartsWithSegments("/api/contactos/carga") ? "c:"
            // Solo los intentos de clave: una maqueta pide decenas de archivos por pantalla.
            : MockupShareSite.IsUnlockAttempt(ctx) ? "mq:"
            : null;
        return prefix is not null
            ? System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
                prefix + (ctx.Connection.RemoteIpAddress?.ToString() ?? "sin-ip"),
                _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                })
            : System.Threading.RateLimiting.RateLimitPartition.GetNoLimiter("libre");
    });
});

#if DEBUG
// ADR-0266: fecha simulada del modulo de Precios de Transferencia, solo en desarrollo
// (ECOREX_PT_FECHA=2026-07-15). No existe en Release: ninguna configuracion la prende en produccion.
if (builder.Environment.IsDevelopment() && DateOnly.TryParseExact(Environment.GetEnvironmentVariable("ECOREX_PT_FECHA"), "yyyy-MM-dd", out var ptFecha))
{
    builder.Services.AddSingleton(new Ecorex.Application.PreciosTransferencia.PtFechaSimulada(ptFecha));
}
#endif

var app = builder.Build();

// Detras del proxy de Railway (TLS en el borde, HTTP al contenedor): leer
// X-Forwarded-Proto/For para que Request.Scheme sea "https". Asi las cookies
// seguras del login y UseHttpsRedirection funcionan sin bucles de redireccion.
// Debe ir lo antes posible en el pipeline.
var forwardedOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedOptions.KnownIPNetworks.Clear(); // KnownNetworks quedo obsoleto en .NET 10 (ASPDEPR005)
forwardedOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();

    // En produccion las migraciones NO se aplican solas. Si ECOREX_RUN_MIGRATIONS=true
    // (variable de Railway), aplicar las migraciones pendientes al arrancar. Es seguro
    // con una sola instancia web; el seed de demo no corre en produccion.
    if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_RUN_MIGRATIONS"), "true", StringComparison.OrdinalIgnoreCase))
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
        await db.Database.MigrateAsync();
        // Asegura que el Super Admin tambien sea Owner del tenant interno "Plataforma ECOREX" para
        // que pueda usar Pipeline, Tableros y los modulos comerciales como una agencia mas. Es
        // idempotente: si el tenant interno o la membresia ya existen no hace nada. No crea datos
        // demo. Esto es lo unico del seeder que tiene sentido correr en produccion.
        var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
        // En una BD de produccion limpia no existe ningun Super Admin (SeedAsync solo corre en
        // Development). Crearlo aqui si falta, con la clave del entorno, para que el sistema sea
        // usable tras el primer arranque sin depender de restaurar un dump previo.
        await seeder.EnsureSuperAdminAsync(Environment.GetEnvironmentVariable("ECOREX_SEED_ADMIN_PASSWORD"));
        await seeder.EnsurePlatformAdminTenantAsync();
        // Clave fuerte del Super Admin definida como secreto en la plataforma (Railway), no versionada.
        await seeder.EnsureSuperAdminPasswordAsync(Environment.GetEnvironmentVariable("ECOREX_SEED_ADMIN_PASSWORD"));
        // Catalogo global de ciudades (no es dato demo; se necesita en prod para el selector). Idempotente.
        await seeder.EnsureCiudadesAsync();
        // Catalogo global de plantillas de reportes (ADR-0062): metadato de plataforma, no dato demo. Idempotente.
        await seeder.EnsureReportTemplatesAsync();
        // Retira el item de menu "plantillas" de las vistas ya sembradas: la galeria ahora es modal en
        // Flujos/Formularios (ADR-0097). Idempotente; corre siempre.
        await seeder.RemovePlantillasMenuItemAsync();
        // Backfills de menu que ANTES solo corrian en Development: en PROD los tenants sembrados antes de que
        // existieran estos items NO los tenian. Idempotentes y cross-tenant (no duplican).
        //  - "Agentes Colmena" (ADR-0045) y "Configuracion de voz" (voz IA / llamadas telefonicas, ADR-0056)
        //    bajo Infraestructura IA.
        await seeder.EnsureAgentesColmenaMenuItemAsync();
        await seeder.EnsureVozMenuItemAsync();
        //  - "Plantillas de documento" (feature plantillas de documento, ola 1) bajo Sistema - General.
        await seeder.EnsurePlantillasDocumentoMenuItemAsync();
        //  - "Plantillas de correo" (v0.16.340) debajo de "Plantillas WhatsApp" en cada vista que lo tenga.
        await seeder.EnsurePlantillasCorreoMenuItemAsync();
        await seeder.EnsureMaquetasMenuItemAsync();
        await seeder.EnsureCerebrosMenuItemAsync();
        await seeder.EnsureFormacionMenuItemAsync();
        // ADR-0225: seccion "Mantenimientos" (Equipos + Configuracion) en todas las vistas de menu.
        await seeder.EnsureMantenimientosMenuAsync();
        await seeder.EnsurePronosticosMenuAsync();
        await seeder.EnsureMarketingMenuItemAsync();
        // Plantilla "Orden de compra" (grupo Compras) una vez por tenant (ADR-0189). Idempotente.
        await seeder.EnsureOrdenCompraTemplateAsync();
        // Plantillas de arranque del marketplace (ADR-0097): formularios genericos publicados si el
        // catalogo esta vacio. Idempotente por catalogo (no resucita lo que se borre).
        await scope.ServiceProvider.GetRequiredService<Ecorex.SuperAdmin.Seeders.MarketplaceStarterSeeder>()
            .EnsureStarterFormTemplatesAsync();
    }
}
else
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    await db.Database.MigrateAsync();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    // Guard: cuando el dev local apunta a una BD real/compartida (p.ej. produccion via tunel SSH),
    // NO sembrar datos demo. Se activa con Ecorex:SkipDemoSeed=true (en appsettings.Development
    // .local.json, gitignored) o la env var ECOREX_SKIP_DEMO_SEED=true. Migraciones y el tenant de
    // plataforma corren igual (idempotentes, sin datos demo).
    var skipDemoSeed = app.Configuration.GetValue<bool>("Ecorex:SkipDemoSeed")
        || string.Equals(Environment.GetEnvironmentVariable("ECOREX_SKIP_DEMO_SEED"), "true", StringComparison.OrdinalIgnoreCase);
    // Catalogo GLOBAL de ciudades (municipios de Colombia): no es dato demo, se siembra siempre
    // (tambien con SkipDemoSeed). Idempotente: solo agrega los municipios faltantes.
    await seeder.EnsureCiudadesAsync();
    // Catalogo GLOBAL de plantillas de reportes (ADR-0062): metadato de plataforma, se siembra siempre
    // (tambien con SkipDemoSeed). Idempotente por SourceKey.
    await seeder.EnsureReportTemplatesAsync();
    if (skipDemoSeed)
    {
        await seeder.EnsurePlatformAdminTenantAsync();
        app.Logger.LogWarning("Ecorex:SkipDemoSeed activo -> se omite la siembra de datos demo (el dev apunta a una BD real).");
    }
    else
    {
        await seeder.SeedAsync();
        await seeder.EnsurePlatformAdminTenantAsync();
        await seeder.EnsureDemoTemplateAssetsAsync();
        // Perfil de contacto de la ficha de empresa demo (modulo 000072, ADR-0026). Idempotente:
        // rellena City/Address/Phone/Email del tenant demo si quedaron vacios tras la migracion.
        await seeder.EnsureTenantProfileDemoAsync();
        // Catalogo de planes SaaS demo (Free/Pro/Empresa) para que /mi-cuenta ("Cambiar de plan")
        // tenga opciones y /plans muestre datos. Idempotente por nombre, solo Development.
        await seeder.EnsureDemoPlansAsync();
        // Modelo de datos demo con 3 tablas relacionadas (Contenedor de datos). Idempotente, solo Development.
        await seeder.EnsureDataModelDemoAsync();
        // Nucleo de tareas/proyectos demo (FASE 3, ADR-0013). Idempotente, solo Development.
        await seeder.EnsureTaskCoreDemoAsync();
        // Flujo demo del WorkflowEngine (FASE 4, ADR-0014). El motor consulta a traves del
        // filtro global de tenant, asi que la siembra fija el ambient del tenant demo.
        var workflowDemoTenantId = await db.Tenants.IgnoreQueryFilters()
            .Where(t => t.Kind == TenantKind.Demo)
            .Select(t => (Guid?)t.Id)
            .FirstOrDefaultAsync();
        if (workflowDemoTenantId is Guid workflowTenantId)
        {
            using (AmbientTenantContext.Begin(workflowTenantId))
            {
                var workflowEngine = scope.ServiceProvider
                    .GetRequiredService<Ecorex.Application.Workflows.IWorkflowEngine>();
                await seeder.EnsureWorkflowDemoAsync(workflowEngine);
                // Indice de flujos del prototipo (ADR-0022): backfill de layout + un borrador
                // y una definicion pausada, para que /flujos muestre KPIs y filtros con datos.
                var workflowDesign = scope.ServiceProvider
                    .GetRequiredService<Ecorex.Application.Workflows.IWorkflowDesignService>();
                await seeder.EnsureWorkflowIndexDemoAsync(workflowEngine, workflowDesign);
            }
        }
        // Formulario dinamico demo (FASE 4 ola 2, ADR-0015): FRM-001 activo, vinculado al
        // nodo "Cotizacion" del flujo demo. Escribe con TenantId explicito (sin ambient).
        await seeder.EnsureDynamicFormsDemoAsync();
        // Constructor de formularios (ADR-0021): FRM-002 borrador y FRM-003 activo con
        // contenedores Row/Col y tabla funcional, para que el indice muestre KPIs con datos.
        await seeder.EnsureFormBuilderDemoAsync();
        // Documento de reglas demo (FASE 4 ola 3, ADR-0016): RUL-005 con PASAR_CAMPOS y
        // BLOQUEAR_CAMPO_XCONDICION (FRM-001) y ASIGNAR_CONSECUTIVO autonoma (COT-COM).
        await seeder.EnsureRulesEngineDemoAsync();
        // Modulos de sistema (FASE 5, ADR-0017): organigrama demo (Dependencias, 000850) y
        // catalogo global de modulos con todos habilitados para SKY SYSTEM (Modulos web, 000109).
        await seeder.EnsureOrgUnitsDemoAsync();
        // Asignacion por nodo (ADR-0035, ola F1): mini organigrama con clasificador
        // (Dependencia/Cargo/Funcionario) + policies WorkflowNodePolicy sobre COT-COM, para que
        // la ola F2 (bandeja) tenga datos reales que resolver. Idempotente, solo Development.
        await seeder.EnsureOrgAssignmentDemoAsync();
        // Runtime operativo de flujos demo (bandeja "mis pasos", ola F2, ADR-0036): una tarea del
        // ActivityType vinculado a COT-COM arranca una instancia Running con el paso Requerimiento
        // Pending (candidato: cargo Asesor Comercial -> operator@). Requiere ambient del tenant demo
        // (ITaskItemService consulta via el filtro global). Corre despues de la asignacion por nodo.
        if (workflowDemoTenantId is Guid runtimeTenantId)
        {
            using (AmbientTenantContext.Begin(runtimeTenantId))
            {
                var taskService = scope.ServiceProvider
                    .GetRequiredService<Ecorex.Application.Tenancy.ITaskItemService>();
                await seeder.EnsureWorkflowRuntimeDemoAsync(taskService);
                // Alineacion idempotente (ADR-0037): las condiciones del gateway demo deben coincidir
                // con el nombre de la arista (opcion de decision). Corre ANTES de resolver varados.
                await seeder.AlignDemoGatewayConditionsAsync();
                // Limpieza idempotente (ADR-0037): resuelve compuertas que quedaron varadas como
                // paso pendiente por el GAP historico del camino de formulario (heredan la decision
                // del paso previo o toman la default). Sin varados es no-op.
                var runtimeEngine = scope.ServiceProvider
                    .GetRequiredService<Ecorex.Application.Workflows.IWorkflowEngine>();
                await seeder.ResolveStuckGatewaysAsync(runtimeEngine);
            }
        }
        await seeder.EnsureModuleRegistryAsync();
        // Inventario demo (grupo Sistema - Inventarios, ADR-0027): bodegas, marcas, grupos,
        // subgrupos, tipos e items con stock por bodega e imagenes. Idempotente, solo Development.
        await seeder.EnsureInventoryDemoAsync();
        // Directorio General demo (modulo 000232): 3 empresas + 2 personas + contactos del prototipo
        // para el tenant demo. Idempotente, solo Development. Estampa TenantId explicito.
        if (workflowDemoTenantId is Guid directorioTenantId)
        {
            await seeder.EnsureDirectorioGeneralDemoAsync(directorioTenantId);
            // Gestor de Clientes demo (modulo 000740): Bolsa, oportunidades, agenda, filtros y
            // prospectos scrapeados del tenant demo. Idempotente. Corre DESPUES del Directorio
            // (reutiliza sus terceros). Solo Development. Estampa TenantId explicito.
            await seeder.EnsureGestorContactosDemoAsync(directorioTenantId);
        }
        // Conceptos de actividades demo (modulo 000270): CAT-01..CAT-04 con 1-3 subcategorias del
        // prototipo para el tenant demo. Idempotente, solo Development. El servicio lee el tenant
        // del ambient (fija el ambient del tenant demo, como el runtime de flujos).
        if (workflowDemoTenantId is Guid conceptosTenantId)
        {
            using (AmbientTenantContext.Begin(conceptosTenantId))
            {
                var conceptosSvc = scope.ServiceProvider
                    .GetRequiredService<Ecorex.Application.Actividades.IActividadCatalogoService>();
                await conceptosSvc.EnsureConceptosDemoAsync();
            }
        }
        // Conciliacion DIAN demo (ADR-0144): siembra el demo Fase 1 del conciliador para el tenant
        // demo -- 6 facturas del bot, referencias ERP (4 limpias + 1 inconsistencia + 1 sin cruce),
        // Newton (4 con representacion grafica), las 3 reglas del "cruce estandar" (motor configurable)
        // y un CCD del mes ya importado y cruzado. Asi un demo recien construido abre /conciliacion-dian
        // con el cruce de ejemplo funcionando (antes solo se sembraba al pulsar "Sembrar datos dummy").
        // El servicio lee el tenant del ambient; es idempotente (si el tenant ya tiene un CCD no toca nada).
        if (workflowDemoTenantId is Guid conciliacionTenantId)
        {
            using (AmbientTenantContext.Begin(conciliacionTenantId))
            {
                var conciliacionSvc = scope.ServiceProvider
                    .GetRequiredService<Ecorex.Application.Automatizaciones.ConciliacionDian.IConciliacionDianService>();
                await conciliacionSvc.SeedDummyAsync();
            }
        }
        // Menu configurable por perfil (Ola 1): vista "Completo" (1:1 del menu actual) + vista
        // "Simple" reducida + 2 usuarios (completo@ / simple@) asignados a cada vista. Idempotente.
        await seeder.EnsureMenuConfigDemoAsync();
        // Roles de permisos dinamicos (Ola B1, ADR-0032): rol de sistema "Administrador" (todos los
        // modulos) + rol demo "Asesor limitado" asignado a simple@sky-system.local. El catalogo sale
        // de los Item Ready de la vista IsDefault (por eso corre despues del seed de menu). Idempotente.
        await seeder.EnsureRolesDemoAsync();
        // Plantillas HSM de WhatsApp demo (ADR-0029): 3 plantillas del tenant demo vinculadas a una
        // linea de WhatsApp. Idempotente, solo Development. Submit es un stub (sin integracion Meta).
        await seeder.EnsureWhatsAppTemplatesDemoAsync();
        // Tableros de actividades unificados (ADR-0020): PRY-0042 con 10 tareas del prototipo
        // + 2 tableros simples para el indice. Idempotente, solo Development.
        await seeder.EnsureActivityBoardsDemoAsync();
        // Extraccion de datos (ADR-0025): 1 fuente Json demo apuntando al endpoint PROPIO
        // /api/demo/scrape-sample (sin dependencia de internet; el guard SSRF permite loopback
        // SOLO en Development). La base URL sale de la configuracion de arranque de Kestrel.
        var scrapeDemoBaseUrl = (builder.Configuration["urls"]
            ?? Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
            ?? "http://localhost:5253").Split(';', ',')[0].Trim().TrimEnd('/');
        await seeder.EnsureScrapingDemoAsync(scrapeDemoBaseUrl);
    }
    // Backfill idempotente (ADR-0045): asegura el item "Agentes Colmena" bajo el grupo
    // "Infraestructura IA" en toda vista de menu existente. Corre tras cualquiera de las dos
    // ramas (skip/demo) porque EnsureDefaultMenuAsync no reprocesa tenants ya sembrados.
    await seeder.EnsureAgentesColmenaMenuItemAsync();
    // Backfill idempotente (voz IA, ADR-0056): item "Configuracion de voz" bajo Infraestructura IA.
    await seeder.EnsureVozMenuItemAsync();
    // Backfill idempotente (plantillas de documento, ola 1): item "Plantillas de documento" bajo Sistema - General.
    await seeder.EnsurePlantillasDocumentoMenuItemAsync();
    // Backfill idempotente (v0.16.340): item "Plantillas de correo" debajo de "Plantillas WhatsApp".
    await seeder.EnsurePlantillasCorreoMenuItemAsync();
    await seeder.EnsureMaquetasMenuItemAsync();
    await seeder.EnsureCerebrosMenuItemAsync();
    await seeder.EnsureFormacionMenuItemAsync();
    // ADR-0225: seccion "Mantenimientos" (Equipos + Configuracion) en todas las vistas de menu.
    await seeder.EnsureMantenimientosMenuAsync();
    // ADR-0232: seccion "Pronosticos" (Historicos).
    await seeder.EnsurePronosticosMenuAsync();
    // ADR-0217: item "Estudio de contenido" (ruta marketing) debajo de "Cargador de contactos".
    await seeder.EnsureMarketingMenuItemAsync();
    // Plantilla "Orden de compra" (grupo Compras) una vez por tenant (ADR-0189). Idempotente.
    await seeder.EnsureOrdenCompraTemplateAsync();
    // Retira el item de menu "plantillas" (galeria ahora es modal en Flujos/Formularios, ADR-0097). Idempotente.
    await seeder.RemovePlantillasMenuItemAsync();
    // Plantillas de arranque del marketplace (ADR-0097): igual que en prod, corre tras ambas ramas
    // (skip/demo) porque el tenant interno ya quedo asegurado. Idempotente por catalogo.
    await scope.ServiceProvider.GetRequiredService<Ecorex.SuperAdmin.Seeders.MarketplaceStarterSeeder>()
        .EnsureStarterFormTemplatesAsync();
}

// Onboarding one-shot desde db3dev (ECOREX_RUN_ONBOARDING=true). Corre despues de migraciones/seed,
// en cualquier entorno, una sola vez por arranque. Idempotente. Loguea el reporte (sin claves).
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_RUN_ONBOARDING"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var onboarder = scope.ServiceProvider.GetRequiredService<Ecorex.SuperAdmin.Seeders.LegacyOnboardingSeeder>();
    var rep = await onboarder.RunAsync();
    foreach (var c in rep.Creados) { app.Logger.LogWarning("[onboarding][OK] {Msg}", c); }
    foreach (var o in rep.Omitidos) { app.Logger.LogWarning("[onboarding][skip] {Msg}", o); }
    foreach (var e in rep.Errores) { app.Logger.LogError("[onboarding][ERR] {Msg}", e); }
}

// Siembra de ejemplos del Directorio General (000232) en cada tenant de negocio
// (ECOREX_SEED_DIRECTORIO=true). Idempotente. Corre despues de migraciones; util para
// poblar prod (los tenants BITCODE / SKY SYSTEM / agrometalicas) con clientes de ejemplo.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_SEED_DIRECTORIO"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind != TenantKind.Internal)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureDirectorioGeneralDemoAsync(t.Id);
        app.Logger.LogWarning("[directorio-seed] terceros de ejemplo sembrados en tenant {Name}", t.Name);
    }
}

// Siembra de datos demo del Gestor de Clientes (000740) en cada tenant de negocio
// (ECOREX_SEED_GESTOR=true). Idempotente. Corre despues de migraciones; asegura primero los
// terceros del Directorio y luego la Bolsa/oportunidades/agenda/filtros/prospectos por tenant.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_SEED_GESTOR"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind != TenantKind.Internal)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureDirectorioGeneralDemoAsync(t.Id);
        await seeder.EnsureGestorContactosDemoAsync(t.Id);
        app.Logger.LogWarning("[gestor-seed] datos demo del Gestor de Clientes sembrados en tenant {Name}", t.Name);
    }
}

// Siembra del catalogo de Conceptos de actividades (000270) en cada tenant de negocio
// (ECOREX_SEED_CONCEPTOS=true). Idempotente. Corre despues de migraciones; util para poblar
// prod con las categorias/subcategorias de ejemplo. El servicio lee el tenant del ambient.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_SEED_CONCEPTOS"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var conceptosSvc = scope.ServiceProvider
        .GetRequiredService<Ecorex.Application.Actividades.IActividadCatalogoService>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind != TenantKind.Internal)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        using (AmbientTenantContext.Begin(t.Id))
        {
            await conceptosSvc.EnsureConceptosDemoAsync();
        }
        app.Logger.LogWarning("[conceptos-seed] catalogo de actividades sembrado en tenant {Name}", t.Name);
    }
}

// Siembra de los Conceptos de actividad del CRM + sus formularios (000125, Ola C) en cada tenant
// de negocio (ECOREX_SEED_CRM_CONCEPTOS=true). Idempotente por Code. Deja los 5 botones
// (Anotacion/PQR/Solicitud/Oportunidad/Cotizacion) listos en la pestana "Contacto Cliente".
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_SEED_CRM_CONCEPTOS"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind != TenantKind.Internal)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureCrmConceptosAsync(t.Id);
        app.Logger.LogWarning("[crm-conceptos-seed] conceptos + formularios del CRM sembrados en tenant {Name}", t.Name);
    }
}

// ADR-0264: activa el menu de Precios de Transferencia en UNA empresa (ECOREX_MENU_PT=<TenantId>). Idempotente.
if (Guid.TryParse(Environment.GetEnvironmentVariable("ECOREX_MENU_PT"), out var ptTenantId))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().EnsurePreciosTransferenciaMenuAsync(ptTenantId);
    app.Logger.LogWarning("[menu-pt] seccion Precios de Transferencia asegurada para el tenant {TenantId}", ptTenantId);
}

#if DEBUG
// ADR-0266: encargos ficticios de la maqueta solo en la Empresa de demostracion y solo en desarrollo
// (ECOREX_PT_EJEMPLOS=<TenantId>). No existe en Release. Idempotente.
if (app.Environment.IsDevelopment() && Guid.TryParse(Environment.GetEnvironmentVariable("ECOREX_PT_EJEMPLOS"), out var ptEjemplosTenant)
    && ptEjemplosTenant == Ecorex.Application.PreciosTransferencia.PtEjemplos.EmpresaDemostracion)
{
    using var ambient = AmbientTenantContext.Begin(ptEjemplosTenant, Guid.Empty);
    using var scope = app.Services.CreateScope();
    var r = await scope.ServiceProvider.GetRequiredService<Ecorex.Application.PreciosTransferencia.PtEjemplos>().CargarAsync();
    app.Logger.LogWarning("[pt-ejemplos] {Mensaje}", r.Mensaje);
}
#endif

// Reorg del menu de Inventarios: los 5 catalogos pasan a un solo item "Configuracion"
// (ECOREX_MENU_INVENTARIO=true). Idempotente. Existe porque la reconciliacion completa del menu
// no corre cuando el dev apunta a una BD real (Ecorex:SkipDemoSeed).
// A DIFERENCIA de los seeds de datos demo, aqui van TODOS los tenants incluido el interno
// (PLATAFORMA ECOREX): la seccion de inventarios debe verse igual en todas partes, y dejarla a
// medias significaba que el tenant de plataforma conservaba las 5 entradas viejas.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_INVENTARIO"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureInventarioConfigMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-inventario] catalogos unificados en 'Configuracion' para el tenant {Name}", t.Name);
    }
}

// Mueve "Administrar actividades" (el modulo de tableros) de "Mis Procesos" a
// "Sistema - Actividades" (ECOREX_MENU_ACTIVIDADES=true). Idempotente; de paso quita duplicados.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_ACTIVIDADES"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureActividadesEnSistemaAsync(t.Id);
        app.Logger.LogWarning("[menu-actividades] 'Administrar actividades' movido a Sistema para el tenant {Name}", t.Name);
    }
}

// Unifica los 3 catalogos de actividades (prioridades/estados/tipos de proyecto) en un solo item
// "Configuracion actividades" y siembra sus valores por defecto, en TODOS los tenants
// (ECOREX_MENU_ACTCONFIG=true). Idempotente.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_ACTCONFIG"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureActividadConfigMenuAsync(t.Id);
        await seeder.EnsureActivityCatalogDefaultsAsync(t.Id);
        app.Logger.LogWarning("[menu-actconfig] Configuracion actividades unificada + defaults para {Name}", t.Name);
    }
}

// Gestor Documental (portado del modulo 2.15 del hermano PROPIA): crea la seccion "Gestor
// Documental" con su item "Documentos" y siembra las categorias/etiquetas base en los tenants
// CLIENTE (Kind = Standard), que son los 5 que el usuario pidio: AGROMETALICAS, BITCODE,
// CHUZO DE IVAN, EPRING y SOLDARCO. Idempotente (ECOREX_MENU_GESDOC=true).
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_GESDOC"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    // Ola 0 (cierre): registra la definicion del modulo 000894 en el catalogo global (una vez, no
    // por tenant) para que el permiso gestor-documental sea asignable en la matriz de roles.
    await seeder.EnsureGestorDocumentalModuleAsync();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind == TenantKind.Standard)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureGestorDocumentalDefaultsAsync(t.Id);
        await seeder.EnsureGestorDocumentalMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-gesdoc] Gestor Documental habilitado para {Name}", t.Name);
    }
}

// Analizador de documentos (Sistema): registra el modulo 000895 en el catalogo global y crea la seccion
// "Analizador" con su item en TODOS los tenants ya sembrados. Idempotente (ECOREX_MENU_ANALIZADOR=true).
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_ANALIZADOR"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.EnsureAnalizadorDocumentosModuleAsync();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureAnalizadorDocumentosMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-analizador] 'Analizador de documentos' habilitado para {Name}", t.Name);
    }
}

// Conciliacion DIAN Compras (Automatizaciones): crea la seccion "Automatizaciones" + su item en TODOS los
// tenants ya sembrados (los nuevos ya lo traen via EnsureDefaultMenuAsync). Idempotente (ECOREX_MENU_CONCILIACIONDIAN=true).
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_CONCILIACIONDIAN"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureConciliacionDianMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-conciliaciondian] 'Conciliacion DIAN Compras' habilitado para {Name}", t.Name);
    }
}

// Modulo Requerimientos y Compras (Capa 10): grupo de menu "Compras" + sus 2 items, en TODOS los tenants
// ya sembrados (los nuevos ya lo traen via EnsureDefaultMenuAsync). Idempotente (ECOREX_MENU_REQUERIMIENTOS=true).
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_REQUERIMIENTOS"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureRequerimientosCompraMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-requerimientos] 'Compras' habilitado para {Name}", t.Name);
    }
}

// Reportes (ADR-0051): grupo de menu "Reportes" con sus 4 items + registro de modulos en el catalogo
// global, en los tenants CLIENTE (Kind = Standard). El Route de cada item es el ModuleKey de la matriz
// de roles, asi la gobernanza (Ver/Crear/Disenar/Administrar) sale sola. Idempotente (ECOREX_MENU_REPORTES=true).
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_REPORTES"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.EnsureReportesModulesAsync();
    // Standard (clientes) + Demo (SKY SYSTEM, tenant de validacion). Internal queda fuera.
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind == TenantKind.Standard || t.Kind == TenantKind.Demo)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureReportesMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-reportes] Reportes habilitado para {Name}", t.Name);
    }
}

// Agendas (ADR-0165): grupo de menu "Agendas" (Recursos agendables + Agendas base) + registro de modulos en el
// catalogo global, en los tenants CLIENTE (Standard) y el Demo. El Route de cada item es su ModuleKey en la matriz
// de roles. Idempotente; se activa con ECOREX_MENU_AGENDAS=true (todos) o ECOREX_MENU_AGENDAS_TENANT=<nombre
// exacto del tenant> (solo ese).
var agendasFlag = Environment.GetEnvironmentVariable("ECOREX_MENU_AGENDAS");
var agendasTenant = Environment.GetEnvironmentVariable("ECOREX_MENU_AGENDAS_TENANT");
if (string.Equals(agendasFlag, "true", StringComparison.OrdinalIgnoreCase) || !string.IsNullOrWhiteSpace(agendasTenant))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    await seeder.EnsureAgendasModulesAsync();
    var query = db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind == TenantKind.Standard || t.Kind == TenantKind.Demo);
    if (!string.IsNullOrWhiteSpace(agendasTenant))
    {
        query = query.Where(t => t.Name == agendasTenant);
    }
    var tenantIds = await query.Select(t => new { t.Id, t.Name }).ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.EnsureAgendasMenuAsync(t.Id);
        app.Logger.LogWarning("[menu-agendas] Agendas habilitado para {Name}", t.Name);
    }
}

// Deja el menu de los tenants CLIENTE (Kind = Standard) como el de SOLDARCO, que es el depurado:
// quita los 6 stubs muertos de "Sistema - Desarrollo", muda el CRM de sistema de "syscrm" a "crm"
// y reubica Contenedor de datos / Plantillas / Extraccion de datos (ECOREX_MENU_DEPURAR=true).
// Solo Standard: PLATAFORMA ECOREX es Internal y SKY SYSTEM es Demo, con menus propios.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_MENU_DEPURAR"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind == TenantKind.Standard)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        await seeder.DepurarMenuClienteAsync(t.Id);
        app.Logger.LogWarning("[menu-depurar] Menu alineado con SOLDARCO para el tenant {Name}", t.Name);
    }
}

// Convierte a Activities los tableros que quedaron como CrmLegacy por haber sido creados desde el
// antiguo /tableros (ECOREX_FIX_BOARD_KIND=true). ADR-0020: task_boards guarda dos familias y el
// modulo de actividades solo ve Kind=Activities, asi que esos tableros eran invisibles.
// Solo migra los que NO tienen tarjetas TaskCard: un tablero del CRM heredado con tarjetas SI es
// legitimamente CrmLegacy y convertirlo dejaria sus tarjetas sin renderizador.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_FIX_BOARD_KIND"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var huerfanos = await db.TaskBoards.IgnoreQueryFilters()
        .Where(b => b.Kind == TaskBoardKind.CrmLegacy && !db.TaskCards.IgnoreQueryFilters().Any(c => c.BoardId == b.Id))
        .ToListAsync();
    foreach (var b in huerfanos)
    {
        b.Kind = TaskBoardKind.Activities;
        app.Logger.LogWarning("[fix-board-kind] Tablero '{Name}' ({Id}) convertido a Activities", b.Name, b.Id);
    }
    if (huerfanos.Count > 0) { await db.SaveChangesAsync(); }
    app.Logger.LogWarning("[fix-board-kind] {Count} tablero(s) convertido(s).", huerfanos.Count);
}

// Siembra + backfill de las etapas CONFIGURABLES del pipeline de oportunidades (000740) en cada
// tenant de negocio (ECOREX_SEED_OPP_ESTADOS=true). Idempotente: EnsureDefaultsAsync solo siembra si
// el tenant no tiene ninguna etapa; BackfillAsync rellena EstadoId (por SortOrder == (int)Etapa) en
// las oportunidades que aun lo tienen null. El servicio lee el tenant del ambient.
if (string.Equals(Environment.GetEnvironmentVariable("ECOREX_SEED_OPP_ESTADOS"), "true", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EcorexDbContext>();
    var estadosSvc = scope.ServiceProvider
        .GetRequiredService<Ecorex.Application.Crm.IOportunidadEstadoService>();
    var tenantIds = await db.Tenants.IgnoreQueryFilters()
        .Where(t => t.Kind != TenantKind.Internal)
        .Select(t => new { t.Id, t.Name })
        .ToListAsync();
    foreach (var t in tenantIds)
    {
        using (AmbientTenantContext.Begin(t.Id))
        {
            await estadosSvc.EnsureDefaultsAsync();
            await estadosSvc.BackfillAsync();
        }
        app.Logger.LogWarning("[opp-estados-seed] etapas del pipeline sembradas + backfill en tenant {Name}", t.Name);
    }
}

app.UseHttpsRedirection();

// Adjuntos subidos en tiempo de ejecucion (wwwroot/uploads: tareas, inventario, chat, logos). Se admite
// CUALQUIER tipo de archivo (documentacion .html, prototipos .vsdx, etc.), pero se sirven de forma SEGURA:
//   - ServeUnknownFileTypes: permite entregar tipos sin content-type registrado (p.ej. .vsdx) como binario.
//   - X-Content-Type-Options: nosniff en TODO /uploads (impide que el navegador "adivine" un octet-stream como html).
//   - Content-Disposition: attachment para todo lo que NO sea inline-seguro (imagen raster, pdf, video, audio,
//     texto plano) -> un .html/.svg/.xml subido NUNCA se ejecuta inline en el origen de la app (XSS almacenado):
//     el navegador SOLO lo descarga. Las imagenes y el pdf siguen viendose en el visor (img/iframe).
var uploadsPhysical = System.IO.Path.Combine(app.Environment.WebRootPath ?? "wwwroot", "uploads");
System.IO.Directory.CreateDirectory(uploadsPhysical);
app.UseStaticFiles(new Microsoft.AspNetCore.Builder.StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsPhysical),
    RequestPath = "/uploads",
    ServeUnknownFileTypes = true,
    DefaultContentType = "application/octet-stream",
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        var ct = (ctx.Context.Response.ContentType ?? "").Split(';')[0].Trim().ToLowerInvariant();
        // Inline-seguro = no puede ejecutar script en navegacion top-level. El SVG SI puede -> se excluye.
        var inlineSafe = ct is "application/pdf" or "text/plain"
            || ((ct.StartsWith("image/") || ct.StartsWith("video/") || ct.StartsWith("audio/")) && ct != "image/svg+xml");
        if (!inlineSafe)
        {
            ctx.Context.Response.Headers["Content-Disposition"] = "attachment";
        }
    }
});
// Resto de wwwroot (css/js/assets estaticos de la app).
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
// Hub de maquetas (ADR-0178): /maqueta/{id}/... sirve la carpeta de cada maqueta detras del login. No-op si inactivo.
app.UseMaquetaHub();
// Enlace publico de libros de indicadores /a/{token} (ADR-0158 D7): tope por IP solo en /a
// (el limitador global no limita nada fuera de esa ruta).
app.UseRateLimiter();
// Enlace publico de una maqueta /mq/{token} con clave y vencimiento (ADR-0259).
app.UseMockupShareSite();
// Formulario publico /f/{token} embebible en cualquier dominio (iframe de leads); el resto conserva anti-framing.
Ecorex.SuperAdmin.Endpoints.PublicFormFraming.UsePublicFormFraming(app);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapHub<Ecorex.SuperAdmin.RealTime.ChatHub>("/hubs/chat");
app.MapHub<Ecorex.SuperAdmin.RealTime.TaskHub>("/hubs/tasks");
app.MapHub<Ecorex.SuperAdmin.RealTime.NotificationHub>("/hubs/notifications");
// Agente Conector On-Prem (doc 03): hub autenticado + endpoints token/push/status.
app.MapHub<Ecorex.SuperAdmin.RealTime.AgenteHub>(AgentChannel.HubPath);
app.MapAgentEndpoints();
// Motor de Reportes y BI (ADR-0051, Ola 1): catalogo + datasource tenant-safe como JSON.
Ecorex.SuperAdmin.Endpoints.ReportingEndpoints.MapReportingEndpoints(app);
Ecorex.SuperAdmin.Endpoints.RetellWebhookEndpoints.MapRetellWebhook(app);
// Eventos de entrega de correo de SendGrid (ADR-0188): estado real de las campanas + bajas por rebote/spam.
Ecorex.SuperAdmin.Endpoints.SendGridWebhookEndpoints.MapSendGridWebhook(app);
// Web Reporting API de Bold (Ola 2): controllers del visor/diseniador RDL.
app.MapControllers();

Ecorex.SuperAdmin.Endpoints.PreciosTransferenciaEndpoints.MapPreciosTransferencia(app);

// Descarga/visor UNIFICADO de archivos: /archivo/{id}. Sirve el binario (inline) por su llave StoredFile.
// Requiere sesion; ReadAsync esta tenant-scoped por el filtro global, asi que un tenant no ve archivos de otro.
app.MapGet("/archivo/{id:guid}", async (Guid id, HttpContext http, Ecorex.Application.Storage.IFileStorageService files, CancellationToken ct) =>
{
    var content = await files.ReadAsync(id, ct);
    if (content is null) { return Results.NotFound(); }
    // ?dl=<nombre>: fuerza la descarga con un nombre legible (p.ej. el No. de factura) en lugar del GUID/CUFE
    // que el navegador toma de la URL. Sin el parametro se sirve INLINE (visor/iframe/firmas) como siempre.
    // El nombre se sanea (se quitan separadores de ruta y caracteres invalidos) y ASP.NET lo codifica en el header.
    var dl = http.Request.Query["dl"].ToString();
    if (!string.IsNullOrWhiteSpace(dl))
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var cleaned = new string(dl.Select(ch => System.Array.IndexOf(invalid, ch) >= 0 ? '_' : ch).ToArray()).Trim();
        if (cleaned.Length == 0) { cleaned = content.FileName; }
        if (cleaned.Length > 120) { cleaned = cleaned[..120]; }
        return Results.File(content.Content, content.ContentType, fileDownloadName: cleaned);
    }
    return Results.File(content.Content, content.ContentType);
}).RequireAuthorization();

// Imagen PUBLICA de la galeria de plantillas (ADR-0177): /i/{id-del-archivo}{ext}. Va dentro de los correos, que
// se abren sin sesion (Gmail/Outlook descargan la imagen por su cuenta), por eso es anonima. Solo sirve archivos
// del modulo de la galeria (ReadPublicAsync lo acota); el resto del gestor de archivos sigue exigiendo sesion.
// El contenido de una llave nunca cambia -> cache larga e inmutable.
app.MapGet("/i/{name}", async (string name, HttpContext http, Ecorex.Application.Storage.IFileStorageService files, CancellationToken ct) =>
{
    var stem = System.IO.Path.GetFileNameWithoutExtension(name ?? string.Empty);
    if (stem.Length != 32 || !Guid.TryParseExact(stem, "N", out var fileId)) { return Results.NotFound(); }
    var content = await files.ReadPublicAsync(fileId, Ecorex.Application.Gestor.TemplateGalleryService.Module, ct);
    if (content is null) { return Results.NotFound(); }
    http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.File(content.Content, content.ContentType);
}).AllowAnonymous();

app.MapPost("/auth/login", async (
    HttpContext http,
    [FromForm] string email,
    [FromForm] string password,
    [FromForm] string? remember,
    IApplicationDbContext db,
    IPasswordHasher hasher) =>
{
    var normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
    var user = await db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == normalized);

    if (user is null
        || string.IsNullOrEmpty(user.PasswordHash)
        || !hasher.Verify(user.PasswordHash, password ?? string.Empty))
    {
        return Results.Redirect("/login?error=1");
    }
    // Si la clave es correcta pero la cuenta esta pendiente de activacion, redirige al flujo de activacion.
    if (user.Status == PlatformUserStatus.PendingActivation)
    {
        return Results.Redirect($"/activar?email={Uri.EscapeDataString(normalized)}&error={Uri.EscapeDataString("Activa tu cuenta antes de iniciar sesion. Te enviamos un codigo a tu correo.")}");
    }
    if (user.Status != PlatformUserStatus.Active)
    {
        return Results.Redirect("/login?error=1");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.DisplayName ?? user.Email),
        new(ClaimTypes.Email, user.Email)
    };

    string redirect;
    var isOperator = user.PlatformRole is PlatformRole platformRole;
    if (isOperator)
    {
        claims.Add(new Claim("platform_role", user.PlatformRole!.Value.ToString()));
    }

    // Membresia de agencia: la resolvemos para TODOS los usuarios (operador o no). Un operador
    // de plataforma que ademas sea miembro de un tenant (ej. el Super Admin como Owner del tenant
    // interno "Plataforma ECOREX") recibe los dos claims y puede usar tanto la consola de gobierno
    // como los modulos comerciales tenant-scoped (Pipeline, Conversaciones, etc.).
    var membership = await db.TenantUsers
        .IgnoreQueryFilters()
        .Where(tu => tu.PlatformUserId == user.Id && tu.Status == PlatformUserStatus.Active)
        .OrderBy(tu => tu.CreatedAt)
        .FirstOrDefaultAsync();

    if (!isOperator && membership is null)
    {
        // Identidad valida pero sin rol de plataforma ni membresia activa: sin acceso.
        return Results.Redirect("/login?error=1");
    }

    if (membership is not null)
    {
        claims.Add(new Claim("tenant_id", membership.TenantId.ToString()));
        claims.Add(new Claim("tenant_role", membership.TenantRole.ToString()));
    }

    // Operador de plataforma -> Dashboard; usuario de tenant -> Inicio del workspace (prototipo final).
    redirect = isOperator ? "/" : "/inicio";

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    // "Recordar sesion": checkbox marcado -> cookie PERSISTENTE (sobrevive al cierre del navegador,
    // 30 dias deslizantes). Sin marcar -> cookie de sesion (muere al cerrar), con la expiracion de 8h.
    var rememberMe = string.Equals(remember, "true", StringComparison.OrdinalIgnoreCase)
        || string.Equals(remember, "on", StringComparison.OrdinalIgnoreCase);
    var authProps = new Microsoft.AspNetCore.Authentication.AuthenticationProperties
    {
        IsPersistent = rememberMe,
        ExpiresUtc = rememberMe ? DateTimeOffset.UtcNow.AddDays(30) : null
    };
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), authProps);
    return Results.Redirect(redirect);
}).DisableAntiforgery();

// Atajo de DEPURACION solo para Development: si el entorno es Development Y la variable
// ECOREX_DEV_LOGIN trae un correo, GET /dev/login inicia sesion como ese usuario SIN clave. NUNCA
// se mapea en Produccion (prod corre en Production) ni sin la variable, asi que no es un acceso de
// prod: es un atajo local para revisar la UI sin teclear la clave. Reusa la misma resolucion de
// membresia que /auth/login.
if (app.Environment.IsDevelopment())
{
    // Atajo de DEV para el EVAL del constructor de formularios: puntua DETERMINISTICAMENTE un formulario ya
    // construido por el agente (FormBuildScorer: field_codes duplicados, encabezado de matriz repetido, markdown
    // literal, huerfanos, contenedores vacios, textos a width 12 que descuadran, y cobertura contra un fixture).
    // GET /dev/score-form?id=GUID[&expect=frag1|frag2|...]. Permite comparar corridas/modelos/arneses con un numero
    // en vez de a ojo sobre n=1. Resuelve el tenant del formulario (los filtros globales exigen tenant ambiente).
    app.MapGet("/dev/score-form", async (IServiceProvider sp, Guid id, string? expect) =>
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var tenantId = await db.FormDefinitions.IgnoreQueryFilters()
            .Where(f => f.Id == id).Select(f => (Guid?)f.TenantId).FirstOrDefaultAsync();
        if (tenantId is null) { return Results.NotFound("form"); }
        using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(tenantId.Value))
        {
            var forms = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Forms.IFormDefinitionService>();
            var d = await forms.GetAsync(id);
            if (d is null) { return Results.NotFound("form"); }
            var exp = string.IsNullOrWhiteSpace(expect) ? null
                : new Ecorex.Application.Forms.Builder.FormBuildExpectation(
                    expect.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            return Results.Ok(Ecorex.Application.Forms.Builder.FormBuildScorer.Score(d, exp));
        }
    }).AllowAnonymous();

    var devLoginEmail = Environment.GetEnvironmentVariable("ECOREX_DEV_LOGIN");
    if (!string.IsNullOrWhiteSpace(devLoginEmail))
    {
        app.MapGet("/dev/login", async (HttpContext http, IApplicationDbContext db) =>
        {
            var normalized = devLoginEmail.Trim().ToLowerInvariant();
            var user = await db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == normalized);
            if (user is null || user.Status != PlatformUserStatus.Active)
            {
                return Results.Redirect("/login?error=1");
            }
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.DisplayName ?? user.Email),
                new(ClaimTypes.Email, user.Email)
            };
            var isOperator = user.PlatformRole is PlatformRole;
            if (isOperator) { claims.Add(new Claim("platform_role", user.PlatformRole!.Value.ToString())); }
            var membership = await db.TenantUsers
                .IgnoreQueryFilters()
                .Where(tu => tu.PlatformUserId == user.Id && tu.Status == PlatformUserStatus.Active)
                .OrderBy(tu => tu.CreatedAt)
                .FirstOrDefaultAsync();
            if (membership is not null)
            {
                claims.Add(new Claim("tenant_id", membership.TenantId.ToString()));
                claims.Add(new Claim("tenant_role", membership.TenantRole.ToString()));
            }
            var devIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(devIdentity),
                new Microsoft.AspNetCore.Authentication.AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30) });
            return Results.Redirect(isOperator ? "/" : "/inicio");
        }).AllowAnonymous();

        // Atajo de DESARROLLO para PROBAR el motor de agentes en nodos SIN encender todos los workers
        // (que contra una copia de prod podrian mandar mensajes reales): corre UNA pasada del dispatcher
        // sobre los pasos de agente pendientes del tenant del dev-login. Solo Development.
        app.MapGet("/dev/run-agent-steps", async (IServiceProvider sp) =>
        {
            var normalized = devLoginEmail.Trim().ToLowerInvariant();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Common.IApplicationDbContext>();
            var user = await db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == normalized);
            if (user is null) { return Results.NotFound("dev user"); }
            var membership = await db.TenantUsers.IgnoreQueryFilters()
                .Where(tu => tu.PlatformUserId == user.Id && tu.Status == PlatformUserStatus.Active)
                .OrderBy(tu => tu.CreatedAt).FirstOrDefaultAsync();
            if (membership is null) { return Results.BadRequest("dev user sin tenant"); }
            int attended;
            using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(membership.TenantId))
            {
                var dispatcher = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Workflows.IWorkflowAgentStepDispatcher>();
                attended = await dispatcher.RunPendingForTenantAsync();
            }
            return Results.Ok(new { attended });
        }).AllowAnonymous();

        // Atajo de DESARROLLO para RE-DISPARAR la notificacion de llegada de un paso (ADR-0100) y ver en el log
        // por que "no llega" (el envio ya no es mudo). Solo Development. OJO: envia de verdad (WhatsApp/correo).
        app.MapGet("/dev/renotify", async (IServiceProvider sp, Guid node, Guid step, Guid task) =>
        {
            var normalized = devLoginEmail.Trim().ToLowerInvariant();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Common.IApplicationDbContext>();
            var user = await db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == normalized);
            if (user is null) { return Results.NotFound("dev user"); }
            var membership = await db.TenantUsers.IgnoreQueryFilters()
                .Where(tu => tu.PlatformUserId == user.Id && tu.Status == PlatformUserStatus.Active)
                .OrderBy(tu => tu.CreatedAt).FirstOrDefaultAsync();
            if (membership is null) { return Results.BadRequest("dev user sin tenant"); }
            using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(membership.TenantId))
            {
                var notify = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Workflows.INodeNotifyService>();
                await notify.NotifyStepArrivalAsync(node, step, task, Guid.Empty);
            }
            return Results.Ok(new { ok = true, node, step, task });
        }).AllowAnonymous();

        // Atajo de DESARROLLO para SIMULAR un mensaje ENTRANTE del cliente en una linea (el webhook real de
        // Evolution apunta a prod, asi que una instancia local nunca recibe la respuesta). Inyecta por el MISMO
        // pipeline real (IChatIngestService.IngestTrustedAsync): persiste el inbound, reanuda el paso del agente
        // que esperaba por esa conversacion y escribe la respuesta en la bitacora. Solo Development.
        // Uso: /dev/inbound?line={lineId}&phone={digitos}&body={texto}
        app.MapGet("/dev/inbound", async (IServiceProvider sp, Guid line, string phone, string body) =>
        {
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Common.IApplicationDbContext>();
            var l = await db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == line);
            if (l is null) { return Results.NotFound("line"); }
            using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(l.TenantId))
            {
                var ingest = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Tenancy.IChatIngestService>();
                var payload = new Ecorex.Application.Tenancy.IngestMessageRequest(
                    ContactPhone: phone,
                    ContactName: null,
                    ExternalMessageId: "dev-" + Guid.NewGuid().ToString("N"),
                    Body: body,
                    MessageType: "text",
                    SentAt: DateTimeOffset.UtcNow,
                    WhatsAppLineId: line);
                var res = await ingest.IngestTrustedAsync(l.TenantId, payload);
                return Results.Ok(new { ok = true, result = res.ToString(), line, phone, body });
            }
        }).AllowAnonymous();

        // Atajo de DESARROLLO para PRUEBA DE CARGA del import de items: crea N items via el mismo camino real
        // (IItemService.ImportAsync -> CreateAsync por fila: SKU consecutivo + stock + validacion) y mide el
        // tiempo. Los items quedan con nombre 'CARGA {hora}-{i}' para poder limpiarlos. Solo Development.
        app.MapGet("/dev/loadtest-items", async (IServiceProvider sp, int? n) =>
        {
            var count = Math.Clamp(n ?? 500, 1, 5000);
            var normalized = devLoginEmail.Trim().ToLowerInvariant();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Common.IApplicationDbContext>();
            var user = await db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == normalized);
            if (user is null) { return Results.NotFound("dev user"); }
            var membership = await db.TenantUsers.IgnoreQueryFilters()
                .Where(tu => tu.PlatformUserId == user.Id && tu.Status == PlatformUserStatus.Active)
                .OrderBy(tu => tu.CreatedAt).FirstOrDefaultAsync();
            if (membership is null) { return Results.BadRequest("dev user sin tenant"); }
            object payload;
            using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(membership.TenantId))
            {
                var itemSvc = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Inventory.IItemService>();
                var wh = await db.Warehouses.Select(w => (Guid?)w.Id).FirstOrDefaultAsync();
                var stamp = DateTime.Now.ToString("HHmmss");
                var rows = new List<Ecorex.Application.Inventory.ItemImportXlsx.ItemImportRow>(count);
                for (var i = 1; i <= count; i++)
                {
                    IReadOnlyDictionary<Guid, int> stock = wh is Guid w
                        ? new Dictionary<Guid, int> { [w] = (i % 20) + 1 }
                        : new Dictionary<Guid, int>();
                    rows.Add(new Ecorex.Application.Inventory.ItemImportXlsx.ItemImportRow(
                        i + 1, $"CARGA {stamp}-{i}", null, "carga de prueba", null, 1000m + i,
                        null, null, null, null, stock, null));
                }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var (done, failed) = await itemSvc.ImportAsync(rows);
                sw.Stop();
                payload = new
                {
                    count,
                    done,
                    failed,
                    ms = sw.ElapsedMilliseconds,
                    perItemMs = Math.Round(sw.ElapsedMilliseconds / (double)Math.Max(1, done), 2),
                    stamp
                };
            }
            return Results.Ok(payload);
        }).AllowAnonymous();

        app.Logger.LogWarning("DEV AUTO-LOGIN habilitado para {Email} en /dev/login (SOLO Development).", devLoginEmail);
    }
}

// Auto-registro (autogestion): un visitante crea su propia agencia + usuario Owner. La cuenta
// queda en PendingActivation; se envia un codigo de 6 digitos por correo y el visitante debe
// ingresarlo en /activar antes de poder iniciar sesion. La agencia nace activa sin plan.
app.MapPost("/auth/register", async (
    HttpContext http,
    [FromForm] string agencyName,
    [FromForm] string displayName,
    [FromForm] string email,
    [FromForm] string password,
    Ecorex.Application.Auth.ISelfSignupService signup) =>
{
    var result = await signup.SignUpAsync(
        new Ecorex.Application.Auth.SelfSignupRequest(agencyName, displayName, email, password));

    if (!result.Success)
    {
        var msg = Uri.EscapeDataString(result.Error ?? "No se pudo crear la cuenta.");
        return Results.Redirect($"/login?mode=signup&regerror={msg}");
    }

    // No iniciamos sesion: el usuario debe activar la cuenta con el codigo enviado por correo.
    // Si la cuenta se creo pero el envio del correo fallo (SMTP mal configurado, etc.), llevamos
    // al visitante a /activar con un aviso en lugar de a /login con un error opaco. Alli puede
    // usar "Reenviar codigo" cuando el correo este disponible.
    var qs = $"email={Uri.EscapeDataString(result.Email)}";
    if (!string.IsNullOrWhiteSpace(result.EmailDeliveryWarning))
    {
        qs += $"&error={Uri.EscapeDataString(result.EmailDeliveryWarning)}";
    }
    else
    {
        qs += "&sent=1";
    }
    return Results.Redirect($"/activar?{qs}");
}).DisableAntiforgery();

// Activa la cuenta del visitante usando el codigo recibido por correo. Si es valido, inicia
// la sesion automaticamente y redirige a "Mi cuenta".
app.MapPost("/auth/activate", async (
    HttpContext http,
    [FromForm] string email,
    [FromForm] string code,
    Ecorex.Application.Auth.IAccountActivationService activation) =>
{
    var result = await activation.ActivateAsync(email, code);
    if (!result.Ok || result.PlatformUserId is null)
    {
        var msg = Uri.EscapeDataString(result.Error ?? "Codigo invalido o expirado.");
        return Results.Redirect($"/activar?email={Uri.EscapeDataString(email ?? string.Empty)}&error={msg}");
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, result.PlatformUserId.Value.ToString()),
        new(ClaimTypes.Name, result.Email ?? string.Empty),
        new(ClaimTypes.Email, result.Email ?? string.Empty)
    };
    if (result.TenantId is { } tid)
    {
        claims.Add(new Claim("tenant_id", tid.ToString()));
        claims.Add(new Claim("tenant_role", TenantRole.Owner.ToString()));
    }

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Redirect("/mi-cuenta");
}).DisableAntiforgery();

// Reenvio del codigo de activacion: invalida los codigos previos y emite uno nuevo. La respuesta
// siempre es uniforme para no revelar si el correo existe o ya esta activado.
app.MapPost("/auth/resend-activation", async (
    [FromForm] string email,
    Ecorex.Application.Auth.IAccountActivationService activation,
    Ecorex.Application.Common.IEmailSender emailSender,
    Ecorex.Application.Admin.IPlatformBrandingService branding) =>
{
    var result = await activation.ResendAsync(email);
    if (result.Ok && !string.IsNullOrEmpty(result.Code))
    {
        var brand = await branding.GetAsync();
        var html = $@"<div style=""font-family:Arial,Helvetica,sans-serif;max-width:480px;margin:0 auto;color:#1f2937;"">
  <h2 style=""color:#4f46e5;"">{brand.PlatformName}</h2>
  <p>Aqui esta tu nuevo codigo de activacion:</p>
  <p style=""text-align:center;margin:28px 0;"">
    <span style=""display:inline-block;background:#eef2ff;color:#1e1b4b;font-size:26px;letter-spacing:6px;font-weight:bold;padding:14px 24px;border-radius:10px;border:1px solid #c7d2fe;"">{result.Code}</span>
  </p>
  <p>Este codigo vence en 24 horas y solo puede usarse una vez.</p>
</div>";
        await emailSender.SendAsync(email, $"Tu codigo de activacion - {brand.PlatformName}", html);
    }
    return Results.Redirect($"/activar?email={Uri.EscapeDataString(email ?? string.Empty)}&sent=1");
}).DisableAntiforgery();

// Recuperar contrasena (autogestion): envia un enlace de reseteo por correo. Nunca revela si el
// correo existe. El enlace usa el host de la peticion (sirve en dev y en prod tras forwarded headers).
app.MapPost("/auth/forgot", async (
    HttpContext http,
    [FromForm] string email,
    Ecorex.Application.Auth.IPasswordResetService reset) =>
{
    var baseUrl = $"{http.Request.Scheme}://{http.Request.Host}";
    var result = await reset.RequestAsync(email, baseUrl);
    if (!result.Success)
    {
        return Results.Redirect($"/recuperar?error={Uri.EscapeDataString(result.Error ?? "No se pudo procesar la solicitud.")}");
    }
    return Results.Redirect("/recuperar?sent=1");
}).DisableAntiforgery();

// Aplica la nueva contrasena usando el token del enlace del correo.
app.MapPost("/auth/reset", async (
    [FromForm] string token,
    [FromForm] string password,
    Ecorex.Application.Auth.IPasswordResetService reset) =>
{
    var result = await reset.ResetAsync(token, password);
    if (!result.Success)
    {
        return Results.Redirect($"/restablecer?token={Uri.EscapeDataString(token)}&error={Uri.EscapeDataString(result.Error ?? "No se pudo restablecer la contrasena.")}");
    }
    return Results.Redirect("/login?reset=1");
}).DisableAntiforgery();

// Inicia el flujo OIDC con Google: arma la URL de challenge y guarda un state (proteccion CSRF).
// Con mode=signup se recuerda el nombre de la agencia para crear el tenant al volver del callback.
app.MapGet("/connect/google", async (
    HttpContext http,
    [FromQuery] string? mode,
    [FromQuery] string? agency,
    Ecorex.Application.Auth.IGoogleSignInService google) =>
{
    var redirectUri = $"{http.Request.Scheme}://{http.Request.Host}/signin-google";
    var state = Guid.NewGuid().ToString("N");
    var url = await google.BuildAuthorizeUrlAsync(redirectUri, state);
    if (url is null) { return Results.Redirect("/login?gerror=" + Uri.EscapeDataString("El ingreso con Google no esta habilitado.")); }

    var cookieOpts = new CookieOptions
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Secure = http.Request.IsHttps,
        MaxAge = TimeSpan.FromMinutes(10),
        Path = "/"
    };
    http.Response.Cookies.Append("g_oauth_state", state, cookieOpts);

    var isSignup = string.Equals(mode, "signup", StringComparison.OrdinalIgnoreCase);
    if (isSignup && !string.IsNullOrWhiteSpace(agency))
    {
        http.Response.Cookies.Append("g_signup_agency", Uri.EscapeDataString(agency.Trim()), cookieOpts);
    }
    else
    {
        http.Response.Cookies.Delete("g_signup_agency");
    }
    return Results.Redirect(url);
}).AllowAnonymous();

// Callback de Google: valida el state, intercambia el code y, si el usuario existe y esta activo,
// inicia sesion por cookie. No hay auto-registro: usuarios desconocidos reciben un mensaje claro.
app.MapGet("/signin-google", async (
    HttpContext http,
    [FromQuery] string? code,
    [FromQuery] string? state,
    [FromQuery] string? error,
    Ecorex.Application.Auth.IGoogleSignInService google,
    EcorexDbContext db) =>
{
    if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code))
    {
        return Results.Redirect("/login?gerror=" + Uri.EscapeDataString("No se completo el ingreso con Google."));
    }

    var expectedState = http.Request.Cookies["g_oauth_state"];
    http.Response.Cookies.Delete("g_oauth_state");

    var signupAgencyRaw = http.Request.Cookies["g_signup_agency"];
    http.Response.Cookies.Delete("g_signup_agency");
    var signupAgency = string.IsNullOrWhiteSpace(signupAgencyRaw) ? null : Uri.UnescapeDataString(signupAgencyRaw);

    if (string.IsNullOrEmpty(state) || !string.Equals(state, expectedState, StringComparison.Ordinal))
    {
        return Results.Redirect("/login?gerror=" + Uri.EscapeDataString("Sesion de ingreso invalida. Intenta de nuevo."));
    }

    var redirectUri = $"{http.Request.Scheme}://{http.Request.Host}/signin-google";
    var result = await google.ResolveAsync(code, redirectUri, signupAgency);
    if (!result.Success)
    {
        // Si venia del formulario de registro, mostramos el error dentro del panel "Crear cuenta".
        if (signupAgency is not null)
        {
            return Results.Redirect("/login?mode=signup&regerror=" + Uri.EscapeDataString(result.Error ?? "No se pudo crear la cuenta con Google."));
        }
        return Results.Redirect("/login?gerror=" + Uri.EscapeDataString(result.Error ?? "No se pudo iniciar sesion con Google."));
    }

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, result.UserId.ToString()),
        new(ClaimTypes.Name, result.DisplayName ?? result.Email ?? string.Empty),
        new(ClaimTypes.Email, result.Email ?? string.Empty)
    };

    string redirect;
    var isOperator = result.PlatformRole is not null;
    if (isOperator)
    {
        claims.Add(new Claim("platform_role", result.PlatformRole!));
    }

    // Si el resultado de Google ya trae tenant_id (login de tenant), lo usamos; si no, miramos si
    // el usuario es miembro de algun tenant (caso Super Admin con tenant interno "Plataforma ECOREX").
    if (result.TenantId is { } resultTenantId)
    {
        claims.Add(new Claim("tenant_id", resultTenantId.ToString()));
        claims.Add(new Claim("tenant_role", result.TenantRole ?? TenantRole.Owner.ToString()));
    }
    else if (isOperator)
    {
        var membership = await db.TenantUsers
            .IgnoreQueryFilters()
            .Where(tu => tu.PlatformUserId == result.UserId && tu.Status == PlatformUserStatus.Active)
            .OrderBy(tu => tu.CreatedAt)
            .FirstOrDefaultAsync();
        if (membership is not null)
        {
            claims.Add(new Claim("tenant_id", membership.TenantId.ToString()));
            claims.Add(new Claim("tenant_role", membership.TenantRole.ToString()));
        }
    }

    // Operador de plataforma -> Dashboard; usuario de tenant -> Inicio del workspace (prototipo final).
    redirect = isOperator ? "/" : "/inicio";

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    return Results.Redirect(redirect);
}).AllowAnonymous();

app.MapPost("/auth/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
}).DisableAntiforgery();

// POST /admin/cleanup-zombie-flows[?apply=true]: limpieza PUNTUAL del backlog de flujos "zombi"
// (ADR-0150) -- instancias Running de tareas ya cerradas/archivadas que quedaron de antes del fix y que
// ningun hook de cierre vuelve a tocar. DRY-RUN por defecto (apply ausente o distinto de "true"): solo
// cuenta por tenant, sin tocar nada. Con ?apply=true cancela de verdad (reusa WorkflowInstanceLifecycle,
// misma semantica que el cierre en vivo, idempotente). Gated a PlatformOperator. Recorre todos los
// tenants acotando cada uno con AmbientTenantContext para que el query filter aisle.
app.MapPost("/admin/cleanup-zombie-flows", async (
    HttpContext http, IServiceScopeFactory scopeFactory, TimeProvider timeProvider, CancellationToken ct) =>
{
    var apply = string.Equals(http.Request.Query["apply"], "true", StringComparison.OrdinalIgnoreCase);
    var nowUtc = timeProvider.GetUtcNow();

    IReadOnlyList<Guid> tenants;
    await using (var scope = scopeFactory.CreateAsyncScope())
    {
        var svc = scope.ServiceProvider
            .GetRequiredService<Ecorex.Application.Workflows.IZombieFlowCleanupService>();
        tenants = await svc.ListTenantIdsAsync(ct);
    }

    var porTenant = new List<object>();
    var totalInstancias = 0;
    var totalPasosHuerfanos = 0;
    foreach (var tenantId in tenants)
    {
        if (ct.IsCancellationRequested) { break; }
        await using var scope = scopeFactory.CreateAsyncScope();
        using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(tenantId))
        {
            var svc = scope.ServiceProvider
                .GetRequiredService<Ecorex.Application.Workflows.IZombieFlowCleanupService>();
            var r = await svc.CleanupForTenantAsync(nowUtc, apply, ct);
            if (r.Total > 0)
            {
                porTenant.Add(new { tenantId, instancias = r.Instancias, pasosHuerfanos = r.PasosHuerfanos });
                totalInstancias += r.Instancias;
                totalPasosHuerfanos += r.PasosHuerfanos;
            }
        }
    }

    app.Logger.LogWarning(
        "Limpieza de flujos zombi (ADR-0150): apply={Apply}, {Instancias} instancia(s) + {Huerfanos} paso(s) huerfano(s) en {Tenants} tenant(s).",
        apply, totalInstancias, totalPasosHuerfanos, porTenant.Count);
    return Results.Json(new { apply, totalInstancias, totalPasosHuerfanos, tenants = porTenant });
}).RequireAuthorization("PlatformOperator").DisableAntiforgery();

// Endpoint DEMO del modulo de extraccion de datos (000730, ADR-0025): JSON estatico de
// items para que la fuente demo y los tests E2E corran sin depender de internet. Es
// AllowAnonymous a proposito: el ejecutor hace un GET sin cookies (datos ficticios, sin
// informacion de tenant). El guard SSRF solo lo alcanza via loopback en Development.
app.MapGet("/api/demo/scrape-sample", () => Results.Json(new
{
    items = new object[]
    {
        new { sku = "PIN-1001", nombre = "Pintura interior blanca 1 gl", precio = 89900, stock = 42 },
        new { sku = "PIN-1002", nombre = "Pintura interior marfil 1 gl", precio = 92500, stock = 31 },
        new { sku = "PIN-1003", nombre = "Pintura exterior gris 1 gl", precio = 104900, stock = 18 },
        new { sku = "PIN-1004", nombre = "Esmalte sintetico negro 1/4 gl", precio = 38900, stock = 77 },
        new { sku = "PIN-1005", nombre = "Vinilo tipo 1 blanco 5 gl", precio = 319000, stock = 12 },
        new { sku = "PIN-1006", nombre = "Anticorrosivo rojo 1/4 gl", precio = 27400, stock = 54 },
        new { sku = "PIN-1007", nombre = "Barniz mate 1/2 gl", precio = 61200, stock = 23 },
        new { sku = "PIN-1008", nombre = "Rodillo felpa 9 pulgadas", precio = 15900, stock = 96 }
    }
})).AllowAnonymous();

// API publica de ingestion de leads por agencia. Auth por API key (header X-Api-Key) que resuelve
// el tenant. Permite crear un lead y llenar cualquier campo del embudo desde sistemas externos.
app.MapPost("/api/public/leads", async (
    HttpRequest request,
    Ecorex.Application.Tenancy.ITenantApiService api,
    Ecorex.Application.Tenancy.ApiCreateLeadRequest body,
    CancellationToken ct) =>
{
    var apiKey = request.Headers["X-Api-Key"].ToString();
    if (string.IsNullOrWhiteSpace(apiKey))
    {
        return Results.Json(new { error = "Falta el header X-Api-Key." }, statusCode: 401);
    }
    var tenantId = await api.ResolveTenantAsync(apiKey, ct);
    if (tenantId is null)
    {
        return Results.Json(new { error = "API key invalida o deshabilitada." }, statusCode: 401);
    }
    var result = await api.CreateLeadAsync(tenantId.Value, body, ct);
    return result.Ok
        ? Results.Json(new { ok = true, leadId = result.LeadId }, statusCode: 201)
        : Results.Json(new { ok = false, error = result.Error }, statusCode: 400);
}).AllowAnonymous().DisableAntiforgery();

// Pagina publica de la cotizacion de un lead (HTML del diseno con los datos del lead). La usa el
// boton "Ver cotizacion" y tambien el render de PDF (Chromium navega aqui). Clave: el id del lead.
app.MapGet("/cotizacion/{leadId:guid}", async (
    Guid leadId,
    [FromQuery] Guid? templateId,
    Ecorex.Application.Tenancy.IQuoteRenderService render,
    CancellationToken ct) =>
{
    var html = await render.RenderHtmlAsync(leadId, templateId, ct);
    return html is null ? Results.NotFound() : Results.Content(html, "text/html; charset=utf-8");
}).AllowAnonymous();

// Puerto loopback REAL donde escucha Kestrel (8080 en el contenedor de prod, 5234 en dev local): el
// Chromium headless navega a ESE puerto interno, no al dominio publico (el contenedor no alcanza su URL
// publica por hairpin). Antes se leia solo de ASPNETCORE_HTTP_PORTS (8080), asi el PDF fallaba en dev
// local (escucha en 5234) con ERR_CONNECTION_REFUSED. Ahora se lee de las direcciones que ligo el
// servidor; fallback al env var / 8080.
static string LoopbackPort(Microsoft.AspNetCore.Hosting.Server.IServer srv)
{
    var addrs = srv.Features.Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()?.Addresses;
    if (addrs is not null)
    {
        foreach (var a in addrs)
        {
            var norm = a.Replace("*", "localhost").Replace("+", "localhost").Replace("[::]", "localhost").Replace("0.0.0.0", "localhost");
            if (Uri.TryCreate(norm, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttp) { return u.Port.ToString(); }
        }
    }
    return (Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS") ?? "8080").Split(';', ',')[0].Trim();
}

// Nombre de archivo seguro a partir del titulo del libro (sin caracteres invalidos ni rutas). Fallback "libro".
static string NombreArchivo(string? nombre)
{
    var limpio = new string((nombre ?? string.Empty).Where(c => !char.IsControl(c) && Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), c) < 0).ToArray()).Trim();
    return string.IsNullOrWhiteSpace(limpio) ? "libro" : (limpio.Length > 80 ? limpio[..80].Trim() : limpio);
}

// FEATURE D: arma el query string de la URL loopback del HTML (templateId + rowFilter) para que el PDF/IMG
// rendericen la misma vista filtrada. rowFilter se escapa (lleva '='); vacio = no se agrega.
static string BuildPrintQuery(Guid? templateId, string? rowFilter)
{
    var parts = new List<string>();
    if (templateId is Guid t) { parts.Add($"templateId={t}"); }
    if (!string.IsNullOrWhiteSpace(rowFilter)) { parts.Add($"rowFilter={Uri.EscapeDataString(rowFilter)}"); }
    return parts.Count == 0 ? string.Empty : "?" + string.Join("&", parts);
}

// PDF de la cotizacion (render headless de la pagina anterior). Para descargar/ver como PDF.
app.MapGet("/cotizacion/{leadId:guid}/pdf", async (
    Guid leadId,
    [FromQuery] Guid? templateId,
    Microsoft.AspNetCore.Hosting.Server.IServer server,
    Ecorex.Application.Common.IQuotePdfRenderer pdf,
    CancellationToken ct) =>
{
    // Chromium corre en el MISMO contenedor que la app: navega al loopback interno (el puerto REAL de
    // Kestrel, 8080 en prod / 5234 en dev), no al dominio publico. El contenedor no puede alcanzar su
    // propia URL publica desde adentro (hairpin) y GoToAsync expira. La pagina /cotizacion es AllowAnonymous.
    var url = $"http://localhost:{LoopbackPort(server)}/cotizacion/{leadId}" + (templateId is Guid t ? $"?templateId={t}" : "");
    var bytes = await pdf.RenderUrlToPdfAsync(url, ct);
    return bytes.Length == 0 ? Results.NotFound() : Results.File(bytes, "application/pdf", $"cotizacion-{leadId}.pdf");
}).AllowAnonymous();

// PDF de un LIBRO de indicadores (ADR-0158, boton "Descargar PDF"). Autorizado por la COOKIE del usuario:
// se comprueba que puede ver el libro (misma visibilidad que en pantalla), se emite un ticket de un solo
// uso y el Chromium interno navega a /a/pdf/{ticket} (AllowAnonymous, estatica) que lo consume y lo pinta.
app.MapGet("/analisis/libros/{libroId:guid}/pdf", async (
    Guid libroId,
    HttpContext http,
    Microsoft.AspNetCore.Hosting.Server.IServer server,
    Ecorex.Application.Analisis.IAnalisisService svc,
    Ecorex.SuperAdmin.Auth.ICurrentPermissions perms,
    Ecorex.SuperAdmin.Services.IAnalisisPdfTickets tickets,
    Ecorex.Application.Common.IQuotePdfRenderer pdf,
    CancellationToken ct) =>
{
    if (!Guid.TryParse(http.User.FindFirst("tenant_id")?.Value, out var tenantId) || tenantId == Guid.Empty)
    {
        return Results.Forbid();
    }

    Guid? userId = Guid.TryParse(http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var u) ? u : null;
    var actor = new Ecorex.Application.Analisis.AnalisisActor(userId, await perms.IsUnrestrictedAsync(ct));
    var libro = await svc.ObtenerLibroAsync(libroId, actor, ct); // null si no lo puede ver: 404 (no filtra existencia)
    if (libro is null)
    {
        return Results.NotFound();
    }

    var token = tickets.Emitir(tenantId, libroId);
    var url = $"http://localhost:{LoopbackPort(server)}/a/pdf/{token}";
    var bytes = await pdf.RenderUrlToPdfAsync(url, ct);
    return bytes.Length == 0 ? Results.NotFound() : Results.File(bytes, "application/pdf", $"{NombreArchivo(libro.Nombre)}.pdf");
}).RequireAuthorization("Perm:analisis:View");

// Exporta un LIBRO de indicadores como JSON portable (ADR-0158): definicion (hojas + widgets), sin ids,
// tenant ni datos; para llevarlo a otro sistema/tenant e importarlo alla. Autorizado por la cookie.
app.MapGet("/analisis/libros/{libroId:guid}/export", async (
    Guid libroId,
    HttpContext http,
    Ecorex.Application.Analisis.IAnalisisPortabilidad port,
    Ecorex.SuperAdmin.Auth.ICurrentPermissions perms,
    CancellationToken ct) =>
{
    Guid? userId = Guid.TryParse(http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var u) ? u : null;
    var actor = new Ecorex.Application.Analisis.AnalisisActor(userId, await perms.IsUnrestrictedAsync(ct));
    var paquete = await port.ExportarAsync(libroId, actor, ct);
    if (paquete is null)
    {
        return Results.NotFound();
    }

    var bytes = System.Text.Encoding.UTF8.GetBytes(paquete.Value.Json);
    return Results.File(bytes, "application/json", paquete.Value.FileName);
}).RequireAuthorization("Perm:analisis:View");

// ---- Impresion de PLANTILLA rellenada con un registro de FORMULARIO (boton "Imprimir plantilla") ----
// No imprime el formulario, sino una plantilla (QuoteTemplate) con los datos del registro. Misma
// mecanica que /cotizacion: HTML servible + render headless para PDF/imagen. AllowAnonymous porque
// el Chromium interno navega aqui; acota a mano por el TenantId del registro dentro del servicio.
app.MapGet("/formularios/plantilla/{responseId:guid}", async (
    Guid responseId,
    [FromQuery] Guid? templateId,
    [FromQuery] string? print,
    [FromQuery] string? rowFilter,   // FEATURE D: filtra filas de una grilla, ej. "entregas.fecha=2026-10-16"
    Ecorex.Application.Forms.IFormTemplateRenderService render,
    CancellationToken ct) =>
{
    var html = await render.RenderHtmlAsync(responseId, templateId, rowFilter, ct);
    if (html is null) { return Results.NotFound(); }
    // Nombre amigable como titulo del documento: al "Imprimir" (Guardar como PDF) el navegador propone el
    // document.title como nombre de archivo, no el GUID de la URL. "NombreFormulario CodigoActividad".
    var docName = await render.GetDocumentNameAsync(responseId, ct);
    if (!string.IsNullOrWhiteSpace(docName))
    {
        var titleJson = System.Text.Json.JsonSerializer.Serialize(docName);
        html += "\n<script>document.title=" + titleJson + ";</script>";
    }
    // print como string (no bool): el boton "Imprimir" navega con print=1, que NO bindea a bool. Sin el
    // query (navegacion interna de /pdf e /img) tampoco debe fallar. "1"/"true" dispara el dialogo de
    // impresion del navegador al cargar.
    var wantPrint = print == "1" || string.Equals(print, "true", StringComparison.OrdinalIgnoreCase);
    if (wantPrint) { html += "\n<script>window.addEventListener('load',function(){setTimeout(function(){window.print();},150);});</script>"; }
    return Results.Content(html, "text/html; charset=utf-8");
}).AllowAnonymous();

app.MapGet("/formularios/plantilla/{responseId:guid}/pdf", async (
    Guid responseId,
    [FromQuery] Guid? templateId,
    [FromQuery] string? rowFilter,   // FEATURE D: viaja al HTML por la URL loopback (y de ahi al render)
    Microsoft.AspNetCore.Hosting.Server.IServer server,
    Ecorex.Application.Common.IQuotePdfRenderer pdf,
    Ecorex.Application.Forms.IFormTemplateRenderService render,
    CancellationToken ct) =>
{
    var url = $"http://localhost:{LoopbackPort(server)}/formularios/plantilla/{responseId}" + BuildPrintQuery(templateId, rowFilter);
    var bytes = await pdf.RenderUrlToPdfAsync(url, ct);
    if (bytes.Length == 0) { return Results.NotFound(); }
    // Nombre amigable: "NombreFormulario CodigoActividad" (no el GUID del registro). Fallback al GUID.
    var name = await render.GetDocumentNameAsync(responseId, ct);
    return Results.File(bytes, "application/pdf", $"{(string.IsNullOrWhiteSpace(name) ? $"documento-{responseId}" : name)}.pdf");
}).AllowAnonymous();

app.MapGet("/formularios/plantilla/{responseId:guid}/img", async (
    Guid responseId,
    [FromQuery] Guid? templateId,
    [FromQuery] string? rowFilter,   // FEATURE D
    Microsoft.AspNetCore.Hosting.Server.IServer server,
    Ecorex.Application.Common.IQuotePdfRenderer pdf,
    Ecorex.Application.Forms.IFormTemplateRenderService render,
    CancellationToken ct) =>
{
    var url = $"http://localhost:{LoopbackPort(server)}/formularios/plantilla/{responseId}" + BuildPrintQuery(templateId, rowFilter);
    var bytes = await pdf.RenderUrlToImageAsync(url, ct);
    if (bytes.Length == 0) { return Results.NotFound(); }
    var name = await render.GetDocumentNameAsync(responseId, ct);
    return Results.File(bytes, "image/png", $"{(string.IsNullOrWhiteSpace(name) ? $"documento-{responseId}" : name)}.png");
}).AllowAnonymous();

// ---- PDF de un DOCUMENTO de tarea (boton "PDF" de la pestana Documentos) ----
// Antepone el MEMBRETE congelado del documento a la version pedida (o la vigente) y renderiza el HTML
// crudo a PDF (sin navegar a una URL: el logo va como data URI embebido). AllowAnonymous como los otros
// PDF: el servicio acota por el id (y su TenantId) del propio documento, no por el contexto de tenant.
app.MapGet("/plantillas-doc/documento/{documentoId:guid}/pdf", async (
    Guid documentoId,
    [FromQuery] Guid? version,
    Ecorex.Application.PlantillasDocumento.ITaskDocumentComposerService composer,
    Ecorex.Application.Common.IQuotePdfRenderer pdf,
    CancellationToken ct) =>
{
    var res = await composer.BuildPrintHtmlAsync(documentoId, version, ct);
    if (!res.IsOk || res.Value is null) { return Results.NotFound(); }
    var bytes = await pdf.RenderHtmlToPdfAsync(res.Value.Html, ct);
    return bytes.Length == 0 ? Results.NotFound() : Results.File(bytes, "application/pdf", $"{res.Value.FileName}.pdf");
}).AllowAnonymous();

// Descarga del comprobante de pago (PDF). Solo pagos aprobados; el usuario de agencia solo
// puede descargar comprobantes de su propio tenant; el operador de plataforma puede cualquiera.
app.MapGet("/comprobante/{paymentId:guid}", async (
    Guid paymentId,
    HttpContext http,
    Ecorex.Application.Admin.IPaymentReceiptService receipts) =>
{
    var receipt = await receipts.GenerateAsync(paymentId);
    if (receipt is null)
    {
        return Results.NotFound();
    }

    var isOperator = http.User.FindFirst("platform_role") is not null;
    var ownsTenant = Guid.TryParse(http.User.FindFirst("tenant_id")?.Value, out var tid) && tid == receipt.TenantId;
    if (!isOperator && !ownsTenant)
    {
        return Results.Forbid();
    }

    return Results.File(receipt.Content, "application/pdf", receipt.FileName);
}).RequireAuthorization();

// Webhook crudo de Evolution: traduce el evento, deduce el tenant del nombre de instancia,
// valida un token global y persiste el entrante (con difusion SignalR en este mismo proceso).
app.MapPost("/webhooks/evolution", async (
    HttpRequest request,
    IApplicationDbContext db,
    Ecorex.Application.Tenancy.IChatIngestService ingest,
    Ecorex.Application.Tenancy.IWhatsAppConnectorService connector,
    IWebHostEnvironment env,
    ILoggerFactory loggerFactory,
    CancellationToken ct) =>
{
    // Log de diagnostico (visible en los logs de Railway): permite saber si Evolution esta ENTREGANDO los
    // entrantes a este host y con que resultado, sin necesidad de tunel ni Bitacora. NO se loggea el contenido
    // del mensaje ni el token (regla de seguridad): solo metadata operativa (instancia, evento, resultado).
    var log = loggerFactory.CreateLogger("EvolutionWebhook");

    var master = await db.EvolutionMasterConfigs.FirstOrDefaultAsync(ct);
    var expected = master?.WebhookToken
        ?? Environment.GetEnvironmentVariable("ECOREX_EVOLUTION_WEBHOOK_TOKEN");
    if (string.IsNullOrEmpty(expected))
    {
        log.LogWarning("Webhook Evolution recibido pero RECHAZADO: no hay token de webhook configurado.");
        return Results.StatusCode(503);
    }

    var provided = request.Headers["x-webhook-token"].ToString();
    if (string.IsNullOrEmpty(provided)) { provided = request.Query["token"].ToString(); }
    if (!string.Equals(provided, expected, StringComparison.Ordinal))
    {
        // Importante: este 401 significa que Evolution SI esta llegando a este host; lo que falla es el token.
        log.LogWarning("Webhook Evolution recibido pero RECHAZADO: token invalido o ausente.");
        return Results.Unauthorized();
    }

    using var doc = await System.Text.Json.JsonDocument.ParseAsync(request.Body, cancellationToken: ct);
    var instance = doc.RootElement.TryGetProperty("instance", out var instEl) && instEl.ValueKind == System.Text.Json.JsonValueKind.String
        ? instEl.GetString() : "(sin instancia)";
    var evt = doc.RootElement.TryGetProperty("event", out var evEl) && evEl.ValueKind == System.Text.Json.JsonValueKind.String
        ? evEl.GetString() : "(sin evento)";

    // Acuses (messages.update): solo interesan las VISTAS de estados propios (parche de evo2, ADR-0219). El resto de
    // acuses (entregado/leido de chats) llega en volumen alto: se ignora sin loguear en Information.
    if (Ecorex.SuperAdmin.RealTime.EvolutionWebhookParser.IsMessagesUpdate(doc.RootElement))
    {
        var view = Ecorex.SuperAdmin.RealTime.EvolutionWebhookParser.ParseStatusView(doc.RootElement);
        if (view is null) { return Results.Ok(new { status = "ignored" }); }
        using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(view.TenantId))
        {
            var recorder = request.HttpContext.RequestServices.GetRequiredService<Ecorex.Application.Marketing.IMarketingStatusViewRecorder>();
            var outcome = await recorder.RegistrarAsync(view.LineId, view.MessageId, view.ViewerJid, view.VistoAtUtc, view.ViewerPn, ct);
            log.LogDebug("Vista de estado {Outcome}. instancia={Instance}", outcome, instance);
            return Results.Ok(new { status = outcome.ToString() });
        }
    }

    var parsed = Ecorex.SuperAdmin.RealTime.EvolutionWebhookParser.Parse(doc.RootElement);
    if (parsed is null)
    {
        log.LogInformation("Webhook Evolution IGNORADO (evento no procesable). instancia={Instance} evento={Event}", instance, evt);
        return Results.Ok(new { status = "ignored" });
    }

    var payload = parsed.Payload;
    // Media entrante (imagen o nota de voz): descargamos la media (por el id del mensaje) y la guardamos como
    // adjunto, para que el agente/consola puedan verla y, en el caso del audio, transcribirla. Fijamos el tenant.
    if ((payload.MessageType == "image" || payload.MessageType == "audio" || payload.MessageType == "document") && payload.WhatsAppLineId is Guid lid)
    {
        var isAudio = payload.MessageType == "audio";
        var isDocument = payload.MessageType == "document";
        using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(parsed.TenantId))
        {
            try
            {
                var media = await connector.FetchInboundMediaAsync(lid, payload.ExternalMessageId, ct);
                if (media.Ok && !string.IsNullOrWhiteSpace(media.Base64))
                {
                    var bytes = Convert.FromBase64String(media.Base64!);
                    var mime = string.IsNullOrWhiteSpace(media.Mime)
                        ? (isAudio ? "audio/ogg" : isDocument ? "application/pdf" : "image/jpeg")
                        : media.Mime!;
                    string ext;
                    if (isDocument)
                    {
                        // Documento: se respeta la extension del nombre ORIGINAL si vino (Factura_...pdf); si no,
                        // se deduce por mime (pdf por defecto para las facturas de EmCali y similares).
                        var fromName = string.IsNullOrWhiteSpace(payload.MediaFileName)
                            ? null : System.IO.Path.GetExtension(payload.MediaFileName);
                        ext = !string.IsNullOrWhiteSpace(fromName) ? fromName!
                            : mime.Contains("pdf") ? ".pdf"
                            : mime.Contains("spreadsheet") || mime.Contains("excel") ? ".xlsx"
                            : mime.Contains("csv") ? ".csv"
                            : (mime.Contains("word") || mime.Contains("officedocument.wordprocessing")) ? ".docx"
                            : ".bin";
                    }
                    else if (isAudio)
                    {
                        // Notas de voz de WhatsApp: audio/ogg; codecs=opus. Fallback .ogg; otros formatos por mime.
                        ext = mime.Contains("mpeg") || mime.Contains("mp3") ? ".mp3"
                            : mime.Contains("mp4") || mime.Contains("m4a") ? ".m4a"
                            : mime.Contains("wav") ? ".wav"
                            : ".ogg";
                    }
                    else
                    {
                        ext = mime.Contains("png") ? ".png" : mime.Contains("webp") ? ".webp" : ".jpg";
                    }
                    var dir = System.IO.Path.Combine(env.WebRootPath ?? "wwwroot", "uploads", "chat");
                    System.IO.Directory.CreateDirectory(dir);
                    var fname = $"wa-{Guid.NewGuid():N}{ext}";
                    await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(dir, fname), bytes, ct);
                    payload = payload with
                    {
                        MediaType = isAudio ? Ecorex.Domain.Enums.MessageMediaType.Audio
                            : isDocument ? Ecorex.Domain.Enums.MessageMediaType.Document
                            : Ecorex.Domain.Enums.MessageMediaType.Image,
                        MediaUrl = $"/uploads/chat/{fname}",
                        MediaMimeType = mime
                        // MediaFileName (nombre original) se conserva del parser para el adjunto de la tarea.
                    };
                }
            }
            catch (Exception ex)
            {
                // No romper la ingesta: se ingiere como texto "(imagen)"/"(nota de voz)"/"(documento)", pero
                // dejamos registro para diagnosticar.
                log.LogWarning(ex, "Webhook Evolution: no se pudo descargar la media entrante del mensaje {Id}; se ingiere como texto.", payload.ExternalMessageId);
            }
        }
    }

    var result = await ingest.IngestTrustedAsync(parsed.TenantId, payload, cancellationToken: ct);
    log.LogInformation("Webhook Evolution INGERIDO. instancia={Instance} tenant={Tenant} tipo={Type} resultado={Result}",
        instance, parsed.TenantId, payload.MessageType, result);
    return result == Ecorex.Application.Tenancy.ChatIngestResult.Duplicate
        ? Results.Ok(new { status = "duplicate" })
        : Results.Accepted();
}).AllowAnonymous().DisableAntiforgery();

// Webhook de Meta (WhatsApp Cloud API) - handshake de verificacion (GET).
app.MapGet("/webhooks/meta", async (HttpRequest request, IApplicationDbContext db, CancellationToken ct) =>
{
    var mode = request.Query["hub.mode"].ToString();
    var token = request.Query["hub.verify_token"].ToString();
    var challenge = request.Query["hub.challenge"].ToString();
    var master = await db.EvolutionMasterConfigs.FirstOrDefaultAsync(ct);
    var expected = master?.MetaWebhookVerifyToken;
    if (string.Equals(mode, "subscribe", StringComparison.Ordinal)
        && !string.IsNullOrEmpty(expected) && string.Equals(token, expected, StringComparison.Ordinal))
    {
        return Results.Text(challenge); // Meta espera el challenge en texto plano.
    }
    return Results.StatusCode(403);
}).AllowAnonymous().DisableAntiforgery();

// Webhook de Meta - mensajes entrantes (POST). Resuelve la linea por phone_number_id y reutiliza el pipeline.
app.MapPost("/webhooks/meta", async (
    HttpRequest request,
    IApplicationDbContext db,
    Ecorex.Application.Tenancy.IChatIngestService ingest,
    CancellationToken ct) =>
{
    using var doc = await System.Text.Json.JsonDocument.ParseAsync(request.Body, cancellationToken: ct);
    var messages = Ecorex.SuperAdmin.RealTime.MetaWebhookParser.Parse(doc.RootElement);
    if (messages.Count == 0) { return Results.Ok(new { status = "ignored" }); }

    foreach (var m in messages)
    {
        // Sin contexto de tenant aun: la linea Cloud se identifica por su phone_number_id.
        var line = await db.WhatsAppLines.IgnoreQueryFilters()
            .FirstOrDefaultAsync(l => l.CloudPhoneNumberId == m.PhoneNumberId
                && l.Provider == Ecorex.Domain.Enums.WhatsAppProvider.Cloud, ct);
        if (line is null) { continue; } // numero no registrado en ninguna linea

        var payload = new Ecorex.Application.Tenancy.IngestMessageRequest(
            m.Phone, m.Name, m.ExternalId, m.Body, "text", m.SentAt, line.Id);
        await ingest.IngestTrustedAsync(line.TenantId, payload, cancellationToken: ct);
    }
    return Results.Ok(new { status = "ok" });
}).AllowAnonymous().DisableAntiforgery();

// Webhook de YCloud (BSP oficial, api.ycloud.com v2) - mensajes ENTRANTES (POST). YCloud entrega un evento
// por POST; se resuelve la linea por el numero de negocio (whatsappInboundMessage.to == YCloudPhoneNumberId)
// y se reutiliza el mismo pipeline de ingesta que Meta/Evolution. Sin firma por ahora: la puerta es que el
// 'to' corresponda a una linea YCloud registrada (mismo modelo que Meta). NO se loggea el contenido.
// Los pasos comunes con Gupshup (estados de entrega, media entrante) viven en WhatsAppWebhookShared (ADR-0215).
app.MapPost("/webhooks/ycloud", async (
    HttpRequest request,
    IApplicationDbContext db,
    Ecorex.Application.Tenancy.IChatIngestService ingest,
    ILoggerFactory loggerFactory,
    IWebHostEnvironment env,
    IHttpClientFactory httpClientFactory,
    CancellationToken ct) =>
{
    var log = loggerFactory.CreateLogger("YCloudWebhook");
    using var doc = await System.Text.Json.JsonDocument.ParseAsync(request.Body, cancellationToken: ct);
    var messages = Ecorex.SuperAdmin.RealTime.YCloudWebhookParser.Parse(doc.RootElement);
    if (messages.Count == 0)
    {
        // No es un mensaje entrante: es un evento de ESTADO de entrega (sent/delivered/read/failed). Se ACTUALIZA
        // el estado del mensaje saliente (correlacionando por el wamid o el id de YCloud = ExternalId) y, en fallos,
        // se deja una nota VISIBLE con el motivo de Meta y se LOGUEA el evento crudo.
        var statuses = Ecorex.SuperAdmin.RealTime.YCloudWebhookParser.ParseStatuses(doc.RootElement);
        var byEvent = new Dictionary<Ecorex.SuperAdmin.RealTime.WaDeliveryEvent, Ecorex.SuperAdmin.RealTime.YCloudStatusUpdate>(ReferenceEqualityComparer.Instance);
        var events = new List<Ecorex.SuperAdmin.RealTime.WaDeliveryEvent>();
        foreach (var s in statuses)
        {
            var ids = new List<string>();
            if (!string.IsNullOrWhiteSpace(s.Wamid)) { ids.Add(s.Wamid!); }
            if (!string.IsNullOrWhiteSpace(s.ProviderId)) { ids.Add(s.ProviderId!); }
            var e = new Ecorex.SuperAdmin.RealTime.WaDeliveryEvent(s.Status, s.IsFailure, s.ErrorCode, s.ErrorMessage, ids, s.RecipientPhone, s.ErrorRaw);
            byEvent[e] = s;
            events.Add(e);
        }
        var (updated, recorded) = await Ecorex.SuperAdmin.RealTime.WhatsAppWebhookShared.ApplyDeliveryAsync(db, log, "YCloud", events,
            async e =>
            {
                var s = byEvent[e];
                return await db.WhatsAppLines.IgnoreQueryFilters().FirstOrDefaultAsync(l =>
                    l.Provider == Ecorex.Domain.Enums.WhatsAppProvider.YCloud
                    && ((!string.IsNullOrEmpty(s.BusinessNumber) && (l.YCloudPhoneNumberId == s.BusinessNumber || l.YCloudPhoneNumberId == "+" + s.BusinessNumber))
                        || (!string.IsNullOrEmpty(s.WabaId) && l.YCloudWabaId == s.WabaId)), ct);
            }, ct);
        if (updated > 0 || recorded > 0)
        {
            log.LogInformation("Webhook YCloud estado: {U} mensaje(s) actualizados, {R} fallo(s) notados.", updated, recorded);
            return Results.Ok(new { status = "status_processed", updated, failures = recorded });
        }
        log.LogInformation("Webhook YCloud IGNORADO (evento no procesable o sin mensaje entrante).");
        return Results.Ok(new { status = "ignored" });
    }

    var ingested = 0;
    foreach (var m in messages)
    {
        // Sin contexto de tenant aun: la linea YCloud se identifica por su numero de negocio ('to', solo digitos).
        // La linea puede estar guardada con o sin '+' (antes de normalizar al crear se aceptaba "+57..."): se
        // aceptan ambas formas para que esas lineas no queden sordas.
        var toPlus = "+" + m.To;
        var line = await db.WhatsAppLines.IgnoreQueryFilters()
            .FirstOrDefaultAsync(l => l.Provider == Ecorex.Domain.Enums.WhatsAppProvider.YCloud
                && (l.YCloudPhoneNumberId == m.To || l.YCloudPhoneNumberId == toPlus), ct);
        if (line is null)
        {
            log.LogWarning("Webhook YCloud: mensaje para el numero {To} que no corresponde a ninguna linea YCloud registrada.", m.To);
            continue;
        }

        // Media entrante (imagen/documento/audio/video): YCloud la entrega como URL publica. Se descarga como
        // adjunto local; si falla, se ingiere como texto (con el caption/"(<tipo>)").
        var media = string.IsNullOrWhiteSpace(m.MediaLink)
            ? null
            : await Ecorex.SuperAdmin.RealTime.WhatsAppWebhookShared.DownloadMediaAsync(
                httpClientFactory, env, log, "YCloud", "yc", m.MediaLink!, m.MediaMime, m.MediaKind, ct);
        var mediaType = media?.MediaType ?? Ecorex.Domain.Enums.MessageMediaType.None;
        var payload = new Ecorex.Application.Tenancy.IngestMessageRequest(
            m.Phone, m.Name, m.ExternalId, m.Body, media?.MessageType ?? "text", m.SentAt, line.Id, mediaType, media?.Url, media?.Mime,
            MediaFileName: mediaType == Ecorex.Domain.Enums.MessageMediaType.None ? null : m.MediaFileName);
        var res = await ingest.IngestTrustedAsync(line.TenantId, payload, cancellationToken: ct);
        if (res != Ecorex.Application.Tenancy.ChatIngestResult.Duplicate) { ingested++; }
        log.LogInformation("Webhook YCloud INGERIDO. tenant={Tenant} linea={Line} resultado={Result}", line.TenantId, line.Id, res);
    }
    return Results.Ok(new { status = ingested > 0 ? "ok" : "no-line" });
}).AllowAnonymous().DisableAntiforgery();

// Webhook de Gupshup (BSP oficial, ADR-0215) - POR LINEA: /webhooks/gupshup/{lineId}?token=<secreto de la linea>.
// Gupshup no firma sus callbacks (sin HMAC): el secreto aleatorio de la linea (cifrado en reposo) se compara en
// tiempo constante y el id en la ruta resuelve la linea sin ambiguedad. Formato v2 de Gupshup: mensajes entrantes,
// estados de entrega (message-event) y estados de plantilla (template-event). Responde 200 rapido (Gupshup reintenta
// si tarda > 10 s). NO se loggea el contenido ni el secreto.
app.MapPost(Ecorex.Application.Tenancy.GupshupWebhook.RoutePrefix + "/{lineId:guid}", async (
    Guid lineId,
    HttpRequest request,
    IApplicationDbContext db,
    Ecorex.Application.Common.ISecretProtector secrets,
    Ecorex.Application.Tenancy.IChatIngestService ingest,
    ILoggerFactory loggerFactory,
    IWebHostEnvironment env,
    IHttpClientFactory httpClientFactory,
    CancellationToken ct) =>
{
    var log = loggerFactory.CreateLogger("GupshupWebhook");
    var line = await db.WhatsAppLines.IgnoreQueryFilters()
        .FirstOrDefaultAsync(l => l.Id == lineId && l.Provider == Ecorex.Domain.Enums.WhatsAppProvider.Gupshup, ct);
    string? expected = null;
    if (line is not null && !string.IsNullOrWhiteSpace(line.GupshupWebhookTokenEncrypted))
    {
        try { expected = secrets.Unprotect(line.GupshupWebhookTokenEncrypted!); } catch { expected = null; }
    }
    if (line is null || !Ecorex.Application.Tenancy.GupshupWebhook.TokenMatches(request.Query["token"].ToString(), expected))
    {
        log.LogWarning("Webhook Gupshup RECHAZADO: linea {Line} inexistente o token invalido.", lineId);
        return Results.Unauthorized();
    }

    System.Text.Json.JsonDocument doc;
    try { doc = await System.Text.Json.JsonDocument.ParseAsync(request.Body, cancellationToken: ct); }
    catch (System.Text.Json.JsonException)
    {
        // Gupshup valida la URL al guardarla con un POST sin JSON: se responde 200 para que la acepte.
        return Results.Ok(new { status = "ignored" });
    }
    using var _doc = doc;
    var batch = Ecorex.SuperAdmin.RealTime.GupshupWebhookParser.Parse(doc.RootElement);
    if (batch.IsEmpty)
    {
        return Results.Ok(new { status = "ignored" });
    }

    // 1) Estados de entrega de salientes (correlacion por gsId / id / wamid).
    var events = batch.Statuses.Select(s => new Ecorex.SuperAdmin.RealTime.WaDeliveryEvent(
        s.Status, s.IsFailure, s.ErrorCode, s.ErrorMessage, s.MatchIds, s.RecipientPhone, s.ErrorRaw)).ToList();
    var (updated, recorded) = events.Count == 0
        ? (0, 0)
        : await Ecorex.SuperAdmin.RealTime.WhatsAppWebhookShared.ApplyDeliveryAsync(db, log, "Gupshup", events,
            _ => Task.FromResult<Ecorex.Domain.Entities.WhatsAppLine?>(line), ct);

    // 2) Estado de plantillas (aprobada/rechazada...) en caliente, sin esperar el barrido del worker.
    var templatesChanged = 0;
    foreach (var te in batch.Templates)
    {
        var tpl = await db.WhatsAppTemplates.IgnoreQueryFilters()
            .Where(t => t.TenantId == line.TenantId && t.WhatsAppLineId == line.Id)
            .Where(t => (te.TemplateId != null && t.ProviderTemplateId == te.TemplateId)
                || (te.ElementName != null && t.Name == te.ElementName && (te.Language == null || t.Language == te.Language)))
            .FirstOrDefaultAsync(ct);
        if (tpl is null) { continue; }
        var remote = new Ecorex.Application.Tenancy.WhatsAppRemoteTemplate(tpl.Name, tpl.Language, te.Status, te.TemplateId ?? tpl.ProviderTemplateId, te.Reason);
        if (Ecorex.Application.Tenancy.WhatsAppTemplateStatusSync.Apply(tpl, remote, DateTimeOffset.UtcNow) is not null) { templatesChanged++; }
    }
    if (templatesChanged > 0) { await db.SaveChangesAsync(ct); }

    // 3) Mensajes entrantes -> mismo pipeline de ingesta que YCloud/Meta/Evolution.
    var ingested = 0;
    foreach (var m in batch.Messages)
    {
        var media = string.IsNullOrWhiteSpace(m.MediaLink)
            ? null
            : await Ecorex.SuperAdmin.RealTime.WhatsAppWebhookShared.DownloadMediaAsync(
                httpClientFactory, env, log, "Gupshup", "gs", m.MediaLink!, m.MediaMime, m.MediaKind, ct);
        var mediaType = media?.MediaType ?? Ecorex.Domain.Enums.MessageMediaType.None;
        var payload = new Ecorex.Application.Tenancy.IngestMessageRequest(
            m.Phone, m.Name, m.ExternalId, m.Body, media?.MessageType ?? "text", m.SentAt, line.Id, mediaType, media?.Url, media?.Mime,
            MediaFileName: mediaType == Ecorex.Domain.Enums.MessageMediaType.None ? null : m.MediaFileName);
        var res = await ingest.IngestTrustedAsync(line.TenantId, payload, cancellationToken: ct);
        if (res != Ecorex.Application.Tenancy.ChatIngestResult.Duplicate) { ingested++; }
        log.LogInformation("Webhook Gupshup INGERIDO. tenant={Tenant} linea={Line} resultado={Result}", line.TenantId, line.Id, res);
    }
    log.LogInformation("Webhook Gupshup linea {Line}: {I} entrante(s), {U} estado(s), {R} fallo(s) notados, {T} plantilla(s).",
        line.Id, ingested, updated, recorded, templatesChanged);
    return Results.Ok(new { status = "ok", ingested, updated, failures = recorded, templates = templatesChanged });
}).AllowAnonymous().DisableAntiforgery();

// Gupshup puede validar la URL del webhook con un GET al guardarla: se responde 200 sin tocar datos (no revela si la
// linea existe ni valida el token: el POST es el unico que procesa eventos).
app.MapGet(Ecorex.Application.Tenancy.GupshupWebhook.RoutePrefix + "/{lineId:guid}", (Guid lineId) =>
    Results.Ok(new { status = "ok" })).AllowAnonymous();

// ===== Emulador de canal WhatsApp (pruebas) =====
// Inyecta un mensaje entrante en un canal SIMULADO (linea Provider=Emulator, sin nada externo) y corre
// la atencion del agente de forma SINCRONA. Toda la comunicacion (entrante, prompts, herramientas,
// respuesta) queda en la bitacora del agente y en la conversacion. Sirve para probar sin numero real.
app.MapPost("/api/test/agent", async (
    Ecorex.SuperAdmin.TestAgentRequest body,
    System.Security.Claims.ClaimsPrincipal user,
    Ecorex.Application.Common.IApplicationDbContext db,
    Ecorex.Application.Tenancy.IChatIngestService ingest,
    IServiceScopeFactory scopes,
    IWebHostEnvironment env,
    CancellationToken ct) =>
{
    if (!Guid.TryParse(user.FindFirst("tenant_id")?.Value, out var tenantId))
    {
        return Results.BadRequest(new { error = "No hay un tenant activo en la sesion." });
    }
    if (body is null || (string.IsNullOrWhiteSpace(body.Text) && string.IsNullOrWhiteSpace(body.ImageBase64) && string.IsNullOrWhiteSpace(body.FileBase64)))
    {
        return Results.BadRequest(new { error = "Envia un texto, una imagen o un archivo." });
    }

    var now = DateTimeOffset.UtcNow;

    // 1. Linea emulada del tenant (una sola, reutilizable).
    var line = await db.WhatsAppLines.FirstOrDefaultAsync(
        l => l.TenantId == tenantId && l.Provider == Ecorex.Domain.Enums.WhatsAppProvider.Emulator, ct);
    if (line is null)
    {
        line = new Ecorex.Domain.Entities.WhatsAppLine
        {
            TenantId = tenantId,
            InstanceName = "Canal de pruebas",
            PhoneNumber = "Emulador",
            Provider = Ecorex.Domain.Enums.WhatsAppProvider.Emulator,
            Status = Ecorex.Domain.Enums.WhatsAppLineStatus.Connected,
            LastConnectedAt = now,
            LastStatusAt = now
        };
        db.WhatsAppLines.Add(line);
        await db.SaveChangesAsync(ct);
    }
    else if (line.Status != Ecorex.Domain.Enums.WhatsAppLineStatus.Connected)
    {
        line.Status = Ecorex.Domain.Enums.WhatsAppLineStatus.Connected;
        line.LastStatusAt = now;
        await db.SaveChangesAsync(ct);
    }

    // 2. Agente a probar: el indicado o el primer agente activo.
    var agent = body.AgentId is Guid aid
        ? await db.AiAgents.FirstOrDefaultAsync(a => a.Id == aid, ct)
        : await db.AiAgents.Where(a => a.IsActive).OrderBy(a => a.SortOrder).FirstOrDefaultAsync(ct);
    if (agent is null)
    {
        return Results.BadRequest(new { error = "No hay un agente activo para probar. Enciende un agente en Agentes." });
    }
    if (!agent.IsActive)
    {
        return Results.BadRequest(new { error = "El agente elegido esta apagado; enciendelo para probarlo." });
    }

    // 3. Vincular el agente al canal emulado (una linea = un agente).
    var binding = await db.AiAgentLineBindings.FirstOrDefaultAsync(b => b.WhatsAppLineId == line.Id, ct);
    if (binding is null)
    {
        binding = new Ecorex.Domain.Entities.AiAgentLineBinding
        {
            TenantId = tenantId,
            AgentId = agent.Id,
            WhatsAppLineId = line.Id,
            IsConnected = true,
            AutoConfirm = true
        };
        db.AiAgentLineBindings.Add(binding);
    }
    else
    {
        binding.AgentId = agent.Id;
        binding.IsConnected = true;
    }
    await db.SaveChangesAsync(ct);

    // 4. Inyectar el mensaje entrante (sin encolar: corremos la atencion de inmediato).
    var phone = string.IsNullOrWhiteSpace(body.ContactPhone) ? "573001112233" : new string(body.ContactPhone.Where(char.IsDigit).ToArray());
    if (phone.Length == 0) { phone = "573001112233"; }
    var name = string.IsNullOrWhiteSpace(body.ContactName) ? "Cliente de prueba" : body.ContactName.Trim();
    var text = string.IsNullOrWhiteSpace(body.Text) ? "(foto)" : body.Text.Trim();
    var payload = new Ecorex.Application.Tenancy.IngestMessageRequest(
        phone, name, "emu-in-" + Guid.NewGuid().ToString("N"), text, "text", now, line.Id);
    await ingest.IngestTrustedAsync(tenantId, payload, enqueueDispatch: false, cancellationToken: ct);

    var conv = await db.Conversations.FirstOrDefaultAsync(
        c => c.TenantId == tenantId && c.WhatsAppLineId == line.Id && c.ContactPhone == phone, ct);
    if (conv is null) { return Results.Problem("No se pudo crear la conversacion de prueba."); }

    // Si llego una imagen, la guardamos en uploads/chat y la ingerimos como mensaje ENTRANTE de imagen,
    // para que el agente la vea (las herramientas de vision usan la ultima foto entrante de la conversacion).
    if (!string.IsNullOrWhiteSpace(body.ImageBase64))
    {
        try
        {
            var bytes = Convert.FromBase64String(body.ImageBase64!);
            var mime = string.IsNullOrWhiteSpace(body.ImageMime) ? "image/jpeg" : body.ImageMime!;
            var ext = mime.Contains("png") ? ".png" : mime.Contains("webp") ? ".webp" : ".jpg";
            var dir = System.IO.Path.Combine(env.WebRootPath ?? "wwwroot", "uploads", "chat");
            System.IO.Directory.CreateDirectory(dir);
            var fname = $"emu-{Guid.NewGuid():N}{ext}";
            await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(dir, fname), bytes, ct);
            db.Messages.Add(new Ecorex.Domain.Entities.Message
            {
                TenantId = tenantId,
                ConversationId = conv.Id,
                Direction = Ecorex.Domain.Enums.MessageDirection.Inbound,
                ExternalId = "emu-img-" + Guid.NewGuid().ToString("N"),
                Body = "",
                MessageType = "image",
                MediaType = Ecorex.Domain.Enums.MessageMediaType.Image,
                MediaUrl = $"/uploads/chat/{fname}",
                MediaMimeType = mime,
                SentAt = now.AddSeconds(1)
            });
            conv.LastMessageAt = now.AddSeconds(1);
            await db.SaveChangesAsync(ct);
        }
        catch { /* imagen invalida: seguimos solo con el texto */ }
    }

    // Si llego un ARCHIVO (audio / PDF / Excel...), lo guardamos en uploads/chat y lo ingerimos como mensaje
    // ENTRANTE para que la MISMA ruta real (AgentConversationService) lo lea y lo mande al modelo. El TIPO se
    // decide por el mime: un audio entra como Audio (se transcribe), lo demas como Document. Antes TODO entraba
    // como Document, asi que una nota de voz nunca recorria la ruta de audio y el agente no la "escuchaba".
    if (!string.IsNullOrWhiteSpace(body.FileBase64))
    {
        try
        {
            var bytes = Convert.FromBase64String(body.FileBase64!);
            var mime = string.IsNullOrWhiteSpace(body.FileMime) ? "application/octet-stream" : body.FileMime!;
            var isAudio = mime.StartsWith("audio", StringComparison.OrdinalIgnoreCase);
            var origName = string.IsNullOrWhiteSpace(body.FileName) ? "archivo" : body.FileName!.Trim();
            var ext = System.IO.Path.GetExtension(origName);
            if (string.IsNullOrWhiteSpace(ext))
            {
                ext = isAudio ? ".ogg"
                    : mime.Contains("pdf") ? ".pdf"
                    : (mime.Contains("sheet") || mime.Contains("excel")) ? ".xlsx"
                    : mime.Contains("csv") ? ".csv" : ".bin";
            }
            var dir = System.IO.Path.Combine(env.WebRootPath ?? "wwwroot", "uploads", "chat");
            System.IO.Directory.CreateDirectory(dir);
            var fname = $"emu-{Guid.NewGuid():N}{ext}";
            await System.IO.File.WriteAllBytesAsync(System.IO.Path.Combine(dir, fname), bytes, ct);
            db.Messages.Add(new Ecorex.Domain.Entities.Message
            {
                TenantId = tenantId,
                ConversationId = conv.Id,
                Direction = Ecorex.Domain.Enums.MessageDirection.Inbound,
                ExternalId = "emu-doc-" + Guid.NewGuid().ToString("N"),
                Body = isAudio ? "(nota de voz)" : "",
                MessageType = isAudio ? "audio" : "document",
                MediaType = isAudio ? Ecorex.Domain.Enums.MessageMediaType.Audio
                                    : Ecorex.Domain.Enums.MessageMediaType.Document,
                MediaUrl = $"/uploads/chat/{fname}",
                MediaMimeType = mime,
                MediaFileName = origName,   // nombre ORIGINAL: el agente lo usa p.ej. en la columna 'archivo'
                SentAt = now.AddSeconds(2)
            });
            conv.LastMessageAt = now.AddSeconds(2);
            await db.SaveChangesAsync(ct);
        }
        catch { /* documento invalido: seguimos solo con el texto */ }
    }

    // 5. Atender de forma sincrona (fija el tenant en el scope, igual que el despachador en background).
    using (Ecorex.SuperAdmin.Auth.AmbientTenantContext.Begin(tenantId))
    using (var scope = scopes.CreateScope())
    {
        var runner = scope.ServiceProvider.GetRequiredService<Ecorex.Application.Tenancy.IAgentConversationService>();
        await runner.RunAsync(conv.Id, ct);
    }

    // 6. Devolver la respuesta de TEXTO del agente (no los adjuntos) para inspeccion rapida.
    var reply = await db.Messages.AsNoTracking()
        .Where(m => m.ConversationId == conv.Id
            && m.Direction == Ecorex.Domain.Enums.MessageDirection.Outbound
            && m.MediaType == Ecorex.Domain.Enums.MessageMediaType.None
            && m.Body != "")
        .OrderByDescending(m => m.SentAt)
        .Select(m => m.Body)
        .FirstOrDefaultAsync(ct);

    return Results.Ok(new { conversationId = conv.Id, lineId = line.Id, agentId = agent.Id, agentName = agent.Name, reply });
}).RequireAuthorization("TenantMember").DisableAntiforgery();

// API REST de gobierno de agentes de IA (cross-tenant, gated por ECOREX_MGMT_API_KEY). Ver ADR-0057.
// Aviso explicito al arrancar si la superficie potente esta HABILITADA (para que no pase inadvertida).
if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ECOREX_MGMT_API_KEY")))
{
    app.Logger.LogWarning("API de gestion de agentes HABILITADA (cross-tenant, gate ECOREX_MGMT_API_KEY). " +
        "Toda mutacion queda auditada; rota la clave, restringe su uso y considera ECOREX_MGMT_API_ALLOW_IPS.");
}
Ecorex.SuperAdmin.Endpoints.AgentMgmtEndpoints.MapAgentMgmtEndpoints(app);

// API REST de configuracion tenant-scoped (FASE 1, ADR-0058): Contenedores/Conectores/Agentes por
// Bearer per-tenant (emitido desde el panel de admin). Documento OpenAPI publicado en /openapi/v1.json.
Ecorex.SuperAdmin.Endpoints.ConfigApiEndpoints.MapConfigApiEndpoints(app);

// Servidor MCP de TABLEROS para IAs externas (ADR-0159): token PERSONAL por usuario (emitido en /conectar-ia).
Ecorex.SuperAdmin.Endpoints.McpTablerosEndpoints.MapMcpTablerosEndpoints(app);
// Enlace de subida de imagenes/videos para agentes con codigo (ADR-0228): PUT/POST /api/subir/{token}.
Ecorex.SuperAdmin.Endpoints.MediaUploadEndpoints.MapMediaUploadEndpoints(app);
// Carga masiva de contactos por enlace (ADR-0247): /api/contactos/carga/{token}.
Ecorex.SuperAdmin.Endpoints.ContactBulkEndpoints.MapContactBulkEndpoints(app);
Ecorex.SuperAdmin.Endpoints.McpWhatsAppEndpoints.MapMcpWhatsAppEndpoints(app);
// ADR-0182: MCP de MAQUETAS para el PC local (mismo token personal integ:maqueta que la subida de versiones).
Ecorex.SuperAdmin.Endpoints.McpMaquetasEndpoints.MapMcpMaquetasEndpoints(app);
// ADR-0213: API de PLATAFORMA (token de plataforma): publicar cerebros plantilla y subir maquetas a una empresa.
Ecorex.SuperAdmin.Endpoints.PlatformPublishEndpoints.MapPlatformPublishEndpoints(app);
// Integracion maqueta (ADR-0176): POST /api/maqueta/solicitudes con token personal integ:maqueta + CORS propio.
Ecorex.SuperAdmin.Endpoints.MaquetaSolicitudesEndpoints.MapMaquetaSolicitudesEndpoints(app);
// ADR-0202: entrega de contenido de Formacion (recursos con rangos + wizard HTML con token firmado).
Ecorex.SuperAdmin.Endpoints.FormacionEndpoints.MapFormacionEndpoints(app);
// ADR-0217: medios del Estudio de contenido (con sesion y ruta publica /mk/ para los canales).
Ecorex.SuperAdmin.Endpoints.MarketingEndpoints.MapMarketingEndpoints(app);
// Exportar el cerebro de la maqueta como vault de Obsidian (ADR-0183, v0.16.352), con la sesion del usuario.
Ecorex.SuperAdmin.Endpoints.MaquetaCerebroEndpoints.MapMaquetaCerebroEndpoints(app);
app.MapOpenApi();

app.Run();

namespace Ecorex.SuperAdmin
{
    /// <summary>Cuerpo del emulador de canal: texto del cliente + opciones de prueba + imagen opcional (base64)
    /// + documento opcional (PDF/Excel, base64 + mime + nombre original) para validar la ingesta multimodal.</summary>
    public sealed record TestAgentRequest(string? Text = null, Guid? AgentId = null, string? ContactPhone = null, string? ContactName = null, string? ImageBase64 = null, string? ImageMime = null,
        string? FileBase64 = null, string? FileMime = null, string? FileName = null);
}
