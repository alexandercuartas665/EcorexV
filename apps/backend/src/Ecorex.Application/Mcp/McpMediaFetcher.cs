using System.Net;
using System.Net.Sockets;

namespace Ecorex.Application.Mcp;

/// <summary>
/// Descarga BLINDADA (anti-SSRF) de un medio por URL https publica, para subirlo a la biblioteca del Estudio de
/// contenido via MCP (ADR-0217). Reusa el guard de IP privada de <see cref="WhatsAppMcpToolset.IsPrivateAddress"/>
/// (sin redirecciones, validando la IP al conectar: bloquea loopback, redes privadas, link-local y DNS rebinding).
///
/// Devuelve el STREAM de la respuesta SIN bufferizarlo: un video puede pesar cientos de MB y el tope real lo aplica
/// <c>IMarketingService.SubirMedioAsync</c> (LimitedReadStream + validacion por contenido). El llamador DEBE hacer
/// 'using' del <see cref="Fetched.Response"/> despues de leer el stream (al disponerlo se cierra el stream).
/// </summary>
internal static class McpMediaFetcher
{
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        ConnectTimeout = TimeSpan.FromSeconds(10),
        ConnectCallback = async (ctx, ct) =>
        {
            var addresses = await Dns.GetHostAddressesAsync(ctx.DnsEndPoint.Host, ct);
            if (addresses.Length == 0 || addresses.Any(WhatsAppMcpToolset.IsPrivateAddress))
            {
                throw new HttpRequestException("La URL apunta a una red privada o no resuelve.");
            }
            var socket = new Socket(addresses[0].AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(addresses[0], ctx.DnsEndPoint.Port), ct);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    })
    {
        // Timeout solo hasta tener los encabezados (se usa ResponseHeadersRead); la lectura del stream la gobierna el ct.
        Timeout = TimeSpan.FromSeconds(30),
        DefaultRequestHeaders =
        {
            { "User-Agent", "Mozilla/5.0 (compatible; EcorexBot/1.0)" },
            { "Accept", "*/*" }
        }
    };

    public sealed record Fetched(HttpResponseMessage Response, Stream Stream, string FileName, string? ContentType);

    /// <summary>
    /// Abre el stream del archivo en 'url'. Error != null si la URL no es https, redirige, falla o apunta a una red
    /// privada. En exito, el llamador hace 'using' del Response al terminar.
    /// </summary>
    public static async Task<(Fetched? Ok, string? Error)> OpenAsync(string? url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url)) { return (null, "Indica el archivo por 'url' (https publica)."); }
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
        {
            return (null, "Solo se aceptan URLs https publicas.");
        }
        HttpResponseMessage? resp = null;
        try
        {
            resp = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
            if ((int)resp.StatusCode is >= 300 and < 400) { resp.Dispose(); return (null, "La URL redirige: usa el enlace directo al archivo."); }
            if (!resp.IsSuccessStatusCode)
            {
                var code = (int)resp.StatusCode;
                resp.Dispose();
                return (null, $"No se pudo descargar el archivo (HTTP {code}).");
            }
            var stream = await resp.Content.ReadAsStreamAsync(ct);
            var name = resp.Content.Headers.ContentDisposition?.FileNameStar
                       ?? resp.Content.Headers.ContentDisposition?.FileName
                       ?? Path.GetFileName(uri.LocalPath);
            name = name?.Trim('"');
            var contentType = resp.Content.Headers.ContentType?.MediaType;
            if (string.IsNullOrWhiteSpace(name) || !Path.HasExtension(name))
            {
                name = NameFromContentType(name, contentType);
            }
            return (new Fetched(resp, stream, name!, contentType), null);
        }
        catch (HttpRequestException ex) { resp?.Dispose(); return (null, "No se pudo descargar el archivo: " + ex.Message); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { resp?.Dispose(); return (null, "Tiempo agotado descargando el archivo."); }
    }

    /// <summary>Si la URL no trae extension, la deriva del Content-Type para que TipoPorExtension reconozca el medio.</summary>
    private static string NameFromContentType(string? baseName, string? contentType)
    {
        var stem = string.IsNullOrWhiteSpace(baseName) ? "medio" : Path.GetFileNameWithoutExtension(baseName);
        if (string.IsNullOrWhiteSpace(stem)) { stem = "medio"; }
        var ext = contentType?.ToLowerInvariant() switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "video/mp4" => ".mp4",
            "video/quicktime" => ".mov",
            "video/webm" => ".webm",
            _ => string.Empty
        };
        return stem + ext;
    }
}
