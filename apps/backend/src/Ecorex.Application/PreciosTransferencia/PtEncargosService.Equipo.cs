using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

public enum PtSuplenciaEstado
{
    Programada = 1,
    Vigente = 2,
    Vencida = 3,
    Revocada = 4
}

/// <param name="Suplente">Quien aprueba hoy la emision en su lugar; null si nadie.</param>
public sealed record PtIntegranteDto(Guid TenantUserId, string Nombre, PtRol Rol, int SocioDe, int GerenteDe, int Documenta, string? Suplente, DateOnly? SuplenteHasta);

public sealed record PtSuplenciaDto(Guid Id, long Version, Guid DeId, string De, Guid SuplenteId, string Suplente, DateOnly Desde, DateOnly Hasta, string Motivo,
    DateTimeOffset RegistradaEn, PtSuplenciaEstado Estado);

/// <param name="MiId">Usuario de la empresa que mira la pantalla.</param>
public sealed record PtEquipoDto(IReadOnlyList<PtIntegranteDto> Personas, IReadOnlyList<PtSuplenciaDto> Suplencias, Guid? MiId);

/// <summary>Reglas de las suplencias de la aprobacion del socio (C-EMI). Calculo puro.</summary>
public static class PtSuplencias
{
    public const int MaximoDias = 60;

    public static PtSuplenciaEstado Estado(PtSuplencia s, DateOnly dia) => s.RevocadaEn is not null ? PtSuplenciaEstado.Revocada
        : dia < s.Desde ? PtSuplenciaEstado.Programada : dia > s.Hasta ? PtSuplenciaEstado.Vencida : PtSuplenciaEstado.Vigente;

    /// <summary>Null si las fechas y el motivo sirven.</summary>
    public static string? Error(DateOnly? desde, DateOnly? hasta, string? motivo, DateOnly hoy)
    {
        if (desde is not DateOnly d || hasta is not DateOnly h || motivo is null) { return "Complete suplente, fechas y motivo"; }
        if (h < d) { return "La fecha final es anterior a la inicial"; }
        if (h < hoy) { return $"La suplencia ya habr\u00eda vencido: termina antes de hoy ({hoy:dd/MM/yyyy})"; }
        return h.DayNumber - d.DayNumber > MaximoDias ? $"Una suplencia dura como m\u00e1ximo {MaximoDias} d\u00edas; registre otra al vencer" : null;
    }
}

// Equipo de la firma y suplencias del socio.
public sealed partial class PtEncargosService
{
    public async Task<PtEquipoDto> EquipoYSuplenciasAsync(CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        var miId = await MiIdAsync(yo, ct);
        var equipo = await parametros.MiembrosAsync(ct);
        var nombres = equipo.ToDictionary(m => m.TenantUserId, m => m.Nombre);
        string Nombre(Guid u) => nombres.GetValueOrDefault(u, "Usuario inactivo");
        var hoy = reloj.Hoy();
        var suplencias = (await db.PtSuplencias.AsNoTracking().OrderByDescending(s => s.Desde).ThenByDescending(s => s.RegistradaEn).ToListAsync(ct))
            .Select(s => new PtSuplenciaDto(s.Id, s.Version, s.DeId, Nombre(s.DeId), s.SuplenteId, Nombre(s.SuplenteId), s.Desde, s.Hasta, s.Motivo, s.RegistradaEn, PtSuplencias.Estado(s, hoy))).ToList();
        var asignados = await db.PtEncargos.AsNoTracking().Select(e => new { e.SocioId, e.GerenteId, e.DocumentadorId }).ToListAsync(ct);
        // Quien dejo de ser socio ya no aprueba, aunque su suplencia siga en fechas.
        var socios = equipo.Where(m => m.Rol == PtRol.Socio).Select(m => m.TenantUserId).ToHashSet();
        return new PtEquipoDto(equipo.Where(m => m.Rol is not null).Select(m =>
        {
            var s = suplencias.FirstOrDefault(x => x.DeId == m.TenantUserId && x.Estado == PtSuplenciaEstado.Vigente && socios.Contains(x.DeId) && socios.Contains(x.SuplenteId));
            return new PtIntegranteDto(m.TenantUserId, m.Nombre, m.Rol!.Value, asignados.Count(e => e.SocioId == m.TenantUserId), asignados.Count(e => e.GerenteId == m.TenantUserId),
                asignados.Count(e => e.DocumentadorId == m.TenantUserId), s?.Suplente, s?.Hasta);
        }).ToList(), suplencias, miId);
    }

    public async Task<PtResult> RegistrarSuplenciaAsync(Guid? suplenteId, DateOnly? desde, DateOnly? hasta, string? motivo, CancellationToken ct = default)
    {
        if (tenant.TenantId is not Guid tenantId) { return PtResult.Mal("No hay empresa activa."); }
        var yo = await YoAsync(ct);
        if (yo.Rol != PtRol.Socio || await MiIdAsync(yo, ct) is not Guid miId) { return PtResult.Mal($"Solo un socio delega su aprobaci\u00f3n. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        var m = Clip(motivo, 300);
        if (suplenteId is not Guid suplente) { return PtResult.Mal("Complete suplente, fechas y motivo"); }
        if (PtSuplencias.Error(desde, hasta, m, reloj.Hoy()) is string error) { return PtResult.Mal(error); }
        if (suplente == miId) { return PtResult.Mal("El suplente debe ser otro socio"); }
        if ((await EquipoAsync(ct)).FirstOrDefault(x => x.TenantUserId == suplente) is not { Rol: PtRol.Socio } persona) { return PtResult.Mal("El suplente debe ser otro socio: la aprobaci\u00f3n de la emisi\u00f3n es la revisi\u00f3n independiente del socio"); }
        var (d, h) = (desde!.Value, hasta!.Value);
        if (await db.PtSuplencias.AsNoTracking().FirstOrDefaultAsync(s => s.DeId == miId && s.RevocadaEn == null && s.Desde <= h && s.Hasta >= d, ct) is { } cruce)
        {
            return PtResult.Mal($"Ya hay una suplencia en esas fechas (del {cruce.Desde:dd/MM/yyyy} al {cruce.Hasta:dd/MM/yyyy}): rev\u00f3quela primero");
        }
        db.PtSuplencias.Add(new PtSuplencia { TenantId = tenantId, DeId = miId, SuplenteId = suplente, Desde = d, Hasta = h, Motivo = m!, RegistradaPor = yo.Nombre, RegistradaEn = reloj.Ahora(), Version = 1 });
        return await GuardarSuplenciaAsync(miId, yo, $"Suplencia registrada: {persona.Nombre} aprueba la emisi\u00f3n en lugar de {yo.Nombre} del {d:dd/MM/yyyy} al {h:dd/MM/yyyy}. Motivo: {m}",
            $"Suplencia registrada: {persona.Nombre}, del {d:dd/MM/yyyy} al {h:dd/MM/yyyy}", ct);
    }

    public async Task<PtResult> RevocarSuplenciaAsync(Guid id, long version, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        var s = await db.PtSuplencias.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) { return PtResult.Mal("Suplencia no encontrada."); }
        if (s.DeId != await MiIdAsync(yo, ct)) { return PtResult.Mal("Solo quien deleg\u00f3 revoca la suplencia"); }
        if (s.Version != version) { return PtResult.Mal(SuplenciaCambio); }
        var hoy = reloj.Hoy();
        if (PtSuplencias.Estado(s, hoy) is PtSuplenciaEstado.Vencida or PtSuplenciaEstado.Revocada) { return PtResult.Mal("La suplencia ya no est\u00e1 vigente"); }
        (s.RevocadaEn, s.RevocadaPor) = (reloj.Ahora(), yo.Nombre);
        s.Version++;
        return await GuardarSuplenciaAsync(s.DeId, yo, $"Suplencia revocada: desde el {hoy:dd/MM/yyyy} solo {yo.Nombre} aprueba la emisi\u00f3n", $"Suplencia revocada: desde hoy aprueba solo {yo.Nombre}", ct);
    }

    private const string SuplenciaCambio = "La suplencia cambi\u00f3 mientras tanto. Recargue la p\u00e1gina y repita.";

    /// <summary>Guarda la suplencia y la deja en la bitacora de los encargos abiertos de ese socio, todo o nada.</summary>
    private async Task<PtResult> GuardarSuplenciaAsync(Guid socioId, PtYoDto yo, string bitacora, string mensaje, CancellationToken ct)
    {
        foreach (var e in (await db.PtEncargos.Where(e => e.SocioId == socioId).ToListAsync(ct)).Where(e => !PtEncargoTextos.Terminado(e.Estado)))
        {
            PtRecalculo.Anotar(db, e, yo, reloj.Ahora(), bitacora);
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return PtResult.Mal(SuplenciaCambio); }
        return PtResult.Bien(mensaje);
    }

    private async Task<Guid?> MiIdAsync(PtYoDto yo, CancellationToken ct)
        => await db.TenantUsers.AsNoTracking().Where(u => u.PlatformUserId == yo.UserId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct);
}
