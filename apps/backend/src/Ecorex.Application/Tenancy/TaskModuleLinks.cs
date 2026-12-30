using System.Text.Json;
using Ecorex.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>Enlace fijo de una tarea a la pantalla del modulo que la creo (ej. su encargo). Url es una ruta interna.</summary>
public sealed record TaskModuleLinkDto(string Url, string Title);

/// <summary>
/// Enlaces fijos de una tarea a un modulo. El modulo los entrega como <c>ExternalTaskLink</c> con Source
/// "modulo:{nombre}" y MetadataJson {"enlace":"/ruta-interna","titulo":"..."}. Solo se aceptan rutas de esta aplicacion:
/// el permiso de ver el destino lo valida la pantalla del modulo.
/// </summary>
public static class TaskModuleLinks
{
    public const string SourcePrefix = "modulo:";
    private const int MaxUrl = 500;
    private const int MaxTitle = 80;

    internal static async Task<IReadOnlyList<TaskModuleLinkDto>> LoadAsync(
        IApplicationDbContext db, Guid taskId, CancellationToken cancellationToken)
    {
        var rows = await db.ExternalTaskLinks.AsNoTracking()
            .Where(l => l.TaskItemId == taskId && l.Source.StartsWith(SourcePrefix))
            .OrderBy(l => l.CreatedAt)
            .Select(l => l.MetadataJson)
            .ToListAsync(cancellationToken);
        return rows.Select(Parse).OfType<TaskModuleLinkDto>().DistinctBy(l => l.Url).ToList();
    }

    /// <summary>Lee el enlace; null si falta, no es JSON valido o no es una ruta interna.</summary>
    public static TaskModuleLinkDto? Parse(string? metadataJson)
    {
        if (string.IsNullOrWhiteSpace(metadataJson)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(metadataJson);
            if (Text(doc.RootElement, "enlace") is not string url || !IsInternalRoute(url)) { return null; }
            var title = Text(doc.RootElement, "titulo") ?? "Abrir en el modulo";
            return new TaskModuleLinkDto(url, title.Length > MaxTitle ? title[..MaxTitle] : title);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // "//sitio" y "/\\sitio" los navegadores los abren como otro dominio.
    private static bool IsInternalRoute(string url)
        => url.Length is > 1 and <= MaxUrl && url[0] == '/' && url[1] != '/' && !url.Any(c => c == '\\' || char.IsControl(c));

    private static string? Text(JsonElement root, string name)
        => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(v.GetString()) ? v.GetString()!.Trim() : null;
}
