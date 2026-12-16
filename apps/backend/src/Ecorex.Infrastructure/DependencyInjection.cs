using Ecorex.Application.Common;
using Ecorex.Application.Common.Auth;
using Ecorex.Infrastructure.Auth;
using Ecorex.Infrastructure.Persistence;
using Ecorex.Infrastructure.Persistence.Interceptors;
using Ecorex.Infrastructure.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Ecorex.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = Environment.GetEnvironmentVariable("ECOREX_DB_CONNECTION");
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Cadena de conexion 'Default' no configurada (usa ConnectionStrings:Default o ECOREX_DB_CONNECTION).");
        }

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditableTenantInterceptor>();
        // Guardia de higiene Unicode en la escritura (DAL dual): sanea surrogates sueltos que, si no,
        // revientan Npgsql al codificar (EncoderFallbackException). Sin estado -> singleton.
        services.AddSingleton<SurrogateSanitizingInterceptor>();

        // DAL dual (ADR-001): proveedor elegible por configuracion. Database:Provider (o la
        // variable ECOREX_DB_PROVIDER) acepta "Postgres" (default) o "SqlServer". Los
        // consumidores siguen inyectando EcorexDbContext / IApplicationDbContext sin cambios.
        var provider = configuration["Database:Provider"];
        if (string.IsNullOrWhiteSpace(provider))
        {
            provider = Environment.GetEnvironmentVariable("ECOREX_DB_PROVIDER");
        }
        if (string.IsNullOrWhiteSpace(provider))
        {
            provider = "Postgres";
        }

        if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<SqlServerEcorexDbContext>((sp, options) =>
            {
                options.UseSqlServer(
                            connectionString,
                            sql => sql.MigrationsAssembly("Ecorex.Infrastructure.SqlServer"))
                       .UseSnakeCaseNamingConvention()
                       .AddInterceptors(
                            sp.GetRequiredService<AuditableTenantInterceptor>(),
                            sp.GetRequiredService<SurrogateSanitizingInterceptor>());
            });
            // EcorexDbContext se resuelve hacia el contexto SQL Server: mismos filtros
            // multi-tenant, mismas entidades, solo cambian proveedor y migraciones.
            services.AddScoped<EcorexDbContext>(sp => sp.GetRequiredService<SqlServerEcorexDbContext>());
            services.AddScoped<Application.Historicos.IHistoricoStore, Historicos.SqlServerHistoricoStore>();
            // Fabrica de contextos EFIMEROS de solo lectura (ver IApplicationDbContextFactory):
            // instancias propias para consultas que no deben compartir el DbContext scoped del
            // circuito. Mismo ITenantContext del scope => mismo filtro multi-tenant.
            services.AddScoped<IApplicationDbContextFactory>(sp => new ApplicationDbContextFactory(
                () => new SqlServerEcorexDbContext(
                    sp.GetRequiredService<DbContextOptions<SqlServerEcorexDbContext>>(),
                    sp.GetRequiredService<ITenantContext>())));
        }
        else if (string.Equals(provider, "Postgres", StringComparison.OrdinalIgnoreCase))
        {
            services.AddScoped<Application.Historicos.IHistoricoStore, Historicos.PostgresHistoricoStore>();
            services.AddDbContext<EcorexDbContext>((sp, options) =>
            {
                options.UseNpgsql(connectionString)
                       .UseSnakeCaseNamingConvention()
                       .AddInterceptors(
                            sp.GetRequiredService<AuditableTenantInterceptor>(),
                            sp.GetRequiredService<SurrogateSanitizingInterceptor>());
            });
            // Fabrica de contextos EFIMEROS de solo lectura (ver IApplicationDbContextFactory):
            // instancias propias para consultas que no deben compartir el DbContext scoped del
            // circuito. Mismo ITenantContext del scope => mismo filtro multi-tenant.
            services.AddScoped<IApplicationDbContextFactory>(sp => new ApplicationDbContextFactory(
                () => new EcorexDbContext(
                    sp.GetRequiredService<DbContextOptions<EcorexDbContext>>(),
                    sp.GetRequiredService<ITenantContext>())));
        }
        else
        {
            throw new InvalidOperationException(
                $"Proveedor de base de datos no soportado: '{provider}' (usa 'Postgres' o 'SqlServer').");
        }

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<EcorexDbContext>());
        // 2do motor de contactos (Directorio Modular, Capa 8): misma instancia scoped (ambos proveedores
        // resuelven a EcorexDbContext), asi comparte unidad de trabajo con IApplicationDbContext.
        services.AddScoped<IDirectorioModularDbContext>(sp => sp.GetRequiredService<EcorexDbContext>());

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        // Llaves de Data Protection compartidas en la base de datos + nombre de aplicacion comun,
        // para que cualquier app (Api, SuperAdmin, Workers) descifre los secretos cifrados por otra.
        services.AddDataProtection()
            .SetApplicationName("Ecorex")
            .PersistKeysToDbContext<EcorexDbContext>();
        services.AddSingleton<ISecretProtector, DataProtectionSecretProtector>();
        // Transcodificacion de audio (ffmpeg): WhatsApp entrega notas de voz en ogg/opus y Gemini solo acepta
        // wav/mp3, asi que se convierten a WAV antes de transcribir. Sin estado -> singleton.
        services.AddSingleton<Application.Common.IAudioTranscoder, Media.FfmpegAudioTranscoder>();
        // Correo saliente via SMTP configurable por el Super Admin (clave cifrada).
        services.AddScoped<Application.Common.IEmailSender, Email.SmtpEmailSender>();
        // Lector de OTP: enruta por AuthMode (Graph API para Microsoft 365 moderno, IMAP para el resto).
        services.AddScoped<Email.ImapOtpMailboxReader>();
        services.AddScoped<Email.GraphOtpMailboxReader>();
        services.AddScoped<Application.Scraping.IOtpMailboxReader, Email.DispatchingOtpMailboxReader>();
        services.AddSingleton<Application.Workflows.INotifyLinkBuilder, Notifications.NotifyLinkBuilder>();
        // Consola SQL admin (000077): ejecuta SQL crudo + audita en sql_console_logs.
        services.AddScoped<Ecorex.Application.Admin.ISqlConsoleService, Sql.SqlConsoleService>();
        // Store del asistente de creacion de formularios por chat (sobre EcorexDbContext).
        services.AddScoped<Ecorex.Application.Forms.Builder.IFormBuilderChatStore, Forms.FormBuilderChatStore>();
        // Agente editor de plantillas (ADR-0175): persistencia del chat + token del enlace de baja.
        services.AddScoped<Ecorex.Application.Gestor.TemplateAgent.ITemplateAgentStore, Forms.TemplateAgentStore>();
        services.AddSingleton<Ecorex.Application.Gestor.IUnsubscribeTokenProtector, Security.DataProtectionUnsubscribeTokenProtector>();
        // Enlace de subida de imagenes/videos para la IA (ADR-0228): token cifrado con proposito propio.
        services.AddSingleton<Ecorex.Application.Medios.IUploadTicketProtector, Security.DataProtectionUploadTicketProtector>();
        services.AddSingleton<Ecorex.Application.Directorio.CargaMasiva.IContactBulkTicketProtector, Security.DataProtectionContactBulkTicketProtector>();
        services.AddHttpClient<Ecorex.Application.Admin.IWompiApiClient, Wompi.WompiApiClient>();
        // Timeout de seguridad > 100s default, para que no tape el timeout por llamada (sendStatus=120s) del cliente.
        services.AddHttpClient<Ecorex.Application.Admin.IEvolutionApiClient, Evolution.EvolutionApiClient>(
            c => c.Timeout = TimeSpan.FromSeconds(130));
        services.AddHttpClient<Ecorex.Application.Tenancy.IWhatsAppCloudClient, WhatsAppCloud.WhatsAppCloudClient>();
        services.AddHttpClient<Ecorex.Application.Tenancy.IYCloudApiClient, YCloud.YCloudApiClient>();
        // Gupshup (ADR-0215): el cache guarda el token de app acunado desde un Universal Token (partner).
        services.AddMemoryCache();
        services.AddHttpClient<Ecorex.Application.Tenancy.IGupshupApiClient, Gupshup.GupshupApiClient>();
        services.AddHttpClient<Ecorex.Application.Voice.IRetellApiClient, Retell.RetellApiClient>();
        services.AddHttpClient<Ecorex.Application.Tenancy.ITelegramClient, Telegram.TelegramBotClient>();
        // ADR-0227: Graph API de Meta (paginas de Facebook + Instagram). Timeout por llamada dentro del cliente.
        services.AddHttpClient<Ecorex.Application.Marketing.IMetaGraphClient, Meta.MetaGraphClient>(
            c => c.Timeout = TimeSpan.FromSeconds(120));
        // ADR-0229: API de TikTok (Login Kit + Content Posting). Timeout por llamada dentro del cliente.
        services.AddHttpClient<Ecorex.Application.Marketing.ITikTokApiClient, TikTok.TikTokApiClient>(
            c => c.Timeout = TimeSpan.FromSeconds(130));
        // Timeout por LLAMADA al proveedor de IA: sin el, el HttpClient usa 100s por defecto y, con la
        // cadena de reintentos, una corrida del agente podia colgarse minutos. 60s acota cada llamada; el
        // tope de reloj de la corrida completa (RunTimeoutMinutes) y el reaper de esperas cubren el resto.
        // Freno por cupo/saldo agotado del proveedor de IA (estado del proceso, compartido por todas las llamadas).
        services.AddSingleton<Ecorex.Application.Tenancy.IAiProviderQuotaGuard, Ecorex.Application.Tenancy.AiProviderQuotaGuard>();
        services.AddHttpClient<Ecorex.Application.Tenancy.IAiProviderClient, Ai.AiProviderClient>(
                static client => client.Timeout = TimeSpan.FromSeconds(60));
        services.AddHttpClient<Ecorex.Application.Auth.IGoogleOAuthClient, Auth.GoogleOAuthClient>();
        // Analizador de documentos: rasterizar (PDFium/PDFtoImage) y separar (PdfSharp) PDFs. Sin estado -> singleton.
        services.AddSingleton<Ecorex.Application.Pdf.IPdfRasterizer, Pdf.PdfRasterizer>();
        services.AddSingleton<Ecorex.Application.Pdf.IPdfSplitter, Pdf.PdfSplitter>();
        // Importacion manual desde API REST del Contenedor de datos (disparo por el usuario).
        services.AddHttpClient<Ecorex.Application.DataContainers.IApiImportService, Ecorex.Application.DataContainers.ApiImportService>(
                static client => client.Timeout = TimeSpan.FromSeconds(35));
        // Ejecutor de extraccion de datos (modulo 000730, ADR-0025): limites por defecto
        // SEGUROS (sin loopback, 15s, 2 MB, redirecciones re-validadas). La app host puede
        // re-registrar ScrapeGuardOptions DESPUES de AddInfrastructure para habilitar el
        // endpoint demo local SOLO en Development (la ultima registracion singleton gana).
        services.AddSingleton(new Ecorex.Application.Scraping.ScrapeGuardOptions());
        services.AddHttpClient<Ecorex.Application.Scraping.IScrapeFetcher, Ecorex.Application.Scraping.ScrapeHttpFetcher>(
                static client =>
                {
                    // Margen sobre el timeout logico del fetcher (15s), que es el que manda.
                    client.Timeout = TimeSpan.FromSeconds(30);
                })
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler
            {
                // Las redirecciones se siguen A MANO en ScrapeHttpFetcher para re-validar
                // cada salto contra el guard SSRF. Sin cookies ni credenciales de ambiente.
                AllowAutoRedirect = false,
                UseCookies = false,
                Credentials = null
            });
        services.AddScoped<DatabaseSeeder>();
        // El seeder es el dueno del arbol canonico del menu: se expone como IMenuProvisioningService
        // para que el ALTA DE TENANTS (PlatformAdmin y onboarding) siembre la vista "Completo" y
        // ningun cliente nazca sin menu. Misma instancia scoped -> misma transaccion del alta.
        services.AddScoped<Ecorex.Application.MenuConfig.IMenuProvisioningService>(
            sp => sp.GetRequiredService<DatabaseSeeder>());

        // Comprobantes PDF (QuestPDF). Licencia Community: gratis para empresas con ingresos < USD 1M/ano.
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        services.AddScoped<Application.Common.IReceiptPdfRenderer, Pdf.QuestPdfReceiptRenderer>();
        // PDF de cotizaciones desde HTML libre (Chromium headless via PuppeteerSharp).
        services.AddScoped<Application.Common.IQuotePdfRenderer, Rendering.PuppeteerQuotePdfRenderer>();

        // Conector de datos externos (ADR-0064): executor ADO.NET de SOLO LECTURA parametrizado
        // (Microsoft.Data.SqlClient / Npgsql). Aqui porque Infrastructure tiene los drivers.
        services.AddScoped<Application.Reporting.External.IExternalQueryExecutor, External.AdoExternalQueryExecutor>();

        return services;
    }
}
