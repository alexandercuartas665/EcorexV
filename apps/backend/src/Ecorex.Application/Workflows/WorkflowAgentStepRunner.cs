using Ecorex.Application.Common;
using Ecorex.Application.Forms;
using Ecorex.Application.Organization;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Workflows;

/// <summary>
/// Implementacion de <see cref="IWorkflowAgentStepRunner"/>.
///
/// ORDEN DELIBERADO de las tres fases, y el porque de cada frontera:
///   1. LEER (sin transaccion): paso, agente del nodo, contexto de la ola 1 y cupo del plan.
///   2. LLAMAR AL PROVEEDOR (sin transaccion, sin nada abierto): tarda segundos y puede fallar.
///      Sostener una transaccion mientras se espera a un tercero por red bloquearia filas del
///      historial durante todo ese tiempo y un timeout del proveedor revertiria trabajo del flujo
///      que nada tiene que ver con el. Por eso la llamada vive en IWorkflowAgentInvoker y aqui no
///      hay ni un BeginTransaction abierto cuando se hace.
///   3. DECIDIR Y PERSISTIR (transaccion corta): marca de intento + autor + propuesta/motivo, y en
///      modo Autonomous el cierre del paso via el motor, que aporta su propio avance en cascada.
///
/// El consumo (AiUsageLog) se registra ANTES de abrir la transaccion de la fase 3: los tokens ya se
/// gastaron en el proveedor, asi que el registro no puede quedar atado a que la escritura del paso
/// prospere. Un consumo que se pierde en un rollback es un consumo que el tenant no paga y la
/// plataforma si.
/// </summary>
public sealed class WorkflowAgentStepRunner : IWorkflowAgentStepRunner
{
    /// <summary>Fuente que queda en AiUsageLog para distinguir este gasto del chat y las pruebas.</summary>
    public const string UsageSource = "workflow-agent";

    private readonly IApplicationDbContext _db;
    private readonly IWorkflowAgentContextBuilder _contextBuilder;
    private readonly IWorkflowAgentInvoker _invoker;
    private readonly IAiUsageService _usage;
    private readonly INodeAssigneeResolver _assigneeResolver;
    private readonly IWorkflowEngine _engine;
    private readonly IFormResponseService _forms;
    private readonly Voice.IRetellVoiceService _voice;
    private readonly IWorkflowAgentWhatsApp _whatsApp;
    private readonly IAgentProgressBroadcaster _progress;
    private readonly ITaskBroadcaster _taskBroadcaster;
    private readonly INotifyTokenResolver _tokens;
    private readonly TimeProvider _clock;
    private readonly ILogger<WorkflowAgentStepRunner> _logger;

    /// <summary>ADR-0092: tope de preguntas por WhatsApp en una misma conversacion de un paso, para acotar el
    /// costo y evitar ciclos si la persona no da el dato. Superado -> el paso vuelve a una persona.</summary>
    private const int MaxWhatsAppAsks = 4;

    /// <summary>
    /// CIRCUIT BREAKER anti-loop por FALLO DE ENTREGA: si el paso espera una respuesta de WhatsApp y los ULTIMOS
    /// K salientes de esa conversacion estan TODOS en DeliveryStatus=failed, el cliente NO esta recibiendo (saldo
    /// del proveedor, numero sin WhatsApp, WABA restringida). Se DETIENE el agente del paso -sin invocar al
    /// modelo- y el paso vuelve a una persona, en vez de seguir redactando y "enviando" mensajes que nunca llegan
    /// (que fue lo que quemo el cupo de Gemini). El estado de entrega lo setea el webhook de estado del proveedor
    /// (ADR-0135/0137), asincrono: para cuando el paso se re-dispara (reintento/cadencia), los salientes previos
    /// ya tienen su estado definitivo, asi que el breaker ve el fallo real.
    /// </summary>
    private const int DeliveryFailStreakToBreak = 3;

    /// <summary>
    /// TOPE DURO de invocaciones del modelo por paso: backstop INDEPENDIENTE del envio. Aunque el agente no envie
    /// (solo lea/espere y se re-dispare por cadencia o reanudacion), nunca invoca al proveedor mas de estas veces
    /// en un mismo paso; superado, el paso se detiene y vuelve a una persona. Es la red que corta un bucle que el
    /// breaker de entrega no ve (porque no hubo envio fallido que medir). Configurable por entorno
    /// (ECOREX_AGENT_MAX_INVOKES_PER_STEP), 20 por defecto.
    /// </summary>
    private static readonly int MaxAgentInvokesPerStep = ReadEnvInt("ECOREX_AGENT_MAX_INVOKES_PER_STEP", 20, 3, 1000);

    /// <summary>
    /// Tope de reloj de UNA corrida del agente (la llamada al proveedor + su bucle de herramientas). Acota un
    /// proveedor colgado: superado, el paso vuelve a una persona con el motivo. Configurable por entorno
    /// (ECOREX_AGENT_RUN_TIMEOUT_MIN), 6 min por defecto.
    /// </summary>
    private static readonly int RunTimeoutMinutes = ReadEnvInt("ECOREX_AGENT_RUN_TIMEOUT_MIN", 6, 1, 60);

    /// <summary>
    /// Cuanto puede quedar un paso EN ESPERA (llamada/WhatsApp) antes de que el reaper lo cierre por tiempo
    /// agotado. Evita que un paso quede colgado indefinidamente si la respuesta nunca llega. Configurable por
    /// entorno (ECOREX_AGENT_WAIT_TIMEOUT_HOURS), 6 horas por defecto.
    /// </summary>
    public static readonly int WaitTimeoutHours = ReadEnvInt("ECOREX_AGENT_WAIT_TIMEOUT_HOURS", 6, 1, 720);

    /// <summary>Ola 3 (ADR-0190): minutos por defecto entre reintentos de llamada "sin contacto" cuando el nodo no
    /// configura <see cref="WorkflowNodeAgent.VoiceRetryMinutes"/>. Configurable por entorno
    /// (ECOREX_VOICE_RETRY_MIN), 30 por defecto.</summary>
    private static readonly int DefaultVoiceRetryMinutes = ReadEnvInt("ECOREX_VOICE_RETRY_MIN", 30, 1, 1440);

    private static int ReadEnvInt(string name, int fallback, int min, int max)
    {
        var raw = Environment.GetEnvironmentVariable(name);
        return int.TryParse(raw, out var v) ? Math.Clamp(v, min, max) : fallback;
    }

    public WorkflowAgentStepRunner(
        IApplicationDbContext db,
        IWorkflowAgentContextBuilder contextBuilder,
        IWorkflowAgentInvoker invoker,
        IAiUsageService usage,
        INodeAssigneeResolver assigneeResolver,
        IWorkflowEngine engine,
        IFormResponseService forms,
        Voice.IRetellVoiceService voice,
        IWorkflowAgentWhatsApp whatsApp,
        IAgentProgressBroadcaster progress,
        ITaskBroadcaster taskBroadcaster,
        INotifyTokenResolver tokens,
        TimeProvider clock,
        ILogger<WorkflowAgentStepRunner> logger)
    {
        _db = db;
        _contextBuilder = contextBuilder;
        _invoker = invoker;
        _usage = usage;
        _assigneeResolver = assigneeResolver;
        _engine = engine;
        _forms = forms;
        _voice = voice;
        _whatsApp = whatsApp;
        _progress = progress;
        _taskBroadcaster = taskBroadcaster;
        _tokens = tokens;
        _clock = clock;
        _logger = logger;
    }

    public async Task<WorkflowAgentStepOutcome> RunAsync(Guid stepId, CancellationToken cancellationToken = default)
    {
        // ---- Fase 1: RECLAMAR el paso (claim atomico) ----

        // Antes de nada se RECLAMA el paso con un UPDATE condicional: marca AgentAttemptedAt solo si el paso
        // SIGUE vigente, Pending y SIN intentar. Esto evita que DOS despachadores -incluso de procesos
        // distintos que comparten la misma BD de desarrollo- corran el MISMO paso en paralelo. Ese era el bug
        // que cerraba "no desea comprar" por silencio: una instancia preguntaba por WhatsApp y otra (con un
        // binario viejo, sin el guard de seguimiento) enrutaba la compuerta a la vez. Con el claim, solo UNA
        // corrida gana el UPDATE y el resto se retira. Sin filtro manual por TenantId (regla 1 de CLAUDE.md):
        // el filtro global ya excluye del UPDATE cualquier paso de otro tenant.
        var claimedAt = _clock.GetUtcNow();
        var claimed = await _db.WorkflowStepHistories
            .Where(s => s.Id == stepId && s.IsCurrent && s.Status == WorkflowStepStatus.Pending
                && s.AgentAttemptedAt == null && (s.StartAt == null || s.StartAt <= claimedAt))
            .ExecuteUpdateAsync(
                set => set.SetProperty(s => s.AgentAttemptedAt, (DateTimeOffset?)claimedAt), cancellationToken);
        if (claimed == 0)
        {
            // Otra corrida ya lo tomo, o ya no aplica (cerrado, no vigente, o aun no arranca): nada que hacer.
            return WorkflowAgentStepOutcome.AlreadyAttempted;
        }

        // La entidad rastreada se materializa DESPUES del claim, asi su token de concurrencia (xmin) ya refleja
        // el UPDATE y el SaveChanges posterior del paso no choca con el propio claim.
        var step = await _db.WorkflowStepHistories.FirstOrDefaultAsync(s => s.Id == stepId, cancellationToken);
        if (step is null)
        {
            return WorkflowAgentStepOutcome.NotApplicable;
        }

        try
        {
            return await RunClaimedAsync(step, cancellationToken);
        }
        catch
        {
            // El paso revento sin resolverse: se SUELTA el claim (solo si sigue siendo el nuestro y el paso no
            // avanzo) para que el proximo ciclo del despachador lo reintente, igual que antes de existir el claim.
            await ReleaseClaimAsync(stepId, claimedAt);
            throw;
        }
    }

    /// <summary>Suelta el claim atomico (AgentAttemptedAt) de un paso que revento sin resolverse, para que el
    /// proximo ciclo del despachador lo reintente. Solo lo suelta si SIGUE siendo nuestro claim (misma marca) y
    /// el paso no avanzo (vigente y Pending): asi nunca "revive" un paso que si se resolvio por otra via. Corre
    /// con CancellationToken.None (debe soltar aunque el error haya sido una cancelacion) y es best-effort: nunca
    /// tapa la excepcion original.</summary>
    private async Task ReleaseClaimAsync(Guid stepId, DateTimeOffset claimedAt)
    {
        try
        {
            await _db.WorkflowStepHistories
                .Where(s => s.Id == stepId && s.AgentAttemptedAt == claimedAt
                    && s.IsCurrent && s.Status == WorkflowStepStatus.Pending)
                .ExecuteUpdateAsync(
                    set => set.SetProperty(s => s.AgentAttemptedAt, (DateTimeOffset?)null), CancellationToken.None);
        }
        catch { /* best-effort: soltar el claim nunca debe ocultar el error que lo provoco */ }
    }

    /// <summary>Cuerpo del paso una vez RECLAMADO (ver RunAsync): arma el contexto, llama al proveedor y decide.
    /// Se separo de RunAsync para que el claim atomico y la liberacion en caso de error queden en un solo lugar.</summary>
    private async Task<WorkflowAgentStepOutcome> RunClaimedAsync(
        WorkflowStepHistory step, CancellationToken cancellationToken)
    {
        var nodeAgent = await _db.WorkflowNodeAgents.AsNoTracking()
            .FirstOrDefaultAsync(a => a.NodeId == step.NodeId, cancellationToken);
        if (nodeAgent is null)
        {
            return WorkflowAgentStepOutcome.NoAgent;
        }

        // ---- RED DE SEGURIDAD: SEGUIMIENTO DE UN CASO YA DECIDIDO (va antes de todo: sin escribir ni gastar tokens).
        // Un paso de seguimiento (nodo con cadencia) solo existe para obtener la decision del cliente. Si el caso ya
        // llego a un evento de fin, o el cliente ya decidio por el enlace en una rama hermana, el paso se cierra en
        // silencio y suelta la linea. El cierre normal lo hacen el motor (al llegar al fin) y la pagina del enlace;
        // esto cubre lo que se les escape (pasos viejos, carreras, flujos que avanzan por otra via).
        var decidedReason = await FollowUpAlreadyDecidedAsync(step, cancellationToken);
        if (decidedReason is not null)
        {
            return await CloseDecidedFollowUpAsync(step, decidedReason, cancellationToken);
        }

        // ---- FRENOS ANTI-LOOP (van ANTES de armar contexto e invocar al modelo: si el paso debe detenerse, no se
        // gasta ni una llamada al proveedor). Ambos cortan DURO (FinalizeAsFailureAsync, allowRoute:false): fijan
        // AgentAttemptedAt y limpian la espera, sin importar la politica OnFailure del nodo, para que el barrido NO
        // vuelva a tomar el paso (ReturnToPersonAsync, en cambio, con OnFailure=Retry dejaria el paso para re-barrer
        // y el bucle seguiria). El paso queda vigente y Pending para una persona, con el motivo real en la bitacora.

        // 1) TOPE DURO de invocaciones por paso: backstop independiente del envio.
        if (step.AgentInvokeCount >= MaxAgentInvokesPerStep)
        {
            _logger.LogWarning(
                "Paso {StepId}: tope duro de invocaciones del agente alcanzado ({Count}/{Max}); se detiene y vuelve a una persona.",
                step.Id, step.AgentInvokeCount, MaxAgentInvokesPerStep);
            return await FinalizeAsFailureAsync(step, nodeAgent,
                $"El agente invoco al modelo {step.AgentInvokeCount} veces en este paso (tope {MaxAgentInvokesPerStep}); se detiene para no gastar de mas y el paso queda para una persona.",
                allowRoute: false, cancellationToken);
        }

        // 2) CIRCUIT BREAKER por FALLO DE ENTREGA (K salientes seguidos en failed): el cliente no esta recibiendo,
        // no tiene sentido invocar al modelo para redactar otro mensaje que tampoco llegara.
        if (step.PendingWhatsAppConversationId is Guid breakerConvId)
        {
            var lastOutboundStatuses = await _db.Messages.AsNoTracking()
                .Where(m => m.ConversationId == breakerConvId && m.Direction == MessageDirection.Outbound)
                .OrderByDescending(m => m.SentAt)
                .Take(DeliveryFailStreakToBreak)
                .Select(m => m.DeliveryStatus)
                .ToListAsync(cancellationToken);
            if (lastOutboundStatuses.Count >= DeliveryFailStreakToBreak
                && lastOutboundStatuses.All(s => string.Equals(s, "failed", StringComparison.OrdinalIgnoreCase)))
            {
                _logger.LogWarning(
                    "Paso {StepId}: los ultimos {K} WhatsApp de la conversacion {ConvId} fallaron en la entrega; se detiene el seguimiento y vuelve a una persona.",
                    step.Id, DeliveryFailStreakToBreak, breakerConvId);
                return await FinalizeAsFailureAsync(step, nodeAgent,
                    $"Los ultimos {DeliveryFailStreakToBreak} WhatsApp a este contacto fallaron en la entrega (estado del proveedor: failed); el cliente no los esta recibiendo. Se detiene el seguimiento automatico para no gastar de mas; el paso queda para una persona (revisa el numero del contacto y el saldo/estado de la linea de WhatsApp).",
                    allowRoute: false, cancellationToken);
            }
        }

        var contextResult = await _contextBuilder.BuildAsync(step.Id, cancellationToken);
        if (!contextResult.IsOk || contextResult.Value is null)
        {
            // No se pudo armar el contexto: es un "no pudo" como cualquier otro, con su motivo.
            return await ReturnToPersonAsync(
                step, nodeAgent,
                $"No se pudo preparar el contexto del paso para el agente: {contextResult.Error}",
                cancellationToken);
        }
        var context = contextResult.Value;

        // ---- Ola 3 (ADR-0190): politica AUTOMATICA de reintento de la LLAMADA DE VOZ (sin gastar un turno de LLM) ----
        // Solo cuando el paso se REANUDA tras una llamada (hay PendingVoiceCallId y su resultado en el contexto) y esa
        // llamada quedo SIN CONTACTO (no contesto / buzon / ocupado / fallo de marcado). Si quedan intentos
        // (VoiceCallCount < MaxVoiceCalls) se reprograma la siguiente llamada al intervalo configurado, respetando la
        // ventana horaria del tenant; determinista y barato (no se consulta al modelo). Agotados los intentos (o si
        // hubo contacto) NO se toca nada aqui y sigue el flujo normal: el agente decide la ruta por el transcript, cae
        // a WhatsApp si esta permitido, o aplica la politica OnFailure. El buzon (voicemail_reached) cuenta como
        // no-contacto (colgar y reintentar), igual que no-contesta.
        if (context.VoiceCallResult is { } vcr
            && !string.IsNullOrWhiteSpace(step.PendingVoiceCallId)
            && IsTerminalCallStatus(vcr.Status)
            && context.Assignment?.VoiceAiAgentId is Guid retryVoiceAgentId
            && (context.Assignment?.AllowsChannel(WorkflowAgentChannel.Voz) ?? true))
        {
            var noContact = Voice.RetellVoiceService.IsNoContactReason(vcr.DisconnectionReason)
                || ((vcr.DurationSeconds is not int dsec || dsec <= 0) && string.IsNullOrWhiteSpace(vcr.Transcript));
            var maxCalls = nodeAgent.MaxVoiceCalls ?? 0;
            if (noContact && maxCalls > 1 && step.VoiceCallCount < maxCalls)
            {
                var autoRetry = await TryAutoRedialAsync(step, nodeAgent, context, retryVoiceAgentId, cancellationToken);
                if (autoRetry is { } retryOutcome) { return retryOutcome; }
            }
        }

        // ANTI-RAFAGA (gemelo del fix de SARA): se avanza el cursor del paso hasta el ULTIMO entrante que esta foto
        // incorporo. Efectos: (1) un mensaje que entre DURANTE la corrida queda con SentAt > cursor y, como ChatIngest
        // bumpea el token de concurrencia al limpiar AgentAttemptedAt, el "pisado" de este paso revienta y el barrido
        // re-atiende ese mensaje como fresco; (2) en el re-run, la frescura se ancla en el cursor (no en el ultimo
        // saliente), asi un mensaje llegado antes de nuestra respuesta no queda "antes del saliente" y se tragia. Se
        // persiste con el cierre/pausa de abajo (misma entidad rastreada); si la corrida revienta, el rollback lo
        // revierte y el mensaje sigue "sin responder".
        if (context.WhatsAppReplyResult?.LatestInboundAt is DateTimeOffset seenInbound
            && seenInbound > (step.WhatsAppAnsweredInboundAt ?? DateTimeOffset.MinValue))
        {
            step.WhatsAppAnsweredInboundAt = seenInbound;
        }

        // Cupo del plan (requisito d): un agente NO consume sin control. Si el limite es duro y ya
        // se agoto el mes, ni siquiera se llama al proveedor y el paso vuelve a una persona: el
        // proceso del cliente sigue corriendo aunque su cupo de IA se haya acabado.
        var quota = await _usage.GetQuotaAsync(cancellationToken);
        if (quota.Exceeded && quota.Hard)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent,
                $"Se agoto el cupo mensual de tokens de IA del plan ({quota.MonthlyLimitTokens:N0}). "
                    + "El paso queda para atencion humana.",
                cancellationToken);
        }

        // ---- Fase 2: llamar al proveedor (NADA abierto: ni transaccion, ni bloqueos) ----

        // Capa 2 (ADR-0091): progreso EN VIVO. Se resuelve el taskId una vez y el invoker llama al callback
        // cada ronda; el runner lo transmite por SignalR (best-effort, fire-and-forget) para que el nodo abierto
        // muestre el "pensamiento" del agente y los tokens creciendo. El broadcaster usa su propio IHubContext
        // (no el _db), asi que no interfiere con la regla de "nada abierto" de la fase 2.
        var taskId = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == step.InstanceId).Select(i => i.TaskItemId).FirstOrDefaultAsync(cancellationToken);

        // Log del agente (C): recolectamos las fases que el invoker reporta EN VIVO por el callback, para
        // persistirlas como bitacora legible del paso ADEMAS de transmitirlas por SignalR.
        var rounds = new List<string>();
        Action<string, long> onProgress = (phase, tokens) =>
        {
            if (!string.IsNullOrWhiteSpace(phase)) { rounds.Add(phase.Trim()); }
            if (taskId is Guid tp) { ReportProgress(step.TenantId, tp, step.NodeId, phase, tokens); }
        };

        var attemptNo = step.AgentAttemptCount + 1;

        // TOPE DURO anti-loop: se cuenta ESTA invocacion (vamos a llamar al proveedor). Se persiste junto con el
        // cierre/pausa/devolucion de abajo (misma entidad rastreada); si la corrida revienta antes de cualquier
        // SaveChanges, se suelta el claim y no se persiste -coherente: no hubo decision que cobrar al contador.
        step.AgentInvokeCount += 1;

        // Tope de reloj de la corrida (B): un proveedor colgado no debe dejar el paso "trabajando" sin fin.
        WorkflowAgentInvocationResult invocation;
        using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeoutCts.CancelAfter(TimeSpan.FromMinutes(RunTimeoutMinutes));
            try
            {
                invocation = await _invoker.InvokeAsync(context, timeoutCts.Token, onProgress);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Fue el timeout de la corrida (no un apagado del proceso): se trata como "no pudo".
                AppendRun(step, attemptNo, 0, rounds, "tiempo de ejecucion agotado");
                return await ReturnToPersonAsync(
                    step, nodeAgent,
                    $"El agente supero el tiempo maximo de ejecucion ({RunTimeoutMinutes} min) sin resolver.",
                    cancellationToken);
            }
        }

        var runTokens = (long)invocation.InputTokens + invocation.OutputTokens;

        // Consumo: se registra aunque el intento fallara (los tokens de una llamada fallida a mitad
        // de camino tambien se facturan). Va en su propio SaveChanges, fuera de la transaccion de
        // abajo, para que un rollback del paso no borre un gasto que ya ocurrio.
        if (invocation.Ok || invocation.InputTokens > 0 || invocation.OutputTokens > 0)
        {
            await _usage.RecordAsync(
                nodeAgent.AiAgentId, invocation.Provider, invocation.Model,
                invocation.InputTokens, invocation.OutputTokens, UsageSource, invocation.Ok, cancellationToken);
        }

        // Tokens y bitacora del paso: se anexan a la instancia RASTREADA; cualquier SaveChanges posterior
        // (propuesta, pausa, cierre o devolucion) los persiste junto con la decision.
        step.AgentTokensUsed = (step.AgentTokensUsed ?? 0) + (int)Math.Min(runTokens, int.MaxValue);
        AppendRun(step, attemptNo, runTokens, rounds,
            invocation.Ok ? "ok" : ("no pudo: " + (invocation.Error ?? "sin detalle")));

        // Bitacora del agente (/bitacora-agente): se registra SIEMPRE (antes solo cuando el agente resolvia OK)
        // el CONTEXTO que recibio el agente (con el mapa del flujo y la respuesta fresca del cliente) y su DECISION
        // -incluidos los "no pudo" y los "sigue esperando"-, para ver QUE recibio y POR QUE decidio asi. El agente
        // de la linea (SARA) tambien lo lee como contexto. Best-effort: nunca rompe el paso.
        try { await LogAgentDecisionToBitacoraAsync(step, context, invocation, cancellationToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "No se pudo registrar la decision del agente en /bitacora-agente (paso {StepId}).", step.Id); }

        // GUARD DE SEGUIMIENTO (raiz del bug de "la linea perdida"): una COMPUERTA con cadencia NUNCA se rinde por
        // SILENCIO. Si el cliente no ha dado una respuesta fresca y el agente NO eligio enviar un recordatorio ni
        // llamar, el paso SIGUE EN ESPERA -aunque el agente haya dicho "no puedo decidir" o la corrida fallara-: no
        // se devuelve a una persona ni se suelta la conversacion. Si se soltara, SARA retomaria la linea y cerraria
        // el caso por su cuenta (creando tarea/lead), que es justo lo que no queremos. Va ANTES del chequeo !Ok
        // porque "debo esperar la respuesta" vuelve como !Ok y antes caia a ReturnToPerson.
        if (context.Node.NodeType == WorkflowNodeType.ExclusiveGateway
            && context.WhatsAppReplyResult is null
            && invocation.WhatsAppRequest is null && invocation.CallRequest is null)
        {
            var waitFollowUpJson = await _db.WorkflowNodes.AsNoTracking()
                .Where(n => n.Id == step.NodeId).Select(n => n.AgentFollowUpJson)
                .FirstOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(waitFollowUpJson))
            {
                _logger.LogInformation(
                    "Paso {StepId}: compuerta de seguimiento SIN respuesta fresca del cliente; se mantiene EN ESPERA (no se devuelve a persona por silencio).", step.Id);
                return await KeepWaitingForReplyAsync(step, nodeAgent, waitFollowUpJson!, cancellationToken);
            }
        }

        if (!invocation.Ok)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent,
                invocation.Error ?? "El agente no pudo resolver el paso.",
                cancellationToken);
        }

        // ADR-0124: el agente pidio etiquetar la tarea (el motivo con matiz) via 'etiquetar_tarea'. Se resuelven/
        // crean en el catalogo del tenant y se asignan a la tarea. Best-effort: nunca rompe el paso.
        if (invocation.RequestedTagNames is { Count: > 0 } && taskId is Guid tagTaskId)
        {
            try { await ApplyRequestedTagsAsync(step.TenantId, tagTaskId, invocation.RequestedTagNames, cancellationToken); }
            catch (Exception ex) { _logger.LogWarning(ex, "No se pudieron aplicar las etiquetas del agente a la tarea (paso {StepId}).", step.Id); }
        }

        // ---- Fase 3: decidir y persistir (transaccion corta) ----

        // ADR-0091: el agente pidio una llamada para conseguir un dato. Se coloca (asincrona) y el paso queda
        // EN ESPERA; el webhook de Retell lo reanudara con el resultado. No se toca el resto de la decision.
        if (invocation.CallRequest is not null)
        {
            return await PauseForCallAsync(step, nodeAgent, context, invocation.CallRequest, invocation.RetryInMinutes, cancellationToken);
        }

        // ADR-0092: el agente pidio preguntar por WhatsApp. Se envia (asincrono) y el paso queda EN ESPERA de la
        // respuesta; la ingesta de chat lo reanudara. Mismo trato que la llamada.
        if (invocation.WhatsAppRequest is not null)
        {
            return await PauseForWhatsAppAsync(step, nodeAgent, context, invocation.WhatsAppRequest, invocation.RetryInMinutes, cancellationToken);
        }

        // El tipo de nodo decide la FORMA de la decision: una COMPUERTA elige una RUTA (ola B), un Task con
        // formulario lo LLENA (ola C, Fields != null), y un Task de decision fija un RESULTADO.
        var isGateway = context.Node.NodeType == WorkflowNodeType.ExclusiveGateway;
        var isForm = invocation.Fields is not null;

        // En una compuerta se resuelve la ruta ANTES de tocar el paso: si el agente no eligio una salida
        // valida, es un "no pudo" y el paso vuelve a una persona (nunca se enruta a ciegas).
        Guid? routeTargetId = null;
        string? routeLabel = null;
        if (isGateway)
        {
            // GUARD SEGUIMIENTO (decision del usuario): un nodo con CADENCIA de seguimiento ESPERA la respuesta
            // del cliente. El agente NO decide la compuerta por su cuenta: solo enruta cuando el cliente da una
            // respuesta REAL (WhatsAppReplyResult). Sin respuesta nueva, el paso SIGUE EN ESPERA -nunca se rinde,
            // ni siquiera agotada la cadencia- en vez de cerrar "no desea comprar" por silencio.
            var followUpJson = await _db.WorkflowNodes.AsNoTracking()
                .Where(n => n.Id == step.NodeId).Select(n => n.AgentFollowUpJson)
                .FirstOrDefaultAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(followUpJson) && context.WhatsAppReplyResult is null)
            {
                return await KeepWaitingForReplyAsync(step, nodeAgent, followUpJson!, cancellationToken);
            }
            if (string.IsNullOrWhiteSpace(invocation.Route))
            {
                return await ReturnToPersonAsync(
                    step, nodeAgent, "El agente no eligio una ruta para la compuerta.", cancellationToken);
            }
            var (targetId, targetName) = await ResolveRouteTargetAsync(step.NodeId, invocation.Route!, cancellationToken);
            if (targetId is null)
            {
                return await ReturnToPersonAsync(
                    step, nodeAgent,
                    $"El agente eligio una ruta ('{invocation.Route}') que no es una salida de esta compuerta.",
                    cancellationToken);
            }
            routeTargetId = targetId;
            routeLabel = targetName ?? invocation.Route;
        }
        else if (!isForm && string.IsNullOrWhiteSpace(invocation.Result))
        {
            return await ReturnToPersonAsync(
                step, nodeAgent, "El agente no indico un resultado para el paso.", cancellationToken);
        }

        var now = _clock.GetUtcNow();
        step.AgentAttemptedAt = now;
        // ADR-0120: el paso se RESUELVE (no se pausa): deja de "poseer" la conversacion para que el agente de la
        // linea (SARA) vuelva a atender. Si veniamos de una pregunta por WhatsApp o una llamada, su espera termino.
        await ReleaseConversationHoldAsync(step, cancellationToken);   // ADR-0122: suelta la marca en la conversacion
        step.PendingWhatsAppConversationId = null;
        step.PendingVoiceCallId = null;
        step.AgentNextRetryAt = null;   // ADR-0121: resuelto -> no hay reintento pendiente.
        // La propuesta guardada: la ruta en una compuerta, "Formulario" en un llenado, o el resultado en un Task.
        step.AgentProposalResult = isGateway ? Clip(routeLabel, 20) : (isForm ? "Formulario" : invocation.Result);
        step.AgentProposalComment = invocation.Comment;

        // FORMULARIO (ola C): se atiende como una persona -> materializa el draft/link del paso y lo guarda por
        // SaveAsync (misma validacion, reglas on-submit y cierre de paso). Autonomo=envia, Propone=deja el draft.
        if (isForm)
        {
            return await SubmitAgentFormAsync(step, nodeAgent, invocation, cancellationToken);
        }

        if (nodeAgent.Autonomy == WorkflowAgentAutonomy.Autonomous)
        {
            // El agente CIERRA el paso. El autor registrado es el agente (executedByAiAgentId) y el
            // usuario queda en null: nadie humano tomo esta decision y la traza no debe sugerir que si.
            // El motor abre su transaccion y guarda tambien los campos de arriba (misma instancia
            // rastreada por el DbContext scoped), asi que el intento y el cierre son atomicos.
            var completed = isGateway
                ? await _engine.ChooseGatewayRouteAsync(
                    step.InstanceId, step.Id, routeTargetId!.Value, tenantUserId: null,
                    note: invocation.Comment, executedByAiAgentId: nodeAgent.AiAgentId, cancellationToken: cancellationToken)
                : await _engine.CompleteStepAsync(
                    step.InstanceId, step.Id, executedByTenantUserId: null,
                    approvalResult: invocation.Result, approvalComment: invocation.Comment,
                    executedByAiAgentId: nodeAgent.AiAgentId, cancellationToken: cancellationToken);

            if (!completed.IsOk && completed.Status != WorkflowEngineStatus.StuckDetected)
            {
                // El motor rechazo el avance (conflicto de concurrencia, instancia ya cerrada...).
                // No se puede dejar el paso a medias: vuelve a una persona con el motivo.
                var decision = isGateway ? $"la ruta '{routeLabel}'" : $"'{invocation.Result}'";
                _logger.LogWarning(
                    "El agente {AgentId} no pudo avanzar el paso {StepId}: {Error}",
                    nodeAgent.AiAgentId, step.Id, completed.Error);
                return await ReturnToPersonAsync(
                    step, nodeAgent,
                    $"El agente eligio {decision} pero el flujo no lo acepto: {completed.Error}",
                    cancellationToken);
            }
            // Traspaso por salida (compuerta): si el nodo tiene una nota configurada para la salida elegida, el
            // flujo se la deja a SARA (como mensaje de la conversacion) y marca el caso como cerrado-por-flujo para
            // que SARA no cree duplicados. Best-effort: nunca rompe el paso ya cerrado.
            if (isGateway && routeTargetId is Guid handoffTargetId)
            {
                try { await EmitRouteHandoffAsync(step, context, handoffTargetId, cancellationToken); }
                catch (Exception ex) { _logger.LogWarning(ex, "No se pudo emitir el traspaso por salida a SARA (paso {StepId}).", step.Id); }
            }
            return WorkflowAgentStepOutcome.Completed;
        }

        // Modo Proposes: el paso NO se cierra. Queda vigente, con la propuesta guardada aparte de
        // ApprovalResult/ApprovalComment (que son de quien confirme) para que se puedan comparar.
        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        await AssignToPersonIfUnambiguousAsync(step, cancellationToken);
        var propuesta = isGateway
            ? $"el agente propuso la ruta '{routeLabel}' en la compuerta; falta confirmacion de una persona"
            : $"el agente propuso '{invocation.Result}' para el paso; falta confirmacion de una persona";
        await AddTaskNoteAsync(step, propuesta, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowAgentStepOutcome.Proposed;
    }

    /// <summary>ADR-0091: el agente pidio una llamada para conseguir un dato. Se coloca via Retell (agente de
    /// voz del nodo; objetivo LlenarFormulario; whitelist = el formulario del paso) y el paso queda EN ESPERA
    /// (PendingVoiceCallId). El webhook de Retell, al analizar la llamada, limpiara AgentAttemptedAt para que
    /// el barrido re-corra al agente con el resultado en el contexto. Si no se puede colocar -> vuelve a humano.</summary>
    private async Task<WorkflowAgentStepOutcome> PauseForCallAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, WorkflowAgentContextDto context,
        WorkflowAgentCallRequest callRequest, int? retryMinutes, CancellationToken cancellationToken)
    {
        if (context.Assignment?.VoiceAiAgentId is not Guid voiceAgentId)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent, "El paso no tiene un agente de voz configurado para llamar.", cancellationToken);
        }

        return await PlaceVoiceCallAndPauseAsync(
            step, nodeAgent, context, voiceAgentId, callRequest.Numero, callRequest.Objetivo, retryMinutes,
            $"el agente solicito una llamada para conseguir un dato ({callRequest.Objetivo}); el paso espera el resultado",
            cancellationToken);
    }

    /// <summary>Coloca una llamada de voz (Retell) y deja el paso EN ESPERA de su resultado (PendingVoiceCallId +
    /// AgentAttemptedAt para que el barrido no lo re-tome hasta el webhook). Nucleo compartido entre la pausa pedida
    /// por el agente (<see cref="PauseForCallAsync"/>) y el auto-reintento "sin contacto" de la Ola 3
    /// (<see cref="TryAutoRedialAsync"/>). Incrementa <see cref="WorkflowStepHistory.VoiceCallCount"/> (tope de
    /// <see cref="WorkflowNodeAgent.MaxVoiceCalls"/>). Si no se puede colocar -> vuelve a una persona.</summary>
    private async Task<WorkflowAgentStepOutcome> PlaceVoiceCallAndPauseAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, WorkflowAgentContextDto context,
        Guid voiceAgentId, string toNumber, string? promptExtra, int? retryMinutes, string noteReason,
        CancellationToken cancellationToken)
    {
        var formIds = context.Node.Form is { } f ? new[] { f.DefinitionId } : Array.Empty<Guid>();
        // Ola 1 (ADR-0190): el objetivo es una MARCA que decide el comportamiento del webhook. Nodo CON formulario
        // -> LlenarFormulario (el webhook vuelca los datos capturados al formulario del paso). Nodo de
        // decision/seguimiento SIN formulario -> SeguimientoCierre: el webhook NO vuelca a formulario; la conducta
        // la lleva el prompt del agente de voz (SARA) y el transcript alimenta la RUTA de la decision.
        var objetivo = context.Node.Form is not null
            ? nameof(ContactCallObjetivo.LlenarFormulario)
            : nameof(ContactCallObjetivo.SeguimientoCierre);
        var placed = await _voice.PlaceCallAsync(new Voice.VoicePlaceCallRequest(
            ToNumber: toNumber,
            AiAgentId: voiceAgentId,
            PromptExtra: promptExtra,
            Objetivo: objetivo,
            FormulariosPermitidos: formIds,
            ContactVariables: BuildContactVariables(context),
            // Ola 2 (ADR-0190): linea de voz del nodo. Null = la por defecto del tenant (comportamiento actual).
            RetellVoiceLineId: context.Assignment?.VoiceLineId,
            // Ola 5 (ADR-0190): el agente de una llamada de flujo puede colgar (end_call), cuelga en buzon y tiene
            // topes de silencio/duracion. Solo aplica en modo compuesto (linea sin agent_id fijo de Retell).
            AgentOptions: Voice.RetellAgentOptions.WorkflowCall), cancellationToken);

        if (!placed.Placed || string.IsNullOrWhiteSpace(placed.CallId))
        {
            return await ReturnToPersonAsync(
                step, nodeAgent, $"No se pudo colocar la llamada: {placed.Error}", cancellationToken);
        }

        // PAUSA: el paso sigue vigente y Pending, pero marcado como en espera de esta llamada. AgentAttemptedAt
        // evita que el barrido lo re-tome hasta que el webhook lo reanude (limpia AgentAttemptedAt).
        step.AgentAttemptedAt = _clock.GetUtcNow();
        step.PendingVoiceCallId = placed.CallId;
        step.VoiceCallCount += 1;          // Ola 3: cuenta esta llamada para el tope MaxVoiceCalls
        step.ExecutedByAiAgentId = null;   // todavia no ejecuto: esta esperando el dato
        step.AgentProposalComment = Clip(promptExtra, 2000);
        // Fecha limite (B): si la llamada nunca se resuelve, el reaper cerrara el paso pasada esta hora.
        step.AgentDeadlineAt = _clock.GetUtcNow().AddHours(WaitTimeoutHours);
        // ADR-0121: si el agente se auto-reprogramo, se estampa el reintento (antes del deadline duro).
        step.AgentNextRetryAt = retryMinutes is int rm ? _clock.GetUtcNow().AddMinutes(rm) : null;

        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        await AddTaskNoteAsync(step, noteReason, cancellationToken);
        // Ola 4 (ADR-0190, 4.6b): candado a nivel CONTACTO. Mientras el flujo llama (o reintenta) al cliente, marca
        // la conversacion de WhatsApp del MISMO contacto como "tomada por el flujo" (el candado que SARA ya respeta),
        // para que SARA no le abra un caso nuevo por WhatsApp en paralelo. Se suelta al resolver/fallar el paso.
        await StampContactVoiceHoldAsync(step, toNumber, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "Voz: llamada ({CallId}) colocada en el paso {StepId} (intento {Count}); queda en espera.",
            placed.CallId, step.Id, step.VoiceCallCount);
        await BroadcastRefreshAsync(step, cancellationToken);   // refresca la tarjeta a "en espera" sin reabrir
        return WorkflowAgentStepOutcome.WaitingForCall;
    }

    /// <summary>Ola 3 (ADR-0190): auto-reintento de la llamada tras un "sin contacto", SIN consultar al modelo. Si aun
    /// toca esperar (intervalo no cumplido o fuera de la ventana horaria del tenant), DIFIERE el paso: estampa
    /// <see cref="WorkflowStepHistory.AgentNextRetryAt"/> y el dispatcher lo despertara a esa hora (al re-correr, la
    /// llamada previa sigue sin-contacto y ya tocara, asi que se colocara). Si ya toca y esta dentro de ventana,
    /// coloca de inmediato la siguiente llamada al MISMO numero/objetivo que la anterior. Devuelve null si no puede
    /// auto-reintentar (sin numero previo), para que siga el flujo normal.</summary>
    private async Task<WorkflowAgentStepOutcome?> TryAutoRedialAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, WorkflowAgentContextDto context,
        Guid voiceAgentId, CancellationToken cancellationToken)
    {
        // Datos de la llamada previa (mismo destino): numero y cuando termino, para medir el intervalo.
        var prev = await _db.VoiceCalls.AsNoTracking()
            .Where(c => c.CallId == step.PendingVoiceCallId)
            .Select(c => new { c.ToNumber, c.EndedAt })
            .FirstOrDefaultAsync(cancellationToken);
        if (prev is null || string.IsNullOrWhiteSpace(prev.ToNumber))
        {
            return null;   // sin numero a quien llamar: que el flujo normal resuelva (WhatsApp/OnFailure)
        }

        var now = _clock.GetUtcNow();
        var retryMinutes = nodeAgent.VoiceRetryMinutes is int vm && vm > 0 ? vm : DefaultVoiceRetryMinutes;
        var earliest = (prev.EndedAt ?? now).AddMinutes(retryMinutes);
        if (earliest < now) { earliest = now; }
        // Ventana horaria del tenant (regla 9): si 'earliest' cae fuera de franja, se corre al proximo inicio de ventana.
        var scheduled = await ClampToCallWindowAsync(step.TenantId, earliest, nodeAgent, cancellationToken);

        if (scheduled > now)
        {
            // Aun no toca (intervalo pendiente o fuera de ventana): se DIFIERE. El dispatcher limpia AgentNextRetryAt +
            // AgentAttemptedAt cuando llegue la hora; al re-correr, 'scheduled' ya sera <= now y se colocara la llamada.
            step.AgentAttemptedAt = now;                               // reclamado: el barrido normal no lo re-toma
            step.AgentNextRetryAt = scheduled;                         // el dispatcher lo despierta aqui
            step.AgentDeadlineAt = scheduled.AddHours(WaitTimeoutHours); // no dejar que el reaper mate un reintento programado
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Voz: sin contacto en el paso {StepId}; reintento {Next} de {Max} diferido a {At:o}.",
                step.Id, step.VoiceCallCount + 1, nodeAgent.MaxVoiceCalls, scheduled);
            await BroadcastRefreshAsync(step, cancellationToken);
            return WorkflowAgentStepOutcome.WaitingForCall;
        }

        // Ya toca y dentro de ventana: se coloca la siguiente llamada (mismo numero/objetivo), sin LLM.
        step.AgentNextRetryAt = null;
        return await PlaceVoiceCallAndPauseAsync(
            step, nodeAgent, context, voiceAgentId, prev.ToNumber, step.AgentProposalComment, retryMinutes: null,
            $"sin contacto en la llamada anterior; el flujo reintenta la llamada automaticamente (intento {step.VoiceCallCount + 1} de {nodeAgent.MaxVoiceCalls})",
            cancellationToken);
    }

    /// <summary>Ola 3 (ADR-0190): si el nodo configura una ventana horaria de llamadas (CallWindowStartHour/EndHour, en
    /// la zona del TENANT), devuelve el primer instante >= <paramref name="candidateUtc"/> que cae DENTRO de la franja;
    /// si ya esta dentro (o no hay ventana), devuelve el mismo instante. End es EXCLUSIVO (18 = hasta las 17:59).</summary>
    private async Task<DateTimeOffset> ClampToCallWindowAsync(
        Guid tenantId, DateTimeOffset candidateUtc, WorkflowNodeAgent nodeAgent, CancellationToken cancellationToken)
    {
        if (nodeAgent.CallWindowStartHour is null && nodeAgent.CallWindowEndHour is null)
        {
            return candidateUtc;   // sin ventana: a la hora que sea
        }
        var start = Math.Clamp(nodeAgent.CallWindowStartHour ?? 0, 0, 23);
        var end = Math.Clamp(nodeAgent.CallWindowEndHour ?? 24, 1, 24);
        if (end <= start) { return candidateUtc; }   // ventana invalida: no restringe

        var tzId = await _db.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId).Select(t => t.TimeZoneId)
            .FirstOrDefaultAsync(cancellationToken);
        var tz = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        var local = TimeZoneInfo.ConvertTime(candidateUtc, tz).DateTime;

        DateTime targetLocal;
        if (local.Hour < start)
        {
            targetLocal = local.Date.AddHours(start);              // antes de abrir: hoy a la hora de inicio
        }
        else if (local.Hour >= end)
        {
            targetLocal = local.Date.AddDays(1).AddHours(start);   // ya cerro: manana a la hora de inicio
        }
        else
        {
            return candidateUtc;                                    // dentro de ventana
        }
        return ToTenantUtc(targetLocal, tz);
    }

    /// <summary>Convierte una hora LOCAL del tenant a un DateTimeOffset UTC (regla 9 del repo; espejo del de WorkflowEngine).</summary>
    private static DateTimeOffset ToTenantUtc(DateTime local, TimeZoneInfo tz)
        => new(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), tz), TimeSpan.Zero);

    /// <summary>Estados TERMINALES de una VoiceCall (ya no suena): solo entonces tiene sentido evaluar "sin contacto"
    /// para el auto-reintento. Ongoing/Registered => la llamada sigue viva, no se reintenta todavia.</summary>
    private static bool IsTerminalCallStatus(string? status)
        => status is not null && status is
            nameof(VoiceCallStatus.Ended) or nameof(VoiceCallStatus.Analyzed)
            or nameof(VoiceCallStatus.Failed) or nameof(VoiceCallStatus.Error);

    /// <summary>Ola 0 (voz en seguimiento, ADR-0190): arma las variables dinamicas del contacto desde la
    /// tarea/tercero para que la llamada NO vaya "a ciegas" (hoy iba con el diccionario vacio). Solo pone lo que
    /// hay; las vacias se omiten aguas abajo (BuildDynamicVariables). El telefono no va aqui (es el ToNumber);
    /// producto/cotizacion vendran de datos previos en una ola posterior.</summary>
    private static Dictionary<string, string?> BuildContactVariables(WorkflowAgentContextDto context)
    {
        var vars = new Dictionary<string, string?>();
        var task = context.Task;
        if (task is null) { return vars; }
        var tercero = task.Tercero;
        vars["nombre"] = tercero?.Nombre ?? task.RequesterName;
        if (tercero is { Tipo: TerceroTipo.Empresa } && !string.IsNullOrWhiteSpace(tercero.Nombre))
        {
            vars["empresa"] = tercero.Nombre;
        }
        vars["ciudad"] = tercero?.Ciudad;
        vars["numero_caso"] = task.Number;
        return vars;
    }

    /// <summary>ADR-0092: el agente pidio preguntar por WhatsApp. Se envia el mensaje (plantilla si es contacto
    /// en frio, texto libre si la ventana de 24h esta abierta) por la linea del nodo y el paso queda EN ESPERA
    /// (PendingWhatsAppConversationId). Al entrar la respuesta, ChatIngestService limpia AgentAttemptedAt para
    /// que el barrido re-corra al agente con la respuesta en el contexto. Con tope de preguntas por conversacion
    /// para acotar el costo; si no se puede enviar o se supera el tope -> vuelve a una persona.</summary>
    private async Task<WorkflowAgentStepOutcome> PauseForWhatsAppAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, WorkflowAgentContextDto context,
        WorkflowAgentWhatsAppRequest request, int? retryMinutes, CancellationToken cancellationToken)
    {
        if (context.Assignment?.WhatsAppLineId is not Guid lineId)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent, "El paso no tiene una linea de WhatsApp configurada para preguntar.", cancellationToken);
        }

        // Tope de preguntas POR ACTIVIDAD: se cuentan solo los salientes de ESTE paso (posteriores a su inicio,
        // step.CreatedAt), no los de toda la conversacion compartida (linea+telefono) -que acumula preguntas de
        // actividades anteriores al reusar un numero-. Asi el contador arranca en cero por cada actividad nueva.
        if (step.PendingWhatsAppConversationId is Guid ongoing)
        {
            // Tope CONFIGURABLE por nodo (AgentMaxAsks); null/<=0 = el valor por defecto del codigo.
            var maxAsks = (await _db.WorkflowNodes.AsNoTracking()
                .Where(n => n.Id == step.NodeId).Select(n => n.AgentMaxAsks)
                .FirstOrDefaultAsync(cancellationToken)) is int cfg && cfg > 0 ? cfg : MaxWhatsAppAsks;
            var asked = await _db.Messages.AsNoTracking()
                .CountAsync(m => m.ConversationId == ongoing && m.Direction == Domain.Enums.MessageDirection.Outbound
                    && m.SentAt >= step.CreatedAt, cancellationToken);
            if (asked >= maxAsks)
            {
                return await ReturnToPersonAsync(
                    step, nodeAgent,
                    $"El agente pregunto por WhatsApp {asked} veces sin conseguir el dato; el paso queda para atencion humana.",
                    cancellationToken);
            }
        }

        // ADR-0122 (RETOMA): un solo dueno de la linea, pero gana la tarea MAS RECIENTE. Si la conversacion con
        // este contacto por esta linea ya la tiene OTRO paso vigente, se compara por fecha de creacion de la tarea:
        //  - este paso es de un caso MAS NUEVO (o igual) -> TOMA EL CONTROL (el hold se transfiere abajo al enviar)
        //    y el caso VIEJO se devuelve a una persona (se libera tras un envio OK, no antes);
        //  - este paso es de un caso MAS VIEJO -> se hace a un lado (no le quita la linea al caso mas reciente).
        var digits = new string(request.Numero.Where(char.IsDigit).ToArray());
        var existingHolder = await _db.Conversations.AsNoTracking()
            .Where(c => c.WhatsAppLineId == lineId && c.ContactPhone == digits && c.FlowHoldStepId != null)
            .Select(c => c.FlowHoldStepId)
            .FirstOrDefaultAsync(cancellationToken);
        WorkflowStepHistory? takeoverHolder = null;
        string? actingTaskNumber = null;
        if (existingHolder is Guid holderId && holderId != step.Id)
        {
            var holder = await _db.WorkflowStepHistories
                .FirstOrDefaultAsync(s => s.Id == holderId, cancellationToken);
            if (holder is not null && holder.IsCurrent && holder.Status == WorkflowStepStatus.Pending)
            {
                var acting = await TaskMetaAsync(step.InstanceId, cancellationToken);
                var held = await TaskMetaAsync(holder.InstanceId, cancellationToken);
                if (acting.CreatedAt >= held.CreatedAt)
                {
                    takeoverHolder = holder;        // se libera DESPUES de enviar (si el envio falla, no se toca)
                    actingTaskNumber = acting.Number;
                }
                else
                {
                    return await ReturnToPersonAsync(
                        step, nodeAgent,
                        $"La linea de este contacto la esta atendiendo un caso mas reciente ({held.Number}); este paso queda para una persona.",
                        cancellationToken);
                }
            }
        }

        // Plantilla de frio: resuelve los parametros del cuerpo (bindings de variables -> tokens) y el archivo del
        // header configurado por nodo. Null = compat (la pregunta del agente va a la 1a variable, sin header override).
        var cold = await ResolveColdTemplateAsync(step, context, request, cancellationToken);
        var sent = await _whatsApp.AskAsync(new WhatsAppAskCommand(
            step.TenantId, lineId, request.Numero, request.Pregunta,
            context.Assignment.WhatsAppTemplateName, context.Assignment.WhatsAppTemplateLang,
            context.Assignment.ColdWindowMinutes,
            cold.BodyParams, cold.HeaderType, cold.HeaderUrl), cancellationToken);

        if (!sent.Sent || sent.ConversationId is not Guid conversationId)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent, $"No se pudo enviar el WhatsApp: {sent.Error}", cancellationToken);
        }

        // RETOMA: el envio salio -> se devuelve a una persona el caso VIEJO que tenia la linea, y se le limpia la
        // espera de WhatsApp para que la respuesta del cliente reanude SOLO este caso (el mas reciente).
        if (takeoverHolder is not null)
        {
            takeoverHolder.AgentAttemptedAt ??= _clock.GetUtcNow();   // ya no lo re-barre el gestor de plazos
            takeoverHolder.PendingWhatsAppConversationId = null;      // suelta la conversacion (la toma este paso)
            takeoverHolder.AgentNextRetryAt = null;
            takeoverHolder.AgentDeadlineAt = null;
            takeoverHolder.ExecutedByAiAgentId = null;
            takeoverHolder.AgentFailureReason = Clip(
                $"La linea de WhatsApp la tomo un caso mas reciente ({actingTaskNumber}); este caso queda para atencion humana.", 500);
            await AddTaskNoteAsync(takeoverHolder,
                $"la linea de WhatsApp de este contacto la tomo un caso mas reciente ({actingTaskNumber}); el paso queda para una persona",
                cancellationToken);
        }

        // PAUSA: el paso sigue vigente y Pending, marcado como en espera de esta conversacion. AgentAttemptedAt
        // evita que el barrido lo re-tome hasta que la ingesta de chat lo reanude (limpia AgentAttemptedAt).
        step.AgentAttemptedAt = _clock.GetUtcNow();
        step.PendingWhatsAppConversationId = conversationId;
        step.ExecutedByAiAgentId = null;   // todavia no ejecuto: esta esperando el dato
        step.AgentProposalComment = Clip(request.Pregunta, 2000);
        // ADR-0122: anota en la CONVERSACION el paso y el NODO que la tomaron ("el id del nodo que lo hizo"),
        // para enrutar la respuesta exactamente a este paso/nodo y para el guard de un solo dueno.
        var heldConv = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == conversationId, cancellationToken);
        if (heldConv is not null)
        {
            heldConv.FlowHoldStepId = step.Id;
            heldConv.FlowHoldNodeId = step.NodeId;
            // Un flujo que TOMA la linea es el que atiende: limpia cualquier marca de cierre-por-flujo anterior,
            // para que el candado de SARA no quede pegado de un caso ya cerrado cuando empieza este nuevo episodio.
            heldConv.FlowHandledCloseAt = null;
            heldConv.FlowHandledTaskId = null;
            // ADR-0125 v2: este paso acaba de ENGANCHAR al cliente por este hilo -> la tarea de ESTE caso pasa a ser
            // la DUEÑA ACTUAL del hilo. Asi un soporte de pago que el cliente mande DESPUES (fuera del hold) cae en
            // esta tarea y no en un negocio viejo. Al abrir un caso mas nuevo que vuelva a enganchar, lo sobreescribe.
            var ownerTaskId = await _db.WorkflowInstances.AsNoTracking()
                .Where(i => i.Id == step.InstanceId).Select(i => i.TaskItemId).FirstOrDefaultAsync(cancellationToken);
            if (ownerTaskId is Guid otid) { heldConv.CurrentTaskItemId = otid; }
        }
        // CADENCIA POR CONFIG (gestor de plazos): si el NODO tiene una lista de plazos de seguimiento, el "cuando"
        // del proximo relanzamiento lo manda esa lista (no el modelo). AgentFollowUpIndex cuenta los recordatorios
        // ya enviados y sobrevive a los relanzamientos. Tras agotarse la lista, el agente DEJA de insistir (no se
        // cierra: el paso queda vigente esperando respuesta o a una persona) -> sin fecha limite dura.
        var now = _clock.GetUtcNow();
        var followUpJson = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.Id == step.NodeId).Select(n => n.AgentFollowUpJson)
            .FirstOrDefaultAsync(cancellationToken);
        var schedule = StepSlaList.ReadMinutes(followUpJson);
        int sentSoFar = 0;
        if (schedule.Count > 0)
        {
            sentSoFar = step.AgentFollowUpIndex + 1;         // contando el recordatorio recien enviado
            step.AgentFollowUpIndex = sentSoFar;
            // El PRIMER contacto es inmediato (al llegar el paso); cada elemento de la lista es la espera ANTES del
            // SIGUIENTE recordatorio. Asi [10,20] = recordar a los 10 min, luego a los 20, y luego dejar de insistir.
            // Tras el recordatorio N-esimo el proximo plazo es schedule[N-1]; si no hay mas (o es 0), fin de la
            // cadencia (no re-dispara en bucle).
            var nextMin = (sentSoFar - 1) < schedule.Count ? schedule[sentSoFar - 1] : 0;
            step.AgentNextRetryAt = nextMin > 0
                ? await ClampPulseUtcAsync(now.AddMinutes(nextMin), followUpJson, cancellationToken)
                : null;
            step.AgentDeadlineAt = null;                      // sin agotar (lo pidio el usuario): no se cierra por tiempo
        }
        else
        {
            // Sin cadencia configurada: comportamiento previo. Fecha limite dura (B) + reintento que el propio
            // agente se auto-programo (ADR-0121, herramienta 'programar_reintento').
            step.AgentDeadlineAt = now.AddHours(WaitTimeoutHours);
            step.AgentNextRetryAt = retryMinutes is int rm ? now.AddMinutes(rm) : null;
        }

        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        var nota = schedule.Count > 0
            ? (step.AgentNextRetryAt is not null
                ? $"gestor de plazos: recordatorio {sentSoFar} enviado al cliente por WhatsApp ('{Clip(request.Pregunta, 160)}'); proximo intento programado si no responde"
                : $"gestor de plazos: recordatorio {sentSoFar} enviado al cliente por WhatsApp ('{Clip(request.Pregunta, 160)}'); fin de la cadencia, el paso queda esperando respuesta")
            : $"el agente pregunto por WhatsApp para conseguir un dato ('{Clip(request.Pregunta, 200)}'); el paso espera la respuesta";
        await AddTaskNoteAsync(step, nota, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "El agente {AgentId} pregunto por WhatsApp (conv {ConversationId}) en el paso {StepId}; queda en espera.",
            nodeAgent.AiAgentId, conversationId, step.Id);
        await BroadcastRefreshAsync(step, cancellationToken);   // refresca la tarjeta a "en espera" sin reabrir
        return WorkflowAgentStepOutcome.WaitingForReply;
    }

    /// <summary>Mapea la 'ruta' que devolvio el agente (clave = BpmnElementId del destino, o su nombre) a un
    /// nodo destino que sea salida DIRECTA de la compuerta. Match unico por clave y, si no, por nombre
    /// (case-insensitive). (null, null) si no hay una unica coincidencia: el runner lo trata como "no pudo".</summary>
    private async Task<(Guid? TargetId, string? TargetName)> ResolveRouteTargetAsync(
        Guid gatewayNodeId, string route, CancellationToken cancellationToken)
    {
        var candidates = await (
            from e in _db.WorkflowEdges.AsNoTracking()
            join t in _db.WorkflowNodes.AsNoTracking() on e.TargetNodeId equals t.Id
            where e.SourceNodeId == gatewayNodeId
            select new { t.Id, t.BpmnElementId, t.Name }).ToListAsync(cancellationToken);

        var key = route.Trim();
        var byKey = candidates.Where(c => string.Equals(c.BpmnElementId, key, StringComparison.OrdinalIgnoreCase)).ToList();
        if (byKey.Count == 1) { return (byKey[0].Id, byKey[0].Name); }
        var byName = candidates
            .Where(c => !string.IsNullOrWhiteSpace(c.Name) && string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (byName.Count == 1) { return (byName[0].Id, byName[0].Name); }
        return (null, null);
    }

    /// <summary>Diligencia (y, en modo Autonomo, ENVIA) el formulario del paso con los valores que fijo el
    /// agente (ADR-0090 ola C). Reutiliza el MISMO camino de una persona: GetTaskStepFormsAsync materializa el
    /// draft + FormFlowLink del paso, y SaveAsync valida por tipo, corre las reglas on-submit y, al enviar,
    /// completa el paso via el motor. Si no valida, el paso vuelve a una persona con el error (nunca se fuerza).</summary>
    private async Task<WorkflowAgentStepOutcome> SubmitAgentFormAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, WorkflowAgentInvocationResult invocation,
        CancellationToken cancellationToken)
    {
        var autonomous = nodeAgent.Autonomy == WorkflowAgentAutonomy.Autonomous;
        // Si veniamos de una llamada o un WhatsApp (reanudacion), ya se uso su resultado: el paso deja de esperarlos.
        await ReleaseConversationHoldAsync(step, cancellationToken);   // ADR-0122
        step.PendingVoiceCallId = null;
        step.PendingWhatsAppConversationId = null;
        step.AgentNextRetryAt = null;   // ADR-0121

        var taskId = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == step.InstanceId).Select(i => i.TaskItemId).FirstOrDefaultAsync(cancellationToken);
        if (taskId is not Guid tid)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent,
                "El paso no esta asociado a una tarea: el agente no puede diligenciar su formulario.", cancellationToken);
        }

        // Materializa (idempotente) el draft + link Pending del paso y toma el del nodo actual.
        var stepForms = await _forms.GetTaskStepFormsAsync(tid, cancellationToken);
        var target = stepForms.FirstOrDefault(f => f.WorkflowNodeId == step.NodeId);
        if (target is null)
        {
            return await ReturnToPersonAsync(
                step, nodeAgent, "No se encontro el formulario del paso para diligenciar.", cancellationToken);
        }

        // El Type del FormFieldValue lo re-deriva SaveAsync de la definicion del campo; aqui solo viaja el valor.
        var data = invocation.Fields!.ToDictionary(
            kv => kv.Key, kv => new FormFieldValue(kv.Value, "text"), StringComparer.Ordinal);

        var saved = await _forms.SaveAsync(
            target.ResponseId, data, submit: autonomous, submittedByTenantUserId: null,
            approvalResult: null, hiddenFieldCodes: null, executedByAiAgentId: nodeAgent.AiAgentId,
            cancellationToken: cancellationToken);

        if (!saved.IsOk)
        {
            var detail = saved.FieldErrors is { Count: > 0 }
                ? string.Join("; ", saved.FieldErrors.Select(e => $"{e.Key}: {e.Value}"))
                : saved.Error;
            _logger.LogInformation(
                "El agente {AgentId} lleno el formulario del paso {StepId} pero no valido: {Detail}",
                nodeAgent.AiAgentId, step.Id, detail);
            return await ReturnToPersonAsync(
                step, nodeAgent,
                $"El formulario que lleno el agente no paso la validacion: {detail}", cancellationToken);
        }

        if (autonomous)
        {
            // SaveAsync(submit) ya guardo el draft, corrio las reglas y cerro el paso via el FormFlowLink
            // (y persistio AgentAttemptedAt/AgentProposalResult del 'step' rastreado, en su transaccion).
            return WorkflowAgentStepOutcome.Completed;
        }

        // Propone: el draft quedo lleno (SaveAsync submit=false); el paso sigue vigente para que una persona
        // lo revise y lo envie. Se anota y se asigna si es inequivoco (igual que una propuesta de decision).
        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        await AssignToPersonIfUnambiguousAsync(step, cancellationToken);
        await AddTaskNoteAsync(step,
            "el agente diligencio el formulario del paso; falta que una persona lo revise y lo envie", cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return WorkflowAgentStepOutcome.Proposed;
    }

    /// <summary>
    /// El agente no pudo: el paso SIGUE vigente y Pending (el flujo no avanza), se anota el motivo
    /// legible y se deja en manos de quien lo habria atendido si el nodo no tuviera agente.
    /// Tambien marca AgentAttemptedAt, para no reintentar en bucle contra un proveedor caido.
    /// </summary>
    private async Task<WorkflowAgentStepOutcome> ReturnToPersonAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, string reason, CancellationToken cancellationToken)
    {
        // POLITICA DE FALLO (configurable por nodo). 1) REINTENTAR: si quedan reintentos, NO se marca
        // AgentAttemptedAt -> el worker retoma el paso en el proximo ciclo. Solo se cuenta el intento;
        // el nodo sigue viendose "trabajando" (no se fija motivo de fallo hasta rendirse).
        if (nodeAgent.OnFailure == WorkflowAgentFailureAction.Retry
            && step.AgentAttemptCount < nodeAgent.FailureRetries)
        {
            step.AgentAttemptCount += 1;
            step.ExecutedByAiAgentId = null;
            await ReleaseConversationHoldAsync(step, cancellationToken);   // ADR-0122
            step.PendingWhatsAppConversationId = null;
            step.AgentNextRetryAt = null;   // ADR-0121
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation(
                "Agente {AgentId}: paso {StepId} no resuelto; reintento {N}/{Max}.",
                nodeAgent.AiAgentId, step.Id, step.AgentAttemptCount, nodeAgent.FailureRetries);
            return WorkflowAgentStepOutcome.ReturnedToPerson;
        }

        return await FinalizeAsFailureAsync(step, nodeAgent, reason, allowRoute: true, cancellationToken);
    }

    /// <summary>
    /// Cierra el intento del agente como FALLIDO (sin reintentar): si <paramref name="allowRoute"/> y el nodo
    /// tiene ruta de contingencia, enruta por ella; si no, devuelve el paso a una persona con el motivo. La
    /// usan tanto la ruta normal de "no pudo" como el corte manual y el timeout (que ya no deben reintentar).
    /// </summary>
    private async Task<WorkflowAgentStepOutcome> FinalizeAsFailureAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, string reason, bool allowRoute, CancellationToken cancellationToken)
    {
        var agentId = nodeAgent.AiAgentId;

        // 2) TOMAR RUTA de contingencia: cerrar el paso con esa ruta para que el motor enrute por la rama
        // de respaldo. Si el motor no la acepta, cae a "devolver a persona" mas abajo.
        if (allowRoute
            && nodeAgent.OnFailure == WorkflowAgentFailureAction.TakeRoute
            && !string.IsNullOrWhiteSpace(nodeAgent.FailureRoute))
        {
            step.AgentAttemptedAt = _clock.GetUtcNow();
            step.AgentAttemptCount += 1;
            step.AgentFailureReason = Clip(reason, 500);
            step.AgentDeadlineAt = null;
            step.AgentNextRetryAt = null;   // ADR-0121
            await ReleaseConversationHoldAsync(step, cancellationToken);   // ADR-0122
            await _db.SaveChangesAsync(cancellationToken);
            var routed = await _engine.CompleteStepAsync(
                step.InstanceId, step.Id, executedByTenantUserId: null,
                approvalResult: nodeAgent.FailureRoute!.Trim(),
                approvalComment: $"El agente no pudo resolver; ruta de contingencia. {reason}",
                executedByAiAgentId: agentId, cancellationToken: cancellationToken);
            if (routed.IsOk)
            {
                _logger.LogInformation(
                    "Agente {AgentId}: paso {StepId} enrutado por contingencia '{Route}'.",
                    agentId, step.Id, nodeAgent.FailureRoute);
                return WorkflowAgentStepOutcome.Completed;
            }
            _logger.LogWarning(
                "Agente {AgentId}: no se pudo enrutar por contingencia '{Route}' ({Err}); vuelve a persona.",
                agentId, nodeAgent.FailureRoute, routed.Error);
        }

        // 3) DEVOLVER A PERSONA (default) y, si la politica es Notify, avisar al encargado. El paso sigue
        // Pending y vigente: nunca se pierde ni se cierra en falso. Se corta cualquier espera pendiente.
        step.AgentAttemptedAt = _clock.GetUtcNow();
        step.AgentAttemptCount += 1;
        step.ExecutedByAiAgentId = null;
        step.AgentFailureReason = Clip(reason, 500);
        await ReleaseConversationHoldAsync(step, cancellationToken);   // ADR-0122
        step.PendingVoiceCallId = null;
        step.PendingWhatsAppConversationId = null;
        step.AgentDeadlineAt = null;
        step.AgentNextRetryAt = null;   // ADR-0121

        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        await AssignToPersonIfUnambiguousAsync(step, cancellationToken);
        await AddTaskNoteAsync(step, $"el agente de IA no pudo atender el paso: {reason}", cancellationToken);
        if (nodeAgent.OnFailure == WorkflowAgentFailureAction.Notify
            && step.AssignedToTenantUserId is Guid notifyUser)
        {
            _db.Notifications.Add(new Notification
            {
                TenantId = step.TenantId,
                RecipientTenantUserId = notifyUser,
                Kind = NotificationKind.General,
                Title = "Un paso necesita tu atencion",
                Body = Clip($"El agente de IA no pudo completar un paso y lo dejo para ti: {reason}", 500),
            });
        }
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        _logger.LogInformation(
            "El agente {AgentId} devolvio el paso {StepId} a atencion humana: {Reason}", agentId, step.Id, reason);
        return WorkflowAgentStepOutcome.ReturnedToPerson;
    }

    /// <inheritdoc />
    public async Task<bool> CancelAsync(Guid stepId, Guid actorTenantUserId, CancellationToken cancellationToken = default)
    {
        var step = await _db.WorkflowStepHistories.FirstOrDefaultAsync(s => s.Id == stepId, cancellationToken);
        if (step is null || !step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return false;
        }
        var nodeAgent = await _db.WorkflowNodeAgents.AsNoTracking()
            .FirstOrDefaultAsync(a => a.NodeId == step.NodeId, cancellationToken);
        if (nodeAgent is null)
        {
            return false;
        }
        var who = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.Id == actorTenantUserId).Select(u => u.Email).FirstOrDefaultAsync(cancellationToken);
        var reason = string.IsNullOrWhiteSpace(who)
            ? "Terminado manualmente; el paso vuelve a atencion humana."
            : $"Terminado manualmente por {who}; el paso vuelve a atencion humana.";
        // Corte manual: NO sigue la ruta de contingencia (la persona esta retomando el control).
        AppendRun(step, step.AgentAttemptCount + 1, 0, Array.Empty<string>(), "cancelado por una persona");
        await FinalizeAsFailureAsync(step, nodeAgent, reason, allowRoute: false, cancellationToken);
        _logger.LogInformation("Paso {StepId} de agente terminado manualmente por {User}.", step.Id, actorTenantUserId);
        return true;
    }

    /// <inheritdoc />
    public async Task<bool> TimeoutAsync(Guid stepId, CancellationToken cancellationToken = default)
    {
        var step = await _db.WorkflowStepHistories.FirstOrDefaultAsync(s => s.Id == stepId, cancellationToken);
        if (step is null || !step.IsCurrent || step.Status != WorkflowStepStatus.Pending)
        {
            return false;
        }
        if (!string.IsNullOrWhiteSpace(step.AgentFailureReason))
        {
            return false;   // ya estaba marcado como fallido
        }
        var nodeAgent = await _db.WorkflowNodeAgents.AsNoTracking()
            .FirstOrDefaultAsync(a => a.NodeId == step.NodeId, cancellationToken);
        if (nodeAgent is null)
        {
            return false;
        }
        var reason = $"Tiempo de espera agotado ({WaitTimeoutHours}h) sin resolver; el paso se cierra automaticamente.";
        AppendRun(step, step.AgentAttemptCount + 1, 0, Array.Empty<string>(), "tiempo de espera agotado");
        await FinalizeAsFailureAsync(step, nodeAgent, reason, allowRoute: true, cancellationToken);
        _logger.LogInformation("Paso {StepId} de agente cerrado por timeout ({Hours}h).", step.Id, WaitTimeoutHours);
        return true;
    }

    /// <summary>Anexa una entrada al log legible del agente en el paso RASTREADO (se persiste con el SaveChanges
    /// del camino que sigue). No abre transaccion ni guarda por si mismo.</summary>
    private void AppendRun(WorkflowStepHistory step, int attempt, long tokens, IReadOnlyList<string> rounds, string outcome)
        => step.AgentRunLog = WorkflowAgentRunLog.Append(step.AgentRunLog,
            new WorkflowAgentRunLogEntry(_clock.GetUtcNow(), attempt, tokens, outcome, rounds.ToArray()));

    /// <summary>Tope del texto del contexto que se guarda en la bitacora del agente (evita filas gigantes).</summary>
    private const int MaxBitacoraContentChars = 20000;

    /// <summary>
    /// Deja en /bitacora-agente el razonamiento del agente del NODO cuando atiende a un cliente por WhatsApp:
    /// (1) el CONTEXTO que recibio (serializado, con el mapa del flujo, la bitacora y la respuesta del cliente)
    /// y (2) su DECISION (ruta de la compuerta / resultado del paso / campos). Se ata a la conversacion del
    /// contacto (misma clave linea+telefono que usa la ingesta) y al agente de la linea, para que aparezca en
    /// la misma atencion que SARA. Best-effort: solo corre si hay linea + telefono + conversacion; nunca lanza.
    /// </summary>
    private async Task LogAgentDecisionToBitacoraAsync(
        WorkflowStepHistory step, WorkflowAgentContextDto context, WorkflowAgentInvocationResult invocation, CancellationToken ct)
    {
        if (context.Assignment?.WhatsAppLineId is not Guid lineId) { return; }
        var phone = context.Task?.RequesterPhone;
        if (string.IsNullOrWhiteSpace(phone)) { return; }

        // Conversacion del contacto (tolera el prefijo de pais: casa por los ultimos 10 digitos).
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 0) { return; }
        var tail = digits.Length >= 10 ? digits[^10..] : digits;
        var conversationId = await _db.Conversations.AsNoTracking()
            .Where(c => c.WhatsAppLineId == lineId && (c.ContactPhone == digits || c.ContactPhone.EndsWith(tail)))
            .OrderByDescending(c => c.LastMessageAt)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(ct);
        if (conversationId is not Guid convId) { return; }

        // Agente de la linea (misma atribucion que WorkflowAgentWhatsApp); si no hay, el agente del nodo.
        var agentId = await _db.AiAgentLineBindings.AsNoTracking()
            .Where(b => b.WhatsAppLineId == lineId)
            .Select(b => (Guid?)b.AgentId)
            .FirstOrDefaultAsync(ct) ?? context.Assignment.AiAgentId;

        var now = _clock.GetUtcNow();
        var nodeName = context.Node.Name ?? context.Node.BpmnElementId;

        // (1) Contexto que recibio el agente (incluye el mapa del flujo con el estado de cada nodo).
        var contextText = WorkflowAgentContextSerializer.ToText(context);
        if (contextText.Length > MaxBitacoraContentChars) { contextText = contextText[..MaxBitacoraContentChars] + "\n[...contexto recortado...]"; }
        _db.AiAgentRunLogs.Add(new AiAgentRunLog
        {
            TenantId = step.TenantId,
            ConversationId = convId,
            AgentId = agentId,
            OccurredAt = now,
            Kind = AiAgentRunLogKind.Prompt,
            Title = $"Contexto del agente del flujo (paso: {nodeName})",
            Content = contextText
        });

        // (2) Decision que tomo el agente.
        var sb = new System.Text.StringBuilder();
        if (!string.IsNullOrWhiteSpace(invocation.Route))
        {
            var routeName = context.Node.Routes?.FirstOrDefault(r => r.Key == invocation.Route)?.TargetName;
            sb.Append("Ruta elegida (compuerta): ").Append(string.IsNullOrWhiteSpace(routeName) ? invocation.Route : $"{routeName} ({invocation.Route})");
        }
        else if (!string.IsNullOrWhiteSpace(invocation.Result))
        {
            sb.Append("Resultado del paso: ").Append(invocation.Result);
        }
        else if (invocation.WhatsAppRequest is not null)
        {
            sb.Append("Pidio preguntar por WhatsApp: ").Append(invocation.WhatsAppRequest.Pregunta);
        }
        else if (invocation.CallRequest is not null)
        {
            sb.Append("Pidio una llamada: ").Append(invocation.CallRequest.Objetivo ?? "(sin objetivo)");
        }
        else
        {
            sb.Append("Sin ruta ni resultado explicito.");
        }
        if (!string.IsNullOrWhiteSpace(invocation.Comment)) { sb.Append("\nComentario del agente: ").Append(invocation.Comment!.Trim()); }
        if (!invocation.Ok && !string.IsNullOrWhiteSpace(invocation.Error)) { sb.Append("\nNO PUDO RESOLVER: ").Append(invocation.Error!.Trim()); }
        // Respuesta FRESCA del cliente que el agente recibio en esta corrida (o su ausencia): clave para depurar
        // por que decidio como decidio (silencio -> debe esperar; respuesta real -> enruta).
        sb.Append("\nRespuesta fresca del cliente en el contexto: ")
          .Append(context.WhatsAppReplyResult is { } wr && !string.IsNullOrWhiteSpace(wr.ReplyText) ? $"\"{wr.ReplyText!.Trim()}\"" : "(ninguna; el cliente no ha respondido)");
        if (invocation.Fields is { Count: > 0 })
        {
            sb.Append("\nCampos del formulario: ")
              .Append(string.Join(", ", invocation.Fields.Where(kv => !string.IsNullOrWhiteSpace(kv.Value)).Select(kv => $"{kv.Key}={kv.Value}")));
        }
        _db.AiAgentRunLogs.Add(new AiAgentRunLog
        {
            TenantId = step.TenantId,
            ConversationId = convId,
            AgentId = agentId,
            OccurredAt = now,
            Kind = AiAgentRunLogKind.Tool,
            Title = $"Decision del agente del flujo (paso: {nodeName})",
            Content = sb.ToString()
        });

        await _db.SaveChangesAsync(ct);
    }

    /// <summary>ADR-0124: aplica a la tarea las etiquetas (por NOMBRE) que el agente pidio via 'etiquetar_tarea'
    /// (el motivo con matiz). Resuelve por nombre en el catalogo del tenant (case-insensitive); si no existe, la
    /// CREA (para permitir motivos nuevos); luego la asigna a la tarea si aun no la tiene. Idempotente.</summary>
    private async Task ApplyRequestedTagsAsync(Guid tenantId, Guid taskId, IReadOnlyList<string> tagNames, CancellationToken ct)
    {
        var names = tagNames.Select(n => (n ?? string.Empty).Trim())
            .Where(n => n.Length > 0)
            .Select(n => n.Length > 60 ? n[..60] : n)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (names.Count == 0) { return; }

        // Catalogo del tenant (nombre -> id). TaskItemTag tiene nombre unico por tenant.
        var catalog = await _db.TaskItemTags.AsNoTracking()
            .Select(t => new { t.Id, t.Name }).ToListAsync(ct);
        var byName = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var t in catalog) { byName[t.Name] = t.Id; }

        // Etiquetas que la tarea ya tiene (no duplicar).
        var already = (await _db.TaskItemTagAssignments.AsNoTracking()
            .Where(a => a.TaskItemId == taskId).Select(a => a.TagId).ToListAsync(ct)).ToHashSet();

        var changed = false;
        foreach (var name in names)
        {
            Guid tagId;
            if (byName.TryGetValue(name, out var existing)) { tagId = existing; }
            else
            {
                var tag = new TaskItemTag { TenantId = tenantId, Name = name };
                _db.TaskItemTags.Add(tag);
                tagId = tag.Id; // Guid v7 generado en el ctor
                byName[name] = tagId;
                changed = true;
            }
            if (!already.Contains(tagId))
            {
                _db.TaskItemTagAssignments.Add(new TaskItemTagAssignment { TenantId = tenantId, TaskItemId = taskId, TagId = tagId });
                already.Add(tagId);
                changed = true;
            }
        }
        if (changed) { await _db.SaveChangesAsync(ct); }
    }

    /// <summary>
    /// Destinatario humano del paso, con el MISMO resolutor por nodo que usa la bandeja
    /// (INodeAssigneeResolver sobre las WorkflowNodePolicy del nodo).
    ///
    /// Solo se asigna cuando hay UN candidato: con varios se deja sin asignar a proposito, porque
    /// asi es exactamente como se comporta un paso sin agente -la bandeja lo muestra a todo el
    /// grupo y lo toma quien pueda- y elegir a uno al azar seria peor que no elegir. Si el paso ya
    /// tenia dueno, no se toca.
    /// </summary>
    private async Task AssignToPersonIfUnambiguousAsync(WorkflowStepHistory step, CancellationToken cancellationToken)
    {
        if (step.AssignedToTenantUserId is not null)
        {
            return;
        }
        var candidates = await _assigneeResolver.ResolveCandidatesAsync(step.NodeId, cancellationToken);
        if (candidates.Count == 1)
        {
            step.AssignedToTenantUserId = candidates[0];
        }
    }

    /// <summary>Capa 2 (ADR-0091): transmite un latido de progreso del agente SIN esperar (fire-and-forget) y
    /// tragandose cualquier error: el progreso en vivo es decorativo y jamas debe frenar ni tumbar la corrida
    /// del agente. Usa el broadcaster (IHubContext propio), no el _db, asi que corre en paralelo al bucle.</summary>
    private void ReportProgress(Guid tenantId, Guid taskId, Guid nodeId, string phase, long tokens)
        => _ = SafeProgressAsync(tenantId, taskId, nodeId, phase, tokens);

    private async Task SafeProgressAsync(Guid tenantId, Guid taskId, Guid nodeId, string phase, long tokens)
    {
        try { await _progress.AgentProgressAsync(tenantId, taskId, nodeId, phase, tokens); }
        catch { /* best-effort: un fallo del stream no afecta al paso */ }
    }

    /// <summary>ADR-0122: libera la marca de "tomada por el flujo" (FlowHoldStepId/FlowHoldNodeId) de la(s)
    /// conversacion(es) que ESTE paso tomo. Se llama al RESOLVER, devolver a persona o fallar, para que el agente
    /// de la linea (SARA) y otros pasos puedan volver a usarla. Busca por dueno (FlowHoldStepId == este paso), asi
    /// cubre tanto el hold de WhatsApp (ADR-0122) como el de VOZ a nivel contacto (Ola 4, 4.6b), sin pisar una
    /// toma mas nueva de otro paso.</summary>
    private async Task ReleaseConversationHoldAsync(WorkflowStepHistory step, CancellationToken cancellationToken)
    {
        var held = await _db.Conversations
            .Where(c => c.FlowHoldStepId == step.Id)
            .ToListAsync(cancellationToken);
        foreach (var conv in held)
        {
            conv.FlowHoldStepId = null;
            conv.FlowHoldNodeId = null;
        }
    }

    /// <summary>Ola 4 (ADR-0190, 4.6b): al colocar una llamada de voz, estampa el candado "tomada por el flujo" en la
    /// conversacion de WhatsApp del MISMO contacto (emparejada por telefono), para que SARA no abra un caso nuevo con
    /// ese contacto en paralelo. Reusa FlowHoldStepId/FlowHoldNodeId (el candado que SARA ya respeta). Solo estampa si
    /// la conversacion NO esta tomada por otro paso (no roba una toma vigente). Si el contacto no tiene conversacion de
    /// WhatsApp (seguimiento solo por voz), no hay nada que bloquear: el paso ya quedo "en espera" en su tarjeta.</summary>
    private async Task StampContactVoiceHoldAsync(
        WorkflowStepHistory step, string toNumber, CancellationToken cancellationToken)
    {
        var digits = new string(toNumber.Where(char.IsDigit).ToArray());
        if (digits.Length > 10) { digits = digits[^10..]; }
        if (digits.Length < 7) { return; }
        var conv = await _db.Conversations
            .Where(c => c.ContactPhone == digits || c.ContactPhone.EndsWith(digits))
            .OrderByDescending(c => c.LastMessageAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (conv is null) { return; }
        if (conv.FlowHoldStepId is Guid holder && holder != step.Id) { return; }   // la tiene otro caso: no se roba
        conv.FlowHoldStepId = step.Id;
        conv.FlowHoldNodeId = step.NodeId;
        // Un episodio nuevo del flujo atiende la linea: limpia cualquier marca de cierre-por-flujo anterior para que
        // el candado de SARA no quede pegado de un caso ya cerrado (mismo criterio que el hold de WhatsApp).
        conv.FlowHandledCloseAt = null;
        conv.FlowHandledTaskId = null;
    }

    /// <summary>
    /// Deja la nota en la bitacora de la tarea asociada (si el flujo nacio de una). Es lo que hace
    /// legible el episodio para el humano que abre el caso, sin obligarlo a mirar el historial tecnico.
    /// </summary>
    /// <summary>Resuelve, para la plantilla de frio del agente, los PARAMETROS del cuerpo (bindings de variables a
    /// tokens, en el orden de VariablesJson) y el ARCHIVO del header configurado por nodo. Devuelve (null,null,null)
    /// cuando no hay nada configurado -> compat: la pregunta del agente va a la 1a variable, sin header override.</summary>
    private async Task<(IReadOnlyList<string>? BodyParams, string? HeaderType, string? HeaderUrl)> ResolveColdTemplateAsync(
        WorkflowStepHistory step, WorkflowAgentContextDto context, WorkflowAgentWhatsAppRequest request, CancellationToken ct)
    {
        var a = context.Assignment;
        if (a?.WhatsAppTemplateName is null) { return (null, null, null); }
        var headerUrl = string.IsNullOrWhiteSpace(a.WhatsAppTemplateHeaderMediaUrl) ? null : a.WhatsAppTemplateHeaderMediaUrl!.Trim();
        var bindings = ParseTemplateVarBindings(a.WhatsAppTemplateVarsJson);
        if (bindings.Count == 0 && headerUrl is null) { return (null, null, null); }   // nada configurado -> compat

        var tpl = await _db.WhatsAppTemplates.AsNoTracking()
            .Where(t => t.Name == a.WhatsAppTemplateName && t.IsActive)
            .Select(t => new { t.VariablesJson, t.HeaderType })
            .FirstOrDefaultAsync(ct);
        if (tpl is null) { return (null, null, headerUrl); }

        IReadOnlyList<string>? bodyParams = null;
        if (bindings.Count > 0)
        {
            var taskId = await _db.WorkflowInstances.AsNoTracking()
                .Where(i => i.Id == step.InstanceId).Select(i => i.TaskItemId).FirstOrDefaultAsync(ct);
            var task = taskId is Guid tid ? await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tid, ct) : null;
            if (task is not null)
            {
                var tokens = new Dictionary<string, string>(await _tokens.BuildAsync(task, ct), StringComparer.OrdinalIgnoreCase);
                // Token especial: el texto que el agente genero (por si una variable lo quiere en vez de un dato fijo).
                tokens["agente.mensaje"] = request.Pregunta ?? string.Empty;
                tokens["agente.pregunta"] = request.Pregunta ?? string.Empty;
                foreach (var (varName, expr) in bindings)
                {
                    if (!string.IsNullOrWhiteSpace(expr)) { tokens[varName] = _tokens.Render(expr, tokens); }
                }
                bodyParams = BuildTemplateBodyParams(tpl.VariablesJson, tokens);
            }
        }

        string? headerType = null;
        if (headerUrl is not null)
        {
            headerType = tpl.HeaderType switch
            {
                WhatsAppTemplateHeaderType.Image => "image",
                WhatsAppTemplateHeaderType.Video => "video",
                WhatsAppTemplateHeaderType.Document => "document",
                _ => null
            };
            if (headerType is null) { headerUrl = null; }   // la plantilla no tiene header de media: sin override
        }
        return (bodyParams, headerType, headerUrl);
    }

    /// <summary>Parsea el JSON de bindings { "variable": "expresion" } del nodo. Vacio/invalido -> mapa vacio.</summary>
    private static Dictionary<string, string> ParseTemplateVarBindings(string? json)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) { return map; }
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Object) { return map; }
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                if (p.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    var v = p.Value.GetString();
                    if (!string.IsNullOrWhiteSpace(v)) { map[p.Name] = v!; }
                }
            }
        }
        catch (System.Text.Json.JsonException) { /* json invalido -> sin bindings */ }
        return map;
    }

    /// <summary>Arma los parametros del cuerpo en el ORDEN de VariablesJson de la plantilla (cada elemento trae la
    /// propiedad "token" = nombre de la variable, o es un string). El valor sale del mapa de tokens; vacio si falta.</summary>
    private static IReadOnlyList<string> BuildTemplateBodyParams(string? variablesJson, IReadOnlyDictionary<string, string> tokens)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(variablesJson)) { return result; }
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(variablesJson);
            if (doc.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array) { return result; }
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                string? token = null;
                if (el.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    foreach (var p in el.EnumerateObject())
                    {
                        if (string.Equals(p.Name, "token", StringComparison.OrdinalIgnoreCase) && p.Value.ValueKind == System.Text.Json.JsonValueKind.String)
                        {
                            token = p.Value.GetString();
                            break;
                        }
                    }
                }
                else if (el.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    token = el.GetString();
                }
                result.Add(token is not null && tokens.TryGetValue(token, out var val) ? val : string.Empty);
            }
        }
        catch (System.Text.Json.JsonException) { return new List<string>(); }
        return result;
    }

    /// <summary>Fecha de creacion + numero de la TAREA detras de una instancia de flujo, para decidir la "tarea
    /// mas reciente" en la retoma de linea (ADR-0122). Si la instancia no tiene tarea, devuelve MinValue/"?".</summary>
    private async Task<(DateTimeOffset CreatedAt, string Number)> TaskMetaAsync(Guid instanceId, CancellationToken cancellationToken)
    {
        var meta = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == instanceId)
            .Join(_db.TaskItems.AsNoTracking(), i => i.TaskItemId, t => t.Id,
                (i, t) => new { t.CreatedAt, t.Number })
            .FirstOrDefaultAsync(cancellationToken);
        return meta is null ? (DateTimeOffset.MinValue, "?") : (meta.CreatedAt, meta.Number);
    }

    /// <summary>
    /// VENTANA HORARIA DEL PULSO (horario de atencion): si el nodo configuro una ventana en su cadencia de
    /// seguimiento, corre el proximo recordatorio al INICIO de la proxima ventana disponible (zona del tenant +
    /// festivos) en vez de dispararlo de madrugada. Sin ventana configurada devuelve el instante tal cual. El
    /// clamp se hace AL AGENDAR, asi que el barrido/dispatcher no cambia (sigue mirando AgentNextRetryAt<=now).
    /// </summary>
    private async Task<DateTimeOffset> ClampPulseUtcAsync(DateTimeOffset rawUtc, string? followUpJson, CancellationToken cancellationToken)
    {
        var window = PulseSendWindow.Read(followUpJson);
        if (!window.Enabled) { return rawUtc; }
        var tzId = await _db.Tenants.AsNoTracking().Select(t => t.TimeZoneId).FirstOrDefaultAsync(cancellationToken);
        var tz = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        IReadOnlySet<DateOnly> nonWorking = window.RespectHolidays
            ? (await _db.TenantOperatingDays.AsNoTracking().Select(d => d.Date).ToListAsync(cancellationToken)).ToHashSet()
            : new HashSet<DateOnly>();
        return window.ClampUtc(rawUtc, tz, nonWorking);
    }

    /// <summary>
    /// SEGUIMIENTO (decision del usuario): el agente de un nodo con cadencia NO decide la compuerta por su
    /// cuenta. Sin una respuesta real del cliente, el paso SIGUE EN ESPERA: avanza el indice de la cadencia y
    /// programa el proximo recordatorio; al AGOTARSE la cadencia, espera INDEFINIDAMENTE (AgentNextRetryAt y
    /// AgentDeadlineAt en null) -nunca se rinde ni enruta "no desea comprar" por silencio-. Conserva
    /// PendingWhatsAppConversationId (sigue reteniendo la conversacion para recibir la respuesta del cliente).
    /// </summary>
    private async Task<WorkflowAgentStepOutcome> KeepWaitingForReplyAsync(
        WorkflowStepHistory step, WorkflowNodeAgent nodeAgent, string followUpJson, CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow();
        var schedule = StepSlaList.ReadMinutes(followUpJson);
        // Mismo indexado que la pausa por WhatsApp: tras el ciclo N, el proximo plazo es schedule[N-1]; agotado = 0.
        var idx = step.AgentFollowUpIndex + 1;
        step.AgentFollowUpIndex = idx;
        var nextMin = (idx - 1) < schedule.Count ? schedule[idx - 1] : 0;
        step.AgentAttemptedAt = now;                 // no re-barrer hasta el proximo plazo (o la respuesta)
        step.AgentNextRetryAt = nextMin > 0
            ? await ClampPulseUtcAsync(now.AddMinutes(nextMin), followUpJson, cancellationToken)
            : null;
        step.AgentDeadlineAt = null;                 // no se cierra por tiempo: espera la respuesta del cliente
        step.ExecutedByAiAgentId = null;             // no resolvio: sigue esperando

        // ADR-0122: re-asegura que ESTE paso SIGUE siendo el dueno de la linea mientras espera, para que SARA
        // (agente de la linea) se calle y la respuesta del cliente llegue a ESTE paso, no a SARA. Si por una
        // corrida anterior se solto, se vuelve a tomar. Es la pieza que evita que SARA cierre el caso por su cuenta.
        if (step.PendingWhatsAppConversationId is Guid waitConvId)
        {
            var waitConv = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == waitConvId, cancellationToken);
            if (waitConv is not null)
            {
                waitConv.FlowHoldStepId = step.Id;
                waitConv.FlowHoldNodeId = step.NodeId;
                // ADR-0125 v2: mientras este paso retiene el hilo, su tarea es la dueña actual (ver hold principal).
                var ownerTaskId = await _db.WorkflowInstances.AsNoTracking()
                    .Where(i => i.Id == step.InstanceId).Select(i => i.TaskItemId).FirstOrDefaultAsync(cancellationToken);
                if (ownerTaskId is Guid otid) { waitConv.CurrentTaskItemId = otid; }
            }
        }

        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        await AddTaskNoteAsync(step, nextMin > 0
            ? "sin respuesta del cliente; el paso SIGUE EN ESPERA (el agente no decide solo); proximo recordatorio programado"
            : "sin respuesta del cliente y cadencia agotada; el paso SIGUE EN ESPERA de la respuesta (el agente no se rinde ni decide solo)",
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) { await transaction.CommitAsync(cancellationToken); }

        await BroadcastRefreshAsync(step, cancellationToken);
        _logger.LogInformation(
            "Paso {StepId}: el agente intento decidir sin respuesta del cliente; se mantiene en espera (seguimiento).", step.Id);
        return WorkflowAgentStepOutcome.WaitingForReply;
    }

    /// <summary>
    /// Si el paso es de SEGUIMIENTO (nodo con cadencia) y su caso ya se decidio por otra via, devuelve el motivo
    /// legible; si no, null. Cuenta como decidido: (1) un evento de fin Completed en la instancia en este ciclo o
    /// despues; (2) un enlace de decision USADO en OTRA compuerta de la instancia, del mismo ciclo y despues de que
    /// este paso arranco (una decision vieja de otro tramo del flujo no cuenta).
    /// </summary>
    private async Task<string?> FollowUpAlreadyDecidedAsync(WorkflowStepHistory step, CancellationToken cancellationToken)
    {
        var followUpJson = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.Id == step.NodeId).Select(n => n.AgentFollowUpJson)
            .FirstOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(followUpJson)) { return null; }

        var endName = await _db.WorkflowStepHistories.AsNoTracking()
            .Where(s => s.InstanceId == step.InstanceId && s.Status == WorkflowStepStatus.Completed
                && s.CycleIndex >= step.CycleIndex)
            .Join(_db.WorkflowNodes.AsNoTracking().Where(n => n.NodeType == WorkflowNodeType.EndEvent),
                s => s.NodeId, n => n.Id, (s, n) => n.Name ?? n.BpmnElementId)
            .FirstOrDefaultAsync(cancellationToken);
        if (endName is not null) { return $"el caso ya llego al fin '{endName}'"; }

        var stepStart = step.CreatedAt;
        var linkTarget = await _db.WorkflowDecisionTokens.AsNoTracking()
            .Where(t => t.InstanceId == step.InstanceId && t.UsedAt != null && t.UsedAt >= stepStart
                && t.GatewayNodeId != step.NodeId
                && _db.WorkflowStepHistories.Any(s => s.Id == t.StepId && s.CycleIndex == step.CycleIndex))
            .OrderByDescending(t => t.UsedAt)
            .Join(_db.WorkflowNodes.AsNoTracking(), t => t.TargetNodeId, n => n.Id, (t, n) => n.Name ?? n.BpmnElementId)
            .FirstOrDefaultAsync(cancellationToken);
        if (linkTarget is not null) { return $"el cliente ya decidio por el enlace ('{linkTarget}')"; }
        return null;
    }

    /// <summary>Cierra en silencio un paso de seguimiento cuyo caso ya se decidio (ver FollowUpAlreadyDecidedAsync):
    /// Skipped + no vigente, sin escribirle al cliente, suelta la linea (SARA vuelve a atender sin duplicar el caso)
    /// y deja la nota en la tarea. No enruta: la decision ya la tomo otra rama.</summary>
    private async Task<WorkflowAgentStepOutcome> CloseDecidedFollowUpAsync(
        WorkflowStepHistory step, string reason, CancellationToken cancellationToken)
    {
        var now = _clock.GetUtcNow();
        var taskId = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == step.InstanceId).Select(i => i.TaskItemId).FirstOrDefaultAsync(cancellationToken);
        await using var transaction = _db.HasActiveTransaction ? null : await _db.BeginTransactionAsync(cancellationToken);
        await WorkflowInstanceLifecycle.CloseDecidedFollowUpStepsAsync(_db, new[] { step }, taskId, now, cancellationToken);
        step.AgentAttemptedAt = now;
        await AddTaskNoteAsync(step, $"seguimiento cerrado sin escribir al cliente: {reason}", cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) { await transaction.CommitAsync(cancellationToken); }
        await BroadcastRefreshAsync(step, cancellationToken);
        _logger.LogInformation("Paso {StepId}: seguimiento cerrado en silencio ({Reason}).", step.Id, reason);
        return WorkflowAgentStepOutcome.NotApplicable;
    }

    /// <summary>TRASPASO POR SALIDA (compuerta con agente): al enrutar la compuerta, si el nodo tiene una nota
    /// configurada para la salida elegida (WorkflowNode.AgentRouteHandoffJson, mapa BpmnElementId destino -> nota),
    /// el flujo se la deja a SARA como MENSAJE de la conversacion (SARA solo lee Messages, no la bitacora del
    /// agente) y marca el caso como cerrado-por-flujo (Conversation.FlowHandledCloseAt/TaskId) para que SARA no
    /// cree tarea/lead duplicados. Best-effort: nunca rompe el paso ya cerrado.</summary>
    private async Task EmitRouteHandoffAsync(
        WorkflowStepHistory step, WorkflowAgentContextDto context, Guid routeTargetId, CancellationToken cancellationToken)
    {
        // Nota configurada para ESTA salida (clave = BpmnElementId del nodo destino, igual que ResolveRouteTargetAsync).
        var handoffJson = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.Id == step.NodeId).Select(n => n.AgentRouteHandoffJson)
            .FirstOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(handoffJson)) { return; }
        var exitKey = await _db.WorkflowNodes.AsNoTracking()
            .Where(n => n.Id == routeTargetId).Select(n => n.BpmnElementId)
            .FirstOrDefaultAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(exitKey)) { return; }
        string? note = null;
        try
        {
            var map = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(handoffJson!);
            map?.TryGetValue(exitKey!, out note);
        }
        catch (System.Text.Json.JsonException) { return; }
        if (string.IsNullOrWhiteSpace(note)) { return; }   // esta salida no tiene traspaso configurado

        // Conversacion del caso: misma clave (linea, telefono) del envio por WhatsApp. El telefono del cliente
        // puede venir sin indicativo y la conversacion con el, asi que se empareja por sufijo (la mas reciente).
        if (context.Assignment?.WhatsAppLineId is not Guid lineId) { return; }
        var phone = new string((context.Task?.RequesterPhone ?? string.Empty).Where(char.IsDigit).ToArray());
        if (phone.Length < 7) { return; }
        var conv = await _db.Conversations
            .Where(c => c.WhatsAppLineId == lineId && (c.ContactPhone == phone || c.ContactPhone.EndsWith(phone)))
            .OrderByDescending(c => c.LastMessageAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (conv is null) { return; }   // sin conversacion: nada que traspasar

        var now = _clock.GetUtcNow();
        var taskId = context.Task?.TaskItemId;
        conv.LastMessageAt = now;
        conv.FlowHandledCloseAt = now;      // marca de cierre-por-flujo (la lee el candado de SARA)
        conv.FlowHandledTaskId = taskId;    // acotada a esta actividad

        // La nota como MENSAJE (lo que SARA ingiere como contexto). Mismo patron que las notas del flujo.
        _db.Messages.Add(new Message
        {
            TenantId = step.TenantId,
            ConversationId = conv.Id,
            Direction = MessageDirection.Outbound,
            Body = note!.Trim(),
            MessageType = "text",
            SentByName = "Flujo (cierre)",
            SentAt = now
        });
        if (taskId is Guid tid)
        {
            _db.TaskItemActivities.Add(new TaskItemActivity
            {
                TenantId = step.TenantId,
                TaskItemId = tid,
                Type = TaskActivityType.Action,
                ActorName = "Sistema (flujo)",
                Text = Clip($"Traspaso a SARA (cierre del flujo): {note!.Trim()}", 2000)!
            });
        }
        var boundAgentId = await _db.AiAgentLineBindings.AsNoTracking()
            .Where(b => b.WhatsAppLineId == lineId).Select(b => (Guid?)b.AgentId)
            .FirstOrDefaultAsync(cancellationToken);
        if (boundAgentId is Guid aid)
        {
            _db.AiAgentRunLogs.Add(new AiAgentRunLog
            {
                TenantId = step.TenantId,
                ConversationId = conv.Id,
                AgentId = aid,
                OccurredAt = now,
                Kind = AiAgentRunLogKind.Info,
                Title = $"Traspaso del flujo a SARA - tarea {context.Task?.Number}",
                Content = note!.Trim()
            });
        }
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Refresca EN VIVO el detalle abierto (incl. el diagrama del flujo) via TaskChanged, para que una
    /// PAUSA del agente -que no cambia el estado de la tarea, asi que no dispara TaskChanged por si sola- deje de
    /// verse "pensando" y muestre "en espera" con su proximo recordatorio. Best-effort: nunca rompe el paso.</summary>
    private async Task BroadcastRefreshAsync(WorkflowStepHistory step, CancellationToken cancellationToken)
    {
        try
        {
            var t = await _db.WorkflowInstances.AsNoTracking()
                .Where(i => i.Id == step.InstanceId)
                .Join(_db.TaskItems.AsNoTracking(), i => i.TaskItemId, x => x.Id, (i, x) => new { x.Id, x.Status })
                .FirstOrDefaultAsync(cancellationToken);
            if (t is not null)
            {
                await _taskBroadcaster.TaskChangedAsync(step.TenantId, t.Id, t.Status, cancellationToken);
            }
        }
        catch { /* best-effort: el refresco en vivo nunca debe romper el paso */ }
    }

    private async Task AddTaskNoteAsync(WorkflowStepHistory step, string text, CancellationToken cancellationToken)
    {
        var taskId = await _db.WorkflowInstances.AsNoTracking()
            .Where(i => i.Id == step.InstanceId)
            .Select(i => i.TaskItemId)
            .FirstOrDefaultAsync(cancellationToken);
        if (taskId is not Guid id)
        {
            return;
        }
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = step.TenantId,
            TaskItemId = id,
            Type = TaskActivityType.Action,
            ActorName = "Agente de IA",
            Text = Clip(text, 2000)!
        });
    }

    private static string? Clip(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) { return null; }
        var trimmed = value.Trim();
        return trimmed.Length <= max ? trimmed : trimmed[..max];
    }
}
