using Ecorex.Application.PreciosTransferencia;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace Ecorex.SuperAdmin.Components.Pages.PreciosTransferencia;

/// <summary>Base de las paginas del modulo: identidad, permiso de edicion y avisos.</summary>
public abstract class PtPagina : ComponentBase
{
    [CascadingParameter] private Task<AuthenticationState>? AuthState { get; set; }
    [Inject] private IServiceScopeFactory ScopeFactory { get; set; } = default!;
    [Inject] private IAuthorizationService AuthZ { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;

    protected PtRunner Runner { get; private set; } = default!;
    protected PtYoDto? Yo { get; private set; }
    protected bool CanEdit { get; private set; }
    protected string? Aviso { get; set; }
    protected bool AvisoOk { get; set; }

    /// <summary>Clave de menu de la pagina, para el permiso de edicion.</summary>
    protected abstract string Ruta { get; }

    /// <summary>Titulo de la pestana. PageTitle no llega: la pagina no se prerenderiza y el HeadOutlet de la app es estatico.</summary>
    protected abstract string Titulo { get; }

    protected abstract Task CargarAsync();

    protected override Task OnAfterRenderAsync(bool firstRender) => firstRender ? TitularAsync(Js, Titulo) : Task.CompletedTask;

    internal static async Task TitularAsync(IJSRuntime js, string titulo)
    {
        try { await js.SetValueAsync("document.title", $"{titulo} - Precios de Transferencia"); }
        catch (JSException) { }
        catch (JSDisconnectedException) { }
    }

    protected override async Task OnInitializedAsync()
    {
        var tenantId = Guid.Empty;
        var userId = Guid.Empty;
        if (AuthState is not null)
        {
            var user = (await AuthState).User;
            Guid.TryParse(user.FindFirst("tenant_id")?.Value, out tenantId);
            Guid.TryParse(user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out userId);
            CanEdit = (await AuthZ.AuthorizeAsync(user, $"Perm:{Ruta}:Edit")).Succeeded;
        }
        Runner = new PtRunner(ScopeFactory, tenantId, userId);
        Yo = await Runner.Enc(s => s.YoAsync());
        await CargarAsync();
    }

    protected void Avisar(bool ok, string mensaje) { AvisoOk = ok; Aviso = mensaje; }
}
