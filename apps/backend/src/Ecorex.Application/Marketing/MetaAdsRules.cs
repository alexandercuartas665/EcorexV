using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0265: reglas PURAS de la publicidad pagada en Meta (sin red ni BD): publico, moneda, validaciones, topes,
// armado de las llamadas de la Marketing API y lectura de estado y cifras. Todo se prueba sin Meta.
// ===========================================================================

/// <summary>Ciudad del publico con su clave de Meta (de /search?type=adgeolocation).</summary>
public sealed record MetaAdsCiudad(string Key, string Nombre, string? Region = null, string? Pais = null);

/// <summary>
/// Tipo de un perfil de Meta (segmentacion detallada). Cada uno va a su propia llave del targeting: intereses a
/// "interests", cargos a "work_positions", industrias a "industries" y comportamientos a "behaviors".
/// </summary>
public enum MetaAdsPerfilTipo
{
    Interes = 0,
    Cargo = 1,
    Industria = 2,
    Comportamiento = 3
}

/// <summary>
/// Perfil de Meta elegido para el publico (interes, cargo, industria o comportamiento) con su id de Meta. Tamano es el
/// tamano aproximado del publico que Meta reporto al buscarlo (solo informativo).
/// </summary>
public sealed record MetaAdsPerfil(MetaAdsPerfilTipo Tipo, string Id, string Nombre, long? Tamano = null);

/// <summary>
/// Publico de una promocion. <see cref="Genero"/>: 0 todos, 1 hombres, 2 mujeres (codigos de Meta). Si hay ciudades,
/// se usan ellas (radio de 17 km) y los paises solo cuentan los que no tengan ciudad elegida. <see cref="Perfiles"/>
/// (ADR-0273): intereses, cargos, industrias o comportamientos de Meta; el anuncio llega a quien cumpla AL MENOS UNO.
/// </summary>
public sealed record MetaAdsPublico(
    IReadOnlyList<string> Paises, IReadOnlyList<MetaAdsCiudad> Ciudades, int EdadMin = 18, int EdadMax = 65, int Genero = 0,
    IReadOnlyList<MetaAdsPerfil>? Perfiles = null)
{
    public static MetaAdsPublico Colombia => new(new[] { "CO" }, Array.Empty<MetaAdsCiudad>());

    /// <summary>Perfiles sin null (los publicos guardados antes de ADR-0273 no los traen).</summary>
    public IReadOnlyList<MetaAdsPerfil> PerfilesOVacio => Perfiles ?? Array.Empty<MetaAdsPerfil>();
}

/// <summary>Perfil encontrado en Meta al buscar (para elegirlo). Ruta: categoria de Meta, ej. "Negocios > Salud".</summary>
public sealed record MetaPerfilHallado(MetaAdsPerfilTipo Tipo, string Id, string Nombre, string? Ruta, long? Tamano)
{
    public MetaAdsPerfil AlPublico() => new(Tipo, Id, Nombre, Tamano);
}

/// <summary>Resultado de buscar perfiles en Meta: lo hallado y, si Meta fallo en todo, el motivo explicado.</summary>
public sealed record MetaBusquedaPerfiles(IReadOnlyList<MetaPerfilHallado> Perfiles, string? Error = null)
{
    public static readonly MetaBusquedaPerfiles Vacia = new(Array.Empty<MetaPerfilHallado>());
}

/// <summary>Lo que la IA propone buscar en Meta para un cliente ideal (terminos, no ids).</summary>
public sealed record MetaSugerenciaIa(
    IReadOnlyList<string> Intereses, IReadOnlyList<string> Cargos, IReadOnlyList<string> Industrias, int? EdadMin, int? EdadMax,
    string? Explicacion, IReadOnlyList<int>? IndustriasNumeros = null)
{
    /// <summary>Numeros (desde 1) de la lista de industrias de Meta que eligio la IA; vacio si eligio por nombre.</summary>
    public IReadOnlyList<int> IndustriasNumerosOVacio => IndustriasNumeros ?? Array.Empty<int>();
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
    DateTimeOffset? FinUtc, MetaAdsPublico Publico, MetaAdsWhatsApp? WhatsApp = null);

/// <summary>
/// ADR-0276: a que WhatsApp lleva el anuncio (solo objetivo MensajesWhatsApp). Numero con indicativo, solo digitos;
/// Bienvenida es el texto que el cliente ve escrito al abrir el chat (opcional).
/// </summary>
public sealed record MetaAdsWhatsApp(string Numero, string? Bienvenida = null);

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

    /// <summary>Maximo de perfiles (intereses, cargos, industrias, comportamientos) por publico.</summary>
    public const int MaxPerfiles = 25;

    /// <summary>Largo maximo del publico en JSON (columna de 4000).</summary>
    public const int MaxPublicoJson = 4000;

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
                : p with
                {
                    Paises = p.Paises ?? Array.Empty<string>(),
                    Ciudades = p.Ciudades ?? Array.Empty<MetaAdsCiudad>(),
                    Perfiles = p.Perfiles is { Count: > 0 } ? p.Perfiles : null
                };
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
        var texto = $"{lugar}; {genero} de {p.EdadMin} a {(p.EdadMax >= EdadMaxima ? "65+" : p.EdadMax.ToString(CultureInfo.InvariantCulture))} a\u00f1os";
        var perfiles = p.PerfilesOVacio;
        if (perfiles.Count == 0) { return texto; }
        var nombres = string.Join(", ", perfiles.Take(6).Select(x => x.Nombre));
        var resto = perfiles.Count > 6 ? $" y {perfiles.Count - 6} mas" : string.Empty;
        return $"{texto}; con al menos uno de estos perfiles: {nombres}{resto}";
    }

    /// <summary>
    /// Lee la respuesta de /search de Meta (adinterest, adworkposition o adTargetingCategory) como perfiles. Con
    /// <paramref name="filtro"/> se quedan solo los que lo contienen en el nombre (las categorias de Meta no se buscan
    /// por texto: llega la lista entera). Sin tildes ni mayusculas para comparar.
    /// </summary>
    public static List<MetaPerfilHallado> LeerPerfiles(string? body, MetaAdsPerfilTipo tipo, string? filtro = null, int max = 10)
    {
        var lista = new List<MetaPerfilHallado>();
        if (string.IsNullOrWhiteSpace(body)) { return lista; }
        var f = SinTildes(filtro);
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) { return lista; }
            foreach (var e in data.EnumerateArray())
            {
                var id = e.TryGetProperty("id", out var i) ? MetaGraph.AsText(i) : null;
                var nombre = e.TryGetProperty("name", out var n) ? n.GetString() : null;
                if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(nombre) || !id.All(char.IsDigit)) { continue; }
                if (f.Length > 0 && !SinTildes(nombre).Contains(f, StringComparison.Ordinal)) { continue; }
                string? ruta = null;
                if (e.TryGetProperty("path", out var pa) && pa.ValueKind == JsonValueKind.Array)
                {
                    ruta = string.Join(" > ", pa.EnumerateArray().Select(x => x.GetString()).Where(x => !string.IsNullOrWhiteSpace(x)));
                }
                long? tam = Numero(e, "audience_size_upper_bound") ?? Numero(e, "audience_size") ?? Numero(e, "coverage");
                if (lista.Any(x => x.Id == id)) { continue; }
                lista.Add(new MetaPerfilHallado(tipo, id, nombre.Trim(), string.IsNullOrWhiteSpace(ruta) ? null : ruta, tam));
                if (lista.Count >= max) { break; }
            }
        }
        catch (JsonException) { }
        return lista;
    }

    private static long? Numero(JsonElement e, string campo)
        => e.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) && n > 0 ? n : null;

    /// <summary>Texto en minusculas y sin tildes, para comparar nombres de Meta con lo que escribe el usuario.</summary>
    public static string SinTildes(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) { return string.Empty; }
        var d = texto.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sb = new System.Text.StringBuilder(d.Length);
        foreach (var ch in d)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) { sb.Append(ch); }
        }
        return sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
    }

    /// <summary>
    /// Lee la respuesta de la IA al pedirle un publico. Espera un JSON con "intereses", "cargos", "industrias"
    /// (listas de terminos de busqueda), "edad_min", "edad_max" y "explicacion"; tolera texto o ``` alrededor.
    /// </summary>
    public static MetaSugerenciaIa? LeerSugerenciaIa(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) { return null; }
        var ini = texto.IndexOf('{');
        var fin = texto.LastIndexOf('}');
        if (ini < 0 || fin <= ini) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(texto[ini..(fin + 1)]);
            var r = doc.RootElement;
            static List<string> Lista(JsonElement r, string campo)
                => r.TryGetProperty(campo, out var a) && a.ValueKind == JsonValueKind.Array
                    ? a.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!.Trim())
                        .Where(x => x.Length is > 1 and <= 60).Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToList()
                    : new List<string>();
            static int? Edad(JsonElement r, string campo)
                => r.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)
                    ? Math.Clamp(n, EdadMinima, EdadMaxima) : null;
            var expl = r.TryGetProperty("explicacion", out var ex) && ex.ValueKind == JsonValueKind.String ? ex.GetString()?.Trim() : null;
            // Con la lista de Meta en el prompt, "industrias" llega como numeros de esa lista.
            var numeros = r.TryGetProperty("industrias", out var ni) && ni.ValueKind == JsonValueKind.Array
                ? ni.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number && x.TryGetInt32(out _)).Select(x => x.GetInt32())
                    .Where(x => x > 0).Distinct().Take(8).ToList()
                : new List<int>();
            var s = new MetaSugerenciaIa(Lista(r, "intereses"), Lista(r, "cargos"), Lista(r, "industrias"), Edad(r, "edad_min"), Edad(r, "edad_max"),
                string.IsNullOrWhiteSpace(expl) ? null : expl.Length > 600 ? expl[..600] : expl, numeros);
            if (s is { EdadMin: int a, EdadMax: int b } && a > b) { s = s with { EdadMin = b, EdadMax = a }; }
            return s.Intereses.Count + s.Cargos.Count + s.Industrias.Count + numeros.Count == 0 ? null : s;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Industrias elegidas por numero (desde 1) de la lista de Meta que vio la IA. Solo valen los numeros que existen en
    /// la lista; sin repetir, en el orden de la IA.
    /// </summary>
    public static List<MetaPerfilHallado> ElegirPorNumero(IReadOnlyList<MetaPerfilHallado> lista, IEnumerable<int> numeros)
        => numeros.Where(n => n >= 1 && n <= lista.Count).Distinct().Select(n => lista[n - 1]).ToList();

    /// <summary>
    /// Cruza los nombres que eligio la IA con la lista completa de una categoria de Meta (industrias). Primero el nombre
    /// exacto (sin tildes ni mayusculas); si no, hasta 2 nombres que contengan el termino. Sin repetir, en el orden de la IA.
    /// </summary>
    public static List<MetaPerfilHallado> ElegirCategorias(IReadOnlyList<MetaPerfilHallado> lista, IEnumerable<string> elegidos)
    {
        var res = new List<MetaPerfilHallado>();
        foreach (var e in elegidos)
        {
            var k = SinTildes(e);
            if (k.Length < 2) { continue; }
            var exacto = lista.FirstOrDefault(x => SinTildes(x.Nombre) == k);
            var hallados = exacto is not null
                ? new[] { exacto }
                : lista.Where(x => SinTildes(x.Nombre).Contains(k, StringComparison.Ordinal)).Take(2).ToArray();
            foreach (var h in hallados)
            {
                if (!res.Any(x => x.Id == h.Id)) { res.Add(h); }
            }
        }
        return res;
    }

    /// <summary>Maximo de candidatos que se le pasan a la IA para el filtro de relevancia.</summary>
    public const int MaxCandidatosFiltro = 40;

    /// <summary>
    /// Lista numerada (desde 1) de perfiles hallados en Meta para que la IA elija cuales describen al cliente ideal.
    /// Lleva la ruta de Meta porque ahi se ve si el perfil es de otro tema (ej. "Derecho y gobierno").
    /// </summary>
    public static string ListaParaFiltro(IReadOnlyList<MetaPerfilHallado> candidatos)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < candidatos.Count; i++)
        {
            var c = candidatos[i];
            sb.Append(i + 1).Append(". ").Append(NombreTipoPerfil(c.Tipo)).Append(": ").Append(c.Nombre);
            if (!string.IsNullOrWhiteSpace(c.Ruta)) { sb.Append(" [").Append(c.Ruta).Append(']'); }
            if (c.Tamano is long t) { sb.Append(" (~").Append(t.ToString(CultureInfo.InvariantCulture)).Append(" personas)"); }
            sb.Append('\n');
        }
        return sb.ToString();
    }

    /// <summary>
    /// Lee la respuesta del filtro: <c>{"quedan":[1,4,7]}</c>. Devuelve los indices (desde 0) validos y sin repetir,
    /// en el orden de la lista original. Null si la respuesta no se entiende (el llamador decide el respaldo).
    /// </summary>
    public static IReadOnlyList<int>? LeerFiltroIa(string? texto, int total)
    {
        if (string.IsNullOrWhiteSpace(texto) || total <= 0) { return null; }
        var ini = texto.IndexOf('{');
        var fin = texto.LastIndexOf('}');
        if (ini < 0 || fin <= ini) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(texto[ini..(fin + 1)]);
            if (!doc.RootElement.TryGetProperty("quedan", out var a) || a.ValueKind != JsonValueKind.Array) { return null; }
            var set = new SortedSet<int>();
            foreach (var x in a.EnumerateArray())
            {
                if (x.ValueKind == JsonValueKind.Number && x.TryGetInt32(out var n) && n >= 1 && n <= total) { set.Add(n - 1); }
            }
            return set.ToList();
        }
        catch (JsonException) { return null; }
    }

    /// <summary>
    /// Recorta a <paramref name="max"/> sin que un tipo deje por fuera a los demas: toma por turnos el primero de cada
    /// tipo, luego el segundo, etc. Conserva el orden original.
    /// </summary>
    public static IReadOnlyList<MetaPerfilHallado> RepartirPorTipo(IEnumerable<MetaPerfilHallado> perfiles, int max)
        => perfiles.Select((p, i) => (p, i)).GroupBy(x => x.p.Tipo)
            .SelectMany(g => g.Select((x, turno) => (x.p, x.i, turno)))
            .OrderBy(x => x.turno).ThenBy(x => x.i).Take(max)
            .OrderBy(x => x.i).Select(x => x.p).ToList();

    /// <summary>Nombre corto del tipo de perfil para la UI.</summary>
    public static string NombreTipoPerfil(MetaAdsPerfilTipo t) => t switch
    {
        MetaAdsPerfilTipo.Cargo => "Cargo",
        MetaAdsPerfilTipo.Industria => "Industria",
        MetaAdsPerfilTipo.Comportamiento => "Comportamiento",
        _ => "Interes"
    };

    /// <summary>Llave del targeting de Meta donde va cada tipo de perfil.</summary>
    public static string LlavePerfil(MetaAdsPerfilTipo t) => t switch
    {
        MetaAdsPerfilTipo.Cargo => "work_positions",
        MetaAdsPerfilTipo.Industria => "industries",
        MetaAdsPerfilTipo.Comportamiento => "behaviors",
        _ => "interests"
    };

    /// <summary>Problema de los perfiles del publico (cantidad, tipo, id) o null si estan bien.</summary>
    public static string? ValidarPerfiles(IReadOnlyList<MetaAdsPerfil> perfiles)
    {
        if (perfiles.Count > MaxPerfiles) { return $"Maximo {MaxPerfiles} perfiles en el publico."; }
        foreach (var x in perfiles)
        {
            if (!Enum.IsDefined(x.Tipo)) { return "Hay un perfil de un tipo no valido."; }
            if (string.IsNullOrWhiteSpace(x.Id) || x.Id.Length > 40 || !x.Id.All(char.IsDigit))
            {
                return $"El perfil \"{x.Nombre}\" no tiene un id de Meta valido: buscalo de nuevo.";
            }
            if (string.IsNullOrWhiteSpace(x.Nombre) || x.Nombre.Length > 150) { return "Hay un perfil sin nombre o con un nombre muy largo."; }
        }
        if (perfiles.Select(x => (x.Tipo, x.Id)).Distinct().Count() != perfiles.Count) { return "Hay perfiles repetidos."; }
        return null;
    }

    /// <summary>
    /// Agrega perfiles a una lista sin repetir (por tipo e id) y sin pasar el maximo. Devuelve la lista nueva.
    /// </summary>
    public static List<MetaAdsPerfil> UnirPerfiles(IEnumerable<MetaAdsPerfil> actuales, IEnumerable<MetaAdsPerfil> nuevos)
    {
        var lista = new List<MetaAdsPerfil>();
        foreach (var x in actuales.Concat(nuevos))
        {
            if (lista.Count >= MaxPerfiles) { break; }
            if (lista.Any(y => y.Tipo == x.Tipo && y.Id == x.Id)) { continue; }
            lista.Add(x);
        }
        return lista;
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
        if (p.Objetivo == MarketingAdObjective.MensajesWhatsApp)
        {
            var errWa = ValidarWhatsApp(p.WhatsApp);
            if (errWa is not null) { return errWa; }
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
        var errPerfiles = ValidarPerfiles(pub.PerfilesOVacio);
        if (errPerfiles is not null) { return errPerfiles; }
        if (PublicoAJson(pub).Length > MaxPublicoJson) { return "El publico es demasiado grande: quita algunas ciudades o perfiles."; }
        return null;
    }

    /// <summary>Maximo del mensaje de bienvenida del chat de WhatsApp.</summary>
    public const int MaxBienvenida = 300;

    /// <summary>ADR-0276: el objetivo "Mensajes por WhatsApp" necesita una linea con numero valido.</summary>
    public static string? ValidarWhatsApp(MetaAdsWhatsApp? wa)
    {
        if (wa is null || string.IsNullOrWhiteSpace(wa.Numero))
        {
            return "Elige la linea de WhatsApp a la que llegan los mensajes (debe tener numero).";
        }
        var n = SoloDigitos(wa.Numero);
        if (n.Length is < 8 or > 15) { return "El numero de la linea de WhatsApp no es valido: debe llevar el indicativo del pais (ej. 57...)."; }
        if (wa.Bienvenida is { Length: > MaxBienvenida }) { return $"El mensaje de bienvenida es muy largo (maximo {MaxBienvenida} letras)."; }
        return null;
    }

    /// <summary>
    /// ADR-0276: proveedores cuyo webhook de entrada dice de que anuncio viene el cliente (Evolution: externalAdReply;
    /// YCloud y Meta Cloud: referral). Gupshup y el emulador aun no.
    /// </summary>
    public static bool LeeOrigenDeAnuncio(WhatsAppProvider proveedor)
        => proveedor is WhatsAppProvider.Evolution or WhatsAppProvider.YCloud or WhatsAppProvider.Cloud;

    /// <summary>Solo los digitos de un telefono (Meta pide el numero con indicativo, sin + ni espacios).</summary>
    public static string SoloDigitos(string? numero) => new((numero ?? string.Empty).Where(char.IsDigit).ToArray());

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
        // ADR-0276: Clic a WhatsApp (doc click-to-whatsapp: ENGAGEMENT + CONVERSATIONS + destino WHATSAPP).
        MarketingAdObjective.MensajesWhatsApp => ("OUTCOME_ENGAGEMENT", "CONVERSATIONS", "IMPRESSIONS", "WHATSAPP"),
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
        // ADR-0273: los perfiles van en UN SOLO grupo de flexible_spec: dentro de un grupo Meta los une con O (llega a
        // quien cumpla al menos uno); grupos distintos se unirian con Y.
        var perfiles = p.PerfilesOVacio;
        if (perfiles.Count > 0)
        {
            var grupo = new Dictionary<string, object>();
            foreach (var g in perfiles.GroupBy(x => LlavePerfil(x.Tipo)))
            {
                grupo[g.Key] = g.Select(x => new Dictionary<string, string> { ["id"] = x.Id, ["name"] = x.Nombre }).ToList();
            }
            t["flexible_spec"] = new[] { grupo };
        }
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
        if (p.Objetivo == MarketingAdObjective.MensajesWhatsApp)
        {
            var po = new Dictionary<string, string> { ["page_id"] = pageId };
            var numero = SoloDigitos(p.WhatsApp?.Numero);
            if (numero.Length > 0) { po["whatsapp_phone_number"] = numero; }
            campos["promoted_object"] = JsonSerializer.Serialize(po);
        }
        else if (p.Objetivo != MarketingAdObjective.Trafico)
        {
            campos["promoted_object"] = JsonSerializer.Serialize(new Dictionary<string, string> { ["page_id"] = pageId });
        }
        return new("Conjunto de anuncios", MetaGraph.Path(version, $"{act}/adsets"), campos);
    }

    public static MetaAdsPaso PasoCreativo(string version, string act, string nombre, MetaAdsPieza pieza, MetaAdsPedido? p = null)
    {
        var campos = new Dictionary<string, string> { ["name"] = nombre };
        if (p?.Objetivo == MarketingAdObjective.MensajesWhatsApp)
        {
            // ADR-0276: boton "Enviar mensaje" que abre WhatsApp. Documentado para publicaciones de Instagram; en
            // Facebook se envia igual sobre el object_story_id y Meta dira si lo acepta (se prueba creando en pausa).
            campos["call_to_action"] = JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["type"] = "WHATSAPP_MESSAGE",
                ["value"] = new Dictionary<string, string> { ["link"] = "https://api.whatsapp.com/send", ["app_destination"] = "WHATSAPP" }
            });
            if (!string.IsNullOrWhiteSpace(p.WhatsApp?.Bienvenida))
            {
                campos["page_welcome_message"] = BienvenidaWhatsApp(p.WhatsApp.Bienvenida!);
            }
        }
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
            PasoCreativo(version, act, nombre, pieza, p),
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
        MarketingAdObjective.MensajesWhatsApp => AccionConversacionIniciada,
        _ => null
    };

    /// <summary>Accion de /insights que cuenta las conversaciones abiertas desde el anuncio (Clic a WhatsApp).</summary>
    public const string AccionConversacionIniciada = "onsite_conversion.messaging_conversation_started_7d";

    /// <summary>
    /// page_welcome_message de la doc click-to-whatsapp: el texto queda escrito en el chat del cliente (autofill) y
    /// tambien se muestra como saludo.
    /// </summary>
    public static string BienvenidaWhatsApp(string texto)
    {
        var t = texto.Trim();
        if (t.Length > MaxBienvenida) { t = t[..MaxBienvenida]; }
        return JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["type"] = "VISUAL_EDITOR",
            ["version"] = 2,
            ["landing_screen_type"] = "welcome_message",
            ["media_type"] = "text",
            ["text_format"] = new Dictionary<string, object>
            {
                ["customer_action_type"] = "autofill_message",
                ["message"] = new Dictionary<string, object>
                {
                    ["autofill_message"] = new Dictionary<string, string> { ["content"] = t },
                    ["text"] = t
                }
            }
        });
    }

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
            _ when EsErrorDeWhatsAppNoVinculado(r) => "El numero de WhatsApp no esta vinculado a la pagina de Facebook: vinculalo en Configuracion de la pagina > WhatsApp (Meta manda un codigo a ese WhatsApp) y vuelve a intentar. ",
            _ when r.ErrorSubcode == AppEnDesarrolloSubcode => "Meta no deja promocionar una publicacion hecha con una app en modo desarrollo: hay que publicar la app de Meta (modo Live). ",
            _ when kind == PublishErrorKind.Transitorio => "Meta no respondio o pidio bajar el ritmo; intenta de nuevo en unos minutos. ",
            _ => string.Empty
        };
        return pre + r.Describe();
    }

    /// <summary>Meta rechazo el numero de WhatsApp del promoted_object (no vinculado a la pagina).</summary>
    public static bool EsErrorDeWhatsAppNoVinculado(MetaResult r)
    {
        var d = r.Describe().ToLowerInvariant();
        return d.Contains("whatsapp", StringComparison.Ordinal)
            && (d.Contains("link", StringComparison.Ordinal) || d.Contains("vincul", StringComparison.Ordinal)
                || d.Contains("connect", StringComparison.Ordinal) || d.Contains("phone", StringComparison.Ordinal));
    }

    private static decimal Dec(JsonElement e, string p)
        => e.TryGetProperty(p, out var v) && decimal.TryParse(MetaGraph.AsText(v), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;

    private static long Long(JsonElement e, string p)
        => e.TryGetProperty(p, out var v) && long.TryParse(MetaGraph.AsText(v), NumberStyles.Integer, CultureInfo.InvariantCulture, out var l) ? l : 0L;
}
