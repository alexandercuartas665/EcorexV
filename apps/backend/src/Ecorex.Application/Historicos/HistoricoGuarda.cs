using Ecorex.Application.Common;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Historicos;

/// <summary>Un Historico se carga, no se edita fila por fila: sus registros no viven en las celdas del Contenedor (ADR-0232).</summary>
public static class HistoricoGuarda
{
    public const string Mensaje = "Esta tabla es un Hist\u00f3rico: sus registros se cargan desde Pron\u00f3sticos > Hist\u00f3ricos, no se editan uno por uno.";

    public static Task<bool> EsHistoricoAsync(IApplicationDbContext db, Guid containerId, CancellationToken ct)
        => db.DataContainers.AnyAsync(c => c.Id == containerId && c.Tipo == DataContainerTipo.Historico, ct);

    public static async Task ExigirNormalAsync(IApplicationDbContext db, Guid containerId, CancellationToken ct)
    {
        if (await EsHistoricoAsync(db, containerId, ct)) { throw new InvalidOperationException(Mensaje); }
    }
}
