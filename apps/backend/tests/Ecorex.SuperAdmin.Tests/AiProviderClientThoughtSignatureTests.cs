using System.Net;
using System.Text;
using System.Text.Json;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Ai;
using Xunit;

namespace Ecorex.SuperAdmin.Tests;

/// <summary>
/// Gemini con thinking (2.5/3) exige de vuelta la thought_signature de cada functionCall; sin ella responde HTTP 400
/// "Function call is missing a thought_signature" (caso real 2026-12-02: analizar un archivo desde Formularios en
/// AGRO). Se reenvia la firma real si se conserva y, si no (historial reconstruido desde la BD), el comodin
/// documentado por Google. Los demas proveedores no reciben el campo.
/// </summary>
public class AiProviderClientThoughtSignatureTests
{
    private const string OkChatBody =
        "{\"choices\":[{\"message\":{\"content\":\"listo\"}}],\"usage\":{\"prompt_tokens\":3,\"completion_tokens\":2}}";

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public readonly List<string> Bodies = new();
        public readonly Queue<string> Responses = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            var body = Responses.Count > 0 ? Responses.Dequeue() : OkChatBody;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static readonly AiToolSpec Tool = new("get_grid_schema", "esquema", "{\"type\":\"object\",\"properties\":{}}");

    private static AiToolMessage[] Historial(string? firma) => new[]
    {
        new AiToolMessage("user", "analiza el archivo"),
        new AiToolMessage("assistant", null, new[] { new AiToolCall("call_0", "get_grid_schema", "{}", firma) }),
        new AiToolMessage("tool", "{\"ok\":true}", ToolCallId: "call_0", ToolName: "get_grid_schema"),
    };

    private static JsonElement AssistantToolCall(string body)
    {
        using var doc = JsonDocument.Parse(body);
        var asst = doc.RootElement.GetProperty("messages").EnumerateArray().First(m => m.GetProperty("role").GetString() == "assistant");
        return asst.GetProperty("tool_calls")[0].Clone();
    }

    [Theory]
    [InlineData("firma-real-abc", "firma-real-abc")]
    [InlineData(null, "skip_thought_signature_validator")]
    public async Task Gemini_compat_reenvia_la_firma_o_el_comodin(string? firma, string esperada)
    {
        var handler = new CapturingHandler();
        var client = new AiProviderClient(new HttpClient(handler));

        var r = await client.CompleteWithToolsAsync(AiProvider.Gemini, "key", null, "gemini-3-pro", "sys", Historial(firma), new[] { Tool });

        Assert.True(r.Ok);
        var tc = AssistantToolCall(Assert.Single(handler.Bodies));
        Assert.Equal(esperada, tc.GetProperty("extra_content").GetProperty("google").GetProperty("thought_signature").GetString());
    }

    [Theory]
    [InlineData(AiProvider.ChatGpt)]
    [InlineData(AiProvider.DeepSeek)]
    public async Task Otros_proveedores_no_reciben_extra_content(AiProvider provider)
    {
        var handler = new CapturingHandler();
        var client = new AiProviderClient(new HttpClient(handler));

        await client.CompleteWithToolsAsync(provider, "key", null, "m", "sys", Historial("x"), new[] { Tool });

        Assert.False(AssistantToolCall(Assert.Single(handler.Bodies)).TryGetProperty("extra_content", out _));
    }

    [Fact]
    public async Task Gemini_compat_lee_la_firma_de_la_respuesta()
    {
        var handler = new CapturingHandler();
        handler.Responses.Enqueue("{\"choices\":[{\"message\":{\"content\":null,\"tool_calls\":[{\"id\":\"c1\",\"type\":\"function\"," +
            "\"function\":{\"name\":\"get_grid_schema\",\"arguments\":\"{}\"},\"extra_content\":{\"google\":{\"thought_signature\":\"sig-123\"}}}]}}]," +
            "\"usage\":{\"prompt_tokens\":3,\"completion_tokens\":2}}");
        var client = new AiProviderClient(new HttpClient(handler));

        var r = await client.CompleteWithToolsAsync(AiProvider.Gemini, "key", null, "gemini-3-pro", "sys",
            new[] { new AiToolMessage("user", "hola") }, new[] { Tool });

        Assert.Equal("sig-123", Assert.Single(r.ToolCalls!).ThoughtSignature);
    }

    [Fact]
    public async Task Gemini_nativo_con_documento_reenvia_y_lee_la_firma()
    {
        var handler = new CapturingHandler();
        handler.Responses.Enqueue("{\"candidates\":[{\"content\":{\"parts\":[{\"functionCall\":{\"name\":\"get_grid_schema\",\"args\":{}}," +
            "\"thoughtSignature\":\"sig-nat\"}]}}],\"usageMetadata\":{\"promptTokenCount\":3,\"candidatesTokenCount\":2}}");
        var client = new AiProviderClient(new HttpClient(handler));
        var doc = new AiInlineDocument("JVBERi0=", "application/pdf");
        var msgs = new[]
        {
            new AiToolMessage("user", "analiza el pdf", Documents: new[] { doc }),
            new AiToolMessage("assistant", null, new[] { new AiToolCall("call_0", "get_grid_schema", "{}") }),
            new AiToolMessage("tool", "{\"ok\":true}", ToolCallId: "call_0", ToolName: "get_grid_schema"),
        };

        var r = await client.CompleteWithToolsAsync(AiProvider.Gemini, "key", null, "gemini-3-pro", "sys", msgs, new[] { Tool });

        Assert.Equal("sig-nat", Assert.Single(r.ToolCalls!).ThoughtSignature);
        using var body = JsonDocument.Parse(Assert.Single(handler.Bodies));
        var modelPart = body.RootElement.GetProperty("contents").EnumerateArray()
            .First(c => c.GetProperty("role").GetString() == "model").GetProperty("parts")[0];
        Assert.Equal("skip_thought_signature_validator", modelPart.GetProperty("thoughtSignature").GetString());
    }
}
