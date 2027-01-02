using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Lo que ve en el portal una persona del cliente. Las fechas y los dias ya vienen calculados.</summary>
public sealed record PtPortalDto(string Nombre, DateOnly Hoy, IReadOnlyList<PtPortalEncargoDto> Encargos, IReadOnlyList<PtPortalAvisoDto> Avisos, IReadOnlySet<DateOnly> Festivos)
{
    public IEnumerable<PtPortalEncargoDto> EnCurso => Encargos.Where(e => !e.Cerrado);
    public IEnumerable<PtPortalEncargoDto> Anteriores => Encargos.Where(e => e.Cerrado);
    /// <summary>Hay encargos de mas de una empresa del grupo.</summary>
    public bool VariasEmpresas => Encargos.Select(e => e.Insumos.Cliente).Distinct().Count() > 1;
    /// <summary>El invitado externo no ve la pestana de entregables.</summary>
    public bool ConEntregables => Encargos.Any(e => e.VeEntregables);
    public IReadOnlyList<PtPortalEventoDto> Eventos { get; init; } = [];
}

/// <param name="Solicitud">Dia en que la firma empieza a pedir la informacion.</param>
/// <param name="MotivoLimite">Por que se movio la fecha limite; null si sigue la primera.</param>
public sealed record PtPortalEncargoDto(PtInsumosDto Insumos, PtAccesoRol Rol, DateOnly? AccesoHasta, IReadOnlyList<PtPortalObligacionDto> Obligaciones, DateOnly? Solicitud, string? MotivoLimite)
{
    /// <summary>Un encargo entregado sigue en curso hasta que la empresa presente lo que recibio.</summary>
    public bool Cerrado => PtEncargoTextos.SoloLectura(Insumos.Estado) && (Insumos.Estado != PtEncargoEstado.Entregado || Publicaciones.Count == 0 || Presentado);
    public bool VeEntregables => Rol != PtAccesoRol.Externo;
    /// <summary>Versiones publicadas, de la mas nueva a la mas vieja. Vacia para el invitado externo.</summary>
    public IReadOnlyList<PtPublicacionDto> Publicaciones { get; init; } = [];
    public IReadOnlyList<PtObligacionAcuseDto> Acuses { get; init; } = [];
    public bool CargaAcuses { get; init; }
    public bool Presentado => Obligaciones.Count > 0 && Obligaciones.All(o => o.Lista);
    public PtDerivado? Derivado { get; init; }
    public string Titulo => $"A\u00f1o gravable {Insumos.AnioGravable}{(Derivado switch { PtDerivado.Correccion => ", correcci\u00f3n", PtDerivado.Requerimiento => ", respuesta a un requerimiento", _ => "" })}";
    /// <summary>La primera obligacion sin presentar.</summary>
    public PtPortalObligacionDto? Proxima => Obligaciones.Where(o => !o.Lista).MinBy(o => o.Vence);
}

public sealed record PtPortalObligacionDto(PtObligacion Obligacion, string Nombre, DateOnly Vence, int DiasHabiles, bool Lista, string Estado);

public sealed record PtPortalAvisoDto(Guid Id, string Titulo, string Texto, DateTimeOffset Fecha, bool Leido, Guid EncargoId, PtForm? Formulario);

public enum PtPortalTono { Azul, Verde, Rojo, Ambar }

public sealed record PtPortalEventoDto(DateOnly Fecha, string Texto, string Estado, PtPortalTono Tono, Guid EncargoId);

/// <summary>Una persona del cliente, con acceso o invitada.</summary>
public sealed record PtAccesoDto(Guid Id, bool Invitada, string Nombre, string Correo, PtAccesoRol Rol, IReadOnlyList<PtForm> Formularios, DateOnly? VenceEl, bool Vencido, DateTimeOffset? InvitadaEn);

/// <summary>Lo que escribe el administrador del cliente al invitar.</summary>
public sealed record PtInvitar(string? Nombre, string? Correo, bool Externo, DateOnly? Hasta, IReadOnlyCollection<PtForm> Formularios);
