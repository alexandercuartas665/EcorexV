using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Application.Scheduling;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Pronosticos;

/// <summary>Los modelos de pronostico: crearlos, calcularlos y ver sus resultados (ADR-0234).</summary>
public sealed partial class PronosticoService(IApplicationDbContext db, ITenantContext tenant, IExistenciaService existencias, TimeProvider reloj) : IPronosticoService
{
    // ---- Modelos ----

    public Task<IReadOnlyList<PronosticoModeloDto>> ListarAsync(CancellationToken ct = default) => LeerAsync(null, ct);

    public async Task<PronosticoModeloDto?> ObtenerAsync(Guid id, CancellationToken ct = default) => (await LeerAsync(id, ct)).FirstOrDefault();

    private async Task<IReadOnlyList<PronosticoModeloDto>> LeerAsync(Guid? soloEste, CancellationToken ct)
    {
        var modelos = await db.PronosticoModelos.AsNoTracking().Where(m => soloEste == null || m.Id == soloEste).OrderBy(m => m.CreatedAt).ToListAsync(ct);
        if (modelos.Count == 0) { return []; }
        var ids = modelos.Select(m => m.Id).ToList();
        var tablas = modelos.Select(m => m.HistoricoId).Concat(modelos.Where(m => m.ExistenciaId != null).Select(m => m.ExistenciaId!.Value)).Distinct().ToList();
        var nombres = await db.DataContainers.AsNoTracking().Where(c => tablas.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, ct);
        var vigentes = modelos.Where(m => m.CorridaVigenteId != null).Select(m => m.CorridaVigenteId!.Value).ToList();
        var ultimas = await db.PronosticoCorridas.Where(c => ids.Contains(c.ModeloId)).GroupBy(c => c.ModeloId).Select(g => g.Max(c => c.Numero)).ToListAsync(ct);
        var corridas = await CorridasAsync(db.PronosticoCorridas.Where(c => vigentes.Contains(c.Id) || (ids.Contains(c.ModeloId) && ultimas.Contains(c.Numero))), ct);

        return modelos.Select(m => new PronosticoModeloDto(
            m.Id, m.Nombre, m.Tipo, m.HistoricoId, nombres.GetValueOrDefault(m.HistoricoId), m.ExistenciaId, m.ExistenciaId is { } e ? nombres.GetValueOrDefault(e) : null,
            PronosticoMetodos.Validos(m.Metodos.Split(',')), m.Anios, m.Oculto, m.Articulos, m.ComprarYaDias is not null, m.PedirProntoDias is not null, m.SobraDias, m.DiasEntrega,
            PronosticoHorario.De(m.Cron), m.ProximaAt, m.EsperarCarga, m.AvisarA,
            corridas.FirstOrDefault(c => c.Id == m.CorridaVigenteId), corridas.Where(c => c.ModeloId == m.Id).MaxBy(c => c.Numero))
        { Opciones = PronosticoOpciones.De(m.Tipo, m.OpcionesJson) }).ToList();
    }

    public async Task<PronosticoRespuesta> GuardarAsync(PronosticoModeloEdit e, CancellationToken ct = default)
    {
        var nombre = e.Nombre.Trim();
        var metodos = PronosticoMetodos.Validos(e.Metodos);
        if (nombre.Length == 0) { return PronosticoRespuesta.Mal("Ponle un nombre al modelo."); }
        if (nombre.Length > 120) { return PronosticoRespuesta.Mal("El nombre es muy largo."); }
        if (!Enum.IsDefined(e.Tipo)) { return PronosticoRespuesta.Mal("Elige qu\u00e9 se va a pronosticar."); }
        if (e.Opciones.Validar(e.Tipo) is { } malo) { return PronosticoRespuesta.Mal(malo); }
        if (metodos.Count < 2) { return PronosticoRespuesta.Mal("Elige por lo menos dos m\u00e9todos, para poder compararlos."); }
        if (e.Anios is < 1 or > 5) { return PronosticoRespuesta.Mal("Aprende con 1 a 5 a\u00f1os."); }
        if (e.Oculto is < 3 or > 24) { return PronosticoRespuesta.Mal("Se esconden de 3 a 24 meses."); }
        if (e.Articulos is < 1) { return PronosticoRespuesta.Mal("Escribe cu\u00e1ntos art\u00edculos calcular."); }
        if (e.SobraDias is < 1 or > 365) { return PronosticoRespuesta.Mal("Los d\u00edas del aviso de lo que sobra van de 1 a 365."); }
        if (e.DiasEntrega is < 1 or > 365) { return PronosticoRespuesta.Mal("Los d\u00edas de entrega van de 1 a 365."); }
        if (e.HistoricoId is not { } h || !await db.HistoricoContenedores.AnyAsync(x => x.ContainerId == h, ct)) { return PronosticoRespuesta.Mal("Elige de d\u00f3nde salen las ventas."); }
        if (e.ExistenciaId is { } x2 && !await db.ExistenciaContenedores.AnyAsync(x => x.ContainerId == x2, ct)) { return PronosticoRespuesta.Mal("Esas existencias ya no est\u00e1n. Elige otras."); }
        if (e.AvisarA is { } a && !await db.TenantUsers.AnyAsync(u => u.Id == a, ct)) { return PronosticoRespuesta.Mal("La persona a la que se avisa ya no est\u00e1 en la empresa."); }

        var m = e.Id is { } id ? await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == id, ct) : null;
        if (e.Id is not null && m is null) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (m is null)
        {
            m = new PronosticoModelo { TenantId = Tenant() };
            db.PronosticoModelos.Add(m);
        }
        // El modo del propio, los escenarios y la importancia (cortes y contra pedido) se cambian en sus pantallas: el asistente no los toca.
        var antes = e.Id is null ? null : PronosticoOpciones.De(m.Tipo, m.OpcionesJson);
        m.Tipo = e.Tipo;
        m.OpcionesJson = (antes is null ? e.Opciones with { CorteA = PronosticoInventario.NuevoCorteA, CorteB = PronosticoInventario.NuevoCorteB } : e.Opciones with { Propio = antes.Propio, Escenarios = antes.Escenarios, ContraPedido = antes.ContraPedido, CorteA = antes.CorteA, CorteB = antes.CorteB }).Json();
        m.Nombre = nombre;
        m.HistoricoId = h;
        // Presupuesto, redes y produccion no se comparan con existencias.
        m.ExistenciaId = PronosticoTipos.Inventario(e.Tipo) ? e.ExistenciaId : null;
        m.Metodos = string.Join(',', metodos);
        (m.Anios, m.Oculto, m.Articulos) = (e.Anios, e.Oculto, e.Articulos);
        (m.ComprarYaDias, m.PedirProntoDias, m.SobraDias, m.DiasEntrega) = (e.ComprarYa ? 1 : null, e.PedirPronto ? 1 : null, e.SobraDias, e.DiasEntrega);
        await HorarioAsync(m, e.Horario, e.EsperarCarga, e.AvisarA, ct);
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien(m.Id);
    }

    public async Task<PronosticoRespuesta> PropioAsync(Guid id, PronosticoPropioModo modo, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(modo)) { return PronosticoRespuesta.Mal("Elige si el modelo propio compite, solo observa o est\u00e1 apagado."); }
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        m.OpcionesJson = (PronosticoOpciones.De(m.Tipo, m.OpcionesJson) with { Propio = modo }).Json();
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien(id);
    }

    public async Task<IReadOnlyList<PronosticoQueSiCifras>?> QueSiAsync(Guid modeloId, IReadOnlyList<PronosticoQueSi> casos, CancellationToken ct = default)
    {
        if (casos.Count > PronosticoQueSi.Tope + 2 || casos.Any(q => (q with { Nombre = "-" }).Validar() is not null)) { return null; }
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeloId, ct) is not { CorridaVigenteId: { } corrida } m || !PronosticoTipos.Inventario(m.Tipo)) { return null; }
        var hoy = Hoy(reloj, await ZonaAsync(db, m.TenantId, ct));
        var cifras = new List<PronosticoQueSiCifras>(casos.Count);
        foreach (var q in casos)
        {
            var (filas, _) = await FilasAsync(db, existencias, m, corrida, hoy, ct, q);
            cifras.Add(new(Math.Round(filas.Sum(f => f.CuestaComprar ?? 0)), filas.Count(f => f.Estado.Tono == "rose"), Math.Round(filas.Sum(f => (decimal)f.Pronostico.Take(12).Sum()))));
        }
        return cifras;
    }

    public async Task<PronosticoRespuesta> GuardarQueSiAsync(Guid modeloId, PronosticoQueSi escenario, CancellationToken ct = default)
    {
        var q = escenario with { Nombre = (escenario.Nombre ?? "").Trim() is { Length: > 0 } n ? n : escenario.Texto() };
        if (q.Validar() is { } malo) { return PronosticoRespuesta.Mal(malo); }
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == modeloId, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (!PronosticoTipos.Inventario(m.Tipo)) { return PronosticoRespuesta.Mal("Los escenarios son para modelos de inventario."); }
        var o = PronosticoOpciones.De(m.Tipo, m.OpcionesJson);
        if (o.Escenarios.Count >= PronosticoQueSi.Tope) { return PronosticoRespuesta.Mal($"Se guardan hasta {PronosticoQueSi.Tope} escenarios. Borra uno para guardar otro."); }
        m.OpcionesJson = (o with { Escenarios = [.. o.Escenarios, q] }).Json();
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> BorrarQueSiAsync(Guid modeloId, int indice, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == modeloId, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        var o = PronosticoOpciones.De(m.Tipo, m.OpcionesJson);
        if (indice < 0 || indice >= o.Escenarios.Count) { return PronosticoRespuesta.Mal("Ese escenario ya no est\u00e1."); }
        m.OpcionesJson = (o with { Escenarios = [.. o.Escenarios.Where((_, i) => i != indice)] }).Json();
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> ProgramarAsync(Guid id, PronosticoHorario? horario, bool esperarCarga, Guid? avisarA, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (avisarA is { } a && !await db.TenantUsers.AnyAsync(u => u.Id == a, ct)) { return PronosticoRespuesta.Mal("Esa persona ya no est\u00e1 en la empresa."); }
        await HorarioAsync(m, horario, esperarCarga, avisarA, ct);
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien(id);
    }

    private async Task HorarioAsync(PronosticoModelo m, PronosticoHorario? horario, bool esperarCarga, Guid? avisarA, CancellationToken ct)
    {
        m.Cron = horario?.Cron();
        m.ProximaAt = PronosticoHorario.Proxima(m.Cron, reloj.GetUtcNow(), await ZonaAsync(db, m.TenantId, ct));
        (m.EsperarCarga, m.AvisarA) = (esperarCarga, avisarA);
    }

    public async Task<PronosticoRespuesta> EliminarAsync(Guid id, Guid actor, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == id, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        var ahora = reloj.GetUtcNow();
        await using var tx = await db.BeginTransactionAsync(ct);
        await db.PronosticoCorridas.Where(c => c.ModeloId == id && (c.Estado == PronosticoCorridaEstado.EnCola || c.Estado == PronosticoCorridaEstado.Calculando))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, PronosticoCorridaEstado.Cancelada).SetProperty(c => c.TerminadaAt, ahora), ct);
        m.IsDeleted = true;
        m.DeletedAt = ahora;
        m.DeletedByTenantUserId = await db.TenantUsers.Where(u => u.PlatformUserId == actor).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct);
        m.ProximaAt = null;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return PronosticoRespuesta.Bien(id);
    }

    public async Task<IReadOnlyList<PronosticoOpcion>> PersonasAsync(CancellationToken ct = default)
        => (await db.TenantUsers.AsNoTracking().Where(u => u.Status == PlatformUserStatus.Active && u.ExternalPortal == null)
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser!.DisplayName }).ToListAsync(ct))
            .Select(u => new PronosticoOpcion(u.Id, string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre)).OrderBy(u => u.Nombre, StringComparer.CurrentCultureIgnoreCase).ToList();

    // ---- Corridas ----

    public async Task<PronosticoRespuesta> CalcularAsync(Guid id, Guid? actor, PronosticoCorridaOrigen origen = PronosticoCorridaOrigen.Manual, CancellationToken ct = default)
    {
        if (!await db.PronosticoModelos.AnyAsync(m => m.Id == id, ct)) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (await db.PronosticoCorridas.AnyAsync(c => c.ModeloId == id && (c.Estado == PronosticoCorridaEstado.EnCola || c.Estado == PronosticoCorridaEstado.Calculando), ct))
        {
            return PronosticoRespuesta.Mal("Este modelo ya se est\u00e1 calculando.");
        }
        for (var intento = 1; ; intento++)
        {
            var numero = (await db.PronosticoCorridas.MaxAsync(c => (int?)c.Numero, ct) ?? 0) + 1;
            var c = new PronosticoCorrida { TenantId = Tenant(), ModeloId = id, Numero = numero, Origen = origen, PedidaPor = actor };
            db.PronosticoCorridas.Add(c);
            try
            {
                await db.SaveChangesAsync(ct);
                return PronosticoRespuesta.Bien(c.Id);
            }
            catch (DbUpdateException) when (intento < 3)
            {
                db.PronosticoCorridas.Remove(c); // alguien tomo ese numero en el mismo instante: se prueba con el siguiente
            }
        }
    }

    public async Task<PronosticoRespuesta> CancelarAsync(Guid corridaId, CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var n = await db.PronosticoCorridas.Where(c => c.Id == corridaId && (c.Estado == PronosticoCorridaEstado.EnCola || c.Estado == PronosticoCorridaEstado.Calculando))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, PronosticoCorridaEstado.Cancelada).SetProperty(c => c.TerminadaAt, ahora)
                .SetProperty(c => c.Detalle, "La cancelaste. Siguen los resultados anteriores."), ct);
        return n > 0 ? PronosticoRespuesta.Bien(corridaId) : PronosticoRespuesta.Mal("Ese c\u00e1lculo ya hab\u00eda terminado.");
    }

    public async Task<IReadOnlyList<PronosticoCorridaDto>> CorridasAsync(Guid? modeloId, int cuantas = 50, CancellationToken ct = default)
        => await CorridasAsync(db.PronosticoCorridas.Where(c => modeloId == null || c.ModeloId == modeloId).OrderByDescending(c => c.Numero).Take(cuantas), ct);

    public async Task<(PronosticoCorridaDto Corrida, IReadOnlyList<PronosticoRenglon> Bitacora, PronosticoAvance? Avance)?> CorridaAsync(Guid corridaId, CancellationToken ct = default)
    {
        if ((await CorridasAsync(db.PronosticoCorridas.Where(c => c.Id == corridaId), ct)).FirstOrDefault() is not { } c) { return null; }
        var x = await db.PronosticoCorridas.Where(x => x.Id == corridaId).Select(x => new { x.BitacoraJson, x.AvanceJson }).FirstOrDefaultAsync(ct);
        return (c, PronosticoJson.Leer<List<PronosticoRenglon>>(x?.BitacoraJson) ?? [], PronosticoJson.Leer<PronosticoAvance>(x?.AvanceJson));
    }

    private async Task<List<PronosticoCorridaDto>> CorridasAsync(IQueryable<PronosticoCorrida> q, CancellationToken ct)
    {
        // Sin la bitacora (pesa) y solo las de modelos que siguen vivos (el filtro de borrado aplica a la union).
        var l = await (from c in q.AsNoTracking()
                       join m in db.PronosticoModelos on c.ModeloId equals m.Id
                       select new { c.Id, c.ModeloId, m.Nombre, c.Numero, c.Origen, c.Estado, c.PedidaPor, c.Paso, c.Total, c.Listos, c.SinPronostico, c.Fallos, c.Detalle, c.ResumenJson, c.CreatedAt, c.IniciadaAt, c.TerminadaAt })
            .OrderByDescending(c => c.Numero).ToListAsync(ct);
        var quienes = l.Where(c => c.PedidaPor != null).Select(c => c.PedidaPor!.Value).Distinct().ToList();
        var nombres = quienes.Count == 0 ? [] : await db.TenantUsers.AsNoTracking().Where(u => quienes.Contains(u.PlatformUserId))
            .Select(u => new { u.PlatformUserId, u.PlatformUser!.DisplayName }).ToDictionaryAsync(u => u.PlatformUserId, u => u.DisplayName, ct);
        return l.Select(c => new PronosticoCorridaDto(c.Id, c.ModeloId, c.Nombre, c.Numero, c.Origen, c.Estado, c.PedidaPor is { } p ? nombres.GetValueOrDefault(p) : null,
            c.Paso, c.Total, c.Listos, c.SinPronostico, c.Fallos, c.Detalle, PronosticoJson.Leer<PronosticoResumen>(c.ResumenJson), c.CreatedAt, c.IniciadaAt, c.TerminadaAt)).ToList();
    }

    // ---- Resultados ----

    public async Task<PronosticoTabla?> TablaAsync(Guid modeloId, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeloId, ct) is not { } m) { return null; }
        var hoy = Hoy(reloj, await ZonaAsync(db, m.TenantId, ct));
        var campos = PronosticoJson.Leer<List<PronosticoCampo>>(m.CamposJson) ?? [];
        var valores = (await db.PronosticoCampoValores.AsNoTracking().Where(v => v.ModeloId == modeloId).ToListAsync(ct)).ToDictionary(v => (v.Articulo, v.Campo), v => v.Valor);
        var (filas, dinero) = m.CorridaVigenteId is { } corrida ? await FilasAsync(db, existencias, m, corrida, hoy, ct) : ([], InventarioBase.Unidades);
        return new(filas, campos, valores, hoy) { NivelA = m.NivelA, NivelB = m.NivelB, NivelC = m.NivelC, Base = dinero, Tipo = m.Tipo, Opciones = PronosticoOpciones.De(m.Tipo, m.OpcionesJson) };
    }

    /// <summary>Los articulos de una corrida, con lo que hay de cada uno y cuanto comprar. Primero lo mas urgente.</summary>
    /// <param name="q">Un escenario "que pasa si": cambia lo que se venderia y lo que tarda el proveedor solo para esta lectura.</param>
    internal static async Task<(IReadOnlyList<PronosticoFila> Filas, InventarioBase Base)> FilasAsync(IApplicationDbContext db, IExistenciaService existencias, PronosticoModelo m, Guid corrida, DateOnly hoy, CancellationToken ct, PronosticoQueSi? q = null)
    {
        var modeloId = m.Id;
        var fijos = (await db.PronosticoElecciones.AsNoTracking().Where(x => x.ModeloId == modeloId).ToListAsync(ct)).ToDictionary(x => x.Articulo, x => x.Metodo);

        var hay = m.ExistenciaId is { } ex && await existencias.ObtenerAsync(ex, ct) is { } dto ? PorArticulo(dto) : null;
        var datos = await db.PronosticoResultados.AsNoTracking().Where(r => r.CorridaId == corrida)
            .Select(r => new { r.Articulo, r.Estado, r.Metodo, r.Mezcla, r.Error, r.Desde, r.SerieJson, r.PronosticoJson, r.Ultimos12, r.Proximos12, r.ProximoMes, r.Aviso, r.Valor12, r.Costo, r.Proveedor, r.DiasEntrega, r.UltimaVenta, r.CadaDias }).ToListAsync(ct);
        var corregidos = (await db.PronosticoArticulos.AsNoTracking().Where(x => x.ModeloId == modeloId).ToListAsync(ct)).ToDictionary(x => x.Articulo);
        var enviados = (await EnviosAsync(db, modeloId, true, ct)).GroupBy(x => x.Articulo).ToDictionary(g => g.Key, g => g.MaxBy(x => x.EnviadoAt));
        decimal? Costo(string articulo, decimal? deLosDatos) => corregidos.GetValueOrDefault(articulo)?.Costo ?? deLosDatos;
        var dinero = PronosticoInventario.Base(datos.ConvertAll(r => (r.Ultimos12, Costo(r.Articulo, r.Costo), r.Valor12)));
        var mueve = datos.ToDictionary(r => r.Articulo, r => PronosticoInventario.Dinero(dinero, r.Ultimos12, Costo(r.Articulo, r.Costo), r.Valor12));
        var o = PronosticoOpciones.De(m.Tipo, m.OpcionesJson);
        var clases = PronosticoInventario.Clasificar(mueve.Select(x => (x.Key, x.Value)), o.CorteA, o.CorteB);

        var errorTipico = datos.Where(r => r.Error is not null).Select(r => r.Error!.Value).DefaultIfEmpty(20).Average();
        var pasos = datos.Select(r =>
        {
            var serie = PronosticoJson.Leer<double[]>(r.SerieJson) ?? [];
            var p = PronosticoJson.Leer<double[]>(r.PronosticoJson) ?? [];
            if (q is not null && p.Length > 0 && q.Factor(r.Error ?? errorTipico) is var k && k != 1) { p = Array.ConvertAll(p, v => v * k); }
            var e = hay?.GetValueOrDefault(r.Articulo.Trim());
            var primerMes = r.Desde.AddMonths(serie.Length);
            var mano = corregidos.GetValueOrDefault(r.Articulo);
            // Medicamentos: lo que se venceria antes de venderse no cuenta como disponible.
            var (vencera, vence) = m.Tipo == PronosticoTipo.Medicamentos && e is { Lotes.Count: > 0 } && p.Length > 0 ? PronosticoOtros.Vencera(e.Lotes, p, primerMes, hoy) : (0m, null);
            decimal? disponible = e is null ? null : e.Hay + e.Viene - vencera;
            var alcanza = PronosticoSemaforo.Alcanza(disponible, p, primerMes, hoy);
            var clase = mano?.Importancia ?? clases[r.Articulo];
            var nivel = clase switch { "A" => m.NivelA, "B" => m.NivelB, _ => m.NivelC };
            var entrega = mano?.DiasEntrega ?? r.DiasEntrega;
            var compra = p.Length == 0 ? null : PronosticoInventario.Reponer(p, primerMes, hoy, (entrega ?? m.DiasEntrega) + (q?.Dias ?? 0), nivel, PronosticoInventario.ErrorMensual(r.Error, serie, m.Oculto), disponible, o.CadaDias);
            if (compra is not null && (mano?.ContraPedido ?? o.ContraPedido.Contains(clase, StringComparison.Ordinal))) { compra = compra.AContraPedido(); }
            var quieto = m.Tipo == PronosticoTipo.Ferreteria && PronosticoOtros.Quieto(e?.Hay, r.UltimaVenta, hoy, o);
            if (compra is { Sugerida: > 0 }) { compra = compra with { Sugerida = quieto || r.Ultimos12 <= 0 ? 0 : PronosticoOtros.Redondear(compra.Sugerida, mano?.Empaque, mano?.Minimo) }; }
            var estado = PronosticoSemaforo.De(hay is not null, compra, alcanza, m.ComprarYaDias is not null, m.PedirProntoDias is not null, m.SobraDias);
            return (r, serie, p, e, mano, vencera, vence, disponible, alcanza, clase, nivel, entrega, compra, quieto, estado);
        }).ToList();
        // Ropa: si la referencia completa alcanza, lo que falla es el reparto de tallas.
        var referencias = m.Tipo != PronosticoTipo.Ropa ? null
            : pasos.GroupBy(x => PronosticoOtros.Referencia(x.r.Articulo, o.Separador), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Where(x => x.compra is not { ContraPedido: true }).Sum(x => x.disponible ?? 0) >= (decimal)g.Where(x => x.compra is not { ContraPedido: true }).Sum(x => x.compra?.MientrasLlega ?? 0), StringComparer.OrdinalIgnoreCase);

        var filas = pasos.Select(x =>
        {
            var (r, serie, p, e, mano, vencera, vence, disponible, alcanza, clase, nivel, entrega, compra, quieto, estado) = x;
            var referencia = referencias is null ? null : PronosticoOtros.Referencia(r.Articulo, o.Separador);
            var meta = mano?.Meta;
            var diferencia = m.Tipo == PronosticoTipo.Presupuesto ? PronosticoOtros.Diferencia(r.Proximos12, meta) : null;
            var cambio = m.Tipo == PronosticoTipo.Redes ? PronosticoOtros.Cambio(r.Proximos12, r.Ultimos12) : null;
            var uso = m.Tipo == PronosticoTipo.Produccion ? PronosticoOtros.Uso(r.ProximoMes, meta) : null;
            if (p.Length > 0)
            {
                estado = m.Tipo switch
                {
                    PronosticoTipo.Presupuesto => PronosticoOtros.EstadoPresupuesto(diferencia, o),
                    PronosticoTipo.Redes => PronosticoOtros.EstadoRedes(cambio, o),
                    PronosticoTipo.Produccion => PronosticoOtros.EstadoProduccion(uso, o),
                    PronosticoTipo.Ropa when hay is not null => PronosticoOtros.Ropa(estado, referencias![referencia!], alcanza, o),
                    PronosticoTipo.Ferreteria when quieto => PronosticoEstados.SinMovimiento,
                    PronosticoTipo.Medicamentos => PronosticoOtros.Medicamento(estado, vencera),
                    _ => estado
                };
                // Sin ventas en el anio no hay nada que pedir (ADR-0248). Lo que se vence, se remata o esta quieto ya lo dice mejor.
                if (hay is not null && PronosticoTipos.Inventario(m.Tipo) && r.Ultimos12 <= 0 && estado != PronosticoEstados.PorVencer && estado != PronosticoEstados.Rebajar && estado != PronosticoEstados.SinMovimiento && estado != PronosticoSemaforo.SinExistencias) { estado = PronosticoEstados.SinVenta; }
            }
            return new PronosticoFila
            {
                Articulo = r.Articulo,
                Resultado = r.Estado,
                Metodo = r.Metodo,
                Mezcla = r.Mezcla?.Split(',') ?? [],
                Fijo = r.Metodo is not null && fijos.GetValueOrDefault(r.Articulo) == r.Metodo,
                Error = r.Error,
                Desde = r.Desde,
                Serie = serie,
                Pronostico = p,
                Ultimos12 = r.Ultimos12,
                Proximos12 = r.Proximos12,
                ProximoMes = r.ProximoMes,
                Aviso = r.Aviso,
                Existencias = e?.Hay,
                EnCamino = e?.Viene,
                Viejo = e?.Viejo ?? false,
                Alcanza = alcanza,
                Estado = estado,
                Compra = compra,
                Importancia = clase,
                ImportanciaAMano = mano?.Importancia is not null,
                Nivel = nivel,
                Dinero = mueve[r.Articulo],
                Entrega = entrega ?? m.DiasEntrega,
                EntregaGeneral = entrega is null,
                Proveedor = mano?.Proveedor ?? r.Proveedor,
                Costo = Costo(r.Articulo, r.Costo),
                Corregido = new(mano?.DiasEntrega, mano?.Costo, mano?.Proveedor, mano?.Meta, mano?.Empaque) { ContraPedido = mano?.ContraPedido, Minimo = mano?.Minimo },
                Meta = meta,
                Empaque = mano?.Empaque,
                Minimo = mano?.Minimo,
                Diferencia = diferencia,
                Cambio = cambio,
                Uso = uso,
                Vencera = vencera,
                Vence = vence,
                Lotes = e?.Lotes ?? [],
                Camino = e?.Camino ?? [],
                Referencia = referencia,
                Quieto = quieto,
                UltimaVenta = r.UltimaVenta,
                CadaDias = r.CadaDias,
                Envio = enviados.GetValueOrDefault(r.Articulo)
            };
        }).OrderBy(f => f.Estado.Orden).ThenBy(f => f.Importancia, StringComparer.Ordinal).ThenByDescending(f => f.Ultimos12).ToList();
        return (filas, dinero);
    }

    internal sealed record Hay1(decimal Hay, decimal Viene, bool Viejo, IReadOnlyList<PronosticoOtros.Lote> Lotes, IReadOnlyList<PronosticoCamino> Camino);

    /// <summary>Lo que hay y lo que viene de cada articulo, sumando las bodegas (E7, falta que el usuario lo fije).</summary>
    internal static Dictionary<string, Hay1> PorArticulo(ExistenciaDto e)
        => e.Filas.GroupBy(f => f.Articulo.Trim(), StringComparer.OrdinalIgnoreCase).Where(g => g.Any(f => f.Existencias is not null))
            .ToDictionary(g => g.Key, g => new Hay1(g.Sum(f => f.Existencias ?? 0), g.Sum(f => f.EnCamino ?? 0), g.Any(f => f.Viejo),
                g.Where(f => f.Vence is not null && f.Existencias > 0).Select(f => new PronosticoOtros.Lote(f.Existencias!.Value, f.Vence, f.Lote)).OrderBy(l => l.Vence).ToList(),
                g.Where(f => f.EnCamino > 0).Select(f => new PronosticoCamino(f.EnCamino!.Value, f.Llega, f.Documento)).OrderBy(c => c.Llega ?? DateOnly.MaxValue).ToList()), StringComparer.OrdinalIgnoreCase);

    public async Task<IReadOnlyList<PronosticoMetodoNota>> MetodosAsync(Guid modeloId, string articulo, CancellationToken ct = default)
    {
        var json = await (from m in db.PronosticoModelos
                          join r in db.PronosticoResultados on m.CorridaVigenteId equals r.CorridaId
                          where m.Id == modeloId && r.Articulo == articulo
                          select r.MetodosJson).FirstOrDefaultAsync(ct);
        return PronosticoJson.Leer<List<PronosticoMetodoNota>>(json) ?? [];
    }

    public async Task<PronosticoRespuesta> ElegirAsync(Guid modeloId, string articulo, string? metodo, Guid? quien, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(metodo) || metodo == PronosticoMezcla.Id) { metodo = null; }
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == modeloId, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (await db.PronosticoResultados.FirstOrDefaultAsync(x => x.CorridaId == m.CorridaVigenteId && x.Articulo == articulo, ct) is not { } r) { return PronosticoRespuesta.Mal("Ese art\u00edculo todav\u00eda no se ha calculado."); }

        // Se aplica ya mismo, con la historia del ultimo calculo.
        var notas = (PronosticoJson.Leer<List<PronosticoMetodoNota>>(r.MetodosJson) ?? []).Where(n => n.Sirve).ToList();
        var mezcla = notas.FirstOrDefault(n => n.Id == PronosticoMezcla.Id);
        var nota = metodo is not null ? notas.FirstOrDefault(n => n.Id == metodo) : mezcla ?? notas.OrderBy(n => n.Error ?? double.MaxValue).FirstOrDefault();
        var serie = PronosticoJson.Leer<double[]>(r.SerieJson) ?? [];
        var aprende = serie[Math.Max(0, serie.Length - m.Anios * 12)..];
        var partes = (nota?.De ?? (nota is null ? [] : [nota.Id])).Select(id => PronosticoMetodos.De(id) is { } q ? PronosticoCalculo.Intentar(q, aprende, PronosticoCalculo.Horizonte).P : null).ToList();
        if (nota is null || partes.Count == 0 || partes.Any(p => p is null)) { return PronosticoRespuesta.Mal($"{PronosticoMetodos.De(metodo)?.Corto ?? "Ese m\u00e9todo"} no sirve para este art\u00edculo."); }
        PronosticoCalculador.Poner(r, nota.Id, nota.De, nota.Error, [.. Enumerable.Range(0, PronosticoCalculo.Horizonte).Select(i => partes.Average(p => p![i]))]);
        // Lo mismo, sin ver los ultimos meses. La mezcla a ciegas la eligen otros examenes: hasta el proximo calculo se promedian los mismos metodos.
        var corte = serie.Length - m.Oculto;
        var sinVer = corte > 0 && PronosticoCalculo.Entreno(serie[..corte], m.Anios) is { } entreno ? (nota.De ?? [nota.Id]).Select(id => PronosticoCalculo.Intentar(PronosticoMetodos.De(id)!, entreno, m.Oculto).P).ToList() : [];
        PronosticoCalculador.Ciegas(r, sinVer.Count == 0 || sinVer.Any(p => p is null) ? null : [.. Enumerable.Range(0, m.Oculto).Select(i => sinVer.Average(p => p![i]))]);

        var e = await db.PronosticoElecciones.FirstOrDefaultAsync(x => x.ModeloId == modeloId && x.Articulo == articulo, ct);
        if (metodo is null) { if (e is not null) { db.PronosticoElecciones.Remove(e); } }
        else
        {
            if (e is null) { db.PronosticoElecciones.Add(e = new PronosticoEleccion { TenantId = Tenant(), ModeloId = modeloId, Articulo = articulo }); }
            (e.Metodo, e.ElegidoPor, e.ElegidoAt) = (metodo, quien, reloj.GetUtcNow());
        }
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> GuardarCamposAsync(Guid modeloId, IReadOnlyList<PronosticoCampo> campos, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == modeloId, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (campos.Count > PronosticoCampos.Maximo) { return PronosticoRespuesta.Mal($"Caben {PronosticoCampos.Maximo} campos."); }
        var sistema = PronosticoColumnas.Sistema;
        if (campos.Any(c => c.Clave.Length is 0 or > 80) || campos.Select(c => c.Clave).Concat(sistema.Select(s => s.Clave)).GroupBy(k => k).Any(g => g.Count() > 1)) { return PronosticoRespuesta.Mal("Hay dos campos con la misma clave."); }
        foreach (var c in campos)
        {
            if (c is { Tipo: CampoTipo.Calculado, PorCondiciones: true }) { c.Formula = PronosticoCampos.ArmarFormula(c, sistema, campos); }
            if (PronosticoCampos.Revisar(c, sistema, campos) is { } mal) { return PronosticoRespuesta.Mal(string.IsNullOrWhiteSpace(c.Nombre) ? mal : $"{c.Nombre}: {mal}"); }
        }
        var claves = campos.Select(c => c.Clave).ToList();
        await using var tx = await db.BeginTransactionAsync(ct);
        await db.PronosticoCampoValores.Where(v => v.ModeloId == modeloId && !claves.Contains(v.Campo)).ExecuteDeleteAsync(ct);
        m.CamposJson = PronosticoJson.De(campos);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> EscribirAsync(Guid modeloId, string articulo, string campo, string? valor, CancellationToken ct = default)
    {
        valor = valor?.Trim() ?? "";
        if (valor.Length > 500) { return PronosticoRespuesta.Mal("El texto es muy largo: caben 500 letras."); }
        var json = await db.PronosticoModelos.Where(m => m.Id == modeloId).Select(m => m.CamposJson).FirstOrDefaultAsync(ct);
        if (PronosticoJson.Leer<List<PronosticoCampo>>(json)?.FirstOrDefault(x => x.Clave == campo) is not { Tipo: not CampoTipo.Calculado } c) { return PronosticoRespuesta.Mal("Ese campo ya no existe."); }
        if (c.Tipo == CampoTipo.Lista && valor.Length > 0 && !c.Opciones.Contains(valor)) { return PronosticoRespuesta.Mal("Esa opci\u00f3n ya no est\u00e1 en la lista."); }
        if (c.Tipo == CampoTipo.Fecha && valor.Length > 0 && PronosticoFormula.Fecha(valor) is null) { return PronosticoRespuesta.Mal("Esa fecha no es v\u00e1lida."); }

        var v = await db.PronosticoCampoValores.FirstOrDefaultAsync(x => x.ModeloId == modeloId && x.Articulo == articulo && x.Campo == campo, ct);
        if (valor.Length == 0) { if (v is not null) { db.PronosticoCampoValores.Remove(v); } }
        else if (v is not null) { v.Valor = valor; }
        else { db.PronosticoCampoValores.Add(new PronosticoCampoValor { TenantId = Tenant(), ModeloId = modeloId, Articulo = articulo, Campo = campo, Valor = valor }); }
        await db.SaveChangesAsync(ct);
        return PronosticoRespuesta.Bien();
    }

    // ---- Apoyo ----

    private Guid Tenant() => tenant.TenantId ?? throw new InvalidOperationException("Falta la empresa.");

    internal static async Task<TimeZoneInfo> ZonaAsync(IApplicationDbContext db, Guid tenantId, CancellationToken ct)
        => ScheduledJobRecurrence.ResolveTimeZone(await db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct));

    internal static DateOnly Hoy(TimeProvider reloj, TimeZoneInfo zona) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), zona).DateTime);
}
