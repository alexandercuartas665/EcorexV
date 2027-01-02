using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Resumen, calendario y avisos del portal del cliente.</summary>
public sealed partial class PtFormulariosService
{
    public async Task<PtPortalDto> PortalAsync(CancellationToken ct = default)
    {
        var hoy = reloj.Hoy();
        var reglas = await PtReglas.TodasAsync(db, ct);
        var festivos = reglas.SelectMany(r => r.Festivos).ToHashSet();
        // Una correccion o un requerimiento abiertos por error no le dicen nada al cliente.
        var anulados = await db.PtEncargos.AsNoTracking().Where(e => e.Derivado != null && e.Estado == PtEncargoEstado.Cancelado).Select(e => e.Id).ToListAsync(ct);
        var insumos = (await MisEncargosAsync(ct)).Where(i => !anulados.Contains(i.EncargoId)).ToList();
        var ids = insumos.Select(i => i.EncargoId).ToList();
        var userId = tenant.UserId;
        var accesos = await Vigentes().Where(a => a.TenantUser!.PlatformUserId == userId).ToListAsync(ct);
        var clientes = await db.PtEncargos.AsNoTracking().Where(e => ids.Contains(e.Id)).ToDictionaryAsync(e => e.Id, e => (e.ClienteId, e.Derivado), ct);
        var obligaciones = (await db.PtEncargoObligaciones.AsNoTracking().Where(o => ids.Contains(o.EncargoId) && (o.Exigida || o.Contratada) && o.Vence != null).ToListAsync(ct)).ToLookup(o => o.EncargoId);
        var programas = (await db.PtEncargoProgramaciones.AsNoTracking().Where(p => ids.Contains(p.EncargoId) && p.Activa && p.OmitidaEn == null).ToListAsync(ct)).ToLookup(p => p.EncargoId);
        var limites = (await db.PtEncargoLimites.AsNoTracking().Where(l => ids.Contains(l.EncargoId)).ToListAsync(ct)).ToLookup(l => l.EncargoId);

        var publicaciones = (await db.PtPublicaciones.AsNoTracking().Include(p => p.Entregables).Where(p => ids.Contains(p.EncargoId)).OrderByDescending(p => p.Numero).ToListAsync(ct)).ToLookup(p => p.EncargoId);
        var acuses = (await db.PtAcuses.AsNoTracking().Include(a => a.Archivo).Where(a => ids.Contains(a.EncargoId)).ToListAsync(ct)).ToLookup(a => a.EncargoId);

        var encargos = new List<PtPortalEncargoDto>();
        foreach (var i in insumos)
        {
            var acceso = accesos.First(a => a.ClienteId == clientes[i.EncargoId].ClienteId);
            var cerrado = PtEncargoTextos.SoloLectura(i.Estado);
            var os = obligaciones[i.EncargoId].OrderBy(o => o.Vence).ThenBy(o => o.Obligacion).Select(o =>
            {
                var lista = PtEncargoTextos.Lista(o.Estado);
                return new PtPortalObligacionDto(o.Obligacion, Nombre(o, obligaciones[i.EncargoId]), o.Vence!.Value, PtCalendario.HabilesEntre(hoy, o.Vence.Value, festivos), lista,
                    lista ? o.Estado.ToString() : i.Estado == PtEncargoEstado.Suspendido ? "Suspendido" : i.Estado == PtEncargoEstado.Cancelado ? "Cancelado" : cerrado ? "En su informe final" : "Pendiente");
            }).ToList();
            var disparos = programas[i.EncargoId].Select(p => obligaciones[i.EncargoId].FirstOrDefault(o => o.Obligacion == p.Obligacion)?.Vence?.AddDays(-p.DiasAntes)).ToList();
            var ve = acceso.Rol != PtAccesoRol.Externo;
            encargos.Add(new PtPortalEncargoDto(i, acceso.Rol, acceso.VenceEl, os, disparos.Min(), limites[i.EncargoId].MaxBy(l => l.Fecha)?.Motivo)
            {
                Publicaciones = ve ? publicaciones[i.EncargoId].Select(PtEncargosService.PublicacionDto).ToList() : [],
                Acuses = ve ? PtEncargosService.Acuses(obligaciones[i.EncargoId].ToList(), acuses[i.EncargoId].ToList(), publicaciones[i.EncargoId].Any(), false, clientes[i.EncargoId].Derivado == PtDerivado.Requerimiento) : [],
                Derivado = clientes[i.EncargoId].Derivado,
                CargaAcuses = acceso.Rol is PtAccesoRol.Administrador or PtAccesoRol.Colaborador && i.Estado == PtEncargoEstado.Entregado && publicaciones[i.EncargoId].Any(),
            });
        }
        var nombre = insumos.Count > 0 ? insumos[0].Quien.Nombre : (await parametros.YoAsync(ct)).Nombre;
        return new PtPortalDto(nombre, hoy, encargos, await AvisosPortalAsync(ids, ct), festivos) { Eventos = Eventos(encargos) };
    }

    /// <summary>El pais por pais que no se presenta se notifica: con la declaracion si la hay, o por correo a la DIAN.</summary>
    private static string Nombre(PtEncargoObligacion o, IEnumerable<PtEncargoObligacion> todas) => o is not { Obligacion: PtObligacion.CBC, Presenta: false } ? PtObligaciones.Nombre(o.Obligacion)
        : $"Notificaci\u00f3n del pa\u00eds por pa\u00eds, {(todas.Any(x => x.Obligacion == PtObligacion.DI) ? "dentro del Formulario 120" : "por correo a la DIAN")}";

    private static List<PtPortalEventoDto> Eventos(List<PtPortalEncargoDto> encargos)
    {
        var r = new List<PtPortalEventoDto>();
        foreach (var e in encargos)
        {
            var i = e.Insumos;
            var de = $"AG {i.AnioGravable} \u00b7 {i.Cliente}";
            foreach (var o in e.Obligaciones)
            {
                r.Add(new PtPortalEventoDto(o.Vence, $"{(o.Obligacion == PtObligacion.CBC ? "" : "Vence: ")}{o.Nombre} ({de})", o.Estado,
                    o.Lista || e.Cerrado ? PtPortalTono.Verde : o.DiasHabiles <= 10 ? PtPortalTono.Rojo : PtPortalTono.Azul, i.EncargoId));
            }
            if (!e.Cerrado && e.Solicitud is DateOnly s) { r.Add(new PtPortalEventoDto(s, $"La firma le pide su informaci\u00f3n ({de})", "Solicitud", PtPortalTono.Ambar, i.EncargoId)); }
        }
        return r.OrderBy(x => x.Fecha).ThenBy(x => x.Texto, StringComparer.CurrentCulture).ToList();
    }

    /// <summary>Solo avisos del portal, de encargos que la persona aun puede ver.</summary>
    private async Task<IReadOnlyList<PtPortalAvisoDto>> AvisosPortalAsync(IReadOnlyCollection<Guid> encargos, CancellationToken ct)
    {
        var filas = await MisAvisos().AsNoTracking().OrderByDescending(n => n.CreatedAt).Take(50).ToListAsync(ct);
        // La fecha es la del reloj del modulo, que guarda el correo hermano: se crean juntos y comparten el sello de auditoria.
        var desde = filas.Count == 0 ? default : filas[^1].CreatedAt;
        var yo = filas.Select(n => n.RecipientTenantUserId).Distinct().ToList();
        var fechas = (await db.PtCorreos.AsNoTracking().Where(c => yo.Contains(c.TenantUserId) && c.CreatedAt >= desde).Select(c => new { c.TenantUserId, c.Ruta, c.CreatedAt, c.Fecha }).ToListAsync(ct))
            .ToLookup(c => (c.TenantUserId, c.Ruta, c.CreatedAt), c => c.Fecha);
        return filas.Select(n =>
        {
            var q = n.LinkRoute![(PtAvisosCliente.RutaPortal.Length + 1)..].Split('&').Select(p => p.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1]);
            return new PtPortalAvisoDto(n.Id, n.Title, n.Body, fechas[(n.RecipientTenantUserId, n.LinkRoute!, n.CreatedAt)].DefaultIfEmpty(n.CreatedAt).First(), n.IsRead, Guid.TryParse(q.GetValueOrDefault("id"), out var id) ? id : Guid.Empty,
                Enum.TryParse<PtForm>(q.GetValueOrDefault("f"), out var k) ? k : null);
        }).Where(a => encargos.Contains(a.EncargoId)).ToList();
    }

    private IQueryable<Notification> MisAvisos()
    {
        var userId = tenant.UserId;
        return db.Notifications.Where(n => n.RecipientTenantUser!.PlatformUserId == userId && n.LinkRoute != null && n.LinkRoute.StartsWith(PtAvisosCliente.RutaPortal + "?"));
    }

    public async Task MarcarLeidosAsync(Guid? avisoId, CancellationToken ct = default)
    {
        var ahora = reloj.Ahora();
        await MisAvisos().Where(n => !n.IsRead && (avisoId == null || n.Id == avisoId)).ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true).SetProperty(n => n.ReadAt, ahora), ct);
    }
}
