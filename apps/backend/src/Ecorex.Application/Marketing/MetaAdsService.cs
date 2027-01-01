using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Scheduling;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Publicidad pagada en Meta desde el Estudio de contenido (ADR-0265): cuentas publicitarias de la empresa y
/// "Promocionar publicacion". Reglas firmes:
/// - Todo se crea en Meta EN PAUSA y queda "Por aprobar": no gasta hasta que alguien con permiso lo active.
/// - ECOREX nunca maneja dinero: el gasto lo cobra Meta a la cuenta publicitaria de la empresa.
/// - Topes de la empresa (por dia y por mes) y pausa de la cuenta ante token invalido, cuenta deshabilitada o tope
///   mensual alcanzado, con aviso a los administradores.
/// - La creacion es idempotente por pasos: cada id de Meta se guarda apenas llega y un reintento sigue desde ahi.
/// Tokens cifrados (ISecretProtector); ningun DTO ni bitacora los lleva.
/// </summary>
public sealed class MetaAdsService : IMetaAdsService
{
    /// <summary>Cada cuanto se sincronizan estado y cifras de una promocion viva.</summary>
    public static readonly TimeSpan Cadencia = TimeSpan.FromMinutes(30);

    /// <summary>Despues de terminar, las cifras se siguen leyendo 2 dias (Meta las consolida con retraso).</summary>
    public static readonly TimeSpan ColaFinal = TimeSpan.FromDays(2);

    private const int BatchCap = 40;
    private const string CamposInsights = "spend,impressions,reach,clicks,actions";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ISecretProtector _secrets;
    private readonly IMetaGraphClient _graph;
    private readonly IMetaAppConfigService _app;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;
    private TimeZoneInfo? _zona;

    public MetaAdsService(IApplicationDbContext db, ITenantContext tenant, ISecretProtector secrets, IMetaGraphClient graph,
        IMetaAppConfigService app, IAuditWriter audit, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _secrets = secrets;
        _graph = graph;
        _app = app;
        _audit = audit;
        _clock = clock;
    }

    // ================================================================== cuentas publicitarias

    public async Task<IReadOnlyList<MetaAdAccountDto>> ListarCuentasAsync(CancellationToken ct = default)
    {
        var cuentas = await _db.MarketingAdAccounts.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync(ct);
        var gastos = await GastoMesPorCuentaAsync(ct);
        return cuentas.Select(c => MapCuenta(c, gastos.TryGetValue(c.Id, out var g) ? g : 0m)).ToList();
    }

    public async Task<MarketingResult> ConectarCuentaManualAsync(ConectarCuentaAdsManualRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var act = MetaAdsRules.NormalizarCuenta(req.AdAccountId);
        var token = (req.AccessToken ?? string.Empty).Trim();
        var ownAppId = string.IsNullOrWhiteSpace(req.OwnAppId) ? null : req.OwnAppId.Trim();
        var ownSecret = string.IsNullOrWhiteSpace(req.OwnAppSecret) ? null : req.OwnAppSecret.Trim();
        if (act is null) { return MarketingResult.Mal("El ID de la cuenta publicitaria es numerico (lo ves en el Administrador de anuncios, junto al nombre de la cuenta)."); }
        if (token.Length < 20) { return MarketingResult.Mal("Pega el token de acceso completo."); }
        if (ownAppId is not null && !ownAppId.All(char.IsDigit)) { return MarketingResult.Mal("El App ID es numerico."); }
        if ((ownAppId is null) != (ownSecret is null)) { return MarketingResult.Mal("Si usas tu propia app de Meta, escribe el App ID y el App Secret juntos."); }

        var version = await _app.GraphVersionAsync(ct);
        // Igual que las paginas con token manual: con app propia se firma (appsecret_proof); sin ella, va sin firma.
        var info = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(version, act),
            new Dictionary<string, string> { ["fields"] = MetaAdsRules.CamposCuenta }, new MetaCreds(token, ownSecret)), ct);
        if (!info.Ok) { return MarketingResult.Mal("Meta rechazo el token para esa cuenta publicitaria: " + MetaAdsRules.ExplicarError(info)); }
        var leida = MetaAdsRules.LeerCuenta(info.Body);
        if (leida is null || leida.Id != act) { return MarketingResult.Mal("Meta no devolvio la cuenta pedida con ese token."); }

        var cuenta = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.AdAccountId == act, ct);
        if (cuenta is null)
        {
            cuenta = new MarketingAdAccount { TenantId = tenantId, AdAccountId = act, CreatedByName = await NombreActualAsync(ct) };
            _db.MarketingAdAccounts.Add(cuenta);
        }
        MetaAdsRules.Aplicar(cuenta, leida);
        cuenta.Mode = MetaConnectionMode.Manual;
        cuenta.AccessTokenEncrypted = _secrets.Protect(token);
        cuenta.OwnAppId = ownAppId;
        cuenta.OwnAppSecretEncrypted = ownSecret is null ? null : _secrets.Protect(ownSecret);
        cuenta.LastValidatedAtUtc = _clock.GetUtcNow();
        if (MetaAdsRules.ReconectarQuitaPausa(cuenta.PausedReason))
        {
            cuenta.PausedAtUtc = null;
            cuenta.PausedReason = null;
        }
        if (cuenta.MetaConnectionId is null)
        {
            cuenta.MetaConnectionId = await _db.MarketingMetaConnections.AsNoTracking().OrderBy(x => x.CreatedAt).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        }
        return await GuardarCuentaAsync(cuenta, "meta-adaccount.manual", ct);
    }

    public async Task<IReadOnlyList<MetaCheckDto>> DiagnosticoCuentaAsync(Guid id, CancellationToken ct = default)
    {
        var checks = new List<MetaCheckDto>();
        var (canal, error) = await ResolverCuentaAsync(id, ct);
        if (canal is null) { checks.Add(new("Cuenta publicitaria", false, error ?? "No existe.")); return checks; }
        var c = canal.Cuenta;

        var info = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, c.AdAccountId),
            new Dictionary<string, string> { ["fields"] = MetaAdsRules.CamposCuenta }, canal.Creds), ct);
        var leida = info.Ok ? MetaAdsRules.LeerCuenta(info.Body) : null;
        if (leida is null)
        {
            checks.Add(new("Cuenta publicitaria", false, MetaAdsRules.ExplicarError(info)));
        }
        else
        {
            MetaAdsRules.Aplicar(c, leida);
            checks.Add(new("Cuenta publicitaria", leida.Estado == 1, $"{leida.Nombre} ({leida.Id}), {MetaAdsRules.DescribirEstadoCuenta(leida.Estado)}"));
            checks.Add(new("Moneda", true, leida.Moneda + (leida.MinimoDiario is long m ? $"; minimo por dia {MetaAdsRules.Formato(MetaAdsRules.DeMinor(m, leida.Moneda), leida.Moneda)}" : string.Empty)));
            checks.Add(new("Medio de pago", leida.MedioPago, leida.MedioPago ? "Meta reporta un medio de pago."
                : "Meta no reporta medio de pago: sin el, los anuncios no se muestran.", Advertencia: !leida.MedioPago));
        }

        var (appId, appSecret) = await AppDeAsync(c, ct);
        if (appId is not null && appSecret is not null)
        {
            var d = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, "debug_token"),
                new Dictionary<string, string> { ["input_token"] = canal.Creds.AccessToken, ["access_token"] = $"{appId}|{appSecret}" }), ct);
            var (valido, vence, scopes) = LeerDebug(d.Ok ? d.Body : null);
            if (!d.Ok) { checks.Add(new("Token", false, "No se pudo verificar el token con la app.", Advertencia: true)); }
            else
            {
                checks.Add(new("Token", valido, valido ? (vence is DateTimeOffset e ? "valido, vence " + e.ToString("yyyy-MM-dd") : "valido, no vence")
                    : "Meta dice que el token no es valido: reconecta la cuenta."));
                var faltan = new[] { "ads_management", "ads_read" }.Where(s => !scopes.Contains(s)).ToList();
                checks.Add(new("Permisos de anuncios", faltan.Count == 0, faltan.Count == 0 ? "ads_management, ads_read" : "Faltan: " + string.Join(", ", faltan)));
                c.Scopes = MarketingService.Clip(string.Join(',', scopes), 1000);
                c.TokenExpiresAtUtc = vence;
            }
        }
        else
        {
            checks.Add(new("Token", true, "Sin app de Meta para revisar vencimiento y permisos.", Advertencia: true));
        }

        // La app puede crear anuncios en esta cuenta: listar campanas (lectura) no gasta nada.
        var lectura = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, $"{c.AdAccountId}/campaigns"),
            new Dictionary<string, string> { ["fields"] = "id", ["limit"] = "1" }, canal.Creds), ct);
        checks.Add(lectura.Ok
            ? new("Acceso a anuncios", true, "La app puede leer y crear campanas en esta cuenta.")
            : new("Acceso a anuncios", false, MetaAdsRules.ExplicarError(lectura)));

        var conTopes = c.TopeDiarioMax is not null && c.TopeMensual is not null;
        checks.Add(new("Topes de gasto", true, conTopes ? "Puestos: se puede promocionar." : MetaAdsRules.SinTopes, Advertencia: !conTopes));

        c.LastValidatedAtUtc = _clock.GetUtcNow();
        try { await _db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { /* el diagnostico no pisa un cambio simultaneo */ }
        return checks;
    }

    public async Task<MarketingResult> GuardarTopesAsync(GuardarTopesAdsRequest req, CancellationToken ct = default)
    {
        if (req.TopeDiarioMax is < 0 || req.TopeMensual is < 0) { return MarketingResult.Mal("Los topes no pueden ser negativos."); }
        if (req.TopeDiarioMax is decimal d && req.TopeMensual is decimal m && d > m) { return MarketingResult.Mal("El tope por dia no puede pasar el tope del mes."); }
        var c = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.Id == req.Id, ct);
        if (c is null) { return MarketingResult.Mal("La cuenta publicitaria no existe."); }
        if (c.Version != req.Version) { return MarketingResult.Mal("Otra persona cambio esta cuenta al mismo tiempo. Recarga e intenta de nuevo."); }
        if (req.MetaConnectionId is Guid pg && !await _db.MarketingMetaConnections.AnyAsync(x => x.Id == pg, ct))
        {
            return MarketingResult.Mal("La pagina elegida ya no esta conectada.");
        }
        c.TopeDiarioMax = req.TopeDiarioMax is decimal td && td > 0 ? td : null;
        c.TopeMensual = req.TopeMensual is decimal tm && tm > 0 ? tm : null;
        c.MetaConnectionId = req.MetaConnectionId;
        return await GuardarCuentaAsync(c, "meta-adaccount.limits", ct);
    }

    public async Task<MarketingResult> PausarCuentaAsync(Guid id, string? motivo, CancellationToken ct = default)
    {
        var c = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La cuenta publicitaria no existe."); }
        var actor = await NombreActualAsync(ct);
        c.PausedAtUtc = _clock.GetUtcNow();
        c.PausedReason = MarketingService.Clip(string.IsNullOrWhiteSpace(motivo) ? $"Pausada a mano por {actor ?? "un usuario"}." : motivo, 1000);
        return await GuardarCuentaAsync(c, "meta-adaccount.pause", ct);
    }

    public async Task<MarketingResult> ReanudarCuentaAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La cuenta publicitaria no existe."); }
        c.PausedAtUtc = null;
        c.PausedReason = null;
        return await GuardarCuentaAsync(c, "meta-adaccount.resume", ct);
    }

    public async Task<MarketingResult> DesconectarCuentaAsync(Guid id, CancellationToken ct = default)
    {
        var c = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return MarketingResult.Mal("La cuenta publicitaria no existe."); }
        var vivas = await _db.MarketingAdCampaigns.AnyAsync(x => x.AdAccountRefId == id
            && (x.Estado == MarketingAdCampaignStatus.Activa || x.Estado == MarketingAdCampaignStatus.PendienteAprobacion), ct);
        if (vivas) { return MarketingResult.Mal("La cuenta tiene promociones activas o por aprobar: finalizalas o descartalas antes de quitarla."); }
        c.IsDeleted = true;
        c.DeletedAt = _clock.GetUtcNow();
        c.AccessTokenEncrypted = null;
        c.OwnAppSecretEncrypted = null;
        return await GuardarCuentaAsync(c, "meta-adaccount.delete", ct);
    }

    // ================================================================== promociones

    public async Task<IReadOnlyList<MetaPromocionableDto>> PromocionablesAsync(CancellationToken ct = default)
    {
        var desde = _clock.GetUtcNow().AddDays(-180);
        var pubs = await _db.MarketingPublications.AsNoTracking()
            .Where(x => x.Status == MarketingPublicationStatus.Publicada && x.MetaConnectionId != null && x.ExternalIds != null
                && (x.Channel == MarketingChannel.Facebook || x.Channel == MarketingChannel.Instagram)
                && (x.Formato == null || x.Formato != MarketingPublicationFormat.Historia)
                && x.PublicadaAtUtc >= desde)
            .OrderByDescending(x => x.PublicadaAtUtc).Take(100)
            .Select(x => new
            {
                x.Id,
                x.PostId,
                x.Channel,
                x.Formato,
                x.PublicadaAtUtc,
                x.Permalink,
                x.MetaConnectionId,
                Titulo = x.Post != null ? x.Post.Titulo : string.Empty,
                Enlace = x.Post != null ? x.Post.Enlace : null,
                Texto = x.TextoCanal ?? (x.Post != null ? x.Post.Texto : null)
            }).ToListAsync(ct);
        var conexiones = await _db.MarketingMetaConnections.AsNoTracking().Select(x => new { x.Id, x.PageName, x.IgUsername }).ToListAsync(ct);
        var ids = pubs.Select(p => p.Id).ToList();
        var promos = await _db.MarketingAdCampaigns.AsNoTracking().Where(x => ids.Contains(x.PublicationId))
            .GroupBy(x => x.PublicationId).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        return pubs.Select(p =>
        {
            var cx = conexiones.FirstOrDefault(c => c.Id == p.MetaConnectionId);
            if (cx is null) { return null; }
            var cuenta = p.Channel == MarketingChannel.Instagram ? "@" + cx.IgUsername : cx.PageName;
            return new MetaPromocionableDto(p.Id, p.PostId, p.Titulo, p.Channel, p.Formato, p.PublicadaAtUtc, p.Permalink, cuenta,
                TieneEnlace(p.Enlace, p.Texto), promos.FirstOrDefault(x => x.Key == p.Id)?.N ?? 0);
        }).Where(x => x is not null).Select(x => x!).ToList();
    }

    public async Task<IReadOnlyList<MetaCiudadDto>> BuscarCiudadesAsync(Guid adAccountId, string texto, string? pais, CancellationToken ct = default)
    {
        var q = (texto ?? string.Empty).Trim();
        if (q.Length < 2) { return Array.Empty<MetaCiudadDto>(); }
        var (canal, _) = await ResolverCuentaAsync(adAccountId, ct);
        if (canal is null) { return Array.Empty<MetaCiudadDto>(); }
        var campos = new Dictionary<string, string>
        {
            ["type"] = "adgeolocation",
            ["location_types"] = "[\"city\"]",
            ["q"] = q.Length > 60 ? q[..60] : q,
            ["limit"] = "10"
        };
        if (!string.IsNullOrWhiteSpace(pais) && pais.Trim().Length == 2) { campos["country_code"] = pais.Trim().ToUpperInvariant(); }
        var r = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, "search"), campos, canal.Creds), ct);
        if (!r.Ok || string.IsNullOrWhiteSpace(r.Body)) { return Array.Empty<MetaCiudadDto>(); }
        var list = new List<MetaCiudadDto>();
        try
        {
            using var doc = JsonDocument.Parse(r.Body);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var e in data.EnumerateArray())
                {
                    var key = e.TryGetProperty("key", out var k) ? MetaGraph.AsText(k) : null;
                    var name = e.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (key is null || name is null) { continue; }
                    list.Add(new MetaCiudadDto(key, name, e.TryGetProperty("region", out var rg) ? rg.GetString() : null,
                        e.TryGetProperty("country_code", out var cc) ? cc.GetString() : null));
                }
            }
        }
        catch (JsonException) { }
        return list;
    }

    public async Task<MetaBusquedaPerfiles> BuscarPerfilesAsync(Guid adAccountId, string texto, MetaAdsPerfilTipo? tipo,
        CancellationToken ct = default)
    {
        var q = (texto ?? string.Empty).Trim();
        if (q.Length < 2) { return MetaBusquedaPerfiles.Vacia; }
        if (q.Length > 60) { q = q[..60]; }
        var (canal, _) = await ResolverCuentaAsync(adAccountId, ct);
        if (canal is null) { return new MetaBusquedaPerfiles(Array.Empty<MetaPerfilHallado>(), "Cuenta publicitaria no encontrada o pausada."); }
        var tipos = tipo is MetaAdsPerfilTipo t
            ? new[] { t }
            : new[] { MetaAdsPerfilTipo.Interes, MetaAdsPerfilTipo.Cargo, MetaAdsPerfilTipo.Industria };
        var max = tipos.Length == 1 ? 12 : 6;
        var todos = new List<MetaPerfilHallado>();
        MetaResult? fallo = null;
        var algunaOk = false;
        foreach (var tp in tipos)
        {
            var r = await BuscarPerfilesTipoAsync(canal, tp, q, max, ct);
            if (r.Hallados is null) { fallo ??= r.Fallo; continue; }
            algunaOk = true;
            todos.AddRange(r.Hallados);
        }
        // Si Meta fallo en todas las busquedas se explica el motivo (token vencido, permisos...); no es "sin resultados".
        return new MetaBusquedaPerfiles(todos, algunaOk || fallo is null ? null : MetaAdsRules.ExplicarError(fallo));
    }

    public async Task<MetaBusquedaPerfiles> ListarCategoriasAsync(Guid adAccountId, MetaAdsPerfilTipo tipo, CancellationToken ct = default)
    {
        if (tipo is not (MetaAdsPerfilTipo.Industria or MetaAdsPerfilTipo.Comportamiento)) { return MetaBusquedaPerfiles.Vacia; }
        var (canal, _) = await ResolverCuentaAsync(adAccountId, ct);
        if (canal is null) { return new MetaBusquedaPerfiles(Array.Empty<MetaPerfilHallado>(), "Cuenta publicitaria no encontrada o pausada."); }
        var r = await BuscarPerfilesTipoAsync(canal, tipo, string.Empty, MaxCategorias, ct);
        return r.Hallados is null
            ? new MetaBusquedaPerfiles(Array.Empty<MetaPerfilHallado>(), MetaAdsRules.ExplicarError(r.Fallo!))
            : new MetaBusquedaPerfiles(r.Hallados);
    }

    public async Task<IReadOnlyList<MetaAdsLineaWhatsAppDto>> LineasWhatsAppAsync(CancellationToken ct = default)
    {
        var lineas = await _db.WhatsAppLines.AsNoTracking().Where(x => x.PhoneNumber != null && x.Status != WhatsAppLineStatus.Disabled)
            .OrderBy(x => x.InstanceName).Select(x => new { x.Id, x.InstanceName, x.PhoneNumber, x.Status, x.Provider }).ToListAsync(ct);
        return lineas.Select(x => new MetaAdsLineaWhatsAppDto(x.Id, x.InstanceName, MetaAdsRules.SoloDigitos(x.PhoneNumber),
                x.Status == WhatsAppLineStatus.Connected, MetaAdsRules.LeeOrigenDeAnuncio(x.Provider)))
            .Where(x => x.Numero.Length >= 8).ToList();
    }

    /// <summary>Tope de la lista completa de una categoria (Meta tiene unas decenas de industrias).</summary>
    private const int MaxCategorias = 200;

    /// <summary>Busquedas simultaneas a Meta en "Sugerir con IA": bajo para cuidar el ritmo de llamadas de la app.</summary>
    public const int MaxBusquedasParalelas = 3;

    public async Task<IReadOnlyList<MetaBusquedaPerfiles>> BuscarVariosAsync(Guid adAccountId,
        IReadOnlyList<(string Texto, MetaAdsPerfilTipo Tipo)> busquedas, int maxPorBusqueda, CancellationToken ct = default)
    {
        if (busquedas.Count == 0) { return Array.Empty<MetaBusquedaPerfiles>(); }
        // La cuenta (BD) se resuelve una vez, antes del paralelo: lo que corre en paralelo solo usa el cliente de Graph.
        var (canal, _) = await ResolverCuentaAsync(adAccountId, ct);
        if (canal is null)
        {
            var sinCuenta = new MetaBusquedaPerfiles(Array.Empty<MetaPerfilHallado>(), "Cuenta publicitaria no encontrada o pausada.");
            return busquedas.Select(_ => sinCuenta).ToList();
        }
        var max = Math.Clamp(maxPorBusqueda, 1, 12);
        using var cupo = new SemaphoreSlim(MaxBusquedasParalelas);
        var tareas = busquedas.Select(async b =>
        {
            var q = (b.Texto ?? string.Empty).Trim();
            if (q.Length < 2) { return MetaBusquedaPerfiles.Vacia; }
            if (q.Length > 60) { q = q[..60]; }
            await cupo.WaitAsync(ct);
            try
            {
                var r = await BuscarPerfilesTipoAsync(canal, b.Tipo, q, max, ct);
                return r.Hallados is null
                    ? new MetaBusquedaPerfiles(Array.Empty<MetaPerfilHallado>(), MetaAdsRules.ExplicarError(r.Fallo!))
                    : new MetaBusquedaPerfiles(r.Hallados);
            }
            finally { cupo.Release(); }
        }).ToList();
        return await Task.WhenAll(tareas);
    }

    /// <summary>Una busqueda de perfiles en Meta para un tipo. Hallados null si Meta fallo (con la respuesta del fallo).</summary>
    private async Task<(List<MetaPerfilHallado>? Hallados, MetaResult? Fallo)> BuscarPerfilesTipoAsync(MetaAdsCanal canal, MetaAdsPerfilTipo tipo, string q, int max,
        CancellationToken ct)
    {
        var campos = new Dictionary<string, string>();
        string? filtro = null;
        switch (tipo)
        {
            case MetaAdsPerfilTipo.Cargo:
                campos["type"] = "adworkposition";
                campos["q"] = q;
                campos["limit"] = max.ToString(CultureInfo.InvariantCulture);
                break;
            case MetaAdsPerfilTipo.Industria:
                campos["type"] = "adTargetingCategory";
                campos["class"] = "industries";
                filtro = q;
                break;
            case MetaAdsPerfilTipo.Comportamiento:
                campos["type"] = "adTargetingCategory";
                campos["class"] = "behaviors";
                filtro = q;
                break;
            default:
                campos["type"] = "adinterest";
                campos["q"] = q;
                campos["limit"] = max.ToString(CultureInfo.InvariantCulture);
                campos["locale"] = "es_LA";
                break;
        }
        var r = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, "search"), campos, canal.Creds), ct);
        return r.Ok ? (MetaAdsRules.LeerPerfiles(r.Body, tipo, filtro, max), null) : (null, r);
    }

    public async Task<SimulacionAdsDto> SimularAsync(PromocionarRequest req, CancellationToken ct = default)
    {
        var prep = await PrepararAsync(req, ct);
        if (prep.Error is not null) { return new SimulacionAdsDto(false, prep.Error, Array.Empty<string>(), null, false); }
        var p = prep.Datos!;
        var pasos = MetaAdsRules.Simular(p.Version, p.Cuenta.AdAccountId, p.Nombre, p.Pieza, p.Pedido, p.Cuenta.Moneda);
        var salud = MarketingRules.DetectarPromesasSalud(p.Pieza.Texto).Count > 0;
        return new SimulacionAdsDto(true, null, pasos.Select(MetaAdsRules.Describir).ToList(), await ResumenAsync(p.Pedido, p.Cuenta, ct), salud);
    }

    public async Task<MarketingResult> CrearAsync(PromocionarRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var prep = await PrepararAsync(req, ct);
        if (prep.Error is not null) { return MarketingResult.Mal(prep.Error); }
        var p = prep.Datos!;

        var camp = new MarketingAdCampaign
        {
            TenantId = tenantId,
            PublicationId = req.PublicationId,
            AdAccountRefId = req.AdAccountId,
            Nombre = p.Nombre,
            Objetivo = p.Pedido.Objetivo,
            PresupuestoTipo = p.Pedido.PresupuestoTipo,
            Presupuesto = p.Pedido.Presupuesto,
            Moneda = p.Cuenta.Moneda,
            InicioUtc = p.Pedido.InicioUtc,
            FinUtc = p.Pedido.FinUtc,
            Publico = MetaAdsRules.PublicoAJson(p.Pedido.Publico),
            Estado = MarketingAdCampaignStatus.Borrador,
            CreatedByName = await NombreActualAsync(ct),
            WhatsAppLineId = p.Pedido.WhatsApp is null ? null : req.WhatsAppLineId,
            WhatsAppNumero = p.Pedido.WhatsApp?.Numero,
            MensajeBienvenida = p.Pedido.WhatsApp?.Bienvenida
        };
        _db.MarketingAdCampaigns.Add(camp);
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-ad.create", nameof(MarketingAdCampaign), camp.Id, previousValue: null,
            newValue: new { camp.PublicationId, camp.Objetivo, camp.PresupuestoTipo, camp.Presupuesto, camp.Moneda, camp.InicioUtc, camp.FinUtc, camp.WhatsAppNumero },
            tenantId: tenantId);
        await _db.SaveChangesAsync(ct);
        return await EjecutarPasosAsync(camp, p, ct);
    }

    public async Task<MarketingResult> ReintentarCreacionAsync(Guid id, CancellationToken ct = default)
    {
        var camp = await _db.MarketingAdCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (camp is null) { return MarketingResult.Mal("La promocion no existe."); }
        if (camp.Estado is not (MarketingAdCampaignStatus.Borrador or MarketingAdCampaignStatus.Fallida))
        {
            return MarketingResult.Mal("Solo se reintenta una promocion que no termino de crearse.");
        }
        var req = new PromocionarRequest(camp.PublicationId, camp.AdAccountRefId, camp.Objetivo, camp.PresupuestoTipo, camp.Presupuesto,
            camp.InicioUtc, camp.FinUtc, MetaAdsRules.PublicoDeJson(camp.Publico), camp.WhatsAppLineId, camp.MensajeBienvenida);
        // Al reintentar, la fecha de inicio puede haber pasado: Meta arranca ya (no se revalida el inicio).
        var prep = await PrepararAsync(req, ct, validarInicio: false);
        if (prep.Error is not null) { return MarketingResult.Mal(prep.Error); }
        return await EjecutarPasosAsync(camp, prep.Datos! with { Nombre = camp.Nombre }, ct);
    }

    public async Task<MarketingResult> AprobarYActivarAsync(Guid id, long version, CancellationToken ct = default)
    {
        var camp = await _db.MarketingAdCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (camp is null) { return MarketingResult.Mal("La promocion no existe."); }
        if (camp.Version != version) { return MarketingResult.Mal("La promocion cambio mientras la revisabas. Recarga y revisala de nuevo."); }
        if (camp.Estado != MarketingAdCampaignStatus.PendienteAprobacion) { return MarketingResult.Mal("Solo se aprueba una promocion que esta por aprobar."); }
        if (camp.FinUtc is DateTimeOffset fin && fin <= _clock.GetUtcNow()) { return MarketingResult.Mal("La fecha de fin ya paso: descartala y crea otra."); }
        var (canal, error) = await ResolverCuentaAsync(camp.AdAccountRefId, ct);
        if (canal is null) { return MarketingResult.Mal(error ?? "La cuenta publicitaria no esta disponible."); }
        var errTope = await ValidarParaGastarAsync(canal.Cuenta, ct);
        if (errTope is not null) { return MarketingResult.Mal(errTope); }

        // Orden: anuncio y conjunto primero, la campana al final (es el interruptor que empieza a gastar).
        foreach (var (nombre, extId) in new[] { ("anuncio", camp.ExternalAdId), ("conjunto", camp.ExternalAdSetId), ("campana", camp.ExternalCampaignId) })
        {
            if (extId is null) { return MarketingResult.Mal("La promocion no esta completa en Meta: reintenta la creacion."); }
            var r = await EstadoEnMetaAsync(canal, extId, "ACTIVE", ct);
            if (!r.Ok)
            {
                var aviso = string.Empty;
                if (extId == camp.ExternalCampaignId)
                {
                    // Un corte de red puede ocultar una activacion que Meta SI hizo: sigue "por aprobar" y nadie vigilaria
                    // ese gasto. Se vuelve a pausar la campana.
                    var freno = await EstadoEnMetaAsync(canal, extId, "PAUSED", ct);
                    if (!freno.Ok) { aviso = " Tampoco se pudo confirmar que siga en pausa: revisala en el Administrador de anuncios de Meta."; }
                }
                camp.Error = MarketingService.Clip($"No se pudo activar el {nombre}: {MetaAdsRules.ExplicarError(r)}{aviso}", 1000);
                await ManejarBloqueanteAsync(canal.Cuenta, r, ct);
                await GuardarCampanaAsync(camp, ct);
                return MarketingResult.Mal(camp.Error!);
            }
        }
        camp.Estado = MarketingAdCampaignStatus.Activa;
        camp.AprobadaPorNombre = await NombreActualAsync(ct);
        camp.AprobadaAtUtc = _clock.GetUtcNow();
        camp.Error = null;
        camp.EstadoMeta = "PENDING_REVIEW";
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-ad.approve", nameof(MarketingAdCampaign), camp.Id, previousValue: null,
            newValue: new { camp.Presupuesto, camp.PresupuestoTipo, camp.Moneda, camp.InicioUtc, camp.FinUtc, camp.ExternalCampaignId }, tenantId: camp.TenantId);
        var guardado = await GuardarCampanaAsync(camp, ct);
        if (!guardado.Ok)
        {
            // No quedo registrada como activa. Si otra persona la aprobo a la vez, ya esta vigilada; si no, se frena en Meta.
            var activa = await _db.MarketingAdCampaigns.AsNoTracking().AnyAsync(x => x.Id == id && x.Estado == MarketingAdCampaignStatus.Activa, ct);
            if (!activa) { await EstadoEnMetaAsync(canal, camp.ExternalCampaignId!, "PAUSED", ct); }
            return guardado;
        }
        await SincronizarUnaAsync(camp, canal, ct);
        return MarketingResult.Bien(camp.Id);
    }

    public async Task<MarketingResult> PausarAsync(Guid id, CancellationToken ct = default)
    {
        var camp = await _db.MarketingAdCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (camp is null) { return MarketingResult.Mal("La promocion no existe."); }
        if (camp.Estado != MarketingAdCampaignStatus.Activa) { return MarketingResult.Mal("Solo se pausa una promocion activa."); }
        var (canal, error) = await ResolverCuentaAsync(camp.AdAccountRefId, ct);
        if (canal is null) { return MarketingResult.Mal(error ?? "La cuenta publicitaria no esta disponible."); }
        var r = await EstadoEnMetaAsync(canal, camp.ExternalCampaignId!, "PAUSED", ct);
        if (!r.Ok) { return MarketingResult.Mal("Meta no pauso la promocion: " + MetaAdsRules.ExplicarError(r)); }
        camp.Estado = MarketingAdCampaignStatus.Pausada;
        camp.EstadoMeta = "CAMPAIGN_PAUSED";
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-ad.pause", nameof(MarketingAdCampaign), camp.Id, null, new { camp.ExternalCampaignId }, tenantId: camp.TenantId);
        return await GuardarCampanaAsync(camp, ct);
    }

    public async Task<MarketingResult> ReanudarAsync(Guid id, CancellationToken ct = default)
    {
        var camp = await _db.MarketingAdCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (camp is null) { return MarketingResult.Mal("La promocion no existe."); }
        if (camp.Estado != MarketingAdCampaignStatus.Pausada) { return MarketingResult.Mal("Solo se reanuda una promocion pausada."); }
        if (camp.FinUtc is DateTimeOffset fin && fin <= _clock.GetUtcNow()) { return MarketingResult.Mal("La fecha de fin ya paso."); }
        var (canal, error) = await ResolverCuentaAsync(camp.AdAccountRefId, ct);
        if (canal is null) { return MarketingResult.Mal(error ?? "La cuenta publicitaria no esta disponible."); }
        var errTope = await ValidarParaGastarAsync(canal.Cuenta, ct);
        if (errTope is not null) { return MarketingResult.Mal(errTope); }
        var r = await EstadoEnMetaAsync(canal, camp.ExternalCampaignId!, "ACTIVE", ct);
        if (!r.Ok)
        {
            await ManejarBloqueanteAsync(canal.Cuenta, r, ct);
            await _db.SaveChangesAsync(ct);
            return MarketingResult.Mal("Meta no reactivo la promocion: " + MetaAdsRules.ExplicarError(r));
        }
        camp.Estado = MarketingAdCampaignStatus.Activa;
        camp.EstadoMeta = "ACTIVE";
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-ad.resume", nameof(MarketingAdCampaign), camp.Id, null, new { camp.ExternalCampaignId }, tenantId: camp.TenantId);
        return await GuardarCampanaAsync(camp, ct);
    }

    public async Task<MarketingResult> FinalizarAsync(Guid id, CancellationToken ct = default)
    {
        var camp = await _db.MarketingAdCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (camp is null) { return MarketingResult.Mal("La promocion no existe."); }
        if (camp.Estado is not (MarketingAdCampaignStatus.Activa or MarketingAdCampaignStatus.Pausada or MarketingAdCampaignStatus.Rechazada))
        {
            return MarketingResult.Mal("Esta promocion no esta corriendo.");
        }
        var (canal, error) = await ResolverCuentaAsync(camp.AdAccountRefId, ct);
        if (canal is null) { return MarketingResult.Mal(error ?? "La cuenta publicitaria no esta disponible."); }
        // Primero en pausa (deja de gastar ya) y luego archivada.
        var pausa = await EstadoEnMetaAsync(canal, camp.ExternalCampaignId!, "PAUSED", ct);
        if (!pausa.Ok) { return MarketingResult.Mal("Meta no detuvo la promocion: " + MetaAdsRules.ExplicarError(pausa)); }
        var archivo = await EstadoEnMetaAsync(canal, camp.ExternalCampaignId!, "ARCHIVED", ct);
        camp.Estado = MarketingAdCampaignStatus.Finalizada;
        camp.EstadoMeta = archivo.Ok ? "ARCHIVED" : "CAMPAIGN_PAUSED";
        camp.Error = archivo.Ok ? null : MarketingService.Clip("Quedo en pausa en Meta pero no se pudo archivar: " + archivo.Describe(), 1000);
        if (camp.FinUtc is null || camp.FinUtc > _clock.GetUtcNow()) { camp.FinUtc = _clock.GetUtcNow(); }
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-ad.finish", nameof(MarketingAdCampaign), camp.Id, null, new { camp.ExternalCampaignId }, tenantId: camp.TenantId);
        return await GuardarCampanaAsync(camp, ct);
    }

    public async Task<MarketingResult> DescartarAsync(Guid id, CancellationToken ct = default)
    {
        var camp = await _db.MarketingAdCampaigns.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (camp is null) { return MarketingResult.Mal("La promocion no existe."); }
        if (camp.Estado is not (MarketingAdCampaignStatus.Borrador or MarketingAdCampaignStatus.Fallida or MarketingAdCampaignStatus.PendienteAprobacion))
        {
            return MarketingResult.Mal("Solo se descarta una promocion que no ha empezado a gastar. Para las demas usa Finalizar.");
        }
        if (camp.ExternalCampaignId is not null)
        {
            var (canal, _) = await ResolverCuentaAsync(camp.AdAccountRefId, ct);
            if (canal is not null)
            {
                // La campana ya esta en pausa; archivarla la saca de la vista en Meta. Si Meta no respondio, no se descarta:
                // al borrarla de ECOREX ya nadie la vigilaria.
                var r = await EstadoEnMetaAsync(canal, camp.ExternalCampaignId, "ARCHIVED", ct);
                if (!r.Ok && MetaAdsRules.ClasificarError(r.ErrorCode, r.ErrorSubcode, r.HttpStatus) == PublishErrorKind.Transitorio)
                {
                    return MarketingResult.Mal("Meta no archivo la promocion: " + MetaAdsRules.ExplicarError(r));
                }
            }
        }
        camp.IsDeleted = true;
        camp.DeletedAt = _clock.GetUtcNow();
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-ad.discard", nameof(MarketingAdCampaign), camp.Id, null, new { camp.ExternalCampaignId }, tenantId: camp.TenantId);
        return await GuardarCampanaAsync(camp, ct);
    }

    public async Task<IReadOnlyList<MetaAdCampaignDto>> ListarAsync(CancellationToken ct = default)
    {
        var rows = await _db.MarketingAdCampaigns.AsNoTracking().OrderByDescending(x => x.CreatedAt).Take(300).ToListAsync(ct);
        var ids = rows.Select(x => x.Id).ToList();
        var pubIds = rows.Select(x => x.PublicationId).Distinct().ToList();
        var stats = await _db.MarketingAdStats.AsNoTracking().Where(x => ids.Contains(x.AdCampaignId)).ToListAsync(ct);
        var pubs = await _db.MarketingPublications.AsNoTracking().Where(x => pubIds.Contains(x.Id))
            .Select(x => new { x.Id, x.PostId, x.Channel, x.Permalink, Titulo = x.Post != null ? x.Post.Titulo : string.Empty }).ToListAsync(ct);
        var cuentas = await _db.MarketingAdAccounts.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.TenantId == _tenant.TenantId).Select(x => new { x.Id, x.Nombre }).ToListAsync(ct);
        // ADR-0276: conversaciones de WhatsApp que llegaron por cada anuncio (el mensaje trae el id del anuncio).
        var adIds = rows.Where(x => x.Objetivo == MarketingAdObjective.MensajesWhatsApp && x.ExternalAdId != null)
            .Select(x => x.ExternalAdId!).Distinct().ToList();
        var porAnuncio = adIds.Count == 0
            ? new Dictionary<string, int>()
            : await _db.Conversations.AsNoTracking().Where(x => x.OrigenAnuncioId != null && adIds.Contains(x.OrigenAnuncioId))
                .GroupBy(x => x.OrigenAnuncioId!).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var lineaIds = rows.Where(x => x.WhatsAppLineId != null).Select(x => x.WhatsAppLineId!.Value).Distinct().ToList();
        var sinConteo = lineaIds.Count == 0
            ? new List<Guid>()
            : (await _db.WhatsAppLines.AsNoTracking().Where(x => lineaIds.Contains(x.Id)).Select(x => new { x.Id, x.Provider }).ToListAsync(ct))
                .Where(x => !MetaAdsRules.LeeOrigenDeAnuncio(x.Provider)).Select(x => x.Id).ToList();
        return rows.Select(c =>
        {
            var s = stats.FirstOrDefault(x => x.AdCampaignId == c.Id);
            var pub = pubs.FirstOrDefault(x => x.Id == c.PublicationId);
            return new MetaAdCampaignDto(c.Id, c.PublicationId, pub?.PostId ?? Guid.Empty, pub?.Titulo ?? "(publicacion borrada)",
                pub?.Channel ?? MarketingChannel.Facebook, pub?.Permalink, c.AdAccountRefId, cuentas.FirstOrDefault(x => x.Id == c.AdAccountRefId)?.Nombre ?? "-",
                c.Nombre, c.Objetivo, c.PresupuestoTipo, c.Presupuesto, c.Moneda, c.InicioUtc, c.FinUtc,
                MetaAdsRules.DescribirPublico(MetaAdsRules.PublicoDeJson(c.Publico)), c.Estado, c.EstadoMeta, c.MotivoRechazo,
                c.AprobadaPorNombre, c.AprobadaAtUtc, c.Error, c.ExternalCampaignId, c.SincronizadaAtUtc, c.CreatedByName, c.CreatedAt,
                s?.Gasto ?? 0, s?.Impresiones ?? 0, s?.Alcance ?? 0, s?.Clics ?? 0, s?.Resultados ?? 0, s?.CostoPorResultado, s?.ActualizadoAtUtc,
                c.Version, c.WhatsAppNumero, c.ExternalAdId is string ad && porAnuncio.TryGetValue(ad, out var n) ? n : 0,
                c.WhatsAppLineId is not Guid lid || !sinConteo.Contains(lid));
        }).ToList();
    }

    // ================================================================== sincronizacion (worker y boton)

    public async Task<IReadOnlyList<Guid>> FindTenantsWithDueAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
        => await Vencidas(_db.MarketingAdCampaigns.IgnoreQueryFilters().Where(x => !x.IsDeleted), nowUtc)
            .Select(x => x.TenantId).Distinct().ToListAsync(ct);

    public async Task<int> SyncDueForTenantAsync(DateTimeOffset nowUtc, CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return 0; }
        var ids = await Vencidas(_db.MarketingAdCampaigns, nowUtc).OrderBy(x => x.SincronizadaAtUtc).Select(x => x.Id).Take(BatchCap).ToListAsync(ct);
        return await SincronizarAsync(ids, ct);
    }

    public async Task<int> SincronizarAhoraAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return 0; }
        var ids = await Vivas(_db.MarketingAdCampaigns, _clock.GetUtcNow()).OrderByDescending(x => x.CreatedAt).Select(x => x.Id).Take(BatchCap).ToListAsync(ct);
        return await SincronizarAsync(ids, ct);
    }

    /// <summary>Promociones que vale la pena consultar: corriendo, pausadas o recien terminadas, ya creadas en Meta.</summary>
    private static IQueryable<MarketingAdCampaign> Vivas(IQueryable<MarketingAdCampaign> q, DateTimeOffset ahora)
    {
        var cola = ahora - ColaFinal;
        return q.Where(x => x.ExternalCampaignId != null
            && (x.Estado == MarketingAdCampaignStatus.Activa || x.Estado == MarketingAdCampaignStatus.Pausada
                || x.Estado == MarketingAdCampaignStatus.Rechazada
                || (x.Estado == MarketingAdCampaignStatus.Finalizada && x.FinUtc != null && x.FinUtc >= cola)));
    }

    private static IQueryable<MarketingAdCampaign> Vencidas(IQueryable<MarketingAdCampaign> q, DateTimeOffset ahora)
    {
        var corte = ahora - Cadencia;
        return Vivas(q, ahora).Where(x => x.SincronizadaAtUtc == null || x.SincronizadaAtUtc < corte);
    }

    private async Task<int> SincronizarAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) { return 0; }
        var n = 0;
        var porCuenta = await _db.MarketingAdCampaigns.Where(x => ids.Contains(x.Id)).ToListAsync(ct);
        foreach (var grupo in porCuenta.GroupBy(x => x.AdAccountRefId))
        {
            var (canal, error) = await ResolverCuentaAsync(grupo.Key, ct);
            foreach (var camp in grupo)
            {
                if (canal is null)
                {
                    camp.SincronizadaAtUtc = _clock.GetUtcNow();
                    camp.Error = MarketingService.Clip(error, 1000);
                    continue;
                }
                await SincronizarUnaAsync(camp, canal, ct, guardar: false);
                n++;
            }
            try
            {
                await _db.SaveChangesAsync(ct);
                if (canal is not null)
                {
                    await RevisarCuentaAsync(canal, ct);
                    await _db.SaveChangesAsync(ct);
                }
            }
            catch (DbUpdateConcurrencyException) { /* otro proceso cambio la promocion o la cuenta: el proximo ciclo la vuelve a leer */ }
        }
        return n;
    }

    /// <summary>Lee estado del anuncio y cifras (total y del mes) de una promocion y los guarda.</summary>
    private async Task SincronizarUnaAsync(MarketingAdCampaign camp, MetaAdsCanal canal, CancellationToken ct, bool guardar = true)
    {
        var ahora = _clock.GetUtcNow();
        camp.SincronizadaAtUtc = ahora;
        if (camp.ExternalAdId is not null)
        {
            var est = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, camp.ExternalAdId),
                new Dictionary<string, string> { ["fields"] = "effective_status,ad_review_feedback" }, canal.Creds), ct);
            if (est.Ok)
            {
                var (efectivo, motivo) = MetaAdsRules.LeerEstadoAnuncio(est.Body);
                camp.EstadoMeta = MarketingService.Clip(efectivo, 40);
                if (motivo is not null) { camp.MotivoRechazo = MarketingService.Clip(motivo, 1000); }
                if (MetaAdsRules.EstadoDesdeMeta(camp.Estado, efectivo) is MarketingAdCampaignStatus nuevo) { camp.Estado = nuevo; }
                if (camp.Estado == MarketingAdCampaignStatus.Activa && camp.FinUtc is DateTimeOffset fin && fin <= ahora)
                {
                    camp.Estado = MarketingAdCampaignStatus.Finalizada;
                }
                camp.Error = null;
            }
            else
            {
                camp.Error = MarketingService.Clip("No se pudo leer el estado en Meta: " + MetaAdsRules.ExplicarError(est), 1000);
                await ManejarBloqueanteAsync(canal.Cuenta, est, ct);
            }
        }

        var stats = await _db.MarketingAdStats.FirstOrDefaultAsync(x => x.AdCampaignId == camp.Id, ct);
        if (stats is null)
        {
            stats = new MarketingAdStats { TenantId = camp.TenantId, AdCampaignId = camp.Id };
            _db.MarketingAdStats.Add(stats);
        }
        stats.IntentoAtUtc = ahora;
        var esDeOtroMes = stats.ActualizadoAtUtc is null || stats.ActualizadoAtUtc < await InicioMesUtcAsync(ct);
        var total = await InsightsAsync(canal, camp.ExternalCampaignId!, "maximum", ct);
        var mes = await InsightsAsync(canal, camp.ExternalCampaignId!, "this_month", ct);
        if (total.Cifras is MetaAdsCifras t)
        {
            stats.Gasto = t.Gasto;
            stats.Impresiones = t.Impresiones;
            stats.Alcance = t.Alcance;
            stats.Clics = t.Clics;
            stats.Resultados = camp.Objetivo == MarketingAdObjective.Alcance ? t.Alcance : t.Resultados;
            stats.CostoPorResultado = stats.Resultados > 0 ? Math.Round(t.Gasto / stats.Resultados, 4) : null;
            stats.ActualizadoAtUtc = ahora;
            stats.Error = null;
        }
        else
        {
            stats.Error = MarketingService.Clip(total.Error, 500);
        }
        if (mes.Cifras is MetaAdsCifras m) { stats.GastoMes = m.Gasto; }
        else if (esDeOtroMes) { stats.GastoMes = 0; } // el gasto guardado es de un mes anterior: el proximo ciclo trae el de este

        if (guardar)
        {
            try { await _db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { /* el proximo ciclo la vuelve a leer */ }
        }
    }

    private async Task<(MetaAdsCifras? Cifras, string? Error)> InsightsAsync(MetaAdsCanal canal, string campaignId, string periodo, CancellationToken ct)
    {
        var r = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, $"{campaignId}/insights"),
            new Dictionary<string, string> { ["fields"] = CamposInsights, ["date_preset"] = periodo }, canal.Creds), ct);
        if (!r.Ok) { return (null, MetaAdsRules.ExplicarError(r)); }
        var c = MetaAdsRules.LeerCifras(r.Body, MarketingAdObjective.Alcance);
        return c is null ? (null, "Meta devolvio cifras ilegibles.") : (c, null);
    }

    /// <summary>
    /// Revisa la cuenta tras sincronizar: si Meta la deshabilito o se paso el tope del mes, la pausa en ECOREX, pausa
    /// en Meta lo que este corriendo y avisa a los administradores. Lo que se cambie queda en el mismo SaveChanges.
    /// </summary>
    private async Task RevisarCuentaAsync(MetaAdsCanal canal, CancellationToken ct)
    {
        var cuenta = canal.Cuenta;
        if (cuenta.PausedAtUtc is not null)
        {
            // Pausar la cuenta en ECOREX no detiene lo que ya corre en Meta: el tope del mes se sigue vigilando, y tambien
            // se reintenta frenar lo que no se pudo pausar cuando se alcanzo.
            if (cuenta.TopeMensual is decimal limite && await GastoMesDeAsync(cuenta.Id, ct) is var gastado && gastado >= limite)
            {
                var frenadas = await DetenerActivasAsync(cuenta, canal, ct);
                if (frenadas > 0)
                {
                    await AvisarAdminsAsync(cuenta.TenantId, $"Tope de publicidad alcanzado: {cuenta.Nombre}",
                        $"Se alcanzo el tope del mes: {MetaAdsRules.Formato(gastado, cuenta.Moneda)} de {MetaAdsRules.Formato(limite, cuenta.Moneda)}. Se pausaron {frenadas} promocion(es) en Meta.", ct);
                }
            }
            return;
        }

        var info = await _graph.SendAsync(new MetaRequest("GET", MetaGraph.Path(canal.Version, cuenta.AdAccountId),
            new Dictionary<string, string> { ["fields"] = MetaAdsRules.CamposCuenta }, canal.Creds), ct);
        if (info.Ok && MetaAdsRules.LeerCuenta(info.Body) is { } leida)
        {
            MetaAdsRules.Aplicar(cuenta, leida);
            if (leida.Estado != 1)
            {
                await PausarCuentaPorSistemaAsync(cuenta, $"Meta reporta la cuenta {MetaAdsRules.DescribirEstadoCuenta(leida.Estado)}.", detenerCampanas: false, ct);
                return;
            }
        }

        if (cuenta.TopeMensual is decimal tope)
        {
            // Las cifras de este ciclo ya se guardaron: se suma lo de la BD.
            var gastoMes = await GastoMesDeAsync(cuenta.Id, ct);
            if (gastoMes >= tope)
            {
                await PausarCuentaPorSistemaAsync(cuenta,
                    $"Se alcanzo el tope del mes: {MetaAdsRules.Formato(gastoMes, cuenta.Moneda)} de {MetaAdsRules.Formato(tope, cuenta.Moneda)}.", detenerCampanas: true, ct, canal);
            }
        }
    }

    private async Task PausarCuentaPorSistemaAsync(MarketingAdAccount cuenta, string motivo, bool detenerCampanas, CancellationToken ct, MetaAdsCanal? canal = null)
    {
        var ahora = _clock.GetUtcNow();
        var tz = await ZonaAsync(cuenta.TenantId, ct);
        cuenta.PausedAtUtc = ahora;
        cuenta.PausedReason = MarketingService.Clip($"Pausada automaticamente el {TimeZoneInfo.ConvertTime(ahora, tz):yyyy-MM-dd HH:mm}. {motivo}", 1000);
        var detenidas = detenerCampanas && canal is not null ? await DetenerActivasAsync(cuenta, canal, ct) : 0;
        await AvisarAdminsAsync(cuenta.TenantId, $"Publicidad pausada: {cuenta.Nombre}",
            motivo + (detenerCampanas ? $" Se pausaron {detenidas} promocion(es) en Meta." : string.Empty)
            + (detenerCampanas ? string.Empty : " Lo que ya estaba activo en Meta no se detuvo desde ECOREX: revisalo en el Administrador de anuncios.")
            + " No se crea ni activa nada en esta cuenta hasta reanudarla en Estudio de contenido > Conexiones.", ct);
    }

    /// <summary>Pausa en Meta las promociones activas de la cuenta. Devuelve cuantas quedaron en pausa. No guarda.</summary>
    private async Task<int> DetenerActivasAsync(MarketingAdAccount cuenta, MetaAdsCanal canal, CancellationToken ct)
    {
        var detenidas = 0;
        var activas = await _db.MarketingAdCampaigns.Where(x => x.AdAccountRefId == cuenta.Id && x.Estado == MarketingAdCampaignStatus.Activa).ToListAsync(ct);
        foreach (var c in activas.Where(c => c.ExternalCampaignId is not null))
        {
            var r = await EstadoEnMetaAsync(canal, c.ExternalCampaignId!, "PAUSED", ct);
            if (r.Ok)
            {
                c.Estado = MarketingAdCampaignStatus.Pausada;
                c.EstadoMeta = "CAMPAIGN_PAUSED";
                detenidas++;
            }
            else
            {
                c.Error = MarketingService.Clip("No se pudo pausar por el tope: " + r.Describe(), 1000);
            }
        }
        return detenidas;
    }

    private async Task<decimal> GastoMesDeAsync(Guid cuentaId, CancellationToken ct)
        => (await GastoMesPorCuentaAsync(ct)).TryGetValue(cuentaId, out var g) ? g : 0m;

    // ================================================================== creacion por pasos

    private sealed record Preparado(MetaAdsPieza Pieza, MetaAdsPedido Pedido, MarketingAdAccount Cuenta, MetaAdsCanal Canal, string Version, string Nombre);

    /// <summary>Junta pieza, cuenta y pedido y valida. Error legible o los datos listos para Meta.</summary>
    private async Task<(Preparado? Datos, string? Error)> PrepararAsync(PromocionarRequest req, CancellationToken ct, bool validarInicio = true)
    {
        var pub = await _db.MarketingPublications.AsNoTracking().Where(x => x.Id == req.PublicationId)
            .Select(x => new
            {
                x.Channel,
                x.Formato,
                x.Status,
                x.ExternalIds,
                x.MetaConnectionId,
                x.TextoCanal,
                Titulo = x.Post != null ? x.Post.Titulo : null,
                Texto = x.Post != null ? x.Post.Texto : null,
                Enlace = x.Post != null ? x.Post.Enlace : null
            }).FirstOrDefaultAsync(ct);
        if (pub is null) { return (null, "La publicacion no existe."); }
        if (pub.MetaConnectionId is not Guid connId) { return (null, "La publicacion no salio por una pagina de Meta conectada."); }
        var pagina = await _db.MarketingMetaConnections.AsNoTracking().FirstOrDefaultAsync(x => x.Id == connId, ct);
        if (pagina is null) { return (null, "La pagina de Facebook de esa publicacion ya no esta conectada."); }

        var texto = pub.TextoCanal ?? pub.Texto;
        var idExterno = pub.ExternalIds?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        var pieza = new MetaAdsPieza(pub.Channel, pub.Formato, pub.Status, idExterno, pagina.PageId, pagina.IgUserId, texto, TieneEnlace(pub.Enlace, texto));

        var (canal, error) = await ResolverCuentaAsync(req.AdAccountId, ct);
        if (canal is null) { return (null, error ?? "La cuenta publicitaria no esta disponible."); }
        var cuenta = canal.Cuenta;
        var gastoMes = (await GastoMesPorCuentaAsync(ct)).TryGetValue(cuenta.Id, out var g) ? g : 0m;
        var datosCuenta = new MetaAdsCuenta(cuenta.AdAccountId, cuenta.Moneda, cuenta.EstadoCuenta, cuenta.TieneMedioPago, cuenta.MinimoDiarioMinor,
            cuenta.TopeDiarioMax, cuenta.TopeMensual, cuenta.PausedAtUtc is not null);
        MetaAdsWhatsApp? wa = null;
        if (req.Objetivo == MarketingAdObjective.MensajesWhatsApp)
        {
            // ADR-0276: la linea sale del tenant (filtro global); se copia su numero, que es lo que Meta recibe.
            var linea = req.WhatsAppLineId is Guid lid
                ? await _db.WhatsAppLines.AsNoTracking().Where(x => x.Id == lid).Select(x => new { x.PhoneNumber }).FirstOrDefaultAsync(ct)
                : null;
            if (req.WhatsAppLineId is not null && linea is null) { return (null, "Esa linea de WhatsApp ya no existe."); }
            if (linea is not null)
            {
                var bienv = string.IsNullOrWhiteSpace(req.MensajeBienvenida) ? null : req.MensajeBienvenida.Trim();
                wa = new MetaAdsWhatsApp(MetaAdsRules.SoloDigitos(linea.PhoneNumber), bienv);
            }
        }
        var pedido = new MetaAdsPedido(req.Objetivo, req.PresupuestoTipo, Math.Round(req.Presupuesto, 2), req.InicioUtc, req.FinUtc, req.Publico, wa);
        var ahora = _clock.GetUtcNow();
        var err = MetaAdsRules.Validar(pieza, datosCuenta, pedido, validarInicio ? ahora : DateTimeOffset.MinValue.AddDays(1), gastoMes);
        if (err is not null) { return (null, err); }

        var tz = await ZonaAsync(cuenta.TenantId, ct);
        var nombre = MetaAdsRules.NombreCampana(pub.Titulo, TimeZoneInfo.ConvertTime(req.InicioUtc, tz));
        return (new Preparado(pieza, pedido, cuenta, canal, canal.Version, nombre), null);
    }

    /// <summary>
    /// Crea en Meta lo que falte (campana -> conjunto -> creativo -> anuncio), todo EN PAUSA, guardando cada id apenas
    /// llega. Si un paso falla: transitorio deja Borrador (reintentable), bloqueante pausa la cuenta y avisa, contenido
    /// deja Fallida con el motivo de Meta.
    /// </summary>
    private async Task<MarketingResult> EjecutarPasosAsync(MarketingAdCampaign camp, Preparado p, CancellationToken ct)
    {
        var v = p.Version;
        var act = p.Cuenta.AdAccountId;
        var pasos = new List<(Func<MetaAdsPaso> Armar, Func<string?> Leer, Action<string> Guardar)>
        {
            (() => MetaAdsRules.PasoCampana(v, act, camp.Nombre, p.Pedido.Objetivo), () => camp.ExternalCampaignId, id => camp.ExternalCampaignId = id),
            (() => MetaAdsRules.PasoConjunto(v, act, camp.Nombre, camp.ExternalCampaignId!, p.Pedido, p.Cuenta.Moneda, p.Pieza.Canal, p.Pieza.PageId),
                () => camp.ExternalAdSetId, id => camp.ExternalAdSetId = id),
            (() => MetaAdsRules.PasoCreativo(v, act, camp.Nombre, p.Pieza, p.Pedido), () => camp.ExternalCreativeId, id => camp.ExternalCreativeId = id),
            (() => MetaAdsRules.PasoAnuncio(v, act, camp.Nombre, camp.ExternalAdSetId!, camp.ExternalCreativeId!), () => camp.ExternalAdId, id => camp.ExternalAdId = id)
        };
        foreach (var (armar, leer, guardar) in pasos)
        {
            if (leer() is not null) { continue; }
            var paso = armar();
            var r = await _graph.SendAsync(new MetaRequest("POST", paso.Path, paso.Campos, p.Canal.Creds), ct);
            var id = r.Ok ? r.Str("id") : null;
            if (id is null)
            {
                var kind = r.Ok ? PublishErrorKind.Contenido : MetaAdsRules.ClasificarError(r.ErrorCode, r.ErrorSubcode, r.HttpStatus);
                camp.Error = MarketingService.Clip($"{paso.Nombre}: {(r.Ok ? "Meta no devolvio el id." : MetaAdsRules.ExplicarError(r))}", 1000);
                camp.Estado = kind == PublishErrorKind.Transitorio ? MarketingAdCampaignStatus.Borrador : MarketingAdCampaignStatus.Fallida;
                if (kind == PublishErrorKind.Bloqueante) { await ManejarBloqueanteAsync(p.Cuenta, r, ct); }
                await GuardarCampanaAsync(camp, ct);
                return MarketingResult.Mal(camp.Error!);
            }
            guardar(id);
            camp.Error = null;
            var g = await GuardarCampanaAsync(camp, ct);
            if (!g.Ok) { return g; }
        }
        camp.Estado = MarketingAdCampaignStatus.PendienteAprobacion;
        camp.EstadoMeta = "PAUSED";
        return await GuardarCampanaAsync(camp, ct);
    }

    // ================================================================== uso interno

    /// <summary>Cuenta + credencial descifrada. La pausa NO se valida aqui (se puede pausar o finalizar igual).</summary>
    private async Task<(MetaAdsCanal? Canal, string? Error)> ResolverCuentaAsync(Guid id, CancellationToken ct)
    {
        var c = await _db.MarketingAdAccounts.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (c is null) { return (null, "La cuenta publicitaria ya no esta conectada."); }
        if (string.IsNullOrEmpty(c.AccessTokenEncrypted)) { return (null, "La cuenta publicitaria no tiene token: reconectala."); }
        string token;
        try { token = _secrets.Unprotect(c.AccessTokenEncrypted); }
        catch { return (null, "No se pudo leer el token guardado: reconecta la cuenta publicitaria."); }
        var (_, secret) = await AppDeAsync(c, ct);
        var version = await _app.GraphVersionAsync(ct);
        return (new MetaAdsCanal(c, new MetaCreds(token, secret), version), null);
    }

    /// <summary>App para appsecret_proof y debug_token: la de la plataforma (OAuth) o la propia (manual); manual sin app va sin proof.</summary>
    private async Task<(string? AppId, string? Secret)> AppDeAsync(MarketingAdAccount c, CancellationToken ct)
    {
        if (c.Mode == MetaConnectionMode.OAuth)
        {
            var app = await _app.GetCredentialsAsync(ct);
            return (app?.AppId, app?.AppSecret);
        }
        if (string.IsNullOrEmpty(c.OwnAppSecretEncrypted)) { return (c.OwnAppId, null); }
        try { return (c.OwnAppId, _secrets.Unprotect(c.OwnAppSecretEncrypted)); }
        catch { return (c.OwnAppId, null); }
    }

    /// <summary>Si la cuenta esta pausada, deshabilitada o paso su tope del mes, no se gasta mas.</summary>
    private async Task<string?> ValidarParaGastarAsync(MarketingAdAccount cuenta, CancellationToken ct)
    {
        var err = MetaAdsRules.ValidarCuenta(new MetaAdsCuenta(cuenta.AdAccountId, cuenta.Moneda, cuenta.EstadoCuenta, cuenta.TieneMedioPago,
            cuenta.MinimoDiarioMinor, cuenta.TopeDiarioMax, cuenta.TopeMensual, cuenta.PausedAtUtc is not null));
        if (err is not null) { return err; }
        if (cuenta.TopeMensual is decimal tope)
        {
            var gasto = (await GastoMesPorCuentaAsync(ct)).TryGetValue(cuenta.Id, out var g) ? g : 0m;
            if (gasto >= tope) { return $"Ya se gasto el tope del mes ({MetaAdsRules.Formato(tope, cuenta.Moneda)}). Sube el tope o espera al proximo mes."; }
        }
        return null;
    }

    private Task<MetaResult> EstadoEnMetaAsync(MetaAdsCanal canal, string objetoId, string estado, CancellationToken ct)
        => _graph.SendAsync(new MetaRequest("POST", MetaGraph.Path(canal.Version, objetoId),
            new Dictionary<string, string> { ["status"] = estado }, canal.Creds), ct);

    /// <summary>Un error bloqueante (token, permisos, bloqueo) pausa la cuenta en ECOREX y avisa. No guarda.</summary>
    private async Task ManejarBloqueanteAsync(MarketingAdAccount cuenta, MetaResult r, CancellationToken ct)
    {
        if (r.Ok || cuenta.PausedAtUtc is not null) { return; }
        if (MetaAdsRules.ClasificarError(r.ErrorCode, r.ErrorSubcode, r.HttpStatus) != PublishErrorKind.Bloqueante) { return; }
        var motivo = (MetaAdsRules.EsErrorDeAcceso(r.ErrorCode) ? MetaAdsRules.MarcaPausaAcceso : string.Empty) + MetaAdsRules.ExplicarError(r);
        await PausarCuentaPorSistemaAsync(cuenta, motivo, detenerCampanas: false, ct);
    }

    private async Task<Dictionary<Guid, decimal>> GastoMesPorCuentaAsync(CancellationToken ct)
    {
        // Solo cifras leidas en el mes en curso: una promocion terminada deja de sincronizarse y su GastoMes queda con lo
        // de su ultimo mes; sumarla despues bloquearia la cuenta sin razon.
        var inicioMes = await InicioMesUtcAsync(ct);
        var filas = await _db.MarketingAdStats.AsNoTracking()
            .Where(s => s.ActualizadoAtUtc != null && s.ActualizadoAtUtc >= inicioMes)
            // Filtro global de tenant (y soft-delete: lo descartado nunca se activo, no gasto).
            .Join(_db.MarketingAdCampaigns, s => s.AdCampaignId, c => c.Id,
                (s, c) => new { c.AdAccountRefId, s.GastoMes })
            .ToListAsync(ct);
        return filas.GroupBy(x => x.AdAccountRefId).ToDictionary(g => g.Key, g => g.Sum(x => x.GastoMes));
    }

    /// <summary>Primer instante (UTC) del mes en curso en la zona de la empresa.</summary>
    private async Task<DateTimeOffset> InicioMesUtcAsync(CancellationToken ct)
    {
        var tz = _tenant.TenantId is Guid t ? await ZonaAsync(t, ct) : TimeZoneInfo.Utc;
        var local = TimeZoneInfo.ConvertTime(_clock.GetUtcNow(), tz);
        var inicio = new DateTime(local.Year, local.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(inicio, tz.GetUtcOffset(inicio)).ToUniversalTime();
    }

    private async Task<string> ResumenAsync(MetaAdsPedido p, MarketingAdAccount cuenta, CancellationToken ct)
    {
        var tz = await ZonaAsync(cuenta.TenantId, ct);
        var ini = TimeZoneInfo.ConvertTime(p.InicioUtc, tz);
        var fin = p.FinUtc is DateTimeOffset f ? TimeZoneInfo.ConvertTime(f, tz).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "sin fecha de fin";
        var monto = p.PresupuestoTipo == MarketingAdBudgetType.Diario
            ? $"hasta {MetaAdsRules.Formato(p.Presupuesto, cuenta.Moneda)} por dia"
            : $"hasta {MetaAdsRules.Formato(p.Presupuesto, cuenta.Moneda)} en total";
        var max = MetaAdsRules.GastoMaximo(p) is decimal m ? $" (maximo {MetaAdsRules.Formato(m, cuenta.Moneda)})" : " (sin fecha de fin: gasta cada dia hasta que la pauses)";
        var aviso = MetaAdsRules.AvisoCuenta(new MetaAdsCuenta(cuenta.AdAccountId, cuenta.Moneda, cuenta.EstadoCuenta, cuenta.TieneMedioPago,
            cuenta.MinimoDiarioMinor, cuenta.TopeDiarioMax, cuenta.TopeMensual, cuenta.PausedAtUtc is not null));
        var wa = p.WhatsApp is null ? string.Empty
            : $" Boton \"Enviar mensaje\": abre un chat de WhatsApp con +{p.WhatsApp.Numero}"
              + (string.IsNullOrWhiteSpace(p.WhatsApp.Bienvenida) ? "." : $" con el mensaje \"{p.WhatsApp.Bienvenida}\".");
        return $"Gastara {monto}{max} del {ini:dd/MM/yyyy HH:mm} al {fin}, en la cuenta {cuenta.Nombre} ({cuenta.AdAccountId}). "
            + $"Publico: {MetaAdsRules.DescribirPublico(p.Publico)}." + wa + (aviso is null ? string.Empty : " " + aviso);
    }

    private async Task<MarketingResult> GuardarCampanaAsync(MarketingAdCampaign c, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return MarketingResult.Bien(c.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MarketingResult.Mal("Otra persona (o la sincronizacion con Meta) cambio esta promocion al mismo tiempo. Recarga e intenta de nuevo.");
        }
    }

    private async Task<MarketingResult> GuardarCuentaAsync(MarketingAdAccount c, string accion, CancellationToken ct)
    {
        _audit.Write(_tenant.UserId ?? Guid.Empty, accion, nameof(MarketingAdAccount), c.Id, previousValue: null,
            newValue: new { c.AdAccountId, c.Nombre, c.Mode, c.TopeDiarioMax, c.TopeMensual, paused = c.PausedAtUtc is not null, c.IsDeleted },
            tenantId: c.TenantId);
        try
        {
            await _db.SaveChangesAsync(ct);
            return MarketingResult.Bien(c.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MarketingResult.Mal("Otra persona (o la sincronizacion con Meta) cambio esta cuenta al mismo tiempo. Recarga e intenta de nuevo.");
        }
    }

    private async Task AvisarAdminsAsync(Guid tenantId, string titulo, string cuerpo, CancellationToken ct)
    {
        var admins = await _db.TenantUsers.AsNoTracking()
            .Where(u => (u.TenantRole == TenantRole.Owner || u.TenantRole == TenantRole.Admin) && u.Status == PlatformUserStatus.Active)
            .Select(u => u.Id).ToListAsync(ct);
        foreach (var adminId in admins)
        {
            _db.Notifications.Add(new Notification
            {
                TenantId = tenantId,
                RecipientTenantUserId = adminId,
                Kind = NotificationKind.General,
                Title = MarketingService.Clip(titulo, 200)!,
                Body = MarketingService.Clip(cuerpo, 1000)!,
                LinkRoute = "/marketing?tab=anuncios",
                ActorName = "Publicidad en Meta"
            });
        }
    }

    private async Task<TimeZoneInfo> ZonaAsync(Guid tenantId, CancellationToken ct)
    {
        if (_zona is not null) { return _zona; }
        var tzId = await _db.Tenants.AsNoTracking().Where(x => x.Id == tenantId).Select(x => x.TimeZoneId).FirstOrDefaultAsync(ct);
        _zona = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        return _zona;
    }

    private async Task<string?> NombreActualAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid platformUserId) { return null; }
        var u = await _db.TenantUsers.AsNoTracking().Where(x => x.PlatformUserId == platformUserId)
            .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null }).FirstOrDefaultAsync(ct);
        return u is null ? null : MarketingService.Clip(string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, 150);
    }

    internal static bool TieneEnlace(string? enlace, string? texto)
        => !string.IsNullOrWhiteSpace(enlace)
            || (texto ?? string.Empty).Contains("http://", StringComparison.OrdinalIgnoreCase)
            || (texto ?? string.Empty).Contains("https://", StringComparison.OrdinalIgnoreCase);

    private static MetaAdAccountDto MapCuenta(MarketingAdAccount c, decimal gastoMes) => new(c.Id, c.AdAccountId, c.Nombre, c.Moneda, c.ZonaHoraria,
        c.EstadoCuenta, c.TieneMedioPago, c.MinimoDiarioMinor, c.Mode, !string.IsNullOrEmpty(c.OwnAppSecretEncrypted), c.TokenExpiresAtUtc, c.Scopes,
        c.LastValidatedAtUtc, c.MetaConnectionId, c.TopeDiarioMax, c.TopeMensual, c.PausedAtUtc, c.PausedReason, gastoMes, c.Version);

    private static (bool Valido, DateTimeOffset? Vence, IReadOnlyList<string> Scopes) LeerDebug(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return (false, null, Array.Empty<string>()); }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var d) || d.ValueKind != JsonValueKind.Object) { return (false, null, Array.Empty<string>()); }
            var valid = d.TryGetProperty("is_valid", out var v) && v.ValueKind == JsonValueKind.True;
            DateTimeOffset? exp = d.TryGetProperty("expires_at", out var x) && x.TryGetInt64(out var secs) && secs > 0 ? DateTimeOffset.FromUnixTimeSeconds(secs) : null;
            var scopes = d.TryGetProperty("scopes", out var s) && s.ValueKind == JsonValueKind.Array
                ? s.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList()
                : new List<string>();
            return (valid, exp, scopes);
        }
        catch (JsonException) { return (false, null, Array.Empty<string>()); }
    }
}
