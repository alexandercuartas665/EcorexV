using System.Collections.Concurrent;
using Ecorex.Application.Common;
using Ecorex.Application.Notifications;
using Ecorex.Application.Scheduling;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Application.Tenancy;

/// <inheritdoc />
public sealed class AgentReactivacionService : IAgentReactivacionService
{
    private readonly IApplicationDbContext _db;
    private readonly IWhatsAppConnectorService _connector;
    private readonly INotificationChannelSender _sender;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;
    private readonly ILogger<AgentReactivacionService> _log;

    /// <summary>Ventana de servicio de WhatsApp (Meta): dentro de 24h desde el ultimo entrante del cliente se
    /// puede enviar texto libre; fuera de ella SOLO plantilla aprobada.</summary>
    private static readonly TimeSpan ServiceWindow = TimeSpan.FromHours(24);

    /// <summary>Tope de conversaciones a evaluar por agente y corrida (acota el costo del barrido).</summary>
    private const int MaxConversationsPerAgent = 500;

    /// <summary>Vigencia de un paso: si no salio en estas horas despues de su offset (linea sin saldo, caida, o la
    /// reactivacion se acaba de activar), VENCE y ya no se envia. Evita escribirle de golpe a contactos de hace semanas.</summary>
    internal const int VigenciaHoras = 72;

    /// <summary>Cuanto descansa una linea cuando el proveedor responde que no tiene saldo.</summary>
    internal static readonly TimeSpan PausaSinSaldo = TimeSpan.FromHours(1);

    /// <summary>Espera antes de reintentar un envio rechazado: 1h tras el primer rechazo, 6h desde el segundo.</summary>
    internal static TimeSpan EsperaReintento(int rechazos) => TimeSpan.FromHours(rechazos <= 1 ? 1 : 6);

    internal const string TituloSinSaldo = "Reactivacion en pausa: la linea no tiene saldo";

    // El titulo es tambien la CLAVE con que se cuentan los rechazos previos del paso (ver EsperandoReintentoAsync).
    internal static string TituloFallo(int pasoIndex) => $"Reactivacion paso {pasoIndex + 1} fallo";

    // Lineas sin saldo -> hasta cuando no se usan. En memoria a proposito: si la app reinicia, lo unico que pasa es
    // un intento de mas por linea.
    private static readonly ConcurrentDictionary<Guid, DateTimeOffset> LineasSinSaldo = new();

    public AgentReactivacionService(IApplicationDbContext db, IWhatsAppConnectorService connector,
        INotificationChannelSender sender, IAuditWriter audit, TimeProvider clock,
        ILogger<AgentReactivacionService>? log = null)
    {
        _db = db;
        _connector = connector;
        _sender = sender;
        _audit = audit;
        _clock = clock;
        _log = log ?? NullLogger<AgentReactivacionService>.Instance;
    }

    public async Task<AgentReactivacionConfig> GetConfigAsync(Guid agentId, CancellationToken cancellationToken = default)
    {
        var json = await _db.AiAgents.AsNoTracking()
            .Where(a => a.Id == agentId)
            .Select(a => a.ReactivacionJson)
            .FirstOrDefaultAsync(cancellationToken);
        return AgentReactivacionConfig.Parse(json);
    }

    public async Task<bool> SaveConfigAsync(Guid agentId, AgentReactivacionConfig config, Guid actorUserId, CancellationToken cancellationToken = default)
    {
        var agent = await _db.AiAgents.FirstOrDefaultAsync(a => a.Id == agentId, cancellationToken);
        if (agent is null) { return false; }

        var previous = agent.ReactivacionJson;
        // Config vacia (deshabilitada o sin pasos) => null: mantiene limpio el campo y la compatibilidad.
        agent.ReactivacionJson = config.IsNoop ? null : config.Serialize();

        _audit.Write(actorUserId, "ai-agent.reactivacion-config", nameof(Domain.Entities.AiAgent), agent.Id,
            previousValue: new { hadConfig = previous is not null },
            newValue: new { config.Habilitada, pasos = config.Pasos?.Count ?? 0, config.VentanaInicioHora, config.VentanaFinHora, dias = config.DiasPermitidos?.Count ?? 0 },
            tenantId: agent.TenantId);

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<string> GetZonaHorariaAsync(Guid agentId, CancellationToken cancellationToken = default)
    {
        var tenantId = await _db.AiAgents.AsNoTracking()
            .Where(a => a.Id == agentId).Select(a => (Guid?)a.TenantId).FirstOrDefaultAsync(cancellationToken);
        string? tzId = null;
        if (tenantId is Guid t)
        {
            tzId = await _db.Tenants.AsNoTracking().Where(x => x.Id == t).Select(x => x.TimeZoneId).FirstOrDefaultAsync(cancellationToken);
        }
        return ScheduledJobRecurrence.ResolveTimeZone(tzId).Id;
    }

    public async Task<int> RunTenantAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.GetUtcNow();
        var sentCount = 0;

        // Agentes activos con reactivacion configurada (el filtro global ya acota al tenant ambiente).
        var agents = await _db.AiAgents.AsNoTracking()
            .Where(a => a.IsActive && a.ReactivacionJson != null)
            .Select(a => new { a.Id, a.Name, a.ReactivacionJson, a.TenantId })
            .ToListAsync(cancellationToken);
        if (agents.Count == 0) { return 0; }

        // Lista negra del tenant (opt-out): ningun agente reactiva a un numero bloqueado.
        var blocked = await _db.TenantBlockedNumbers.AsNoTracking()
            .Select(b => b.Phone).ToListAsync(cancellationToken);

        // Zona horaria del tenant (regla #9): se lee solo si algun agente tiene ventana horaria configurada.
        var zonas = new Dictionary<Guid, TimeZoneInfo>();

        foreach (var agent in agents)
        {
            var config = AgentReactivacionConfig.Parse(agent.ReactivacionJson);
            if (config.IsNoop) { continue; }
            var pasos = config.PasosActivos;   // habilitados, ordenados por offset

            // VENTANA HORARIA: fuera de ella el agente no despierta a nadie. NO se envia y NO se avanza ningun
            // paso (ni siquiera las omisiones por la regla de Meta): la secuencia queda intacta y sale en la
            // proxima corrida dentro de la ventana. Un solo Debug por agente y corrida (sin spam por conversacion).
            if (config.TieneVentana)
            {
                if (!zonas.TryGetValue(agent.TenantId, out var zona))
                {
                    var tzId = await _db.Tenants.AsNoTracking()
                        .Where(t => t.Id == agent.TenantId)
                        .Select(t => t.TimeZoneId)
                        .FirstOrDefaultAsync(cancellationToken);
                    zona = ScheduledJobRecurrence.ResolveTimeZone(tzId);
                    zonas[agent.TenantId] = zona;
                }
                var local = TimeZoneInfo.ConvertTime(now, zona).DateTime;
                if (!config.PermiteEnviar(local))
                {
                    _log.LogDebug("Reactivacion del agente {AgentId} pospuesta por horario ({Local:yyyy-MM-dd HH:mm} {Zona})",
                        agent.Id, local, zona.Id);
                    continue;
                }
            }

            // Lineas conectadas a este agente.
            var lineIds = await _db.AiAgentLineBindings.AsNoTracking()
                .Where(b => b.AgentId == agent.Id && b.IsConnected)
                .Select(b => (Guid?)b.WhatsAppLineId)
                .ToListAsync(cancellationToken);
            if (lineIds.Count == 0) { continue; }

            // Conversaciones activas de esas lineas (TRACKED: actualizamos su estado de reactivacion).
            // Solo las que aun pueden recibir algo: con movimiento dentro de la vigencia del ultimo paso, y con pasos
            // pendientes o actividad posterior al ultimo seguimiento. Sin este filtro las conversaciones viejas
            // llenaban el tope y las recientes no se evaluaban nunca.
            var corte = now.AddHours(-(pasos[^1].OffsetHoras + VigenciaHoras));
            var totalPasos = pasos.Count;
            var convs = await _db.Conversations
                .Where(c => c.ArchivedAt == null && lineIds.Contains(c.WhatsAppLineId))
                .Where(c => c.LastMessageAt == null || c.LastMessageAt >= corte)
                .Where(c => c.ReactivacionUltimoPaso < totalPasos || c.LastMessageAt > c.ReactivacionUltimoEnvioAt)
                .OrderBy(c => c.LastMessageAt)
                .Take(MaxConversationsPerAgent)
                .ToListAsync(cancellationToken);

            foreach (var conv in convs)
            {
                if (cancellationToken.IsCancellationRequested) { break; }
                if (conv.WhatsAppLineId is not Guid lineId) { continue; }
                if (LineasSinSaldo.TryGetValue(lineId, out var hasta) && now < hasta) { continue; }
                if (AgentControlCommands.IsBlocked(conv.ContactPhone, blocked)) { continue; }

                // Un paso de flujo espera la respuesta de esta conversacion: no interferir.
                var ownedByStep = await _db.WorkflowStepHistories.AsNoTracking()
                    .AnyAsync(s => s.PendingWhatsAppConversationId == conv.Id && s.IsCurrent, cancellationToken);
                if (ownedByStep) { continue; }

                // Ultimo entrante del cliente (posterior al reinicio de contexto, si lo hubo).
                var afterReset = conv.AgentContextResetAt;
                var lastInboundAt = await _db.Messages.AsNoTracking()
                    .Where(m => m.ConversationId == conv.Id && m.Direction == MessageDirection.Inbound
                        && (afterReset == null || m.SentAt > afterReset))
                    .Select(m => (DateTimeOffset?)m.SentAt)
                    .MaxAsync(cancellationToken);
                if (lastInboundAt is null) { continue; }   // sin entrante que revivir

                // Reinicio: si el cliente respondio DESPUES de nuestro ultimo seguimiento, la secuencia vuelve a 0.
                var paso = conv.ReactivacionUltimoPaso;
                if (conv.ReactivacionUltimoEnvioAt is DateTimeOffset lastSent && lastInboundAt > lastSent)
                {
                    paso = 0;
                    conv.ReactivacionUltimoPaso = 0;
                    conv.ReactivacionUltimoEnvioAt = null;
                }
                if (paso >= pasos.Count) { continue; }   // ya se enviaron todos los pasos; esperando respuesta

                // Pasos vencidos: se dan por cerrados sin enviar.
                var horas = (now - lastInboundAt.Value).TotalHours;
                var vigente = paso;
                while (vigente < pasos.Count && horas > pasos[vigente].OffsetHoras + VigenciaHoras) { vigente++; }
                if (vigente > paso)
                {
                    paso = vigente;
                    conv.ReactivacionUltimoPaso = paso;
                    conv.ReactivacionUltimoEnvioAt = now;
                    if (paso >= pasos.Count) { continue; }
                }

                var step = pasos[paso];
                if (horas < step.OffsetHoras) { continue; }   // aun no se cumple el offset

                var phone = Digits(conv.ContactPhone);
                if (phone.Length == 0) { continue; }

                if (await EsperandoReintentoAsync(conv.Id, paso, lastInboundAt.Value, now, cancellationToken)) { continue; }

                // SOLO RESCATE: la reactivacion recupera al que quedo a medias. Si el contacto ya llego a tarea o lead
                // su solicitud esta en manos de un asesor. Va al final porque hace consultas.
                if (await LlegoATareaOLeadAsync(conv, phone, cancellationToken)) { continue; }

                // Regla de Meta: <=24h texto libre; >24h plantilla (o se OMITE el paso).
                if (horas <= ServiceWindow.TotalHours)
                {
                    if (string.IsNullOrWhiteSpace(step.MensajeTexto))
                    {
                        // Paso sin texto dentro de 24h: no hay nada que enviar. Se omite (avanza) y se registra.
                        AdvanceAndLog(conv, agent.Id, agent.Name, paso, now,
                            AiAgentRunLogKind.Info, $"Reactivacion paso {paso + 1} omitido", "Sin mensaje de texto para la ventana de 24h.");
                        continue;
                    }
                    var res = await _connector.SendTestAsync(lineId, phone, step.MensajeTexto!.Trim(),
                        actorUserId: Guid.Empty, remoteJid: conv.RemoteJid, cancellationToken: cancellationToken);
                    if (!res.Ok)
                    {
                        RegistrarRechazo(conv, agent.Id, lineId, paso, now, res.Error, res.Error);
                        continue;   // no avanza: se reintenta mas tarde
                    }
                    PersistSent(conv, agent.Id, agent.Name, paso, now, "text", step.MensajeTexto!.Trim(), res.MessageId);
                    sentCount++;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(step.Plantilla))
                    {
                        // >24h sin plantilla: NUNCA texto libre. Se omite el paso (avanza) y se registra el motivo.
                        AdvanceAndLog(conv, agent.Id, agent.Name, paso, now,
                            AiAgentRunLogKind.Info, $"Reactivacion paso {paso + 1} omitido",
                            "Ventana de 24h cerrada y el paso no tiene plantilla aprobada (regla de Meta).");
                        continue;
                    }
                    var tokenMap = BuildTokenMap(agent.Name, conv);
                    var ok = await _sender.SendWhatsAppTemplateAsync(lineId, phone, step.Plantilla!.Trim(),
                        step.Idioma, tokenMap, actorUserId: Guid.Empty, cancellationToken: cancellationToken);
                    if (!ok)
                    {
                        RegistrarRechazo(conv, agent.Id, lineId, paso, now, ok.Error,
                            $"No se pudo enviar la plantilla '{step.Plantilla!.Trim()}': {ok.Error ?? "sin detalle del proveedor"}");
                        continue;   // no avanza: se reintenta mas tarde
                    }
                    PersistSent(conv, agent.Id, agent.Name, paso, now, "template", $"[plantilla: {step.Plantilla!.Trim()}]", null);
                    sentCount++;
                }
                // Un solo envio por conversacion por corrida: seguimos con la siguiente conversacion.
            }
        }

        // Persistir todo (envios, avances/omisiones de paso, reinicios de estado y bitacora) en una sola vez.
        await _db.SaveChangesAsync(cancellationToken);
        return sentCount;
    }

    /// <summary>
    /// True si el contacto ya tiene una tarea o un lead, en cualquier estado: ligados a la conversacion, o con su mismo
    /// telefono (ultimos 10 digitos), que cubre los creados a mano y los leads del agente, que no guardan la conversacion.
    /// El sufijo de 4 digitos es solo un prefiltro en BD que tolera numeros guardados con espacios o guiones.
    /// </summary>
    private async Task<bool> LlegoATareaOLeadAsync(Conversation conv, string digits, CancellationToken ct)
    {
        if (conv.LeadId is not null || conv.CurrentTaskItemId is not null) { return true; }
        if (await _db.TaskItems.AsNoTracking().AnyAsync(t => t.ConversationId == conv.Id, ct)) { return true; }

        if (digits.Length < 7) { return false; }
        var sufijo = Last10(digits);
        var like = "%" + digits[^4..];
        var tareas = await _db.TaskItems.AsNoTracking()
            .Where(t => t.RequesterPhone != null && EF.Functions.Like(t.RequesterPhone, like))
            .Select(t => t.RequesterPhone).Distinct().ToListAsync(ct);
        if (tareas.Any(p => Last10(Digits(p)) == sufijo)) { return true; }

        var leads = await _db.Leads.AsNoTracking()
            .Where(l => l.ContactPhone != null && EF.Functions.Like(l.ContactPhone, like))
            .Select(l => l.ContactPhone).Distinct().ToListAsync(ct);
        return leads.Any(p => Last10(Digits(p)) == sufijo);
    }

    // True si el paso ya fue rechazado y aun no toca reintentarlo. Los rechazos se cuentan en la bitacora, desde el
    // ultimo mensaje del cliente (si respondio, la secuencia es otra).
    private async Task<bool> EsperandoReintentoAsync(Guid conversationId, int pasoIndex, DateTimeOffset desde, DateTimeOffset now, CancellationToken ct)
    {
        var titulo = TituloFallo(pasoIndex);
        var rechazos = await _db.AiAgentRunLogs.AsNoTracking()
            .Where(l => l.ConversationId == conversationId && l.OccurredAt > desde && l.Title == titulo)
            .OrderByDescending(l => l.OccurredAt)
            .Select(l => l.OccurredAt)
            .Take(2)
            .ToListAsync(ct);
        return rechazos.Count > 0 && now - rechazos[0] < EsperaReintento(rechazos.Count);
    }

    // Sin saldo el problema es de la LINEA: se pausa completa y no le cuenta como rechazo a la conversacion. Cualquier
    // otro motivo es del contacto o del mensaje y solo espera ese contacto.
    private void RegistrarRechazo(Conversation conv, Guid agentId, Guid lineId, int pasoIndex, DateTimeOffset now, string? error, string? detalle)
    {
        if (!EsSinSaldo(error))
        {
            LogOnly(conv, agentId, AiAgentRunLogKind.Error, TituloFallo(pasoIndex), detalle);
            return;
        }
        LineasSinSaldo[lineId] = now + PausaSinSaldo;
        LogOnly(conv, agentId, AiAgentRunLogKind.Error, TituloSinSaldo,
            $"El proveedor respondio: {error} Recarga el saldo de la linea. Se vuelve a intentar en 1 hora.");
        _log.LogWarning("Reactivacion del agente {AgentId} en pausa hasta {Hasta:u}: la linea {LineId} no tiene saldo.",
            agentId, LineasSinSaldo[lineId], lineId);
    }

    /// <summary>True si el motivo del proveedor es falta de saldo (YCloud: "The account balance is insufficient.").</summary>
    internal static bool EsSinSaldo(string? error)
    {
        if (string.IsNullOrWhiteSpace(error)) { return false; }
        bool Tiene(string s) => error.Contains(s, StringComparison.OrdinalIgnoreCase);
        return Tiene("insufficient") && (Tiene("balance") || Tiene("funds") || Tiene("credit"));
    }

    // Registra el saliente + avanza el estado de reactivacion + deja la bitacora del paso enviado.
    private void PersistSent(Conversation conv, Guid agentId, string agentName, int pasoIndex, DateTimeOffset now,
        string messageType, string body, string? externalId)
    {
        _db.Messages.Add(new Message
        {
            TenantId = conv.TenantId,
            ConversationId = conv.Id,
            Direction = MessageDirection.Outbound,
            ExternalId = externalId,
            Body = body,
            MessageType = messageType,
            SentByName = "Agente de IA (reactivacion)",
            SentAt = now
        });
        conv.LastMessageAt = now;
        conv.ReactivacionUltimoPaso = pasoIndex + 1;
        conv.ReactivacionUltimoEnvioAt = now;
        _db.AiAgentRunLogs.Add(new AiAgentRunLog
        {
            TenantId = conv.TenantId,
            ConversationId = conv.Id,
            AgentId = agentId,
            OccurredAt = now,
            Kind = AiAgentRunLogKind.Reactivacion,
            Title = $"Reactivacion paso {pasoIndex + 1} enviado",
            Content = body
        });
    }

    // Omite un paso (lo marca como enviado sin mandar nada) y lo registra: la secuencia sigue avanzando.
    private void AdvanceAndLog(Conversation conv, Guid agentId, string agentName, int pasoIndex, DateTimeOffset now,
        AiAgentRunLogKind kind, string title, string? content)
    {
        conv.ReactivacionUltimoPaso = pasoIndex + 1;
        conv.ReactivacionUltimoEnvioAt = now;
        LogOnly(conv, agentId, kind, title, content);
    }

    private void LogOnly(Conversation conv, Guid agentId, AiAgentRunLogKind kind, string title, string? content)
    {
        _db.AiAgentRunLogs.Add(new AiAgentRunLog
        {
            TenantId = conv.TenantId,
            ConversationId = conv.Id,
            AgentId = agentId,
            OccurredAt = _clock.GetUtcNow(),
            Kind = kind,
            Title = title,
            Content = content
        });
    }

    private static Dictionary<string, string> BuildTokenMap(string agentName, Conversation conv)
    {
        var cliente = string.IsNullOrWhiteSpace(conv.ContactName) ? conv.ContactPhone : conv.ContactName!;
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["cliente"] = cliente,
            ["contacto"] = cliente,
            ["nombre"] = cliente,
            ["telefono"] = conv.ContactPhone,
            ["celular"] = conv.ContactPhone,
            ["whatsapp"] = conv.ContactPhone,
            ["agente"] = agentName,
            ["bot"] = agentName
        };
    }

    private static string Last10(string digits) => digits.Length > 10 ? digits[^10..] : digits;

    private static string Digits(string? s) => string.IsNullOrEmpty(s) ? "" : new string(s.Where(char.IsDigit).ToArray());
}
