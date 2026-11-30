using System.Diagnostics;

namespace Ecorex.Agent.Service;

/// <summary>
/// Acciones de recuperacion del Servicio de Windows (2026-11-30). Le dicen al SCM que, si el servicio
/// termina con error, lo vuelva a arrancar. Es lo que permite la autorrecuperacion: cuando el canal queda
/// atascado en un fallo de red/TLS (ver SelfHealPolicy) el worker sale con codigo 1 y Windows lo reinicia.
///
/// Se configuran DESDE el propio servicio al arrancar (corre como LocalSystem, tiene permiso) y no solo
/// en el MSI: asi tambien quedan en equipos instalados con versiones anteriores que solo se actualizan.
/// Idempotente. Si no se puede configurar, el worker NO se autorreinicia (saldria y quedaria detenido).
/// </summary>
internal static class ServiceRecovery
{
    public const string ServiceName = "EcorexAgent";

    /// <summary>Reinicio a los 5 s, luego 10 s, luego 30 s (el SCM repite la ultima accion); la cuenta
    /// de fallos se reinicia cada 24 h. failureflag=1: tambien cuenta una salida con codigo != 0.</summary>
    public static bool TryConfigure(out string detail)
    {
        var (c1, o1) = Run($"failure {ServiceName} reset= 86400 actions= restart/5000/restart/10000/restart/30000");
        if (c1 != 0) { detail = $"sc failure -> {c1}: {o1}"; return false; }
        var (c2, o2) = Run($"failureflag {ServiceName} 1");
        if (c2 != 0) { detail = $"sc failureflag -> {c2}: {o2}"; return false; }
        detail = "reinicio a 5s/10s/30s, cuenta diaria, failureflag=1";
        return true;
    }

    private static (int code, string output) Run(string args)
    {
        try
        {
            var psi = new ProcessStartInfo("sc.exe", args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            using var p = Process.Start(psi);
            if (p is null) { return (-1, "no se pudo lanzar sc.exe"); }
            var output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
            if (!p.WaitForExit(15000)) { try { p.Kill(); } catch { /* ignore */ } return (-1, "timeout"); }
            return (p.ExitCode, output.Trim().Replace('\r', ' ').Replace('\n', ' '));
        }
        catch (Exception ex)
        {
            return (-1, ex.Message);
        }
    }
}
