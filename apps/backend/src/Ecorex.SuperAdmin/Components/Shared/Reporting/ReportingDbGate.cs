namespace Ecorex.SuperAdmin.Components.Shared.Reporting;

/// <summary>
/// Turno unico para las consultas de la galeria de reportes y de sus paneles dentro de un circuito.
/// La galeria y el panel abierto (SpecPanelRenderer) usan los mismos servicios scoped y, con ellos, el
/// MISMO DbContext del circuito. Si sus cargas se cruzan (abrir un reporte mientras la galeria aun carga,
/// abrir otro antes de que termine el anterior, o cambiar un filtro durante la carga inicial) EF lanza
/// "A second operation was started on this context instance". Este turno las pone en fila.
/// Envolver solo llamadas HOJA a un servicio (nunca una que a su vez pida el turno): no es reentrante.
/// </summary>
public sealed class ReportingDbGate : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        await _gate.WaitAsync();
        try
        {
            return await work();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RunAsync(Func<Task> work)
    {
        await _gate.WaitAsync();
        try
        {
            await work();
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();
}
