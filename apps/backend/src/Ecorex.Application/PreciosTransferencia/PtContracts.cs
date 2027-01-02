using System.Text.RegularExpressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Resultado de una operacion: Mensaje es el texto para el usuario, tanto si paso como si no.</summary>
public sealed record PtResult(bool Ok, string Mensaje)
{
    public static PtResult Bien(string mensaje) => new(true, PtTexto.UnPunto(mensaje));
    public static PtResult Mal(string mensaje) => new(false, PtTexto.UnPunto(mensaje));
}

public static partial class PtTexto
{
    /// <summary>Quita el punto sobrante cuando lo que escribio la persona ya termina en punto. Los puntos suspensivos se respetan.</summary>
    public static string UnPunto(string s) => DosPuntos().Replace(s, ".");

    [GeneratedRegex(@"(?<!\.)\.\.(?!\.)")]
    private static partial Regex DosPuntos();
}

/// <summary>Quien esta trabajando y con que rol de PT (null = no pertenece al equipo de PT).</summary>
public sealed record PtYoDto(Guid UserId, string Nombre, PtRol? Rol, bool PuedeAsignarRoles);

public sealed record PtMiembroDto(Guid TenantUserId, string Nombre, string Email, PtRol? Rol);

public sealed record PtCifraDto(string Clave, string Etiqueta, string Valor, string Fuente, bool EsTexto);

public sealed record PtFuenteDto(PtBloque Bloque, string Nombre, string Fuente, DateOnly? ConsultadaEl);

public sealed record PtCambioDto(string Texto, string Por, DateTimeOffset Fecha);

public sealed record PtReaperturaDto(PtReaperturaEstado Estado, string Motivo, string? FuenteCambio, string PedidaPor, DateTimeOffset PedidaEn, DateTimeOffset? ImpactoVistoEn);

public sealed record PtVencimientoDto(int Digito, DateOnly? Fecha);

public sealed record PtAnioDto(
    int AnioGravable, long Version, PtParametroEstado Estado,
    IReadOnlyList<PtCifraDto> Cifras,
    IReadOnlyList<PtFuenteDto> Fuentes,
    IReadOnlyList<DateOnly> Festivos,
    IReadOnlyList<string> Jurisdicciones,
    IReadOnlyDictionary<string, decimal> Tarifas,
    bool TarifasSinFuente,
    string Recordatorios,
    string? EditadoPor, string? AprobadoPor, DateTimeOffset? AprobadoEn,
    IReadOnlyList<PtCambioDto> Cambios,
    PtReaperturaDto? Reapertura,
    IReadOnlyList<PtVencimientoDto> Vencimientos, DateOnly? VencimientoCbc)
{
    public PtCriterio Criterio { get; init; }
    /// <summary>UVT del ano anterior; null si no se conoce. Si sale de los parametros de ese ano, aqui no se escribe.</summary>
    public decimal? UvtAnterior { get; init; }
    public bool UvtAnteriorDeSuAnio { get; init; }
    public bool MoverSoloMismoCliente { get; init; }
    public string TiposArchivo { get; init; } = PtTiposArchivo.Base;
    /// <summary>Las participaciones que no suman 100 % impiden enviar el formulario.</summary>
    public bool SumaExigida { get; init; }
    /// <summary>Formularios que no se pueden marcar No aplica.</summary>
    public IReadOnlyList<PtForm> FormulariosFijos { get; init; } = PtFormFijos.Base;
    public bool Total1125PorPais { get; init; }
    public string? CodigosPais { get; init; }
    public PtOpcionesAnalisis Analisis { get; init; } = new();
    public PtOpcionesDocumento Documento { get; init; } = new();
    public PtOpcionesIa Ia { get; init; } = new();
    public PtOpcionesManejo Manejo { get; init; } = new();
    public PtOpcionesOtras Otras { get; init; } = new();
    public PtOpcionesEmision Emision { get; init; } = new();
    public PtOpcionesDespues Despues { get; init; } = new();
    public int AnioFestivos => AnioGravable + 1;
    public bool Editable => Estado == PtParametroEstado.Borrador;
    public IEnumerable<string> BloquesSinFecha => Fuentes.Where(f => f.ConsultadaEl is null).Select(f => f.Nombre);
}

/// <summary>Efecto de los parametros sobre los encargos del ano. Los encargos llegan con el modulo de la firma.</summary>
public sealed record PtImpactoItemDto(string Encargo, bool Presentado, IReadOnlyList<string> Gana, IReadOnlyList<string> Pierde, DateOnly? VenceAntes, DateOnly? VenceDespues)
{
    public PtEncargoEstado Estado { get; init; }
    /// <summary>Opcion de sujecion nueva que este encargo no toma solo: la aplica el gerente.</summary>
    public IReadOnlyList<string> PorAplicar { get; init; } = [];
}

public sealed record PtImpactoDto(int AnioGravable, IReadOnlyList<PtImpactoItemDto> Encargos);
