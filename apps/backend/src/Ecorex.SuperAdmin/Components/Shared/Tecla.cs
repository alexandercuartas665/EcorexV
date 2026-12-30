using Microsoft.AspNetCore.Components;

namespace Ecorex.SuperAdmin.Components.Shared;

/// <summary>
/// Campos de texto que avisan en cada tecla, sin que se pierdan letras (ADR-0275).
///
/// Con <c>value="@x" @oninput="H"</c> Blazor no sabe que el navegador ya tiene la letra: la devuelve, y si la red
/// demora, el texto viejo pisa lo que se escribio despues. Solo el enlace (<c>@bind</c>) le avisa. Por eso se escribe:
/// <code>@bind:get="x" @bind:set="@(Tecla.De(H))" @bind:event="oninput"</code>
/// H debe dejar en x EXACTAMENTE lo escrito, sin Trim ni conversiones y antes de cualquier await.
/// Un campo que convierte lo escrito (por ejemplo a numero) no debe usar esto: se avisa al salir, con @onchange.
/// </summary>
public static class Tecla
{
    public static Func<string?, Task> De(Action<ChangeEventArgs> alEscribir)
        => v => { alEscribir(new ChangeEventArgs { Value = v }); return Task.CompletedTask; };

    public static Func<string?, Task> De(Func<ChangeEventArgs, Task> alEscribir)
        => v => alEscribir(new ChangeEventArgs { Value = v });
}
