namespace Ecorex.Application.Tenancy;

/// <summary>Una plantilla HSM tal como la devuelve el proveedor (YCloud o Gupshup, formato Meta). Ademas del estado, trae el
/// contenido para poder IMPORTARLA (ADR-0097 / traer plantillas). Las variables del cuerpo son
/// POSICIONALES ({{1}}, {{2}}...); <paramref name="VariableExamples"/> son sus valores de ejemplo en
/// orden. <paramref name="HeaderFormat"/> es "TEXT"|"IMAGE"|"VIDEO"|"DOCUMENT" (o null si no hay header).</summary>
public sealed record WhatsAppRemoteTemplate(
    string Name, string? Language, string Status, string? Id, string? RejectedReason,
    string? Category = null,
    string? HeaderFormat = null,
    string? HeaderText = null,
    string? BodyText = null,
    string? FooterText = null,
    IReadOnlyList<string>? VariableExamples = null,
    IReadOnlyList<WhatsAppTemplateButtonInfo>? Buttons = null);

/// <summary>Un boton de una plantilla HSM tal como lo trae Meta/YCloud (para IMPORTARLO y mostrarlo).
/// <paramref name="Type"/> en MAYUSCULAS: URL | QUICK_REPLY | PHONE_NUMBER | COPY_CODE | ...
/// <paramref name="HasUrlVariable"/> = boton URL con sufijo variable {{1}} (dinamico por envio).</summary>
public sealed record WhatsAppTemplateButtonInfo(
    string Type, string? Text = null, string? Url = null, string? PhoneNumber = null, bool HasUrlVariable = false);

/// <summary>Parametro de un boton URL DINAMICO al ENVIAR: el indice del boton en la plantilla (0-based, la
/// posicion en el arreglo de botones) y el <paramref name="Text"/> que reemplaza el sufijo variable {{1}} de
/// su URL (p.ej. "d/abc123" para que la URL final sea la del enlace de decision de esa tarea).</summary>
public sealed record WhatsAppUrlButtonParam(int Index, string Text);
