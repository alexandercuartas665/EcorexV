using System.Text.Json.Nodes;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Tope por archivo adjunto. Se cambia en la configuracion (PreciosTransferencia:MaxArchivoMb).</summary>
public sealed record PtArchivosOpciones(int MaxMb = 250)
{
    public long MaxBytes => MaxMb * 1024L * 1024L;
}

/// <summary>Quien mira: alguien de la firma o una persona del cliente con su acceso.</summary>
public sealed record PtQuienDto(string Nombre, PtRol? Rol, PtAccesoRol? Acceso, bool EsSocioDelEncargo)
{
    public bool EsCliente => Acceso is not null;
    /// <summary>Observa, devuelve, acepta y decide brechas.</summary>
    public bool Revisa => Rol is PtRol.Documentador or PtRol.Gerente or PtRol.Socio;
    public bool Gestiona => Rol is PtRol.Gerente or PtRol.Socio;
}

/// <summary>Pedido del cliente de reabrir un formulario aceptado. Sin <paramref name="Respuesta"/>, el gerente no lo ha atendido.</summary>
public sealed record PtPedidoDto(string Por, DateTimeOffset En, string Motivo, string? Respuesta);

public sealed record PtFormItemDto(PtForm Clave, string Codigo, string Titulo, string Descripcion, bool Propuesta, PtFormEstado Estado, string? MotivoNoAplica, int Avance,
    int Brechas, bool SinLoObligatorio, string? Devolucion, DateOnly? Limite, int DiasAtraso, bool Asignado, long Version)
{
    /// <summary>Quien mira puede abrirlo. Un colaborador ve los demas formularios, pero cerrados.</summary>
    public bool Abre { get; init; } = true;
    /// <summary>Ultimo cambio del cliente.</summary>
    public DateTimeOffset? GuardadoEn { get; init; }
    /// <summary>Para la firma, con un borrador en curso: numero de la version que ve, 0 si nunca se envio. Null si no hay borrador.</summary>
    public int? NumeroConocida { get; init; }
    /// <summary>Para la firma: por que no se puede marcar No aplica; null si se puede.</summary>
    public string? Fijo { get; init; }
    public PtPedidoDto? Pedido { get; init; }
    /// <summary>Quien mira puede pedir que la firma lo reabra.</summary>
    public bool PuedePedir { get; init; }
    /// <summary>Esta en manos del cliente.</summary>
    public bool Falta => Estado is PtFormEstado.Pendiente or PtFormEstado.EnDiligenciamiento or PtFormEstado.Devuelto;
}

public sealed record PtBrechaDto(PtForm Clave, string Campo, string Etiqueta, PtBrechaEstado Estado, string Motivo, string Por, string? DecididaPor, string? MotivoDecision);

public sealed record PtDecisionDto(PtCompuertaAccion Accion, string Por, DateTimeOffset Fecha, string? Nota);

public sealed record PtArrDto(bool Aprobada, bool Reaprobar, string? Bloqueo, bool PuedeAprobar, bool PuedeRevertir, IReadOnlyList<PtBrechaDto> Brechas,
    IReadOnlyList<string> NoAplican, IReadOnlyList<PtDecisionDto> Historial, int TareasAbiertas)
{
    /// <summary>Lo que impide aprobarla hoy; null si el socio ya puede decidir.</summary>
    public string? Falta { get; init; }
    public PtDecisionDto? Ultima => Historial.Count == 0 ? null : Historial[^1];
}

public sealed record PtInsumosDto(Guid EncargoId, string Codigo, string Cliente, int AnioGravable, long Version, PtEncargoEstado Estado, PtQuienDto Quien,
    DateOnly? Limite, IReadOnlyList<PtFormItemDto> Formularios, PtArrDto Arr)
{
    /// <summary>Todos los archivos del encargo que puede ver quien mira, con cada version.</summary>
    public IReadOnlyList<PtExpedienteDto> Expediente { get; init; } = [];
}

/// <summary>Una linea del expediente. <paramref name="Movido"/>: ya no es de este encargo, pero queda el registro.</summary>
public sealed record PtExpedienteDto(PtArchivoDto Archivo, PtForm? Formulario, string? Campo, string? Movido, string? Recibido, bool PuedeMover)
{
    /// <summary>La version anterior existe, pero el cliente la cambio antes de enviarla.</summary>
    public bool SaltaVersiones { get; init; }
}

public sealed record PtDestinoDto(Guid EncargoId, string Codigo, string Cliente);

public sealed record PtObservacionDto(Guid Id, string Campo, PtObservacionEstado Estado, string Texto, string Por, DateTimeOffset Fecha, string? Respuesta, string? RespondidaPor, bool SinCambio);

public sealed record PtArchivoDto(Guid Id, string Referencia, int VersionArchivo, string Nombre, long Bytes, string Sha256, string Por, DateTimeOffset Fecha)
{
    /// <summary>Ruta propia, por el id del registro: comprueba el acceso al encargo en cada descarga.</summary>
    public string Url => $"/pt-portal/archivo/{Id}";
    /// <summary>Hallazgos de la revision del Excel. Al cliente le llega solo el aviso sin nombres.</summary>
    public IReadOnlyList<string> Alertas { get; init; } = [];
    public string Tamano => Bytes >= 1024 * 1024 ? $"{Bytes / 1024m / 1024m:0.0} MB" : $"{Math.Max(1, Bytes / 1024)} KB";
}

public sealed record PtFormVersionDto(Guid Id, int Numero, PtVersionMotivo Motivo, string Por, DateTimeOffset Fecha, string? Nota);

/// <summary>Un formulario abierto. <see cref="Editables"/> vacio = solo lectura para quien mira.</summary>
public sealed record PtFormularioDto(Guid EncargoId, string EncargoCodigo, PtFormItemDto Item, PtFormDef Def, PtQuienDto Quien, JsonObject Datos,
    IReadOnlySet<string> Editables, IReadOnlyDictionary<string, string> Errores, IReadOnlyDictionary<string, string> Avisos,
    IReadOnlyDictionary<string, PtBrechaDto> Brechas, IReadOnlyDictionary<string, PtObservacionDto> Observaciones, IReadOnlyDictionary<string, PtArchivoDto> Archivos,
    IReadOnlyDictionary<string, string> Calculos, IReadOnlyDictionary<string, string> Diferencias, IReadOnlyList<string>? SoloEstos, IReadOnlyList<string>? Cambios,
    IReadOnlyList<PtFormVersionDto> Versiones, DateTimeOffset? GuardadoEn, string? EnviadoPor, DateTimeOffset? EnviadoEn, int MaxMb)
{
    public bool Escribe => Editables.Count > 0;
    public PtControl Control { get; init; } = PtControl.Base;
    /// <summary>Para la firma: lo que el archivo de la matriz trae distinto del formulario enviado.</summary>
    public IReadOnlyList<PtMatAparte> Aparte { get; init; } = [];
    /// <summary>Extensiones que se pueden cargar.</summary>
    public IReadOnlyList<string> Tipos { get; init; } = [];
}

/// <summary>Lo que trae la plantilla de la matriz, antes de confirmar. Con <paramref name="Error"/> no se puede cargar.</summary>
public sealed record PtMatResumenDto(string? Error, IReadOnlyList<string> Errores, int Vinculados, IReadOnlyList<PtMatOperacion> Operaciones, decimal Ingresos, decimal Egresos,
    IReadOnlyList<string> Diferencias, IReadOnlyList<PtMatAlerta> Alertas, IReadOnlyList<string> Hojas)
{
    /// <summary>Lo que el archivo trae distinto en campos que la firma no devolvio: no entra.</summary>
    public IReadOnlyList<PtMatAparte> NoCambian { get; init; } = [];
    public static PtMatResumenDto Mal(string error, IReadOnlyList<string>? errores = null) => new(error, errores ?? [], 0, [], 0, 0, [], [], []);
}

/// <summary>Resultado de guardar: con <see cref="Version"/> se hace el siguiente cambio.</summary>
public sealed record PtGuardado(bool Ok, string Mensaje, long Version);

/// <summary>Formularios de captura, su revision y la compuerta C-ARR (ADR-0269).</summary>
/// <param name="Ruta">Null si no se pudo.</param>
public sealed record PtEnlaceDto(string? Ruta, string Mensaje);

public partial interface IPtFormulariosService
{
    Task<PtInsumosDto?> InsumosAsync(Guid encargoId, CancellationToken ct = default);
    Task<PtFormularioDto?> AbrirAsync(Guid encargoId, PtForm k, CancellationToken ct = default);
    /// <summary>Respuestas de una version guardada, con el mismo formato de <see cref="PtFormularioDto.Datos"/>. Solo la firma.</summary>
    Task<JsonObject?> VersionAsync(Guid versionId, CancellationToken ct = default);
    /// <summary>Abre un archivo del modulo si quien esta en sesion puede verlo; si no, null, igual que si no existiera, y el intento queda en la bitacora.</summary>
    Task<FileStorageStream?> ArchivoAsync(Guid archivoId, string? ip = null, CancellationToken ct = default);
    /// <summary>Encargos activos a los que se podria mover un archivo. Vacio si no es gerente ni socio.</summary>
    Task<IReadOnlyList<PtDestinoDto>> DestinosAsync(Guid encargoId, CancellationToken ct = default);
    Task<PtResult> MoverArchivoAsync(Guid archivoId, Guid destinoId, CancellationToken ct = default);
    /// <summary>Encargos que ve la persona del cliente que esta en sesion.</summary>
    Task<IReadOnlyList<PtInsumosDto>> MisEncargosAsync(CancellationToken ct = default);

    /// <summary>Todo lo que muestra el portal a la persona del cliente que esta en sesion.</summary>
    Task<PtPortalDto> PortalAsync(CancellationToken ct = default);
    /// <summary>Deja en la bitacora que la persona abrio sus entregables, una vez al dia por encargo.</summary>
    Task RegistrarVistaAsync(CancellationToken ct = default);
    /// <summary>Enlace personal de 15 minutos (RN-PT-97).</summary>
    Task<PtEnlaceDto> EnlazarAsync(Guid entregableId, CancellationToken ct = default);
    /// <summary>Null si el enlace vencio, es de otra persona o el acceso ya no vale.</summary>
    Task<FileStorageStream?> DescargarAsync(Guid enlaceId, string? ip, CancellationToken ct = default);
    Task<PtResult> VerAjusteAsync(Guid encargoId, CancellationToken ct = default);
    Task<PtResult> CargarAcuseAsync(Guid encargoId, PtObligacion o, PtAcuseNuevo a, string nombre, Stream contenido, CancellationToken ct = default);
    /// <summary>Marca como leido un aviso del portal, o todos.</summary>
    Task MarcarLeidosAsync(Guid? avisoId, CancellationToken ct = default);

    // Personas del cliente (RN-PT-98)
    /// <summary>Quien entra a los datos de este encargo. Lo ven la firma y el administrador del cliente.</summary>
    Task<IReadOnlyList<PtAccesoDto>> AccesosAsync(Guid encargoId, CancellationToken ct = default);
    /// <summary>Invita el administrador del cliente; la firma no.</summary>
    Task<PtResult> InvitarAsync(Guid encargoId, PtInvitar datos, CancellationToken ct = default);
    Task<PtResult> RenovarAccesoAsync(Guid accesoId, DateOnly? hasta, CancellationToken ct = default);
    /// <summary>Anula una invitacion o quita el acceso a este encargo. Solo el administrador del cliente, y nunca a otro administrador.</summary>
    Task<PtResult> QuitarAccesoAsync(Guid encargoId, Guid id, bool invitada, CancellationToken ct = default);
    /// <summary>Cambia los formularios de este encargo que puede diligenciar una persona invitada o con acceso.</summary>
    Task<PtResult> CambiarSeccionesAsync(Guid encargoId, Guid id, bool invitada, IReadOnlyCollection<PtForm> formularios, CancellationToken ct = default);
    /// <summary>Retira a un administrador del cliente. Nunca al ultimo.</summary>
    Task<PtResult> RevocarAdministradorAsync(Guid encargoId, Guid accesoId, string? motivo, CancellationToken ct = default);
    Task<PtResult> TransferirAdministradorAsync(Guid encargoId, Guid deId, Guid aId, string? motivo, CancellationToken ct = default);

    // Cliente
    Task<PtGuardado> GuardarAsync(Guid encargoId, PtForm k, long version, string campo, JsonNode? valor, CancellationToken ct = default);
    Task<PtGuardado> AdjuntarAsync(Guid encargoId, PtForm k, long version, string campo, string nombre, Stream contenido, CancellationToken ct = default);
    /// <summary>Plantilla Excel de la matriz con lo que hoy tiene el encargo; null si la persona no puede verla.</summary>
    Task<FileStorageStream?> PlantillaAsync(Guid encargoId, CancellationToken ct = default);
    /// <summary>Lee la plantilla diligenciada y dice que cambiaria. No guarda nada.</summary>
    Task<PtMatResumenDto> LeerMatrizAsync(Guid encargoId, long version, byte[] archivo, CancellationToken ct = default);
    /// <summary>Guarda el archivo en el expediente y pone sus filas como matriz del encargo.</summary>
    Task<PtGuardado> ConfirmarMatrizAsync(Guid encargoId, long version, string nombre, byte[] archivo, CancellationToken ct = default);
    Task<PtGuardado> QuitarAdjuntoAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct = default);
    Task<PtGuardado> DeclararBrechaAsync(Guid encargoId, PtForm k, long version, string campo, string? motivo, CancellationToken ct = default);
    Task<PtGuardado> ResponderAsync(Guid encargoId, PtForm k, long version, string campo, string? respuesta, CancellationToken ct = default);
    Task<PtResult> EnviarAsync(Guid encargoId, PtForm k, long version, bool veraz, CancellationToken ct = default);

    // Firma
    Task<PtResult> ObservarAsync(Guid encargoId, PtForm k, long version, string campo, string? texto, CancellationToken ct = default);
    Task<PtResult> CerrarObservacionAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct = default);
    Task<PtResult> ReabrirObservacionAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct = default);
    Task<PtResult> DecidirBrechaAsync(Guid encargoId, PtForm k, long version, string campo, bool admite, string? motivo, CancellationToken ct = default);
    Task<PtResult> DevolverAsync(Guid encargoId, PtForm k, long version, string? observacion, CancellationToken ct = default);
    Task<PtResult> AceptarAsync(Guid encargoId, PtForm k, long version, CancellationToken ct = default);
    Task<PtResult> NoAplicaAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default);
    Task<PtResult> ReactivarAsync(Guid encargoId, PtForm k, long version, CancellationToken ct = default);
    /// <summary>El administrador del cliente pide reabrir un formulario aceptado (RN-PT-104). Lo decide el gerente.</summary>
    Task<PtGuardado> PedirReaperturaAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default);
    Task<PtResult> NegarReaperturaAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default);
    Task<PtResult> ReabrirAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default);

    /// <param name="conBrechas">El socio ya vio las brechas admitidas y decide seguir con ellas.</param>
    Task<PtResult> AprobarArrAsync(Guid encargoId, long version, bool conBrechas, CancellationToken ct = default);
    Task<PtResult> RevertirArrAsync(Guid encargoId, long version, string? motivo, CancellationToken ct = default);
}

public static class PtFormTextos
{
    public static string Estado(PtFormEstado e) => e switch
    {
        PtFormEstado.EnDiligenciamiento => "En diligenciamiento",
        PtFormEstado.NoAplica => "No aplica",
        _ => e.ToString(),
    };

    /// <summary>Linea bajo el nombre de un archivo. La referencia del expediente y la huella son de la firma: al cliente no le dicen nada.</summary>
    public static string Archivo(PtArchivoDto a, string fecha, bool cliente)
        => cliente ? $"Versi\u00f3n {a.VersionArchivo} \u00b7 {a.Tamano} \u00b7 {fecha}" : $"{a.Referencia} \u00b7 v{a.VersionArchivo} \u00b7 {a.Tamano} \u00b7 SHA-256 {a.Sha256[..8]}\u2026";

    public static string Acceso(PtAccesoRol r) => r switch
    {
        PtAccesoRol.Administrador => "Administrador del cliente",
        PtAccesoRol.Colaborador => "Colaborador del cliente",
        PtAccesoRol.Lector => "Lector del cliente",
        _ => "Invitado externo",
    };
}
