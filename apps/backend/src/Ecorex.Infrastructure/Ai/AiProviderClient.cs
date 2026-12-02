using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Infrastructure.Ai;

/// <summary>
/// Cliente HTTP de inferencia para los proveedores de IA. La API key llega descifrada; no se persiste
/// ni se loggea. Soporta Gemini (REST), OpenAI/ChatGPT y DeepSeek (chat/completions) y Claude (messages).
/// </summary>
public sealed class AiProviderClient : IAiProviderClient
{
    private readonly HttpClient _http;
    private readonly IAiProviderQuotaGuard _quota;
    private readonly ILogger<AiProviderClient> _logger;

    public AiProviderClient(HttpClient http, IAiProviderQuotaGuard? quota = null, ILogger<AiProviderClient>? logger = null)
    {
        _http = http;
        // Sin guard inyectado (tests) cada cliente tiene el suyo: el freno no se comparte pero tampoco estorba.
        _quota = quota ?? new AiProviderQuotaGuard();
        _logger = logger ?? NullLogger<AiProviderClient>.Instance;
    }

    // ===== Freno por cupo/saldo agotado (IAiProviderQuotaGuard, 2026-11-16) =====
    // Si el proveedor esta pausado, se responde de una vez SIN llamar a la API. Tras cada llamada: si el error es
    // de cupo/saldo se pausa el proveedor (y se avisa UNA vez por caida); si respondio bien, se cierra la caida.

    private string? PausedMessage(AiProvider provider) =>
        _quota.IsPaused(provider, out var until)
            ? $"El proveedor {provider} no tiene cupo o saldo (tope de gasto agotado). Llamadas pausadas hasta {until:yyyy-MM-dd HH:mm} UTC; revisa el saldo/tope en la consola del proveedor."
            : null;

    private void Observe(AiProvider provider, bool ok, string? error)
    {
        if (ok) { _quota.MarkHealthy(provider); return; }
        if (!AiQuotaErrors.IsQuotaExhaustedError(error)) { return; }
        if (_quota.Trip(provider, error!.Length > 300 ? error[..300] : error))
        {
            _logger.LogError("Proveedor de IA {Provider} SIN CUPO/SALDO: se pausan sus llamadas {Minutes} min (se sondea al vencer). Detalle: {Detail}",
                provider, (int)AiProviderQuotaGuard.PauseFor.TotalMinutes, error);
        }
    }

    public async Task<AiChatResult> CompleteAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiChatTurn> turns, CancellationToken cancellationToken = default)
    {
        if (PausedMessage(provider) is { } paused) { return new AiChatResult(false, null, paused); }
        var r = await CompleteCoreAsync(provider, apiKey, baseUrl, model, systemPrompt, turns, cancellationToken);
        Observe(provider, r.Ok, r.Error);
        return r;
    }

    public async Task<AiChatResult> CompleteVisionAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiVisionPart> content, CancellationToken cancellationToken = default)
    {
        if (PausedMessage(provider) is { } paused) { return new AiChatResult(false, null, paused); }
        var r = await CompleteVisionCoreAsync(provider, apiKey, baseUrl, model, systemPrompt, content, cancellationToken);
        Observe(provider, r.Ok, r.Error);
        return r;
    }

    public async Task<AiCompletion> CompleteWithToolsAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiToolMessage> messages, IReadOnlyList<AiToolSpec> tools, CancellationToken cancellationToken = default)
    {
        if (PausedMessage(provider) is { } paused) { return new AiCompletion(false, null, paused, 0, 0, Array.Empty<AiToolCall>()); }
        var r = await CompleteWithToolsCoreAsync(provider, apiKey, baseUrl, model, systemPrompt, messages, tools, cancellationToken);
        Observe(provider, r.Ok, r.Error);
        return r;
    }

    private async Task<AiChatResult> CompleteCoreAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiChatTurn> turns, CancellationToken cancellationToken)
    {
        try
        {
            return provider switch
            {
                AiProvider.Gemini => await Gemini(apiKey, baseUrl, model, systemPrompt, turns, cancellationToken),
                AiProvider.Claude => await Claude(apiKey, baseUrl, model, systemPrompt, turns, cancellationToken),
                _ => await OpenAiCompatible(provider, apiKey, baseUrl, model, systemPrompt, turns, cancellationToken)
            };
        }
        catch (Exception ex)
        {
            return new AiChatResult(false, null, $"No se pudo contactar al proveedor: {ex.Message}");
        }
    }

    private async Task<AiChatResult> CompleteVisionCoreAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiVisionPart> content, CancellationToken cancellationToken)
    {
        try
        {
            return provider switch
            {
                AiProvider.Gemini => await GeminiVision(apiKey, baseUrl, model, systemPrompt, content, cancellationToken),
                AiProvider.Claude => await ClaudeVision(apiKey, baseUrl, model, systemPrompt, content, cancellationToken),
                // DeepSeek y OpenAI/ChatGPT: formato chat/completions multimodal (image_url). DeepSeek requiere
                // un MODELO de vision (p. ej. deepseek-v4-flash-vision-*) y las imagenes solo en mensaje de usuario.
                _ => await OpenAiCompatibleVision(provider, apiKey, baseUrl, model, systemPrompt, content, cancellationToken)
            };
        }
        catch (Exception ex)
        {
            return new AiChatResult(false, null, $"No se pudo contactar al proveedor de vision: {ex.Message}");
        }
    }

    // ===== Gemini (vision) =====
    private async Task<AiChatResult> GeminiVision(string apiKey, string? baseUrl, string model, string systemPrompt,
        IReadOnlyList<AiVisionPart> content, CancellationToken ct)
    {
        var url = $"{Base(baseUrl, "https://generativelanguage.googleapis.com")}/v1beta/models/{model}:generateContent?key={apiKey}";
        var parts = content.Select(p =>
            p.DocBase64 is not null
                ? (object)new { inlineData = new { mimeType = p.DocMime ?? "application/pdf", data = p.DocBase64 } }
                : p.AudioBase64 is not null
                    ? (object)new { inlineData = new { mimeType = p.AudioMime ?? "audio/ogg", data = p.AudioBase64 } }
                    : p.ImageBase64 is not null
                        ? (object)new { inlineData = new { mimeType = p.ImageMime ?? "image/jpeg", data = p.ImageBase64 } }
                        : new { text = p.Text ?? "" }).ToArray();
        var body = new
        {
            systemInstruction = string.IsNullOrWhiteSpace(systemPrompt) ? null : new { parts = new[] { new { text = systemPrompt } } },
            contents = new[] { new { role = "user", parts } }
        };
        using var resp = await _http.PostAsync(url, JsonContent(body), ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return Fail((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
        var (inTok, outTok) = (0, 0);
        if (doc.RootElement.TryGetProperty("usageMetadata", out var um))
        {
            inTok = um.TryGetProperty("promptTokenCount", out var p) ? p.GetInt32() : 0;
            outTok = um.TryGetProperty("candidatesTokenCount", out var c) ? c.GetInt32() : 0;
        }
        return new AiChatResult(true, text, null, inTok, outTok);
    }

    // ===== Claude (vision) =====
    private async Task<AiChatResult> ClaudeVision(string apiKey, string? baseUrl, string model, string systemPrompt,
        IReadOnlyList<AiVisionPart> content, CancellationToken ct)
    {
        var url = $"{Base(baseUrl, "https://api.anthropic.com")}/v1/messages";
        var blocks = content.Select(p => p.DocBase64 is not null
            ? (object)new { type = "document", source = new { type = "base64", media_type = p.DocMime ?? "application/pdf", data = p.DocBase64 } }
            : p.ImageBase64 is not null
                ? (object)new { type = "image", source = new { type = "base64", media_type = p.ImageMime ?? "image/jpeg", data = p.ImageBase64 } }
                : new { type = "text", text = p.Text ?? "" }).ToArray();
        var body = new
        {
            model,
            max_tokens = 1024,
            system = string.IsNullOrWhiteSpace(systemPrompt) ? null : systemPrompt,
            messages = new[] { new { role = "user", content = blocks } }
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(body) };
        req.Headers.Add("x-api-key", apiKey);
        req.Headers.Add("anthropic-version", "2023-06-01");
        using var resp = await _http.SendAsync(req, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return Fail((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString();
        var (inTok, outTok) = (0, 0);
        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            inTok = u.TryGetProperty("input_tokens", out var p) ? p.GetInt32() : 0;
            outTok = u.TryGetProperty("output_tokens", out var c) ? c.GetInt32() : 0;
        }
        return new AiChatResult(true, text, null, inTok, outTok);
    }

    // ===== OpenAI / ChatGPT / DeepSeek (vision, formato chat/completions multimodal) =====
    // Un unico turno de usuario con texto + imagenes (content: [{type:text},{type:image_url,...}]). Pensado para
    // clasificacion/separacion por vision. DeepSeek acepta imagenes SOLO en mensajes de usuario y exige un modelo
    // de vision; aqui las paginas del PDF ya vienen rasterizadas como imagenes. Audio/PDF nativo no van por aqui.
    private async Task<AiChatResult> OpenAiCompatibleVision(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiVisionPart> content, CancellationToken ct)
    {
        var fallback = provider == AiProvider.DeepSeek ? "https://api.deepseek.com" : "https://api.openai.com/v1";
        var url = $"{Base(baseUrl, fallback)}/chat/completions";

        var parts = new List<object>();
        foreach (var p in content)
        {
            if (p.ImageBase64 is not null)
            {
                parts.Add(new { type = "image_url", image_url = new { url = $"data:{p.ImageMime ?? "image/jpeg"};base64,{p.ImageBase64}" } });
            }
            else if (!string.IsNullOrWhiteSpace(p.Text))
            {
                parts.Add(new { type = "text", text = p.Text });
            }
        }

        var messages = new List<object>();
        if (!string.IsNullOrWhiteSpace(systemPrompt)) { messages.Add(new { role = "system", content = systemPrompt }); }
        messages.Add(new { role = "user", content = parts.ToArray() });

        // max_tokens holgado: el JSON de separacion de un lote con muchos paquetes puede ser grande.
        object body = new { model, messages, max_tokens = 8192 };

        using var resp = await SendWithRetryAsync(() =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(body) };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            return req;
        }, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return Fail((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        var (inTok, outTok) = (0, 0);
        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            inTok = u.TryGetProperty("prompt_tokens", out var p) ? p.GetInt32() : 0;
            outTok = u.TryGetProperty("completion_tokens", out var c) ? c.GetInt32() : 0;
        }

        // Extraccion robusta del contenido: el choice puede traer content vacio/null (los modelos de razonamiento
        // dejan el texto en reasoning_content, o finish_reason="length" corta la salida). Si no hay contenido se
        // devuelve el cuerpo crudo en el error para que la TRAZA del Analizador explique que paso.
        string? text = null;
        string? finish = null;
        if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
        {
            var choice = choices[0];
            if (choice.TryGetProperty("finish_reason", out var fr) && fr.ValueKind == JsonValueKind.String) { finish = fr.GetString(); }
            if (choice.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.Object)
            {
                if (msg.TryGetProperty("content", out var mc) && mc.ValueKind == JsonValueKind.String) { text = mc.GetString(); }
                if (string.IsNullOrWhiteSpace(text) && msg.TryGetProperty("reasoning_content", out var rc) && rc.ValueKind == JsonValueKind.String) { text = rc.GetString(); }
            }
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            var snippet = raw.Length > 600 ? raw[..600] : raw;
            return new AiChatResult(false, null,
                $"El modelo respondio HTTP 200 pero sin contenido (finish_reason={finish ?? "desconocido"}; tokens in/out={inTok}/{outTok}). Respuesta cruda: {snippet}",
                inTok, outTok);
        }
        return new AiChatResult(true, text, null, inTok, outTok);
    }

    private static string Base(string? baseUrl, string fallback) =>
        (string.IsNullOrWhiteSpace(baseUrl) ? fallback : baseUrl).TrimEnd('/');

    // ===== Gemini =====
    private async Task<AiChatResult> Gemini(string apiKey, string? baseUrl, string model, string systemPrompt,
        IReadOnlyList<AiChatTurn> turns, CancellationToken ct)
    {
        var url = $"{Base(baseUrl, "https://generativelanguage.googleapis.com")}/v1beta/models/{model}:generateContent?key={apiKey}";
        var body = new
        {
            systemInstruction = string.IsNullOrWhiteSpace(systemPrompt) ? null : new { parts = new[] { new { text = systemPrompt } } },
            contents = turns.Select(t => new { role = t.Role == "model" ? "model" : "user", parts = new[] { new { text = t.Text } } }).ToArray()
        };
        using var resp = await _http.PostAsync(url, JsonContent(body), ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return Fail(resp.StatusCode is var s ? (int)s : 0, raw); }

        using var doc = JsonDocument.Parse(raw);
        var text = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString();
        var (inTok, outTok) = (0, 0);
        if (doc.RootElement.TryGetProperty("usageMetadata", out var um))
        {
            inTok = um.TryGetProperty("promptTokenCount", out var p) ? p.GetInt32() : 0;
            outTok = um.TryGetProperty("candidatesTokenCount", out var c) ? c.GetInt32() : 0;
        }
        return new AiChatResult(true, text, null, inTok, outTok);
    }

    // ===== OpenAI / ChatGPT / DeepSeek (formato chat/completions) =====
    private async Task<AiChatResult> OpenAiCompatible(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiChatTurn> turns, CancellationToken ct)
    {
        var fallback = provider == AiProvider.DeepSeek ? "https://api.deepseek.com" : "https://api.openai.com/v1";
        var url = $"{Base(baseUrl, fallback)}/chat/completions";

        var messages = new List<object>();
        if (!string.IsNullOrWhiteSpace(systemPrompt)) { messages.Add(new { role = "system", content = systemPrompt }); }
        foreach (var t in turns) { messages.Add(new { role = t.Role == "model" ? "assistant" : "user", content = t.Text }); }

        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(new { model, messages }) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        using var resp = await _http.SendAsync(req, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return Fail((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        var text = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
        var (inTok, outTok) = (0, 0);
        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            inTok = u.TryGetProperty("prompt_tokens", out var p) ? p.GetInt32() : 0;
            outTok = u.TryGetProperty("completion_tokens", out var c) ? c.GetInt32() : 0;
        }
        return new AiChatResult(true, text, null, inTok, outTok);
    }

    // ===== Claude (messages) =====
    private async Task<AiChatResult> Claude(string apiKey, string? baseUrl, string model, string systemPrompt,
        IReadOnlyList<AiChatTurn> turns, CancellationToken ct)
    {
        var url = $"{Base(baseUrl, "https://api.anthropic.com")}/v1/messages";
        var body = new
        {
            model,
            max_tokens = 1024,
            system = string.IsNullOrWhiteSpace(systemPrompt) ? null : systemPrompt,
            messages = turns.Select(t => new { role = t.Role == "model" ? "assistant" : "user", content = t.Text }).ToArray()
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(body) };
        req.Headers.Add("x-api-key", apiKey);
        req.Headers.Add("anthropic-version", "2023-06-01");
        using var resp = await _http.SendAsync(req, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return Fail((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        var text = doc.RootElement.GetProperty("content")[0].GetProperty("text").GetString();
        var (inTok, outTok) = (0, 0);
        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            inTok = u.TryGetProperty("input_tokens", out var p) ? p.GetInt32() : 0;
            outTok = u.TryGetProperty("output_tokens", out var c) ? c.GetInt32() : 0;
        }
        return new AiChatResult(true, text, null, inTok, outTok);
    }

    private static StringContent JsonContent(object body) =>
        new(JsonSerializer.Serialize(body, new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull }),
            Encoding.UTF8, "application/json");

    // Backoff ante saturacion transitoria del proveedor (Gemini/OpenAI suelen devolver 503 bajo carga).
    // 4 intentos en total: inmediato + esperas de 1.2s / 3s / 6s. Reintenta codigos transitorios Y cortes
    // de transporte (reset de socket / IOException al enviar el cuerpo grande, p.ej. PDF inline).
    private static readonly int[] RetryDelaysMs = { 1200, 3000, 6000 };
    private static bool IsTransientStatus(int status) => status is 429 or 500 or 502 or 503 or 504;

    // Corte de transporte reintenable: reset de conexion (10054), IOException al escribir el cuerpo, etc.
    // NO incluye la cancelacion del llamador ni el timeout del HttpClient (TaskCanceled): esos fallan limpio.
    private static bool IsTransientTransport(Exception ex)
        => ex is System.Net.Http.HttpRequestException or System.IO.IOException or System.Net.Sockets.SocketException
           || ex.InnerException is System.IO.IOException or System.Net.Sockets.SocketException;

    // El HttpRequestMessage (y su contenido) no se puede reenviar; la fabrica lo reconstruye por intento.
    private async Task<HttpResponseMessage> SendWithRetryAsync(Func<HttpRequestMessage> requestFactory, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            var req = requestFactory();
            // HTTP/1.1 explicito: con HTTP/2 el servidor puede resetear el stream antes de terminar de subir
            // el cuerpo grande (PDF inline) y el envio falla ("Unable to write data to the transport connection").
            req.Version = System.Net.HttpVersion.Version11;
            req.VersionPolicy = System.Net.Http.HttpVersionPolicy.RequestVersionExact;

            HttpResponseMessage resp;
            try
            {
                resp = await _http.SendAsync(req, ct);
            }
            catch (Exception ex) when (attempt < RetryDelaysMs.Length && !ct.IsCancellationRequested && IsTransientTransport(ex))
            {
                req.Dispose();
                await Task.Delay(RetryDelaysMs[attempt], ct);   // corte de transporte transitorio: reintentar
                continue;
            }
            req.Dispose();
            if (resp.IsSuccessStatusCode || !IsTransientStatus((int)resp.StatusCode) || attempt >= RetryDelaysMs.Length)
            {
                return resp;
            }
            // 429 por cupo/saldo agotado (tope de gasto): NO es saturacion, reintentar no lo arregla. Leer el cuerpo
            // lo deja en buffer, asi que el llamador lo puede volver a leer.
            if ((int)resp.StatusCode == 429
                && AiQuotaErrors.IsQuotaExhausted(429, await resp.Content.ReadAsStringAsync(ct)))
            {
                return resp;
            }
            resp.Dispose(); // respuesta transitoria: la descartamos y reintentamos tras el backoff
            await Task.Delay(RetryDelaysMs[attempt], ct);
        }
    }

    private static AiChatResult Fail(int status, string raw)
    {
        var snippet = raw.Length > 300 ? raw[..300] : raw;
        return new AiChatResult(false, null, $"El proveedor respondio HTTP {status}. {snippet}");
    }

    // ===================== Function calling =====================

    private async Task<AiCompletion> CompleteWithToolsCoreAsync(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiToolMessage> messages, IReadOnlyList<AiToolSpec> tools, CancellationToken cancellationToken)
    {
        try
        {
            return provider switch
            {
                AiProvider.Claude => await ClaudeWithTools(apiKey, baseUrl, model, systemPrompt, messages, tools, cancellationToken),
                // Gemini con un DOCUMENTO adjunto (p.ej. PDF): el endpoint OpenAI-compat NO acepta PDF, asi que
                // se usa la ruta NATIVA generateContent (inlineData + functionDeclarations), que SI corre tools.
                // Sin documento, Gemini sigue por OpenAI-compat (imagen/audio ya funcionan por ese camino).
                AiProvider.Gemini when messages.Any(m => m.Documents is { Count: > 0 })
                    => await GeminiNativeWithTools(apiKey, baseUrl, model, systemPrompt, messages, tools, cancellationToken),
                _ => await OpenAiCompatibleWithTools(provider, apiKey, baseUrl, model, systemPrompt, messages, tools, cancellationToken)
            };
        }
        catch (Exception ex)
        {
            return new AiCompletion(false, null, $"No se pudo contactar al proveedor: {ex.Message}", 0, 0, Array.Empty<AiToolCall>());
        }
    }

    // Gemini (endpoint OpenAI-compatible), OpenAI/ChatGPT y DeepSeek: formato chat/completions con tools.
    private async Task<AiCompletion> OpenAiCompatibleWithTools(AiProvider provider, string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiToolMessage> messages, IReadOnlyList<AiToolSpec> tools, CancellationToken ct)
    {
        var url = provider switch
        {
            AiProvider.Gemini => $"{Base(baseUrl, "https://generativelanguage.googleapis.com")}/v1beta/openai/chat/completions",
            AiProvider.DeepSeek => $"{Base(baseUrl, "https://api.deepseek.com")}/chat/completions",
            _ => $"{Base(baseUrl, "https://api.openai.com/v1")}/chat/completions"
        };

        var toolDefs = tools.Select(t => (object)new
        {
            type = "function",
            function = new { name = t.Name, description = t.Description ?? "", parameters = ParseSchema(t.ParametersJsonSchema) }
        }).ToArray();

        // Imagenes al modelo principal (ADR-0174): Gemini ya las recibia; ahora tambien DeepSeek/ChatGPT (DeepSeek
        // solo las acepta en mensajes de USUARIO, que es donde van). El audio sigue siendo solo de Gemini.
        var sendsImages = provider != AiProvider.Gemini && messages.Any(IsUserWithImages);
        var (status, raw) = await PostChatAsync(url, apiKey,
            BuildChatBody(model, BuildChatMessages(provider, systemPrompt, messages, withImages: true), toolDefs), ct);
        string? notice = null;
        // Modelo sin vision (400/422 por image_url): UN reintento solo con texto (la lectura del lector de medios ya
        // va en el turno), para que el agente nunca quede mudo. Gemini no entra aqui (siempre tuvo vision).
        if (sendsImages && (status is 400 or 422) && !AiQuotaErrors.IsQuotaExhausted(status, raw))
        {
            var firstError = raw.Length > 300 ? raw[..300] : raw;
            (status, raw) = await PostChatAsync(url, apiKey,
                BuildChatBody(model, BuildChatMessages(provider, systemPrompt, messages, withImages: false), toolDefs), ct);
            if (status is >= 200 and < 300)
            {
                notice = $"El modelo {model} de {provider} no acepto las imagenes (HTTP 400); se respondio sin ellas, solo con la lectura en texto. Detalle: {firstError}";
                _logger.LogWarning("Modelo sin vision: {Provider}/{Model} rechazo image_url; se reintento sin imagenes. {Detail}", provider, model, firstError);
            }
        }
        if (status is < 200 or >= 300) { return FailTools(status, raw); }

        using var doc = JsonDocument.Parse(raw);
        var message = doc.RootElement.GetProperty("choices")[0].GetProperty("message");
        string? text = message.TryGetProperty("content", out var ce) && ce.ValueKind == JsonValueKind.String ? ce.GetString() : null;

        var calls = new List<AiToolCall>();
        if (message.TryGetProperty("tool_calls", out var tcs) && tcs.ValueKind == JsonValueKind.Array)
        {
            foreach (var tc in tcs.EnumerateArray())
            {
                var id = tc.TryGetProperty("id", out var ide) ? ide.GetString() ?? "" : "";
                if (!tc.TryGetProperty("function", out var fn)) { continue; }
                var name = fn.TryGetProperty("name", out var ne) ? ne.GetString() ?? "" : "";
                var argsJson = fn.TryGetProperty("arguments", out var ae)
                    ? (ae.ValueKind == JsonValueKind.String ? ae.GetString() ?? "{}" : ae.GetRawText())
                    : "{}";
                // Gemini por el endpoint OpenAI-compat devuelve la firma en extra_content.google.thought_signature.
                string? sig = null;
                if (tc.TryGetProperty("extra_content", out var ec) && ec.TryGetProperty("google", out var gg)
                    && gg.TryGetProperty("thought_signature", out var tsg) && tsg.ValueKind == JsonValueKind.String)
                {
                    sig = tsg.GetString();
                }
                if (!string.IsNullOrWhiteSpace(name)) { calls.Add(new AiToolCall(id, name, argsJson, sig)); }
            }
        }

        var (inTok, outTok, cachedTok) = (0, 0, 0);
        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            inTok = u.TryGetProperty("prompt_tokens", out var p) ? p.GetInt32() : 0;
            outTok = u.TryGetProperty("completion_tokens", out var c) ? c.GetInt32() : 0;
            // Tokens del prompt servidos desde cache (OpenAI/Gemini-compat: usage.prompt_tokens_details.cached_tokens).
            if (u.TryGetProperty("prompt_tokens_details", out var pd) && pd.ValueKind == JsonValueKind.Object)
            {
                cachedTok = pd.TryGetProperty("cached_tokens", out var ctok) ? ctok.GetInt32() : 0;
            }
        }
        return new AiCompletion(true, text, null, inTok, outTok, calls, cachedTok, notice);
    }

    private static bool IsUserWithImages(AiToolMessage m) =>
        m.Images is { Count: > 0 } && m.ToolCalls is not { Count: > 0 }
        && !string.Equals(m.Role, "tool", StringComparison.OrdinalIgnoreCase)
        && m.Role is not ("model" or "assistant");

    private static object BuildChatBody(string model, List<object> msgs, object[] toolDefs) =>
        toolDefs.Length > 0
            ? new { model, messages = msgs, tools = toolDefs, tool_choice = "auto" }
            : new { model, messages = msgs };

    private async Task<(int Status, string Raw)> PostChatAsync(string url, string apiKey, object body, CancellationToken ct)
    {
        using var resp = await SendWithRetryAsync(() =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(body) };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            return req;
        }, ct);
        return ((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));
    }

    /// <summary>Mensajes chat/completions. Un mensaje de usuario con media va como content [{text},{image_url}...]:
    /// imagenes para todos los proveedores (si <paramref name="withImages"/>), audio solo para Gemini.</summary>
    internal static List<object> BuildChatMessages(AiProvider provider, string systemPrompt, IReadOnlyList<AiToolMessage> messages, bool withImages)
    {
        var msgs = new List<object>();
        if (!string.IsNullOrWhiteSpace(systemPrompt)) { msgs.Add(new { role = "system", content = systemPrompt }); }
        foreach (var m in messages)
        {
            if (string.Equals(m.Role, "tool", StringComparison.OrdinalIgnoreCase))
            {
                msgs.Add(new { role = "tool", tool_call_id = m.ToolCallId, content = m.Text ?? "" });
            }
            else if (m.ToolCalls is { Count: > 0 })
            {
                msgs.Add(new
                {
                    role = "assistant",
                    content = m.Text ?? "",
                    // Gemini (OpenAI-compat) exige la firma de razonamiento en extra_content; los demas proveedores
                    // no reciben ese campo (OpenAI/DeepSeek podrian rechazar claves desconocidas).
                    tool_calls = m.ToolCalls.Select(tc => provider == AiProvider.Gemini
                        ? (object)new
                        {
                            id = tc.Id,
                            type = "function",
                            function = new { name = tc.Name, arguments = tc.ArgumentsJson },
                            extra_content = new { google = new { thought_signature = GeminiSignature(tc) } }
                        }
                        : new
                        {
                            id = tc.Id,
                            type = "function",
                            function = new { name = tc.Name, arguments = tc.ArgumentsJson }
                        }).ToArray()
                });
            }
            else
            {
                var roleO = m.Role is "model" or "assistant" ? "assistant" : "user";
                var images = withImages && m.Images is { Count: > 0 } ? m.Images : null;
                var audios = provider == AiProvider.Gemini && m.Audios is { Count: > 0 } ? m.Audios : null;
                if (roleO == "user" && (images is not null || audios is not null))
                {
                    var parts = new List<object>();
                    if (!string.IsNullOrWhiteSpace(m.Text)) { parts.Add(new { type = "text", text = m.Text }); }
                    foreach (var im in images ?? Array.Empty<AiInlineImage>())
                    {
                        parts.Add(new { type = "image_url", image_url = new { url = $"data:{im.Mime};base64,{im.Base64}" } });
                    }
                    foreach (var au in audios ?? Array.Empty<AiInlineAudio>())
                    {
                        parts.Add(new { type = "input_audio", input_audio = new { data = au.Base64, format = AudioFormat(au.Mime) } });
                    }
                    msgs.Add(new { role = "user", content = parts.ToArray() });
                }
                else
                {
                    msgs.Add(new { role = roleO, content = m.Text ?? "" });
                }
            }
        }
        return msgs;
    }

    // Gemini por su endpoint NATIVO (generateContent) con function calling. Se usa cuando el turno trae un
    // DOCUMENTO (p.ej. PDF): el endpoint OpenAI-compat de Gemini NO acepta PDF por inlineData, y el nativo si,
    // ademas de soportar tools. Imagen/audio tambien viajan como inlineData nativo por esta ruta.
    private async Task<AiCompletion> GeminiNativeWithTools(string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiToolMessage> messages, IReadOnlyList<AiToolSpec> tools, CancellationToken ct)
    {
        var url = $"{Base(baseUrl, "https://generativelanguage.googleapis.com")}/v1beta/models/{model}:generateContent?key={apiKey}";

        var contents = new List<object>();
        for (var mi = 0; mi < messages.Count; mi++)
        {
            var m = messages[mi];
            if (string.Equals(m.Role, "tool", StringComparison.OrdinalIgnoreCase))
            {
                // Resultado(s) de herramienta -> functionResponse (Gemini los empareja por NOMBRE, no por id).
                // Se FUSIONAN los resultados consecutivos en UN solo turno "user" (Gemini prefiere roles
                // alternados; varias herramientas en una ronda van como varias partes functionResponse).
                var frParts = new List<object>();
                while (mi < messages.Count && string.Equals(messages[mi].Role, "tool", StringComparison.OrdinalIgnoreCase))
                {
                    frParts.Add(new { functionResponse = new { name = messages[mi].ToolName ?? "", response = ToResponseObject(messages[mi].Text) } });
                    mi++;
                }
                mi--;   // el for vuelve a incrementar
                contents.Add(new { role = "user", parts = frParts.ToArray() });
            }
            else if (m.ToolCalls is { Count: > 0 })
            {
                var parts = new List<object>();
                if (!string.IsNullOrWhiteSpace(m.Text)) { parts.Add(new { text = m.Text }); }
                foreach (var tc in m.ToolCalls)
                {
                    // Gemini con thinking exige la thoughtSignature de cada functionCall al reenviar el historial.
                    parts.Add(new { functionCall = new { name = tc.Name, args = ParseSchema(tc.ArgumentsJson) }, thoughtSignature = GeminiSignature(tc) });
                }
                contents.Add(new { role = "model", parts = parts.ToArray() });
            }
            else
            {
                var role = m.Role is "model" or "assistant" ? "model" : "user";
                var parts = new List<object>();
                if (!string.IsNullOrWhiteSpace(m.Text)) { parts.Add(new { text = m.Text }); }
                if (m.Images is { Count: > 0 })
                {
                    foreach (var im in m.Images) { parts.Add(new { inlineData = new { mimeType = im.Mime, data = im.Base64 } }); }
                }
                if (m.Documents is { Count: > 0 })
                {
                    foreach (var d in m.Documents) { parts.Add(new { inlineData = new { mimeType = string.IsNullOrWhiteSpace(d.Mime) ? "application/pdf" : d.Mime, data = d.Base64 } }); }
                }
                if (m.Audios is { Count: > 0 })
                {
                    foreach (var au in m.Audios) { parts.Add(new { inlineData = new { mimeType = au.Mime, data = au.Base64 } }); }
                }
                if (parts.Count == 0) { parts.Add(new { text = "" }); }
                contents.Add(new { role, parts = parts.ToArray() });
            }
        }

        object? sysInstr = string.IsNullOrWhiteSpace(systemPrompt) ? null : new { parts = new[] { new { text = systemPrompt } } };
        // Gemini NATIVO acepta solo un subconjunto de OpenAPI en functionDeclarations: rechaza (HTTP 400)
        // claves JSON-Schema como "additionalProperties"/"$schema". Se sanean los esquemas para esta ruta.
        var toolDecls = tools.Select(t => new { name = t.Name, description = t.Description ?? "", parameters = GeminiParams(t.ParametersJsonSchema) }).ToArray();
        object? toolsArr = tools.Count > 0 ? new[] { new { functionDeclarations = toolDecls } } : null;
        object body = new { systemInstruction = sysInstr, contents = contents.ToArray(), tools = toolsArr };

        using var resp = await SendWithRetryAsync(() => new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(body) }, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return FailTools((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        string? text = null;
        var calls = new List<AiToolCall>();
        if (doc.RootElement.TryGetProperty("candidates", out var cands) && cands.ValueKind == JsonValueKind.Array && cands.GetArrayLength() > 0)
        {
            var cand = cands[0];
            if (cand.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
            {
                var idx = 0;
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var te) && te.ValueKind == JsonValueKind.String)
                    {
                        text = (text ?? "") + te.GetString();
                    }
                    else if (part.TryGetProperty("functionCall", out var fc))
                    {
                        var name = fc.TryGetProperty("name", out var ne) ? ne.GetString() ?? "" : "";
                        var argsJson = fc.TryGetProperty("args", out var ae) ? ae.GetRawText() : "{}";
                        var sig = part.TryGetProperty("thoughtSignature", out var tse) && tse.ValueKind == JsonValueKind.String ? tse.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(name)) { calls.Add(new AiToolCall($"call_{idx++}", name, argsJson, sig)); }
                    }
                }
            }
        }

        var (inTok, outTok, cachedTok) = (0, 0, 0);
        if (doc.RootElement.TryGetProperty("usageMetadata", out var um))
        {
            inTok = um.TryGetProperty("promptTokenCount", out var p) ? p.GetInt32() : 0;
            outTok = um.TryGetProperty("candidatesTokenCount", out var c) ? c.GetInt32() : 0;
            // Caching implicito/explicito de Gemini: tokens del prompt servidos desde cache (mas baratos).
            cachedTok = um.TryGetProperty("cachedContentTokenCount", out var cc) ? cc.GetInt32() : 0;
        }
        return new AiCompletion(true, text, null, inTok, outTok, calls, cachedTok);
    }

    /// <summary>Valor comodin documentado por Google para reenviar una functionCall SIN su firma original (p.ej. el
    /// historial se reconstruyo desde la BD y la firma no se persiste): evita el HTTP 400 de Gemini con thinking.</summary>
    internal const string GeminiSkipSignature = "skip_thought_signature_validator";

    /// <summary>Firma a reenviar a Gemini: la real si se conserva; si no, el comodin.</summary>
    internal static string GeminiSignature(AiToolCall tc)
        => string.IsNullOrWhiteSpace(tc.ThoughtSignature) ? GeminiSkipSignature : tc.ThoughtSignature!;

    // El functionResponse de Gemini exige un OBJETO. Si el resultado de la herramienta ya es un objeto JSON,
    // se usa tal cual; si es un array/escalar o no es JSON, se envuelve en { result: <texto> }.
    private static object ToResponseObject(string? json)
    {
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Object) { return doc.RootElement.Clone(); }
            }
            catch { /* no era JSON: se envuelve como texto */ }
        }
        return new { result = json ?? "" };
    }

    // Claude (messages) con tool_use / tool_result.
    private async Task<AiCompletion> ClaudeWithTools(string apiKey, string? baseUrl, string model,
        string systemPrompt, IReadOnlyList<AiToolMessage> messages, IReadOnlyList<AiToolSpec> tools, CancellationToken ct)
    {
        var url = $"{Base(baseUrl, "https://api.anthropic.com")}/v1/messages";

        var msgs = new List<object>();
        foreach (var m in messages)
        {
            if (string.Equals(m.Role, "tool", StringComparison.OrdinalIgnoreCase))
            {
                msgs.Add(new
                {
                    role = "user",
                    content = new object[] { new { type = "tool_result", tool_use_id = m.ToolCallId, content = m.Text ?? "" } }
                });
            }
            else if (m.ToolCalls is { Count: > 0 })
            {
                var blocks = new List<object>();
                if (!string.IsNullOrWhiteSpace(m.Text)) { blocks.Add(new { type = "text", text = m.Text }); }
                foreach (var tc in m.ToolCalls)
                {
                    blocks.Add(new { type = "tool_use", id = tc.Id, name = tc.Name, input = ParseSchema(tc.ArgumentsJson) });
                }
                msgs.Add(new { role = "assistant", content = blocks.ToArray() });
            }
            else
            {
                var roleC = m.Role is "model" or "assistant" ? "assistant" : "user";
                // Vision (Claude): un mensaje de usuario con imagen se manda como content
                // [{text},{image:source base64}] para que el modelo la VEA.
                if (roleC == "user" && m.Images is { Count: > 0 })
                {
                    var blocks = new List<object>();
                    if (!string.IsNullOrWhiteSpace(m.Text)) { blocks.Add(new { type = "text", text = m.Text }); }
                    foreach (var im in m.Images)
                    {
                        blocks.Add(new { type = "image", source = new { type = "base64", media_type = im.Mime, data = im.Base64 } });
                    }
                    msgs.Add(new { role = "user", content = blocks.ToArray() });
                }
                else
                {
                    msgs.Add(new { role = roleC, content = m.Text ?? "" });
                }
            }
        }

        // PROMPT CACHING EXPLICITO (Anthropic): el prefijo FIJO (system = arnes, y la definicion de herramientas) se
        // marca con cache_control ephemeral -> en los turnos siguientes se cobra como lectura de cache (0.1x). En el
        // constructor de formularios arnes + tools son ~20k tokens que se re-envian en CADA turno (40+ por
        // formulario): ahi vive el grueso del costo. Un breakpoint al final del system y otro en la ULTIMA tool
        // cubren todo el prefijo (Anthropic cachea hasta el ultimo breakpoint, en orden tools -> system -> messages).
        var cache = new { type = "ephemeral" };
        var toolDefs = new List<object>();
        for (var i = 0; i < tools.Count; i++)
        {
            var t = tools[i];
            if (i == tools.Count - 1)
            {
                toolDefs.Add(new { name = t.Name, description = t.Description ?? "", input_schema = ParseSchema(t.ParametersJsonSchema), cache_control = cache });
            }
            else
            {
                toolDefs.Add(new { name = t.Name, description = t.Description ?? "", input_schema = ParseSchema(t.ParametersJsonSchema) });
            }
        }
        object? system = string.IsNullOrWhiteSpace(systemPrompt)
            ? null
            : new object[] { new { type = "text", text = systemPrompt, cache_control = cache } };

        // max_tokens: la spec declarativa de apply_form_spec para una seccion completa supera facil los 1024
        // tokens; con el tope viejo el JSON de la tool llegaba TRUNCADO y la llamada fallaba en silencio.
        object body = toolDefs.Count > 0
            ? new { model, max_tokens = 8192, system, messages = msgs, tools = toolDefs.ToArray() }
            : new { model, max_tokens = 8192, system, messages = msgs };

        using var resp = await SendWithRetryAsync(() =>
        {
            var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent(body) };
            req.Headers.Add("x-api-key", apiKey);
            req.Headers.Add("anthropic-version", "2023-06-01");
            return req;
        }, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode) { return FailTools((int)resp.StatusCode, raw); }

        using var doc = JsonDocument.Parse(raw);
        string? text = null;
        var calls = new List<AiToolCall>();
        if (doc.RootElement.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
        {
            foreach (var block in content.EnumerateArray())
            {
                var type = block.TryGetProperty("type", out var te) ? te.GetString() : null;
                if (type == "text") { text = (text ?? "") + block.GetProperty("text").GetString(); }
                else if (type == "tool_use")
                {
                    var id = block.TryGetProperty("id", out var ide) ? ide.GetString() ?? "" : "";
                    var name = block.TryGetProperty("name", out var ne) ? ne.GetString() ?? "" : "";
                    var argsJson = block.TryGetProperty("input", out var inp) ? inp.GetRawText() : "{}";
                    if (!string.IsNullOrWhiteSpace(name)) { calls.Add(new AiToolCall(id, name, argsJson)); }
                }
            }
        }

        // Anthropic reporta input_tokens SIN los tokens de cache: los de lectura (cache_read_input_tokens, 0.1x) y
        // los de creacion (cache_creation_input_tokens, 1.25x) van aparte. Para el contador/estimador: entrada
        // total = los tres; cacheados = los leidos de cache.
        var (inTok, outTok, cachedTok) = (0, 0, 0);
        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            var fresh = u.TryGetProperty("input_tokens", out var p) ? p.GetInt32() : 0;
            var cacheRead = u.TryGetProperty("cache_read_input_tokens", out var cr) && cr.ValueKind == JsonValueKind.Number ? cr.GetInt32() : 0;
            var cacheCreate = u.TryGetProperty("cache_creation_input_tokens", out var cc) && cc.ValueKind == JsonValueKind.Number ? cc.GetInt32() : 0;
            inTok = fresh + cacheRead + cacheCreate;
            cachedTok = cacheRead;
            outTok = u.TryGetProperty("output_tokens", out var c) ? c.GetInt32() : 0;
        }
        return new AiCompletion(true, text, null, inTok, outTok, calls, cachedTok);
    }

    // Formato de audio para el campo input_audio de la API (chat/completions): se deriva del subtipo mime
    // de la nota de voz (audio/ogg -> "ogg", audio/mpeg -> "mp3", etc.). Gemini acepta varios contenedores.
    private static string AudioFormat(string? mime)
    {
        var sub = (mime ?? "").Split('/').LastOrDefault()?.Trim().ToLowerInvariant() ?? "";
        return sub switch
        {
            "mpeg" or "mp3" => "mp3",
            "x-wav" or "wave" or "wav" => "wav",
            "mp4" or "x-m4a" or "m4a" => "m4a",
            "" => "ogg",
            _ => sub   // ogg, webm, aac, flac, opus...
        };
    }

    // Convierte el JSON Schema (texto) en un elemento JSON para incrustarlo en el body. Fallback: objeto vacio.
    private static JsonElement ParseSchema(string schema)
    {
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(schema) ? "{}" : schema);
            return doc.RootElement.Clone();
        }
        catch
        {
            using var fallback = JsonDocument.Parse("{\"type\":\"object\",\"properties\":{}}");
            return fallback.RootElement.Clone();
        }
    }

    // Claves de JSON Schema que el endpoint NATIVO de Gemini (functionDeclarations) NO acepta y devuelve 400.
    private static readonly HashSet<string> GeminiSchemaBlocked = new(StringComparer.Ordinal)
    {
        "additionalProperties", "unevaluatedProperties", "$schema", "$id", "$ref", "$comment", "$defs",
        "definitions", "patternProperties", "const", "oneOf", "allOf", "not", "if", "then", "else",
    };

    // Esquema de parametros saneado para Gemini nativo: quita recursivamente las claves no soportadas,
    // conservando type/properties/items/enum/required/description/format/etc.
    private static JsonNode? GeminiParams(string schema)
    {
        JsonNode? node;
        try { node = JsonNode.Parse(string.IsNullOrWhiteSpace(schema) ? "{}" : schema); }
        catch { node = JsonNode.Parse("{\"type\":\"object\",\"properties\":{}}"); }
        return StripBlockedKeys(node);
    }

    private static JsonNode? StripBlockedKeys(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject obj:
                var res = new JsonObject();
                foreach (var kv in obj)
                {
                    if (GeminiSchemaBlocked.Contains(kv.Key)) { continue; }
                    res[kv.Key] = StripBlockedKeys(kv.Value);
                }
                return res;
            case JsonArray arr:
                var ra = new JsonArray();
                foreach (var el in arr) { ra.Add(StripBlockedKeys(el)); }
                return ra;
            default:
                return node?.DeepClone();
        }
    }

    private static AiCompletion FailTools(int status, string raw)
    {
        var snippet = raw.Length > 400 ? raw[..400] : raw;
        return new AiCompletion(false, null, $"El proveedor respondio HTTP {status}. {snippet}", 0, 0, Array.Empty<AiToolCall>());
    }
}
