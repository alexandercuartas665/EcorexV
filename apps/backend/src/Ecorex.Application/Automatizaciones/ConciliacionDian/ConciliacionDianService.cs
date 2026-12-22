using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Automatizaciones.ConciliacionDian;

/// <summary>
/// Implementacion del modulo Conciliacion DIAN Compras. Fase 1: fuentes DUMMY internas + logica real de
/// Importar/Cruzar. Multi-tenant por el filtro global (el alta estampa TenantId del contexto).
/// </summary>
public sealed class ConciliacionDianService : IConciliacionDianService
{
    private const string MarcaInconsistencia = "Inconsistencia!";

    private readonly IApplicationDbContext _db;
    private readonly IApplicationDbContextFactory _dbFactory;
    private readonly ITenantContext _tenant;
    private readonly IConciliacionAsignacionHistorialService _hist;
    private readonly INewtonEventSender? _sender;

    public ConciliacionDianService(
        IApplicationDbContext db,
        IApplicationDbContextFactory dbFactory,
        ITenantContext tenant,
        IConciliacionAsignacionHistorialService hist,
        INewtonEventSender? sender = null)
    {
        _db = db;
        _dbFactory = dbFactory;
        _tenant = tenant;
        _hist = hist;
        _sender = sender;
    }

    // Los metodos de SOLO LECTURA usan un contexto EFIMERO propio (_dbFactory.Create) en vez del
    // _db scoped: la pagina /conciliacion-dian comparte _db con el modal de detalle de tarea, y si
    // una recarga de la pagina (ContarPorEstado/ListRenglones) se solapa con el trabajo del modal
    // (p.ej. asignar) sobre el MISMO _db, EF lanza "A second operation was started on this context".
    // Con contexto propio por consulta no hay colision. Las ESCRITURAS siguen en _db (unidad de
    // trabajo/transaccion del circuito).

    // Normaliza un numero de factura para el cruce: deja solo letras/digitos, en mayuscula (el molde quitaba
    // guiones; esto es un poco mas robusto ante espacios/puntos).
    private static string Norm(string? s) =>
        new string((s ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    // ---- Documentos ----

    public async Task<IReadOnlyList<ConciliacionDianDocumentoDto>> ListDocumentosAsync(CancellationToken ct = default)
    {
        await using var db = _dbFactory.Create();
        return (await db.ConciliacionDianDocumentos.AsNoTracking()
            .OrderByDescending(d => d.Anio).ThenByDescending(d => d.Mes)
            .ToListAsync(ct))
            .Select(MapDoc).ToList();
    }

    public async Task<ConciliacionDianDocumentoDto?> GetDocumentoAsync(Guid documentoId, CancellationToken ct = default)
    {
        await using var db = _dbFactory.Create();
        var d = await db.ConciliacionDianDocumentos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == documentoId, ct);
        return d is null ? null : MapDoc(d);
    }

    public async Task<(ConciliacionDianDocumentoDto? Doc, string? Error)> CrearDocumentoAsync(int anio, int mes, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return (null, "No hay tenant activo."); }
        if (mes is < 1 or > 12) { return (null, "Mes invalido."); }
        if (anio is < 2000 or > 2100) { return (null, "Anio invalido."); }
        if (await _db.ConciliacionDianDocumentos.AnyAsync(d => d.Anio == anio && d.Mes == mes, ct))
        {
            return (null, $"Ya existe un documento de conciliacion para {mes:00}/{anio}.");
        }
        var n = await _db.ConciliacionDianDocumentos.CountAsync(ct) + 1;
        var doc = new ConciliacionDianDocumento
        {
            TenantId = tenantId,
            Consecutivo = $"CCD-{n:0000}",
            Anio = anio,
            Mes = mes,
            Estado = "ABIERTO",
        };
        _db.ConciliacionDianDocumentos.Add(doc);
        await _db.SaveChangesAsync(ct);
        return (MapDoc(doc), null);
    }

    // ---- Renglones ----

    public async Task<IReadOnlyList<ConciliacionDianRenglonDto>> ListRenglonesAsync(
        Guid documentoId, EstadoConciliacionDian estado, ConciliacionDianFiltro filtro, CancellationToken ct = default)
    {
        await using var db = _dbFactory.Create();
        var doc = await db.ConciliacionDianDocumentos.AsNoTracking().FirstOrDefaultAsync(d => d.Id == documentoId, ct);
        var newton = doc is null ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : await NewtonCufesPeriodoAsync(db, doc.Anio, doc.Mes, ct);
        var rows = await db.ConciliacionDianRenglones.AsNoTracking()
            .Where(r => r.DocumentoId == documentoId && r.Estado == estado)
            .OrderBy(r => r.FechaEmision).ThenBy(r => r.NombreProveedor)
            .ToListAsync(ct);
        return rows.Where(r => PasaFiltro(r, filtro)).Select(r => MapRenglon(r, Presencia(r, newton))).ToList();
    }

    public async Task<IReadOnlyDictionary<EstadoConciliacionDian, int>> ContarPorEstadoAsync(
        Guid documentoId, ConciliacionDianFiltro filtro, CancellationToken ct = default)
    {
        await using var db = _dbFactory.Create();
        var rows = await db.ConciliacionDianRenglones.AsNoTracking()
            .Where(r => r.DocumentoId == documentoId)
            .ToListAsync(ct);
        return rows.Where(r => PasaFiltro(r, filtro))
            .GroupBy(r => r.Estado)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public async Task<IReadOnlyList<ConciliacionDianRenglonDto>> ListPorAutorizarAsync(ConciliacionDianFiltro filtro, CancellationToken ct = default)
    {
        await using var db = _dbFactory.Create();
        // Estado en SQL (acota el set); la regla de "orden de compra valida" y los filtros, en memoria.
        var rows = await db.ConciliacionDianRenglones.AsNoTracking()
            .Where(r => r.Estado == EstadoConciliacionDian.Conciliar)
            .ToListAsync(ct);
        // Presencia contra NEWTON tenant-wide (esta vista cruza periodos). Los fantasmas (solo NEWTON) NO son
        // facturas DIAN por autorizar: se excluyen.
        var newton = (await db.ConciliacionDianNewtonDummies.AsNoTracking()
                .Where(n => n.Cufe != "").Select(n => n.Cufe).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return rows
            .Where(r => r.Origen != OrigenRenglonConciliacionDian.Newton)
            .Where(SinOrdenCompraValida)
            .Where(r => PasaFiltro(r, filtro))
            .OrderByDescending(r => r.FechaEmision)
            .Select(r => MapRenglon(r, Presencia(r, newton)))
            .ToList();
    }

    public async Task<IReadOnlyList<ConciliacionDianRenglonDto>> ListRenglonesPorIdsAsync(IReadOnlyCollection<Guid> ids, ConciliacionDianFiltro filtro, CancellationToken ct = default)
    {
        if (ids is null || ids.Count == 0) { return Array.Empty<ConciliacionDianRenglonDto>(); }
        await using var db = _dbFactory.Create();
        var lista = ids.Distinct().ToList();
        var rows = await db.ConciliacionDianRenglones.AsNoTracking()
            .Where(r => lista.Contains(r.Id))
            .ToListAsync(ct);
        var cufes = rows.Select(r => r.Cufe).Where(c => !string.IsNullOrEmpty(c)).Distinct().ToList();
        var newton = (await db.ConciliacionDianNewtonDummies.AsNoTracking()
                .Where(n => cufes.Contains(n.Cufe)).Select(n => n.Cufe).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return rows
            .Where(r => PasaFiltro(r, filtro))
            .Select(r => MapRenglon(r, Presencia(r, newton)))
            .ToList();
    }

    // "A autorizar" = la factura NO trae una orden de compra valida: vacia, o que no empieza por OC ni por OMP
    // (p. ej. 'PV-002650' o un consecutivo suelto). Las que ya traen OC.../OMP... no entran. (Molde legacy.)
    private static bool SinOrdenCompraValida(ConciliacionDianRenglon r)
    {
        var oc = (r.OrdenCompraSoldarco ?? "").Trim();
        if (oc.Length == 0) { return true; }
        return !oc.StartsWith("OC", StringComparison.OrdinalIgnoreCase)
            && !oc.StartsWith("OMP", StringComparison.OrdinalIgnoreCase);
    }

    // Filtro en memoria (volumenes dummy pequenos; el rango de documento por string no es traducible a SQL
    // de forma portable entre PG y SQL Server). En Fase 2, con datos reales, se movera a SQL parametrizado.
    /// <summary>
    /// Rango de fechas de emision por DIA CALENDARIO. La fecha de emision se guarda como medianoche UTC del dia
    /// (sin hora); el filtro llega como fecha local del servidor (Bogota, -05:00). Comparar instantes corria el
    /// rango un dia: "desde 15/12" excluia las facturas del 15 y "hasta 15/12" metia las del 16. Por eso se
    /// comparan solo las fechas: la de la factura en UTC y la del filtro tal como se escribio.
    /// </summary>
    public static bool EnRangoDeFechas(DateTimeOffset fechaEmision, DateTimeOffset? desde, DateTimeOffset? hasta)
    {
        var dia = fechaEmision.UtcDateTime.Date;
        if (desde is { } d && dia < d.Date) { return false; }
        if (hasta is { } h && dia > h.Date) { return false; }
        return true;
    }

    private static bool PasaFiltro(ConciliacionDianRenglon r, ConciliacionDianFiltro f)
    {
        if (!string.IsNullOrWhiteSpace(f.Proveedor))
        {
            var q = f.Proveedor.Trim();
            if (!(r.NombreProveedor.Contains(q, StringComparison.OrdinalIgnoreCase)
                  || r.NitProveedor.Contains(q, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }
        }
        if (!EnRangoDeFechas(r.FechaEmision, f.Desde, f.Hasta)) { return false; }
        if (!string.IsNullOrWhiteSpace(f.DocDesde)
            && string.Compare(r.NumFacturaProveedor, f.DocDesde.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
        {
            return false;
        }
        if (!string.IsNullOrWhiteSpace(f.DocHasta)
            && string.Compare(r.NumFacturaProveedor, f.DocHasta.Trim(), StringComparison.OrdinalIgnoreCase) > 0)
        {
            return false;
        }
        return true;
    }

    // ---- Acciones ----

    public async Task<IReadOnlyList<string>> CufesDelBotAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc,
        CancellationToken ct = default)
    {
        if (_tenant.TenantId is null) { return Array.Empty<string>(); }
        return await _db.ConciliacionDianBotDummies.AsNoTracking()
            .Where(b => b.Cufe != "" && b.FechaDoc >= desdeUtc && b.FechaDoc <= hastaUtc)
            .Select(b => b.Cufe)
            .Distinct()
            .ToListAsync(ct);
    }

    /// <summary>Largo del prefijo de CUFE que viaja en CUFES_CONOCIDOS (12 hex = 48 bits bastan, ADR-0169).</summary>
    public const int CufePrefijo = 12;

    public async Task<string> CufesConocidosAsync(int diasDesde, int diasAtras, CancellationToken ct = default)
    {
        diasDesde = Math.Max(0, diasDesde);
        diasAtras = Math.Max(0, diasAtras);
        var hoy = DateTimeOffset.UtcNow;
        var cufes = await CufesDelBotAsync(hoy.AddDays(-(diasDesde + diasAtras + 7)), hoy.AddDays(-diasDesde + 7), ct);
        return string.Join(",", cufes
            .Select(c => c.Trim().ToLowerInvariant())
            .Where(c => c.Length >= CufePrefijo)
            .Select(c => c[..CufePrefijo])
            .Distinct());
    }

    public async Task<int> ImportarDesdeBotAsync(Guid documentoId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return 0; }
        var doc = await _db.ConciliacionDianDocumentos.FirstOrDefaultAsync(d => d.Id == documentoId, ct);
        if (doc is null) { return 0; }

        // Facturas del bot DIAN (dummy) del periodo del CCD.
        var bot = await _db.ConciliacionDianBotDummies.AsNoTracking()
            .Where(b => b.FechaDoc.Year == doc.Anio && b.FechaDoc.Month == doc.Mes && b.Cufe != "")
            .ToListAsync(ct);

        // Renglones existentes del documento (TRACKED: para poder PROMOVER un fantasma si la DIAN ya trae el CUFE).
        var existentes = await _db.ConciliacionDianRenglones
            .Where(r => r.DocumentoId == documentoId)
            .ToListAsync(ct);
        var porCufe = new Dictionary<string, ConciliacionDianRenglon>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in existentes) { porCufe[r.Cufe] = r; }

        var nuevos = 0;
        var promovidos = 0;
        var ocLlenadas = 0;

        // 1) DIAN: idempotente por CUFE. Si el CUFE ya esta como FANTASMA (solo NEWTON), se PROMUEVE a DIAN
        //    (se llenan los datos de la DIAN y pasa a Origen=DIAN). Si ya era DIAN, no se pisa su trabajo.
        foreach (var b in bot)
        {
            if (porCufe.TryGetValue(b.Cufe, out var ex))
            {
                if (ex.Origen == OrigenRenglonConciliacionDian.Newton)
                {
                    AplicarDatosBot(ex, b);
                    ex.Origen = OrigenRenglonConciliacionDian.Dian;
                    promovidos++;
                }
                else if (string.IsNullOrWhiteSpace(ex.OrdenCompraSoldarco) && !string.IsNullOrWhiteSpace(b.IdCompra))
                {
                    // Renglon DIAN ya existente sin orden de compra: se completa con la que cita la factura. Nunca
                    // pisa una OC escrita a mano o por una regla (solo llena vacias).
                    ex.OrdenCompraSoldarco = b.IdCompra;
                    ocLlenadas++;
                }
                continue;
            }
            var nr = new ConciliacionDianRenglon
            {
                TenantId = tenantId,
                DocumentoId = documentoId,
                Estado = EstadoConciliacionDian.Conciliar,
                Origen = OrigenRenglonConciliacionDian.Dian,
                Cufe = b.Cufe,
            };
            AplicarDatosBot(nr, b);
            _db.ConciliacionDianRenglones.Add(nr);
            porCufe[b.Cufe] = nr;
            nuevos++;
        }

        // 2) FANTASMAS: CUFE que estan en NEWTON en el periodo (con datos parseados) y NO quedaron como renglon.
        //    Se materializan con Origen=NEWTON y los datos de NEWTON; PlataformaProveedor si tienen PDF.
        var (nDesde, nHasta) = PeriodoRango(doc.Anio, doc.Mes);
        var newton = await _db.ConciliacionDianNewtonDummies.AsNoTracking()
            .Where(n => n.Cufe != "" && n.FechaDoc >= nDesde && n.FechaDoc < nHasta)
            .ToListAsync(ct);
        foreach (var n in newton)
        {
            if (porCufe.ContainsKey(n.Cufe)) { continue; }
            _db.ConciliacionDianRenglones.Add(new ConciliacionDianRenglon
            {
                TenantId = tenantId,
                DocumentoId = documentoId,
                Estado = EstadoConciliacionDian.Conciliar,
                Origen = OrigenRenglonConciliacionDian.Newton,
                Cufe = n.Cufe,
                TipoDocDian = n.TipoDoc,
                FechaEmision = n.FechaDoc,
                NombreProveedor = n.NombreEmisor,
                NitProveedor = n.NitEmisor,
                NumFacturaProveedor = n.NumeroFactura,
                NumFacturaSoldarco = string.Empty,
                OrdenCompraSoldarco = string.Empty,
                SubtotalBruto = n.SubtotalBruto,
                DescuentoComercial = n.DescuentoComercial,
                SubtotalNeto = n.SubtotalNeto,
                IvaDescontable = n.Iva,
                TotalAntesRetenciones = n.TotalAntesRet,
                RetRetefuente = n.RetencionFuente,
                RetIca = n.RetencionIca,
                TotalFactura = n.Total,
                TipoPago = n.TipoPago,
                PlataformaProveedor = !string.IsNullOrEmpty(n.GuidPdf),
            });
            porCufe[n.Cufe] = null!; // marca de presencia; no se vuelve a leer la entidad
            nuevos++;
        }

        if (nuevos > 0 || promovidos > 0 || ocLlenadas > 0) { await _db.SaveChangesAsync(ct); }
        return nuevos;
    }

    // Copia los datos de la factura del bot DIAN al renglon (alta o promocion de un fantasma). No toca el
    // estado de trabajo (aprobacion, NumFacturaSoldarco), solo los datos del documento DIAN (OC: solo si vacia).
    private static void AplicarDatosBot(ConciliacionDianRenglon r, ConciliacionDianBotDummy b)
    {
        r.TipoDocDian = b.TipoDoc;
        r.FechaEmision = b.FechaDoc;
        r.NombreProveedor = b.NombreEmisor;
        r.NitProveedor = b.NitEmisor;
        r.NumFacturaProveedor = b.PrefijoFolio;
        // La OC solo se llena si el renglon no tiene una (un fantasma pudo recibirla a mano o por regla).
        if (string.IsNullOrWhiteSpace(r.OrdenCompraSoldarco)) { r.OrdenCompraSoldarco = b.IdCompra ?? string.Empty; }
        r.SubtotalBruto = b.SubtotalBruto;
        r.DescuentoComercial = b.DescuentoComercial;
        r.SubtotalNeto = b.Subtotal;
        r.IvaDescontable = b.Iva;
        r.TotalAntesRetenciones = b.TotalAntesRet;
        r.RetRetefuente = b.RetencionFuente;
        r.RetIca = b.RetencionIca;
        r.TotalFactura = b.Total;
        r.TipoPago = b.TipoPago;
    }

    public async Task<ConciliacionCruceResult> CruzarAsync(Guid documentoId, CancellationToken ct = default)
    {
        var renglones = await _db.ConciliacionDianRenglones
            .Where(r => r.DocumentoId == documentoId
                        && (r.Estado == EstadoConciliacionDian.Conciliar || r.Estado == EstadoConciliacionDian.Conciliado))
            .ToListAsync(ct);
        if (renglones.Count == 0) { return new(0, 0, 0); }

        // ERP (dummy): referencia normalizada -> documentos internos distintos.
        var erp = await _db.ConciliacionDianErpRefDummies.AsNoTracking().ToListAsync(ct);
        var erpLookup = erp
            .GroupBy(e => Norm(e.Referencia))
            .ToDictionary(g => g.Key, g => g.Select(x => x.DocumentoInterno).Distinct().ToList());

        // NEWTON (dummy): CUFE con representacion grafica (GuidPdf) -> habilita plataforma.
        var conPlataforma = (await _db.ConciliacionDianNewtonDummies.AsNoTracking()
                .Where(n => n.GuidPdf != "")
                .Select(n => n.Cufe)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        int cruzadas = 0, inconsistencias = 0, autoAprobadas = 0;
        foreach (var r in renglones)
        {
            var key = Norm(r.NumFacturaProveedor);
            if (erpLookup.TryGetValue(key, out var docs) && docs.Count > 0)
            {
                if (docs.Count == 1)
                {
                    r.NumFacturaSoldarco = docs[0];
                    cruzadas++;
                    // Auto-aprueba solo si el usuario NO toco el toggle (replica el "estaba vacio" del molde).
                    if (!r.AprobadaManual && !r.FacturaAprobada)
                    {
                        r.FacturaAprobada = true;
                        autoAprobadas++;
                    }
                }
                else
                {
                    r.NumFacturaSoldarco = MarcaInconsistencia;
                    inconsistencias++;
                }
            }
            // 0 coincidencias: se deja como estaba (no borra un cruce/decision previa).

            r.PlataformaProveedor = conPlataforma.Contains(r.Cufe);
            RecomputeEstado(r);
        }
        await _db.SaveChangesAsync(ct);
        return new(cruzadas, inconsistencias, autoAprobadas);
    }

    public async Task UpdateOrdenCompraAsync(Guid renglonId, string ordenCompra, CancellationToken ct = default)
    {
        var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
        await _db.RecargarAsync(r, ct);
        if (r is null) { return; }
        r.OrdenCompraSoldarco = (ordenCompra ?? string.Empty).Trim();
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateNumFacturaSoldarcoAsync(Guid renglonId, string numFactura, CancellationToken ct = default)
    {
        var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
        await _db.RecargarAsync(r, ct);
        if (r is null) { return; }
        r.NumFacturaSoldarco = (numFactura ?? string.Empty).Trim();
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsColumnValueUsedAsync(Guid documentoId, string column, Guid excludeRenglonId, string value, CancellationToken ct = default)
    {
        value = (value ?? string.Empty).Trim();
        if (value.Length == 0) { return false; }
        await using var db = _dbFactory.Create();
        var q = db.ConciliacionDianRenglones.Where(r => r.DocumentoId == documentoId && r.Id != excludeRenglonId);
        return column switch
        {
            "oc" => await q.AnyAsync(r => r.OrdenCompraSoldarco == value, ct),
            "numsol" => await q.AnyAsync(r => r.NumFacturaSoldarco == value, ct),
            _ => false,
        };
    }

    // Colores permitidos para el marcador de fila (whitelist; cualquier otro valor se trata como "sin color").
    private static readonly HashSet<string> _marcadores = new(StringComparer.OrdinalIgnoreCase)
    { "green", "yellow", "red", "blue", "gray", "purple", "orange" };

    public async Task SetMarkerColorAsync(Guid renglonId, string? color, CancellationToken ct = default)
    {
        var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
        await _db.RecargarAsync(r, ct);
        if (r is null) { return; }
        var c = color?.Trim().ToLowerInvariant();
        r.MarkerColor = !string.IsNullOrEmpty(c) && _marcadores.Contains(c) ? c : null; // "" o invalido => limpia
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetMarkerNoteAsync(Guid renglonId, string? note, CancellationToken ct = default)
    {
        var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
        await _db.RecargarAsync(r, ct);
        if (r is null) { return; }
        var n = note?.Trim();
        // "" o solo espacios => limpia la observacion. Tope defensivo de 500 chars (es una nota corta de fila).
        r.MarkerNote = string.IsNullOrEmpty(n) ? null : SurrogateText.SafeTruncate(n, 500);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetAssigneeAsync(Guid renglonId, Guid? tenantUserId, CancellationToken ct = default)
    {
        var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
        await _db.RecargarAsync(r, ct);
        if (r is null) { return; }
        var prev = r.AssignedTenantUserId;
        r.AssignedTenantUserId = tenantUserId;
        // Historial: un direccionamiento solo cuenta cuando se asigna a un usuario REAL y DISTINTO del anterior
        // (evita doble conteo). Al direccionar, el documento deja de estar "rechazado".
        if (tenantUserId is Guid uid && uid != prev)
        {
            await _hist.RegistrarAsync(renglonId, uid, null, ConciliacionAsignacionAccion.Asignado, ct);
            r.Rechazado = false;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task ToggleAprobadaAsync(Guid renglonId, bool aprobada, CancellationToken ct = default)
    {
        var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
        await _db.RecargarAsync(r, ct);
        if (r is null) { return; }
        r.FacturaAprobada = aprobada;
        r.AprobadaManual = true; // decision del usuario: el cruce ya no la pisa.
        RecomputeEstado(r);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetSeleccionAsync(IReadOnlyList<Guid> renglonIds, bool seleccionado, CancellationToken ct = default)
    {
        if (renglonIds.Count == 0) { return; }
        var rows = await _db.ConciliacionDianRenglones.Where(r => renglonIds.Contains(r.Id)).ToListAsync(ct);
        foreach (var r in rows) { r.Seleccionado = seleccionado; }
        await _db.SaveChangesAsync(ct);
    }

    // Secuencia RADIAN que se radica: 030 (acuse) -> 032 (recibo del bien/servicio) -> 033 (aceptacion expresa).
    private static readonly (string Tipo, Func<ConciliacionDianRenglon, bool> YaHecho, Action<ConciliacionDianRenglon> Marcar)[] _secuenciaRadian =
    {
        ("ACUSE_DE_RECIBO",       r => r.Evento30, r => r.Evento30 = true),
        ("RECIBO_DE_PRESTACION",  r => r.Evento32, r => r.Evento32 = true),
        ("ACEPTACION_EXPRESA",    r => r.Evento33, r => r.Evento33 = true),
    };

    public async Task<ConciliacionRadicacionResult> RadicarEventosAsync(
        Guid documentoId, IReadOnlyList<Guid> renglonIds, bool simular, CancellationToken ct = default)
    {
        var q = _db.ConciliacionDianRenglones.Where(r => r.DocumentoId == documentoId);
        q = renglonIds.Count > 0 ? q.Where(r => renglonIds.Contains(r.Id)) : q.Where(r => r.Seleccionado);
        var rows = await q.ToListAsync(ct);

        // EventId de NEWTON por CUFE (poblado por la ingesta). Sin EventId no se puede radicar.
        var cufes = rows.Select(r => r.Cufe).Distinct().ToList();
        var eventIdPorCufe = await _db.ConciliacionDianNewtonDummies
            .Where(n => cufes.Contains(n.Cufe) && n.EventId != "")
            .Select(n => new { n.Cufe, n.EventId })
            .ToDictionaryAsync(x => x.Cufe, x => x.EventId, ct);

        int elegibles = 0, enviados = 0, fallidos = 0, sinPlataforma = 0, sinEventId = 0;
        var changed = false;

        if (!simular && _sender is null)
        {
            return new(0, 0, 0, 0, 0, false, "Envio real no disponible (proveedor integrador sin configurar).");
        }

        foreach (var r in rows)
        {
            if (!r.FacturaAprobada) { continue; }
            if (!r.PlataformaProveedor) { sinPlataforma++; continue; }
            var pendientes = _secuenciaRadian.Where(e => !e.YaHecho(r)).ToList();
            if (pendientes.Count == 0) { continue; }
            elegibles++;

            if (!eventIdPorCufe.TryGetValue(r.Cufe, out var eventId) || string.IsNullOrWhiteSpace(eventId))
            {
                sinEventId++;
                continue;
            }

            foreach (var e in pendientes)
            {
                if (simular) { enviados++; continue; } // DRY-RUN: cuenta lo que se enviaria; NO llama a NEWTON ni marca.

                var (ok, _) = await _sender!.SendEventAsync(eventId, e.Tipo, ct);
                if (ok) { e.Marcar(r); enviados++; changed = true; } else { fallidos++; }
            }
        }

        if (changed) { await _db.SaveChangesAsync(ct); }
        return new(elegibles, enviados, fallidos, sinPlataforma, sinEventId, simular, null);
    }

    // Estado derivado: Buzon/Procesado (ramas del molde) se respetan; el nucleo mueve Conciliar<->Conciliado
    // segun si el renglon esta cruzado limpio Y aprobado.
    private static void RecomputeEstado(ConciliacionDianRenglon r)
    {
        if (r.Estado is EstadoConciliacionDian.Buzon or EstadoConciliacionDian.Procesado) { return; }
        var cruzadoLimpio = !string.IsNullOrEmpty(r.NumFacturaSoldarco) && r.NumFacturaSoldarco != MarcaInconsistencia;
        r.Estado = (cruzadoLimpio && r.FacturaAprobada)
            ? EstadoConciliacionDian.Conciliado
            : EstadoConciliacionDian.Conciliar;
    }

    // ---- Seed dummy (Fase 1) ----

    public async Task<string> SeedDummyAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return "No hay tenant activo."; }
        if (await _db.ConciliacionDianDocumentos.AnyAsync(ct))
        {
            return "El modulo ya tiene datos para este tenant (seed idempotente: no se duplico nada).";
        }

        var hoy = DateTimeOffset.UtcNow;
        var anio = hoy.Year;
        var mes = hoy.Month;
        var baseFecha = new DateTimeOffset(anio, mes, 5, 0, 0, 0, TimeSpan.Zero);

        // 6 facturas del bot DIAN (dummy): 4 cruzaran limpio, 1 con inconsistencia (2 docs ERP), 1 sin cruce.
        var proveedores = new[]
        {
            ("Suministros Andinos SAS", "900123456", "FE-1001", "12345.00"),
            ("Ferreteria El Tornillo Ltda", "830987654", "FE-2002", "8900.00"),
            ("Distribuciones La 80", "901555222", "FAV-3050", "23400.00"),
            ("Aceros y Perfiles SA", "860333111", "SETP-4110", "56000.00"),
            ("Papeleria Central", "800111999", "FE-5500", "3200.00"),   // inconsistencia
            ("Transportes del Sur", "901777888", "FE-6600", "14100.00"), // sin cruce en ERP
        };
        var i = 0;
        foreach (var (nombre, nit, folio, subtotal) in proveedores)
        {
            var sub = decimal.Parse(subtotal, System.Globalization.CultureInfo.InvariantCulture);
            var iva = Math.Round(sub * 0.19m, 2);
            _db.ConciliacionDianBotDummies.Add(new ConciliacionDianBotDummy
            {
                TenantId = tenantId,
                Cufe = $"CUFE-{anio}{mes:00}-{i:000}",
                TipoDoc = "Factura electronica",
                FechaDoc = baseFecha.AddDays(i),
                NombreEmisor = nombre,
                NitEmisor = nit,
                PrefijoFolio = folio,
                IdCompra = $"OC-{7000 + i}",
                SubtotalBruto = sub,
                DescuentoComercial = 0m,
                Subtotal = sub,
                Iva = iva,
                TotalAntesRet = sub + iva,
                RetencionFuente = Math.Round(sub * 0.025m, 2),
                RetencionIca = Math.Round(sub * 0.007m, 2),
                Total = sub + iva - Math.Round(sub * 0.025m, 2) - Math.Round(sub * 0.007m, 2),
                TipoPago = i % 2 == 0 ? "Contado" : "Credito",
                ProveedorTecnologico = "Proveedor Tecnologico SAS",
            });
            i++;
        }

        // ERP (dummy): referencias que emparejan las 4 primeras (1 doc c/u) y la 5a con 2 docs (inconsistencia).
        void Erp(string reff, string doc) => _db.ConciliacionDianErpRefDummies.Add(
            new ConciliacionDianErpRefDummy { TenantId = tenantId, Referencia = reff, DocumentoInterno = doc });
        Erp("FE-1001", "COMP-0001");
        Erp("FE-2002", "COMP-0002");
        Erp("FAV-3050", "COMP-0003");
        Erp("SETP-4110", "COMP-0004");
        Erp("FE-5500", "COMP-0005");
        Erp("FE-5500", "COMP-0099"); // segundo doc para la misma factura -> Inconsistencia!
        // FE-6600 no existe en ERP -> sin cruce.

        // NEWTON (dummy): las 4 que cruzan limpio tienen representacion grafica (plataforma SI); las otras no.
        void Newton(int idx, bool conPdf) => _db.ConciliacionDianNewtonDummies.Add(new ConciliacionDianNewtonDummy
        {
            TenantId = tenantId,
            Cufe = $"CUFE-{anio}{mes:00}-{idx:000}",
            GuidPdf = conPdf ? Guid.NewGuid().ToString("N") : string.Empty,
            EventId = conPdf ? $"EVT-{idx:000}" : string.Empty,
        });
        for (var k = 0; k < 6; k++) { Newton(k, conPdf: k < 4); }

        // Reglas del "cruce estandar" (motor configurable): mismo cruce que hace Cruzar, pero editable y con
        // simulacion. Idempotente por nombre. Sembrarlas deja al tenant demo listo para "Aplicar reglas".
        var nombresRegla = new HashSet<string>(await _db.ConciliacionRules.Select(r => r.Name).ToListAsync(ct), StringComparer.OrdinalIgnoreCase);
        if (nombresRegla.Contains(ConciliacionRuleSeed.NombreNewtonAnterior)) { nombresRegla.Add(ConciliacionRuleSeed.NombreNewton); }
        var ordenRegla = 0;
        foreach (var (name, kind, json) in ConciliacionRuleSeed.CruceEstandar())
        {
            if (nombresRegla.Contains(name)) { continue; }
            _db.ConciliacionRules.Add(new ConciliacionRule
            {
                TenantId = tenantId,
                Name = name,
                Kind = kind,
                Enabled = true,
                SortOrder = ordenRegla++,
                DefinitionJson = json,
            });
        }

        await _db.SaveChangesAsync(ct);

        // Crea el CCD del mes, importa del bot y cruza (deja la logica ya ejercitada al abrir el modulo).
        var (doc, err) = await CrearDocumentoAsync(anio, mes, ct);
        if (err is not null || doc is null) { return $"Fuentes dummy sembradas, pero no se creo el CCD: {err}"; }
        var importadas = await ImportarDesdeBotAsync(doc.Id, ct);
        var cruce = await CruzarAsync(doc.Id, ct);

        // Fidelidad al molde: siembra 2 renglones en Buzon y 1 en Procesado (ramas heredadas del molde) para
        // que sus pestanas no salgan vacias.
        SeedRenglonEstado(tenantId, doc.Id, EstadoConciliacionDian.Buzon, "Comercial Buzon 1", "901010101", "BZ-01", baseFecha);
        SeedRenglonEstado(tenantId, doc.Id, EstadoConciliacionDian.Buzon, "Comercial Buzon 2", "901020202", "BZ-02", baseFecha.AddDays(1));
        SeedRenglonEstado(tenantId, doc.Id, EstadoConciliacionDian.Procesado, "Comercial Procesado 1", "901030303", "PR-01", baseFecha.AddDays(2));
        await _db.SaveChangesAsync(ct);

        return $"Seed dummy OK: CCD {doc.Consecutivo} ({mes:00}/{anio}), {importadas} importadas, "
             + $"{cruce.Cruzadas} cruzadas, {cruce.Inconsistencias} inconsistencia(s), {cruce.AutoAprobadas} auto-aprobadas.";
    }

    private void SeedRenglonEstado(Guid tenantId, Guid docId, EstadoConciliacionDian estado,
        string proveedor, string nit, string folio, DateTimeOffset fecha)
    {
        _db.ConciliacionDianRenglones.Add(new ConciliacionDianRenglon
        {
            TenantId = tenantId,
            DocumentoId = docId,
            Estado = estado,
            Cufe = $"CUFE-{estado}-{folio}",
            TipoDocDian = "Factura electronica",
            FechaEmision = fecha,
            NombreProveedor = proveedor,
            NitProveedor = nit,
            NumFacturaProveedor = folio,
            NumFacturaSoldarco = estado == EstadoConciliacionDian.Procesado ? "COMP-9000" : string.Empty,
            OrdenCompraSoldarco = string.Empty,
            SubtotalBruto = 10000m,
            SubtotalNeto = 10000m,
            IvaDescontable = 1900m,
            TotalAntesRetenciones = 11900m,
            TotalFactura = 11900m,
            TipoPago = "Contado",
            FacturaAprobada = estado == EstadoConciliacionDian.Procesado,
            PlataformaProveedor = estado == EstadoConciliacionDian.Procesado,
            Evento30 = estado == EstadoConciliacionDian.Procesado,
            Evento32 = estado == EstadoConciliacionDian.Procesado,
            Evento33 = estado == EstadoConciliacionDian.Procesado,
        });
    }

    // ---- Mapeo ----

    private static ConciliacionDianDocumentoDto MapDoc(ConciliacionDianDocumento d) =>
        new(d.Id, d.Consecutivo, d.Anio, d.Mes, d.Estado, d.CreatedAt);

    private static ConciliacionDianRenglonDto MapRenglon(ConciliacionDianRenglon r, PresenciaConciliacionDian presencia) =>
        new(r.Id, r.Estado, r.TipoDocDian, r.FechaEmision, r.NombreProveedor, r.NitProveedor,
            r.NumFacturaProveedor, r.NumFacturaSoldarco, r.OrdenCompraSoldarco, r.SubtotalBruto,
            r.DescuentoComercial, r.SubtotalNeto, r.IvaDescontable, r.TotalAntesRetenciones, r.RetRetefuente,
            r.RetIca, r.TotalFactura, r.TipoPago, r.FacturaAprobada, r.PlataformaProveedor, r.RutEscaneado,
            r.Evento30, r.Evento31, r.Evento32, r.Evento33, r.Evento34, r.Seleccionado, r.Cufe, r.MarkerColor,
            r.MarkerNote, r.AssignedTenantUserId, r.Rechazado, r.Origen, presencia);

    // Presencia DIAN vs NEWTON de un renglon, dado el conjunto de CUFE que estan en NEWTON (del periodo).
    // Origen=NEWTON => fantasma (solo NEWTON). Origen=DIAN => Ambos si su CUFE esta en NEWTON, si no SoloDian.
    private static PresenciaConciliacionDian Presencia(ConciliacionDianRenglon r, HashSet<string> newtonCufes) =>
        r.Origen == OrigenRenglonConciliacionDian.Newton
            ? PresenciaConciliacionDian.SoloNewton
            : (newtonCufes.Contains(r.Cufe) ? PresenciaConciliacionDian.Ambos : PresenciaConciliacionDian.SoloDian);

    // CUFE que estan en NEWTON dentro de un periodo (Anio/Mes), por FechaDoc. Case-insensitive para el cruce.
    // Comparacion por RANGO (no EXTRACT): las filas sin fecha parseada quedan en '-infinity' y EXTRACT(year)
    // desbordaria el int (PG 22003); el rango las descarta sin tocar la funcion.
    private static async Task<HashSet<string>> NewtonCufesPeriodoAsync(IApplicationDbContext db, int anio, int mes, CancellationToken ct)
    {
        var (desde, hasta) = PeriodoRango(anio, mes);
        return (await db.ConciliacionDianNewtonDummies.AsNoTracking()
                .Where(n => n.Cufe != "" && n.FechaDoc >= desde && n.FechaDoc < hasta)
                .Select(n => n.Cufe).ToListAsync(ct))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    // Rango [primer dia del mes, primer dia del mes siguiente) en UTC, para filtrar por periodo sin EXTRACT.
    private static (DateTimeOffset Desde, DateTimeOffset Hasta) PeriodoRango(int anio, int mes)
    {
        var desde = new DateTimeOffset(anio, mes, 1, 0, 0, 0, TimeSpan.Zero);
        return (desde, desde.AddMonths(1));
    }
}
