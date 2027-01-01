using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Lo que la persona copia del acuse: se compara con la obligacion antes de guardarlo.</summary>
public sealed record PtAcuseNuevo(string? Numero, string? Nit, int? Anio, DateOnly? Fecha);

/// <summary>Entregables, enlaces de descarga y acuses (RN-PT-95 y 97).</summary>
public sealed partial class PtFormulariosService
{
    private const string NoCarga = "Los acuses los cargan el administrador o un colaborador de la empresa que presenta";
    private static bool Carga(Quien q, Guid encargo) => q.Acceso?.Rol is PtAccesoRol.Administrador or PtAccesoRol.Colaborador && q.Entra(encargo);

    /// <summary>La firma con rol en el modulo, o una persona del cliente que entra al encargo y no es un invitado externo.</summary>
    private static bool VeEntregables(Quien q, Guid encargo) => q.EsCliente ? q.Acceso!.Rol != PtAccesoRol.Externo && q.Entra(encargo) : q.Yo.Rol is not null;

    /// <summary>Linea de consulta: no cambia la version del encargo, para no estorbar a quien lo esta editando.</summary>
    private void AnotarConsulta(Guid tenantId, Guid encargo, Quien q, string texto) => db.PtEncargoBitacora.Add(new PtEncargoBitacora
    {
        TenantId = tenantId,
        EncargoId = encargo,
        UserId = q.Yo.UserId,
        UserNombre = q.Yo.Nombre,
        Rol = q.EsCliente ? null : q.Yo.Rol,
        Fecha = reloj.Ahora(),
        Texto = texto,
    });

    public async Task RegistrarVistaAsync(CancellationToken ct = default)
    {
        var hoy = reloj.Hoy();
        var desde = PtZona.Fin(hoy.AddDays(-1));
        db.SoltarRastreo();
        foreach (var e in await db.PtEncargos.AsNoTracking().Where(e => db.PtPublicaciones.Any(p => p.EncargoId == e.Id)).Select(e => new { e.Id, e.ClienteId, e.TenantId }).ToListAsync(ct))
        {
            if (await QuienAsync(e.ClienteId, ct) is not { EsCliente: true } q || !VeEntregables(q, e.Id)) { continue; }
            const string texto = "Consult\u00f3 los entregables en el portal";
            var user = q.Yo.UserId;
            if (!await db.PtEncargoBitacora.AnyAsync(b => b.EncargoId == e.Id && b.UserId == user && b.Texto == texto && b.Fecha > desde, ct)) { AnotarConsulta(e.TenantId, e.Id, q, texto); }
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<PtEnlaceDto> EnlazarAsync(Guid entregableId, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var a = await db.PtEntregables.AsNoTracking().Where(x => x.Id == entregableId).Select(x => new { x.TenantId, x.Publicacion!.EncargoId, x.Publicacion.Encargo!.ClienteId }).FirstOrDefaultAsync(ct);
        if (a is null || await QuienAsync(a.ClienteId, ct) is not { } q || !VeEntregables(q, a.EncargoId)) { return new(null, "Archivo no encontrado"); }
        var ahora = reloj.Ahora();
        var d = new PtDescarga { TenantId = a.TenantId, EntregableId = entregableId, UserId = q.Yo.UserId, Nombre = q.Yo.Nombre, CreadoEn = ahora, VenceEn = ahora + PtEmisionReglas.VidaEnlace };
        db.PtDescargas.Add(d);
        await db.SaveChangesAsync(ct);
        return new($"/pt-portal/entregable/{d.Id}", "El enlace vence en 15 minutos y es solo para usted");
    }

    public async Task<FileStorageStream?> DescargarAsync(Guid enlaceId, string? ip, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var d = await db.PtDescargas.Include(x => x.Entregable).ThenInclude(x => x!.Publicacion).FirstOrDefaultAsync(x => x.Id == enlaceId, ct);
        if (d is null) { return null; }
        var pub = d.Entregable!.Publicacion!;
        var cliente = await db.PtEncargos.AsNoTracking().Where(e => e.Id == pub.EncargoId).Select(e => e.ClienteId).FirstAsync(ct);
        // El acceso se comprueba otra vez: pudo vencer despues de crear el enlace. El enlace de otra persona no sirve.
        if (await QuienAsync(cliente, ct) is not { } q || !VeEntregables(q, pub.EncargoId) || d.UserId != q.Yo.UserId) { return null; }
        var ahora = reloj.Ahora();
        var vencido = ahora > d.VenceEn;
        AnotarConsulta(d.TenantId, pub.EncargoId, q, $"{(vencido ? "Intento de descarga con un enlace vencido" : "Descarga")} de {d.Entregable.Nombre}, versi\u00f3n {pub.Numero}, SHA-256 {d.Entregable.Sha256[..8]}{(ip is null ? "" : $", IP {ip}")} (RN-PT-97)");
        if (!vencido) { (d.Usos, d.UltimoUso, d.Ip) = (d.Usos + 1, ahora, Clip(ip, 64)); }
        await db.SaveChangesAsync(ct); // sin registro no hay descarga
        return vencido ? null : await archivos.OpenReadAsync(d.Entregable.StoredFileId, ct) is { } f ? f with { FileName = d.Entregable.Nombre } : null;
    }

    public async Task<PtResult> VerAjusteAsync(Guid encargoId, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var p = await db.PtPublicaciones.Include(x => x.Encargo).FirstOrDefaultAsync(x => x.EncargoId == encargoId && x.ReemplazadaEn == null, ct);
        if (p is null || await QuienAsync(p.Encargo!.ClienteId, ct) is not { EsCliente: true } q || !VeEntregables(q, encargoId)) { return PtResult.Mal("Encargo no encontrado."); }
        if (p.AjusteVistoEn is not null) { return PtResult.Bien("Ya qued\u00f3 registrado"); }
        (p.AjusteVistoPor, p.AjusteVistoEn) = (q.Yo.Nombre, reloj.Ahora());
        AnotarConsulta(p.TenantId, encargoId, q, $"Vio en el portal el resultado del estudio de la versi\u00f3n {p.Numero}, con su ajuste");
        await db.SaveChangesAsync(ct);
        return PtResult.Bien("Queda registrado que usted lo vio");
    }

    public async Task<PtResult> CargarAcuseAsync(Guid encargoId, PtObligacion o, PtAcuseNuevo a, string nombre, Stream contenido, CancellationToken ct = default)
    {
        var (_, _, _, _, mal) = await ParaAcuseAsync(encargoId, o, a, ct);
        if (mal is not null) { return PtResult.Mal(mal); }
        nombre = Path.GetFileName((nombre ?? string.Empty).Replace('\\', '/')).Trim();
        if (nombre.Length is 0 or > 200) { return PtResult.Mal("Adjunte el archivo del acuse: sin el soporte no se registra la presentaci\u00f3n"); }
        if (PtTiposArchivo.Rechazo(nombre, ["pdf", "jpg", "png"]) is string rechazo) { return PtResult.Mal(rechazo); }

        StoredFileDto guardado;
        db.SoltarRastreo();
        await using var medido = new PtFlujoMedido(contenido, opciones.MaxBytes);
        try { guardado = await archivos.SaveStreamAsync(new FileStorageStreamSaveRequest(Modulo, encargoId.ToString("N"), RefUnica(), nombre, TipoDe(nombre), medido), ct); }
        catch (PtArchivoGrandeException) { return PtResult.Mal($"El archivo supera el tope de {opciones.MaxMb} MB"); }
        async Task<PtResult> Desechar(string m) { await archivos.DeleteAsync(guardado.Id, CancellationToken.None); return PtResult.Mal(m); }
        if (medido.Bytes == 0) { return await Desechar("El archivo est\u00e1 vac\u00edo"); }
        if (nombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) && !medido.Inicio.SequenceEqual("%PDF"u8)) { return await Desechar("El archivo no es un PDF, aunque el nombre lo diga"); }
        if (PtTiposArchivo.EsPrograma(medido.Inicio)) { return await Desechar("El contenido es el de un programa o un script: no se recibe"); }

        // Mientras subia pudo cambiar el encargo: se comprueba otra vez.
        var (e, q, fila, pub, error) = await ParaAcuseAsync(encargoId, o, a, ct);
        if (error is not null) { return await Desechar(error); }
        var todas = await db.PtEncargoObligaciones.Where(x => x.EncargoId == encargoId && (x.Exigida || x.Contratada)).ToListAsync(ct);
        fila = todas.Single(x => x.Obligacion == o);
        var formulario = PtEmisionReglas.Formulario(o, fila!.Presenta, todas.Any(x => x.Obligacion == PtObligacion.DI), e!.Derivado == PtDerivado.Requerimiento)!.Value.Codigo;
        var campo = PtEmisionReglas.CampoAcuse(o);
        var previos = await db.PtArchivos.AsNoTracking().Where(x => x.EncargoId == encargoId).Select(x => new { x.Numero, x.VersionArchivo, x.Formulario, x.Campo }).ToListAsync(ct);
        var mismo = previos.Where(x => x.Formulario == null && x.Campo == campo).MaxBy(x => x.VersionArchivo);
        var ahora = reloj.Ahora();
        var archivo = new PtArchivo
        {
            TenantId = e.TenantId,
            EncargoId = encargoId,
            Numero = mismo?.Numero ?? previos.Select(x => x.Numero).DefaultIfEmpty().Max() + 1,
            VersionArchivo = (mismo?.VersionArchivo ?? 0) + 1,
            Campo = campo,
            Nombre = nombre,
            Bytes = medido.Bytes,
            Sha256 = medido.Huella(),
            StoredFileId = guardado.Id,
            PorNombre = q!.Yo.Nombre,
            PorUserId = q.Yo.UserId,
            Fecha = ahora,
        };
        var orden = (await db.PtAcuses.Where(x => x.EncargoId == encargoId && x.Obligacion == o).MaxAsync(x => (int?)x.Orden, ct) ?? 0) + 1;
        var correo = PtEmisionReglas.SinNumero(formulario);
        var tarde = fila.Vence is DateOnly v && a.Fecha > v;
        db.PtArchivos.Add(archivo);
        db.PtAcuses.Add(new PtAcuse { TenantId = e.TenantId, EncargoId = encargoId, Obligacion = o, Orden = orden, VersionPublicada = pub!.Numero, Formulario = formulario, Numero = correo ? null : a.Numero!.Trim(), Presentada = a.Fecha!.Value, Extemporanea = tarde, ArchivoId = archivo.Id, DeLaFirma = q.EsCliente ? null : true, PorUserId = q.Yo.UserId, Por = q.Yo.Nombre, Fecha = ahora });
        PtObligacionEstado Nuevo(PtEncargoObligacion x, PtObligacionEstado primera) => PtEncargoTextos.Lista(x.Estado) ? PtObligacionEstado.Corregida : primera;
        fila.Estado = Nuevo(fila, formulario == PtEmisionReglas.PorCorreo ? PtObligacionEstado.Notificada : PtObligacionEstado.Presentada);
        if (o == PtObligacion.DI) { e.XmlRechazadoEn = null; } // presentado: el rechazo ya no esta vigente
        var ademas = "";
        if (o == PtObligacion.DI && todas.FirstOrDefault(x => x is { Obligacion: PtObligacion.CBC, Presenta: false }) is { } cbc)
        {
            // La notificacion del pais por pais va en las casillas 37 a 44 del mismo formulario.
            cbc.Estado = Nuevo(cbc, PtObligacionEstado.Notificada);
            ademas = "; con \u00e9l queda notificado el pa\u00eds por pa\u00eds";
        }
        var texto = $"Acuse de {PtObligaciones.Nombre(o)}: {(correo ? formulario == PtEmisionReglas.Respuesta ? "constancia de la respuesta" : "constancia de correo" : $"{formulario} n.\u00ba {a.Numero!.Trim()}")} del {a.Fecha:dd/MM/yyyy}{(tarde ? $", extempor\u00e1neo (venc\u00eda el {fila.Vence:dd/MM/yyyy})" : "")}, versi\u00f3n {pub.Numero}, RI-{archivo.Numero:00} v{archivo.VersionArchivo}{ademas}{(q.EsCliente ? "" : $". Lo carg\u00f3 {q.Yo.Nombre}, de la firma, en nombre del cliente")}";
        PtRecalculo.Anotar(db, e, q.Yo, ahora, texto);
        if (e.OrigenId is Guid origen && await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == origen, ct) is { } de)
        {
            if (e.Derivado == PtDerivado.Correccion && await db.PtEncargoObligaciones.FirstOrDefaultAsync(x => x.EncargoId == origen && x.Obligacion == o, ct) is { } suya) { suya.Estado = PtObligacionEstado.Corregida; }
            PtRecalculo.Anotar(db, de, q.Yo, ahora, e.Derivado == PtDerivado.Correccion ? $"{PtObligaciones.Nombre(o)} corregida con {e.Codigo}, presentada el {a.Fecha:dd/MM/yyyy}" : $"Requerimiento respondido el {a.Fecha:dd/MM/yyyy} con {e.Codigo}: el expediente deja de estar congelado");
        }
        foreach (var u in new[] { e.GerenteId, e.SocioId }.OfType<Guid>().Distinct()) { db.Notifications.Add(PtTareas.Aviso(e, u, $"{e.Codigo}: acuse cargado", $"{q.Yo.Nombre} carg\u00f3 el acuse de {PtObligaciones.Nombre(o)}{(tarde ? ", presentado fuera de plazo" : "")}.")); }
        PtResult r;
        try { r = await CerrarConFlujosAsync(e, q, $"Acuse registrado{(!tarde ? "" : q.EsCliente ? ". Se present\u00f3 fuera de plazo: hable con el gerente de su encargo en la firma" : ". Se present\u00f3 fuera de plazo")}", null, ct); }
        catch { await archivos.DeleteAsync(guardado.Id, CancellationToken.None); throw; }
        return r.Ok ? r : await Desechar(r.Mensaje);
    }

    private async Task<(PtEncargo? E, Quien? Q, PtEncargoObligacion? O, PtPublicacion? Pub, string? Error)> ParaAcuseAsync(Guid encargoId, PtObligacion o, PtAcuseNuevo a, CancellationToken ct)
    {
        (PtEncargo?, Quien?, PtEncargoObligacion?, PtPublicacion?, string?) Mala(string m) => (null, null, null, null, m);
        db.SoltarRastreo();
        var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || (q.EsCliente && !q.Entra(encargoId))) { return Mala("Encargo no encontrado."); }
        var deLaFirma = q.Es(Gestion) && await db.PtParametrosAnio.AsNoTracking().AnyAsync(p => p.AnioGravable == e.AnioGravable && p.FirmaCargaAcuse == true, ct);
        if (!Carga(q, encargoId) && !deLaFirma) { return Mala(q.EsCliente ? NoCarga : "El acuse lo carga el cliente despu\u00e9s de presentar ante la DIAN: la firma no presenta ni registra acuses"); }
        if (await PtEncargosService.CongeladoAsync(db, encargoId, ct) is { } req)
        {
            PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"Intento de cargar el acuse de {PtObligaciones.Nombre(o)} bloqueado. {PtEncargosService.Congelado(req)}");
            await db.SaveChangesAsync(ct);
            return Mala($"Hay un requerimiento de la DIAN sobre este a\u00f1o: el expediente est\u00e1 congelado hasta responderlo en {req.Codigo}");
        }
        var pub = await db.PtPublicaciones.AsNoTracking().Where(p => p.EncargoId == encargoId).OrderByDescending(p => p.Numero).FirstOrDefaultAsync(ct);
        if (pub is null) { return Mala("A\u00fan no hay entregables publicados: el acuse se carga despu\u00e9s de recibirlos y presentarlos"); }
        if (e.Estado is PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado or PtEncargoEstado.Cancelado) { return Mala($"El encargo est\u00e1 {PtEncargoTextos.Estado(e.Estado).ToLowerInvariant()}"); }
        if (e.Estado != PtEncargoEstado.Entregado) { return Mala("La firma est\u00e1 preparando una versi\u00f3n nueva: espere a que la publique para presentar"); }
        var os = await db.PtEncargoObligaciones.AsNoTracking().Where(x => x.EncargoId == encargoId && (x.Exigida || x.Contratada)).ToListAsync(ct);
        if (os.FirstOrDefault(x => x.Obligacion == o) is not { } fila) { return Mala("Esa obligaci\u00f3n no aplica a este encargo"); }
        if (PtEmisionReglas.Formulario(o, fila.Presenta, os.Any(x => x.Obligacion == PtObligacion.DI), e.Derivado == PtDerivado.Requerimiento) is not { } f) { return Mala("La notificaci\u00f3n del pa\u00eds por pa\u00eds va dentro del Formulario 120: queda notificada con el acuse de la declaraci\u00f3n"); }
        var nit = await db.PtClientes.AsNoTracking().Where(c => c.Id == e.ClienteId).Select(c => c.Nit).FirstAsync(ct);
        return PtEmisionReglas.Revisar(a, f.Codigo, nit, e.AnioGravable, PtZona.Local(pub.PublicadaEn), reloj.Hoy()) is { Count: > 0 } no
            ? Mala($"El acuse no corresponde: {string.Join("; ", no)}") : (e, q, fila, pub, null);
    }
}
