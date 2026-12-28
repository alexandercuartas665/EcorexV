using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ecorex.Application.Auth;

/// <summary>
/// Portal para usuarios externos de una empresa (ADR-0270). Quien queda marcado con <see cref="Key"/> solo puede
/// consultar <see cref="RoutePrefix"/>; todo lo demas esta cerrado para esa persona.
/// </summary>
public sealed record ExternalPortal(string Key, string RoutePrefix, string MenuTitle);

/// <summary>Portales registrados por los modulos. Una clave que no esta aqui no da acceso a nada.</summary>
public sealed class ExternalPortalRegistry
{
    private readonly Dictionary<string, ExternalPortal> _byKey = new(StringComparer.Ordinal);

    public ExternalPortalRegistry(IEnumerable<ExternalPortal> portals)
    {
        foreach (var portal in portals)
        {
            if (!_byKey.TryAdd(portal.Key, portal))
            {
                throw new InvalidOperationException($"El portal externo '{portal.Key}' esta registrado dos veces.");
            }
        }
        if (_byKey.Values.GroupBy(p => p.RoutePrefix, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } repeated)
        {
            throw new InvalidOperationException($"Dos portales externos usan la ruta '{repeated.Key}'.");
        }
    }

    public static ExternalPortalRegistry Empty { get; } = new([]);

    public IReadOnlyCollection<ExternalPortal> All => _byKey.Values;

    public ExternalPortal? Find(string? key) => key is not null && _byKey.TryGetValue(key, out var portal) ? portal : null;
}

public static class ExternalPortalRegistration
{
    public const int MaxKeyLength = 60;

    // Rutas que el sistema ya usa: un portal no puede abrirlas.
    private static readonly string[] Reserved =
        ["/api", "/archivo", "/auth", "/connect", "/elegir-empresa", "/hubs", "/i", "/inicio", "/login", "/maqueta", "/uploads"];

    /// <summary>
    /// Registra un portal externo desde el modulo que lo sirve. <paramref name="key"/> se guarda en cada usuario: no se
    /// puede cambiar despues. <paramref name="routePrefix"/> es un solo segmento, por ejemplo "/pt-portal".
    /// </summary>
    public static IServiceCollection AddExternalPortal(this IServiceCollection services, string key, string routePrefix, string menuTitle)
    {
        if (string.IsNullOrEmpty(key) || key.Length > MaxKeyLength || !key.All(IsSlug))
        {
            throw new ArgumentException($"La clave del portal usa minusculas, numeros y guiones, hasta {MaxKeyLength} caracteres.", nameof(key));
        }
        if (routePrefix is not { Length: > 1 } || routePrefix[0] != '/' || !routePrefix.Skip(1).All(IsSlug)
            || Reserved.Contains(routePrefix, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException("La ruta del portal es un solo segmento propio del modulo, por ejemplo \"/pt-portal\".", nameof(routePrefix));
        }
        ArgumentException.ThrowIfNullOrWhiteSpace(menuTitle);

        services.AddSingleton(new ExternalPortal(key, routePrefix, menuTitle.Trim()));
        services.TryAddSingleton<ExternalPortalRegistry>();
        return services;
    }

    private static bool IsSlug(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9') or '-';
}

/// <summary>Reglas del acceso externo, sin base de datos ni web.</summary>
public static class ExternalAccessRules
{
    public const string ClaimType = "external_portal";

    /// <summary>El vinculo deja entrar: no ha vencido y, si es externo, su portal existe.</summary>
    public static bool CanEnter(string? portalKey, DateTimeOffset? expiresAt, DateTimeOffset now, ExternalPortalRegistry portals)
        => (expiresAt is null || now < expiresAt) && (portalKey is null || portals.Find(portalKey) is not null);

    /// <summary>Primer instante sin acceso cuando <paramref name="lastDay"/> es el ultimo dia con acceso.</summary>
    public static DateTimeOffset ExpiryFor(DateOnly lastDay, TimeZoneInfo zone)
    {
        var midnight = lastDay.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(midnight, zone.GetUtcOffset(midnight)).ToUniversalTime();
    }

    public static DateOnly LastDayOf(DateTimeOffset expiresAt, TimeZoneInfo zone)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(expiresAt.AddTicks(-1), zone).DateTime);
}
