using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Expediente del encargo (RN-PT-42): archivos con su referencia, version y huella; revision de los Excel y traslado entre encargos del grupo.</summary>
public sealed partial class PtFormulariosService
{
    /// <summary>Revisa un Excel ya guardado. Vacio si no es Excel.</summary>
    private async Task<IReadOnlyList<string>> RevisarExcelAsync(Guid encargoId, Guid storedFileId, string nombre, long bytes, CancellationToken ct)
    {
        if (!PtAnexoExcel.EsExcel(nombre)) { return []; }
        if (bytes > PtAnexoExcel.MaxBytes) { return [$"No se revis\u00f3 por dentro: supera {PtAnexoExcel.MaxBytes / 1024 / 1024} MB"]; }
        var e = await db.PtEncargos.AsNoTracking().FirstAsync(x => x.Id == encargoId, ct);
        var propios = await ClientesDelGrupoAsync(e, ct);
        var otros = await db.PtClientes.AsNoTracking().Where(c => !propios.Contains(c.Id)).Select(c => c.Tercero!.Nombre).ToListAsync(ct);
        // Un cliente de la firma puede ser tambien vinculado de este encargo: nombrarlo aqui es normal.
        var vinculados = (await db.PtEncargoVinculados.AsNoTracking().Where(v => v.EncargoId == encargoId).Select(v => v.Nombre).ToListAsync(ct)).Select(PtAnexoExcel.Plano).ToHashSet();
        if (await archivos.OpenReadAsync(storedFileId, ct) is not { } f) { return []; }
        await using var contenido = f.Content;
        using var copia = new MemoryStream();
        await contenido.CopyToAsync(copia, ct);
        copia.Position = 0;
        return PtAnexoExcel.Revisar(copia, otros.Where(n => !vinculados.Contains(PtAnexoExcel.Plano(n))).ToList());
    }

    /// <summary>El mismo cliente y los que tienen la misma matriz controlante en alguno de sus encargos.</summary>
    private async Task<HashSet<Guid>> ClientesDelGrupoAsync(PtEncargo e, CancellationToken ct)
    {
        var r = new HashSet<Guid> { e.ClienteId };
        if (Matriz(e.Matriz) is not { Length: > 0 } matriz) { return r; }
        foreach (var x in await db.PtEncargos.AsNoTracking().Where(x => x.Matriz != null).Select(x => new { x.ClienteId, x.Matriz }).Distinct().ToListAsync(ct))
        {
            if (Matriz(x.Matriz) == matriz) { r.Add(x.ClienteId); }
        }
        return r;
    }

    private static string Matriz(string? s) => PtAnexoExcel.Plano(s ?? "");

    private async Task<IReadOnlyList<PtExpedienteDto>> ExpedienteAsync(PtEncargo e, PtInsumos ins, Quien q, CancellationToken ct)
    {
        var filas = await (from a in db.PtArchivos.AsNoTracking()
                           where a.EncargoId == e.Id && (!q.EsCliente || a.DelCliente)
                           join d in db.PtArchivos.AsNoTracking() on a.MovidoAArchivoId equals (Guid?)d.Id into ds
                           from d in ds.DefaultIfEmpty()
                           join o in db.PtArchivos.AsNoTracking() on a.MovidoDeArchivoId equals (Guid?)o.Id into os
                           from o in os.DefaultIfEmpty()
                           orderby a.Numero, a.VersionArchivo
                           select new { A = a, Destino = d == null ? null : d.Encargo!.Codigo, De = o == null ? null : o.Encargo!.Codigo }).ToListAsync(ct);
        var enviados = q.EsCliente ? null : await ArchivosEnviadosAsync(e.Id, ct);
        // La firma ve el salto de numero cuando el cliente cambio el archivo antes de enviar; solo se explica hacia atras, para no
        // delatar un borrador que aun no llega.
        bool Salto(PtArchivo a) => enviados is not null && filas.Where(y => y.A.Numero == a.Numero && y.A.VersionArchivo < a.VersionArchivo).MaxBy(y => y.A.VersionArchivo) is { } previa && !LoVeLaFirma(previa.A, enviados);
        return filas.Where(x => enviados is not null ? LoVeLaFirma(x.A, enviados) : PtEmisionReglas.EsSuelto(x.A) ? VeEntregables(q, e.Id) : x.A.Formulario is PtForm k && q.Abre(e.Id, k)).Select(x => new PtExpedienteDto(ArchivoDto(x.A, q.EsCliente), x.A.Formulario,
            x.A.Formulario is PtForm k && x.A.Campo is string c ? Lbl(ins.De(k), c) : PtEmisionReglas.EsSuelto(x.A) ? q.EsCliente ? "Para la firma" : "Archivo para la firma, fuera de los formularios" : null,
            x.A.MovidoAArchivoId is not null ? q.EsCliente ? "Retirado por la firma: era de otra entidad" : $"Movido a {x.Destino}" : null,
            x.De is not null ? q.EsCliente ? "Lo carg\u00f3 la firma desde otra entidad de su grupo" : $"Recibido de {x.De}" : null,
            Trasladable(x.A) && q.Es(Gestion) && NoEditable(e) is null)
        {
            SaltaVersiones = Salto(x.A),
        }).ToList();
    }

    private static bool Trasladable(PtArchivo a) => a.MovidoAArchivoId is null && a.Formulario is not null && a.Campo != CampoMatriz; // lo que carga la firma es de su analisis

    public async Task<IReadOnlyList<PtDestinoDto>> DestinosAsync(Guid encargoId, CancellationToken ct = default)
    {
        if (await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == encargoId, ct) is not { } e || await QuienAsync(e.ClienteId, ct) is not { } q || !q.Es(Gestion)) { return []; }
        var grupo = await ClientesDelGrupoAsync(e, ct);
        var estrictos = await db.PtParametrosAnio.AsNoTracking().Where(p => p.MoverSoloMismoCliente == true).Select(p => p.AnioGravable).ToListAsync(ct);
        return (await db.PtEncargos.AsNoTracking().Where(x => x.Id != encargoId && grupo.Contains(x.ClienteId)).OrderBy(x => x.Codigo)
                .Select(x => new { x.Id, x.Codigo, x.Estado, x.ClienteId, x.AnioGravable, Cliente = x.Cliente!.Tercero!.Nombre }).ToListAsync(ct))
            .Where(x => x.ClienteId == e.ClienteId || !(estrictos.Contains(e.AnioGravable) || estrictos.Contains(x.AnioGravable)))
            .Where(x => x.Estado != PtEncargoEstado.Borrador && !PtEncargoTextos.SoloLectura(x.Estado)).Select(x => new PtDestinoDto(x.Id, x.Codigo, x.Cliente)).ToList();
    }

    /// <summary>Lleva un archivo al encargo correcto del mismo cliente o grupo, con su huella. En el origen no se borra: queda como movido.</summary>
    public async Task<PtResult> MoverArchivoAsync(Guid archivoId, Guid destinoId, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var a = await db.PtArchivos.FirstOrDefaultAsync(x => x.Id == archivoId, ct);
        var e = a is null ? null : await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == a.EncargoId, ct);
        if (a is null || e is null || await QuienAsync(e.ClienteId, ct) is not { EsCliente: false } q
            || !LoVeLaFirma(a, await ArchivosEnviadosAsync(e.Id, ct))) { return PtResult.Mal("Archivo no encontrado"); }
        if (!q.Es(Gestion)) { return PtResult.Mal($"Los archivos los mueven el gerente y el socio. Usuario actual: {q.RolTexto}"); }
        if (NoEditable(e) is string cerrado) { return PtResult.Mal(cerrado); }
        if (a.MovidoAArchivoId is not null) { return PtResult.Mal("Ese archivo ya fue movido"); }
        if (!Trasladable(a)) { return PtResult.Mal("La plantilla de la matriz no se mueve: cada encargo carga la suya"); }
        var d = await db.PtEncargos.Include(x => x.Cliente).ThenInclude(c => c!.Tercero).FirstOrDefaultAsync(x => x.Id == destinoId && x.Id != e.Id, ct);
        if (d is null) { return PtResult.Mal("Elija el encargo de destino"); }
        if (NoEditable(d) is string no) { return PtResult.Mal($"{d.Codigo}: {char.ToLowerInvariant(no[0])}{no[1..]}"); }
        var ri = $"RI-{a.Numero:00} v{a.VersionArchivo}";
        // Opcion del ano; si los dos encargos son de anos con opcion distinta, manda la mas estricta.
        var soloCliente = await db.PtParametrosAnio.AsNoTracking().AnyAsync(p => (p.AnioGravable == e.AnioGravable || p.AnioGravable == d.AnioGravable) && p.MoverSoloMismoCliente == true, ct);
        if (soloCliente ? d.ClienteId != e.ClienteId : !(await ClientesDelGrupoAsync(e, ct)).Contains(d.ClienteId))
        {
            var cliente = d.Cliente!.Tercero!.Nombre;
            db.SoltarRastreo();
            var otra = await db.PtEncargos.FirstAsync(x => x.Id == e.Id, ct);
            PtRecalculo.Anotar(db, otra, q.Yo, reloj.Ahora(), $"Intento bloqueado: {q.Yo.Nombre} quiso mover {ri} {a.Nombre} a {d.Codigo}, que es de otro cliente");
            await GuardarCambiosAsync(ct);
            return PtResult.Mal(soloCliente ? $"Los par\u00e1metros del a\u00f1o solo permiten mover archivos entre encargos del mismo cliente: {cliente} es otro cliente"
                : $"Solo se mueve entre entidades del mismo cliente o grupo (misma matriz controlante): {cliente} es otro cliente");
        }
        var f = a.Formulario is PtForm k ? await db.PtFormularios.FirstOrDefaultAsync(x => x.EncargoId == e.Id && x.Clave == k, ct) : null;
        var datos = PtFormReglas.Leer(f?.DatosJson);
        var responde = f is not null && a.Campo is not null && PtFormReglas.Texto(datos, a.Campo) == a.Id.ToString();
        if (responde && f!.Estado == PtFormEstado.Aceptado) { return PtResult.Mal($"El {f.Clave} est\u00e1 aceptado con ese archivo: reabra el formulario antes de moverlo"); }

        var previos = await db.PtArchivos.AsNoTracking().Where(x => x.EncargoId == d.Id).Select(x => new { x.Numero, x.VersionArchivo, x.Formulario, x.Campo }).ToListAsync(ct);
        var mismo = previos.Where(x => x.Formulario == a.Formulario && x.Campo == a.Campo).OrderByDescending(x => x.VersionArchivo).FirstOrDefault();
        // Conserva su RI-nn si en el destino esta libre; si no, toma el que sigue.
        var copia = new PtArchivo
        {
            TenantId = d.TenantId,
            EncargoId = d.Id,
            Numero = mismo?.Numero ?? (previos.Any(x => x.Numero == a.Numero) ? previos.Max(x => x.Numero) + 1 : a.Numero),
            VersionArchivo = (mismo?.VersionArchivo ?? 0) + 1,
            Formulario = a.Formulario,
            Campo = a.Campo,
            Nombre = a.Nombre,
            Bytes = a.Bytes,
            Sha256 = a.Sha256,
            StoredFileId = a.StoredFileId,
            PorNombre = a.PorNombre,
            PorUserId = a.PorUserId,
            DelCliente = a.DelCliente,
            Fecha = a.Fecha,
            Alertas = a.Alertas,
            AvisoCliente = a.AvisoCliente,
            MovidoDeArchivoId = a.Id,
        };
        db.PtArchivos.Add(copia);
        a.MovidoAArchivoId = copia.Id;
        var falta = "";
        if (responde)
        {
            // Deja de ser la respuesta del campo: si es obligatorio, el formulario no se acepta hasta que el cliente cargue el correcto.
            datos[a.Campo!] = string.Empty;
            f!.DatosJson = datos.ToJsonString();
            f.Version++;
            falta = $". El {f.Clave} qued\u00f3 sin ese archivo: devu\u00e9lvalo para que el cliente cargue el correcto";
        }
        PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"{ri} {a.Nombre} movido a {d.Codigo} con su huella {a.Sha256[..8]}; aqu\u00ed queda como Movido{falta}");
        PtRecalculo.Anotar(db, d, q.Yo, reloj.Ahora(), $"RI-{copia.Numero:00} v{copia.VersionArchivo} {a.Nombre} recibido de {e.Codigo} ({ri}) con su huella original {a.Sha256[..8]}");
        return await CerrarAsync($"{a.Nombre} movido a {d.Codigo}{falta}", ct);
    }
}
