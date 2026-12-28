using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0265: reglas PURAS de la publicidad pagada en Meta (sin red ni BD): publico, moneda, validaciones, topes,
// armado de las llamadas de la Marketing API y lectura de estado y cifras. Todo se prueba sin Meta.
// ===========================================================================

/// <summary>Ciudad del publico con su clave de Meta (de /search?type=adgeolocation).</summary>
public sealed record MetaAdsCiudad(string Key, string Nombre, string? Region = null, string? Pais = null);

/// <summary>
/// Publico de una promocion. <see cref="Genero"/>: 0 todos, 1 hombres, 2 mujeres (codigos de Meta). Si hay ciudades,
/// se usan ellas (radio de 17 km) y los paises solo cuentan los que no tengan ciudad elegida.
/// </summary>
public sealed record MetaAdsPublico(
    IReadOnlyList<string> Paises, IReadOnlyList<MetaAdsCiudad> Ciudades, int EdadMin = 18, int EdadMax = 65, int Genero = 0)
{
    public static MetaAdsPublico Colombia => new(new[] { "CO" }, Array.Empty<MetaAdsCiudad>());
}

/// <summary>Un paso de la creacion en Meta: nombre legible, ruta relativa y campos (sin token).</summary>
public sealed record MetaAdsPaso(string Nombre, string Path, IReadOnlyDictionary<string, string> Campos);

/// <summary>Lo que ECOREX necesita de la publicacion promocionada.</summary>
public sealed record MetaAdsPieza(
    MarketingChannel Canal, MarketingPublicationFormat? Formato, MarketingPublicationStatus Estado, string? IdExterno,
    string PageId, string? IgUserId, string? Texto, bool TieneEnlace);

/// <summary>Lo que ECOREX necesita de la cuenta publicitaria para validar (sin token).</summary>
public sealed record MetaAdsCuenta(
    string AdAccountId, string Moneda, int EstadoCuenta, bool TieneMedioPago, long? MinimoDiarioMinor, decimal? TopeDiarioMax,
    decimal? TopeMensual, bool Pausada);

/// <summary>Datos de la promocion tal como los pide el usuario.</summary>
public sealed record MetaAdsPedido(
    MarketingAdObjective Objetivo, MarketingAdBudgetType PresupuestoTipo, decimal Presupuesto, DateTimeOffset InicioUtc,
    DateTimeOffset? FinUtc, MetaAdsPublico Publico);

/// <summary>Cuenta publicitaria tal como la devuelve Meta.</summary>
public sealed record MetaCuentaLeida(string Id, string Nombre, string Moneda, string? Zona, int Estado, bool MedioPago, long? MinimoDiario);

/// <summary>Cifras leidas de /insights.</summary>
public sealed record MetaAdsCifras(decimal Gasto, long Impresiones, long Alcance, long Clics, long Resultados)
{
    public decimal? CostoPorResultado => Resultados > 0 ? Math.Round(Gasto / Resultados, 4) : null;
}

public static class MetaAdsRules
{
    public const int EdadMinima = 18;
    public const int EdadMaxima = 65;
    public const int MaxCiudades = 25;

    /// <summary>
    /// Monedas que Meta maneja SIN centavos (offset 1): el monto va tal cual. El resto va en centavos (offset 100).
    /// Fuente: tabla de monedas de la Marketing API.
    /// </summary>
    private static readonly HashSet<string> SinCentavos = new(StringComparer.OrdinalIgnoreCase)
    {
        "CLP", "COP", "CRC", "HUF", "ISK", "IDR", "JPY", "KRW", "PYG", "TWD", "VND"
    };

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    // ------------------------------------------------------------------ moneda

    public static int Offset(string? moneda) => moneda is not null && SinCentavos.Contains(moneda) ? 1 : 100;

    /// <summary>Monto en unidades de la moneda -> unidades menores de Meta (redondeo hacia abajo).</summary>
    public static long AMinor(decimal monto, string? moneda) => (long)Math.Floor(monto * Offset(moneda));

    public static decimal DeMinor(long minor, string? moneda) => (decimal)minor / Offset(moneda);

    public static string Formato(decimal monto, string? moneda)
        => $"{(Offset(moneda) == 1 ? monto.ToString("N0", CultureInfo.GetCultureInfo("es-CO")) : monto.ToString("N2", CultureInfo.GetCultureInfo("es-CO")))} {moneda}";

    // ------------------------------------------------------------------ publico

    public static string PublicoAJson(MetaAdsPublico p) => JsonSerializer.Serialize(p, Json);

    public static MetaAdsPublico PublicoDeJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return MetaAdsPublico.Colombia; }
        try
        {
            var p = JsonSerializer.Deserialize<MetaAdsPublico>(json, Json);
            return p is null ? MetaAdsPublico.Colombia
                : p with { Paises = p.Paises ?? Array.Empty<string>(), Ciudades = p.Ciudades ?? Array.Empty<MetaAdsCiudad>() };
        }
        catch (JsonException) { return MetaAdsPublico.Colombia; }
    }

    /// <summary>Texto corto del publico para la UI y el resumen de aprobacion.</summary>
    public static string DescribirPublico(MetaAdsPublico p)
    {
        var lugar = p.Ciudades.Count > 0
            ? string.Join(", ", p.Ciudades.Select(c => c.Nombre))
            : p.Paises.Count > 0 ? string.Join(", ", p.Paises) : "sin lugar";
        var genero = p.Genero switch { 1 => "hombres", 2 => "mujeres", _ => "todas las personas" };
        return $"{lugar}; {genero} de {p.EdadMin} a {(p.EdadMax >= EdadMaxima ? "65+" : p.EdadMax.ToString(CultureInfo.InvariantCulture))} a\u00f1os";
    }

    // ------------------------------------------------------------------ validacion

    /// <summary>Dias (redondeo hacia arriba, minimo 1) entre inicio y fin.</summary>
    public static int Dias(DateTimeOffset inicio, DateTimeOffset fin) => Math.Max(1, (int)Math.Ceiling((fin - inicio).TotalDays));

    /// <summary>Presupuesto equivalente por dia (el total se reparte entre los dias).</summary>
    public static decimal PorDia(MetaAdsPedido p)
        => p.PresupuestoTipo == MarketingAdBudgetType.Diario || p.FinUtc is not DateTimeOffset fin
            ? p.Presupuesto
            : Math.Round(p.Presupuesto / Dias(p.InicioUtc, fin), 2);

    /// <summary>Gasto maximo posible de la promocion (null si es diaria sin fecha fin).</summary>
    public static decimal? GastoMaximo(MetaAdsPedido p)
        => p.PresupuestoTipo == MarketingAdBudgetType.Total ? p.Presupuesto
            : p.FinUtc is DateTimeOffset fin ? p.Presupuesto * Dias(p.InicioUtc, fin) : null;

    /// <summary>Que publicaciones se pueden promocionar: publicadas en Facebook o Instagram, muro o reel, con id de Meta.</summary>
    public static string? ValidarPieza(MetaAdsPieza pieza)
    {
        if (pieza.Canal is not (MarketingChannel.Facebook or MarketingChannel.Instagram))
        {
            return "Solo se promocionan publicaciones de Facebook o Instagram.";
        }
        if (pieza.Estado != MarketingPublicationStatus.Publicada || string.IsNullOrWhiteSpace(pieza.IdExterno))
        {
            return "La publicacion aun no esta publicada en Meta.";
        }
        if (pieza.Formato == MarketingPublicationFormat.Historia)
        {
            return "Las historias no se promocionan desde ECOREX; usa una publicacion del muro o un reel.";
        }
        if (pieza.Canal == MarketingChannel.Instagram && string.IsNullOrWhiteSpace(pieza.IgUserId))
        {
            return "La pagina ya no tiene el Instagram vinculado: reconectala.";
        }
        return null;
    }

    /// <summary>
    /// Valida la promocion completa. Devuelve el primer problema en lenguaje simple o null si se puede crear.
    /// <paramref name="gastoMesActual"/> es lo ya gastado este mes en campanas de ECOREX de esa cuenta.
    /// </summary>
    public static string? Validar(MetaAdsPieza pieza, MetaAdsCuenta cuenta, MetaAdsPedido p, DateTimeOffset ahora, decimal gastoMesActual = 0)
    {
        var errPieza = ValidarPieza(pieza);
        if (errPieza is not null) { return errPieza; }
        var errCuenta = ValidarCuenta(cuenta);
        if (errCuenta is not null) { return errCuenta; }

        if (p.Objetivo == MarketingAdObjective.Trafico && !pieza.TieneEnlace)
        {
            return "El objetivo \"Visitas al enlace\" necesita que la publicacion tenga un enlace. Elige Alcance o Interaccion.";
        }
        if (p.Presupuesto <= 0) { return "Escribe el presupuesto."; }
        if (p.InicioUtc < ahora.AddMinutes(-10)) { return "La fecha de inicio ya paso."; }
        if (p.PresupuestoTipo == MarketingAdBudgetType.Total && p.FinUtc is null)
        {
            return "Con presupuesto total hay que poner la fecha de fin.";
        }
        if (p.FinUtc is DateTimeOffset fin && fin < p.InicioUtc.AddHours(24))
        {
            return "La promocion debe durar al menos 24 horas.";
        }

        var porDia = PorDia(p);
        if (cuenta.MinimoDiarioMinor is long min && AMinor(porDia, cuenta.Moneda) < min)
        {
            return $"Meta pide al menos {Formato(DeMinor(min, cuenta.Moneda), cuenta.Moneda)} por dia en esta cuenta.";
        }
        if (cuenta.TopeDiarioMax is decimal tope && porDia > tope)
        {
            return $"El presupuesto por dia ({Formato(porDia, cuenta.Moneda)}) pasa el tope de la empresa ({Formato(tope, cuenta.Moneda)}).";
        }
        if (cuenta.TopeMensual is decimal mes && gastoMesActual >= mes)
        {
            return $"Ya se gasto el tope del mes ({Formato(mes, cuenta.Moneda)}). Sube el tope en la cuenta o espera al proximo mes.";
        }

        var pub = p.Publico;
        if (pub.Paises.Count == 0 && pub.Ciudades.Count == 0) { return "Elige al menos un pais o una ciudad."; }
        if (pub.Ciudades.Count > MaxCiudades) { return $"Maximo {MaxCiudades} ciudades."; }
        if (pub.Paises.Any(x => x.Length != 2 || !x.All(char.IsLetter))) { return "Los paises van con su codigo de 2 letras (ej. CO)."; }
        if (pub.EdadMin < EdadMinima || pub.EdadMax > EdadMaxima || pub.EdadMin > pub.EdadMax)
        {
            return $"La edad va de {EdadMinima} a {EdadMaxima} y la minima no puede pasar la maxima.";
        }
        if (pub.Genero is < 0 or > 2) { return "Genero no valido."; }
        return null;
    }

    /// <summary>Si la cuenta puede crear o activar campanas.</summary>
    public static string? ValidarCuenta(MetaAdsCuenta cuenta)
    {
        if (cuenta.Pausada) { return "La cuenta publicitaria esta pausada en ECOREX. Reanudala primero."; }
        if (cuenta.EstadoCuenta != 1) { return "Meta dice que la cuenta publicitaria no esta activa: " + DescribirEstadoCuenta(cuenta.EstadoCuenta) + "."; }
        // Decision del usuario (2026-12-27): sin los dos topes de la empresa no se crea ni se activa nada.
        if (cuenta.TopeDiarioMax is null || cuenta.TopeMensual is null) { return SinTopes; }
        return null;
    }

    /// <summary>Mensaje cuando la cuenta aun no tiene los topes de gasto (por dia y del mes).</summary>
    public const string SinTopes = "Esta cuenta publicitaria aun no tiene topes de gasto. Quien aprueba promociones debe ponerlos en Conexiones -> Topes (maximo por dia y maximo del mes).";

    /// <summary>
    /// Aviso (no bloquea): Meta no reporto medio de pago. Puede ser un pago del negocio que la API no expone; si de
    /// verdad falta, Meta deja el anuncio en "Falta medio de pago" y no gasta.
    /// </summary>
    public static string? AvisoCuenta(MetaAdsCuenta cuenta)
        => cuenta.TieneMedioPago ? null : "Meta no reporta un medio de pago en esta cuenta: sin el, el anuncio no se muestra. Revisalo en el Administrador de anuncios.";

    // ------------------------------------------------------------------ cuenta publicitaria (lectura de Meta)

    /// <summary>Campos que se leen de una cuenta publicitaria.</summary>
    public const string CamposCuenta = "id,name,currency,timezone_name,account_status,funding_source,min_daily_budget";

    /// <summary>"1234" o "act_1234" -> "act_1234"; null si no es un id valido.</summary>
    public static string? NormalizarCuenta(string? id)
    {
        var v = (id ?? string.Empty).Trim();
        if (v.StartsWith("act_", StringComparison.OrdinalIgnoreCase)) { v = v[4..]; }
        return v.Length is > 0 and <= 30 && v.All(char.IsDigit) ? "act_" + v : null;
    }

    public static MetaCuentaLeida? LeerCuenta(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            return CuentaDe(doc.RootElement);
        }
        catch (JsonException) { return null; }
    }

    public static IReadOnlyList<MetaCuentaLeida> LeerCuentas(string? json)
    {
        var list = new List<MetaCuentaLeida>();
        if (string.IsNullOrWhiteSpace(json)) { return list; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
            {
                foreach (var e in data.EnumerateArray())
                {
                    if (CuentaDe(e) is { } c) { list.Add(c); }
                }
            }
        }
        catch (JsonException) { }
        return list;
    }

    private static MetaCuentaLeida? CuentaDe(JsonElement e)
    {
        if (e.ValueKind != JsonValueKind.Object) { return null; }
        var id = NormalizarCuenta(e.TryGetProperty("id", out var i) ? MetaGraph.AsText(i) : null);
        if (id is null) { return null; }
        var nombre = e.TryGetProperty("name", out var n) ? n.GetString() : null;
        var moneda = e.TryGetProperty("currency", out var c) ? c.GetString() : null;
        var zona = e.TryGetProperty("timezone_name", out var z) ? z.GetString() : null;
        var estado = e.TryGetProperty("account_status", out var st) && st.TryGetInt32(out var sv) ? sv : 1;
        var pago = e.TryGetProperty("funding_source", out var f) && !string.IsNullOrWhiteSpace(MetaGraph.AsText(f));
        long? minimo = e.TryGetProperty("min_daily_budget", out var md)
            && long.TryParse(MetaGraph.AsText(md), NumberStyles.Integer, CultureInfo.InvariantCulture, out var mv) && mv > 0 ? mv : null;
        return new MetaCuentaLeida(id, string.IsNullOrWhiteSpace(nombre) ? id : nombre, string.IsNullOrWhiteSpace(moneda) ? "USD" : moneda.ToUpperInvariant(),
            zona, estado, pago, minimo);
    }

    /// <summary>Copia lo leido de Meta en la entidad (no toca token, topes ni pausa).</summary>
    public static void Aplicar(MarketingAdAccount a, MetaCuentaLeida c)
    {
        a.AdAccountId = c.Id;
        a.Nombre = c.Nombre.Length > 200 ? c.Nombre[..200] : c.Nombre;
        a.Moneda = c.Moneda.Length > 3 ? c.Moneda[..3] : c.Moneda;
        a.ZonaHoraria = c.Zona is { Length: > 64 } ? c.Zona[..64] : c.Zona;
        a.EstadoCuenta = c.Estado;
        a.TieneMedioPago = c.MedioPago;
        a.MinimoDiarioMinor = c.MinimoDiario;
    }

    public static string DescribirEstadoCuenta(int estado) => estado switch
    {
        1 => "activa",
        2 => "deshabilitada",
        3 => "con pagos pendientes",
        7 => "en revision de riesgo",
        8 => "pendiente de pago",
        9 => "en periodo de gracia",
        100 => "en proceso de cierre",
        101 => "cerrada",
        _ => "estado " + estado.ToString(CultureInfo.InvariantCulture)
    };

    // ------------------------------------------------------------------ armado de llamadas

    /// <summary>Objetivo de ECOREX -> (objective, optimization_goal, billing_event, destination_type).</summary>
    public static (string Objective, string Optimizacion, string Cobro, string? Destino) MapearObjetivo(MarketingAdObjective o) => o switch
    {
        MarketingAdObjective.Interaccion => ("OUTCOME_ENGAGEMENT", "POST_ENGAGEMENT", "IMPRESSIONS", "ON_POST"),
        MarketingAdObjective.Trafico => ("OUTCOME_TRAFFIC", "LINK_CLICKS", "IMPRESSIONS", null),
        _ => ("OUTCOME_AWARENESS", "REACH", "IMPRESSIONS", null)
    };

    /// <summary>
    /// object_story_id de una publicacion de Facebook: Meta lo pide como "{pagina}_{publicacion}". El feed ya lo
    /// devuelve asi; fotos y videos pueden traer solo el id: se antepone la pagina.
    /// </summary>
    public static string ObjectStoryId(string pageId, string idExterno)
        => idExterno.Contains('_', StringComparison.Ordinal) ? idExterno : $"{pageId}_{idExterno}";

    /// <summary>targeting de Meta en JSON (lugar, edad, genero, red donde se muestra).</summary>
    public static string Targeting(MetaAdsPublico p, MarketingChannel canal)
    {
        var geo = new Dictionary<string, object>();
        if (p.Ciudades.Count > 0)
        {
            geo["cities"] = p.Ciudades.Select(c => new Dictionary<string, object> { ["key"] = c.Key, ["radius"] = 17, ["distance_unit"] = "kilometer" }).ToList();
            var paisesSinCiudad = p.Paises.Where(x => !p.Ciudades.Any(c => string.Equals(c.Pais, x, StringComparison.OrdinalIgnoreCase))).ToList();
            if (paisesSinCiudad.Count > 0) { geo["countries"] = paisesSinCiudad.Select(x => x.ToUpperInvariant()).ToList(); }
        }
        else
        {
            geo["countries"] = p.Paises.Select(x => x.ToUpperInvariant()).ToList();
        }
        var t = new Dictionary<string, object>
        {
            ["geo_locations"] = geo,
            ["age_min"] = p.EdadMin,
            ["age_max"] = p.EdadMax,
            // Sin "Advantage+ audience": Meta respeta el publico elegido tal cual.
            ["targeting_automation"] = new Dictionary<string, object> { ["advantage_audience"] = 0 }
        };
        if (p.Genero is 1 or 2) { t["genders"] = new[] { p.Genero }; }
        if (canal == MarketingChannel.Instagram)
        {
            t["publisher_platforms"] = new[] { "instagram" };
            t["instagram_positions"] = new[] { "stream" };
        }
        else
        {
            t["publisher_platforms"] = new[] { "facebook" };
            t["facebook_positions"] = new[] { "feed" };
        }
        return JsonSerializer.Serialize(t);
    }

    public static string Unix(DateTimeOffset t) => t.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    public static MetaAdsPaso PasoCampana(string version, string act, string nombre, MarketingAdObjective objetivo)
        => new("Campana", MetaGraph.Path(version, $"{act}/campaigns"), new Dictionary<string, string>
        {
            ["name"] = nombre,
            ["objective"] = MapearObjetivo(objetivo).Objective,
            ["status"] = "PAUSED",
            ["buying_type"] = "AUCTION",
            ["special_ad_categories"] = "[]",
            ["is_adset_budget_sharing_enabled"] = "false"
        });

    public static MetaAdsPaso PasoConjunto(string version, string act, string nombre, string campaignId, MetaAdsPedido p,
        string moneda, MarketingChannel canal, string pageId)
    {
        var (_, optimizacion, cobro, destino) = MapearObjetivo(p.Objetivo);
        var campos = new Dictionary<string, string>
        {
            ["name"] = nombre,
            ["campaign_id"] = campaignId,
            ["billing_event"] = cobro,
            ["optimization_goal"] = optimizacion,
            ["bid_strategy"] = "LOWEST_COST_WITHOUT_CAP",
            ["targeting"] = Targeting(p.Publico, canal),
            ["start_time"] = Unix(p.InicioUtc),
            ["status"] = "PAUSED"
        };
        var minor = AMinor(p.Presupuesto, moneda).ToString(CultureInfo.InvariantCulture);
        if (p.PresupuestoTipo == MarketingAdBudgetType.Total) { campos["lifetime_budget"] = minor; }
        else { campos["daily_budget"] = minor; }
        if (p.FinUtc is DateTimeOffset fin) { campos["end_time"] = Unix(fin); }
        if (destino is not null) { campos["destination_type"] = destino; }
        if (p.Objetivo != MarketingAdObjective.Trafico)
        {
            campos["promoted_object"] = JsonSerializer.Serialize(new Dictionary<string, string> { ["page_id"] = pageId });
        }
        return new("Conjunto de anuncios", MetaGraph.Path(version, $"{act}/adsets"), campos);
    }

    public static MetaAdsPaso PasoCreativo(string version, string act, string nombre, MetaAdsPieza pieza)
    {
        var campos = new Dictionary<string, string> { ["name"] = nombre };
        if (pieza.Canal == MarketingChannel.Instagram)
        {
            // Publicacion existente de Instagram: la pagina, la cuenta de Instagram y el id del medio.
            campos["object_id"] = pieza.PageId;
            campos["instagram_user_id"] = pieza.IgUserId ?? string.Empty;
            campos["source_instagram_media_id"] = pieza.IdExterno ?? string.Empty;
        }
        else
        {
            campos["object_story_id"] = ObjectStoryId(pieza.PageId, pieza.IdExterno ?? string.Empty);
        }
        return new("Creativo", MetaGraph.Path(version, $"{act}/adcreatives"), campos);
    }

    public static MetaAdsPaso PasoAnuncio(string version, string act, string nombre, string adSetId, string creativeId)
        => new("Anuncio", MetaGraph.Path(version, $"{act}/ads"), new Dictionary<string, string>
        {
            ["name"] = nombre,
            ["adset_id"] = adSetId,
            ["creative"] = JsonSerializer.Serialize(new Dictionary<string, string> { ["creative_id"] = creativeId }),
            ["status"] = "PAUSED"
        });

    /// <summary>Las 4 llamadas para el Simular, con ids de relleno donde Meta aun no ha respondido.</summary>
    public static IReadOnlyList<MetaAdsPaso> Simular(string version, string act, string nombre, MetaAdsPieza pieza, MetaAdsPedido p, string moneda)
        => new[]
        {
            PasoCampana(version, act, nombre, p.Objetivo),
            PasoConjunto(version, act, nombre, "{id de la campana}", p, moneda, pieza.Canal, pieza.PageId),
            PasoCreativo(version, act, nombre, pieza),
            PasoAnuncio(version, act, nombre, "{id del conjunto}", "{id del creativo}")
        };

    /// <summary>Texto legible de un paso (para el Simular y la bitacora). Nunca lleva token.</summary>
    public static string Describir(MetaAdsPaso paso)
        => $"POST {paso.Path}\n" + string.Join("\n", paso.Campos.Select(kv => $"  {kv.Key} = {kv.Value}"));

    /// <summary>Nombre de la campana en Meta: "ECOREX - {titulo} - {fecha}" (max 200).</summary>
    public static string NombreCampana(string? titulo, DateTimeOffset inicioLocal)
    {
        var t = string.IsNullOrWhiteSpace(titulo) ? "Promocion" : titulo.Trim();
        var n = $"ECOREX - {t} - {inicioLocal:yyyy-MM-dd}";
        return n.Length > 200 ? n[..200] : n;
    }

    // ------------------------------------------------------------------ lectura de estado y cifras

    /// <summary>
    /// Estado de ECOREX segun el effective_status del anuncio. Null = no cambia. Las pausas se respetan solo si
    /// ECOREX la creia activa (alguien la pauso en Meta); un rechazo o un archivo siempre manda.
    /// </summary>
    public static MarketingAdCampaignStatus? EstadoDesdeMeta(MarketingAdCampaignStatus actual, string? efectivo)
    {
        if (string.IsNullOrWhiteSpace(efectivo)) { return null; }
        return efectivo.ToUpperInvariant() switch
        {
            "DISAPPROVED" => MarketingAdCampaignStatus.Rechazada,
            "ARCHIVED" or "DELETED" => MarketingAdCampaignStatus.Finalizada,
            "PAUSED" or "CAMPAIGN_PAUSED" or "ADSET_PAUSED" when actual == MarketingAdCampaignStatus.Activa => MarketingAdCampaignStatus.Pausada,
            "ACTIVE" when actual is MarketingAdCampaignStatus.Pausada or MarketingAdCampaignStatus.Rechazada => MarketingAdCampaignStatus.Activa,
            _ => null
        };
    }

    public static string DescribirEstadoMeta(string? efectivo) => (efectivo ?? string.Empty).ToUpperInvariant() switch
    {
        "ACTIVE" => "Activa en Meta",
        "PAUSED" or "CAMPAIGN_PAUSED" or "ADSET_PAUSED" => "En pausa en Meta",
        "PENDING_REVIEW" or "IN_PROCESS" => "En revision de Meta",
        "PREAPPROVED" => "Preaprobada por Meta",
        "DISAPPROVED" => "Rechazada por Meta",
        "WITH_ISSUES" => "Con problemas en Meta",
        "PENDING_BILLING_INFO" => "Falta medio de pago en Meta",
        "ARCHIVED" or "DELETED" => "Archivada en Meta",
        "" => "Sin estado de Meta",
        var x => x
    };

    /// <summary>Que accion de /insights cuenta como resultado segun el objetivo (null = el alcance).</summary>
    public static string? AccionResultado(MarketingAdObjective o) => o switch
    {
        MarketingAdObjective.Interaccion => "post_engagement",
        MarketingAdObjective.Trafico => "link_click",
        _ => null
    };

    /// <summary>Lee el primer renglon de /insights. Null si no hay datos (aun no gasta) o el JSON no sirve.</summary>
    public static MetaAdsCifras? LeerCifras(string? json, MarketingAdObjective objetivo)
    {
        if (string.IsNullOrWhiteSpace(json)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) { return null; }
            foreach (var r in data.EnumerateArray())
            {
                var gasto = Dec(r, "spend");
                var imp = Long(r, "impressions");
                var alcance = Long(r, "reach");
                var clics = Long(r, "clicks");
                var accion = AccionResultado(objetivo);
                long resultados = alcance;
                if (accion is not null)
                {
                    resultados = 0;
                    if (r.TryGetProperty("actions", out var acts) && acts.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var a in acts.EnumerateArray())
                        {
                            if (a.TryGetProperty("action_type", out var at) && at.GetString() == accion) { resultados += Long(a, "value"); }
                        }
                    }
                }
                return new MetaAdsCifras(gasto, imp, alcance, clics, resultados);
            }
            return new MetaAdsCifras(0, 0, 0, 0, 0);
        }
        catch (JsonException) { return null; }
    }

    /// <summary>effective_status y, si hay rechazo, el motivo de ad_review_feedback (texto plano).</summary>
    public static (string? Efectivo, string? Motivo) LeerEstadoAnuncio(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return (null, null); }
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            var ef = r.TryGetProperty("effective_status", out var e) ? e.GetString() : null;
            string? motivo = null;
            if (r.TryGetProperty("ad_review_feedback", out var fb) && fb.ValueKind == JsonValueKind.Object)
            {
                var partes = new List<string>();
                foreach (var grupo in fb.EnumerateObject())
                {
                    if (grupo.Value.ValueKind != JsonValueKind.Object) { continue; }
                    foreach (var item in grupo.Value.EnumerateObject())
                    {
                        partes.Add(item.Value.ValueKind == JsonValueKind.String ? $"{item.Name}: {item.Value.GetString()}" : item.Name);
                    }
                }
                motivo = partes.Count == 0 ? null : string.Join(" | ", partes);
            }
            return (ef, motivo);
        }
        catch (JsonException) { return (null, null); }
    }

    /// <summary>Clasificacion de errores para anuncios: la de publicacion mas 270 (la app no tiene acceso a anuncios).</summary>
    public static PublishErrorKind ClasificarError(int? code, int? subcode, int httpStatus)
        => code == 270 ? PublishErrorKind.Bloqueante : MetaErrorPolicy.Clasificar(code, subcode, httpStatus);

    /// <summary>Marca en el motivo de pausa cuando la causa fue el acceso (token o permisos): reconectar la resuelve.</summary>
    public const string MarcaPausaAcceso = "Falla de acceso a Meta (token o permisos): ";

    /// <summary>Errores que se arreglan reconectando la cuenta: token vencido o revocado, sesion, permisos.</summary>
    public static bool EsErrorDeAcceso(int? code) => code is 190 or 102 or 10 || code is >= 200 and <= 299;

    /// <summary>
    /// Decision del usuario (2026-12-27): reconectar una cuenta solo quita la pausa si la causa fue el acceso. Una pausa
    /// manual, por cuenta deshabilitada o por tope del mes se conserva: reanudarla pide el permiso de aprobar.
    /// </summary>
    public static bool ReconectarQuitaPausa(string? motivoPausa)
        => motivoPausa is not null && motivoPausa.Contains(MarcaPausaAcceso, StringComparison.Ordinal);

    /// <summary>Subcodigo de Meta: la publicacion se creo con una app en modo desarrollo y no se puede promocionar.</summary>
    public const int AppEnDesarrolloSubcode = 1885183;

    /// <summary>Mensaje para el usuario ante un error de Meta en anuncios.</summary>
    public static string ExplicarError(MetaResult r)
    {
        var kind = ClasificarError(r.ErrorCode, r.ErrorSubcode, r.HttpStatus);
        var pre = r.ErrorCode switch
        {
            270 => "La app de Meta aun no tiene acceso a anuncios para esta cuenta (permiso ads_management o revision de Meta pendiente). ",
            190 => "El acceso a la cuenta publicitaria vencio o se revoco: reconectala. ",
            // Publicacion hecha con una app de Meta en modo desarrollo (visto con Instagram en la prueba real de BITCODE).
            _ when r.ErrorSubcode == AppEnDesarrolloSubcode => "Meta no deja promocionar una publicacion hecha con una app en modo desarrollo: hay que publicar la app de Meta (modo Live). ",
            _ when kind == PublishErrorKind.Transitorio => "Meta no respondio o pidio bajar el ritmo; intenta de nuevo en unos minutos. ",
            _ => string.Empty
        };
        return pre + r.Describe();
    }

    private static decimal Dec(JsonElement e, string p)
        => e.TryGetProperty(p, out var v) && decimal.TryParse(MetaGraph.AsText(v), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;

    private static long Long(JsonElement e, string p)
        => e.TryGetProperty(p, out var v) && long.TryParse(MetaGraph.AsText(v), NumberStyles.Integer, CultureInfo.InvariantCulture, out var l) ? l : 0L;
}
