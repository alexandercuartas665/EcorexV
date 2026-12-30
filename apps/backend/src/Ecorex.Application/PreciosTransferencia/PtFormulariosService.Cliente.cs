using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Lo que hace el cliente: diligenciar, adjuntar, declarar brechas, responder y enviar.</summary>
public sealed partial class PtFormulariosService
{
    private static bool PuedeEscribir(PtEncargo e, PtFormVivo f, Quien q)
        => q.Diligencia(e.Id, f.Clave) && NoEditable(e) is null && f.Estado is PtFormEstado.Pendiente or PtFormEstado.EnDiligenciamiento or PtFormEstado.Devuelto;

    /// <summary>
    /// Campos que el cliente puede cambiar. Tras una devolucion por campos son los observados, los que dependen de ellos, los que
    /// ya cambio y los que hoy le impiden enviar: sin eso, corregir un campo podria exigir otro que quedo cerrado.
    /// </summary>
    private async Task<IReadOnlySet<string>> EditablesAsync(PtFormVivo f, JsonObject datos, IReadOnlyDictionary<string, string> errores, CancellationToken ct)
    {
        var campos = f.Def.Campos.Where(c => c.Tipo != PtCampoTipo.Calculo).ToList();
        if (f.Fila?.CamposAbiertos is not { Length: > 0 } csv) { return campos.Select(c => c.Clave).ToHashSet(); }
        var abiertos = csv.Split(',').ToHashSet();
        var v = await UltimaVersionAsync(f, ct);
        var cambiados = v is null ? [] : PtFormReglas.Cambios(f.Def, PtFormReglas.Leer(v.DatosJson), PtFormReglas.Leer(v.BrechasJson), datos, BrechasJson(f)).Select(c => c.Clave).ToHashSet();
        bool Abierto(PtCampo c) => abiertos.Contains(c.Clave) || (c.Si is { } si && f.Def.Campo(si.Campo) is { } padre && Abierto(padre));
        return campos.Where(c => Abierto(c) || cambiados.Contains(c.Clave) || errores.ContainsKey(c.Clave)).Select(c => c.Clave).ToHashSet();
    }

    private async Task<(Sesion? S, PtCampo? C, string? Error)> ParaEscribirAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct)
    {
        var (s, error) = await SesionAsync(encargoId, k, version, ct);
        if (s is null) { return (null, null, error); }
        if (!s.Q.EsCliente) { return (null, null, "Los formularios los diligencia el cliente: la firma los revisa"); }
        if (!s.Q.Diligencia(s.E.Id, k)) { return (null, null, SinAsignar(s)); }
        if (!PuedeEscribir(s.E, s.F, s.Q)) { return (null, null, $"El {k} est\u00e1 {EstadoTxt(s.F)}: no se puede cambiar"); }
        if (s.F.Def.Campo(campo) is not { } c) { return (null, null, "Campo desconocido"); }
        return (await EditablesAsync(s.F, s.F.Datos(), s.F.Errores(), ct)).Contains(campo) ? (s, c, null)
            : (null, null, $"\"{c.Nombre}\" ya fue revisado: la firma devolvi\u00f3 solo otros campos");
    }

    private static string SinAsignar(Sesion s) => s.Q.Acceso!.Rol == PtAccesoRol.Lector ? "Su acceso es de solo lectura: no diligencia ni env\u00eda formularios"
        : $"El {s.K} est\u00e1 asignado a otra persona de su empresa: solo esa persona lo diligencia";

    private void Escribir(Sesion s, string campo, JsonNode? valor)
    {
        var fila = Tocar(s);
        var d = PtFormReglas.Leer(fila.DatosJson);
        d[campo] = valor;
        fila.DatosJson = d.ToJsonString();
        if (fila.Estado is PtFormEstado.Pendiente or PtFormEstado.Devuelto) { fila.Estado = PtFormEstado.EnDiligenciamiento; }
        fila.GuardadoEn = reloj.Ahora();
    }

    private void QuitarBrecha(Sesion s, string campo)
    {
        foreach (var b in s.F.Brechas.Where(b => b.Campo == campo).ToList())
        {
            b.IsDeleted = true;
            b.DeletedAt = reloj.Ahora();
            b.DeletedByTenantUserId = s.Q.TenantUserId;
        }
    }

    private async Task<PtGuardado> GuardadoAsync(Sesion s, string ok, CancellationToken ct) => await GuardarCambiosAsync(ct) is string error ? Mal(error) : new PtGuardado(true, ok, s.Fila.Version);
    private static PtGuardado Mal(string mensaje) => new(false, mensaje, 0);

    public async Task<PtGuardado> GuardarAsync(Guid encargoId, PtForm k, long version, string campo, JsonNode? valor, CancellationToken ct = default)
    {
        var (s, c, error) = await ParaEscribirAsync(encargoId, k, version, campo, ct);
        if (s is null) { return Mal(error!); }
        var (v, mal) = PtFormReglas.Normalizar(c!, valor);
        if (mal is not null) { return Mal(mal); }
        Escribir(s, campo, v);
        return await GuardadoAsync(s, "Guardado", ct);
    }

    public async Task<PtGuardado> AdjuntarAsync(Guid encargoId, PtForm k, long version, string campo, string nombre, Stream contenido, CancellationToken ct = default)
        => (k, campo) == (PtForm.MAT, CampoMatriz) ? Mal("La matriz se carga con su plantilla: primero ver\u00e1 el resumen de lo que trae el archivo")
            : await SubirAsync(encargoId, k, version, campo, nombre, contenido, null, ct);

    /// <summary>Guarda el archivo y lo deja como respuesta del campo. <paramref name="ademas"/> entra en la misma transaccion; si devuelve texto, nada se guarda.</summary>
    private async Task<PtGuardado> SubirAsync(Guid encargoId, PtForm k, long version, string campo, string nombre, Stream contenido, Func<Sesion, Task<string?>>? ademas, CancellationToken ct)
    {
        var (s, c, error) = await ParaEscribirAsync(encargoId, k, version, campo, ct);
        if (s is null) { return Mal(error!); }
        if (c!.Tipo != PtCampoTipo.Archivo) { return Mal("Ese campo no recibe archivos"); }
        nombre = Path.GetFileName((nombre ?? string.Empty).Replace('\\', '/')).Trim();
        if (nombre.Length is 0 or > 200) { return Mal("El nombre del archivo debe tener entre 1 y 200 caracteres"); }
        // La matriz va siempre en su plantilla de Excel, diga lo que diga la lista de la firma.
        var ag = s.E.AnioGravable;
        var tipos = campo == CampoMatriz && k == PtForm.MAT ? ["xlsx"]
            : PtTiposArchivo.Lista(await db.PtParametrosAnio.AsNoTracking().Where(p => p.AnioGravable == ag).Select(p => p.TiposArchivo).FirstOrDefaultAsync(ct));
        if (PtTiposArchivo.Rechazo(nombre, tipos) is string rechazo) { return Mal(rechazo); }

        // El archivo fluye al almacenamiento sin cargarse en memoria; la huella se calcula de paso.
        db.SoltarRastreo();
        StoredFileDto guardado;
        await using var medido = new PtFlujoMedido(contenido, opciones.MaxBytes);
        try
        {
            guardado = await archivos.SaveStreamAsync(new FileStorageStreamSaveRequest(Modulo, encargoId.ToString("N"), RefUnica(), nombre, TipoDe(nombre), medido), ct);
        }
        catch (PtArchivoGrandeException) { return Mal($"El archivo supera el tope de {opciones.MaxMb} MB"); }
        if (medido.Bytes == 0) { return await DesecharAsync(guardado.Id, "El archivo est\u00e1 vac\u00edo", ct); }

        if (PtTiposArchivo.EsPrograma(medido.Inicio)) { return await DesecharAsync(guardado.Id, "El contenido es el de un programa o un script, aunque el nombre diga otra cosa: no se recibe", ct); }
        if (await ProgramaEnZipAsync(guardado.Id, nombre, ct) is string dentro) { return await DesecharAsync(guardado.Id, $"El .zip trae un ejecutable o un script (\"{dentro}\"): qu\u00edtelo y vuelva a cargarlo", ct); }

        var alertas = await RevisarExcelAsync(encargoId, guardado.Id, nombre, medido.Bytes, ct);

        // Mientras subia, alguien pudo cambiar el formulario: se vuelve a comprobar todo.
        (s, _, error) = await ParaEscribirAsync(encargoId, k, version, campo, ct);
        if (s is null) { return await DesecharAsync(guardado.Id, error!, ct); }
        var previos = await db.PtArchivos.AsNoTracking().Where(a => a.EncargoId == encargoId).Select(a => new { a.Numero, a.VersionArchivo, a.Formulario, a.Campo }).ToListAsync(ct);
        var mismo = previos.Where(a => a.Formulario == k && a.Campo == campo).OrderByDescending(a => a.VersionArchivo).FirstOrDefault();
        var archivo = new PtArchivo
        {
            TenantId = s.E.TenantId,
            EncargoId = encargoId,
            Numero = mismo?.Numero ?? previos.Select(a => a.Numero).DefaultIfEmpty(0).Max() + 1,
            VersionArchivo = (mismo?.VersionArchivo ?? 0) + 1,
            Formulario = k,
            Campo = campo,
            Nombre = nombre,
            Bytes = medido.Bytes,
            Sha256 = medido.Huella(),
            StoredFileId = guardado.Id,
            PorNombre = s.Q.Yo.Nombre,
            PorUserId = s.Q.Yo.UserId,
            DelCliente = true,
            Fecha = reloj.Ahora(),
            Alertas = Clip(string.Join('\n', alertas), 2000),
            AvisoCliente = PtAnexoExcel.ParaCliente(alertas),
        };
        db.PtArchivos.Add(archivo);
        QuitarBrecha(s, campo);
        Escribir(s, campo, JsonValue.Create(archivo.Id.ToString()));
        if (ademas is not null && await ademas(s) is string no)
        {
            db.SoltarRastreo();
            return await DesecharAsync(guardado.Id, no, ct);
        }
        // La bitacora la lee la firma: el nombre y las alertas quedan al enviar.
        Anotar(s, $"{k} \u00b7 el cliente carg\u00f3 RI-{archivo.Numero:00} v{archivo.VersionArchivo} en \"{c.Nombre}\" (borrador), SHA-256 {archivo.Sha256[..8]}");
        var r = await GuardadoAsync(s, $"RI-{archivo.Numero:00} v{archivo.VersionArchivo} cargado: {nombre}{(archivo.AvisoCliente is string av ? ". " + av : "")}", ct);
        return r.Ok ? r : await DesecharAsync(guardado.Id, r.Mensaje, ct);
    }

    private async Task<string?> ProgramaEnZipAsync(Guid storedFileId, string nombre, CancellationToken ct)
    {
        if (!nombre.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || await archivos.OpenReadAsync(storedFileId, ct) is not { } f) { return null; }
        await using var zip = f.Content;
        return PtTiposArchivo.ProgramaEnZip(zip);
    }

    private async Task<PtGuardado> DesecharAsync(Guid storedFileId, string mensaje, CancellationToken ct)
    {
        await archivos.DeleteAsync(storedFileId, ct);
        return Mal(mensaje);
    }

    /// <summary>El tipo sale de la extension, no de lo que diga el navegador: un HTML disfrazado no se puede abrir como pagina.</summary>
    /// <summary>El almacenamiento no admite dos archivos con el mismo nombre en la misma referencia, y aqui corregir uno es volver a cargarlo.</summary>
    internal static string RefUnica() => Guid.CreateVersion7().ToString("N");

    internal static string TipoDe(string nombre) => Path.GetExtension(nombre).ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".xls" => "application/vnd.ms-excel",
        ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".doc" => "application/msword",
        ".pptx" => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ".zip" => "application/zip",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        _ => "application/octet-stream",
    };

    public async Task<PtGuardado> QuitarAdjuntoAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct = default)
    {
        var (s, c, error) = await ParaEscribirAsync(encargoId, k, version, campo, ct);
        if (s is null) { return Mal(error!); }
        if (c!.Tipo != PtCampoTipo.Archivo) { return Mal("Ese campo no recibe archivos"); }
        // El archivo sigue en el expediente: solo deja de ser la respuesta del campo.
        QuitarBrecha(s, campo);
        Escribir(s, campo, JsonValue.Create(string.Empty));
        return await GuardadoAsync(s, "Retirado del campo", ct);
    }

    public async Task<PtGuardado> DeclararBrechaAsync(Guid encargoId, PtForm k, long version, string campo, string? motivo, CancellationToken ct = default)
    {
        var (s, c, error) = await ParaEscribirAsync(encargoId, k, version, campo, ct);
        if (s is null) { return Mal(error!); }
        if (!c!.AdmiteBrecha)
        {
            return Mal(await BloqueoAsync(s, $"declarar brecha en \"{c.Nombre}\", que es indispensable para el estudio", $"\"{c.Nombre}\" es indispensable para el estudio: no admite brecha", ct));
        }
        if (Clip(motivo, 500) is not string m) { return Mal("Escriba por qu\u00e9 el documento no existe"); }
        QuitarBrecha(s, campo);
        Escribir(s, campo, JsonValue.Create(string.Empty));
        db.PtBrechas.Add(new PtBrecha { TenantId = s.E.TenantId, FormularioId = s.Fila.Id, Campo = campo, Motivo = m, Por = s.Q.Yo.Nombre, Fecha = reloj.Ahora() });
        Anotar(s, $"{k} \u00b7 brecha declarada en \"{c.Nombre}\" (borrador)");
        return await GuardadoAsync(s, "Brecha declarada con su motivo: la firma decide si la admite", ct);
    }

    public async Task<PtGuardado> ResponderAsync(Guid encargoId, PtForm k, long version, string campo, string? respuesta, CancellationToken ct = default)
    {
        var (s, c, error) = await ParaEscribirAsync(encargoId, k, version, campo, ct);
        if (s is null) { return Mal(error!); }
        if (Clip(respuesta, 1000) is not string t) { return Mal("Escriba la respuesta"); }
        if ((await ObservacionesAsync(s.F, ct)).LastOrDefault(o => o.Campo == campo && o.Estado == PtObservacionEstado.Abierta) is not { } o) { return Mal("Esa observaci\u00f3n ya no est\u00e1 abierta"); }
        o.Estado = PtObservacionEstado.Respondida;
        o.Respuesta = t;
        o.RespondidaPor = s.Q.Yo.Nombre;
        o.RespondidaEn = reloj.Ahora();
        o.SinCambio = PtFormReglas.Huella(s.F.Datos(), c!) == o.HuellaValor;
        var fila = Tocar(s);
        if (fila.Estado == PtFormEstado.Devuelto) { fila.Estado = PtFormEstado.EnDiligenciamiento; }
        fila.GuardadoEn = reloj.Ahora();
        Anotar(s, $"{k} \u00b7 observaci\u00f3n de \"{c!.Nombre}\" respondida (borrador)");
        return await GuardadoAsync(s, "Respuesta guardada: env\u00ede de nuevo el formulario", ct);
    }

    public async Task<PtResult> EnviarAsync(Guid encargoId, PtForm k, long version, bool veraz, CancellationToken ct = default)
    {
        var (s, error) = await SesionAsync(encargoId, k, version, ct);
        if (s is null)
        {
            // Dos clics seguidos: el segundo llega con la version vieja, pero el formulario ya se envio y no es un error.
            return error == Recargar && await db.PtFormularios.AnyAsync(f => f.EncargoId == encargoId && f.Clave == k && f.Estado == PtFormEstado.Enviado, ct)
                ? PtResult.Bien($"El {k} ya fue enviado") : PtResult.Mal(error!);
        }
        if (!s.Q.EsCliente) { return PtResult.Mal("Los formularios los env\u00eda el cliente: la firma los revisa"); }
        if (!s.Q.Diligencia(encargoId, k)) { return PtResult.Mal(await BloqueoAsync(s, $"enviar el {k}, asignado a otra persona de su empresa", SinAsignar(s), ct)); }
        if (s.F.Estado == PtFormEstado.Enviado) { return PtResult.Bien($"El {k} ya fue enviado"); }
        if (!PuedeEscribir(s.E, s.F, s.Q)) { return PtResult.Mal($"El {k} est\u00e1 {EstadoTxt(s.F)}: no se puede enviar"); }
        if (s.F.Errores() is { Count: > 0 } mal) { return PtResult.Mal(PtFormReglas.NoSePuedeEnviar(s.F.Def, s.F.Datos(), mal)); }
        if (!veraz) { return PtResult.Mal("Marque la declaraci\u00f3n de veracidad para enviar"); }

        var ahora = reloj.Ahora();
        var datos = s.F.Datos();
        var brechas = BrechasJson(s.F);
        var previa = await UltimaVersionAsync(s.F, ct);
        var (libro, malaMatriz) = k == PtForm.MAT ? await MatrizPorAplicarAsync(s.E, s.F, previa, ct) : (null, null);
        if (malaMatriz is not null) { return PtResult.Mal(malaMatriz); }
        var fila = Tocar(s);
        fila.DatosJson = datos.ToJsonString(); // con lo que trajo el sistema: desde aqui ya no cambia solo
        fila.Estado = PtFormEstado.Enviado;
        fila.EnviadoEn = ahora;
        fila.EnviadoPor = s.Q.Yo.Nombre;
        fila.GuardadoEn = ahora;
        fila.CamposAbiertos = null;
        if (previa is not null)
        {
            var cambios = PtFormReglas.Cambios(s.F.Def, PtFormReglas.Leer(previa.DatosJson), PtFormReglas.Leer(previa.BrechasJson), datos, brechas);
            fila.CamposCambiados = string.Join(',', cambios.Select(c => c.Clave));
            // El cliente pudo responder primero y corregir despues: la marca se calcula al reenviar.
            foreach (var o in (await ObservacionesAsync(s.F, ct)).Where(o => o.Estado == PtObservacionEstado.Respondida))
            {
                o.SinCambio = s.F.Def.Campo(o.Campo) is { } c && PtFormReglas.Huella(datos, c) == o.HuellaValor;
                if (o.SinCambio) { Anotar(s, $"{k} \u00b7 se reenvi\u00f3 sin cambiar el dato observado en \"{Lbl(s.F, o.Campo)}\""); }
            }
            Anotar(s, $"{k} reenviado: " + (cambios.Count > 0 ? "cambi\u00f3 " + string.Join(", ", cambios.Select(c => $"\"{c.Nombre}\"")) : "no cambi\u00f3 ning\u00fan dato") + " frente a la versi\u00f3n devuelta");
        }
        await CerrarAvisosAsync(s.E.Id, k, ct);
        db.PtFormularioVersiones.Add(new PtFormularioVersion
        {
            TenantId = s.E.TenantId,
            FormularioId = fila.Id,
            Numero = (previa?.Numero ?? 0) + 1,
            Motivo = PtVersionMotivo.Enviada,
            DatosJson = fila.DatosJson,
            BrechasJson = brechas.ToJsonString(),
            UserNombre = s.Q.Yo.Nombre,
            Fecha = ahora,
        });
        await AnotarEntregaAsync(s, previa, ct);
        if (libro is not null) { await AplicarMatrizAsync(s, libro, ct); }
        if (k == PtForm.F6 && PtFormReglas.SuperaCbc(datos, await ConReglasAsync(s.Ins.Contexto, s.E.AnioGravable, ct)))
        {
            Anotar(s, "F6: los ingresos consolidados superan el umbral: hay informe pa\u00eds por pa\u00eds (RN-PT-15)");
        }
        if (k == PtForm.MAT && PtEncargosService.TryPesos(PtFormReglas.Texto(datos, "ingresos"), out var ing) && PtEncargosService.TryPesos(PtFormReglas.Texto(datos, "costos"), out var cos) && ing > 0 && cos > 0)
        {
            Anotar(s, $"Indicador de la parte analizada con las cifras de la MAT: MCG = (ingresos - costos) / costos = {Math.Round((ing - cos) / cos * 100, 2):0.00} %");
        }
        foreach (var (campo, aviso) in PtFormReglas.Avisos(s.F.Def, datos, s.F.Control)) { Anotar(s, $"{k} \u00b7 aviso en \"{Lbl(s.F, campo)}\": {aviso}"); }
        Anotar(s, $"{s.F.Def.Titulo} enviado con declaraci\u00f3n de veracidad");
        foreach (var u in new[] { s.E.GerenteId, s.E.DocumentadorId }.OfType<Guid>().Distinct())
        {
            db.Notifications.Add(PtTareas.Aviso(s.E, u, $"{s.E.Codigo}: el cliente envi\u00f3 el {k}", "Rev\u00edselo en la ficha: ac\u00e9ptelo o devu\u00e9lvalo con observaciones."));
        }
        return await CerrarAsync($"{k} enviado. La firma ya tiene el aviso", ct);
    }

    /// <summary>Los avisos sin leer de ese formulario quedan atendidos para todos: lo que pedian ya se hizo. No guarda.</summary>
    private async Task CerrarAvisosAsync(Guid encargoId, PtForm k, CancellationToken ct)
    {
        var ruta = PtAvisosCliente.Ruta(encargoId, k);
        foreach (var n in await db.Notifications.Where(n => n.LinkRoute == ruta && !n.IsRead).ToListAsync(ct)) { (n.IsRead, n.ReadAt) = (true, reloj.Ahora()); }
    }

    /// <summary>Aviso a quienes diligencian ese formulario.</summary>
    private async Task AvisarClienteAsync(PtEncargo e, PtForm k, string titulo, string texto, CancellationToken ct)
        => PtAvisosCliente.Avisar(db, e, (await PtAvisosCliente.PersonasAsync(db, e.ClienteId, reloj.Hoy(), ct)).Where(a => Asignado(a, e.Id, k)), k, titulo, texto, reloj.Ahora());
}

public sealed class PtArchivoGrandeException : IOException;

/// <summary>Deja pasar el archivo mientras lo mide y calcula su SHA-256. Corta en cuanto pasa del tope.</summary>
public sealed class PtFlujoMedido(Stream origen, long tope) : Stream
{
    private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    private readonly byte[] _inicio = new byte[4];
    public long Bytes { get; private set; }
    /// <summary>Los primeros bytes: dicen que es el archivo aunque el nombre diga otra cosa.</summary>
    public ReadOnlySpan<byte> Inicio => _inicio.AsSpan(0, (int)Math.Min(Bytes, _inicio.Length));
    public string Huella() => Convert.ToHexStringLower(_hash.GetCurrentHash());

    private int Medir(ReadOnlySpan<byte> leido)
    {
        if (Bytes < _inicio.Length) { leido[..Math.Min(leido.Length, _inicio.Length - (int)Bytes)].CopyTo(_inicio.AsSpan((int)Bytes)); }
        Bytes += leido.Length;
        if (Bytes > tope) { throw new PtArchivoGrandeException(); }
        _hash.AppendData(leido);
        return leido.Length;
    }

    public override int Read(byte[] buffer, int offset, int count) => Medir(buffer.AsSpan(offset, origen.Read(buffer, offset, count)));

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var n = await origen.ReadAsync(buffer, cancellationToken);
        return Medir(buffer.Span[..n]);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _hash.Dispose(); }
        base.Dispose(disposing);
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => Bytes; set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}
