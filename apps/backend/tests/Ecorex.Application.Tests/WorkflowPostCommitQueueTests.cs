using Ecorex.Application.Workflows;

namespace Ecorex.Application.Tests;

/// <summary>Cola post-commit del motor: orden, best-effort ante fallos y reentrada.</summary>
public class WorkflowPostCommitQueueTests
{
    [Fact]
    public async Task Drena_EnOrden_YQuedaVacia()
    {
        var q = new WorkflowPostCommitQueue();
        var orden = new List<int>();
        q.Enqueue("a", _ => { orden.Add(1); return Task.CompletedTask; });
        q.Enqueue("b", _ => { orden.Add(2); return Task.CompletedTask; });

        await q.DrainAsync();

        Assert.Equal(new[] { 1, 2 }, orden);
        Assert.False(q.HasPending);
    }

    [Fact]
    public async Task UnFallo_NoDetieneElResto()
    {
        var q = new WorkflowPostCommitQueue();
        var corrio = false;
        q.Enqueue("falla", _ => throw new InvalidOperationException("boom"));
        q.Enqueue("ok", _ => { corrio = true; return Task.CompletedTask; });

        await q.DrainAsync();

        Assert.True(corrio);
    }

    [Fact]
    public async Task LoEncoladoDuranteElDrenado_TambienCorre_SinDrenadoAnidado()
    {
        var q = new WorkflowPostCommitQueue();
        var orden = new List<string>();
        q.Enqueue("padre", async ct =>
        {
            orden.Add("padre");
            q.Enqueue("hijo", _ => { orden.Add("hijo"); return Task.CompletedTask; });
            await q.DrainAsync(ct);          // reentrada: no debe correr al hijo aqui
            orden.Add("padre-fin");
        });

        await q.DrainAsync();

        Assert.Equal(new[] { "padre", "padre-fin", "hijo" }, orden);
    }

    [Fact]
    public async Task Clear_DescartaLoPendiente()
    {
        var q = new WorkflowPostCommitQueue();
        var corrio = false;
        q.Enqueue("x", _ => { corrio = true; return Task.CompletedTask; });
        q.Clear();

        await q.DrainAsync();

        Assert.False(corrio);
    }
}
