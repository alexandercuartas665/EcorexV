namespace Ecorex.Agent.Core.Services;

/// <summary>
/// Autorrecuperacion del servicio (2026-11-30). Visto en campo el 2026-11-29: tras un cambio de red el
/// servicio quedo 29 h en "The SSL connection could not be established" y SOLO reiniciar el proceso lo
/// arreglo. Esta politica decide cuando el servicio debe salir para que Windows lo reinicie (acciones de
/// recuperacion del SCM).
///
/// Reglas:
///  - Solo cuentan los fallos de TRANSPORTE (red/DNS/TLS/timeout). Un rechazo del servidor (secreto o
///    ClientId invalido) NO se arregla reiniciando: rompe la racha y nunca dispara el reinicio.
///  - Se reinicia tras <see cref="FailureThreshold"/> fallos de transporte SEGUIDOS.
///  - Nunca antes de <see cref="MinUptime"/> de vida del proceso: si de verdad no hay internet, el
///    servicio no entra en un bucle de reinicios cada pocos segundos (como mucho uno cada MinUptime).
///  - Un intento exitoso reinicia la cuenta.
/// Pura (sin reloj ni proceso): el llamador pasa el tiempo de vida, asi se prueba sin esperar.
/// </summary>
public sealed class SelfHealPolicy
{
    public int FailureThreshold { get; }
    public TimeSpan MinUptime { get; }

    public int ConsecutiveTransportFailures { get; private set; }

    public SelfHealPolicy(int failureThreshold = 3, TimeSpan? minUptime = null)
    {
        FailureThreshold = Math.Max(1, failureThreshold);
        MinUptime = minUptime ?? TimeSpan.FromMinutes(5);
    }

    public void RecordSuccess() => ConsecutiveTransportFailures = 0;

    /// <summary>Registra un intento fallido y devuelve true si el proceso debe reiniciarse ya.</summary>
    public bool RecordFailure(bool transport, TimeSpan processUptime)
    {
        if (!transport)
        {
            ConsecutiveTransportFailures = 0;
            return false;
        }
        ConsecutiveTransportFailures++;
        return ConsecutiveTransportFailures >= FailureThreshold && processUptime >= MinUptime;
    }
}
