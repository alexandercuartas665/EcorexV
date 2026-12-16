using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Ecorex.Application.Common;

/// <summary>
/// Higiene del DbContext de LARGA VIDA de un circuito Blazor. Cuando un SaveChanges falla (p. ej.
/// DbUpdateConcurrencyException porque otra pantalla cambio la fila), EF deja las entidades en su estado
/// (Modified/Added/Deleted) y CADA SaveChanges posterior del circuito las reintenta y vuelve a fallar: la pestana
/// queda "envenenada" hasta F5 (caso SOLDARCO 2026-12-02: "Crear tarea" fallaba y la factura quedaba sin ligar).
/// Estas utilidades describen y desligan (Detach) esas entradas para que el circuito siga operando.
/// Sin efecto si el contexto no es un DbContext de EF (dobles de pruebas).
/// </summary>
public static class DbContextHigieneExtensions
{
    /// <summary>Entradas con cambios SIN guardar (Added/Modified/Deleted) descritas como "Tipo#PK (Estado)".</summary>
    public static IReadOnlyList<string> DescribirPendientes(this IApplicationDbContext db)
    {
        if (db is not DbContext ctx) { return Array.Empty<string>(); }
        return Pendientes(ctx).Select(Describir).ToList();
    }

    /// <summary>Desliga TODAS las entradas con cambios sin guardar y devuelve su descripcion. Usar al iniciar una
    /// operacion de negocio del circuito (no debe heredar escrituras viejas de otra operacion) o tras un fallo.</summary>
    public static IReadOnlyList<string> DescartarPendientes(this IApplicationDbContext db)
    {
        if (db is not DbContext ctx) { return Array.Empty<string>(); }
        var pendientes = Pendientes(ctx);
        var descritas = pendientes.Select(Describir).ToList();
        foreach (var e in pendientes) { e.State = EntityState.Detached; }
        return descritas;
    }

    /// <summary>Suelta TODO lo rastreado. Para trabajos por partes en un contexto propio (segundo plano): sin esto cada parte
    /// arrastra las anteriores y la carga se va poniendo lenta.</summary>
    public static void SoltarRastreo(this IApplicationDbContext db)
    {
        if (db is DbContext ctx) { ctx.ChangeTracker.Clear(); }
    }

    /// <summary>Descripcion de las entradas que hicieron fallar un SaveChanges (tipo, PK y estado).</summary>
    public static IReadOnlyList<string> DescribirFallidas(DbUpdateException ex)
        => ex.Entries.Select(Describir).ToList();

    /// <summary>"Tipo#PK (Estado)" de una entrada rastreada.</summary>
    public static string Describir(EntityEntry e)
    {
        var pk = e.Metadata.FindPrimaryKey();
        var valores = pk is null
            ? "?"
            : string.Join(",", pk.Properties.Select(p => e.Property(p.Name).CurrentValue?.ToString() ?? "null"));
        return $"{e.Metadata.ClrType.Name}#{valores} ({e.State})";
    }

    private static List<EntityEntry> Pendientes(DbContext ctx)
        => ctx.ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
}
