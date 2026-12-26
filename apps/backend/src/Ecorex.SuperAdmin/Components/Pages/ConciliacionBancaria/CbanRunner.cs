using System.Globalization;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Domain.Entities;
using Ecorex.SuperAdmin.Auth;

namespace Ecorex.SuperAdmin.Components.Pages.ConciliacionBancaria;

/// <summary>Cada operacion de la conciliacion bancaria (ADR-0263) corre en su propio scope con el tenant del usuario, como MttoRunner.</summary>
public sealed class CbanRunner(IServiceScopeFactory scopes, Guid tenantId, Guid userId)
{
    public async Task<T> Run<T>(Func<IConciliacionBancariaService, Task<T>> f)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await f(scope.ServiceProvider.GetRequiredService<IConciliacionBancariaService>());
    }

    public async Task<T> Cfg<T>(Func<ICbanConfigService, Task<T>> f)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await f(scope.ServiceProvider.GetRequiredService<ICbanConfigService>());
    }

    public async Task<T> Tareas<T>(Func<ICbanTareasService, Task<T>> f)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await f(scope.ServiceProvider.GetRequiredService<ICbanTareasService>());
    }

    public async Task<T> Pdf<T>(Func<ICbanPdfService, Task<T>> f)
    {
        using var ambient = AmbientTenantContext.Begin(tenantId, userId);
        await using var scope = scopes.CreateAsyncScope();
        return await f(scope.ServiceProvider.GetRequiredService<ICbanPdfService>());
    }
}

/// <summary>Textos y formatos de pantalla (es-CO).</summary>
public static class CbanFmt
{
    public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const long MaxBytes = 12 * 1024 * 1024;

    public static string Tono(CbanEstado e) => e switch
    {
        CbanEstado.EnProceso => "t-blue",
        CbanEstado.Devuelta => "t-rose",
        CbanEstado.EnRevision or CbanEstado.PorAprobar => "t-amber",
        CbanEstado.Aprobada => "t-violet",
        CbanEstado.Cerrada => "t-green",
        _ => "t-slate"
    };

    public static string Tono(CbanEstadoRenglon e) => e switch
    {
        CbanEstadoRenglon.SinCruzar => "t-rose",
        CbanEstadoRenglon.ConDiferencia => "t-amber",
        CbanEstadoRenglon.EnEsperaDelBanco => "t-violet",
        CbanEstadoRenglon.EnAjuste => "t-blue",
        _ => "t-green"
    };

    public static string Tono(CbanEstadoComprobante e) => e switch
    {
        CbanEstadoComprobante.Propuesto => "t-amber",
        CbanEstadoComprobante.Aprobado => "t-violet",
        CbanEstadoComprobante.Exportado => "t-blue",
        CbanEstadoComprobante.Registrado => "t-green",
        CbanEstadoComprobante.DistintoEnErp => "t-rose",
        _ => "t-slate"
    };

    public static (string Texto, string Tono) Tarea(CbanTareaDto t) => t.Archivada ? ("Archivada", "t-rose") : t.Estado switch
    {
        Domain.Enums.TaskItemStatus.Done or Domain.Enums.TaskItemStatus.Closed => ("Terminada", "t-green"),
        Domain.Enums.TaskItemStatus.InProgress => ("En curso", "t-blue"),
        Domain.Enums.TaskItemStatus.Suspended => ("En pausa", "t-slate"),
        _ => ("Por hacer", "t-amber")
    };

    public static decimal? Num(string? s) => CbanLector.Numero(s, ",");
    public static string Txt(decimal? n) => n is decimal d ? d.ToString("#,##0.##", CultureInfo.GetCultureInfo("es-CO")) : "";
    public static string Mes(DateOnly d) => CbanCatalogo.Mes(d) is var m ? char.ToUpper(m[0], CultureInfo.InvariantCulture) + m[1..] : "";

    public static async Task<(byte[]? Bytes, string? Error)> LeerAsync(Microsoft.AspNetCore.Components.Forms.IBrowserFile f)
    {
        if (f.Size > MaxBytes) { return (null, "El archivo pesa m\u00e1s de 12 MB."); }
        try
        {
            using var ms = new MemoryStream();
            await using var s = f.OpenReadStream(MaxBytes);
            await s.CopyToAsync(ms);
            return (ms.ToArray(), null);
        }
        catch (IOException) { return (null, "El archivo no termin\u00f3 de subir. Intente de nuevo."); }
    }
}
