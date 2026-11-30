using System.Diagnostics;
using System.IO;
using Ecorex.Agent.Core.Ipc;
using Ecorex.Agent.Core.Services;
using Ecorex.Contracts.Agent;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Ecorex.Agent.Service;

/// <summary>
/// El corazon del servicio (ADR-0039): levanta el canal con la identidad de la boveda y lo mantiene
/// vivo. Es deliberadamente delgado: toda la logica (canal, Gateway, Archivos, allow-lists) vive en
/// `Ecorex.Agent.Core`, el MISMO codigo que hospeda la colmena WPF. Aqui solo se decide el "quien soy
/// y cuando arranco".
///
/// Sin configuracion (equipo recien instalado) NO se cae: registra el motivo y reintenta, porque el
/// operador puede configurar el ClientId despues desde la colmena. Una vez conectado, la reconexion
/// con backoff es asunto de RealHiveConnection.
/// </summary>
public sealed class AgentWorker(ILogger<AgentWorker> logger) : BackgroundService
{
    private static readonly TimeSpan WaitForConfig = TimeSpan.FromSeconds(30);

    private RealHiveConnection? _hive;
    private AgentIpcServer? _ipc;

    /// <summary>Decide cuando reiniciar el proceso ante fallos de red/TLS seguidos (2026-11-30).</summary>
    private readonly SelfHealPolicy _selfHeal = new();

    /// <summary>Ticks UTC desde que el canal dejo de estar Online (0 = Online). Lo escribe el evento de
    /// SignalR y lo lee el worker: Interlocked para no leer un valor a medias.</summary>
    private long _notOnlineSinceTicks;

    private static readonly TimeSpan StuckCheckEvery = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan StuckReconnectAfter = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Se dispara cuando la identidad cambia: por el pipe (colmena elevada/admin) O por escritura
    /// directa de la boveda (--save-config elevado por UAC, o el MSI en install desatendido), que el
    /// FileSystemWatcher detecta. En ambos casos hay que soltar el canal actual y rearmarlo con la
    /// nueva, sin esperar los 30s del reintento.
    /// </summary>
    private readonly SemaphoreSlim _configChanged = new(0);

    /// <summary>Vigila `config.dat` en la boveda: recarga la identidad cuando la escribe --save-config
    /// (elevacion por UAC) o el MSI, sin que el operador tenga que reiniciar el servicio (ADR-0050).</summary>
    private FileSystemWatcher? _configWatcher;
    private System.Threading.Timer? _configDebounce;
    private readonly object _debounceGate = new();

    /// <summary>Vigila las CAPACIDADES en la boveda (`browser-allow.dat` / `file-allow.dat` /
    /// `consent.dat`): cuando el flyout de la colmena las escribe ELEVADAS (--save-caps por UAC, porque
    /// la boveda la posee el Servicio LocalSystem y el pipe no-admin no puede), el Servicio REEMITE su
    /// estado para que la colmena refleje la lista/consentimiento SIN reiniciar y el sub-agente Navegador
    /// reciba la politica nueva. Es un canal SEPARADO del de config: aqui NO se rearma el hub, solo se
    /// reemite estado. Sin esto, la allow-list se persistia en disco pero la colmena seguia mostrando la
    /// vista vieja del Servicio (el bug de "agrego dominios, guardo, reabro y no aparecen").</summary>
    private FileSystemWatcher? _capsWatcher;
    private System.Threading.Timer? _capsDebounce;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Agente ECOREX: servicio iniciado. Boveda: {Dir}", AgentVault.Dir);

        var store = new DpapiConfigStore();

        // Canal local con las colmenas (ADR-0039 s3): les publica el estado real, acepta cambios de
        // configuracion (de administradores) y les delega el Navegador.
        _ipc = new AgentIpcServer(
            () => new AgentIpcServer.StateMsgSource(_hive?.State ?? ConnectionState.Offline, _hive?.LastError, _hive?.TenantName),
            _ => _configChanged.Release(),
            m => logger.LogInformation("{Mensaje}", m));
        // Blindaje de arranque (1.9.5): si el pipe local no se puede abrir, el servicio NO se cae.
        // Sigue atendiendo el hub (Gateway/Archivos headless); solo la colmena local no reflejaria
        // estado hasta reiniciar el servicio. Antes, una excepcion aqui tumbaba el worker en el arranque.
        try
        {
            _ipc.Start();
            logger.LogInformation("Canal local escuchando en \\\\.\\pipe\\{Pipe} (la colmena se conecta aqui).", AgentIpc.PipeName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "No se pudo abrir el canal local con la colmena (pipe {Pipe}); el servicio sigue y atiende el hub. "
                + "La colmena no reflejara estado hasta reiniciar el servicio.", AgentIpc.PipeName);
        }

        SetupConfigWatcher();
        SetupCapabilityWatcher();

        // Deja en el log, al arrancar, QUE build corre y QUE decidio sobre TLS (ADR-0152). Sirve para
        // distinguir en campo un binario viejo que el MSI no actualizo (misma version no sobrescribe) de
        // una incompatibilidad real del SO, sin depurar a ciegas en la maquina del cliente.
        logger.LogInformation("Diagnostico TLS/arranque: {Diag}", Ecorex.Agent.Core.Services.RealHiveConnection.TlsDiagnostics);

        // Autorrecuperacion (2026-11-30): solo si corre como servicio Y el SCM quedo configurado para
        // reiniciarlo. Sin eso, salir dejaria el servicio detenido: peor que seguir reintentando.
        var selfHealEnabled = false;
        if (Microsoft.Extensions.Hosting.WindowsServices.WindowsServiceHelpers.IsWindowsService())
        {
            selfHealEnabled = ServiceRecovery.TryConfigure(out var recoveryDetail);
            if (selfHealEnabled)
            {
                logger.LogInformation("Autorrecuperacion activa: {Detalle}. Tras {N} fallos de red/TLS seguidos el servicio se reinicia solo.",
                    recoveryDetail, _selfHeal.FailureThreshold);
            }
            else
            {
                logger.LogWarning("No se pudo configurar la recuperacion del servicio ({Detalle}); la autorrecuperacion queda desactivada.",
                    recoveryDetail);
            }
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var config = store.Load();
            logger.LogInformation(
                "Config leida de la boveda: ClientId={ClientId} Hub={Hub} Secreto={Secreto} Completa={Completa}",
                string.IsNullOrWhiteSpace(config.ClientId) ? "(vacio)" : config.ClientId,
                string.IsNullOrWhiteSpace(config.HubUrl) ? "(vacio)" : config.HubUrl,
                config.HasSecret ? "si" : "NO",
                config.IsComplete);
            if (!config.IsComplete)
            {
                logger.LogWarning(
                    "Sin configuracion en la boveda (ClientId/URL). Configure el agente desde la colmena; se reintenta en {Segundos}s.",
                    WaitForConfig.TotalSeconds);
                await WaitAsync(WaitForConfig, stoppingToken);
                continue;
            }

            try
            {
                // El Navegador exige escritorio y el servicio no lo tiene: se lo pide prestado a una
                // colmena por el pipe. Sin colmena, responde NO explicito (no cuelga la peticion).
                // Gateway y Archivos, headless, atienden aqui mismo.
                _hive = new RealHiveConnection(config, new DelegatedBrowserSubAgent(_ipc));
                Interlocked.Exchange(ref _notOnlineSinceTicks, 0);
                _hive.ConnectionChanged += s =>
                {
                    if (s == ConnectionState.Online) { Interlocked.Exchange(ref _notOnlineSinceTicks, 0); }
                    else { Interlocked.CompareExchange(ref _notOnlineSinceTicks, DateTime.UtcNow.Ticks, 0); }
                    logger.LogInformation("Canal: {Estado}", s);
                    _ = _ipc.BroadcastStateAsync(); // el panal de la colmena se pinta solo
                };
                _hive.RequestStarted += r =>
                {
                    logger.LogInformation("Orden {Id}: {Kind} {Detalle}", r.CorrelationId, r.Kind, r.Detail);
                    _ = _ipc.PublishRequestStartedAsync(r);
                };
                _hive.RequestFinished += r =>
                {
                    logger.LogInformation("Orden {Id}: {Resultado} {Detalle}",
                        r.CorrelationId, r.Ok ? "OK" : "ERROR", r.Detail);
                    _ = _ipc.PublishRequestFinishedAsync(r);
                };

                var ok = await _hive.TestConnectionAsync(config, stoppingToken);
                await _ipc.BroadcastStateAsync();
                if (!ok)
                {
                    logger.LogWarning("No se pudo conectar a {Url} con ClientId {ClientId}. Motivo: {Motivo}. Se reintenta.",
                        config.HubUrl, config.ClientId, _hive.LastError ?? "desconocido");
                    var transport = _hive.LastFailureWasTransport;
                    await DisposeHiveAsync();

                    var uptime = DateTime.Now - Process.GetCurrentProcess().StartTime;
                    if (_selfHeal.RecordFailure(transport, uptime) && selfHealEnabled)
                    {
                        logger.LogWarning(
                            "Autorrecuperacion: {N} fallos de red/TLS seguidos. El servicio se reinicia para limpiar el estado de red (Windows lo vuelve a arrancar).",
                            _selfHeal.ConsecutiveTransportFailures);
                        Environment.Exit(1); // patron documentado de Microsoft: el SCM aplica las acciones de recuperacion
                    }
                    await WaitAsync(WaitForConfig, stoppingToken);
                    continue;
                }

                _selfHeal.RecordSuccess();
                logger.LogInformation("Conectado a {Url} como {ClientId}. Atendiendo Gateway y Archivos.",
                    config.HubUrl, config.ClientId);

                // Conectado: SignalR reconecta con backoff por su cuenta. El worker despierta si se
                // apaga el servicio, si la identidad cambia (pipe o escritura de la boveda que capta el
                // watcher) o -autorrecuperacion 2026-11-30- si el canal lleva demasiado sin volver a
                // Online: la reconexion de SignalR reusa la MISMA instancia (y su cliente HTTP del token)
                // para siempre, asi que un estado de red roto no se limpiaria nunca. Se rearma de cero.
                while (true)
                {
                    if (await _configChanged.WaitAsync(StuckCheckEvery, stoppingToken))
                    {
                        DrainConfigSignals(); // coalesce: pipe + watcher pueden senalar la misma escritura
                        logger.LogInformation("La identidad cambio: se rearma el canal.");
                        break;
                    }
                    var sinceTicks = Interlocked.Read(ref _notOnlineSinceTicks);
                    var down = sinceTicks == 0 ? TimeSpan.Zero : DateTime.UtcNow - new DateTime(sinceTicks, DateTimeKind.Utc);
                    if (down >= StuckReconnectAfter)
                    {
                        logger.LogWarning("El canal lleva {Min} min sin reconectar (ultimo motivo: {Motivo}); se rearma desde cero.",
                            (int)down.TotalMinutes, _hive?.LastError ?? "desconocido");
                        var uptime = DateTime.Now - Process.GetCurrentProcess().StartTime;
                        if (_selfHeal.RecordFailure(true, uptime) && selfHealEnabled)
                        {
                            logger.LogWarning("Autorrecuperacion: el canal no se recupera; el servicio se reinicia (Windows lo vuelve a arrancar).");
                            Environment.Exit(1);
                        }
                        break;
                    }
                }
                await DisposeHiveAsync();
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break; // apagado normal del servicio
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Fallo del canal; se reintenta en {Segundos}s.", WaitForConfig.TotalSeconds);
                await DisposeHiveAsync();
                await WaitAsync(WaitForConfig, stoppingToken);
            }
        }

        await DisposeHiveAsync();
        _configWatcher?.Dispose();
        _capsWatcher?.Dispose();
        lock (_debounceGate) { _configDebounce?.Dispose(); _capsDebounce?.Dispose(); }
        if (_ipc is not null) { await _ipc.DisposeAsync(); }
        logger.LogInformation("Agente ECOREX: servicio detenido.");
    }

    /// <summary>
    /// Espera antes de reintentar, pero DESPIERTA de inmediato si la colmena manda una identidad
    /// nueva: sin esto, configurar el agente y quedarse mirando hasta 30s a que "reaccione" seria una
    /// mala experiencia. No explota al apagar el servicio (el token cancela a proposito).
    /// </summary>
    private async Task WaitAsync(TimeSpan delay, CancellationToken ct)
    {
        try { await _configChanged.WaitAsync(delay, ct); DrainConfigSignals(); }
        catch (OperationCanceledException) { /* apagado */ }
    }

    /// <summary>Consume las senales extra ya encoladas: una escritura de config puede senalar dos veces
    /// (pipe + watcher, o varios eventos del watcher), y sin drenar rearmariamos el canal varias veces.</summary>
    private void DrainConfigSignals()
    {
        while (_configChanged.Wait(0)) { /* vaciar */ }
    }

    /// <summary>
    /// Vigila la boveda: cuando `config.dat` se escribe FUERA del pipe (--save-config elevado por UAC,
    /// o el MSI en install desatendido), dispara el rearme del canal, para que el operador NO tenga que
    /// reiniciar el servicio a mano. El FileSystemWatcher emite varios eventos por una escritura, asi
    /// que se coalescen con un timer de debounce. Best-effort: si no se puede vigilar, el servicio
    /// igual recoge el cambio en su siguiente reintento (hasta 30s).
    /// </summary>
    private void SetupConfigWatcher()
    {
        try
        {
            Directory.CreateDirectory(AgentVault.Dir);
            _configWatcher = new FileSystemWatcher(AgentVault.Dir, DpapiConfigStore.FileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };
            _configWatcher.Changed += (_, _) => DebounceConfigReload();
            _configWatcher.Created += (_, _) => DebounceConfigReload();
            _configWatcher.Renamed += (_, _) => DebounceConfigReload();
            logger.LogInformation("Vigilando la boveda de config: {Path}",
                Path.Combine(AgentVault.Dir, DpapiConfigStore.FileName));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "No se pudo vigilar la boveda; la recarga automatica al escribir la config no estara disponible (se recoge en el reintento).");
        }
    }

    private void DebounceConfigReload()
    {
        lock (_debounceGate)
        {
            _configDebounce?.Dispose();
            _configDebounce = new System.Threading.Timer(_ =>
            {
                logger.LogInformation("La boveda de config cambio en disco: se rearma el canal.");
                try { _configChanged.Release(); } catch (SemaphoreFullException) { /* ya hay una senal pendiente */ }
            }, null, dueTime: 800, period: Timeout.Infinite);
        }
    }

    /// <summary>
    /// Vigila las capacidades de la boveda (allow-lists + consentimiento). A diferencia del watcher de
    /// config, aqui NO se rearma el hub (la identidad no cambio): solo se reemite el estado para que la
    /// colmena refleje la lista/consentimiento recien guardados por UAC y el sub-agente Navegador reciba
    /// la politica nueva. Best-effort: si no se puede vigilar, la colmena lo recoge al reconectar.
    /// </summary>
    private void SetupCapabilityWatcher()
    {
        try
        {
            Directory.CreateDirectory(AgentVault.Dir);
            _capsWatcher = new FileSystemWatcher(AgentVault.Dir)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.Size | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };
            void OnCaps(object? _, FileSystemEventArgs e)
            {
                var name = e.Name ?? string.Empty;
                if (name.Equals("browser-allow.dat", StringComparison.OrdinalIgnoreCase)
                 || name.Equals("file-allow.dat", StringComparison.OrdinalIgnoreCase)
                 || name.Equals("consent.dat", StringComparison.OrdinalIgnoreCase))
                {
                    DebounceCapabilityRebroadcast();
                }
            }
            _capsWatcher.Changed += OnCaps;
            _capsWatcher.Created += OnCaps;
            _capsWatcher.Renamed += OnCaps;
            logger.LogInformation("Vigilando capacidades en la boveda (allow-lists + consentimiento): {Dir}", AgentVault.Dir);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "No se pudo vigilar las capacidades; la colmena reflejara los cambios al reconectar (no en vivo).");
        }
    }

    private void DebounceCapabilityRebroadcast()
    {
        lock (_debounceGate)
        {
            _capsDebounce?.Dispose();
            _capsDebounce = new System.Threading.Timer(async _ =>
            {
                try
                {
                    logger.LogInformation("Una capacidad de la boveda cambio en disco: se reemite el estado a la colmena.");
                    if (_ipc is not null) { await _ipc.BroadcastStateAsync(); }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "No se pudo reemitir el estado tras el cambio de capacidad.");
                }
            }, null, dueTime: 800, period: Timeout.Infinite);
        }
    }

    private async Task DisposeHiveAsync()
    {
        if (_hive is null) { return; }
        try { await _hive.DisposeAsync(); } catch { /* best-effort */ }
        _hive = null;
    }
}
