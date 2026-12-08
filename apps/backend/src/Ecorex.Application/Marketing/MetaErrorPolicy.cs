namespace Ecorex.Application.Marketing;

/// <summary>Que hace la cola con un error del canal (ADR-0227).</summary>
public enum PublishErrorKind
{
    /// <summary>Bloqueo, token o permisos: se pausa TODA la conexion y se avisa a los administradores.</summary>
    Bloqueante = 1,

    /// <summary>Limite de velocidad, caida de Meta o de red: se reintenta con espera creciente (max 3 intentos).</summary>
    Transitorio = 2,

    /// <summary>Meta dice que ya existe (506): no se reintenta para no duplicar.</summary>
    Duplicado = 3,

    /// <summary>El contenido no sirve (formato, tamano, parametro): falla esa publicacion, la conexion sigue.</summary>
    Contenido = 4
}

/// <summary>
/// Clasificacion de errores de la Graph API de Meta (regla PURA). Codigos de la documentacion de Meta:
/// 190 token invalido, 10 y 200-299 permisos, 368 bloqueo temporal por politicas, 102 sesion; 1, 2 servicio;
/// 4, 17, 32, 613, 80001 limites de velocidad; 341 limite de la aplicacion; 9007 contenedor de Instagram aun no
/// listo; 506 publicacion duplicada.
/// </summary>
public static class MetaErrorPolicy
{
    public const int MaxIntentosTransitorios = 3;

    private static readonly HashSet<int> Transitorios = [1, 2, 4, 17, 32, 341, 613, 9007, 80001, 80002, 80004];

    public static PublishErrorKind Clasificar(int? code, int? subcode, int httpStatus)
    {
        if (code is null)
        {
            // Sin codigo de Meta: red, timeout o 5xx -> transitorio; un 4xx sin cuerpo de error -> contenido.
            return httpStatus == 0 || httpStatus >= 500 || httpStatus == 429 ? PublishErrorKind.Transitorio : PublishErrorKind.Contenido;
        }
        var c = code.Value;
        if (c == 506) { return PublishErrorKind.Duplicado; }
        if (c is 368 or 190 or 102 or 10 || c is >= 200 and <= 299) { return PublishErrorKind.Bloqueante; }
        if (Transitorios.Contains(c)) { return PublishErrorKind.Transitorio; }
        return PublishErrorKind.Contenido;
    }

    /// <summary>Espera antes del reintento automatico N (1-based): 2, 4, 8... minutos.</summary>
    public static TimeSpan Espera(int intento) => TimeSpan.FromMinutes(Math.Pow(2, Math.Clamp(intento, 1, 6)));

    /// <summary>Texto corto para el usuario segun el tipo de error.</summary>
    public static string Explicar(PublishErrorKind kind) => kind switch
    {
        PublishErrorKind.Bloqueante => "Meta bloqueo la publicacion o el token/permisos dejaron de servir. La pagina quedo PAUSADA: revisa la cuenta en Meta, reconecta si hace falta y reanuda.",
        PublishErrorKind.Transitorio => "Meta no respondio o pidio bajar el ritmo.",
        PublishErrorKind.Duplicado => "Meta dice que esta publicacion ya existe. Revisa la pagina antes de reintentar.",
        _ => "Meta rechazo el contenido."
    };
}
