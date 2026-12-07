using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Nota de un CEREBRO DIGITAL (ADR-0183; desde ADR-0200 cuelga de <see cref="Brain"/>, no de la maqueta): texto markdown al estilo Obsidian que se enlaza con
/// otras notas (<c>[[Titulo]]</c>), con pantallas de la maqueta (<c>[[pantalla.html]]</c>) y con solicitudes
/// (<c>[[T00046]]</c>). Los enlaces se derivan del cuerpo al guardar (<see cref="MockupNoteLink"/>).
/// Tenant-scoped + soft-delete (archivar) + concurrencia optimista.
/// </summary>
public sealed class MockupNote : TenantEntity, ISoftDeletable, IVersioned
{
    public Guid BrainId { get; set; }

    public Brain? Brain { get; set; }

    /// <summary>Titulo visible (max 200). Unico por cerebro entre las notas activas (sin distinguir mayusculas).</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Titulo normalizado (minusculas, espacios colapsados): la llave con la que se resuelven los enlaces.</summary>
    public string TitleKey { get; set; } = string.Empty;

    /// <summary>Cuerpo en markdown (texto largo).</summary>
    public string Body { get; set; } = string.Empty;

    /// <summary>Usuario del tenant que creo la nota (puede archivarla ademas de Owner/Admin).</summary>
    public Guid? AuthorTenantUserId { get; set; }

    public string? AuthorName { get; set; }

    public string? UpdatedByName { get; set; }

    /// <summary>Ruta del .md de origen cuando la nota llego importando un vault de Obsidian.</summary>
    public string? ImportedFrom { get; set; }

    /// <summary>
    /// Carpeta de la nota como ruta estilo Obsidian ("Requerimiento/Capa 1"); null = raiz del cerebro (v0.16.450).
    /// Cada carpeta usada existe tambien como <see cref="BrainFolder"/> (asi no se pierden las vacias). El titulo sigue
    /// siendo unico en todo el cerebro: los [[enlaces]] se resuelven por titulo, no por ruta (igual que Obsidian).
    /// </summary>
    public string? Folder { get; set; }

    public bool IsDeleted { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public Guid? DeletedByTenantUserId { get; set; }

    public long Version { get; set; }
}

/// <summary>
/// Carpeta de un cerebro (v0.16.450): organiza las notas y los adjuntos como el arbol de un vault de Obsidian. La ruta
/// completa vive en <see cref="Path"/> ("A/B/C") y cada ancestro tiene su propia fila. El Id es estable al renombrar o
/// mover la carpeta: los adjuntos del gestor de archivos la referencian por Id (Ref2). Es metadato de organizacion, no
/// un agregado: solo se borra vacia (sin notas activas ni adjuntos) y el borrado queda auditado.
/// </summary>
public sealed class BrainFolder : TenantEntity
{
    public Guid BrainId { get; set; }

    /// <summary>Ruta completa con '/' (max 400), sin barras al inicio ni al final.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Ruta normalizada (minusculas): unica por cerebro.</summary>
    public string PathKey { get; set; } = string.Empty;
}

/// <summary>
/// Enlace DERIVADO de una nota (ADR-0183): se reescribe en la misma transaccion en que se guarda la nota. Permite los
/// backlinks ("enlazan aqui") y el grafo con una sola consulta. Los enlaces a notas se resuelven por
/// <see cref="TargetKey"/> = <see cref="MockupNote.TitleKey"/>, asi un enlace a una nota que aun no existe ("fantasma")
/// queda resuelto solo cuando se crea.
/// </summary>
public sealed class MockupNoteLink : TenantEntity
{
    public Guid BrainId { get; set; }

    public Guid FromNoteId { get; set; }

    public MockupNote? FromNote { get; set; }

    /// <summary>note | page | task | tag (ver MockupBrainLinkKinds).</summary>
    public string TargetKind { get; set; } = string.Empty;

    /// <summary>Titulo normalizado, archivo .html, numero de tarjeta (T00046) o etiqueta, segun el tipo.</summary>
    public string TargetKey { get; set; } = string.Empty;

    /// <summary>Texto como se escribio (para mostrar el nodo fantasma con su titulo original).</summary>
    public string? Label { get; set; }
}
