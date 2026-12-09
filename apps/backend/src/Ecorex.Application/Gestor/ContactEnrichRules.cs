using System.Globalization;
using System.Text;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Gestor;

/// <summary>Canal con que se registran los runs del paso Completar datos (ADR-0230).</summary>
public static class ContactEnrichChannel
{
    public const string Name = "colmena";
}

/// <summary>
/// Reglas PURAS del paso "Completar datos" (ADR-0230), sin BD ni red, para poder probarlas solas:
/// a quien se le busca (solo EMPRESAS a las que les falta lo pedido), cuantos se encolan por ventana y si la
/// ficha que encontro la Colmena corresponde de verdad al tercero (evita escribir el telefono de otra empresa,
/// porque el dato se escribe DIRECTO, sin bandeja de revision).
/// </summary>
public static class ContactEnrichRules
{
    /// <summary>Empresas por paquete si el horario no fija PackageSize. Cada una es 1-3 min de Colmena.</summary>
    public const int DefaultBatch = 10;

    /// <summary>Tope duro por paquete aunque el horario pida mas (la cola se procesa de a uno).</summary>
    public const int HardBatch = 50;

    /// <summary>Tamano del paquete: PackageSize del horario (hasta <see cref="HardBatch"/>) o el default.</summary>
    public static int PackageCap(int? packageSize)
        => packageSize is int ps && ps > 0 ? Math.Min(ps, HardBatch) : DefaultBatch;

    /// <summary>Espacio en la cola: el paquete menos lo que sigue en cola.</summary>
    public static int BatchSize(int? packageSize, int alreadyQueued)
        => Math.Max(0, PackageCap(packageSize) - Math.Max(0, alreadyQueued));

    /// <summary>
    /// Cuantas empresas NUEVAS se pueden encolar ahora en una ventana. Sin "Repetir cada" el paquete es el tope del
    /// DIA: una vez encolado no se rellena, aunque la cola se vacie. Con "Repetir cada" N minutos se encola otro
    /// paquete cuando pasaron N minutos desde el anterior (el desfase se mide al ENCOLAR, no al procesar).
    /// </summary>
    public static int NewRoom(int? packageSize, int? repeatEvery, int queued, int enqueuedToday,
        DateTimeOffset? lastEnqueuedUtc, DateTimeOffset nowUtc)
    {
        var room = BatchSize(packageSize, queued);
        if (repeatEvery is int every && every > 0)
        {
            return lastEnqueuedUtc is DateTimeOffset last && nowUtc - last < TimeSpan.FromMinutes(every) ? 0 : room;
        }
        return Math.Min(room, Math.Max(0, PackageCap(packageSize) - Math.Max(0, enqueuedToday)));
    }

    /// <summary>Estado de un run del canal colmena en palabras del usuario (aqui no se "envia" nada).</summary>
    public static string StatusLabel(ContactWorkflowRunStatus status) => status switch
    {
        ContactWorkflowRunStatus.Sent => "Encontrado",
        ContactWorkflowRunStatus.NoData => "Sin datos",
        ContactWorkflowRunStatus.Processing => "Buscando",
        ContactWorkflowRunStatus.Failed => "Fallo",
        ContactWorkflowRunStatus.Skipped => "Omitido",
        _ => "En cola"
    };

    /// <summary>True si el tercero es una EMPRESA y le falta alguno de los datos que el paso busca.</summary>
    public static bool NeedsData(bool esEmpresa, string? telefono, string? email, ContactWorkflowEnrichParams p)
        => esEmpresa
           && ((p.Telefono && string.IsNullOrWhiteSpace(telefono))
               || (p.Correo && string.IsNullOrWhiteSpace(email)));

    private static readonly HashSet<string> Stop = new(StringComparer.Ordinal)
    {
        "sas", "sa", "s", "a", "ltda", "limitada", "cia", "y", "e", "de", "del", "la", "las", "el", "los",
        "the", "inc", "co", "ltd", "llc", "group", "grupo", "sede", "bogota", "colombia", "en", "and", "&"
    };

    /// <summary>Palabras significativas de un nombre: minusculas, sin tildes, sin signos y sin relleno
    /// ("S.A.S", "Ltda", "de", "la"...).</summary>
    public static IReadOnlyList<string> Tokens(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) { return Array.Empty<string>(); }
        var norm = name.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(norm.Length);
        foreach (var c in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) { continue; }
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ');
        }
        // "s.a.s" queda "s a s": se descarta como relleno letra por letra.
        return sb.ToString()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(t => !Stop.Contains(t))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// La ficha de Maps corresponde al tercero si comparten al menos la mitad de las palabras significativas del
    /// nombre del tercero (o todas, si tiene una sola). Sin nombre de ficha no se puede confirmar: false.
    /// </summary>
    public static bool NameMatches(string terceroNombre, string? fichaNombre)
    {
        var a = Tokens(terceroNombre);
        var b = Tokens(fichaNombre);
        if (a.Count == 0 || b.Count == 0) { return false; }
        var setB = b.ToHashSet(StringComparer.Ordinal);
        var common = a.Count(setB.Contains);
        if (a.Count == 1) { return common == 1; }
        return common * 2 >= a.Count;
    }
}
