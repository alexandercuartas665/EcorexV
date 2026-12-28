using System.Text;
using Ecorex.Application.Integraciones.Maqueta;
using Ecorex.SuperAdmin.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>Lectura del ZIP que suben la API de plataforma y la de maquetas: binario o multipart, con un solo tope.</summary>
public class ZipBodyReaderTests
{
    private const long Max = 2 * 1024 * 1024;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Binario_ConYSinLargo_LlegaIntacto(bool conLargo)
    {
        var data = Bytes(300_000);
        var res = await ZipBodyReader.ReadAsync(Raw(data, conLargo), Max, default);
        Assert.Null(res.Error);
        Assert.Equal(data, res.Zip);
    }

    [Fact]
    public async Task Multipart_TraeArchivoYCampos()
    {
        var data = Bytes(300_000);
        var res = await ZipBodyReader.ReadAsync(Multipart(data, ("notas", "version 30")), Max, default);
        Assert.Null(res.Error);
        Assert.Equal(data, res.Zip);
        Assert.Equal("version 30", res.Form!["notas"].ToString());
    }

    [Fact]
    public async Task MasGrandeQueElTope_413_ConLosDosPesos()
    {
        var grande = Bytes((int)Max + 700_000); // cabe en la holgura del cuerpo pero no en el tope del ZIP
        foreach (var http in new[] { Raw(grande, true), Raw(grande, false), Multipart(grande) })
        {
            var res = await ZipBodyReader.ReadAsync(http, Max, default);
            Assert.Null(res.Zip);
            Assert.Equal(StatusCodes.Status413PayloadTooLarge, res.Status);
            Assert.Contains("maximo es 2 MB", res.Error);
        }
        var declarado = Raw(Bytes(10), true);
        declarado.Request.ContentLength = 50L * 1024 * 1024;
        Assert.Equal(StatusCodes.Status413PayloadTooLarge, (await ZipBodyReader.ReadAsync(declarado, Max, default)).Status);
    }

    [Fact]
    public async Task Vacio_400()
        => Assert.Equal(StatusCodes.Status400BadRequest, (await ZipBodyReader.ReadAsync(Raw([], false), Max, default)).Status);

    /// <summary>La maqueta TRONOX v30 (109.570.346 bytes, 382 MB descomprimidos, 6.869 archivos) debe caber con margen.</summary>
    [Fact]
    public void Topes_AdmitenLaMaquetaRealConMargen()
    {
        Assert.True(MockupService.MaxZipBytes >= 2 * 109_570_346L);
        Assert.True(MockupService.MaxUncompressedBytes >= 2 * 382L * 1024 * 1024);
        Assert.True(MockupService.MaxEntries >= 2 * 6_869);
    }

    private static byte[] Bytes(int n)
    {
        var b = new byte[n];
        new Random(7).NextBytes(b);
        return b;
    }

    private static DefaultHttpContext Raw(byte[] data, bool conLargo)
    {
        var http = new DefaultHttpContext();
        http.Request.ContentType = "application/zip";
        http.Request.Body = new MemoryStream(data);
        if (conLargo) { http.Request.ContentLength = data.Length; }
        return http;
    }

    private static DefaultHttpContext Multipart(byte[] data, params (string Key, string Value)[] fields)
    {
        const string boundary = "ecorex-prueba";
        var ms = new MemoryStream();
        void Text(string s) => ms.Write(Encoding.ASCII.GetBytes(s));
        foreach (var (key, value) in fields) { Text($"--{boundary}\r\nContent-Disposition: form-data; name=\"{key}\"\r\n\r\n{value}\r\n"); }
        Text($"--{boundary}\r\nContent-Disposition: form-data; name=\"archivo\"; filename=\"m.zip\"\r\nContent-Type: application/zip\r\n\r\n");
        ms.Write(data);
        Text($"\r\n--{boundary}--\r\n");
        ms.Position = 0;
        var http = new DefaultHttpContext();
        http.Request.ContentType = $"multipart/form-data; boundary={boundary}";
        http.Request.Body = ms;
        http.Request.ContentLength = ms.Length;
        return http;
    }
}
