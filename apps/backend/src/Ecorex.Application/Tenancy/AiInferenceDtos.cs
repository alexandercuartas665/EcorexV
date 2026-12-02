using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Un turno de la conversacion de prueba. Role: "user" (cliente) o "model" (agente).
/// Attachments es opcional: lleva los recursos que el agente adjunto en ese turno (cuando es model).
/// El proveedor de IA ignora este campo; solo se usa para que el extractor de cache vea TODO el contexto.
/// </summary>
public sealed record AiChatTurn(string Role, string Text, IReadOnlyList<AiChatAttachment>? Attachments = null);

/// <summary>Recurso que el agente decidio entregar en el chat (imagen, video, pdf, ubicacion o texto).</summary>
public sealed record AiChatAttachment(string Name, AgentResourceType ResourceType, string? FileUrl, string? FileName, string? Detail);

/// <summary>
/// Entrada del log de depuracion de prompts. El motor agrega una entrada por cada llamada al
/// proveedor de IA (prompt principal del agente, extractor de cache de datos, etc.) con su
/// fecha/hora, el contenido enviado y, opcionalmente, la respuesta del LLM (util para ver lo
/// que devolvio el extractor de cache antes de parsearlo).
/// </summary>
public sealed record AiDebugPrompt(string Title, DateTimeOffset SentAt, string Content, string? Response = null);

/// <summary>Resultado de una llamada de inferencia, con el consumo de tokens y los recursos a adjuntar.</summary>
/// <param name="DebugPrompts">
/// Log de los prompts enviados a la IA en esta vuelta (uno o mas, en orden cronologico). Util
/// para depurar el chat de prueba; en chat real conviene no enviarlo al cliente final.
/// </param>
public sealed record AiChatResult(bool Ok, string? Text, string? Error, int InputTokens = 0, int OutputTokens = 0,
    IReadOnlyList<AiChatAttachment>? Attachments = null, IReadOnlyList<AiDebugPrompt>? DebugPrompts = null);

// ===== Function calling (herramientas in-process) =====

/// <summary>Definicion de una herramienta que el agente puede invocar: nombre, descripcion y JSON Schema de parametros.</summary>
public sealed record AiToolSpec(string Name, string? Description, string ParametersJsonSchema);

/// <summary>Una llamada a herramienta solicitada por el modelo: id de correlacion, nombre y argumentos en JSON.
/// <see cref="ThoughtSignature"/>: firma de razonamiento que Gemini (2.5/3, modelos con thinking) adjunta a cada
/// functionCall y EXIGE de vuelta en el historial (si falta: HTTP 400 "missing a thought_signature"). Null si el
/// proveedor no la manda o si la llamada se reconstruyo desde la BD (entonces se envia el valor comodin).</summary>
public sealed record AiToolCall(string Id, string Name, string ArgumentsJson, string? ThoughtSignature = null);

/// <summary>
/// Mensaje de una conversacion con herramientas. Role: "user", "assistant"/"model" o "tool".
/// - assistant con ToolCalls: el modelo pidio ejecutar una o mas herramientas.
/// - tool: resultado de una herramienta (ToolCallId + ToolName + Text con el JSON de salida).
/// </summary>
public sealed record AiToolMessage(string Role, string? Text, IReadOnlyList<AiToolCall>? ToolCalls = null,
    string? ToolCallId = null, string? ToolName = null, IReadOnlyList<AiInlineImage>? Images = null,
    IReadOnlyList<AiInlineAudio>? Audios = null, IReadOnlyList<AiInlineDocument>? Documents = null);

/// <summary>Imagen inline (base64 + mime) adjunta a un mensaje de USUARIO para que el modelo la VEA
/// (vision en el bucle de herramientas). Hoy la aprovechan Gemini y Claude; otros proveedores la ignoran.</summary>
public sealed record AiInlineImage(string Base64, string Mime);

/// <summary>Audio inline (base64 + mime) adjunto a un mensaje de USUARIO para que el modelo lo OIGA
/// (nota de voz). Hoy solo lo procesa Gemini; otros proveedores lo ignoran (Claude no acepta audio).</summary>
public sealed record AiInlineAudio(string Base64, string Mime);

/// <summary>Documento inline (base64 + mime + nombre) adjunto a un mensaje de USUARIO para que el modelo lo
/// LEA (p.ej. un PDF de lista de precios). Hoy solo lo procesa Gemini por su ruta NATIVA (generateContent
/// con inlineData); otros proveedores lo ignoran. Los Excel se convierten a texto ANTES de llegar aqui.</summary>
public sealed record AiInlineDocument(string Base64, string Mime, string? FileName = null);

/// <summary>Respuesta del proveedor en modo herramientas: texto final (si lo hay) y/o herramientas a ejecutar.
/// <paramref name="CachedInputTokens"/> son los tokens de entrada que el proveedor sirvio DESDE CACHE (prefijo
/// repetido: system prompt + tools) y factura mas barato; 0 si no hubo cache o el proveedor no lo reporta.</summary>
/// <param name="Notice">Aviso no fatal del cliente (p.ej. el modelo no acepto imagenes y se reintento sin
/// ellas, ADR-0174); el servicio lo deja en la bitacora de prompts.</param>
public sealed record AiCompletion(bool Ok, string? Text, string? Error, int InputTokens, int OutputTokens,
    IReadOnlyList<AiToolCall> ToolCalls, int CachedInputTokens = 0, string? Notice = null);

/// <summary>Parte de un prompt MULTIMODAL: texto O imagen O audio O documento (PDF), cada uno base64 + mime.
/// Para clasificacion/lectura por vision (Gemini y Claude aceptan PDF nativo).</summary>
public sealed record AiVisionPart(string? Text = null, string? ImageBase64 = null, string? ImageMime = null, string? AudioBase64 = null, string? AudioMime = null, string? DocBase64 = null, string? DocMime = null);

/// <summary>
/// Cliente HTTP que habla con cada proveedor de IA (Gemini, OpenAI/ChatGPT, DeepSeek, Claude).
/// Recibe la API key ya descifrada; no persiste ni loggea secretos.
/// </summary>
public interface IAiProviderClient
{
    Task<AiChatResult> CompleteAsync(
        AiProvider provider,
        string apiKey,
        string? baseUrl,
        string model,
        string systemPrompt,
        IReadOnlyList<AiChatTurn> turns,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Igual que CompleteAsync pero habilitando function calling: el modelo puede responder con texto
    /// final o con una o mas llamadas a herramienta (AiToolCall). El motor ejecuta las herramientas
    /// in-process y vuelve a llamar con los resultados hasta que el modelo entrega su respuesta final.
    /// </summary>
    Task<AiCompletion> CompleteWithToolsAsync(
        AiProvider provider,
        string apiKey,
        string? baseUrl,
        string model,
        string systemPrompt,
        IReadOnlyList<AiToolMessage> messages,
        IReadOnlyList<AiToolSpec> tools,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Completa un prompt MULTIMODAL (texto + imagenes) en un unico turno de usuario y devuelve el texto.
    /// Pensado para clasificacion por vision. Solo Gemini y Claude; otros proveedores devuelven error.
    /// </summary>
    Task<AiChatResult> CompleteVisionAsync(
        AiProvider provider,
        string apiKey,
        string? baseUrl,
        string model,
        string systemPrompt,
        IReadOnlyList<AiVisionPart> content,
        CancellationToken cancellationToken = default);
}

/// <summary>Inferencia de agentes del tenant: arma el prompt con la config del agente y llama al proveedor.</summary>
public interface IAiInferenceService
{
    /// <summary>
    /// Ejecuta una conversacion de prueba contra el agente indicado. Usa la API key/proveedor/modelo
    /// configurados por la plataforma. systemPromptOverride permite probar un prompt aun sin guardar.
    /// </summary>
    /// <param name="actorUserId">Usuario que opera la prueba; se usa como actor de las herramientas (reservas/auditoria).</param>
    /// <param name="imageBase64">Imagen opcional adjunta a la prueba (caja de arena), disponible para herramientas de vision.</param>
    Task<AiChatResult> TestChatAsync(Guid agentId, IReadOnlyList<AiChatTurn> turns, string? systemPromptOverride = null, Guid? actorUserId = null, string? imageBase64 = null, string? imageMime = null, IReadOnlyList<AiToolRunContext.PendingAttachment>? attachments = null, string? audioBase64 = null, string? audioMime = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atencion real por una linea de WhatsApp. La sesion de cache es la conversacion (linea+contacto),
    /// asi los datos de un cliente no se mezclan con los de otro. autonomous decide si el agente
    /// reserva/cancela de verdad (true) o solo registra solicitudes para que un asesor las confirme (false).
    /// El resultado incluye DebugPrompts (prompts + herramientas) para persistir la bitacora de atencion.
    /// </summary>
    /// <param name="images">Imagenes ENTRANTES no respondidas (incluye documentos con mime de imagen), para que el modelo las VEA y se extraigan sus campos.</param>
    /// <param name="documents">Documentos ENTRANTES no respondidos (p.ej. PDF), para que el modelo los LEA (ruta nativa Gemini) y se extraigan.</param>
    /// <param name="audios">Notas de voz ENTRANTES no respondidas; se transcriben a texto y se anexan al ultimo turno (ruta Gemini).</param>
    Task<AiChatResult> RespondAsync(Guid agentId, Guid sessionId, IReadOnlyList<AiChatTurn> turns, bool autonomous, Guid actorUserId,
        IReadOnlyList<AiInlineImage>? images = null,
        IReadOnlyList<AiInlineDocument>? documents = null,
        IReadOnlyList<AiInlineAudio>? audios = null,
        CancellationToken cancellationToken = default);
}
