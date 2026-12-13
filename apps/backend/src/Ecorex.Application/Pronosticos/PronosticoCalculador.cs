using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Application.Notifications;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Pronosticos;

/// <summary>
/// Calcula un modelo en segundo plano (ADR-0234). Los resultados se van guardando bajo la corrida nueva y el modelo sigue
/// mostrando los de antes; solo al terminar bien cambia a los nuevos. Asi, si algo falla, nada se pierde ni se reemplaza por
/// ceros. Un articulo que falla no tumba a los demas.
/// </summary>
public sealed class PronosticoCalculador(
    IApplicationDbContext db, IApplicationDbContextFactory fabrica, IPronosticoService modelos, IHistoricoResumen resumen, IExistenciaService existencias,
    INotificationService avisos, TimeProvider reloj, ILogger<PronosticoCalculador> log) : IPronosticoCalculador
{
    public static readonly TimeSpan TiempoMaximo = TimeSpan.FromMinutes(30);
    /// <summary>Sin senal de vida por este tiempo, se da por apagado.</summary>
    private static readonly TimeSpan Silencio = TimeSpan.FromMinutes(15);
    /// <summary>Cuantos articulos se calculan y guardan de una vez.</summary>
    private const int Lote = 50;
    /// <summary>Un mes cuenta como completo si la ultima venta cae en sus ultimos dias (fines de semana y festivos incluidos).</summary>
    private const int Cierre = 6;
    private const int Intentos = 2;
    /// <summary>Cuantos renglones de articulos con problema caben en la bitacora.</summary>
    private const int TopeBitacora = 100;

    /// <summary>Solo para pruebas: cambia los metodos con los que se calcula.</summary>
    internal Func<IReadOnlyList<string>, IReadOnlyList<PronosticoMetodo>> Catalogo { get; set; } = ids => ids.Select(i => PronosticoMetodos.De(i)!).ToList();

    // ---- La fila ----

    public async Task<IReadOnlyList<(Guid TenantId, Guid ModeloId)>> VencidosAsync(CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        return (await db.PronosticoModelos.IgnoreQueryFilters().AsNoTracking().Where(m => !m.IsDeleted && m.ProximaAt <= ahora)
            .Select(m => new { m.TenantId, m.Id }).ToListAsync(ct)).Select(m => (m.TenantId, m.Id)).ToList();
    }

    public async Task EncolarVencidoAsync(Guid modeloId, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeloId, ct) is not { ProximaAt: { } toca } m) { return; }
        if (m.EsperarCarga && await db.HistoricoCargas.AnyAsync(c => c.ContainerId == m.HistoricoId && (c.Estado == HistoricoCargaEstado.EnCola || c.Estado == HistoricoCargaEstado.Cargando), ct)) { return; }
        var proxima = PronosticoHorario.Proxima(m.Cron, reloj.GetUtcNow(), await PronosticoService.ZonaAsync(db, m.TenantId, ct));
        // El que logra mover la fecha es el unico que encola: dos servidores no calculan lo mismo dos veces.
        if (await db.PronosticoModelos.Where(x => x.Id == modeloId && x.ProximaAt == toca).ExecuteUpdateAsync(s => s.SetProperty(x => x.ProximaAt, proxima), ct) == 0) { return; }
        await modelos.CalcularAsync(modeloId, null, PronosticoCorridaOrigen.Programada, ct);
    }

    public async Task<IReadOnlyList<(Guid TenantId, Guid CorridaId)>> PendientesAsync(CancellationToken ct = default)
        => (await db.PronosticoCorridas.IgnoreQueryFilters().AsNoTracking().Where(c => c.Estado == PronosticoCorridaEstado.EnCola).OrderBy(c => c.CreatedAt)
            .Select(c => new { c.TenantId, c.Id }).ToListAsync(ct)).Select(c => (c.TenantId, c.Id)).ToList();

    public async Task RecuperarAsync(CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var callada = ahora - Silencio;
        var perdidas = db.PronosticoCorridas.IgnoreQueryFilters().Where(c => c.Estado == PronosticoCorridaEstado.Calculando && c.LatidoAt < callada);
        await perdidas.Where(c => c.Intentos < Intentos).ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, PronosticoCorridaEstado.EnCola), ct);
        await perdidas.ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, PronosticoCorridaEstado.Fallida).SetProperty(c => c.TerminadaAt, ahora)
            .SetProperty(c => c.Detalle, "El servidor se reinici\u00f3 a mitad del c\u00e1lculo."), ct);
    }

    // ---- Una corrida ----

    private sealed class CanceladaException : Exception;

    /// <summary>Lo que se va anotando mientras calcula.</summary>
    private sealed class Cuaderno(TimeProvider reloj)
    {
        private readonly List<PronosticoRenglon> _l = [];
        public int Paso, Total, Listos, Sin, Fallos, Problemas;
        public PronosticoAvance? Avance;
        public void Anotar(string tono, string texto) => _l.Add(new(reloj.GetUtcNow(), tono, texto));
        public string Json() => PronosticoJson.De(_l);
    }

    public async Task ProcesarAsync(Guid corridaId, CancellationToken ct = default)
    {
        DateTimeOffset? ahora = reloj.GetUtcNow();
        // El que logra cambiar el estado es el unico que la calcula.
        if (await db.PronosticoCorridas.Where(c => c.Id == corridaId && c.Estado == PronosticoCorridaEstado.EnCola)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, PronosticoCorridaEstado.Calculando).SetProperty(c => c.IniciadaAt, ahora).SetProperty(c => c.LatidoAt, ahora).SetProperty(c => c.Intentos, c => c.Intentos + 1), ct) == 0) { return; }
        var corrida = await db.PronosticoCorridas.AsNoTracking().FirstAsync(c => c.Id == corridaId, ct);

        using var tope = CancellationTokenSource.CreateLinkedTokenSource(ct);
        tope.CancelAfter(TiempoMaximo);
        var b = new Cuaderno(reloj);
        try
        {
            await CalcularAsync(corrida, b, tope.Token);
        }
        catch (Exception ex)
        {
            if (ct.IsCancellationRequested)
            {
                // El servidor se apaga: al volver empieza de nuevo, y este intento no cuenta.
                await Corrida(corridaId).ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, PronosticoCorridaEstado.EnCola).SetProperty(c => c.Intentos, c => c.Intentos - 1), CancellationToken.None);
                return;
            }
            var (estado, detalle) = ex switch
            {
                CanceladaException => (PronosticoCorridaEstado.Cancelada, "C\u00e1lculo cancelado"),
                _ when tope.IsCancellationRequested => (PronosticoCorridaEstado.TiempoAgotado, $"Pasaron {TiempoMaximo.TotalMinutes:0} minutos y no termin\u00f3. Prueba con menos art\u00edculos o menos m\u00e9todos."),
                PronosticoException => (PronosticoCorridaEstado.Fallida, ex.Message),
                _ => (PronosticoCorridaEstado.Fallida, "El c\u00e1lculo se detuvo por un error del sistema. Vuelve a intentarlo.")
            };
            if (estado == PronosticoCorridaEstado.Fallida && ex is not PronosticoException) { log.LogError(ex, "Fallo la corrida {CorridaId} del modelo {ModeloId}.", corridaId, corrida.ModeloId); }
            b.Anotar(estado == PronosticoCorridaEstado.Cancelada ? "ca" : "er", detalle);
            await CerrarMalAsync(corrida, b, estado, detalle);
        }
    }

    private IQueryable<PronosticoCorrida> Corrida(Guid id) => db.PronosticoCorridas.Where(c => c.Id == id && c.Estado == PronosticoCorridaEstado.Calculando);

    private async Task CerrarMalAsync(PronosticoCorrida corrida, Cuaderno b, PronosticoCorridaEstado estado, string detalle)
    {
        DateTimeOffset? ahora = reloj.GetUtcNow();
        if (detalle.Length > 1000) { detalle = detalle[..1000]; }
        var bitacora = b.Json();
        await db.PronosticoResultados.Where(r => r.CorridaId == corrida.Id).ExecuteDeleteAsync(CancellationToken.None);
        await db.PronosticoCorridas.Where(c => c.Id == corrida.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.BitacoraJson, bitacora).SetProperty(c => c.Paso, b.Paso), CancellationToken.None);
        if (await Corrida(corrida.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, estado).SetProperty(c => c.Detalle, detalle).SetProperty(c => c.TerminadaAt, ahora), CancellationToken.None) > 0)
        {
            await AvisarAsync(corrida, true, "No se pudo calcular", detalle);
        }
    }

    private async Task CalcularAsync(PronosticoCorrida corrida, Cuaderno b, CancellationToken ct)
    {
        var m = await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == corrida.ModeloId, ct) ?? throw new CanceladaException();
        var hoy = PronosticoService.Hoy(reloj, await PronosticoService.ZonaAsync(db, m.TenantId, ct));
        await db.PronosticoResultados.Where(r => r.CorridaId == corrida.Id).ExecuteDeleteAsync(ct); // lo que dejo un intento anterior

        // 1. Leer los datos
        var h = await db.HistoricoContenedores.AsNoTracking().FirstOrDefaultAsync(x => x.ContainerId == m.HistoricoId, ct)
            ?? throw new PronosticoException("La tabla de ventas de este modelo ya no existe. Elige otra en Configurar.");
        if (h.Registros == 0 || h.Desde is not { } primera || h.Hasta is not { } ultima) { throw new PronosticoException("El Hist\u00f3rico todav\u00eda no tiene ventas. Carga los datos y repite."); }
        if (h.ResumidoAt is null || h.ResumidoAt != h.CambioAt)
        {
            b.Anotar("av", "Los datos cambiaron hace poco: se rehace el resumen por mes");
            await resumen.ArmarAsync(m.HistoricoId, ct);
        }
        // Solo meses completos: con el mes en curso a medias, todo pareceria estar cayendo.
        var fin = Mes(ultima < hoy ? ultima : hoy);
        if (fin == Mes(hoy)) { fin = fin.AddMonths(-1); }
        else if (ultima < fin.AddMonths(1).AddDays(-Cierre) && fin > Mes(primera))
        {
            // Los datos se quedaron a mitad de un mes ya pasado: contarlo pareceria una caida de las ventas.
            b.Anotar("av", $"Las ventas de {fin.ToString("MMMM", Co)} llegan solo hasta el {ultima.Day}: ese mes no se cuenta porque est\u00e1 a medias. Carga lo que falta para un pron\u00f3stico al d\u00eda");
            fin = fin.AddMonths(-1);
        }
        else if (fin < Mes(hoy).AddMonths(-1)) { b.Anotar("av", $"Las ventas completas llegan hasta {fin.ToString("MMMM 'de' yyyy", Co)}: carga lo que falta para un pron\u00f3stico al d\u00eda"); }
        if (fin < Mes(primera)) { throw new PronosticoException("Todav\u00eda no hay un mes completo de ventas."); }

        var metodos = Catalogo(PronosticoMetodos.Validos(m.Metodos.Split(',')));
        var modo = PronosticoOpciones.De(m.Tipo, m.OpcionesJson).Propio;
        // El modelo propio necesita ver todos los articulos antes de opinar de uno: se guardan sus historias.
        var series = modo == PronosticoPropioModo.Apagado ? null : new List<(string Articulo, double[] Y)>();
        var lista = db.HistoricoArticulos.AsNoTracking().Where(a => a.ContainerId == m.HistoricoId);
        var elegidos = m.Articulos is { } tope ? (await lista.OrderByDescending(a => a.Valor).ThenByDescending(a => a.Cantidad).ThenBy(a => a.Articulo).Take(tope).Select(a => a.Articulo).ToListAsync(ct)).ToHashSet() : null;
        b.Total = elegidos?.Count ?? await lista.CountAsync(ct);
        b.Anotar("ok", $"{N(b.Total)} {(b.Total == 1 ? "art\u00edculo" : "art\u00edculos")} con ventas hasta {fin.ToString("MMMM 'de' yyyy", Co)}");

        var agotados = (await db.HistoricoMesesCero.AsNoTracking().Where(z => z.ContainerId == m.HistoricoId && z.Estado == HistoricoCeroEstado.Agotado).Select(z => new { z.Articulo, z.Mes, z.Sugerido }).ToListAsync(ct))
            .ToLookup(z => z.Articulo, z => (z.Mes, z.Sugerido));
        if (m.ExistenciaId is { } ex)
        {
            var e = await existencias.ObtenerAsync(ex, ct);
            if (e is null) { b.Anotar("av", "Las existencias de este modelo ya no est\u00e1n: se calcula sin ellas"); }
            else if (e.ArticulosViejos > 0) { b.Anotar("av", $"Las existencias de {N(e.ArticulosViejos)} {(e.ArticulosViejos == 1 ? "art\u00edculo son viejas" : "art\u00edculos son viejas")}: puede que ya no sean ciertas"); }
        }

        // 2. Calcular y comparar los metodos
        b.Paso = 1;
        await AvanceAsync(corrida.Id, b, ct);
        b.Anotar("ok", $"{N(metodos.Count)} m\u00e9todos, probados con {m.Oculto} meses escondidos");
        var t = new Totales(fin);
        var carrera = new Carrera(metodos);
        var examenes = new Dictionary<string, Examenes>();
        var orden = new List<string>();
        var pendientes = new List<(string Articulo, SortedDictionary<DateOnly, decimal> Meses)>(Lote);

        async Task GuardarLoteAsync()
        {
            if (pendientes.Count == 0) { return; }
            var hechos = new Hecho[pendientes.Count];
            await Parallel.ForAsync(0, pendientes.Count, new ParallelOptions { MaxDegreeOfParallelism = Hilos, CancellationToken = ct }, (i, _) =>
            {
                hechos[i] = Articulo(corrida, m, metodos, pendientes[i].Articulo, pendientes[i].Meses, agotados[pendientes[i].Articulo], fin);
                return ValueTask.CompletedTask;
            });
            await using (var otro = fabrica.Create())
            {
                otro.PronosticoResultados.AddRange(hechos.Select(x => x.R));
                await otro.SaveChangesAsync(ct);
            }
            for (var i = 0; i < hechos.Length; i++)
            {
                var (r, c, examen) = hechos[i];
                orden.Add(r.Articulo);
                t.Historia(pendientes[i].Meses);
                carrera.Sumar(r, c);
                if (examen is not null) { examenes[r.Articulo] = examen; }
                if (series is not null && r.Estado == PronosticoResultadoEstado.Listo && PronosticoJson.Leer<double[]>(r.SerieJson) is { } serie) { series.Add((r.Articulo, serie)); }
                if (r.Estado == PronosticoResultadoEstado.Listo) { b.Listos++; } else if (r.Estado == PronosticoResultadoEstado.Fallo) { b.Fallos++; } else { b.Sin++; }
                if (r.Estado != PronosticoResultadoEstado.Listo || UnMetodoFallo(r))
                {
                    b.Problemas++;
                    if (b.Problemas <= TopeBitacora) { b.Anotar(r.Estado == PronosticoResultadoEstado.Fallo ? "er" : "av", $"{r.Articulo}: {Minuscula(r.Aviso)}"); }
                }
            }
            pendientes.Clear();
            if (Muestra(hechos, m.Oculto) is { } muestra) { carrera.Muestra = muestra; }
            b.Avance = carrera.Avance();
            await AvanceAsync(corrida.Id, b, ct);
        }
        static bool UnMetodoFallo(PronosticoResultado r) => r.Aviso is not null && r.MetodosJson.Contains("\"fallo\":true", StringComparison.Ordinal);

        await using (var lee = fabrica.Create())
        {
            var filas = lee.HistoricoMeses.AsNoTracking().Where(x => x.ContainerId == m.HistoricoId && x.Mes <= fin);
            if (elegidos is { Count: <= 500 }) { var pocos = elegidos.ToList(); filas = filas.Where(x => pocos.Contains(x.Articulo)); }
            string? actual = null;
            SortedDictionary<DateOnly, decimal> meses = [];
            await foreach (var x in filas.GroupBy(x => new { x.Articulo, x.Mes }).Select(g => new { g.Key.Articulo, g.Key.Mes, Cantidad = g.Sum(q => q.Cantidad) })
                .OrderBy(x => x.Articulo).AsAsyncEnumerable().WithCancellation(ct))
            {
                if (elegidos is not null && !elegidos.Contains(x.Articulo)) { continue; }
                if (x.Articulo != actual)
                {
                    if (actual is not null) { pendientes.Add((actual, meses)); }
                    if (pendientes.Count >= Lote) { await GuardarLoteAsync(); }
                    (actual, meses) = (x.Articulo, []);
                }
                meses[x.Mes] = meses.GetValueOrDefault(x.Mes) + x.Cantidad;
            }
            if (actual is not null) { pendientes.Add((actual, meses)); }
        }
        await GuardarLoteAsync();

        // 3. Mezclar los mejores de cada articulo: hay que esperar a que todos hayan presentado sus examenes.
        b.Paso = 2;
        await AvanceAsync(corrida.Id, b, ct);
        var vecinos = (Hoy: PronosticoMezcla.Vecinos(examenes.Select(x => (x.Key, x.Value.PesoHoy, x.Value.Hoy)), metodos.Count),
            Ciegas: PronosticoMezcla.Vecinos(examenes.Select(x => (x.Key, x.Value.PesoCiegas, x.Value.Ciegas)), metodos.Count));
        var elecciones = (await db.PronosticoElecciones.AsNoTracking().Where(x => x.ModeloId == m.Id).ToListAsync(ct)).ToDictionary(x => x.Articulo, x => x.Metodo);
        var propio = series is { Count: > 0 } ? await EntrenarAsync(series, m, fin, b, corrida.Id, ct) : null;
        var vaPropio = new System.Collections.Concurrent.ConcurrentBag<PropioDe>();
        foreach (var lote in orden.Chunk(Lote))
        {
            await using var otro = fabrica.Create();
            var filas = await otro.PronosticoResultados.Where(r => r.CorridaId == corrida.Id && lote.Contains(r.Articulo)).ToListAsync(ct);
            await Parallel.ForEachAsync(filas.Where(r => r.Estado == PronosticoResultadoEstado.Listo), new ParallelOptions { MaxDegreeOfParallelism = Hilos, CancellationToken = ct }, (r, _) =>
            {
                Mezclar(r, m, metodos, examenes[r.Articulo], vecinos.Hoy, vecinos.Ciegas, elecciones.GetValueOrDefault(r.Articulo));
                if (propio is not null && Propio(r, m, propio, modo, elecciones.ContainsKey(r.Articulo)) is { } de) { vaPropio.Add(de); }
                return ValueTask.CompletedTask;
            });
            await VentasAsync(otro, m.HistoricoId, filas, fin, hoy, ct);
            await otro.SaveChangesAsync(ct);
            foreach (var r in filas)
            {
                var p = PronosticoJson.Leer<double[]>(r.PronosticoJson) ?? [];
                t.Sumar(r, p);
                carrera.SumarMezcla(r);
            }
            foreach (var x in vaPropio) { carrera.Otro(PronosticoPropio.Id, x.Error, x.Vende); }
            propio?.De.AddRange(vaPropio);
            vaPropio.Clear();
            b.Avance = carrera.Avance();
            await AvanceAsync(corrida.Id, b, ct);
        }
        t.Atencion = (await PronosticoService.FilasAsync(db, existencias, m, corrida.Id, hoy, ct)).Filas.Count(f => f.Estado.Atencion);
        if (propio is not null) { t.Propio = propio.Resumen(modo, b.Listos); b.Anotar("ok", propio.Lectura(modo)); }
        else if (series is not null) { t.Propio = new(modo, 0, 0, 0, 0, [], [], null, 0, 0, 0, [], "Ning\u00fan art\u00edculo tiene historia para entrenarlo", b.Listos); }
        var avance = carrera.Avance().Carriles;
        if (avance.FirstOrDefault(x => x.Id == PronosticoMezcla.Id) is { Error: { } conMezcla, Aplica: var aplica } && avance.Where(x => x.Id != PronosticoMezcla.Id && x.Error is not null && x.Aplica >= aplica).MinBy(x => x.Error) is { } solo)
        {
            b.Anotar("ok", $"La mezcla de los mejores se equivoca en {conMezcla.ToString("0.#", Co)} de cada 100; usar solo {PronosticoMetodos.De(solo.Id)?.Corto} en todos, en {solo.Error!.Value.ToString("0.#", Co)}");
        }

        var nuevos = b.Total - b.Listos - b.Sin - b.Fallos;
        b.Total -= nuevos;
        if (nuevos > 0) { b.Anotar("av", $"{N(nuevos)} {(nuevos == 1 ? "art\u00edculo apenas empez\u00f3" : "art\u00edculos apenas empezaron")} a venderse este mes: entran en el pr\u00f3ximo c\u00e1lculo"); }
        if (b.Problemas > TopeBitacora) { b.Anotar("av", $"Y {N(b.Problemas - TopeBitacora)} art\u00edculos m\u00e1s con algo que revisar"); }
        if (b.Listos == 0) { throw new PronosticoException(b.Fallos > 0 && b.Sin == 0 ? "No se pudo calcular ning\u00fan art\u00edculo." : "Ning\u00fan art\u00edculo tiene historia suficiente para predecir. Carga m\u00e1s meses de ventas."); }
        var avisa = b.Problemas > 0 || nuevos > 0;
        var detalle = $"{N(b.Listos)} de {N(b.Total)} art\u00edculos con pron\u00f3stico" + (b.Fallos > 0 ? $", {N(b.Fallos)} no se pudieron calcular" : "") + ".";
        b.Anotar("ok", detalle);
        await TerminarAsync(corrida, m, b, t.Resumen(), avisa, detalle, ct);
    }

    private static readonly int Hilos = Math.Clamp(Environment.ProcessorCount / 2, 1, 4);

    /// <summary>Los examenes de un articulo: con toda su historia y sin los meses escondidos.</summary>
    private sealed record Examenes(Examen[] Hoy, double PesoHoy, Examen[] Ciegas, double PesoCiegas);
    private sealed record Hecho(PronosticoResultado R, ArticuloCalculado? C, Examenes? E);

    private Hecho Articulo(PronosticoCorrida corrida, PronosticoModelo m, IReadOnlyList<PronosticoMetodo> metodos, string articulo, SortedDictionary<DateOnly, decimal> meses, IEnumerable<(DateOnly Mes, decimal Sugerido)> agotados, DateOnly fin)
    {
        var r = new PronosticoResultado { TenantId = corrida.TenantId, CorridaId = corrida.Id, Articulo = articulo, Desde = fin, Estado = PronosticoResultadoEstado.SinPronostico };
        try
        {
            var conVentas = meses.Where(x => x.Value > 0).Select(x => x.Key).ToList();
            if (conVentas.Count == 0) { r.Aviso = "No tiene ventas"; return new(r, null, null); }
            r.Desde = conVentas[0];
            var y = new double[(fin.Year - r.Desde.Year) * 12 + fin.Month - r.Desde.Month + 1];
            // Una devolucion mas grande que las ventas del mes no es una venta negativa: cuenta como cero (E8).
            for (var i = 0; i < y.Length; i++) { y[i] = Math.Max(0, (double)meses.GetValueOrDefault(r.Desde.AddMonths(i))); }
            foreach (var (mes, sugerido) in agotados)
            {
                var i = (mes.Year - r.Desde.Year) * 12 + mes.Month - r.Desde.Month;
                if (i >= 0 && i < y.Length && y[i] == 0) { y[i] = (double)sugerido; }
            }
            r.SerieJson = PronosticoJson.De(Redondo(y));
            r.Ultimos12 = Dinero(y.TakeLast(12).Sum());

            var c = PronosticoCalculo.Calcular(y, metodos, m.Anios, m.Oculto);
            r.MetodosJson = PronosticoJson.De(c.Metodos.Select(x => new PronosticoMetodoNota(x.Id, x.Error is { } e ? Math.Round(e, 1) : null, x.Nota, x.P is not null, x.Fallo)));
            r.Aviso = c.Aviso;
            if (c.P is not { } p) { r.Estado = c.Metodos.Count > 0 && c.Metodos.All(x => x.Fallo) ? PronosticoResultadoEstado.Fallo : PronosticoResultadoEstado.SinPronostico; return new(r, c, null); }
            r.Estado = PronosticoResultadoEstado.Listo;
            Poner(r, c.Metodo!, null, c.Error, p);
            Ciegas(r, c.Metodos.First(x => x.Id == c.Metodo).Ciegas);
            var ciegas = y[..Math.Max(0, y.Length - m.Oculto)];
            return new(r, c, new(PronosticoMezcla.Examinar(y, metodos, m.Anios), PronosticoMezcla.Peso(y), PronosticoMezcla.Examinar(ciegas, metodos, m.Anios), PronosticoMezcla.Peso(ciegas)));
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "No se pudo calcular el articulo {Articulo} en la corrida {CorridaId}.", articulo, corrida.Id);
            (r.Estado, r.Aviso) = (PronosticoResultadoEstado.Fallo, "No se pudo calcular este art\u00edculo");
            (r.Metodo, r.Mezcla, r.Error, r.PronosticoJson, r.Proximos12, r.ProximoMes) = (null, null, null, "[]", null, null);
            return new(r, null, null);
        }
    }

    /// <summary>Lo que dicen las ventas de unos articulos: cuanto cuestan, quien los vende, cuanto tardan y cada cuanto se venden (ADR-0236).</summary>
    private static async Task VentasAsync(IApplicationDbContext db, Guid historico, List<PronosticoResultado> filas, DateOnly fin, DateOnly hoy, CancellationToken ct)
    {
        var articulos = filas.ConvertAll(r => r.Articulo);
        var anio = fin.AddMonths(-11);
        var desde = fin.AddMonths(-23);
        var ventas = db.HistoricoRegistros.AsNoTracking().Where(x => x.ContainerId == historico && articulos.Contains(x.Articulo) && x.Fecha >= desde && x.Fecha <= hoy && x.Cantidad > 0);
        var ritmo = await ventas.GroupBy(x => x.Articulo).Select(g => new
        {
            g.Key,
            Dias = g.Select(x => x.Fecha).Distinct().Count(),
            Primera = g.Min(x => x.Fecha),
            Ultima = g.Max(x => x.Fecha),
            Costo = g.Average(x => x.Fecha >= anio && x.Costo > 0 ? x.Costo : null),
            Entrega = g.Average(x => x.DiasEntrega > 0 ? (double?)x.DiasEntrega : null)
        }).ToDictionaryAsync(x => x.Key, ct);
        var proveedores = (await ventas.Where(x => x.Proveedor != null && x.Proveedor != "").GroupBy(x => new { x.Articulo, x.Proveedor }).Select(g => new { g.Key.Articulo, g.Key.Proveedor, Ultima = g.Max(x => x.Fecha) }).ToListAsync(ct))
            .GroupBy(x => x.Articulo).ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Ultima).ThenBy(x => x.Proveedor, StringComparer.Ordinal).First().Proveedor);
        var valor = await db.HistoricoMeses.AsNoTracking().Where(x => x.ContainerId == historico && articulos.Contains(x.Articulo) && x.Mes >= anio && x.Mes <= fin)
            .GroupBy(x => x.Articulo).Select(g => new { g.Key, Valor = g.Sum(x => x.Valor) }).ToDictionaryAsync(x => x.Key, x => x.Valor, ct);
        foreach (var r in filas)
        {
            r.Valor12 = Math.Max(0, valor.GetValueOrDefault(r.Articulo));
            r.Proveedor = proveedores.GetValueOrDefault(r.Articulo);
            if (ritmo.GetValueOrDefault(r.Articulo) is not { } x) { continue; }
            r.Costo = x.Costo is { } c ? Math.Round(c, 4) : null;
            r.DiasEntrega = x.Entrega is { } d ? (int)Math.Clamp(Math.Round(d), 1, 365) : null;
            (r.UltimaVenta, r.CadaDias) = (x.Ultima, PronosticoInventario.Cada(x.Dias, x.Primera, x.Ultima));
        }
    }

    internal static void Poner(PronosticoResultado r, string metodo, IReadOnlyList<string>? mezcla, double? error, double[] p)
    {
        (r.Metodo, r.Mezcla, r.Error) = (metodo, mezcla is null ? null : string.Join(',', mezcla), error is { } e ? Math.Round(e, 2) : null);
        r.PronosticoJson = PronosticoJson.De(Redondo(p));
        (r.Proximos12, r.ProximoMes) = (Dinero(p.Sum()), Dinero(p[0]));
    }

    /// <summary>Guarda lo que habria dicho de los meses escondidos. Null si no se pudo probar.</summary>
    internal static void Ciegas(PronosticoResultado r, double[]? p) => r.CiegasJson = p is null ? null : PronosticoJson.De(Redondo(p));

    /// <summary>Cambia el pronostico de un articulo por la mezcla de sus mejores, o por el unico metodo que alguien eligio.</summary>
    private void Mezclar(PronosticoResultado r, PronosticoModelo m, IReadOnlyList<PronosticoMetodo> metodos, Examenes ex, double?[] hoy, double?[] ciegas, string? elegido)
    {
        try
        {
            var y = PronosticoJson.Leer<double[]>(r.SerieJson) ?? [];
            var notas = PronosticoJson.Leer<List<PronosticoMetodoNota>>(r.MetodosJson) ?? [];
            if (PronosticoMezcla.Mezclar(y, metodos, m.Anios, PronosticoCalculo.Horizonte, ex.Hoy, hoy) is { } z)
            {
                // Su error se mide como el de los demas: mezclando sin ver los meses escondidos.
                var corte = y.Length - m.Oculto;
                var prueba = corte > 0 ? PronosticoMezcla.Mezclar(y[..corte], metodos, m.Anios, m.Oculto, ex.Ciegas, ciegas) : null;
                var error = prueba is null ? null : PronosticoCalculo.Error(y[corte..], prueba.P, y[..corte]);
                notas.Insert(0, new(PronosticoMezcla.Id, error is { } e ? Math.Round(e, 1) : null, PronosticoMezcla.Nombres(z.De), true, false, z.De));
                Poner(r, PronosticoMezcla.Id, z.De, error, z.P);
                Ciegas(r, prueba?.P);
                r.MetodosJson = PronosticoJson.De(notas);
            }
            if (elegido is null) { return; }
            if (metodos.FirstOrDefault(x => x.Id == elegido) is { } uno && PronosticoCalculo.Intentar(uno, y[Math.Max(0, y.Length - m.Anios * 12)..], PronosticoCalculo.Horizonte).P is { } p)
            {
                Poner(r, uno.Id, null, notas.FirstOrDefault(n => n.Id == uno.Id)?.Error, p);
                var corte = y.Length - m.Oculto;
                Ciegas(r, corte > 0 && PronosticoCalculo.Entreno(y[..corte], m.Anios) is { } entreno ? PronosticoCalculo.Intentar(uno, entreno, m.Oculto).P : null);
            }
            else { r.Aviso ??= $"Pediste dejarlo con {PronosticoMetodos.De(elegido)?.Corto}, pero ya no sirve para este art\u00edculo"; }
        }
        catch (Exception x) { log.LogWarning(x, "No se pudo mezclar el articulo {Articulo} en la corrida {CorridaId}.", r.Articulo, r.CorridaId); }
    }

    // ---- Modelo propio (ADR-0239) ----

    /// <summary>Como le fue al propio en un articulo.</summary>
    /// <param name="Sigue">El mejor de los demas metodos y su error. Null si ninguno se pudo medir.</param>
    private sealed record PropioDe(string Articulo, double? Error, decimal Vende, (string Id, double Error)? Sigue, bool Usado);

    /// <summary>Los dos entrenamientos: sin ver los meses escondidos, para medirlo, y con todo, para predecir.</summary>
    private sealed class Aprendido(PronosticoPropio.Entrenado ciego, PronosticoPropio.Entrenado todo, int proximoCiego, int proximo)
    {
        public readonly PronosticoPropio.Entrenado Ciego = ciego, Todo = todo;
        public readonly int ProximoCiego = proximoCiego, Proximo = proximo;
        public readonly List<PropioDe> De = [];

        public PronosticoPropioResumen Resumen(PronosticoPropioModo modo, int total)
        {
            var medidos = De.Where(x => x.Error is not null && x.Vende > 0).ToList();
            var peso = medidos.Sum(x => (double)x.Vende);
            var comparados = De.Where(x => x.Error is not null && x.Sigue is not null).ToList();
            var ganan = comparados.Where(x => x.Error < x.Sigue!.Value.Error).ToList();
            var donde = ganan.OrderByDescending(x => x.Sigue!.Value.Error - x.Error!.Value).ThenBy(x => x.Articulo, StringComparer.Ordinal).Take(7)
                .Select(x => new PronosticoPropioGana(x.Articulo, Math.Round(x.Error!.Value, 1), x.Sigue!.Value.Id, Math.Round(x.Sigue!.Value.Error, 1))).ToList();
            return new(modo, Ciego.Articulos, Ciego.Meses, Ciego.Ejemplos, Ciego.Rondas, Ciego.Curva, Ciego.Importancia,
                peso > 0 ? Math.Round(medidos.Sum(x => x.Error!.Value * (double)x.Vende) / peso, 1) : null, comparados.Count, ganan.Count, De.Count(x => x.Usado), donde, Ciego.NoAlcanza, total);
        }

        public string Lectura(PronosticoPropioModo modo)
        {
            if (Ciego.NoAlcanza is { } no) { return "Modelo propio: " + char.ToLowerInvariant(no[0]) + no[1..]; }
            var r = Resumen(modo, 0);
            var gana = $"acierta m\u00e1s que todos en {N(r.Gana)} de {N(r.Comparados)} art\u00edculos";
            return modo == PronosticoPropioModo.Compite
                ? $"El modelo propio aprendi\u00f3 de {N(r.Articulos)} art\u00edculos; {gana} y qued\u00f3 en uso en {N(r.Usa)}"
                : $"El modelo propio aprendi\u00f3 de {N(r.Articulos)} art\u00edculos y {gana}. Solo observa: no se usa";
        }
    }

    /// <summary>Entrena dos veces con los articulos que mas venden: sin los meses escondidos y con todo.</summary>
    private async Task<Aprendido?> EntrenarAsync(List<(string Articulo, double[] Y)> series, PronosticoModelo m, DateOnly fin, Cuaderno b, Guid corridaId, CancellationToken ct)
    {
        var mas = series.OrderByDescending(x => PronosticoMezcla.Peso(x.Y)).ThenBy(x => x.Articulo, StringComparer.Ordinal).Take(PronosticoPropio.MaximoArticulos).Select(x => x.Y).ToList();
        b.Anotar("ok", $"Entrenando el modelo propio con {N(mas.Count)} {(mas.Count == 1 ? "art\u00edculo" : "art\u00edculos")}, los que m\u00e1s venden");
        await AvanceAsync(corridaId, b, ct);
        var proximo = fin.Month % 12;
        var proximoCiego = ((fin.Month - m.Oculto) % 12 + 12) % 12;
        try
        {
            // Lo que se mide nunca vio los meses escondidos.
            var ciego = await Task.Run(() => PronosticoPropio.Entrenar([.. mas.Where(y => y.Length > m.Oculto).Select(y => y[..^m.Oculto])], proximoCiego, m.Anios, ct), ct);
            var todo = ciego.NoAlcanza is null ? await Task.Run(() => PronosticoPropio.Entrenar(mas, proximo, m.Anios, ct), ct) : ciego;
            if (mas.Count < PronosticoPropio.PocosArticulos && ciego.NoAlcanza is null) { b.Anotar("av", $"El modelo propio aprendi\u00f3 de solo {N(mas.Count)} art\u00edculos: lo normal es que todav\u00eda no gane"); }
            return new(ciego, todo, proximoCiego, proximo);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            log.LogWarning(ex, "No se pudo entrenar el modelo propio en la corrida {CorridaId}.", corridaId);
            b.Anotar("av", "El modelo propio no se pudo entrenar esta vez: los dem\u00e1s m\u00e9todos siguieron");
            return null;
        }
    }

    /// <summary>Mide el propio a ciegas en un articulo, lo anota con los demas y, si compite y acierta mas, lo deja en uso.</summary>
    /// <param name="fijo">Una persona eligio un metodo para este articulo: se respeta.</param>
    private PropioDe? Propio(PronosticoResultado r, PronosticoModelo m, Aprendido a, PronosticoPropioModo modo, bool fijo)
    {
        try
        {
            var y = PronosticoJson.Leer<double[]>(r.SerieJson) ?? [];
            if (a.Todo.Predecir(y, PronosticoCalculo.Horizonte, a.Proximo) is not { } p) { return null; }
            var corte = y.Length - m.Oculto;
            var ciega = corte >= 12 ? a.Ciego.Predecir(y[..corte], m.Oculto, a.ProximoCiego) : null;
            var error = ciega is null ? null : PronosticoCalculo.Error(y[corte..], ciega, y[..corte]);
            var notas = PronosticoJson.Leer<List<PronosticoMetodoNota>>(r.MetodosJson) ?? [];
            notas.RemoveAll(n => n.Id == PronosticoPropio.Id);
            var sigue = notas.Where(n => n.Id != PronosticoMezcla.Id && n.Error is not null).MinBy(n => n.Error);
            notas.Add(new(PronosticoPropio.Id, error is { } e ? Math.Round(e, 1) : null, $"Aprendi\u00f3 de {N(a.Todo.Articulos)} art\u00edculos", true, false));
            r.MetodosJson = PronosticoJson.De(notas);
            var usado = modo == PronosticoPropioModo.Compite && !fijo && error is { } x && r.Error is { } actual && Math.Round(x, 2) < actual;
            if (usado)
            {
                Poner(r, PronosticoPropio.Id, null, error, p);
                Ciegas(r, ciega);
            }
            return new(r.Articulo, error, r.Ultimos12, sigue is { Error: { } se } ? (sigue.Id, se) : null, usado);
        }
        catch (Exception x)
        {
            log.LogWarning(x, "El modelo propio no pudo con el articulo {Articulo} en la corrida {CorridaId}.", r.Articulo, r.CorridaId);
            return null;
        }
    }

    /// <summary>El ultimo articulo calculado, con los que mas se acercaron a los meses escondidos.</summary>
    private static PronosticoMuestra? Muestra(Hecho[] hechos, int oculto)
    {
        if (hechos.LastOrDefault(x => x.C?.Error is not null) is not { C: { } c } h) { return null; }
        var y = PronosticoJson.Leer<double[]>(h.R.SerieJson) ?? [];
        var desde = Math.Max(0, y.Length - 48);
        return new(h.R.Articulo, h.R.Desde.AddMonths(desde), y[desde..], oculto, c.Metodos.Where(x => x.Ciegas is not null && x.Error is not null).OrderBy(x => x.Error).Take(6).Select(x => new PronosticoMuestraLinea(x.Id, Redondo(x.Ciegas!))).ToList());
    }

    /// <summary>Da senal de vida, muestra el avance y se entera si la cancelaron.</summary>
    private async Task AvanceAsync(Guid corridaId, Cuaderno b, CancellationToken ct)
    {
        DateTimeOffset? ahora = reloj.GetUtcNow();
        var (bitacora, avance) = (b.Json(), b.Avance is null ? null : PronosticoJson.De(b.Avance));
        if (await Corrida(corridaId).ExecuteUpdateAsync(s => s.SetProperty(c => c.LatidoAt, ahora).SetProperty(c => c.AvanceJson, avance).SetProperty(c => c.Paso, b.Paso).SetProperty(c => c.Total, b.Total)
            .SetProperty(c => c.Listos, b.Listos).SetProperty(c => c.SinPronostico, b.Sin).SetProperty(c => c.Fallos, b.Fallos).SetProperty(c => c.BitacoraJson, bitacora), ct) == 0) { throw new CanceladaException(); }
    }

    private async Task TerminarAsync(PronosticoCorrida corrida, PronosticoModelo m, Cuaderno b, PronosticoResumen r, bool avisa, string detalle, CancellationToken ct)
    {
        DateTimeOffset? ahora = reloj.GetUtcNow();
        var (estado, json, bitacora) = (avisa ? PronosticoCorridaEstado.ConAvisos : PronosticoCorridaEstado.Lista, PronosticoJson.De(r), b.Json());
        await using (var tx = await db.BeginTransactionAsync(ct))
        {
            if (await Corrida(corrida.Id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, estado).SetProperty(c => c.TerminadaAt, ahora).SetProperty(c => c.LatidoAt, ahora).SetProperty(c => c.Paso, b.Paso)
                .SetProperty(c => c.Total, b.Total).SetProperty(c => c.Listos, b.Listos).SetProperty(c => c.SinPronostico, b.Sin).SetProperty(c => c.Fallos, b.Fallos)
                .SetProperty(c => c.Detalle, detalle).SetProperty(c => c.ResumenJson, json).SetProperty(c => c.BitacoraJson, bitacora), ct) == 0) { throw new CanceladaException(); }
            await db.PronosticoModelos.Where(x => x.Id == m.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.CorridaVigenteId, corrida.Id), ct);
            await tx.CommitAsync(ct);
        }
        // Desde aqui la corrida ya quedo: nada de lo que sigue la puede tumbar.
        try
        {
            if (r.Atencion > 0 || b.Fallos > 0 || corrida.Origen == PronosticoCorridaOrigen.Manual)
            {
                await AvisarAsync(corrida, false, "Ya se calcul\u00f3", detalle + (r.Atencion > 0 ? $" {N(r.Atencion.Value)} {(r.Atencion == 1 ? "pide" : "piden")} atenci\u00f3n." : ""));
            }
            await DepurarAsync(m.Id, corrida.Id, CancellationToken.None);
        }
        catch (Exception ex) { log.LogWarning(ex, "La corrida {CorridaId} termino, pero no se pudo avisar o depurar.", corrida.Id); }
    }

    /// <summary>Guarda los resultados vigentes y el ultimo de cada mes durante un anio (E16). Lo demas se borra para no crecer sin fin.</summary>
    private async Task DepurarAsync(Guid modeloId, Guid vigente, CancellationToken ct)
    {
        var limite = reloj.GetUtcNow().AddYears(-1);
        var todas = await db.PronosticoCorridas.AsNoTracking().Where(c => c.ModeloId == modeloId && c.TerminadaAt != null).Select(c => new { c.Id, c.Estado, T = c.TerminadaAt!.Value }).ToListAsync(ct);
        var quedan = todas.Where(c => c.T >= limite && c.Estado is PronosticoCorridaEstado.Lista or PronosticoCorridaEstado.ConAvisos).GroupBy(c => (c.T.Year, c.T.Month)).Select(g => g.MaxBy(c => c.T)!.Id).Append(vigente).ToHashSet();
        var sobran = todas.Where(c => !quedan.Contains(c.Id)).Select(c => c.Id).ToList();
        foreach (var lote in sobran.Chunk(500)) { await db.PronosticoResultados.Where(r => lote.Contains(r.CorridaId)).ExecuteDeleteAsync(ct); }
        var viejas = todas.Where(c => c.T < limite && c.Id != vigente).Select(c => c.Id).ToList();
        foreach (var lote in viejas.Chunk(500)) { await db.PronosticoCorridas.Where(c => lote.Contains(c.Id)).ExecuteDeleteAsync(ct); }
    }

    private async Task AvisarAsync(PronosticoCorrida corrida, bool fallo, string titulo, string cuerpo)
    {
        try
        {
            var m = await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == corrida.ModeloId);
            if (m is null) { return; }
            var pidio = corrida.PedidaPor is { } p ? await db.TenantUsers.Where(u => u.PlatformUserId == p).Select(u => (Guid?)u.Id).FirstOrDefaultAsync() : null;
            foreach (var a in new[] { m.AvisarA, pidio }.OfType<Guid>().Distinct())
            {
                await avisos.CreateAsync(a, NotificationKind.General, $"{titulo} \"{m.Nombre}\"", cuerpo + (fallo ? " Siguen los resultados anteriores." : ""), $"/pronosticos/modelo/{m.Id}");
            }
        }
        catch (Exception ex) { log.LogWarning(ex, "No se pudo avisar de la corrida {CorridaId}.", corrida.Id); }
    }

    // ---- Totales ----

    private sealed class Totales(DateOnly fin)
    {
        private readonly double[] _serie = new double[24], _futuro = new double[PronosticoCalculo.Horizonte];
        private readonly Dictionary<string, int> _ganan = [];
        private double _error, _peso;
        private decimal _ultimos, _proximos;
        public int Atencion;
        public PronosticoPropioResumen? Propio;

        public void Historia(SortedDictionary<DateOnly, decimal> meses)
        {
            for (var i = 0; i < 24; i++) { _serie[i] += Math.Max(0, (double)meses.GetValueOrDefault(fin.AddMonths(i - 23))); }
        }

        public void Sumar(PronosticoResultado r, double[] p)
        {
            for (var i = 0; i < p.Length; i++) { _futuro[i] += p[i]; }
            _ultimos += r.Ultimos12;
            _proximos += r.Proximos12 ?? 0;
            foreach (var id in r.Mezcla?.Split(',') ?? (r.Metodo is { } uno ? [uno] : [])) { _ganan[id] = _ganan.GetValueOrDefault(id) + 1; }
            // El error general pesa mas lo que mas se vende.
            if (r.Error is { } e && r.Ultimos12 > 0) { _error += e * (double)r.Ultimos12; _peso += (double)r.Ultimos12; }
        }

        public PronosticoResumen Resumen() => new(_peso > 0 ? Math.Round(_error / _peso, 1) : null, _ganan.Count == 0 ? null : _ganan.MaxBy(g => g.Value).Key, _ganan, _ultimos, _proximos, Atencion, fin, Redondo(_serie), Redondo(_futuro), Propio);
    }

    /// <summary>Cuanto lleva cada metodo, con el mismo peso del error general.</summary>
    private sealed class Carrera(IReadOnlyList<PronosticoMetodo> metodos)
    {
        private readonly Dictionary<string, (double Error, double Peso, int N)> _va = metodos.ToDictionary(x => x.Id, _ => (0d, 0d, 0));
        private readonly Queue<PronosticoTerminado> _ultimos = [];
        public PronosticoMuestra? Muestra;

        public void Sumar(PronosticoResultado r, ArticuloCalculado? c)
        {
            foreach (var x in c?.Metodos ?? []) { Uno(x.Id, x.Error, r.Ultimos12); }
            Termino(new(r.Articulo, r.Metodo, r.Error));
        }

        /// <summary>Un metodo que no esta en el catalogo, como el modelo propio.</summary>
        public void Otro(string id, double? error, decimal vende) => Uno(id, error, vende);

        public void SumarMezcla(PronosticoResultado r)
        {
            Termino(new(r.Articulo, r.Metodo, r.Error));
            if (PronosticoJson.Leer<List<PronosticoMetodoNota>>(r.MetodosJson)?.FirstOrDefault(n => n.Id == PronosticoMezcla.Id) is { } n) { Uno(n.Id, n.Error, r.Ultimos12); }
        }

        private void Termino(PronosticoTerminado x)
        {
            _ultimos.Enqueue(x);
            if (_ultimos.Count > 24) { _ultimos.Dequeue(); }
        }

        private void Uno(string id, double? error, decimal vende)
        {
            if (error is not { } e || vende <= 0) { return; }
            var (x, p, n) = _va.GetValueOrDefault(id);
            _va[id] = (x + e * (double)vende, p + (double)vende, n + 1);
        }

        public PronosticoAvance Avance() => new(_va.Select(x => new PronosticoCarril(x.Key, x.Value.Peso > 0 ? Math.Round(x.Value.Error / x.Value.Peso, 1) : null, x.Value.N)).ToList(), [.. _ultimos.Reverse()], Muestra);
    }

    private static readonly System.Globalization.CultureInfo Co = System.Globalization.CultureInfo.GetCultureInfo("es-CO");
    private static string N(int v) => v.ToString("#,##0", Co);
    private static string Minuscula(string? s) => string.IsNullOrEmpty(s) ? "sin pron\u00f3stico" : char.ToLower(s[0], Co) + s[1..];
    private static DateOnly Mes(DateOnly d) => new(d.Year, d.Month, 1);
    private static double[] Redondo(double[] v) => Array.ConvertAll(v, x => Math.Round(x, 3));
    private static decimal Dinero(double v) => Math.Round((decimal)Math.Min(v, 1e20), 4);
}
