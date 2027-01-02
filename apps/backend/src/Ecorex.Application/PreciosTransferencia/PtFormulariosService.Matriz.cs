using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Matriz por plantilla Excel: descargarla, ver que trae el archivo y confirmarlo. Al enviar el formulario, las filas del archivo son la matriz.</summary>
public sealed partial class PtFormulariosService
{
    private static readonly System.Globalization.CultureInfo Co = System.Globalization.CultureInfo.GetCultureInfo("es-CO");
    public const string CampoMatriz = "matrizXls";
    private const string TipoXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public async Task<FileStorageStream?> PlantillaAsync(Guid encargoId, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q) { return null; }
        if (q.EsCliente ? e.Estado == PtEncargoEstado.Borrador || !q.Abre(e.Id, PtForm.MAT) : q.Yo.Rol is null) { return null; }
        e = await ConMatrizAsync(e.Id, ct);
        var ins = (await PtInsumos.CargarAsync(db, encargoId, false, ct))!;
        if (!q.EsCliente) { await OcultarBorradoresAsync(ins, ct); }
        var d = ins.De(PtForm.MAT).Datos();
        // El cliente que ya cargo su archivo sigue sobre lo suyo, aunque el encargo aun no lo tenga.
        var mat = ins.De(PtForm.MAT);
        var borrador = q.EsCliente && EnManosDelCliente(mat.Estado) ? (await MatrizPorAplicarAsync(e, mat, await UltimaVersionAsync(mat, ct), ct)).Libro : null;
        var cuadre = new Dictionary<string, decimal>();
        foreach (var (campo, _) in PtMatrizExcel.Cuadre) { if (PtEncargosService.TryPesos(PtFormReglas.Texto(d, campo), out var n) && n > 0) { cuadre[campo] = n; } }
        var bytes = PtMatrizExcel.Escribir(new PtMatLibro(e.Codigo,
            borrador?.Vinculados ?? e.Vinculados.OrderBy(v => v.Orden).Select(v => new PtMatVinculado(v.Nombre, v.Pais, v.TipoVinculacion, v.TaxId, v.Ciudad)).ToList(),
            borrador?.Operaciones ?? PtMatrizReglas.Filas(e).Zip(e.Operaciones.OrderBy(o => o.Orden).ThenBy(o => o.Id), (f, o) => new PtMatOperacion(f.Fila, o.Id, f.Vinculado, f.Tipo, f.Monto, f.Principal, f.Tasa, f.Deducible, f.Saldo, f.Naturaleza)).ToList(),
            PtFormReglas.Filas(d, "otrosIngresos").Select(f => new PtMatConcepto(f.GetValueOrDefault("concepto") ?? "", PtEncargosService.TryPesos(f.GetValueOrDefault("monto"), out var n) ? n : 0)).Where(x => x.Concepto.Length > 0).ToList(),
            cuadre));
        return new FileStorageStream(new MemoryStream(bytes), TipoXlsx, $"plantilla-MAT-{e.Codigo}.xlsx", bytes.Length);
    }

    private async Task<PtEncargo> ConMatrizAsync(Guid id, CancellationToken ct)
    {
        var e = await db.PtEncargos.AsNoTracking().FirstAsync(x => x.Id == id, ct);
        e.Vinculados = await db.PtEncargoVinculados.AsNoTracking().Where(v => v.EncargoId == id).ToListAsync(ct);
        e.Operaciones = await db.PtEncargoOperaciones.AsNoTracking().Where(o => o.EncargoId == id).ToListAsync(ct);
        return e;
    }

    public async Task<PtMatResumenDto> LeerMatrizAsync(Guid encargoId, long version, byte[] archivo, CancellationToken ct = default)
    {
        var (s, _, error) = await ParaEscribirAsync(encargoId, PtForm.MAT, version, CampoMatriz, ct);
        if (s is null) { return PtMatResumenDto.Mal(error!); }
        var libro = LeerDe(s.E, archivo);
        if (libro.Errores.Count > 0) { return PtMatResumenDto.Mal("La plantilla tiene datos por corregir. No se carg\u00f3 nada", libro.Errores); }
        var e = await ConMatrizAsync(encargoId, ct);
        var cruce = Cruzar(e, libro);
        // Se cruza con la cifra que va a quedar: la del archivo solo entra si el cliente tiene abierto ese campo.
        var datos = s.F.Datos();
        var abiertos = await EditablesAsync(s.F, datos, s.F.Errores(), ct);
        var eeff = abiertos.Contains("egresosVinc") && libro.Cuadre.TryGetValue("egresosVinc", out var delArchivo) ? delArchivo
            : PtEncargosService.TryPesos(PtFormReglas.Texto(datos, "egresosVinc"), out var suya) ? suya : 0;
        var formularios = await db.PtFormularios.AsNoTracking().Where(f => f.EncargoId == encargoId).ToListAsync(ct);
        var otros = PtMatrizReglas.Cruce(formularios) with { EgresosEeff = eeff };
        var filas = libro.Operaciones.Select(o => new PtMatFila(o.Fila, o.Tipo, null, o.Vinculado, cruce.TaxId(o.Vinculado), o.Monto, o.Principal, o.Tasa, o.Deducible, null, null)
        {
            SinId = libro.Vinculados.FirstOrDefault(v => PtMatrizExcel.Igual(v.Nombre, o.Vinculado)) is { } lv && cruce.Vinculado(lv) is { } ya && Pt1125.DeclaradoSinId(ya),
            Saldo = o.Saldo,
            Naturaleza = o.Naturaleza,
        }).ToList();
        return new PtMatResumenDto(null, [], libro.Vinculados.Count, libro.Operaciones, PtMatrizReglas.Total(filas, PtNaturaleza.Ingreso), PtMatrizReglas.Total(filas, PtNaturaleza.Egreso),
            cruce.Diferencias, PtMatrizReglas.Validar(filas, otros, delCliente: true, s.F.Control)
                .Select(a => a.Celda.Length > 1 && a.Celda[0] is >= 'A' and <= 'I' && a.Celda[1..].All(char.IsDigit) ? a with { Celda = libro.Letras[a.Celda[0] - 'A'] + a.Celda[1..] } : a).ToList(), libro.Hojas)
        { NoCambian = PtMatrizReglas.Aparte(s.F.Def, datos, PtMatrizReglas.DelArchivo(libro)).Where(a => !abiertos.Contains(a.Campo)).ToList() };
    }

    public Task<PtGuardado> ConfirmarMatrizAsync(Guid encargoId, long version, string nombre, byte[] archivo, CancellationToken ct = default)
        => SubirAsync(encargoId, PtForm.MAT, version, CampoMatriz, nombre, new MemoryStream(archivo), async s =>
        {
            var libro = LeerDe(s.E, archivo);
            if (libro.Errores.Count > 0) { return libro.Errores[0]; }
            // Lo demas de la plantilla solo entra en los campos que el cliente tiene abiertos.
            var abiertos = await EditablesAsync(s.F, s.F.Datos(), s.F.Errores(), ct);
            void Campo(string campo, JsonNode valor) { if (abiertos.Contains(campo)) { Escribir(s, campo, valor); s.Fila.Version--; } }
            foreach (var (campo, n) in libro.Cuadre) { Campo(campo, JsonValue.Create(n.ToString("0", System.Globalization.CultureInfo.InvariantCulture))); }
            if (libro.OtrosIngresos.Count > 0)
            {
                Campo("otrosIngresos", new JsonArray([.. libro.OtrosIngresos.Select(x => new JsonObject { ["concepto"] = x.Concepto, ["monto"] = x.Monto.ToString("0", System.Globalization.CultureInfo.InvariantCulture) })]));
            }
            Escribir(s, PtFormReglas.HojasLeidas, new JsonArray([.. libro.Hojas.Select(h => (JsonNode)h)]));
            s.Fila.Version--;
            Escribir(s, PtMatrizReglas.CifrasArchivo, PtMatrizReglas.DelArchivo(libro));
            s.Fila.Version--; // todo es un solo cambio: la version sube una vez, al guardar el archivo

            Anotar(s, "El cliente carg\u00f3 la plantilla de la matriz: pasa al encargo cuando la env\u00ede");
            return null;
        }, ct);

    /// <summary>Plantilla que el cliente cargo despues de su ultimo envio; null si no hay una nueva.</summary>
    private async Task<(PtMatLibro? Libro, string? Error)> MatrizPorAplicarAsync(PtEncargo e, PtFormVivo f, PtFormularioVersion? previa, CancellationToken ct)
    {
        var id = PtFormReglas.Texto(f.Datos(), CampoMatriz);
        if (!Guid.TryParse(id, out var g) || (previa is not null && PtFormReglas.Texto(PtFormReglas.Leer(previa.DatosJson), CampoMatriz) == id)) { return (null, null); }
        if (await LibroAsync(e, g, ct) is not { } libro) { return (null, "No se pudo leer la plantilla de la matriz: c\u00e1rguela de nuevo"); }
        return libro.Errores.Count > 0 ? (null, libro.Errores[0]) : (libro, null);
    }

    private async Task<PtMatLibro?> LibroAsync(PtEncargo e, Guid archivoId, CancellationToken ct)
    {
        var guardado = await db.PtArchivos.AsNoTracking().Where(a => a.Id == archivoId && a.EncargoId == e.Id).Select(a => (Guid?)a.StoredFileId).FirstOrDefaultAsync(ct);
        if (guardado is not Guid sf || await archivos.OpenReadAsync(sf, ct) is not { } f) { return null; }
        await using var contenido = f.Content;
        using var copia = new MemoryStream();
        await contenido.CopyToAsync(copia, ct);
        return LeerDe(e, copia.ToArray());
    }

    /// <summary>Al enviar, las filas de la plantilla son la matriz del encargo. Mientras es borrador la firma no las ve.</summary>
    private async Task AplicarMatrizAsync(Sesion s, PtMatLibro libro, CancellationToken ct)
    {
        await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(x => x.Id == s.E.Id), ct); // completa el encargo que ya esta rastreado
        var e = s.E;
        var cruce = Cruzar(e, libro);
        foreach (var sobra in cruce.Sobran)
        {
            sobra.IsDeleted = true;
            sobra.DeletedAt = reloj.Ahora();
            sobra.DeletedByTenantUserId = s.Q.TenantUserId;
        }
        Volcar(db, e, libro, cruce, PtOrigen.Cliente);

        Pt1125.Numerar(e);
        if (cruce.Diferencias.Count > 0) { (e.MatrizConfirmadaEn, e.MatrizConfirmadaPor) = (null, null); }
        Anotar(s, $"Matriz tomada de la plantilla del cliente: {libro.Hojas.Count} hojas le\u00eddas, {libro.Vinculados.Count} vinculado(s) y {libro.Operaciones.Count} operaci\u00f3n(es). "
            + (cruce.Diferencias.Count > 0 ? $"Diferencias frente a lo que ten\u00eda el encargo: {string.Join("; ", cruce.Diferencias)}" : "Sin diferencias frente a lo que ten\u00eda el encargo"));
        var alcance = await RecalcularAsync(s, ct);
        if (cruce.Diferencias.Count > 0 && e.GerenteId is Guid g)
        {
            db.Notifications.Add(PtTareas.Aviso(e, g, $"{e.Codigo}: la matriz del cliente trae {cruce.Diferencias.Count} diferencia(s)", string.Join(". ", cruce.Diferencias.Take(3).Concat(alcance)) is var t && t.Length > 900 ? t[..900] : t));
        }
    }

    /// <summary>Pasa a la matriz las filas del archivo. Las que el archivo no trae no se tocan. No guarda.</summary>
    internal static void Volcar(IApplicationDbContext db, PtEncargo e, PtMatLibro libro, Cruce cruce, PtOrigen origen)
    {
        var ids = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in libro.Vinculados)
        {
            if (cruce.Vinculado(v) is not { } fila)
            {
                db.PtEncargoVinculados.Add(fila = new PtEncargoVinculado { TenantId = e.TenantId, EncargoId = e.Id, Orden = e.Vinculados.Select(x => x.Orden).DefaultIfEmpty().Max() + 1, TipoVinculacion = 5 });
            }
            // Una celda vacia no borra lo que la firma ya tenia del vinculado.
            (fila.Nombre, fila.Pais, fila.TipoVinculacion, fila.TaxId, fila.Ciudad) = (v.Nombre, v.Pais ?? fila.Pais, v.Tipo ?? fila.TipoVinculacion, v.TaxId ?? fila.TaxId, v.Ciudad ?? fila.Ciudad);
            if (fila.TaxId is not null) { (fila.SinIdMotivo, fila.SinIdPor, fila.SinIdEn, fila.SinIdNumero) = (null, null, null, null); }
            ids[v.Nombre.Trim()] = fila.Id;
        }
        // La plantilla del cliente es la matriz completa y fija el orden; la que importa la firma se suma a lo que hay.
        var orden = origen == PtOrigen.Cliente ? 0 : e.Operaciones.Where(o => !o.IsDeleted).Select(o => o.Orden).DefaultIfEmpty().Max();
        foreach (var (o, actual) in cruce.Operaciones)
        {
            var fila = actual;
            if (fila is null) { db.PtEncargoOperaciones.Add(fila = new PtEncargoOperacion { TenantId = e.TenantId, EncargoId = e.Id }); }
            // Una plantilla anterior no trae el saldo ni la naturaleza: no borra lo que ya se tenia.
            var mismo = fila.Tipo == o.Tipo;
            var antes = (fila.Tipo, fila.VinculadoId, fila.Monto, fila.Principal, fila.Saldo, fila.Naturaleza, fila.Tasa, fila.Deducible);
            (fila.Saldo, fila.Naturaleza) = (o.Saldo ?? (mismo ? fila.Saldo : null), o.Naturaleza ?? (mismo ? fila.Naturaleza : null));
            if (o.Deducible == false || PtSujecion.Tipo(o.Tipo)?.Naturaleza == PtNaturaleza.NoReflejada) { (fila.Metodo, fila.Pli) = (null, null); }
            (fila.VinculadoId, fila.Tipo, fila.Monto, fila.Principal, fila.Tasa, fila.Deducible) = (ids[o.Vinculado.Trim()], o.Tipo, o.Monto, o.Principal, o.Tasa, o.Deducible);
            if (actual is null || origen == PtOrigen.Cliente) { fila.Orden = ++orden; }
            if (origen == PtOrigen.Cliente || actual is null || antes != (fila.Tipo, fila.VinculadoId, fila.Monto, fila.Principal, fila.Saldo, fila.Naturaleza, fila.Tasa, fila.Deducible)) { (fila.Origen, fila.FilaOrigen) = (origen, o.Fila); }
        }
    }

    internal static PtMatLibro LeerDe(PtEncargo e, byte[] archivo)
    {
        var libro = PtMatrizExcel.Leer(archivo);
        // Sin marca (otro programa pudo quitarla) se acepta: los datos se revisan en el resumen.
        return libro.Errores.Count == 0 && libro.Codigo.Length > 0 && libro.Codigo != e.Codigo
            ? libro with { Errores = [$"Esta plantilla es del encargo {libro.Codigo}, no de {e.Codigo}: descargue la de este encargo"] } : libro;
    }

    /// <summary>Vuelve a calcular las obligaciones con el encargo completo. Devuelve lo que cambio. No guarda.</summary>
    private async Task<IReadOnlyList<string>> RecalcularAsync(Sesion s, CancellationToken ct)
    {
        if ((await PtReglas.TodasAsync(db, ct)).FirstOrDefault(r => r.AnioGravable == s.E.AnioGravable) is not { Aprobado: true } reglas)
        {
            Anotar(s, $"Obligaciones sin recalcular: los par\u00e1metros del AG {s.E.AnioGravable} no est\u00e1n aprobados");
            return [];
        }
        var cambios = PtRecalculo.Aplicar(db, s.E, s.E.Cliente!.Nit, reglas, reloj.Ahora()).ToList();
        // Las filas que trae el cliente toman el metodo del analisis que ya guardo la firma.
        await PtPaquetes.CargarAnalisisAsync(db, s.E.Id, ct);
        PtAnalisisReglas.Sincronizar(s.E, db.PtAnalisisEconomicos.Local.Where(a => a.EncargoId == s.E.Id));
        if (await PtPaquetes.RevisarAsync(db, s.E, reglas, reloj.Ahora(), $"Lleg\u00f3 informaci\u00f3n nueva del cliente en {s.K}", ct, s.F.Clave == PtForm.F1 ? s.Fila : null) is string viejo) { cambios.Add(viejo); }
        foreach (var c in cambios) { Anotar(s, c); }
        await PtTareas.SeguirVencimientosAsync(db, [s.E], ct);
        return cambios;
    }

    // ============================================== Comparar con el encargo ==============================================

    internal sealed record Cruce(IReadOnlyList<(PtMatOperacion Nueva, PtEncargoOperacion? Actual)> Operaciones, IReadOnlyList<PtEncargoOperacion> Sobran,
        IReadOnlyList<string> Diferencias, Func<PtMatVinculado, PtEncargoVinculado?> Vinculado, Func<string, string?> TaxId)
    {
        /// <summary>Lo que trae el archivo, sin contar las filas que no trae.</summary>
        public IReadOnlyList<string> Cambios { get; init; } = [];
    }

    internal static Cruce Cruzar(PtEncargo e, PtMatLibro libro)
    {
        var vigentes = e.Vinculados.Where(v => !v.IsDeleted).ToList();
        var pares = new Dictionary<string, PtEncargoVinculado?>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in libro.Vinculados)
        {
            // Por Tax ID, que es lo que identifica (RN-PT-47); por nombre solo si a alguno de los dos le falta.
            var k = PtEncargosService.ClaveTaxId(v.TaxId);
            pares[v.Nombre.Trim()] = vigentes.Where(x => !pares.ContainsValue(x)).FirstOrDefault(x => k is not null && PtEncargosService.ClaveTaxId(x.TaxId) == k)
                ?? vigentes.Where(x => !pares.ContainsValue(x)).FirstOrDefault(x => PtMatrizExcel.Igual(x.Nombre, v.Nombre) && (k is null || PtEncargosService.ClaveTaxId(x.TaxId) is null));
        }
        string Nombre(Guid id) => vigentes.FirstOrDefault(v => v.Id == id)?.Nombre ?? "-";
        string Op(string tipo, string vinculado) => $"{PtEncargoTextos.Tipo(tipo)} con {vinculado}";
        static string Nat(int? n) => n switch { 1 => "cr\u00e9dito", 2 => "d\u00e9bito", _ => "sin dato" };
        static string Si(bool? b) => b is bool x ? x ? "s\u00ed" : "no" : "sin dato";
        static string Pesos(decimal? n) => n is decimal x ? PtEncargosService.Pesos(x) : "sin dato";

        var difs = libro.Vinculados.Where(v => pares[v.Nombre.Trim()] is null).Select(v => $"Vinculado nuevo: {v.Nombre}").ToList();
        foreach (var v in libro.Vinculados)
        {
            if (pares[v.Nombre.Trim()] is { } x && v.Pais is not null && !PtMatrizExcel.Igual(v.Pais, x.Pais)) { difs.Add($"{x.Nombre}: pa\u00eds {x.Pais} en el encargo y {v.Pais} en el archivo"); }
        }
        var libres = e.Operaciones.Where(o => !o.IsDeleted).OrderBy(o => o.Orden).ThenBy(o => o.Id).ToList();
        var ops = new (PtMatOperacion Nueva, PtEncargoOperacion? Actual)[libro.Operaciones.Count];
        // Primero por la referencia de la plantilla; a las que no la traen, por vinculado y tipo.
        for (var vuelta = 0; vuelta < 2; vuelta++)
        {
            for (var i = 0; i < ops.Length; i++)
            {
                if (ops[i].Actual is not null) { continue; }
                var n = libro.Operaciones[i];
                var v = pares.GetValueOrDefault(n.Vinculado.Trim())?.Id;
                var a = libres.FirstOrDefault(o => vuelta == 0 ? n.Ref == o.Id : o.Tipo == n.Tipo && o.VinculadoId == v);
                ops[i] = (n, a);
                if (a is not null) { libres.Remove(a); }
            }
        }
        foreach (var (n, a) in ops)
        {
            if (a is null) { difs.Add($"Fila nueva: {Op(n.Tipo, n.Vinculado)} por {Pesos(n.Monto)}"); continue; }
            var antes = Op(a.Tipo, Nombre(a.VinculadoId));
            if (a.Tipo != n.Tipo || pares.GetValueOrDefault(n.Vinculado.Trim())?.Id != a.VinculadoId) { difs.Add($"{antes}: en el archivo es {Op(n.Tipo, n.Vinculado)}"); }
            if (a.Monto != n.Monto) { difs.Add($"{antes}: monto {Pesos(a.Monto)} en el encargo y {Pesos(n.Monto)} en el archivo"); }
            if (a.Principal != n.Principal) { difs.Add($"{antes}: principal {Pesos(a.Principal)} en el encargo y {Pesos(n.Principal)} en el archivo"); }
            if (n.Saldo is not null && a.Saldo != n.Saldo) { difs.Add($"{antes}: saldo a 31 de diciembre {Pesos(a.Saldo)} en el encargo y {Pesos(n.Saldo)} en el archivo"); }
            if (n.Naturaleza is not null && a.Naturaleza != n.Naturaleza) { difs.Add($"{antes}: naturaleza {Nat(a.Naturaleza)} en el encargo y {Nat(n.Naturaleza)} en el archivo"); }
            if (a.Tasa != n.Tasa) { difs.Add($"{antes}: tasa {a.Tasa?.ToString("0.####", Co) ?? "sin dato"} en el encargo y {n.Tasa?.ToString("0.####", Co) ?? "sin dato"} en el archivo"); }
            if (a.Deducible != n.Deducible) { difs.Add($"{antes}: costo o deducci\u00f3n {Si(a.Deducible)} en el encargo y {Si(n.Deducible)} en el archivo"); }
        }
        var cambios = difs.ToList();
        foreach (var v in libro.Vinculados)
        {
            if (pares[v.Nombre.Trim()] is not { } x) { continue; }
            if (x.Nombre != v.Nombre) { cambios.Add($"{x.Nombre}: el nombre en el archivo es {v.Nombre}"); }
            if (v.TaxId is not null && v.TaxId != x.TaxId) { cambios.Add($"{x.Nombre}: Tax ID {x.TaxId ?? "sin dato"} en el encargo y {v.TaxId} en el archivo"); }
            if (v.Tipo is int t && t != x.TipoVinculacion) { cambios.Add($"{x.Nombre}: tipo de vinculaci\u00f3n {x.TipoVinculacion} en el encargo y {t} en el archivo"); }
            if (v.Ciudad is not null && v.Ciudad != x.Ciudad) { cambios.Add($"{x.Nombre}: ciudad {x.Ciudad ?? "sin dato"} en el encargo y {v.Ciudad} en el archivo"); }
        }
        difs.AddRange(libres.Select(o => $"El archivo no trae: {Op(o.Tipo, Nombre(o.VinculadoId))} por {Pesos(o.Monto)}"));
        // El vinculado no se borra: puede traer datos de otras fuentes. Pero se dice que se queda sin operaciones.
        var conOps = ops.Select(o => pares.GetValueOrDefault(o.Nueva.Vinculado.Trim())?.Id).ToHashSet();
        difs.AddRange(libres.Select(o => o.VinculadoId).Distinct().Where(v => !conOps.Contains(v)).Select(v => $"El archivo ya no trae operaciones con {Nombre(v)}"));
        return new Cruce(ops, libres, difs, v => pares.GetValueOrDefault(v.Nombre.Trim()),
            n => libro.Vinculados.FirstOrDefault(v => PtMatrizExcel.Igual(v.Nombre, n))?.TaxId ?? pares.GetValueOrDefault(n.Trim())?.TaxId)
        { Cambios = cambios };
    }

    // ============================================== Cifras del cliente ==============================================

    /// <summary>Cifras de un archivo cargado antes de que se guardaran con el formulario; null si ya no se puede leer.</summary>
    private async Task<JsonObject?> CifrasDeAsync(PtEncargo e, Guid archivoId, CancellationToken ct)
    {
        try { return await LibroAsync(e, archivoId, ct) is { Errores.Count: 0 } l ? PtMatrizReglas.DelArchivo(l) : null; }
        catch (Exception ex) when (ex is not OperationCanceledException) { return null; } // sin el archivo se cita el formulario
    }

    /// <summary>Al aceptar la matriz mandan las cifras de su formulario. Con el F1 y la matriz aceptados la sujecion queda en firme.</summary>
    private async Task AdoptarCifrasAsync(Sesion s, CancellationToken ct)
    {
        if (s.F.Clave is not (PtForm.F1 or PtForm.MAT)) { return; }
        if (s.F.Clave == PtForm.MAT)
        {
            await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(x => x.Id == s.E.Id), ct);
            var d = s.F.Datos();
            var cambios = new List<string>();
            if (PtEncargosService.TryPesos(PtFormReglas.Texto(d, "patrimonio"), out var p) && p > 0 && p != s.E.Patrimonio)
            {
                cambios.Add($"patrimonio bruto: la firma hab\u00eda estimado {PtEncargosService.Pesos(s.E.Patrimonio)} y el cliente reporta {PtEncargosService.Pesos(p)}");
            }
            if (PtEncargosService.TryPesos(PtFormReglas.Texto(d, "ingresos"), out var i) && i > 0 && i != s.E.Ingresos)
            {
                cambios.Add($"ingresos: la firma hab\u00eda estimado {PtEncargosService.Pesos(s.E.Ingresos)} y el cliente reporta {PtEncargosService.Pesos(i)}");
            }
            var hoja = await db.PtEncargoCifras.Where(x => x.EncargoId == s.E.Id).ToListAsync(ct);
            Guid? libro = Guid.TryParse(PtFormReglas.Texto(d, CampoMatriz), out var a) ? a : null;
            var delArchivo = d[PtMatrizReglas.CifrasArchivo] as JsonObject ?? (libro is Guid lib ? await CifrasDeAsync(s.E, lib, ct) : null);
            foreach (var (cifra, campo) in new[] { (PtCifra.Ingresos, "ingresos"), (PtCifra.Costos, "costos"), (PtCifra.Patrimonio, "patrimonio"), (PtCifra.EgresosVinculados, "egresosVinc") })
            {
                if (!PtEncargosService.TryPesos(PtFormReglas.Texto(d, campo), out var n) || n == 0) { continue; }
                var (fuente, enArchivo) = PtMatrizReglas.Fuente(delArchivo, campo, n);
                var fila = PtPaquetes.PonerCifra(db, s.E, hoja.FirstOrDefault(x => x.Clave == cifra), cifra, n, fuente, enArchivo ? libro : null);
                (fila.ValidadaPor, fila.ValidadaEn) = (s.Q.Yo.Nombre, reloj.Ahora());
            }
            Anotar(s, "Cifras de sujeci\u00f3n tomadas del formulario de la matriz del cliente" + (cambios.Count > 0 ? ": " + string.Join("; ", cambios) : ": coinciden con el estimado de la firma"));
            await RecalcularAsync(s, ct);
        }
        else
        {
            await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(x => x.Id == s.E.Id), ct);
            // La casilla 87 sale del F1: un paquete generado con otra respuesta queda desactualizado.
            if ((await PtReglas.TodasAsync(db, ct)).FirstOrDefault(r => r.AnioGravable == s.E.AnioGravable) is { } reglas
                && await PtPaquetes.RevisarAsync(db, s.E, reglas, reloj.Ahora(), "Se acept\u00f3 el F1 con otra respuesta en la casilla 87", ct, s.Fila) is string viejo) { Anotar(s, viejo); }
        }
        if (s.Ins.De(PtForm.F1).Estado == PtFormEstado.Aceptado && s.Ins.De(PtForm.MAT).Estado == PtFormEstado.Aceptado)
        {
            Anotar(s, "Sujeci\u00f3n en firme: calculada con el F1 y la matriz que entreg\u00f3 el cliente y acept\u00f3 la firma");
        }
    }
}
