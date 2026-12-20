using Ecorex.SuperAdmin.Components.Shared.Reporting;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// La galeria de reportes y el panel abierto comparten el DbContext del circuito. El turno debe impedir que
/// dos consultas corran a la vez ("A second operation was started on this context instance").
/// </summary>
public sealed class ReportingDbGateTests
{
    [Fact]
    public async Task Dos_consultas_nunca_corren_a_la_vez()
    {
        using var gate = new ReportingDbGate();
        var activas = 0;
        var maximo = 0;

        async Task<int> Consulta(int n)
        {
            var ahora = Interlocked.Increment(ref activas);
            InterlockedMax(ref maximo, ahora);
            await Task.Delay(20);
            Interlocked.Decrement(ref activas);
            return n;
        }

        var tareas = Enumerable.Range(0, 6).Select(n => gate.RunAsync(() => Consulta(n))).ToArray();
        var resultados = await Task.WhenAll(tareas);

        Assert.Equal(1, maximo);
        Assert.Equal(Enumerable.Range(0, 6), resultados);
    }

    [Fact]
    public async Task Un_error_libera_el_turno()
    {
        using var gate = new ReportingDbGate();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => gate.RunAsync(() => Task.FromException(new InvalidOperationException("falla"))));

        var valor = await gate.RunAsync(() => Task.FromResult(7));
        Assert.Equal(7, valor);
    }

    private static void InterlockedMax(ref int destino, int valor)
    {
        int actual;
        while (valor > (actual = Volatile.Read(ref destino)))
        {
            if (Interlocked.CompareExchange(ref destino, valor, actual) == actual)
            {
                break;
            }
        }
    }
}
