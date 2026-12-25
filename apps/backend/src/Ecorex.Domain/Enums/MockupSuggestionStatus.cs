namespace Ecorex.Domain.Enums;

/// <summary>Estado de una sugerencia externa sobre una maqueta (ADR-0261). Se persiste como string.</summary>
public enum MockupSuggestionStatus
{
    /// <summary>En la bandeja: nadie del equipo la ha revisado.</summary>
    Pending = 0,

    /// <summary>Aceptada: se volvio tarjeta del tablero de la maqueta.</summary>
    Accepted = 1,

    /// <summary>Descartada por el equipo.</summary>
    Discarded = 2,
}
