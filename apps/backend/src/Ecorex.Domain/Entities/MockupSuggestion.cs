using Ecorex.Domain.Common;
using Ecorex.Domain.Enums;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Sugerencia de cambio que deja un visitante ANONIMO de un enlace publico de maqueta (ADR-0262). Todo su contenido es
/// externo y sin verificar: queda en una bandeja y solo se vuelve tarjeta cuando Owner/Admin la acepta.
/// </summary>
public class MockupSuggestion : TenantEntity
{
    public Guid MockupShareLinkId { get; set; }
    public MockupShareLink? MockupShareLink { get; set; }

    public Guid MockupProjectId { get; set; }
    public MockupProject? MockupProject { get; set; }

    /// <summary>Nombre que escribio el visitante (no esta verificado).</summary>
    public string AuthorName { get; set; } = null!;

    public string Body { get; set; } = null!;

    /// <summary>Pantalla de la maqueta (ruta relativa dentro del ZIP), si se conoce.</summary>
    public string? PageFile { get; set; }

    public string? PageTitle { get; set; }

    /// <summary>Elemento senalado; null cuando el comentario es de toda la pantalla.</summary>
    public string? Selector { get; set; }

    public string? ElementTag { get; set; }

    public string? ElementText { get; set; }

    /// <summary>Tamano de la ventana del visitante, ej. "390x844".</summary>
    public string? Viewport { get; set; }

    /// <summary>Version de la maqueta que estaba viendo.</summary>
    public int? VersionNumber { get; set; }

    /// <summary>Captura en el gestor de archivos (StoredFile).</summary>
    public Guid? CaptureFileId { get; set; }

    public MockupSuggestionStatus Status { get; set; } = MockupSuggestionStatus.Pending;

    public DateTimeOffset? DecidedAt { get; set; }

    public string? DecidedByName { get; set; }

    /// <summary>Tarjeta creada al aceptarla.</summary>
    public Guid? TaskItemId { get; set; }
    public TaskItem? TaskItem { get; set; }
}
