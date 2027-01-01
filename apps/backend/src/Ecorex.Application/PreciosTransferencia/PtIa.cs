using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Pdf;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.PreciosTransferencia;

/// <param name="Destino">Proveedor y modelo que recibiran los datos. Null: no se pudo saber.</param>
/// <param name="Problema">Por que no se puede usar ahora. Null: lista.</param>
public sealed record PtIaEstado(string? Destino, string? Problema);

public sealed record PtIaArchivo(string Nombre, string Mime, byte[] Bytes);

public sealed record PtIaRespuesta(string? Texto, string Destino, string? Falla);

/// <summary>La IA de la plataforma para este modulo: agente de la empresa, llave del proveedor, cupo del plan y registro del consumo. Nunca lanza por una falla del proveedor.</summary>
public interface IPtIa
{
    Task<PtIaEstado> EstadoAsync(Guid? agenteId, CancellationToken ct = default);
    /// <param name="origen">Con que nombre queda en el consumo de IA: pt-redactar, pt-metodo o pt-eeff.</param>
    Task<PtIaRespuesta> PedirAsync(Guid? agenteId, string sistema, string datos, string origen, PtIaArchivo? archivo = null, CancellationToken ct = default);
}

public sealed class PtIa(IApplicationDbContext db, IAiProviderClient cliente, ISecretProtector secretos, IAiUsageService consumo, IPdfRasterizer paginas, ILogger<PtIa> registro) : IPtIa
{
    public const int MaxPaginas = 10;
    /// <summary>El cliente reintenta por su cuenta: aqui se corta la espera total.</summary>
    public TimeSpan Espera { get; init; } = TimeSpan.FromSeconds(150);

    private sealed record Ruta(Guid AgenteId, AiProvider Proveedor, string Modelo, string? Url, string Llave)
    {
        public string Destino => $"{Proveedor} ({Modelo})";
    }

    public async Task<PtIaEstado> EstadoAsync(Guid? agenteId, CancellationToken ct = default)
    {
        var (ruta, problema) = await RutaAsync(agenteId, ct);
        return new PtIaEstado(ruta?.Destino, problema ?? await CupoAsync(ct));
    }

    private async Task<(Ruta?, string?)> RutaAsync(Guid? agenteId, CancellationToken ct)
    {
        var a = await db.AiAgents.AsNoTracking().Where(x => x.IsActive && (agenteId == null || x.Id == agenteId)).OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Provider, x.Model }).FirstOrDefaultAsync(ct);
        if (a is null) { return (null, agenteId is null ? "La empresa no tiene un agente de IA activo" : "El agente de IA elegido en los par\u00e1metros ya no est\u00e1 activo"); }
        var p = await db.AiProviderConfigs.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == a.Provider, ct);
        if (p is null || !p.IsEnabled || string.IsNullOrWhiteSpace(p.ApiKeyEncrypted)) { return (null, $"El proveedor de IA {a.Provider} no est\u00e1 habilitado en la plataforma"); }
        var modelo = new[] { a.Model, p.Model }.FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? AiProviderCatalog.For(a.Provider).DefaultModel;
        try { return (new Ruta(a.Id, a.Provider, modelo, p.BaseUrl, secretos.Unprotect(p.ApiKeyEncrypted)), null); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            registro.LogWarning(ex, "Precios de Transferencia: la llave de {Proveedor} no se pudo leer", a.Provider);
            return (null, $"La llave del proveedor de IA {a.Provider} no se pudo leer");
        }
    }

    private async Task<string?> CupoAsync(CancellationToken ct)
        => await consumo.GetQuotaAsync(ct) is { Exceeded: true, Hard: true } ? "El cupo de IA del plan se agot\u00f3 este mes" : null;

    public async Task<PtIaRespuesta> PedirAsync(Guid? agenteId, string sistema, string datos, string origen, PtIaArchivo? archivo = null, CancellationToken ct = default)
    {
        var (r, problema) = await RutaAsync(agenteId, ct);
        if (r is null || (problema = await CupoAsync(ct)) is not null) { return new PtIaRespuesta(null, r?.Destino ?? "", problema); }

        var mensaje = new AiToolMessage("user", datos);
        if (archivo is not null)
        {
            var b64 = (byte[] b) => Convert.ToBase64String(b);
            if (archivo.Mime != "application/pdf") { mensaje = mensaje with { Images = [new AiInlineImage(b64(archivo.Bytes), archivo.Mime)] }; }
            else if (r.Proveedor is AiProvider.Gemini or AiProvider.Claude) { mensaje = mensaje with { Documents = [new AiInlineDocument(b64(archivo.Bytes), archivo.Mime, "documento.pdf")] }; }
            else
            {
                try { mensaje = mensaje with { Images = paginas.Rasterizar(archivo.Bytes, AgentMediaReader.PdfDpi, MaxPaginas, ct).Select(x => new AiInlineImage(b64(x.Image), x.Mime)).ToList() }; }
                catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
                {
                    registro.LogWarning(ex, "Precios de Transferencia: no se pudo abrir el PDF para la IA");
                    return new PtIaRespuesta(null, r.Destino, "El PDF no se pudo abrir: puede estar da\u00f1ado o protegido");
                }
                if (mensaje.Images is not { Count: > 0 }) { return new PtIaRespuesta(null, r.Destino, "El PDF no tiene p\u00e1ginas que leer"); }
            }
        }

        AiCompletion c;
        using var corte = CancellationTokenSource.CreateLinkedTokenSource(ct);
        corte.CancelAfter(Espera);
        // Sin herramientas: la IA responde texto y no puede hacer nada en la plataforma.
        try { c = await cliente.CompleteWithToolsAsync(r.Proveedor, r.Llave, r.Url, r.Modelo, sistema, [mensaje], [], corte.Token); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { c = new AiCompletion(false, null, ex.Message, 0, 0, []); }
        ct.ThrowIfCancellationRequested();

        // Sin vision, el cliente reintenta sin la imagen y el modelo contestaria de memoria: eso no es una lectura.
        var ciega = archivo is not null && mensaje.Images is not null && c.Notice is not null;
        var bien = c.Ok && !ciega && !string.IsNullOrWhiteSpace(c.Text);
        try { await consumo.RecordAsync(r.AgenteId, r.Proveedor, r.Modelo, c.InputTokens, c.OutputTokens, origen, bien, CancellationToken.None); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { registro.LogWarning(ex, "Precios de Transferencia: no se pudo registrar el consumo de IA"); }
        if (bien) { return new PtIaRespuesta(c.Text, r.Destino, null); }
        registro.LogWarning("Precios de Transferencia: {Proveedor}/{Modelo} no sirvio para {Origen}: {Error}", r.Proveedor, r.Modelo, origen, c.Error ?? c.Notice ?? "sin texto");
        return new PtIaRespuesta(null, r.Destino, ciega ? $"El modelo {r.Modelo} no lee im\u00e1genes ni PDF: elija otro agente en los par\u00e1metros"
            : AiQuotaErrors.IsQuotaExhaustedError(c.Error) || c.Error?.Contains("no tiene cupo o saldo", StringComparison.Ordinal) == true ? $"El proveedor de IA {r.Proveedor} no tiene saldo o cupo"
            : corte.IsCancellationRequested || c.Error?.Contains("Timeout", StringComparison.OrdinalIgnoreCase) == true ? "La IA tard\u00f3 demasiado en responder" : "La IA no respondi\u00f3");
    }
}
