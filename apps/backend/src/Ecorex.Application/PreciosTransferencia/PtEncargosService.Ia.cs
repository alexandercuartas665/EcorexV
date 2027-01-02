using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>La IA vista desde un encargo: que esta encendido, a donde van los datos y que archivos puede leer.</summary>
public sealed record PtIaEncargoDto(PtOpcionesIa Opciones, string? Destino, string? Problema, IReadOnlyList<(Guid Id, string Nombre)> Archivos)
{
    public bool Lista => Problema is null && Destino is not null;
}

public partial interface IPtEncargosService
{
    /// <summary>Null: la IA esta apagada en los parametros del ano o quien pregunta no es de la firma.</summary>
    Task<PtIaEncargoDto?> IaAsync(Guid id, CancellationToken ct = default);
    /// <summary>La IA reescribe el borrador de la plantilla (RN-PT-83 y 84). Si falla, la seccion queda como estaba.</summary>
    Task<PtResult> RedactarConIaAsync(Guid id, string codigo, long version, CancellationToken ct = default);
    /// <summary>Segunda opinion sobre el F-C3 guardado (RN-PT-60). Solo consulta: no cambia la eleccion.</summary>
    Task<PtResult> RevisarMetodoConIaAsync(Guid id, long version, string clave, CancellationToken ct = default);
    /// <summary>Lee las cifras de un archivo del expediente. Todas quedan por validar (RN-PT-45).</summary>
    Task<PtResult> LeerEstadosConIaAsync(Guid id, long version, Guid archivoId, CancellationToken ct = default);
}

/// <summary>Funciones con IA (RN-PT-45, 60, 83 y 84). La llamada va siempre fuera del guardado: nada queda a medias si falla.</summary>
public sealed partial class PtEncargosService
{
    private const int MaxArchivoIa = 15 * 1024 * 1024;
    private const int MaxRevisionIa = 8000;
    private const string PidenIa = "Solo el documentador o el gerente usan la IA del encargo";

    private static string? MimeIa(string nombre) => Path.GetExtension(nombre).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        _ => null,
    };

    private static string SalidaIa(PtOpcionesIa o) => o.ConNombres ? "con nombres e identificaciones" : "sin nombres ni identificaciones";
    private static string ApagadaIa(int ag, string que) => $"{que} con IA est\u00e1 apagado en los par\u00e1metros del AG {ag}";

    private async Task<IReadOnlyList<PtArchivo>> LegiblesAsync(Guid id, CancellationToken ct)
        => (await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == id && a.MovidoAArchivoId == null && a.Bytes <= MaxArchivoIa).ToListAsync(ct))
            .Where(a => !PtEmisionReglas.Interno(a) && MimeIa(a.Nombre) is not null).GroupBy(a => a.Numero).Select(g => g.MaxBy(a => a.VersionArchivo)!).OrderBy(a => a.Numero).ToList();

    public async Task<PtIaEncargoDto?> IaAsync(Guid id, CancellationToken ct = default)
    {
        if ((await YoAsync(ct)).Rol is null || await db.PtEncargos.AsNoTracking().Where(e => e.Id == id).Select(e => (int?)e.AnioGravable).FirstOrDefaultAsync(ct) is not int ag
            || (await ReglasAsync(ct)).FirstOrDefault(r => r.AnioGravable == ag)?.Ia is not { } o || !(o.Redactar || o.Metodo || o.Eeff)) { return null; }
        var e = await ia.EstadoAsync(o.AgenteId, ct);
        return new PtIaEncargoDto(o, e.Destino, e.Problema, o.Eeff ? (await LegiblesAsync(id, ct)).Select(a => (a.Id, $"RI-{a.Numero:00} {a.Nombre}")).ToList() : []);
    }

    private static IReadOnlyList<PtIaNombre> NombresIa(PtOpcionesIa o, PtEncargo e, string cliente, string nit)
        => o.ConNombres ? [] : PtIaReglas.Nombres(cliente, nit, e.Matriz, e.Vinculados.OrderBy(v => v.Orden).Select(v => (v.Nombre, v.TaxId)));

    /// <summary>La falla queda en la bitacora del encargo; el detalle del proveedor, solo en el registro tecnico.</summary>
    private async Task<PtResult> FallaIaAsync(Guid id, string que, string destino, string falla, string sigue, CancellationToken ct)
    {
        await EditarAsync(id, await VersionDeAsync(id, ct), Captura, PidenIa, false, (_, _) => Cambio.Con($"IA, {que}: no se complet\u00f3{(destino.Length > 0 ? $" con {destino}" : "")}. {Mayus(falla)}. No cambi\u00f3 nada"), ct, matriz: false);
        return PtResult.Mal($"{Mayus(falla)}. {sigue}");
    }

    private static string Mayus(string s) => char.ToUpper(s[0], Co) + s[1..];
    private Task<long> VersionDeAsync(Guid id, CancellationToken ct) => db.PtEncargos.AsNoTracking().Where(e => e.Id == id).Select(e => e.Version).FirstAsync(ct);

    private static string AvisoOrden(bool orden) => orden ? ". Ojo: el expediente trae un texto que parece una instrucci\u00f3n para la IA; se envi\u00f3 solo como dato (RN-PT-83)" : "";
    private static string AvisoCifras(IReadOnlyList<string> sin) => sin.Count == 0 ? "" : $". {sin.Count} cifra(s) sin respaldo en los datos quedaron por validar: {string.Join(", ", sin.Distinct().Take(5))}";

    // ============================================== Redactar ==============================================

    public async Task<PtResult> RedactarConIaAsync(Guid id, string codigo, long version, CancellationToken ct = default)
    {
        var maestro = PtMaestro.Es(codigo);
        var yo = await YoAsync(ct);
        if (!Puede(yo, Captura)) { return PtResult.Mal($"{PidenIa}. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await DocAsync(id, maestro, ct) is not { } d) { return PtResult.Mal("Encargo no encontrado."); }
        var (e, o) = (d.X.E, d.F.Reglas.Ia);
        if (!o.Redactar) { return PtResult.Mal(ApagadaIa(e.AnioGravable, "Redactar")); }
        if (e.Estado == PtEncargoEstado.Borrador) { return PtResult.Mal("Active el encargo antes de escribir el documento"); }
        if (PtEncargoTextos.SoloLectura(e.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: queda en solo consulta"); }
        if (!d.Aplica) { return PtResult.Mal($"Este encargo no est\u00e1 obligado a {d.Nombre}"); }

        // Las mismas condiciones antes de gastar cupo y al guardar: mientras la IA escribe, otra persona pudo trabajar.
        string? Impide(PtSeccionDto? x) => x is null ? SinSeccion : x.Version != version ? OtroGuardo
            : x.Estado is not (PtSeccionEstado.Pendiente or PtSeccionEstado.Borrador) && !x.Desactualizada ? $"La secci\u00f3n {codigo} ya est\u00e1 escrita y al d\u00eda: ed\u00edtela"
            : x.Faltan.Select(i => i.Texto).ToList() is { Count: > 0 } f ? $"La secci\u00f3n {codigo} no se redacta (RN-PT-85): {string.Join("; ", f)}" : null;
        var previa = Secciones(d, d.Suyas(await db.PtDocumentoSecciones.AsNoTracking().Where(s => s.EncargoId == id).ToListAsync(ct))).FirstOrDefault(s => s.Nodo.Codigo == codigo);
        if (Impide(previa) is string no) { return PtResult.Mal(no); }

        var (n, foto) = (previa!.Nodo, PtDocumentoReglas.Foto(previa.Nodo, d.Datos));
        var sobre = PtIaReglas.Seccion(n.Titulo, n.Norma, n.Protocolo, PtDocumentoReglas.Redactar(n, d.Datos), NombresIa(o, e, d.X.Cliente, d.X.Nit));
        var r = await ia.PedirAsync(o.AgenteId, PtIaReglas.SistemaSeccion, sobre.Datos, "pt-redactar", ct: ct);
        var x = r.Falla is null ? PtIaReglas.Abrir(r.Texto, sobre) : new PtIaAbierta(r.Falla, "", []);
        var falla = x.Falla ?? (x.Texto.Length > MaxTexto ? "el texto que devolvi\u00f3 la IA es demasiado largo" : null);
        if (falla is not null) { return await FallaIaAsync(id, $"secci\u00f3n {codigo}", r.Destino, falla, $"La secci\u00f3n {codigo} qued\u00f3 como estaba: reintente o use el borrador de la plantilla", ct); }

        return await EnDocumentoAsync(id, Captura, Redactan, (d2, filas, quien) =>
        {
            if (Impide(Secciones(d2, filas).FirstOrDefault(s => s.Nodo.Codigo == codigo)) is string m) { return Cambio.Mal(m); }
            if (PtDocumentoReglas.Foto(n, d2.Datos) != foto) { return Cambio.Mal($"Los datos de la secci\u00f3n {codigo} cambiaron mientras la IA escrib\u00eda: no se guard\u00f3. P\u00eddala de nuevo"); }
            var s = filas.FirstOrDefault(y => y.Codigo == codigo);
            if (s is null) { db.PtDocumentoSecciones.Add(s = new PtDocumentoSeccion { TenantId = d2.X.E.TenantId, EncargoId = id, Codigo = codigo }); }
            (s.DatosJson, s.DeIa) = (foto, true);
            var accion = $"Redactada con IA, {r.Destino}";
            Escribir(s, PtSeccionEstado.Borrador, x.Texto, accion[..Math.Min(200, accion.Length)], quien);
            return Cambio.Con($"Documento: borrador de IA de la secci\u00f3n {codigo} con {r.Destino}; los datos de la secci\u00f3n salieron {SalidaIa(o)}{AvisoCifras(x.SinRespaldo)}{AvisoOrden(PtIaReglas.PareceOrden(sobre.Datos))}");
        }, ct, maestro: maestro);
    }

    // ============================================== Metodo ==============================================

    public async Task<PtResult> RevisarMetodoConIaAsync(Guid id, long version, string clave, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, Captura)) { return PtResult.Mal($"{PidenIa}. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await DocAsync(id, ct) is not { } d) { return PtResult.Mal("Encargo no encontrado."); }
        var (e, o) = (d.X.E, d.F.Reglas.Ia);
        if (!o.Metodo) { return PtResult.Mal(ApagadaIa(e.AnioGravable, "Revisar el m\u00e9todo")); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        if (PtEncargoTextos.SoloLectura(e.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: queda en solo consulta"); }
        if (d.F.Analisis.FirstOrDefault(z => z.Clave == clave) is not { } z) { return PtResult.Mal("Ese tipo ya no se documenta: vuelva a abrir el an\u00e1lisis"); }
        if (z.EsPrestamo) { return PtResult.Mal("Un pr\u00e9stamo se analiza siempre con PC sobre la tasa de inter\u00e9s"); }
        if (z.Analisis is not { MetodoEn: DateTimeOffset guardado } a) { return PtResult.Mal("Guarde primero el F-C3: la IA revisa la elecci\u00f3n guardada"); }

        var criterios = new[] { a.CriterioHechos, a.CriterioInformacion, a.CriterioComparabilidad, a.CriterioAjustes };
        var sobre = PtIaReglas.Sobre(new
        {
            anioGravable = e.AnioGravable,
            tipoDeOperacion = PtEncargoTextos.Tipo(z.Tipo),
            operaciones = z.Operaciones.Select(op => new { monto = Pesos(op.Monto), vinculado = e.Vinculados.FirstOrDefault(v => v.Id == op.VinculadoId)?.Nombre, pais = e.Vinculados.FirstOrDefault(v => v.Id == op.VinculadoId)?.Pais }),
            metodoElegido = $"{a.Metodo}, {PtEncargoTextos.Metodos.GetValueOrDefault(a.Metodo ?? "")}",
            indicador = a.Pli is null ? null : $"{a.Pli}, {PtEncargoTextos.Indicadores.GetValueOrDefault(a.Pli)}",
            parteAnalizada = a.Parte == 1 ? "compa\u00f1\u00eda colombiana" : "vinculado del exterior",
            justificacion = PtAnalisisReglas.Criterios.Select((c, i) => new { criterio = c.Nombre, respuesta = criterios[i] }),
            metodosDescartados = PtAnalisisReglas.Descartes(a).Select(x => new { metodo = $"{x.Key}, {PtEncargoTextos.Metodos.GetValueOrDefault(x.Key)}", motivo = x.Value }),
        }, NombresIa(o, e, d.X.Cliente, d.X.Nit));
        var r = await ia.PedirAsync(o.AgenteId, PtIaReglas.SistemaMetodo, sobre.Datos, "pt-metodo", ct: ct);
        var x = r.Falla is null ? PtIaReglas.Abrir(r.Texto, sobre) : new PtIaAbierta(r.Falla, "", []);
        var falla = x.Falla ?? (x.Texto.Length > MaxRevisionIa ? "el texto que devolvi\u00f3 la IA es demasiado largo" : null);
        if (falla is not null) { return await FallaIaAsync(id, $"revisi\u00f3n del m\u00e9todo de {PtEncargoTextos.Tipo(z.Tipo)}", r.Destino, falla, "La elecci\u00f3n del m\u00e9todo qued\u00f3 como estaba: reintente", ct); }

        return await EnAnalisisAsync(id, await VersionDeAsync(id, ct), clave, (_, a2, _) =>
        {
            if (a2.MetodoEn != guardado) { return Cambio.Mal("El F-C3 se guard\u00f3 de nuevo mientras la IA lo revisaba: p\u00eddala otra vez"); }
            (a2.RevisionIa, a2.RevisionIaSobre, a2.RevisionIaPor, a2.RevisionIaEn) = (x.Texto, a2.Pli is null ? a2.Metodo : $"{a2.Metodo} con {a2.Pli}", yo.Nombre, reloj.Ahora());
            return Cambio.Con($"la IA revis\u00f3 la elecci\u00f3n de {a2.RevisionIaSobre} con {r.Destino}, solo como consulta (RN-PT-60); los datos salieron {SalidaIa(o)}{AvisoOrden(PtIaReglas.PareceOrden(sobre.Datos))}");
        }, ct);
    }

    // ============================================== Estados financieros ==============================================

    public async Task<PtResult> LeerEstadosConIaAsync(Guid id, long version, Guid archivoId, CancellationToken ct = default)
    {
        var yo = await YoAsync(ct);
        if (!Puede(yo, Captura)) { return PtResult.Mal($"{PidenIa}. Usuario actual: {PtParametrosService.RolTexto(yo.Rol)}"); }
        if (await FotoAsync(id, ct) is not { } f) { return PtResult.Mal("Encargo no encontrado."); }
        var (e, o) = (f.E, f.Reglas.Ia);
        if (!o.Eeff) { return PtResult.Mal(ApagadaIa(e.AnioGravable, "Leer los estados financieros")); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        if (PtEncargoTextos.SoloLectura(e.Estado)) { return PtResult.Mal($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLower(Co)}: queda en solo consulta"); }
        if ((await LegiblesAsync(id, ct)).FirstOrDefault(a => a.Id == archivoId) is not { } archivo) { return PtResult.Mal("Elija un PDF o una imagen del expediente, de hasta 15 MB"); }
        var ri = $"RI-{archivo.Numero:00} {archivo.Nombre}";
        if (await archivos.OpenReadAsync(archivo.StoredFileId, ct) is not { } s) { return PtResult.Mal($"El archivo {ri} no est\u00e1 disponible"); }
        using var copia = new MemoryStream();
        await using (s.Content) { await s.Content.CopyToAsync(copia, ct); }

        var r = await ia.PedirAsync(o.AgenteId, PtIaReglas.SistemaEeff, PtIaReglas.Sobre(new { anioGravable = e.AnioGravable }, []).Datos, "pt-eeff", new PtIaArchivo(archivo.Nombre, MimeIa(archivo.Nombre)!, copia.ToArray()), ct);
        var (falla, leidas) = r.Falla is null ? PtIaReglas.Leer(r.Texto) : (r.Falla, []);
        if (falla is not null) { return await FallaIaAsync(id, $"lectura de {ri}", r.Destino, falla, "La hoja de datos qued\u00f3 como estaba: reintente o escriba las cifras a mano", ct); }

        var filas = await db.PtEncargoCifras.Where(x => x.EncargoId == id).ToListAsync(ct);
        return await EditarAsync(id, await VersionDeAsync(id, ct), Captura, PidenIa, false, (enc, _) =>
        {
            foreach (var l in leidas)
            {
                var fila = filas.FirstOrDefault(x => x.Clave == l.Cifra);
                if (fila is null) { db.PtEncargoCifras.Add(fila = new PtEncargoCifra { TenantId = enc.TenantId, EncargoId = id, Clave = l.Cifra }); }
                // El valor en uso y su fuente no se tocan hasta que una persona valide.
                (fila.Estado, fila.ValorLeido, fila.Confianza) = (PtCifraEstado.PorValidar, l.Valor, l.Confianza);
                fila.FuenteLeida = Clip($"{ri}{(l.Pagina is null ? "" : $", p\u00e1gina {l.Pagina}")}{(l.Renglon is null ? "" : $", rengl\u00f3n \"{l.Renglon}\"")} (en {l.Unidad})", 300);
            }
            var faltan = Cifras.Where(c => leidas.All(l => l.Cifra != c.Key)).Select(c => c.Value.ToLower(Co)).ToList();
            return Cambio.Con($"Hoja de datos: la IA ley\u00f3 {leidas.Count} cifra(s) de {ri} con {r.Destino}; el archivo sali\u00f3 completo. Quedan por validar (RN-PT-45){(faltan.Count > 0 ? $". No encontr\u00f3: {string.Join(", ", faltan)}" : "")}");
        }, ct, matriz: false);
    }
}
