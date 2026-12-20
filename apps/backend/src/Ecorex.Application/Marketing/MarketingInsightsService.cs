using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Cifras de lo publicado en Facebook e Instagram (ADR-0227) y en TikTok (ADR-0255): vistas, alcance, me gusta,
/// comentarios, compartidos y guardados. Las redes solo dan totales, nunca quien vio. Las refresca el worker de
/// marketing y el boton "Actualizar".
/// </summary>
public interface IMarketingInsightsService
{
    /// <summary>Barrido de PLATAFORMA (sin tenant): empresas con cifras por refrescar. Solo ids.</summary>
    Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default);

    /// <summary>Refresca lo que toca en la empresa activa. Devuelve cuantas publicaciones consulto.</summary>
    Task<int> RefreshDueForTenantAsync(DateTimeOffset nowUtc, CancellationToken ct = default);

    /// <summary>Refresco pedido por el usuario: todo lo del ultimo mes, salvo lo consultado hace menos de un minuto.</summary>
    Task<int> RefreshNowAsync(CancellationToken ct = default);
}

/// <summary>Cifras leidas de Meta en una consulta; null = Meta no la dio.</summary>
public sealed record MetaCifras(long? Vistas = null, long? Alcance = null, long? MeGusta = null, long? Comentarios = null,
    long? Compartidos = null, long? Guardados = null, string? Error = null)
{
    /// <summary>Suma de las partes (varias historias de una misma publicacion).</summary>
    public MetaCifras Mas(MetaCifras o) => new(Suma(Vistas, o.Vistas), Suma(Alcance, o.Alcance), Suma(MeGusta, o.MeGusta),
        Suma(Comentarios, o.Comentarios), Suma(Compartidos, o.Compartidos), Suma(Guardados, o.Guardados), Error ?? o.Error);

    private static long? Suma(long? a, long? b) => a is null ? b : b is null ? a : a + b;
}

public sealed class MarketingInsightsService : IMarketingInsightsService
{
    /// <summary>Despues de un mes las cifras casi no cambian: se dejan de consultar.</summary>
    public static readonly TimeSpan Ventana = TimeSpan.FromDays(30);

    private static readonly TimeSpan MinimoManual = TimeSpan.FromMinutes(1);
    private const int BatchCap = 50;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IMetaConnectionService _conexiones;
    private readonly IMetaGraphClient _graph;
    private readonly TimeProvider _clock;
    private readonly ITikTokConnectionService? _tiktok;
    private readonly ITikTokApiClient? _tiktokApi;

    public MarketingInsightsService(IApplicationDbContext db, ITenantContext tenant, IMetaConnectionService conexiones,
        IMetaGraphClient graph, TimeProvider clock, ITikTokConnectionService? tiktok = null, ITikTokApiClient? tiktokApi = null)
    {
        _db = db;
        _tenant = tenant;
        _conexiones = conexiones;
        _graph = graph;
        _clock = clock;
        _tiktok = tiktok;
        _tiktokApi = tiktokApi;
    }

    public async Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
        => await Pendientes(_db.MarketingPublications.IgnoreQueryFilters().AsNoTracking(), _db.MarketingPublicationStats.IgnoreQueryFilters(), nowUtc)
            .Select(x => x.TenantId).Distinct().ToListAsync(ct);

    public async Task<int> RefreshDueForTenantAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return 0; }
        var ids = await Pendientes(_db.MarketingPublications.AsNoTracking(), _db.MarketingPublicationStats, nowUtc)
            .OrderByDescending(x => x.PublicadaAtUtc).Select(x => x.Id).Take(BatchCap).ToListAsync(ct);
        return await RefrescarAsync(ids, ct);
    }

    public async Task<int> RefreshNowAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return 0; }
        var ahora = _clock.GetUtcNow();
        var corte = ahora - MinimoManual;
        var ids = await Consultables(_db.MarketingPublications.AsNoTracking(), ahora)
            .Where(x => !_db.MarketingPublicationStats.Any(s => s.PublicationId == x.Id && s.IntentoAtUtc > corte))
            .OrderByDescending(x => x.PublicadaAtUtc).Select(x => x.Id).Take(BatchCap).ToListAsync(ct);
        return await RefrescarAsync(ids, ct);
    }

    /// <summary>
    /// Publicadas en Facebook/Instagram/TikTok dentro de la ventana. Las historias de Instagram solo dan cifras 24 horas
    /// y las de Facebook no se consultan.
    /// </summary>
    private static IQueryable<MarketingPublication> Consultables(IQueryable<MarketingPublication> q, DateTimeOffset ahora)
    {
        var desde = ahora - Ventana;
        var dia = ahora.AddHours(-24);
        return q.Where(x => x.Status == MarketingPublicationStatus.Publicada && x.ExternalIds != null && x.PublicadaAtUtc >= desde
            && ((x.MetaConnectionId != null
                    && (x.Channel == MarketingChannel.Facebook || x.Channel == MarketingChannel.Instagram)
                    && (x.Formato == null || x.Formato != MarketingPublicationFormat.Historia
                        || (x.Channel == MarketingChannel.Instagram && x.PublicadaAtUtc >= dia)))
                || (x.Channel == MarketingChannel.TikTok && x.TikTokConnectionId != null)));
    }

    /// <summary>Cada cuanto se vuelve a consultar segun la edad: 2 dias cada 30 min, una semana cada 6 h, luego diario.</summary>
    private static IQueryable<MarketingPublication> Pendientes(IQueryable<MarketingPublication> q, IQueryable<MarketingPublicationStats> stats,
        DateTimeOffset ahora)
    {
        var dosDias = ahora.AddDays(-2);
        var semana = ahora.AddDays(-7);
        var corte30m = ahora.AddMinutes(-30);
        var corte6h = ahora.AddHours(-6);
        var corte24h = ahora.AddHours(-24);
        return Consultables(q, ahora).Where(x => !stats.Any(s => s.PublicationId == x.Id
            && ((x.PublicadaAtUtc >= dosDias && s.IntentoAtUtc > corte30m)
                || (x.PublicadaAtUtc < dosDias && x.PublicadaAtUtc >= semana && s.IntentoAtUtc > corte6h)
                || (x.PublicadaAtUtc < semana && s.IntentoAtUtc > corte24h))));
    }

    private async Task<int> RefrescarAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var canales = new Dictionary<Guid, (MetaCanal? Canal, string? Error)>();
        var cuentasTt = new Dictionary<Guid, (TikTokCanal? Canal, string? Error)>();
        var n = 0;
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            var pub = await _db.MarketingPublications.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            if (pub?.Channel == MarketingChannel.TikTok)
            {
                if (_tiktok is null || _tiktokApi is null || pub.TikTokConnectionId is not Guid ttId || pub.ExternalIds is null) { continue; }
                if (!cuentasTt.TryGetValue(ttId, out var cuenta))
                {
                    cuenta = await _tiktok.ResolverAsync(ttId, ct);
                    cuentasTt[ttId] = cuenta;
                }
                var cifrasTt = cuenta.Canal is null ? new MetaCifras(Error: cuenta.Error) : await TikTokAsync(pub, cuenta.Canal, ct);
                await GuardarAsync(pub, cifrasTt, ct);
                n++;
                continue;
            }
            if (pub?.MetaConnectionId is not Guid connId || pub.ExternalIds is null) { continue; }
            if (!canales.TryGetValue(connId, out var canal))
            {
                canal = await _conexiones.ResolverAsync(connId, ct);
                canales[connId] = canal;
            }
            var cifras = canal.Canal is null ? new MetaCifras(Error: canal.Error) : await LeerAsync(pub, canal.Canal, ct);
            await GuardarAsync(pub, cifras, ct);
            n++;
        }
        return n;
    }

    private async Task GuardarAsync(MarketingPublication pub, MetaCifras c, CancellationToken ct)
    {
        var ahora = _clock.GetUtcNow();
        var s = await _db.MarketingPublicationStats.FirstOrDefaultAsync(x => x.PublicationId == pub.Id, ct);
        if (s is null)
        {
            s = new MarketingPublicationStats { TenantId = pub.TenantId, PublicationId = pub.Id };
            _db.MarketingPublicationStats.Add(s);
        }
        // Lo que Meta no dio esta vez conserva el ultimo valor conocido.
        s.Vistas = c.Vistas ?? s.Vistas;
        s.Alcance = c.Alcance ?? s.Alcance;
        s.MeGusta = c.MeGusta ?? s.MeGusta;
        s.Comentarios = c.Comentarios ?? s.Comentarios;
        s.Compartidos = c.Compartidos ?? s.Compartidos;
        s.Guardados = c.Guardados ?? s.Guardados;
        s.IntentoAtUtc = ahora;
        if (c with { Error = null } != new MetaCifras()) { s.ActualizadoAtUtc = ahora; }
        s.Error = MarketingService.Clip(c.Error, 500);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // El worker y el boton coincidieron en la primera consulta: gana la que ya quedo guardada.
            _db.MarketingPublicationStats.Entry(s).State = EntityState.Detached;
        }
    }

    // ------------------------------------------------------------------ lectura en Meta

    private async Task<MetaCifras> LeerAsync(MarketingPublication pub, MetaCanal canal, CancellationToken ct)
    {
        var total = new MetaCifras();
        foreach (var id in pub.ExternalIds!.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            total = total.Mas(pub.Channel == MarketingChannel.Instagram
                ? await InstagramAsync(id, pub.Formato == MarketingPublicationFormat.Historia, canal, ct)
                : await FacebookAsync(id, canal, ct));
        }
        return total;
    }

    private async Task<MetaCifras> InstagramAsync(string id, bool historia, MetaCanal canal, CancellationToken ct)
    {
        var basico = await GetAsync(canal, id, "fields", "like_count,comments_count", ct);
        var insights = await GetAsync(canal, $"{id}/insights", "metric", historia ? "views,reach,shares" : "views,reach,shares,saved", ct);
        return new MetaCifras(
            Vistas: MetaInsights.Metrica(insights, "views"),
            Alcance: MetaInsights.Metrica(insights, "reach"),
            MeGusta: MetaInsights.Numero(basico, "like_count"),
            Comentarios: MetaInsights.Numero(basico, "comments_count"),
            Compartidos: MetaInsights.Metrica(insights, "shares"),
            Guardados: MetaInsights.Metrica(insights, "saved"),
            Error: MetaInsights.Explicar(basico, "instagram_basic") ?? MetaInsights.Explicar(insights, "instagram_manage_insights"));
    }

    private async Task<MetaCifras> FacebookAsync(string id, MetaCanal canal, CancellationToken ct)
    {
        // Los videos devuelven el id del video; las cifras son de la publicacion (pagina_publicacion).
        if (!id.Contains('_'))
        {
            var nodo = await GetAsync(canal, id, "fields", "post_id", ct);
            var post = nodo.Ok ? nodo.Str("post_id") : null;
            if (!string.IsNullOrWhiteSpace(post)) { id = post.Contains('_') ? post : $"{canal.Conexion.PageId}_{post}"; }
        }
        var basico = await GetAsync(canal, id, "fields", "reactions.limit(0).summary(total_count),shares", ct);
        var comentarios = await GetAsync(canal, id, "fields", "comments.limit(0).summary(total_count)", ct);
        var insights = await GetAsync(canal, $"{id}/insights", "metric", "post_media_view,post_total_media_view_unique", ct);
        var vistas = MetaInsights.Metrica(insights, "post_media_view");
        var error = MetaInsights.Explicar(basico, "pages_read_engagement")
            ?? MetaInsights.Explicar(insights, "read_insights")
            ?? MetaInsights.Explicar(comentarios, "pages_read_user_content");
        if (error is null && vistas is null)
        {
            error = TienePermiso(canal.Conexion.Scopes, "read_insights")
                ? "Facebook aun no entrega vistas: las da despues de unas horas y solo a paginas con 100 o mas me gusta."
                : "Facebook no entrega vistas sin el permiso read_insights: agregalo en la app de Meta y vuelve a conectar la pagina.";
        }
        return new MetaCifras(
            Vistas: vistas,
            Alcance: MetaInsights.Metrica(insights, "post_total_media_view_unique"),
            MeGusta: MetaInsights.Numero(basico, "reactions", "summary", "total_count"),
            Comentarios: MetaInsights.Numero(comentarios, "comments", "summary", "total_count"),
            // Facebook omite "shares" cuando nadie la ha compartido.
            Compartidos: basico.Ok ? MetaInsights.Numero(basico, "shares", "count") ?? 0 : null,
            Error: error);
    }

    // ------------------------------------------------------------------ lectura en TikTok (ADR-0255)

    private async Task<MetaCifras> TikTokAsync(MarketingPublication pub, TikTokCanal canal, CancellationToken ct)
    {
        if (!TienePermiso(canal.Conexion.Scopes, TikTokInsights.Permiso))
        {
            return new MetaCifras(Error: "TikTok no entrega cifras sin el permiso video.list: vuelve a conectar la cuenta (Conectar red > TikTok) y acepta todos los permisos.");
        }
        var ids = TikTokInsights.IdsPublicacion(pub.ExternalIds);
        string? motivo = null;
        if (ids.Count == 0) { (ids, motivo) = await CompletarIdsTikTokAsync(pub, canal, ct); }
        if (ids.Count == 0) { return new MetaCifras(Error: motivo ?? "TikTok aun no entrega el id de la publicacion; se vuelve a consultar solo."); }

        var r = await _tiktokApi!.SendAsync(TikTokInsights.Consulta(canal, ids), ct);
        if (!r.Ok) { return new MetaCifras(Error: TikTokInsights.Explicar(r)); }
        var videos = TikTokInsights.Leer(r.Body).ToDictionary(v => v.Id, v => v.Cifras, StringComparer.Ordinal);
        var total = new MetaCifras();
        var hallados = 0;
        foreach (var id in ids)
        {
            if (videos.TryGetValue(id, out var c)) { total = total.Mas(c); hallados++; }
        }
        if (hallados == 0)
        {
            return new MetaCifras(Error: "TikTok no devolvio la publicacion: solo da cifras de publicaciones publicas (las privadas o en borrador no aparecen).");
        }
        // TikTok actualiza vistas, me gusta y demas con 24 a 48 horas de retraso (las ve antes en TikTok Studio).
        if ((total.Vistas ?? 0) == 0 && pub.PublicadaAtUtc is DateTimeOffset p && p > _clock.GetUtcNow().AddHours(-48))
        {
            total = total with { Error = "TikTok entrega las cifras con 24 a 48 horas de retraso." };
        }
        return total;
    }

    /// <summary>
    /// TikTok no siempre da el id de la publicacion al publicar (solo el id de envio). Se pide al estado del envio y,
    /// con la API para negocios, si aun no llega, se busca entre las ultimas publicaciones de la cuenta la que salio a
    /// la misma hora. Lo hallado se guarda en la publicacion (ExternalIds y enlace) para no volver a buscarlo.
    /// </summary>
    private async Task<(IReadOnlyList<string> Ids, string? Motivo)> CompletarIdsTikTokAsync(MarketingPublication pub, TikTokCanal canal,
        CancellationToken ct)
    {
        var envio = TikTokInsights.IdEnvio(pub.ExternalIds);
        var ids = new List<string>();
        string? motivo = null;
        if (envio is not null)
        {
            var st = await _tiktokApi!.SendAsync(canal.Negocios
                ? new TikTokRequest("GET", TikTokApi.BizStatusUrl(canal.Conexion.OpenId, envio), Headers: TikTokApi.BizAuth(canal.AccessToken))
                : new TikTokRequest("POST", TikTokApi.StatusUrl, canal.AccessToken, TikTokApi.Json(new { publish_id = envio })), ct);
            if (st.Ok)
            {
                ids.AddRange(TikTokApi.DataList(st.Body, canal.Negocios ? "post_ids" : "publicaly_available_post_id")
                    .Where(TikTokInsights.EsIdPublicacion));
                if (ids.Count == 0 && st.Data("status") == "SEND_TO_USER_INBOX")
                {
                    motivo = "Se envio a los borradores de TikTok: las cifras aparecen cuando se publique desde la app.";
                }
            }
        }
        if (ids.Count == 0 && canal.Negocios && pub.PublicadaAtUtc is DateTimeOffset publicada)
        {
            var rec = await _tiktokApi!.SendAsync(TikTokInsights.Recientes(canal), ct);
            if (rec.Ok)
            {
                var recientes = TikTokInsights.Leer(rec.Body);
                var candidatos = recientes.Select(v => v.Id).ToList();
                var usados = await _db.MarketingPublications.AsNoTracking()
                    .Where(x => x.Id != pub.Id && x.Channel == MarketingChannel.TikTok && x.ExternalIds != null
                        && x.TikTokConnectionId == pub.TikTokConnectionId)
                    .Select(x => x.ExternalIds!).ToListAsync(ct);
                var yaUsados = usados.SelectMany(TikTokInsights.IdsPublicacion).Where(candidatos.Contains).ToHashSet(StringComparer.Ordinal);
                if (TikTokInsights.Emparejar(recientes, publicada, yaUsados) is string hallado) { ids.Add(hallado); }
            }
        }
        if (ids.Count == 0) { return (ids, motivo); }

        var tracked = await _db.MarketingPublications.FirstOrDefaultAsync(x => x.Id == pub.Id, ct);
        if (tracked is not null)
        {
            tracked.ExternalIds = MarketingService.Clip(string.Join(',', new[] { tracked.ExternalIds }.Concat(ids)
                .Where(x => !string.IsNullOrWhiteSpace(x))), 1000);
            var esFoto = (tracked.ExternalIds ?? string.Empty).StartsWith("p_", StringComparison.Ordinal);
            tracked.Permalink ??= MarketingService.Clip(TikTokApi.Permalink(canal.Conexion.Username, ids[0], esFoto), 500);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                // La cola u otra consulta la cambio a la vez: se usan los ids igual y se guardan en la proxima pasada.
                _db.MarketingPublications.Entry(tracked).State = EntityState.Detached;
            }
        }
        return (ids, null);
    }

    private static bool TienePermiso(string? scopes, string permiso)
        => scopes is not null && scopes.Split(',').Any(s => s.Trim() == permiso);

    private Task<MetaResult> GetAsync(MetaCanal canal, string path, string campo, string valor, CancellationToken ct)
        => _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, path),
            new Dictionary<string, string> { [campo] = valor }, canal.Creds), ct);
}

/// <summary>Lectura PURA de las respuestas de cifras de Meta.</summary>
public static class MetaInsights
{
    /// <summary>Valor de una metrica de /insights: data[name].values[0].value o total_value.value. Null si no viene.</summary>
    public static long? Metrica(MetaResult r, string nombre)
    {
        if (!r.Ok || string.IsNullOrWhiteSpace(r.Body)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(r.Body);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("data", out var data)
                || data.ValueKind != JsonValueKind.Array)
            {
                return null;
            }
            foreach (var m in data.EnumerateArray())
            {
                if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("name", out var n) || n.ValueKind != JsonValueKind.String
                    || n.GetString() != nombre)
                {
                    continue;
                }
                if (m.TryGetProperty("values", out var vs) && vs.ValueKind == JsonValueKind.Array && vs.GetArrayLength() > 0
                    && vs[0].ValueKind == JsonValueKind.Object && vs[0].TryGetProperty("value", out var v) && Entero(v) is long a) { return a; }
                if (m.TryGetProperty("total_value", out var t) && t.ValueKind == JsonValueKind.Object
                    && t.TryGetProperty("value", out var tv) && Entero(tv) is long b) { return b; }
            }
        }
        catch (JsonException) { }
        return null;
    }

    /// <summary>Numero en una ruta de propiedades (ej. reactions, summary, total_count). Null si no existe.</summary>
    public static long? Numero(MetaResult r, params string[] ruta)
    {
        if (!r.Ok || string.IsNullOrWhiteSpace(r.Body)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(r.Body);
            var e = doc.RootElement;
            foreach (var p in ruta)
            {
                if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(p, out var hijo)) { return null; }
                e = hijo;
            }
            return Entero(e);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Texto para el usuario cuando una consulta de cifras fallo (null si salio bien). Nunca pausa la pagina: que falte
    /// un permiso de cifras no impide publicar. "Not enough viewers" (historias con menos de 5 vistas) no es un error.
    /// </summary>
    public static string? Explicar(MetaResult r, string permiso)
    {
        if (r.Ok) { return null; }
        if (r.ErrorMessage?.Contains("Not enough viewers", StringComparison.OrdinalIgnoreCase) == true) { return null; }
        return r.ErrorCode switch
        {
            190 or 102 => "El acceso a la pagina vencio: vuelve a conectarla en la pestana Conexiones.",
            10 or (>= 200 and <= 299) => $"Falta el permiso {permiso}: agregalo en la app de Meta y vuelve a conectar la pagina.",
            _ when MetaErrorPolicy.Clasificar(r.ErrorCode, r.ErrorSubcode, r.HttpStatus) == PublishErrorKind.Transitorio
                => "Meta no respondio; se vuelve a consultar solo.",
            _ => "Meta no entrego las cifras: " + r.Describe()
        };
    }

    private static long? Entero(JsonElement e) => e.ValueKind == JsonValueKind.Number && e.TryGetInt64(out var v) ? v : null;
}
