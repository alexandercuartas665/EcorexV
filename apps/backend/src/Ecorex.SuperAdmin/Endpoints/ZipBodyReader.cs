using Microsoft.AspNetCore.Http.Features;

namespace Ecorex.SuperAdmin.Endpoints;

/// <summary>
/// Lee el ZIP de una subida por API: multipart (primer archivo) o binario (application/zip / octet-stream). Lo comparten
/// la API de plataforma y la de maquetas para que el tope sea UNO: sube a la vez el limite del cuerpo (Kestrel, 30 MB
/// por defecto) y el del multipart (128 MB por defecto en ASP.NET, que rechazaba con otra excepcion). Solo ASCII.
/// </summary>
public static class ZipBodyReader
{
    /// <summary>Holgura sobre el tope del ZIP para los demas campos y separadores del multipart.</summary>
    public const long Overhead = 1024 * 1024;

    /// <summary><paramref name="Status"/> es el codigo HTTP cuando hay <paramref name="Error"/>.</summary>
    public sealed record Result(byte[]? Zip, IFormCollection? Form, string? Error, int Status);

    public static async Task<Result> ReadAsync(HttpContext http, long maxBytes, CancellationToken ct)
    {
        var limit = maxBytes + Overhead;
        var sizeFeature = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (sizeFeature is { IsReadOnly: false }) { sizeFeature.MaxRequestBodySize = limit; }
        if (http.Request.ContentLength is { } len && len > limit) { return TooLarge(len, maxBytes); }
        try
        {
            if (http.Request.HasFormContentType)
            {
                var form = await http.Request.ReadFormAsync(new FormOptions { MultipartBodyLengthLimit = limit }, ct);
                var file = form.Files.FirstOrDefault();
                if (file is null || file.Length == 0) { return new Result(null, form, "Falta el archivo ZIP.", StatusCodes.Status400BadRequest); }
                if (file.Length > maxBytes) { return TooLarge(file.Length, maxBytes); }
                await using var stream = file.OpenReadStream();
                return new Result(await ReadAllAsync(stream, file.Length, ct), form, null, StatusCodes.Status200OK);
            }
            var zip = await ReadAllAsync(http.Request.Body, http.Request.ContentLength, ct);
            if (zip.Length == 0) { return new Result(null, null, "Falta el archivo ZIP en el cuerpo.", StatusCodes.Status400BadRequest); }
            return zip.LongLength > maxBytes ? TooLarge(zip.LongLength, maxBytes) : new Result(zip, null, null, StatusCodes.Status200OK);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return TooLarge(null, maxBytes);
        }
        catch (BadHttpRequestException)
        {
            return new Result(null, null, "La subida se corto antes de terminar; intenta de nuevo.", StatusCodes.Status400BadRequest);
        }
        catch (InvalidDataException)
        {
            return new Result(null, null, "El formulario de la subida no es valido.", StatusCodes.Status400BadRequest);
        }
    }

    /// <summary>
    /// Con el largo conocido se reserva el arreglo exacto: un MemoryStream que crece y luego se copia gasta mas del
    /// doble del ZIP en memoria, y el servidor comparte su RAM con la base de datos.
    /// </summary>
    private static async Task<byte[]> ReadAllAsync(Stream source, long? length, CancellationToken ct)
    {
        if (length is > 0)
        {
            var buffer = new byte[length.Value];
            await source.ReadExactlyAsync(buffer, ct);
            return buffer;
        }
        using var ms = new MemoryStream();
        await source.CopyToAsync(ms, ct);
        return ms.ToArray();
    }

    private static Result TooLarge(long? actual, long maxBytes)
    {
        var max = maxBytes / Overhead;
        var error = actual is { } a
            ? $"El ZIP pesa {a / (double)Overhead:0.#} MB y el maximo es {max} MB."
            : $"El ZIP supera el maximo de {max} MB.";
        return new Result(null, null, error, StatusCodes.Status413PayloadTooLarge);
    }
}
