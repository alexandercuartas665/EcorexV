# HAND-OFF - Modulo de gestion de contenido ("Estudio de contenido")

> Para otro equipo o sistema que quiera construir el mismo modulo. Todo lo que se nombra aqui existe en este repo
> (tronco `main`, revisado contra v0.16.500, 2026-12-16). Las rutas son desde la raiz del repo. Los fragmentos de codigo son
> copias recortadas del codigo real (salvo el esqueleto de LinkedIn de la seccion 6, que es un ejemplo): sirven de
> guia, no se copian a ciegas.
>
> Decisiones de origen: `docs/decisiones/ADR-0217-marketing-estudio-de-contenido.md` (modulo base),
> `ADR-0219-vistas-de-estados-whatsapp.md`, `ADR-0227-marketing-facebook-instagram.md` (Meta + cifras),
> `ADR-0229-marketing-tiktok.md` y `ADR-0214-mcp-de-marketing-filtros-acciones-y-plantillas.md` (herramientas MCP).

---

## 1. Que hace el modulo

Una empresa (tenant) tiene en un solo lugar su material de marketing y lo publica sin salir del sistema:

1. **Biblioteca**: imagenes y videos subidos una vez y reutilizados.
2. **Piezas**: el contenido (titulo, texto, hashtags, enlace, color de fondo, medios en orden) que avanza en un
   tablero Kanban: `Idea -> En desarrollo -> Listo -> Programado -> Publicado` (+ `Archivado`).
3. **Campanas**: agrupan piezas y medios, con color y fechas. Hay **calendario**.
4. **Cola de publicacion**: una pieza se programa en uno o varios **canales**, cada uno con su fecha y hora:
   - Estado de WhatsApp (linea Evolution),
   - Pagina de Facebook (muro e historias),
   - Instagram profesional (feed, carrusel, Reel e historias),
   - TikTok (video o fotos, directo o borrador).
5. Un **worker** publica lo vencido cada minuto, con **ritmo humano** (tope diario, separacion, franja horaria),
   reintentos, **pausa automatica** si la red bloquea y **revision humana** de promesas de salud.
6. **Resultados**: vistas de estados de WhatsApp (quien vio) y cifras de Facebook/Instagram (vistas, alcance,
   me gusta, comentarios, compartidos, guardados).
7. **Conexiones**: cada empresa conecta SUS cuentas (boton OAuth o token manual). Los tokens se guardan cifrados.
8. **IA**: todo se puede operar por herramientas MCP (`estudio_*`) desde un agente.

---

## 2. Mapa del codigo (Clean Architecture)

Raiz del backend: `apps/backend/src/`

```txt
Ecorex.Domain/Entities/
  Marketing.cs ............................ enums + 10 entidades del modulo (seccion 3)
  MetaAppConfig.cs ........................ app de Meta de la PLATAFORMA (singleton global)
  TikTokAppConfig.cs ...................... app de TikTok de la PLATAFORMA (singleton global)

Ecorex.Application/Marketing/
  MarketingContracts.cs ................... DTOs, requests, IMarketingService, IMarketingChannelPublisher,
                                            IMarketingPublishService, MarketingPublishRequest/Result
  MarketingService.cs ..................... casos de uso: campanas, biblioteca, piezas, programar, cola, vistas
  MarketingRules.cs ....................... reglas PURAS: limites por canal, movimientos, textos, salud
  MarketingPublishService.cs .............. la COLA: toma, publica, reintenta, pausa, recalcula la pieza
  WhatsAppStatusPublisher.cs .............. canal: estado de WhatsApp (Evolution)
  WhatsAppStatusAudience.cs ............... a quien se le muestra el estado (lista de JIDs)
  MarketingStatusViewRecorder.cs .......... guarda "quien vio" un estado (webhook)
  MetaGraph.cs ............................ IMetaGraphClient + MetaRequest/MetaResult + appsecret_proof
  MetaContracts.cs ........................ IMetaConnectionService + DTOs de conexion
  MetaConnectionService.cs ................ conectar (OAuth/manual), diagnostico, prueba oculta, pausa, ritmo
  MetaPublishing.cs ....................... MetaPasos: ejecuta o SIMULA cada llamada a Meta
  FacebookPagePublisher.cs ................ canal: pagina de Facebook
  InstagramPublisher.cs ................... canal: Instagram profesional
  MetaPacing.cs ........................... ritmo humano (siguiente hueco valido)
  MetaErrorPolicy.cs ...................... clasifica errores: Bloqueante / Transitorio / Duplicado / Contenido
  MarketingInsightsService.cs ............. cifras de FB/IG (vistas, alcance, me gusta...)
  TikTokApi.cs / TikTokContracts.cs ....... ITikTokApiClient + DTOs + TikTokErrorPolicy
  TikTokConnectionService.cs .............. conexion TikTok (OAuth con refresh)
  TikTokPublisher.cs ...................... canal: TikTok
Ecorex.Application/Admin/
  MetaAppConfigService.cs ................. guarda App ID / App Secret (cifrado) / config_id / version
  TikTokAppConfigService.cs ............... igual para TikTok
Ecorex.Application/Mcp/
  TableroMcpToolset.MarketingEstudio.cs ... 23 herramientas MCP estudio_* (seccion 11)
Ecorex.Application/DependencyInjection.cs . registro de servicios y publicadores (lineas ~38 y ~411)

Ecorex.Infrastructure/
  Meta/MetaGraphClient.cs ................. HttpClient tipado a graph.facebook.com (no lanza; traza opcional)
  TikTok/TikTokApiClient.cs ............... HttpClient tipado a open.tiktokapis.com
  DependencyInjection.cs .................. AddHttpClient de los dos clientes (linea ~142)
  Persistence/EcorexDbContext.cs .......... DbSets + mapeo (buscar "modelBuilder.Entity<Marketing")
  Persistence/Migrations/ ................. migraciones PostgreSQL (seccion 3.3)
  Persistence/DatabaseSeeder.cs ........... EnsureMarketingMenuItemAsync (item de menu)
Ecorex.Infrastructure.SqlServer/Migrations/  migraciones SQL Server (mismas, otro motor)

Ecorex.SuperAdmin/                          (consola Blazor Server)
  Endpoints/MarketingEndpoints.cs ......... politicas Perm:marketing:*, medios, /mk/ publico, OAuth Meta/TikTok
  RealTime/MarketingPublishWorker.cs ...... BackgroundService: cola cada minuto + cifras cada 5 ciclos
  Components/Pages/MarketingPage.razor .... /marketing: Piezas, Biblioteca, Calendario, Campanas, Publicaciones,
                                            Conexiones
  Components/Pages/MarketingConexiones.razor ......... tarjetas de paginas de Meta
  Components/Pages/MarketingConexionesTikTok.razor ... tarjetas de cuentas de TikTok
  Components/Pages/MetaApp.razor .......... /meta-app (solo operador de plataforma)
  Components/Pages/TikTokApp.razor ........ /tiktok-app (solo operador de plataforma)
  wwwroot/marketing.css ................... estilos mk-*
  Program.cs .............................. AddHostedService del worker, MapMarketingEndpoints, webhook
                                            /webhooks/evolution (vistas de estados)
```

Pruebas: `apps/backend/tests/`

```txt
Ecorex.Application.Tests/   MarketingRulesTests, MarketingMetaTests, MarketingMetaPublishTests,
                            MarketingTikTokTests, MetaInsightsTests
Ecorex.Integration.Tests/   MarketingModuleTests, MarketingMetaConnectionTests, MarketingMetaColaTests,
                            MarketingTikTokTests, McpTablerosTests.Marketing
```

Documentacion de uso: `docs/marketing-meta.md`, `docs/marketing-tiktok.md` y la guia del agente IA en
`docs/vault-mcp-marketing/` (MK13 como funciona, MK14 publicar en redes, MK15 leer resultados, MK16 trampas,
MK17 referencia de herramientas).

---

## 3. Modelo de datos

### 3.1 Enums (`Ecorex.Domain/Entities/Marketing.cs`)

```csharp
public enum MarketingAssetKind { Imagen = 1, Video = 2 }
public enum MarketingPostStatus { Idea = 1, EnDesarrollo = 2, Listo = 3, Programado = 4, Publicado = 5, Archivado = 6 }
public enum MarketingChannel { WhatsAppEstado = 1, Facebook = 2, Instagram = 3, LinkedIn = 4, TikTok = 5 }
public enum MarketingPublicationStatus { Programada = 1, Publicando = 2, Publicada = 3, Fallida = 4, Cancelada = 5,
                                         RequiereRevision = 6 }
public enum MarketingPublicationFormat { Feed = 1, Historia = 2, Reel = 3 }
public enum MetaConnectionMode { OAuth = 1, Manual = 2 }
```

En BD los enums se guardan como **texto** (`HasConversion<string>()`): agregar un valor no rompe filas viejas.

### 3.2 Entidades

Todas heredan de `TenantEntity` (Id Guid v7, TenantId, CreatedAt/By, UpdatedAt/By) y quedan bajo el filtro global
por tenant. `ISoftDeletable` = borrado logico. `IVersioned` = concurrencia optimista (`Version`).

| Entidad | Para que | Campos clave |
|---|---|---|
| `MarketingCampaign` | agrupar | Nombre, Objetivo, Color, FechaInicio/Fin |
| `MarketingAsset` | biblioteca | StoredFileId (archivo en el storage), Kind, FileName, MimeType, SizeBytes, Width/Height, Etiquetas, CampaignId |
| `MarketingPost` | la pieza | Titulo, Texto, Hashtags, Enlace, Status, CampaignId, Responsable, FechaObjetivo, Orden, ColorFondo, Version |
| `MarketingPostAsset` | medios de la pieza en orden | PostId, AssetId, Orden |
| `MarketingPublication` | una salida a UN canal | PostId, Channel, WhatsAppLineId / MetaConnectionId / TikTokConnectionId, Formato, OpcionesCanal (json), ScheduledAtUtc, Status, TextoCanal, Intentos, PartesPublicadas, ExternalIds, Permalink, Error, Version |
| `MarketingPublicationView` | quien vio un estado de WhatsApp | PublicationId, ExternalMessageId, ViewerJid, ViewerPhone, VistoAtUtc |
| `MarketingPublicationStats` | cifras FB/IG (1 fila por publicacion) | Vistas, Alcance, MeGusta, Comentarios, Compartidos, Guardados, ActualizadoAtUtc, IntentoAtUtc, Error |
| `MarketingPostEvent` | bitacora de la pieza | PostId, Tipo, Detalle, ActorNombre |
| `MarketingMetaConnection` | una pagina de FB (+ IG vinculado) | PageId, PageName, IgUserId, IgUsername, Mode, AccessTokenEncrypted, OwnAppId/SecretEncrypted, Scopes, PausedAtUtc/Reason, **ritmo**: MaxFeedPorDia=3, MaxHistoriasPorDia=5, MinutosEntre=45, MinutosVariacion=10, HoraInicio=07:00, HoraFin=21:00, RevisarPromesasSalud=true |
| `MarketingTikTokConnection` | una cuenta de TikTok | OpenId, Username, DisplayName, Access/RefreshTokenEncrypted + vencimientos, Scopes, pausa, ritmo (MaxPorDia=3...) |
| `MetaAppConfig` / `TikTokAppConfig` | app de la PLATAFORMA (global, sin tenant) | AppId, AppSecret cifrado, config_id, version, IsEnabled |

Ejemplo de mapeo (`Ecorex.Infrastructure/Persistence/EcorexDbContext.cs`):

```csharp
modelBuilder.Entity<MarketingPublication>(b =>
{
    b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
    b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
    b.Property(x => x.Formato).HasConversion<string>().HasMaxLength(20);
    b.Property(x => x.TextoCanal).HasMaxLength(4000);
    b.Property(x => x.Permalink).HasMaxLength(500);
    b.Property(x => x.OpcionesCanal).HasMaxLength(2000);
    b.Property(x => x.ExternalIds).HasMaxLength(1000);
    b.Property(x => x.Error).HasMaxLength(1000);
    b.Property(x => x.Version).IsConcurrencyToken();          // la cola "toma" con esto
    b.HasIndex(x => new { x.Status, x.ScheduledAtUtc });      // busqueda de vencidas
    b.HasIndex(x => new { x.TenantId, x.PostId });
    b.HasOne(x => x.Post).WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
});
```

### 3.3 Migraciones (en orden, una por ola; existen para PostgreSQL y SQL Server)

| Migracion | Que agrega |
|---|---|
| `AddMarketingEstudio` | campanas, biblioteca, piezas, medios, publicaciones, bitacora |
| `AddMarketingStatusViews` | `marketing_publication_views` (vistas de estados) |
| `AddMarketingMetaChannels` | `meta_app_configs`, `marketing_meta_connections`, columnas de Meta en publicaciones |
| `AddMarketingTikTok` | `tik_tok_app_configs`, `marketing_tik_tok_connections`, columnas de TikTok |
| `AddMarketingPublicationStats` | `marketing_publication_stats` (cifras) |

PostgreSQL: `apps/backend/src/Ecorex.Infrastructure/Persistence/Migrations/202612*_AddMarketing*.cs`
SQL Server: `apps/backend/src/Ecorex.Infrastructure.SqlServer/Migrations/202612*_AddMarketing*.cs`

---

## 4. Ciclo de vida

### 4.1 La pieza

```txt
Idea -> En desarrollo -> Listo  (movimientos manuales, MarketingRules.ValidarMovimiento)
Listo --(programar en un canal)--> Programado      (automatico)
Programado --(todas sus publicaciones salen)--> Publicado   (automatico, MarketingRules.EstadoSegunPublicaciones)
cualquiera -> Archivado (manual)
```

`MarketingRules.Programable(status)` decide desde que estados se puede programar. Una pieza ya Publicada SE PUEDE
programar en otra red: vuelve a Programado y, al salir, otra vez a Publicado.

### 4.2 La publicacion (cola)

```txt
Programada --worker toma (Version)--> Publicando --ok--> Publicada
                                          |--transitorio y < 3 intentos--> Programada (espera 2, 4, 8 min)
                                          |--bloqueante--> Fallida + PAUSA la conexion + aviso a admins
                                          |--duplicado / contenido--> Fallida (sin reintento)
RequiereRevision --aprobar--> Programada      (promesas de salud detectadas al programar)
Publicando > 15 min (servidor reiniciado) --> Fallida, sin reintento automatico (evita duplicar)
```

---

## 5. Contratos clave (`Ecorex.Application/Marketing/MarketingContracts.cs`)

```csharp
public interface IMarketingService
{
    // Campanas
    Task<IReadOnlyList<MarketingCampaignDto>> ListarCampanasAsync(CancellationToken ct = default);
    Task<MarketingResult> GuardarCampanaAsync(GuardarCampanaRequest req, CancellationToken ct = default);
    Task<MarketingResult> EliminarCampanaAsync(Guid id, CancellationToken ct = default);
    // Biblioteca
    Task<IReadOnlyList<MarketingAssetDto>> ListarMediosAsync(string? buscar = null, MarketingAssetKind? kind = null, ...);
    Task<MarketingResult> SubirMedioAsync(Stream content, string fileName, string? contentType, Guid? campaignId, ...);
    Task<MarketingResult> ActualizarMedioAsync(Guid id, string? descripcion, string? etiquetas, Guid? campaignId, ...);
    Task<MarketingResult> EliminarMedioAsync(Guid id, CancellationToken ct = default);
    // Piezas
    Task<IReadOnlyList<MarketingPostCardDto>> TableroAsync(Guid? campaignId = null, string? buscar = null, ...);
    Task<MarketingPostDetailDto?> DetalleAsync(Guid id, CancellationToken ct = default);
    Task<MarketingResult> GuardarPiezaAsync(GuardarPiezaRequest req, CancellationToken ct = default);
    Task<MarketingResult> MoverAsync(Guid id, MarketingPostStatus destino, long version, CancellationToken ct = default);
    Task<MarketingResult> MarcarPublicadaAsync(Guid id, string? nota, CancellationToken ct = default);
    Task<MarketingResult> EliminarPiezaAsync(Guid id, CancellationToken ct = default);
    // Cola
    Task<MarketingResult> ProgramarAsync(ProgramarPublicacionRequest req, CancellationToken ct = default);
    Task<MarketingResult> CancelarPublicacionAsync(Guid publicationId, CancellationToken ct = default);
    Task<MarketingResult> ReintentarPublicacionAsync(Guid publicationId, CancellationToken ct = default);
    Task<MarketingResult> AprobarRevisionAsync(Guid publicationId, CancellationToken ct = default);
    Task<IReadOnlyList<MarketingPublicationDto>> ListarPublicacionesAsync(DateTimeOffset? desdeUtc = null, ...);
    Task<IReadOnlyList<MarketingViewerDto>> ListarVistasAsync(Guid publicationId, CancellationToken ct = default);
    // Opciones
    Task<IReadOnlyList<MarketingLineOptionDto>> LineasEstadoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MarketingUserOptionDto>> UsuariosAsync(CancellationToken ct = default);
    Task<TimeZoneInfo> ZonaAsync(CancellationToken ct = default);
}

public sealed record ProgramarPublicacionRequest(
    Guid PostId, MarketingChannel Channel, Guid? WhatsAppLineId, DateTime? FechaHoraLocal, string? TextoCanal,
    Guid? MetaConnectionId = null, MarketingPublicationFormat? Formato = null,
    Guid? TikTokConnectionId = null, TikTokOpciones? TikTok = null);

public sealed record MarketingResult(bool Ok, string? Error, Guid? Id = null);
```

Convenciones que conviene copiar:
- Los servicios **no lanzan** por reglas de negocio: devuelven `MarketingResult(Ok, Error)` con un mensaje para
  la persona. Solo lanzan por bugs.
- `FechaHoraLocal` llega en la **zona del tenant**; el servicio la pasa a UTC (`ZonaAsync`). En BD todo es UTC.
- Editar o mover exige la `version` leida: si otro la cambio, se responde "alguien la cambio, recarga".

---

## 6. El patron de canal (lo mas importante para replicar)

La cola no sabe de redes. Cada red es una implementacion de `IMarketingChannelPublisher`:

```csharp
public interface IMarketingChannelPublisher
{
    MarketingChannel Channel { get; }
    Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest request, CancellationToken ct = default);
}

public sealed record MarketingPublishItem(MarketingAssetKind Kind, Guid FileId, string FileName, string? MimeType, long SizeBytes);

public sealed record MarketingPublishRequest(
    Guid PublicationId, MarketingChannel Channel, Guid? WhatsAppLineId, string Texto, string? ColorFondo,
    IReadOnlyList<MarketingPublishItem> Medios, int PartesYaPublicadas,
    Guid? MetaConnectionId = null, MarketingPublicationFormat? Formato = null, bool Simular = false,
    Guid? TikTokConnectionId = null, string? OpcionesCanal = null);

public sealed record MarketingPublishResult(bool Ok, int PartesPublicadas, IReadOnlyList<string> ExternalIds, string? Error,
    string? Permalink = null, PublishErrorKind? ErrorKind = null, string? Detalle = null);
```

Registro (`Ecorex.Application/DependencyInjection.cs`): varios publicadores bajo la misma interfaz; la cola elige
por `Channel`.

```csharp
services.AddScoped<Marketing.IMarketingService, Marketing.MarketingService>();
services.AddScoped<Marketing.IMetaConnectionService, Marketing.MetaConnectionService>();
services.AddScoped<Marketing.ITikTokConnectionService, Marketing.TikTokConnectionService>();
services.AddScoped<Marketing.IMarketingPublishService, Marketing.MarketingPublishService>();
services.AddScoped<Marketing.IMarketingInsightsService, Marketing.MarketingInsightsService>();
services.AddScoped<Marketing.IMarketingStatusViewRecorder, Marketing.MarketingStatusViewRecorder>();
services.AddScoped<Marketing.IMarketingChannelPublisher, Marketing.WhatsAppStatusPublisher>();
services.AddScoped<Marketing.IMarketingChannelPublisher, Marketing.FacebookPagePublisher>();
services.AddScoped<Marketing.IMarketingChannelPublisher, Marketing.InstagramPublisher>();
services.AddScoped<Marketing.IMarketingChannelPublisher, Marketing.TikTokPublisher>();
```

Reglas que todo publicador debe cumplir:

1. **Reanudable por partes**: si una pieza tiene 3 historias y fallo la 2, `PartesYaPublicadas = 1` y el
   publicador continua desde la 2. Devuelve el total de partes hechas y los ids externos nuevos.
2. **No lanza**: traduce el error del proveedor a `Error` + `ErrorKind` (la cola decide reintentar o pausar).
3. **Simulacro**: con `Simular = true` arma las llamadas (sin token) y las devuelve en `Detalle` sin enviar.
4. **Medios por URL publica**: los canales descargan el archivo desde nuestro dominio (seccion 9).

Esqueleto para un canal nuevo. Es un EJEMPLO: LinkedIn solo tiene el valor en el enum; sus clases no existen y hay que
agregar `LinkedInConnectionId` a `MarketingPublication` y a `MarketingPublishRequest` (como se hizo con TikTok):

```csharp
public sealed class LinkedInPublisher : IMarketingChannelPublisher
{
    private readonly ILinkedInConnectionService _conns;
    private readonly ILinkedInApiClient _api;
    private readonly INotifyLinkBuilder _links;

    public MarketingChannel Channel => MarketingChannel.LinkedIn;

    public async Task<MarketingPublishResult> PublishAsync(MarketingPublishRequest req, CancellationToken ct = default)
    {
        var (canal, error) = await _conns.ResolverAsync(req.LinkedInConnectionId!.Value, ct);   // token descifrado
        if (canal is null) { return Falla(req, error, PublishErrorKind.Bloqueante); }

        var ids = new List<string>();
        for (var i = req.PartesYaPublicadas; i < Math.Max(1, req.Medios.Count); i++)
        {
            var url = _links.ToAbsoluteUrl(MarketingService.PublicMediaPath(req.Medios[i].FileId, req.Medios[i].FileName));
            if (req.Simular) { ids.Add("sim-" + i); continue; }
            var r = await _api.SendAsync(/* POST con url + texto */, ct);
            if (!r.Ok) { return new(false, i, ids, r.Mensaje, ErrorKind: LinkedInErrorPolicy.Clasificar(r)); }
            ids.Add(r.Id!);
        }
        return new MarketingPublishResult(true, Math.Max(1, req.Medios.Count), ids, null, Permalink: /* ... */);
    }
}
```

Despues: validaciones del canal en `MarketingRules.ValidarParaCanal`, la etiqueta en `MarketingRules.Etiqueta`,
`MarketingRules.CanalDisponible`, el selector en `MarketingPage.razor` y el `canal` en las herramientas MCP.

---

## 7. La cola y el worker

### 7.1 Worker (`Ecorex.SuperAdmin/RealTime/MarketingPublishWorker.cs`)

Cada minuto: primero pide los tenants con trabajo (consulta global, solo ids) y luego procesa cada tenant en su
propio scope con el tenant "ambiente", para que el filtro global por tenant aplique:

```csharp
private async Task RunCycleAsync(CancellationToken ct)
{
    var nowUtc = _timeProvider.GetUtcNow();
    IReadOnlyList<Guid> tenants;
    await using (var scope = _scopeFactory.CreateAsyncScope())
    {
        tenants = await scope.ServiceProvider.GetRequiredService<IMarketingPublishService>()
            .FindTenantsWithDueAsync(nowUtc, ct);
    }
    foreach (var tenantId in tenants)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            using (AmbientTenantContext.Begin(tenantId))
            {
                await scope.ServiceProvider.GetRequiredService<IMarketingPublishService>()
                    .PublishDueForTenantAsync(nowUtc, ct);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Fallo la publicacion de marketing del tenant {TenantId}.", tenantId);
        }
    }
}
```

Cada 5 ciclos corre igual `IMarketingInsightsService` (cifras). Registro: `builder.Services.AddHostedService<...MarketingPublishWorker>()`
en `Ecorex.SuperAdmin/Program.cs`.

### 7.2 Tomar y publicar (`MarketingPublishService.ProcesarAsync`)

```csharp
// 1) Antes: conexion pausada -> no se toma. Ritmo -> MetaPacing.SiguienteHueco reprograma (no falla).
// 2) Tomar con concurrencia optimista: si otro ciclo la tomo, SaveChanges lanza y se sale.
pub.Status = MarketingPublicationStatus.Publicando;
pub.Intentos++;
pub.UltimoIntentoAtUtc = _clock.GetUtcNow();
try { await _db.SaveChangesAsync(ct); }
catch (DbUpdateConcurrencyException) { return false; }

// 3) Componer, validar y elegir el publicador por canal.
var medios = await MediosAsync(post.Id, ct);
var texto = MarketingRules.ComponerTexto(pub.TextoCanal ?? post.Texto, post.Hashtags, post.Enlace);
var error = MarketingRules.ValidarParaCanal(pub.Channel, pub.Formato, texto, medios);
var publisher = _publishers.FirstOrDefault(p => p.Channel == pub.Channel);
var result = await publisher.PublishAsync(new MarketingPublishRequest(pub.Id, pub.Channel, pub.WhatsAppLineId, texto,
    post.ColorFondo, medios, pub.PartesPublicadas, pub.MetaConnectionId, pub.Formato,
    TikTokConnectionId: pub.TikTokConnectionId, OpcionesCanal: pub.OpcionesCanal), ct);

// 4) Resultado: Publicada | reintento (Transitorio, max 3, espera 2^n min) | Fallida (+ pausa si Bloqueante)
//    y RecalcularPiezaAsync mueve la pieza (Programado/Publicado) y escribe la bitacora.
```

### 7.3 Ritmo humano (`MetaPacing.cs`, puro y probado)

```csharp
public static DateTimeOffset? SiguienteHueco(DateTimeOffset nowUtc, TimeZoneInfo tz, Ajustes a, MarketingChannel canal,
    MarketingPublicationFormat formato, IReadOnlyList<Hecha> hechas, Func<int, int> random)
```

Itera hasta encontrar una hora que cumpla: separacion minima con la ultima publicacion de esa cuenta (+ variacion
al azar), franja `HoraInicio-HoraFin` en la zona del tenant, y tope diario por formato (muro / historias). La cola
REPROGRAMA y deja en la bitacora "reprogramada por ritmo".

### 7.4 Errores (`MetaErrorPolicy.cs`)

```csharp
public static PublishErrorKind Clasificar(int? code, int? subcode, int httpStatus)
{
    if (code is null)   // red, timeout, 5xx o 429 -> transitorio; 4xx sin cuerpo -> contenido
        return httpStatus == 0 || httpStatus >= 500 || httpStatus == 429 ? PublishErrorKind.Transitorio : PublishErrorKind.Contenido;
    var c = code.Value;
    if (c == 506) return PublishErrorKind.Duplicado;
    if (c is 368 or 190 or 102 or 10 || c is >= 200 and <= 299) return PublishErrorKind.Bloqueante;  // pausa la cuenta
    if (Transitorios.Contains(c)) return PublishErrorKind.Transitorio;   // 1, 2, 4, 17, 32, 341, 613, 9007, 8000x
    return PublishErrorKind.Contenido;
}
```

`TikTokErrorPolicy` (en `TikTokContracts.cs`) hace lo mismo con los codigos de TikTok.

### 7.5 Promesas de salud (`MarketingRules.DetectarPromesasSalud`)

Al programar en una red con `RevisarPromesasSalud = true`, si el texto dice "curar", "sanar", "bajar X kilos",
"resultados garantizados", "antes y despues"... la publicacion queda en `RequiereRevision` y una persona la aprueba
(`AprobarRevisionAsync`) o la cancela.

---

## 8. Canales

### 8.1 Estado de WhatsApp (`WhatsAppStatusPublisher.cs`)

- Usa la linea Evolution del tenant: `POST /message/sendStatus/{instance}` (via `IWhatsAppConnectorService.EvolutionCallAsync`).
- Evolution DESCARGA el medio por URL (un data: base64 no funciona): se manda la URL publica `/mk/...`.
- Audiencia (`WhatsAppStatusAudience`): lista de JIDs a quienes se muestra el estado.
- Cada medio es una parte (varias historias seguidas).
- **Vistas**: el webhook `POST /webhooks/evolution` (`Ecorex.SuperAdmin/Program.cs`) detecta los acuses de los
  estados propios (`EvolutionWebhookParser.ParseStatusView`) y llama a
  `IMarketingStatusViewRecorder.RegistrarAsync(lineId, messageId, viewerJid, vistoAt)`, que guarda una fila en
  `MarketingPublicationView` (sin duplicar). Requiere un Evolution que emita esos acuses (ADR-0219).

### 8.2 Meta: Facebook e Instagram

Cliente HTTP (`Ecorex.Application/Marketing/MetaGraph.cs` + `Ecorex.Infrastructure/Meta/MetaGraphClient.cs`):

```csharp
public sealed record MetaCreds(string AccessToken, string? AppSecret);
public sealed record MetaRequest(string Method, string Path, IReadOnlyDictionary<string, string>? Fields = null,
    MetaCreds? Creds = null, IReadOnlyDictionary<string, string>? Headers = null, MetaFilePart? File = null);
public interface IMetaGraphClient { Task<MetaResult> SendAsync(MetaRequest request, CancellationToken ct = default); }

// appsecret_proof en cada llamada cuando hay App Secret
public static string AppSecretProof(string accessToken, string appSecret)
{
    var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), Encoding.UTF8.GetBytes(accessToken));
    return Convert.ToHexString(hash).ToLowerInvariant();
}
```

`MetaGraphClient` no lanza (devuelve `MetaResult` con codigo y mensaje de Meta), aplica timeout por llamada y tiene
traza opcional `ECOREX_META_TRACE=1` con token y proof REDACTADOS. Se registra con
`services.AddHttpClient<IMetaGraphClient, Meta.MetaGraphClient>(...)` en `Ecorex.Infrastructure/DependencyInjection.cs`.

`MetaPasos` (`MetaPublishing.cs`) envuelve cada llamada: en simulacro la anota y responde ids `sim-N`, asi el mismo
codigo del publicador sirve para simular y para publicar.

Llamadas que hace `FacebookPagePublisher` (Graph API v27):

| Caso | Llamada |
|---|---|
| Solo texto / enlace | `POST {page}/feed` (message) |
| 1 foto | `POST {page}/photos` (url + caption) |
| Varias fotos | `POST {page}/photos` con `published=false` por cada una, luego `POST {page}/feed` con `attached_media[i]={"media_fbid":"..."}` |
| 1 video | `POST {page}/videos` (file_url + description) |
| Historia foto | `POST {page}/photos` (published=false) y `POST {page}/photo_stories` (photo_id) |
| Historia video | `POST {page}/video_stories` start -> subida a rupload (header file_url) -> finish |
| Despues | `GET {post}?fields=permalink_url` |

`InstagramPublisher`: siempre contenedor + publicar.

| Caso | Llamada |
|---|---|
| Imagen | `POST {ig}/media` (image_url, caption) -> `POST {ig}/media_publish` (creation_id) |
| Video o Reel | `media_type=REELS`, video_url, `share_to_feed=true`; sondea `status_code` hasta FINISHED |
| Carrusel 2-20 | un hijo por medio (`is_carousel_item=true`) y luego `media_type=CAROUSEL` con `children` |
| Historia | `media_type=STORIES`, una por medio |
| Antes / despues | cupo `content_publishing_limit` (24 h) / `permalink` |

Instagram solo acepta JPEG (8 MB); Facebook fotos hasta 4 MB. Esas reglas viven en `MarketingRules.ValidarParaCanal`.

### 8.3 Conexion de una empresa a Meta (`MetaConnectionService.cs` + `MarketingEndpoints.cs`)

- **Boton "Conectar con Facebook"**: `GET /marketing/meta/conectar` firma un `state` con DataProtection (10 min)
  que lleva tenant + usuario + nonce, y pone el nonce en una cookie HttpOnly. `GET /marketing/meta/callback` valida
  state + cookie + sesion, canjea el code por token largo y deja las paginas candidatas EN MEMORIA bajo el nonce
  (los tokens nunca van en la URL). La persona elige paginas y se guardan cifradas.

```csharp
app.MapGet(MetaConnectPath, async (HttpContext http, IMetaConnectionService svc, ITenantContext tenant,
    IDataProtectionProvider dp, CancellationToken ct) =>
{
    if (tenant.TenantId is not Guid tenantId || tenant.UserId is not Guid userId)
        return Results.Redirect(ConexionesUrl(error: "No hay empresa activa."));
    var nonce = Guid.NewGuid().ToString("N");
    var state = Protector(dp).Protect($"{tenantId:N}.{userId:N}.{nonce}", MetaStateLifetime);
    var url = await svc.UrlAutorizacionAsync(MetaRedirectUri(http), state, ct);
    if (url is null) return Results.Redirect(ConexionesUrl(error: "La conexion con Facebook no esta habilitada..."));
    http.Response.Cookies.Append(MetaNonceCookie, nonce, new CookieOptions
        { HttpOnly = true, SameSite = SameSiteMode.Lax, Secure = http.Request.IsHttps, MaxAge = MetaStateLifetime,
          Path = "/marketing/meta" });
    return Results.Redirect(url);
}).RequireAuthorization(EditPolicy);
```

- **Token manual** (respaldo): Page ID + token (+ App propia opcional); se valida contra Meta y se guarda cifrado.
- **Diagnostico**: token valido y vencimiento, permisos de publicar, de Instagram y de cifras, IG vinculado, cupo.
- **Prueba oculta**: sube una foto `published=false` y la borra. No publica nada visible.
- **Pausar / Reanudar / Ritmo / Desconectar** (soft-delete).
- `ResolverAsync(id)` es lo unico que entrega el token descifrado, y solo a los publicadores.

Permisos que pide la app: `pages_show_list, pages_read_engagement, pages_manage_posts, instagram_basic,
instagram_content_publish, business_management` + para cifras `read_insights, pages_read_user_content,
instagram_manage_insights`. Sin los de cifras se publica igual y el diagnostico avisa.

### 8.4 Cifras de FB/IG (`MarketingInsightsService.cs`)

- Que pide: Instagram `views,reach,shares,saved` + `like_count,comments_count`; Facebook
  `post_media_view, post_total_media_view_unique` + reactions/comments/shares (`post_impressions*` ya no existe).
- Cada cuanto, segun la edad: hasta 2 dias cada 30 min; hasta 7 dias cada 6 h; hasta 30 dias diario. Maximo 50
  por corrida. Boton "Actualizar" = `RefreshNowAsync` (no repite lo consultado hace menos de 1 minuto).
- Si una cifra falla se conserva la ultima conocida y se guarda el motivo en `Error`. Nunca pausa la pagina.
- Limites de Meta: hasta 48 h de demora; Facebook solo da vistas a paginas con 100+ me gusta; historias de IG solo
  24 h y con 5+ espectadores. Meta NO dice quien vio (a diferencia de WhatsApp).

### 8.5 TikTok (`TikTokPublisher.cs`, `TikTokConnectionService.cs`)

- OAuth con refresh token (acceso corto, se renueva solo). Rutas `/marketing/tiktok/conectar` y `/callback`.
- Antes de publicar: `creator_info` (TikTok lo exige; limita privacidad y duracion).
- Video: `PULL_FROM_URL` desde `/mk/`; directo (`/video/init` + post_info) o borrador (`/inbox/video/init`).
- Fotos (1-35, JPEG/WebP): `/content/init` con `DIRECT_POST` o `MEDIA_UPLOAD`.
- Sondea `/status/fetch` hasta PUBLISH_COMPLETE / SEND_TO_USER_INBOX / FAILED.
- Hasta que TikTok audite la app, solo se publica en privado (`AppAuditadaAsync`). Hay que verificar el prefijo
  de URL `/mk/` del dominio en la consola de TikTok.

---

## 9. Medios: privados para la app, publicos para las redes

En `Ecorex.SuperAdmin/Endpoints/MarketingEndpoints.cs`:

```csharp
// Con sesion (ver en la app, con rangos para video)
app.MapGet("/marketing/medio/{fileId:guid}", ...).RequireAuthorization(ViewPolicy);

// PUBLICA y no adivinable: la descargan Evolution, Meta y TikTok al publicar
app.MapMethods("/mk/{name}", new[] { HttpMethods.Get, HttpMethods.Head }, async (string name, HttpContext http,
    IFileStorageService files, CancellationToken ct) =>
{
    var stem = Path.GetFileNameWithoutExtension(name ?? string.Empty);
    if (stem.Length != 32 || !Guid.TryParseExact(stem, "N", out var fileId)) return Results.NotFound();
    var file = await files.OpenReadPublicAsync(fileId, MarketingRules.FileModule, ct);   // solo modulo "marketing"
    if (file is null) return Results.NotFound();
    http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
    http.Response.Headers["X-Content-Type-Options"] = "nosniff";
    return Results.File(file.Content, file.ContentType, enableRangeProcessing: true);
}).AllowAnonymous();
```

`MarketingService.PublicMediaPath(fileId, fileName)` = `/mk/{fileId:N}{ext}`; `INotifyLinkBuilder.ToAbsoluteUrl` lo
vuelve absoluto con el dominio publico. La extension importa: Meta e Instagram deciden el tipo por ella.
`WhatsAppStatusPublisher.ValidarUrlPublica` rechaza URLs que no sean https publicas (localhost no sirve: en
desarrollo hace falta un tunel).

---

## 10. Interfaz (Blazor) y permisos

- Politicas (`MarketingEndpoints`): `Perm:marketing:View`, `Perm:marketing:Create`, `Perm:marketing:Edit`,
  `Perm:marketing:Delete`. La pagina usa View; conectar cuentas exige Edit.
- `/marketing` (`MarketingPage.razor`, ~1900 lineas): pestanas **Piezas** (Kanban con arrastre), **Biblioteca**
  (subida, filtros), **Calendario**, **Campanas**, **Publicaciones** (cola con estado, cifras, "Ver en Facebook",
  Aprobar/Cancelar/Reintentar, boton Actualizar) y **Conexiones** (`MarketingConexiones.razor` +
  `MarketingConexionesTikTok.razor`). Editor de pieza con bloque "Publicar": canal, cuenta, formato, fecha y hora,
  texto por canal, Simular.
- `/meta-app` y `/tiktok-app`: solo operador de la plataforma (policy `PlatformOperator`). Ahi se cargan App ID,
  App Secret (campo password: vacio = conservar) y config_id. Se audita.
- Menu: `DatabaseSeeder.EnsureMarketingMenuItemAsync` (`Ecorex.Infrastructure/Persistence/DatabaseSeeder.cs`).
- Estilos: `Ecorex.SuperAdmin/wwwroot/marketing.css` (clases `mk-*`).
- Patron Blazor usado: los servicios se piden con `IServiceScopeFactory` por operacion (contexto EF de vida corta),
  no un DbContext largo en el circuito.

---

## 11. Herramientas MCP para agentes de IA

`Ecorex.Application/Mcp/TableroMcpToolset.MarketingEstudio.cs` (cada herramienta es un `AiToolSpec` con nombre,
descripcion y JSON Schema, y su manejador llama a los mismos servicios de la seccion 5):

- Lectura: `estudio_tablero`, `estudio_pieza`, `estudio_biblioteca`, `estudio_campanas`, `estudio_publicaciones`,
  `estudio_opciones`, `estudio_conexiones`, `estudio_simular`, `estudio_resultados`, `estudio_vistas`.
- Escritura: `estudio_guardar_campana`, `estudio_eliminar_campana`, `estudio_subir_medio`,
  `estudio_actualizar_medio`, `estudio_eliminar_medio`, `estudio_guardar_pieza`, `estudio_mover_pieza`,
  `estudio_marcar_publicada`, `estudio_eliminar_pieza`, `estudio_programar`, `estudio_aprobar_revision`,
  `estudio_cancelar_publicacion`, `estudio_reintentar_publicacion`.

Ejemplo de definicion:

```csharp
new("estudio_pieza",
    "Detalle de una pieza: texto, hashtags, enlace, color de fondo, medios en orden, cola de publicaciones y " +
    "bitacora. Trae 'version' (necesaria para editar o mover sin chocar con otro cambio).",
    Obj(EstPieza, "pieza")),
```

La guia que el agente lee esta en `docs/vault-mcp-marketing/` (empezar por `00 - LEEME PRIMERO.md`).

---

## 12. Pruebas que conviene replicar

- **Reglas puras** (rapidas, sin BD): limites por canal y formato, movimientos de estado, componer texto y
  hashtags, promesas de salud, `MetaPacing` (franja, tope diario, separacion, cruce de medianoche en la zona del
  tenant), `MetaErrorPolicy` (cada codigo), lectura de cifras (`MetaInsights`).
- **Publicadores con un cliente falso**: un `FakeGraph : IMetaGraphClient` que responde por ruta y guarda las
  peticiones; se afirma la secuencia exacta de llamadas (ver `MarketingMetaPublishTests.cs`).
- **Integracion con BD real** (`MarketingMetaColaTests.cs`): la cola toma una sola vez, un 190 pausa toda la
  conexion, un transitorio reprograma y falla al tercer intento, el ritmo reprograma, el 506 no reintenta, se
  guarda el permalink, las cifras se guardan y otra empresa no las ve.
- **Aislamiento por tenant**: toda consulta del worker que no sea "dame los tenants con trabajo" corre dentro de
  `AmbientTenantContext.Begin(tenantId)`.

---

## 13. Configuracion externa (no es codigo)

1. **App de Meta** de la plataforma (Facebook Login for Business): casos de uso de Paginas e Instagram con los
   9 permisos; configuracion de inicio de sesion (config_id); URI de retorno
   `https://{dominio}/marketing/meta/callback`. En modo Desarrollo solo funciona con cuentas que tengan rol en la
   app; para clientes externos hace falta App Review + verificacion del negocio (semanas).
2. **App de TikTok**: Login Kit + Content Posting, URI de retorno `/marketing/tiktok/callback`, verificacion del
   prefijo `https://{dominio}/mk/`. Sin auditoria solo publica en privado.
3. **Evolution** (WhatsApp) con webhook a `/webhooks/evolution` para estados y vistas.
4. **Dominio publico https** para `/mk/` (las redes descargan desde ahi).
5. Secretos (App Secret, tokens) solo cifrados en BD (DataProtection / `ISecretProtector`), nunca en el repo, ni
   en logs, ni en chat.

Pasos operativos: `docs/marketing-meta.md` y `docs/marketing-tiktok.md`.

---

## 14. Orden recomendado para construirlo en otro sistema

1. **Dominio + migracion base**: enums, campana, medio, pieza, medios de la pieza, publicacion, bitacora.
2. **Biblioteca** sobre el storage existente + endpoint privado y `/mk/` publico.
3. **Piezas y Kanban** con concurrencia optimista y bitacora.
4. **Cola + worker** con UN canal facil (estado de WhatsApp o un canal falso), `IMarketingChannelPublisher`,
   reanudacion por partes y "Publicando colgada -> Fallida".
5. **Conexiones Meta** (token manual primero, OAuth despues), diagnostico y prueba oculta.
6. **Facebook**, luego **Instagram** (contenedores + sondeo), con ritmo, politica de errores, pausa y revision de
   salud. Simulacro desde el principio: permite probar sin publicar.
7. **Cifras** (FB/IG) y **vistas** (WhatsApp).
8. **TikTok**.
9. **MCP** para agentes y su guia.

---

## 15. Trampas conocidas (aprendidas en produccion)

- Las redes descargan los medios: si la URL no es https publica o la extension no coincide con el tipo, fallan con
  mensajes confusos.
- Instagram: solo JPEG. Un PNG se rechaza (falta conversion automatica).
- Nunca reintentar automatico una publicacion que quedo "Publicando" tras un reinicio: puede duplicar el post.
- Un error de cifras (permiso faltante, pagina chica) jamas debe pausar la publicacion.
- Un permiso nuevo de Meta se agrega en el caso de uso de la app y, ademas, donde se pide: si hay `config_id` cargado, en
  esa configuracion de inicio de sesion; si no hay, en la constante `Scopes` de `MetaConnectionService`. Despues cada
  empresa debe reconectar su pagina. Para sumar paginas nuevas, en la ventana de Facebook usar "Editar configuracion".
- Meta en modo Desarrollo: lo publicado puede no ser visible para quien no tenga rol en la app.
- No publicar dos veces a la misma pagina en menos de 45 min (ritmo): Meta castiga patrones de bot.
- El aviso a la MISMA linea que publica (self-send) en WhatsApp no llega.
- Fechas: guardar UTC, mostrar y recibir en la zona del tenant.
