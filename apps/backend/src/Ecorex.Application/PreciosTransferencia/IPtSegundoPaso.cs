namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Segundo paso al aprobar con el enlace personal. Hoy es una confirmacion en pantalla; cuando el nucleo tenga llaves de acceso,
/// otra implementacion las pide aqui sin tocar la pagina ni las reglas de la emision.
/// </summary>
public interface IPtSegundoPaso
{
    string Explicacion { get; }
    string Boton { get; }
    /// <summary>Null si la persona confirmo; si no, por que no.</summary>
    Task<string?> ConfirmarAsync(Guid userId, CancellationToken ct = default);
}

public sealed class PtConfirmaEnPantalla : IPtSegundoPaso
{
    public string Explicacion => "La aprobaci\u00f3n queda a su nombre, con fecha y hora.";
    public string Boton => "S\u00ed, aprobar la emisi\u00f3n";
    public Task<string?> ConfirmarAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<string?>(null);
}
