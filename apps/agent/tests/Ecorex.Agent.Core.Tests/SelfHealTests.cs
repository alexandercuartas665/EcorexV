using System.ComponentModel;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Authentication;
using Ecorex.Agent.Core.Services;

namespace Ecorex.Agent.Core.Tests;

/// <summary>
/// Autorrecuperacion del agente (2026-11-30): tras un cambio de red el servicio quedo 29 h atascado en
/// "The SSL connection could not be established" y solo reiniciar lo arreglaba. Fija cuando el servicio
/// decide reiniciarse y que solo lo hace por fallos de TRANSPORTE, nunca por un rechazo del servidor.
/// </summary>
public class SelfHealTests
{
    private static readonly TimeSpan Long = TimeSpan.FromHours(30);

    [Fact]
    public void Reinicia_tras_tres_fallos_de_transporte_seguidos()
    {
        var p = new SelfHealPolicy();
        Assert.False(p.RecordFailure(true, Long));
        Assert.False(p.RecordFailure(true, Long));
        Assert.True(p.RecordFailure(true, Long));
    }

    [Fact]
    public void Rechazo_del_servidor_no_reinicia_y_rompe_la_racha()
    {
        var p = new SelfHealPolicy();
        p.RecordFailure(true, Long);
        p.RecordFailure(true, Long);
        Assert.False(p.RecordFailure(false, Long)); // 401 del handshake: reiniciar no arregla nada
        Assert.Equal(0, p.ConsecutiveTransportFailures);
        Assert.False(p.RecordFailure(true, Long));
    }

    [Fact]
    public void Conectar_reinicia_la_cuenta()
    {
        var p = new SelfHealPolicy();
        p.RecordFailure(true, Long);
        p.RecordFailure(true, Long);
        p.RecordSuccess();
        Assert.False(p.RecordFailure(true, Long));
    }

    [Fact]
    public void No_reinicia_antes_del_tiempo_minimo_de_vida()
    {
        // Sin internet de verdad: tras un reinicio no se vuelve a reiniciar en bucle cada pocos segundos.
        var p = new SelfHealPolicy(3, TimeSpan.FromMinutes(5));
        p.RecordFailure(true, TimeSpan.FromSeconds(30));
        p.RecordFailure(true, TimeSpan.FromSeconds(60));
        Assert.False(p.RecordFailure(true, TimeSpan.FromSeconds(90)));
        Assert.True(p.RecordFailure(true, TimeSpan.FromMinutes(5)));
    }

    [Fact]
    public void Clasifica_fallos_de_transporte()
    {
        Assert.True(RealHiveConnection.IsTransportFailure(
            new HttpRequestException("The SSL connection could not be established, see inner exception.",
                new AuthenticationException("x"))));
        Assert.True(RealHiveConnection.IsTransportFailure(
            new HttpRequestException("Host desconocido.", new SocketException(11001))));
        Assert.True(RealHiveConnection.IsTransportFailure(new TaskCanceledException("timeout")));
        Assert.False(RealHiveConnection.IsTransportFailure(
            new HttpRequestException("401", null, HttpStatusCode.Unauthorized)));
        Assert.False(RealHiveConnection.IsTransportFailure(new InvalidOperationException("otra cosa")));
    }

    [Fact]
    public void El_mensaje_aplanado_rotula_el_inner_aunque_no_traiga_texto()
    {
        var ex = new HttpRequestException("The SSL connection could not be established, see inner exception.",
            new AuthenticationException("", new Win32Exception(unchecked((int)0x80090326), "")));
        var msg = RealHiveConnection.FlattenError(ex);
        Assert.Contains("AuthenticationException", msg);
        Assert.Contains("Win32Exception 0x80090326", msg);
    }
}
