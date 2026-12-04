using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Cola de trabajo POST-COMMIT del motor de flujos (por scope). Una regla autonoma de un nodo corre DENTRO de
/// la transaccion del avance del flujo; si su efecto necesita abrir transacciones propias (p.ej. crear tareas
/// con su propio flujo, como COTIZAR_SEGUN_MATRIZ) o disparar avisos que deben ver datos ya confirmados, se
/// encola aqui y el motor la ejecuta cuando ya no hay transaccion activa (tras el commit). Si la operacion
/// externa se revierte, nada de lo encolado debe correr: el motor la vacia sin ejecutarla.
/// </summary>
public interface IWorkflowPostCommitQueue
{
    void Enqueue(string label, Func<CancellationToken, Task> action);

    bool HasPending { get; }

    /// <summary>Ejecuta lo encolado (en orden, best-effort: un fallo se registra y no detiene el resto).</summary>
    Task DrainAsync(CancellationToken cancellationToken = default);

    /// <summary>Descarta lo encolado (la transaccion que lo origino se revirtio).</summary>
    void Clear();
}

public sealed class WorkflowPostCommitQueue : IWorkflowPostCommitQueue
{
    private readonly Queue<(string Label, Func<CancellationToken, Task> Action)> _items = new();
    private readonly ILogger<WorkflowPostCommitQueue> _logger;
    private bool _draining;

    public WorkflowPostCommitQueue(ILogger<WorkflowPostCommitQueue>? logger = null)
    {
        _logger = logger ?? NullLogger<WorkflowPostCommitQueue>.Instance;
    }

    public bool HasPending => _items.Count > 0;

    public void Enqueue(string label, Func<CancellationToken, Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        _items.Enqueue((string.IsNullOrWhiteSpace(label) ? "post-commit" : label, action));
    }

    public void Clear() => _items.Clear();

    public async Task DrainAsync(CancellationToken cancellationToken = default)
    {
        // Reentrada: una accion puede volver a pasar por el motor (crea tareas con flujo) y este intentar drenar.
        // El bucle externo ya recoge lo que se encole mientras tanto.
        if (_draining) { return; }
        _draining = true;
        try
        {
            while (_items.Count > 0)
            {
                var (label, action) = _items.Dequeue();
                try
                {
                    await action(cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fallo el trabajo post-commit del flujo '{Label}'.", label);
                }
            }
        }
        finally
        {
            _draining = false;
        }
    }
}
