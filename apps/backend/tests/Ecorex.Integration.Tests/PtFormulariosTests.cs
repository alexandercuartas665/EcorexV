using System.Text;
using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Organization;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0269 (formularios de captura, revision y C-ARR). Casos simulados del manual que cubren: C02, C04, C07, C10, F03, F05,
/// R01, R02, R03, N01, N03, P01, P02, PC01 a PC05, NV-B01, NV-B02 y NV-D01.
/// </summary>
public sealed partial class PtEncargosTests_Postgres
{
    [Fact]
    public async Task C02_C04_ElClienteDiligenciaLoSuyoYEnvia()
    {
        var (e, id) = await ActivoAsync("PTG Captura");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var paula = await ClienteAsync(e, id, "Paula", PtAccesoRol.Colaborador, PtForm.F2);
        var luis = await ClienteAsync(e, id, "Luis", PtAccesoRol.Lector);
        var helga = await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F6);

        // La firma no diligencia; el lector tampoco; Paula solo lo asignado; Helga ni siquiera ve lo ajeno.
        Assert.Contains("los diligencia el cliente", (await e.Form(e.Diego, s => s.GuardarAsync(id, PtForm.F1, 0, "negocio", "x"))).Mensaje);
        Assert.Contains("solo lectura", (await e.Form(luis, s => s.GuardarAsync(id, PtForm.F1, 0, "negocio", "x"))).Mensaje);
        Assert.Contains("asignado a otra persona", (await e.Form(paula, s => s.GuardarAsync(id, PtForm.F1, 0, "negocio", "x"))).Mensaje);
        Assert.Contains("asignado a otra persona", (await e.Form(paula, s => s.EnviarAsync(id, PtForm.F1, 0, true))).Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.StartsWith("Intento bloqueado: Paula quiso enviar el F1", StringComparison.Ordinal));
        Assert.Equal([PtForm.F6], (await e.Form(helga, s => s.InsumosAsync(id)))!.Formularios.Select(f => f.Clave));
        Assert.Null(await e.Form(helga, s => s.AbrirAsync(id, PtForm.F1)));

        // Se guarda campo a campo; una version vieja no pisa el cambio de otra persona.
        var g = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F1, 0, "negocio", "Manufactura"));
        Assert.True(g.Ok, g.Mensaje);
        Assert.Contains("Otra persona cambi\u00f3", (await e.Form(mario, s => s.GuardarAsync(id, PtForm.F1, 0, "negocio", "Otro"))).Mensaje);
        var f1 = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.F1)))!;
        Assert.Equal(PtFormEstado.EnDiligenciamiento, f1.Item.Estado);
        Assert.Equal("Manufactura", PtFormReglas.Texto(f1.Datos, "negocio"));
        Assert.Contains("por completar o corregir", (await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, g.Version, true))).Mensaje);

        await LlenarAsync(e, id, PtForm.F1, mario);
        var v = await VersionAsync(e, id, PtForm.F1);
        Assert.Contains("veracidad", (await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, v, false))).Mensaje);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, v, true))).Ok);
        Assert.Contains("ya fue enviado", (await e.Form(mario, s => s.EnviarAsync(id, PtForm.F1, v, true))).Mensaje); // doble clic
        v = await VersionAsync(e, id, PtForm.F1);
        Assert.Contains("no se puede cambiar", (await e.Form(mario, s => s.GuardarAsync(id, PtForm.F1, v, "negocio", "x"))).Mensaje);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal(1, await ctx.PtFormularioVersiones.CountAsync(x => x.Formulario!.EncargoId == id));
        Assert.True(await ctx.Notifications.AnyAsync(n => n.Title.Contains("envi\u00f3 el F1")));
    }

    [Fact]
    public async Task ElAccesoDelCliente_NoPasaASuVecinoNiSigueTrasVencer()
    {
        var (e, id) = await ActivoAsync("PTG Aislado");
        var otro = await e.CrearAsync(Nuevo("900123452"));
        Assert.True((await e.Ger(otro, (s, v) => s.ActivarAsync(otro, v, new DateOnly(2026, 7, 31)))).Ok);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.NotNull(await e.Form(mario, s => s.InsumosAsync(id)));
        Assert.Null(await e.Form(mario, s => s.InsumosAsync(otro)));
        Assert.Null(await e.Form(mario, s => s.AbrirAsync(otro, PtForm.F1)));
        Assert.Contains("no encontrado", (await e.Form(mario, s => s.GuardarAsync(otro, PtForm.F1, 0, "negocio", "x"))).Mensaje);
        Assert.Equal([id], (await e.Form(mario, s => s.MisEncargosAsync())).Select(x => x.EncargoId));
        // El cliente no revisa ni decide, aunque llame al servicio.
        Assert.False((await e.Form(mario, s => s.NoAplicaAsync(id, PtForm.F5, 0, "x"))).Ok);
        Assert.False((await e.Form(mario, s => s.AprobarArrAsync(id, 1, true))).Ok);

        var ajena = await EscenarioAsync("PTG Otra empresa");
        Assert.Null(await ajena.Form(ajena.Gerente, s => s.InsumosAsync(id)));

        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            (await ctx.PtAccesos.SingleAsync(a => a.TenantUserId == mario.TenantUserId)).VenceEl = e.Hoy.AddDays(-1);
            await ctx.SaveChangesAsync();
        }
        Assert.Null(await e.Form(mario, s => s.InsumosAsync(id)));
        Assert.Empty(await e.Form(mario, s => s.MisEncargosAsync()));
    }

    [Fact]
    public async Task Adjuntos_TopeHuellaVersionYLimpieza()
    {
        var (e, id) = await ActivoAsync("PTG Adjuntos");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Task<PtGuardado> Subir(long v, string nombre, byte[] datos) => e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, v, "contratos", nombre, new MemoryStream(datos)));

        Assert.Contains("tope de 1 MB", (await Subir(0, "grande.zip", new byte[1024 * 1024 + 1])).Mensaje);
        Assert.Contains("vac\u00edo", (await Subir(0, "nada.zip", [])).Mensaje);
        Assert.Contains("no recibe archivos", (await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.F1, 0, "negocio", "a.pdf", new MemoryStream([1])))).Mensaje);
        // Solo entra lo que esta en la lista, y un programa no entra ni con otro nombre ni dentro de un .zip.
        Assert.Contains("ejecutables ni scripts (.exe)", (await Subir(0, "informe.pdf.EXE", [1])).Mensaje);
        Assert.Contains("No se reciben archivos .html. Puede cargar: pdf, xlsx", (await Subir(0, "contratos.html", [1])).Mensaje);
        Assert.Contains("no tiene extensi\u00f3n", (await Subir(0, "contratos", [1])).Mensaje);
        Assert.DoesNotContain("application/octet-stream", e.Archivos.Tipos); // se rechaza antes de subir
        Assert.Contains("contenido es el de un programa", (await Subir(0, "contrato.pdf", [(byte)'M', (byte)'Z', 1, 2, 3])).Mensaje);
        using var zip = new MemoryStream();
        using (var z = new System.IO.Compression.ZipArchive(zip, System.IO.Compression.ZipArchiveMode.Create, leaveOpen: true)) { z.CreateEntry("carpeta/leame.txt"); z.CreateEntry("carpeta/instalar.bat"); }
        Assert.Contains("\"instalar.bat\"", (await Subir(0, "soportes.zip", zip.ToArray())).Mensaje);

        // La firma cambia la lista en los parametros del ano y rige enseguida.
        await using (var par = _fixture.CreateContext(e.Tenant)) { await par.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.TiposArchivo, "pdf, html, zip")); }
        Assert.Equal(["pdf", "html", "zip"], (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Tipos);
        var r = await Subir(0, @"C:\carpeta\contratos.html", Encoding.ASCII.GetBytes("abc"));
        Assert.True(r.Ok, r.Mensaje);
        var a = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["contratos"];
        Assert.Equal(("RI-01", 1, "contratos.html", 3L), (a.Referencia, a.VersionArchivo, a.Nombre, a.Bytes));
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", a.Sha256);
        Assert.Equal("application/octet-stream", e.Archivos.Tipos.Last()); // un HTML no se sirve como pagina
        Assert.True((await Subir(r.Version, "contratos-2.zip", [1, 2])).Ok);
        var b = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["contratos"];
        Assert.Equal(("RI-01", 2), (b.Referencia, b.VersionArchivo));

        // Con la version vieja no queda archivo suelto en el almacenamiento.
        var borrados = e.Archivos.Borrados;
        Assert.False((await Subir(r.Version, "tarde.zip", [1])).Ok);
        Assert.Equal(borrados, e.Archivos.Borrados); // se rechaza antes de subir
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.Equal(2, await ctx.PtArchivos.CountAsync(x => x.EncargoId == id));
    }

    [Fact]
    public async Task Descarga_SoloQuienTieneAccesoAlEncargoYAlFormulario()
    {
        var (e, id) = await ActivoAsync("PTG Descarga");
        var otro = await e.CrearAsync(Nuevo("900123452"));
        Assert.True((await e.Ger(otro, (s, v) => s.ActivarAsync(otro, v, new DateOnly(2026, 7, 31)))).Ok);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var vecino = await ClienteAsync(e, otro, "Vecino", PtAccesoRol.Administrador);
        var externa = await ClienteAsync(e, id, "Helga", PtAccesoRol.Externo, PtForm.F6);
        Assert.True((await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, 0, "contratos", "contrato.pdf", new MemoryStream([1, 2, 3])))).Ok);
        var a = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["contratos"];
        Assert.Equal($"/pt-portal/archivo/{a.Id}", a.Url);

        async Task<bool> Baja(Escenario x, Usuario p) => await x.Form(p, s => s.ArchivoAsync(a.Id)) is not null;
        var f = (await e.Form(mario, s => s.ArchivoAsync(a.Id)))!;
        Assert.Equal(("contrato.pdf", "application/pdf"), (f.FileName, f.ContentType));
        Assert.False(await Baja(e, e.Diego));    // la firma no abre lo que el cliente aun no envia
        await LlenarAsync(e, id, PtForm.MAT, mario);
        var v = await VersionAsync(e, id, PtForm.MAT);
        var otra = await e.Form(mario, s => s.AdjuntarAsync(id, PtForm.MAT, v, "contratos", "contrato.pdf", new MemoryStream([1, 2, 3])));
        Assert.False(await Baja(e, e.Diego));
        var deAntes = a;
        a = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Archivos["contratos"];
        var enviado = await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, otra.Version, true));
        Assert.True(enviado.Ok, enviado.Mensaje);
        Assert.True(await Baja(e, e.Diego));     // enviado: la firma, con rol en el modulo
        Assert.Null(await e.Form(e.Diego, s => s.ArchivoAsync(deAntes.Id))); // el que cambio antes de enviar
        Assert.False(await Baja(e, vecino));     // otro cliente de la misma firma que conoce el id
        Assert.False(await Baja(e, externa));    // mismo encargo, formulario que no le asignaron
        var ajena = await EscenarioAsync("PTG Descarga ajena");
        Assert.False(await Baja(ajena, ajena.Gerente));

        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            Assert.Null(await e.Form(mario, async s => await s.ArchivoAsync((await ctx.PtArchivos.SingleAsync(x => x.Id == a.Id)).StoredFileId))); // el id del almacenamiento no sirve
            (await ctx.PtAccesos.SingleAsync(x => x.TenantUserId == mario.TenantUserId)).VenceEl = e.Hoy.AddDays(-1);
            await ctx.SaveChangesAsync();
        }
        Assert.False(await Baja(e, mario));      // acceso vencido
    }

    [Fact]
    public async Task ElCliente_NoEscribeEnElEncargoDeOtro()
    {
        var (e, id) = await ActivoAsync("PTG Escritura ajena");
        var otro = await e.CrearAsync(Nuevo("900123452"));
        Assert.True((await e.Ger(otro, (s, v) => s.ActivarAsync(otro, v, new DateOnly(2026, 7, 31)))).Ok);
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        string[] r =
        [
            (await e.Form(mario, s => s.GuardarAsync(otro, PtForm.F1, 0, "negocio", "x"))).Mensaje,
            (await e.Form(mario, s => s.AdjuntarAsync(otro, PtForm.MAT, 0, "contratos", "a.pdf", new MemoryStream([1])))).Mensaje,
            (await e.Form(mario, s => s.QuitarAdjuntoAsync(otro, PtForm.MAT, 0, "contratos"))).Mensaje,
            (await e.Form(mario, s => s.DeclararBrechaAsync(otro, PtForm.MAT, 0, "contratos", "x"))).Mensaje,
            (await e.Form(mario, s => s.ResponderAsync(otro, PtForm.MAT, 0, "contratos", "x"))).Mensaje,
            (await e.Form(mario, s => s.EnviarAsync(otro, PtForm.MAT, 0, true))).Mensaje,
        ];
        Assert.All(r, m => Assert.Contains("no encontrado", m));
        await using var ctx = _fixture.CreateContext(e.Tenant);
        Assert.False(await ctx.PtArchivos.AnyAsync(x => x.EncargoId == otro));
        Assert.False(await ctx.PtFormularios.AnyAsync(x => x.EncargoId == otro && x.GuardadoEn != null));
    }

    /// <summary>Decision del usuario: de un borrador la firma ve el avance y la fecha; el contenido, cuando llega.</summary>
    [Fact]
    public async Task LaFirmaSoloVeLoQueElClienteEnvia()
    {
        var (e, id) = await ActivoAsync("PTG Borradores");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        async Task<PtFormularioDto> Ve(Usuario u, PtForm k) => (await e.Form(u, s => s.AbrirAsync(id, k)))!;
        async Task<string> Todo(Usuario u) => System.Text.Json.JsonSerializer.Serialize(new { F = await Ve(u, PtForm.F3), I = await e.Form(u, s => s.InsumosAsync(id)), B = (await e.Ficha(id)).Bitacora });

        // Nunca enviado: ni un dato, en ningun lado, para ningun rol de la firma.
        var g = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F3, 0, "mercado", "SECRETO-1"));
        Assert.True(g.Ok, g.Mensaje);
        foreach (var u in new[] { e.Diego, e.Gerente, e.Sofia }) { Assert.DoesNotContain("SECRETO", await Todo(u)); }
        var f = await Ve(e.Diego, PtForm.F3);
        Assert.Equal((0, PtFormEstado.EnDiligenciamiento), (f.Item.NumeroConocida, f.Item.Estado));
        Assert.Equal((await Ve(mario, PtForm.F3)).Item.Avance, f.Item.Avance); // el avance si es el real
        Assert.NotNull(f.Item.GuardadoEn);
        Assert.Equal("SECRETO-1", PtFormReglas.Texto((await Ve(mario, PtForm.F3)).Datos, "mercado"));

        await EnviarAsync(e, id, PtForm.F3, mario);
        var enviado = PtFormReglas.Texto((await Ve(e.Diego, PtForm.F3)).Datos, "mercado");
        Assert.NotEqual("", enviado);
        Assert.Null((await Ve(e.Diego, PtForm.F3)).Item.NumeroConocida);

        // Devuelto y en correccion: la firma sigue viendo lo ultimo que recibio, sin la respuesta a medio escribir.
        Assert.True((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.ObservarAsync(id, PtForm.F3, v, "mercado", "Falta la fuente"))).Ok);
        Assert.True((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.F3, v, null))).Ok);
        var v0 = await VersionAsync(e, id, PtForm.F3);
        g = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F3, v0, "mercado", "SECRETO-2"));
        g = await e.Form(mario, s => s.ResponderAsync(id, PtForm.F3, g.Version, "mercado", "SECRETO-3"));
        Assert.True(g.Ok, g.Mensaje);
        Assert.DoesNotContain("SECRETO", await Todo(e.Gerente));
        f = await Ve(e.Diego, PtForm.F3);
        Assert.Equal((1, enviado, PtObservacionEstado.Abierta), (f.Item.NumeroConocida, PtFormReglas.Texto(f.Datos, "mercado"), f.Observaciones["mercado"].Estado));

        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, g.Version, true))).Ok);
        f = await Ve(e.Diego, PtForm.F3);
        Assert.Equal(("SECRETO-2", "SECRETO-3"), (PtFormReglas.Texto(f.Datos, "mercado"), f.Observaciones["mercado"].Respuesta));
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("respondida: SECRETO-3"));
    }

    [Fact]
    public async Task LaFirmaNoVeLaBrechaHastaQueLlega()
    {
        var (e, id) = await ActivoAsync("PTG Borradores brechas");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        await LlenarAsync(e, id, PtForm.MAT, mario);
        var v = await VersionAsync(e, id, PtForm.MAT);
        var r = await e.Form(mario, s => s.DeclararBrechaAsync(id, PtForm.MAT, v, "contratos", "SECRETO-1"));
        Assert.True(r.Ok, r.Mensaje);
        async Task<PtFormularioDto> Ve() => (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.MAT)))!;
        Assert.Empty((await Ve()).Brechas);
        Assert.Equal(0, (await Ve()).Item.Brechas);
        Assert.DoesNotContain((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("SECRETO"));
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, r.Version, true))).Ok);
        Assert.Equal("SECRETO-1", (await Ve()).Brechas["contratos"].Motivo);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("brecha propuesta") && b.Texto.Contains("SECRETO-1"));

        // Devuelto: el cliente la reemplaza, y la firma sigue viendo la que rechazo.
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, x) => s.DecidirBrechaAsync(id, PtForm.MAT, x, "contratos", false, "Hay contratos"))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, x) => s.DevolverAsync(id, PtForm.MAT, x, null))).Ok);
        v = await VersionAsync(e, id, PtForm.MAT);
        r = await e.Form(mario, s => s.DeclararBrechaAsync(id, PtForm.MAT, v, "contratos", "SECRETO-2"));
        Assert.True(r.Ok, r.Mensaje);
        var b0 = (await Ve()).Brechas["contratos"];
        Assert.Equal(("SECRETO-1", PtBrechaEstado.Rechazada), (b0.Motivo, b0.Estado));
        Assert.Equal(PtBrechaEstado.Propuesta, (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!.Brechas["contratos"].Estado);
    }

    [Fact]
    public async Task R01_R02_ObservarDevolverResponderYAceptar()
    {
        var (e, id) = await ActivoAsync("PTG Revision");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        await EnviarAsync(e, id, PtForm.F3, mario);
        Assert.True((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.ObservarAsync(id, PtForm.F3, v, "participacion", "Falta la fuente"))).Ok);
        Assert.Contains("sin cerrar", (await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.F3, v))).Mensaje);
        Assert.True((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.F3, v, null))).Ok);

        // Solo se abre el campo observado.
        var f = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.F3)))!;
        Assert.Equal(["participacion"], f.Editables);
        Assert.Contains("ya fue revisado", (await e.Form(mario, s => s.GuardarAsync(id, PtForm.F3, f.Item.Version, "mercado", "x"))).Mensaje);

        // Responde sin cambiar el dato: la firma lo ve y el gerente reabre.
        var r = await e.Form(mario, s => s.ResponderAsync(id, PtForm.F3, f.Item.Version, "participacion", "Es del gremio"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, r.Version, true))).Ok);
        f = (await e.Form(e.Gerente, s => s.AbrirAsync(id, PtForm.F3)))!;
        Assert.True(f.Observaciones["participacion"].SinCambio);
        Assert.Empty(f.Cambios!);
        Assert.False((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.ReabrirObservacionAsync(id, PtForm.F3, v, "participacion"))).Ok);
        Assert.True((await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.ReabrirObservacionAsync(id, PtForm.F3, v, "participacion"))).Ok);
        Assert.True((await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.DevolverAsync(id, PtForm.F3, v, "Corrija el dato"))).Ok);

        // Responde primero y corrige despues: cuenta como cambio.
        var v0 = await VersionAsync(e, id, PtForm.F3);
        r = await e.Form(mario, s => s.ResponderAsync(id, PtForm.F3, v0, "participacion", "Corregido"));
        r = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F3, r.Version, "participacion", "21"));
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, r.Version, true))).Ok);
        f = (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F3)))!;
        Assert.False(f.Observaciones["participacion"].SinCambio);
        Assert.Single(f.Cambios!);
        Assert.True((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.CerrarObservacionAsync(id, PtForm.F3, v, "participacion"))).Ok);
        Assert.True((await Firma(e, id, PtForm.F3, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.F3, v))).Ok);
        Assert.Equal(3, (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F3)))!.Versiones.Count);
    }

    [Fact]
    public async Task PC_LasBrechasLasDecideLaFirma()
    {
        var (e, id) = await ActivoAsync("PTG Brechas");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        await LlenarAsync(e, id, PtForm.MAT, mario);
        Task<PtGuardado> Declarar(string campo, long v) => e.Form(mario, s => s.DeclararBrechaAsync(id, PtForm.MAT, v, campo, "No hay contratos escritos"));
        Assert.Contains("indispensable", (await Declarar("eeff", await VersionAsync(e, id, PtForm.MAT))).Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("quiso declarar brecha"));
        var r = await Declarar("contratos", await VersionAsync(e, id, PtForm.MAT));
        Assert.True(r.Ok, r.Mensaje);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, r.Version, true))).Ok);
        Assert.Contains("decida primero la brecha", (await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.MAT, v))).Mensaje);

        // No admitida: exige motivo, se devuelve solo ese campo y sin el documento no se puede reenviar.
        Assert.False((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.DecidirBrechaAsync(id, PtForm.MAT, v, "contratos", false, " "))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.DecidirBrechaAsync(id, PtForm.MAT, v, "contratos", false, "Lo citan las notas"))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.DevolverAsync(id, PtForm.MAT, v, null))).Ok);
        var f = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.MAT)))!;
        Assert.Equal(["contratos"], f.Editables);
        Assert.Contains("no admiti\u00f3", f.Errores["contratos"]);
        Assert.False((await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, f.Item.Version, true))).Ok);

        // Insiste con otro motivo y ahora se admite.
        r = await Declarar("contratos", f.Item.Version);
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.MAT, r.Version, true))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.DecidirBrechaAsync(id, PtForm.MAT, v, "contratos", true, null))).Ok);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.CerrarObservacionAsync(id, PtForm.MAT, v, "contratos"))).Ok);
        r = null;
        var ok = await Firma(e, id, PtForm.MAT, e.Diego, (s, v) => s.AceptarAsync(id, PtForm.MAT, v));
        Assert.True(ok.Ok, ok.Mensaje);
    }

    [Fact]
    public async Task P01_NVB_CompuertaArrMueveLosFlujosYSeRevierte()
    {
        var (e, id) = await ActivoAsync("PTG Arr");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.Equal("Insumos del cliente", await ColumnaAsync(e, id, PtObligacion.IL));
        Assert.Contains("C-ARR bloqueada", (await ArrAsync(e, id, e.Sofia)).Mensaje);
        // Mientras falte algo el boton del socio sale bloqueado con el motivo; a los demas no se les muestra.
        Assert.StartsWith("Faltan aceptar: F1", (await e.Como(e.Sofia, s => s.FichaAsync(id)))!.FaltaArr);
        Assert.StartsWith("Faltan aceptar: F1", (await e.Form(e.Sofia, s => s.InsumosAsync(id)))!.Arr.Falta);
        Assert.Null((await e.Como(e.Gerente, s => s.FichaAsync(id)))!.FaltaArr);
        await AceptarTodosAsync(e, id, mario);
        Assert.Null((await e.Como(e.Sofia, s => s.FichaAsync(id)))!.FaltaArr);

        // Con los insumos completos el flujo pasa solo a la compuerta.
        Assert.Equal(PtEncargoEstado.EnValidacion, (await e.Ficha(id)).Estado);
        Assert.Equal("Validaci\u00f3n (C-ARR)", await ColumnaAsync(e, id, PtObligacion.IL));
        Assert.Contains("Solo el socio", (await ArrAsync(e, id, e.Gerente)).Mensaje);
        var arr = (await e.Form(e.Sofia, s => s.InsumosAsync(id)))!.Arr;
        Assert.True(arr.PuedeAprobar);
        Assert.Null(arr.Falta);
        Assert.Contains("brecha(s) admitida(s)", (await ArrAsync(e, id, e.Sofia, conBrechas: false)).Mensaje);
        var r = await ArrAsync(e, id, e.Sofia);
        Assert.True(r.Ok, r.Mensaje);
        Assert.Contains("ya fue aprobada", (await ArrAsync(e, id, e.Sofia)).Mensaje); // doble clic
        Assert.Equal(PtEncargoEstado.ArranqueAprobado, (await e.Ficha(id)).Estado);
        Assert.Equal("An\u00e1lisis", await ColumnaAsync(e, id, PtObligacion.IL));

        // NV-B02: la reversa devuelve los flujos y conserva la aprobacion.
        var ver = (await e.Ficha(id)).Version;
        Assert.False((await e.Form(e.Sofia, s => s.RevertirArrAsync(id, ver, ""))).Ok);
        r = await e.Form(e.Sofia, s => s.RevertirArrAsync(id, ver, "Aprobada por error"));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Equal("Validaci\u00f3n (C-ARR)", await ColumnaAsync(e, id, PtObligacion.IL));
        Assert.True((await ArrAsync(e, id, e.Sofia)).Ok);

        // NV-B01: reabrir un aceptado pide volver a aprobar, pero las tareas no se mueven.
        Assert.Contains("Solo el gerente", (await Firma(e, id, PtForm.F3, e.Sofia, (s, v) => s.ReabrirAsync(id, PtForm.F3, v, "x"))).Mensaje);
        Assert.False((await e.Ficha(id)).Reaprobar);
        r = await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.ReabrirAsync(id, PtForm.F3, v, "Lleg\u00f3 otro dato"));
        Assert.True(r.Ok, r.Mensaje);
        var i = (await e.Form(e.Sofia, s => s.InsumosAsync(id)))!;
        Assert.True(i.Arr.Reaprobar);
        Assert.True((await e.Como(e.Gerente, s => s.ListarAsync())).Single(x => x.Id == id).Reaprobar); // la lista tambien lo dice
        Assert.True((await e.Ficha(id)).Reaprobar); // y la cabecera de la ficha
        Assert.Equal(4, i.Arr.Historial.Count);
        Assert.Equal("An\u00e1lisis", await ColumnaAsync(e, id, PtObligacion.IL));
        Assert.False((await e.AvanzarAsync(Prog(await e.Ficha(id), PtObligacion.IL).Tarea!, e.Diego)).IsOk);
        Assert.Contains("C-ARR bloqueada", (await ArrAsync(e, id, e.Sofia)).Mensaje);
    }

    [Fact]
    public async Task NvB01_ElClientePideReabrirYElGerenteVeElImpactoYResponde()
    {
        var (e, id) = await ActivoAsync("PTG Pedido");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        var rita = await ClienteAsync(e, id, "Rita", PtAccesoRol.Colaborador, PtForm.F3);
        await AceptarTodosAsync(e, id, mario);
        async Task<PtGuardado> Pedir(Usuario u, string motivo) { var v = await VersionAsync(e, id, PtForm.F3); return await e.Form(u, s => s.PedirReaperturaAsync(id, PtForm.F3, v, motivo)); }
        async Task<PtFormItemDto> F3(Usuario u) => (await e.Form(u, s => s.AbrirAsync(id, PtForm.F3)))!.Item;

        // Lo pide el administrador, con motivo y una sola vez.
        Assert.True((await F3(mario)).PuedePedir);
        Assert.False((await F3(rita)).PuedePedir);
        Assert.False((await F3(e.Gerente)).PuedePedir);
        Assert.Contains("Solo el administrador", (await Pedir(rita, "x")).Mensaje);
        Assert.Contains("Solo el administrador", (await Pedir(e.Gerente, "x")).Mensaje);
        Assert.False((await Pedir(mario, " ")).Ok);
        var p = await Pedir(mario, "Falt\u00f3 un segmento");
        Assert.True(p.Ok, p.Mensaje);
        Assert.Contains("ya pidi\u00f3", (await Pedir(mario, "Otra vez")).Mensaje);
        Assert.False((await F3(mario)).PuedePedir);
        Assert.Equal("Falt\u00f3 un segmento", (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios.Single(f => f.Clave == PtForm.F3).Pedido!.Motivo);
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { Assert.True(await ctx.Notifications.AnyAsync(n => n.RecipientTenantUserId == e.Gerente.TenantUserId && n.Title.Contains("pide reabrir el F3"))); }

        // El gerente lo niega: sigue aceptado, el cliente ve el motivo y puede volver a pedirlo.
        Assert.Contains("Solo el gerente", (await Firma(e, id, PtForm.F3, e.Sofia, (s, v) => s.NegarReaperturaAsync(id, PtForm.F3, v, "x"))).Mensaje);
        Assert.False((await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.NegarReaperturaAsync(id, PtForm.F3, v, ""))).Ok);
        var r = await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.NegarReaperturaAsync(id, PtForm.F3, v, "Ya est\u00e1 en el informe"));
        Assert.True(r.Ok, r.Mensaje);
        var item = await F3(mario);
        Assert.Equal((PtFormEstado.Aceptado, "Ya est\u00e1 en el informe", true), (item.Estado, item.Pedido!.Respuesta, item.PuedePedir));
        Assert.Contains("no tiene un pedido", (await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.NegarReaperturaAsync(id, PtForm.F3, v, "x"))).Mensaje);
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { Assert.True(await ctx.Notifications.AnyAsync(n => n.RecipientTenantUserId == mario.TenantUserId && n.Title.Contains("no reabre el F3"))); }
        Assert.True((await Pedir(mario, "Es necesario")).Ok);

        // El impacto sale antes de confirmar y es lo que pasa al reabrir.
        Task<IReadOnlyList<string>> Impacto(PtForm k) => e.Como(e.Gerente, s => s.ImpactoReaperturaAsync(id, k));
        Assert.Contains("no se puede aprobar", Assert.Single(await Impacto(PtForm.F3)));
        Assert.True((await ArrAsync(e, id, e.Sofia)).Ok);
        r = await e.Como(e.Diego, s => s.RedactarAsync(id, null, 0));
        Assert.True(r.Ok, r.Mensaje);
        var impacto = await Impacto(PtForm.F3);
        Assert.Contains(impacto, x => x.Contains("Requiere re-aprobaci\u00f3n"));
        var avisadas = Assert.Single(impacto, x => x.StartsWith("Secciones", StringComparison.Ordinal));
        Assert.DoesNotContain(impacto, x => x.Contains("sujeci\u00f3n"));
        Assert.Contains(await Impacto(PtForm.MAT), x => x.Contains("sujeci\u00f3n deja de estar en firme"));
        Assert.Empty(await e.Como(mario, s => s.ImpactoReaperturaAsync(id, PtForm.F3))); // el cliente no lo ve
        async Task<List<string>> Viejas() => (await e.Como(e.Diego, s => s.DocumentoAsync(id)))!.Secciones.Where(s => s.Desactualizada).Select(s => s.Nodo.Codigo).ToList();
        Assert.Empty(await Viejas()); // mirar el impacto no cambia nada

        r = await Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.ReabrirAsync(id, PtForm.F3, v, "Puede corregirlo"));
        Assert.True(r.Ok, r.Mensaje);
        var viejas = await Viejas();
        Assert.NotEmpty(viejas);
        Assert.Equal(viejas.Count, avisadas.Split("; ").Length);
        Assert.All(viejas, c => Assert.Contains(c + " ", avisadas));
        item = await F3(mario);
        Assert.Equal((PtFormEstado.Devuelto, null, false), (item.Estado, item.Pedido, item.PuedePedir));
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("a pedido de Mario"));
        Assert.Empty(await Impacto(PtForm.F3)); // ya no esta aceptado
    }

    [Fact]
    public async Task M02_LaTablaDeCompetidoresAgregaYQuitaFilas()
    {
        var (e, id) = await ActivoAsync("PTG Competidores");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        static JsonObject Fila(string nombre) => new() { ["nombre"] = nombre };
        var v = 0L;
        foreach (var filas in new[] { new JsonArray(Fila("Envases Andinos")), new JsonArray(Fila("Envases Andinos"), Fila("")), new JsonArray(Fila("Envases Andinos")) })
        {
            var r = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F3, v, "competidores", filas));
            Assert.True(r.Ok, r.Mensaje);
            v = r.Version;
        }
        var f = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.F3)))!;
        Assert.Equal("Envases Andinos", Assert.Single(PtFormReglas.Filas(f.Datos, "competidores"))["nombre"]);
    }

    [Fact]
    public async Task N02_SinPrestamosElF4SeEnviaCorto()
    {
        var (e, id) = await ActivoAsync("PTG F4 corto");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        Assert.True((await Firma(e, id, PtForm.F4, e.Gerente, (s, v) => s.NoAplicaAsync(id, PtForm.F4, v, "Sin financiamiento"))).Ok);
        Assert.True((await Firma(e, id, PtForm.F4, e.Gerente, (s, v) => s.ReactivarAsync(id, PtForm.F4, v))).Ok);
        var v0 = await VersionAsync(e, id, PtForm.F4);
        var r = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F4, v0, "prestamos", JsonValue.Create("No")));
        Assert.True(r.Ok, r.Mensaje);
        var f = (await e.Form(mario, s => s.AbrirAsync(id, PtForm.F4)))!;
        Assert.Equal(["1"], PtFormReglas.Visibles(f.Def, f.Datos).Select(c => c.Seccion).Distinct());
        Assert.Equal(100, f.Item.Avance);
        var envio = await e.Form(mario, s => s.EnviarAsync(id, PtForm.F4, r.Version, true));
        Assert.True(envio.Ok, envio.Mensaje);
        Assert.Equal(PtFormEstado.Enviado, (await e.Form(e.Diego, s => s.AbrirAsync(id, PtForm.F4)))!.Item.Estado);
    }

    [Fact]
    public async Task Q01_SinGrupoElF6NoAplica_SeReactivaYSeVuelveAMarcar()
    {
        var e = await EscenarioAsync("PTG Sin grupo");
        Assert.True((await e.InstalarAsync(e.Sofia)).Ok);
        var id = await e.CrearAsync(Nuevo("900123451") with { GrupoMultinacional = false, Matriz = null });
        var a = await e.Ger(id, (s, v) => s.ActivarAsync(id, v, new DateOnly(2026, 7, 31)));
        Assert.True(a.Ok, a.Mensaje);
        async Task<PtFormItemDto> F6() => (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios.Single(f => f.Clave == PtForm.F6);
        Assert.Equal((PtFormEstado.NoAplica, "La entidad no pertenece a un grupo multinacional"), ((await F6()).Estado, (await F6()).MotivoNoAplica));
        Assert.True((await Firma(e, id, PtForm.F6, e.Gerente, (s, v) => s.ReactivarAsync(id, PtForm.F6, v))).Ok);
        Assert.Equal(PtFormEstado.Pendiente, (await F6()).Estado); // lo decidio una persona: el sistema no lo vuelve a quitar
        Assert.Contains("motivo", (await Firma(e, id, PtForm.F6, e.Gerente, (s, v) => s.NoAplicaAsync(id, PtForm.F6, v, " "))).Mensaje);
        Assert.True((await Firma(e, id, PtForm.F6, e.Gerente, (s, v) => s.NoAplicaAsync(id, PtForm.F6, v, "No pertenece a un grupo"))).Ok);
        Assert.Equal((PtFormEstado.NoAplica, "No pertenece a un grupo"), ((await F6()).Estado, (await F6()).MotivoNoAplica));
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto == "F6 marcado No aplica: No pertenece a un grupo" && b.Por == "Gerardo");
    }

    [Fact]
    public async Task Q02_ConsolidadosSobreElUmbralAvisanDelPaisPorPais()
    {
        var (e, id) = await ActivoAsync("PTG Umbral");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        await LlenarAsync(e, id, PtForm.F6, mario);
        async Task<PtFormularioDto> Poner(string valor)
        {
            var v = await VersionAsync(e, id, PtForm.F6);
            var r = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F6, v, "ingresosConsol", JsonValue.Create(valor)));
            Assert.True(r.Ok, r.Mensaje);
            return (await e.Form(mario, s => s.AbrirAsync(id, PtForm.F6)))!;
        }
        Assert.Contains("por debajo del umbral", (await Poner("1000000000000")).Calculos["umbral"]);
        var f = await Poner("5000000000000");
        Assert.Contains("superan el umbral", f.Calculos["umbral"]);
        Assert.DoesNotContain((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("RN-PT-15")); // aun es borrador
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F6, f.Item.Version, true))).Ok);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("RN-PT-15"));
    }

    [Fact]
    public async Task ParticipacionesQueNoSuman100_ImpidenEnviarSiElAnoLoPide()
    {
        var (e, id) = await ActivoAsync("PTG Suma");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        async Task Exige(bool? si) { await using var ctx = _fixture.CreateContext(e.Tenant); await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.SumaExigida, si)); }
        await LlenarAsync(e, id, PtForm.F3, mario);
        var tabla = new JsonArray(new JsonObject { ["segmento"] = "A", ["pct"] = "60" }, new JsonObject { ["segmento"] = "B", ["pct"] = "30" });
        var r = await e.Form(mario, async s => await s.GuardarAsync(id, PtForm.F3, await VersionAsync(e, id, PtForm.F3), "ventasSegmento", tabla));
        Assert.True(r.Ok, r.Mensaje);
        await Exige(true);
        var no = await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, r.Version, true));
        Assert.False(no.Ok);
        Assert.Contains("Ventas por segmento", no.Mensaje);
        await Exige(null); // inicial: solo avisa y queda en la bitacora
        Assert.True((await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, r.Version, true))).Ok);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("suman 90 %"));
    }

    [Fact]
    public async Task ToleranciaDeLaSuma_LaMismaAlEnviarYAlAceptar()
    {
        var (e, id) = await ActivoAsync("PTG Tolerancia");
        var mario = await ClienteAsync(e, id, "Mario", PtAccesoRol.Administrador);
        async Task Puntos(decimal? n) { await using var ctx = _fixture.CreateContext(e.Tenant); await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.SumaExigida, true).SetProperty(p => p.ToleranciaSuma, n)); }
        async Task<PtResult> Enviar(string segundo)
        {
            var tabla = new JsonArray(new JsonObject { ["segmento"] = "A", ["pct"] = "60" }, new JsonObject { ["segmento"] = "B", ["pct"] = segundo });
            var v = await VersionAsync(e, id, PtForm.F3);
            var r = await e.Form(mario, s => s.GuardarAsync(id, PtForm.F3, v, "ventasSegmento", tabla));
            Assert.True(r.Ok, r.Mensaje);
            return await e.Form(mario, s => s.EnviarAsync(id, PtForm.F3, r.Version, true));
        }
        Task<PtResult> Aceptar() => Firma(e, id, PtForm.F3, e.Gerente, (s, v) => s.AceptarAsync(id, PtForm.F3, v));
        await LlenarAsync(e, id, PtForm.F3, mario);

        await Puntos(1);
        Assert.False((await Enviar("38")).Ok);   // 98 %
        Assert.False((await Enviar("42")).Ok);   // 102 %
        Assert.True((await Enviar("39")).Ok);    // 99 %

        await Puntos(null); // sin tolerancia la firma tampoco lo acepta, y dice por que
        var no = await Aceptar();
        Assert.False(no.Ok);
        Assert.Contains("las participaciones suman 99 %; deben sumar 100 % (RN-PT-46)", no.Mensaje);
        Assert.Contains((await e.Ficha(id)).Bitacora, b => b.Texto.Contains("suman 99 %"));
        await Puntos(1);
        var si = await Aceptar();
        Assert.True(si.Ok, si.Mensaje);
    }

    private async Task<PtInsumos> InsumosDe(Escenario e, Guid id)
    {
        await using var ctx = _fixture.CreateContext(e.Tenant);
        return (await PtInsumos.CargarAsync(ctx, id, false, default))!;
    }

    [Fact]
    public async Task N01_NoAplicaNoCuentaYVuelveAExigirse()
    {
        var (e, id) = await ActivoAsync("PTG NoAplica");
        var f = (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios;
        // Lo que las obligaciones necesitan no se quita: la opcion inicial son F1, F6 y la matriz.
        Assert.Equal([PtForm.F1, PtForm.F6, PtForm.MAT], f.Where(x => x.Fijo is not null).Select(x => x.Clave));
        foreach (var k in new[] { PtForm.F1, PtForm.F6, PtForm.MAT }) { Assert.Contains($"{k} no se puede marcar No aplica", (await Firma(e, id, k, e.Gerente, (s, v) => s.NoAplicaAsync(id, k, v, "x"))).Mensaje); }
        // Con otra opcion en el ano si se puede; si despues vuelve la inicial, C-ARR pide reactivarlo.
        async Task Fijos(string? v) { await using var ctx = _fixture.CreateContext(e.Tenant); await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.FormulariosFijos, v)); }
        await Fijos("");
        Assert.True((await Firma(e, id, PtForm.MAT, e.Gerente, (s, v) => s.NoAplicaAsync(id, PtForm.MAT, v, "La carga la firma"))).Ok);
        Assert.Empty((await InsumosDe(e, id)).MalMarcados);
        await Fijos(null);
        Assert.Equal([PtForm.MAT], (await InsumosDe(e, id)).MalMarcados);
        Assert.True((await Firma(e, id, PtForm.MAT, e.Gerente, (s, v) => s.ReactivarAsync(id, PtForm.MAT, v))).Ok);

        var libre = f.First(x => x.Estado == PtFormEstado.Pendiente && x.Fijo is null).Clave;
        Assert.Contains("Solo el gerente o el socio", (await Firma(e, id, libre, e.Diego, (s, v) => s.NoAplicaAsync(id, libre, v, "x"))).Mensaje);
        Assert.False((await Firma(e, id, libre, e.Gerente, (s, v) => s.NoAplicaAsync(id, libre, v, null))).Ok);
        Assert.True((await Firma(e, id, libre, e.Gerente, (s, v) => s.NoAplicaAsync(id, libre, v, "Sin operaciones"))).Ok);
        var item = (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios.Single(x => x.Clave == libre);
        Assert.Equal((PtFormEstado.NoAplica, "Sin operaciones"), (item.Estado, item.MotivoNoAplica));
        Assert.True((await Firma(e, id, libre, e.Gerente, (s, v) => s.ReactivarAsync(id, libre, v))).Ok);
        Assert.Equal(PtFormEstado.Pendiente, (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios.Single(x => x.Clave == libre).Estado);

        // Uno que el sistema marco solo tambien se puede reactivar.
        if (f.FirstOrDefault(x => x.Estado == PtFormEstado.NoAplica) is { } auto)
        {
            Assert.True((await Firma(e, id, auto.Clave, e.Gerente, (s, v) => s.ReactivarAsync(id, auto.Clave, v))).Ok);
            Assert.Equal(PtFormEstado.Pendiente, (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios.Single(x => x.Clave == auto.Clave).Estado);
        }
    }

    [Fact]
    public async Task F03_F05_ElGuardaBloqueaYDejaElIntentoEnLaBitacora()
    {
        var (e, id) = await ActivoAsync("PTG Guarda");
        var prog = Prog(await e.Ficha(id), PtObligacion.IL);
        var paso = await e.AvanzarAsync(prog.Tarea!, e.Gerente);
        Assert.False(paso.IsOk);
        Assert.Contains("El cliente no ha enviado", paso.Error);

        var mover = await e.VeredictoAsync(prog.TareaId!.Value, TaskAdvanceKind.MoveColumn, e.Gerente, desde: 1, hasta: 3);
        Assert.Equal(TaskAdvanceOutcome.Deny, mover.Outcome);
        Assert.Contains("El cliente no ha enviado", mover.Message);
        await e.VeredictoAsync(prog.TareaId.Value, TaskAdvanceKind.MoveColumn, e.Gerente, desde: 1, hasta: 3); // repetido: una sola linea
        Assert.Contains("la mueve el flujo", (await e.VeredictoAsync(prog.TareaId.Value, TaskAdvanceKind.MoveColumn, e.Gerente, desde: 1, hasta: 0)).Message);
        foreach (var k in new[] { TaskAdvanceKind.Archive, TaskAdvanceKind.ChangeStatus, TaskAdvanceKind.RemoveFromBoard, TaskAdvanceKind.TransferBoard })
        {
            Assert.Equal(TaskAdvanceOutcome.Deny, (await e.VeredictoAsync(prog.TareaId.Value, k, e.Gerente)).Outcome);
        }
        Assert.Equal(TaskAdvanceOutcome.Allow, (await e.VeredictoAsync(Guid.NewGuid(), TaskAdvanceKind.Archive, e.Gerente)).Outcome); // tarea de otro modulo

        await e.EscribirIntentosAsync();
        var bit = (await e.Ficha(id)).Bitacora.Where(b => b.Texto.StartsWith("Intento bloqueado de", StringComparison.Ordinal)).ToList();
        Assert.Single(bit, b => b.Texto.Contains("a otra columna: El cliente no ha enviado"));
        Assert.Contains(bit, b => b.Texto.Contains("completar"));
    }

    [Fact]
    public async Task Guarda_CancelarDesdeElModuloCierraLaTareaYSiFallaNoQuedaNada()
    {
        var (e, id) = await ActivoAsync("PTG Cancelar");
        var tarea = Prog(await e.Ficha(id), PtObligacion.IL).TareaId!.Value;
        Assert.Equal(TaskAdvanceOutcome.Deny, (await e.VeredictoAsync(tarea, TaskAdvanceKind.CancelFlow, e.Gerente)).Outcome);
        Assert.False(await Cancelar(marcar: false, confirmar: true)); // sin cancelar el encargo, la tarea no se archiva
        Assert.True(await Cancelar(marcar: true, confirmar: false));
        Assert.Equal((PtEncargoEstado.EnRecoleccion, false), await Estado()); // se deshizo todo
        Assert.True(await Cancelar(marcar: true, confirmar: true)); // el guarda ve el estado sin confirmar de la misma transaccion
        Assert.Equal((PtEncargoEstado.Cancelado, true), await Estado());
        Assert.Equal(TaskAdvanceOutcome.Deny, (await e.VeredictoAsync(tarea, TaskAdvanceKind.CompleteStep, e.Gerente)).Outcome);
        Assert.Equal(TaskAdvanceOutcome.Allow, (await e.VeredictoAsync(tarea, TaskAdvanceKind.CancelFlow, e.Gerente)).Outcome);

        async Task<bool> Cancelar(bool marcar, bool confirmar)
        {
            await using var ctx = _fixture.CreateContext(e.Tenant);
            await using var tx = await ctx.Database.BeginTransactionAsync();
            if (marcar)
            {
                (await ctx.PtEncargos.SingleAsync(x => x.Id == id)).Estado = PtEncargoEstado.Cancelado;
                await ctx.SaveChangesAsync();
            }
            var r = await e.Tareas(ctx, e.Gerente).ArchiveAsync(tarea, e.Gerente.PlatformUserId, "Gerardo");
            if (r.IsOk && confirmar) { await tx.CommitAsync(); } else { await tx.RollbackAsync(); }
            return r.IsOk;
        }

        async Task<(PtEncargoEstado, bool)> Estado()
        {
            await using var ctx = _fixture.CreateContext(e.Tenant);
            return ((await ctx.PtEncargos.SingleAsync(x => x.Id == id)).Estado, (await ctx.TaskItems.IgnoreQueryFilters().SingleAsync(x => x.Id == tarea)).IsArchived);
        }
    }

    [Fact]
    public async Task Ejemplos_TraenFormulariosValidosYCompuertas()
    {
        var e = await EscenarioAsync("PTG Ejemplos");
        var r = await e.Ejemplos();
        Assert.True(r.Ok, r.Mensaje);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var ids = await ctx.PtEncargos.ToDictionaryAsync(x => x.Codigo, x => x.Id);
        foreach (var (codigo, id) in ids)
        {
            var ins = (await PtInsumos.CargarAsync(ctx, id, false, default))!;
            Assert.All(ins.Formularios.Where(f => f.Estado is PtFormEstado.Enviado or PtFormEstado.Aceptado), f => Assert.True(f.Errores().Count == 0, $"{codigo} {f.Clave}: {string.Join("; ", f.Errores().Select(x => $"{x.Key} {x.Value}"))}"));
            if (ins.ArrAprobada) { Assert.Null(ins.MotivoArr()); Assert.True(ins.Completos, codigo); }
        }
        Assert.True((await PtInsumos.CargarAsync(ctx, ids["ENC-25-003"], false, default))!.ArrAprobada);
        Assert.Empty(await ctx.PtAccesos.ToListAsync()); // las cuentas solo se crean en la Empresa de demostracion
        Assert.Equal(7, await ctx.FormDefinitions.CountAsync(f => f.Code.StartsWith("FORX-20")));
        var n = await ctx.PtFormularios.CountAsync();
        await e.Ejemplos();
        Assert.Equal(n, await ctx.PtFormularios.CountAsync());
    }

    // ============================================== Apoyo ==============================================

    private async Task<Usuario> ClienteAsync(Escenario e, Guid encargo, string nombre, PtAccesoRol rol, params PtForm[] formularios)
    {
        var u = await SeedUserAsync(e.Tenant, nombre, TenantRole.Advisor);
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var cliente = await ctx.PtEncargos.Where(x => x.Id == encargo).Select(x => x.ClienteId).SingleAsync();
        var a = new PtAcceso { TenantId = e.Tenant, ClienteId = cliente, TenantUserId = u.TenantUserId, Rol = rol };
        ctx.PtAccesos.Add(a);
        ctx.PtAccesoFormularios.AddRange(formularios.Select(k => new PtAccesoFormulario { TenantId = e.Tenant, AccesoId = a.Id, EncargoId = encargo, Formulario = k }));
        await ctx.SaveChangesAsync();
        return u;
    }

    private async Task<long> VersionAsync(Escenario e, Guid id, PtForm k)
    {
        await using var ctx = _fixture.CreateContext(e.Tenant);
        return await ctx.PtFormularios.Where(f => f.EncargoId == id && f.Clave == k).Select(f => f.Version).SingleOrDefaultAsync();
    }

    private async Task<PtResult> Firma(Escenario e, Guid id, PtForm k, Usuario u, Func<IPtFormulariosService, long, Task<PtResult>> f)
    {
        var v = await VersionAsync(e, id, k);
        return await e.Form(u, s => f(s, v));
    }

    private static async Task<PtResult> ArrAsync(Escenario e, Guid id, Usuario u, bool conBrechas = true)
    {
        var v = (await e.Ficha(id)).Version;
        return await e.Form(u, s => s.AprobarArrAsync(id, v, conBrechas));
    }

    private async Task LlenarAsync(Escenario e, Guid id, PtForm k, Usuario u)
    {
        PtFormContexto x;
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { x = (await PtInsumos.CargarAsync(ctx, id, false, default))!.Contexto; }
        var def = PtFormCatalogo.De(k);
        var v = await VersionAsync(e, id, k);
        foreach (var (campo, valor) in PtEjemplos.Datos(def, x))
        {
            var c = def.Campo(campo)!;
            var plantilla = campo == "matrizXls" ? await PlantillaAsync(e, id, u) : null;
            var r = plantilla is not null ? await e.Form(u, s => s.ConfirmarMatrizAsync(id, v, "matriz.xlsx", plantilla))
                : c.Tipo == PtCampoTipo.Archivo ? await e.Form(u, s => s.AdjuntarAsync(id, k, v, campo, valor!.ToString(), new MemoryStream([1, 2, 3])))
                : await e.Form(u, s => s.GuardarAsync(id, k, v, campo, valor?.DeepClone()));
            Assert.True(r.Ok, $"{k}.{campo}: {r.Mensaje}");
            v = r.Version;
        }
    }

    private async Task EnviarAsync(Escenario e, Guid id, PtForm k, Usuario u)
    {
        await LlenarAsync(e, id, k, u);
        var v = await VersionAsync(e, id, k);
        var r = await e.Form(u, s => s.EnviarAsync(id, k, v, true));
        Assert.True(r.Ok, $"{k}: {r.Mensaje} {string.Join("; ", (await e.Form(u, s => s.AbrirAsync(id, k)))!.Errores.Select(x => $"{x.Key} {x.Value}"))}");
    }

    /// <summary>Todos aceptados, con una brecha admitida en los contratos de la matriz.</summary>
    private async Task AceptarTodosAsync(Escenario e, Guid id, Usuario cliente)
    {
        foreach (var k in (await e.Form(e.Gerente, s => s.InsumosAsync(id)))!.Formularios.Where(f => f.Estado != PtFormEstado.NoAplica).Select(f => f.Clave).ToList())
        {
            if (k == PtForm.MAT)
            {
                await LlenarAsync(e, id, k, cliente);
                var v = await VersionAsync(e, id, k);
                var b = await e.Form(cliente, s => s.DeclararBrechaAsync(id, k, v, "contratos", "No hay contratos escritos"));
                Assert.True((await e.Form(cliente, s => s.EnviarAsync(id, k, b.Version, true))).Ok);
                Assert.True((await Firma(e, id, k, e.Diego, (s, x) => s.DecidirBrechaAsync(id, k, x, "contratos", true, null))).Ok);
            }
            else { await EnviarAsync(e, id, k, cliente); }
            var r = await Firma(e, id, k, e.Diego, (s, v) => s.AceptarAsync(id, k, v));
            Assert.True(r.Ok, $"{k}: {r.Mensaje}");
        }
    }

    private async Task<string> ColumnaAsync(Escenario e, Guid id, PtObligacion o)
    {
        var tarea = Prog(await e.Ficha(id), o).TareaId;
        await using var ctx = _fixture.CreateContext(e.Tenant);
        return await ctx.TaskItems.Where(t => t.Id == tarea).Join(ctx.TaskBoardColumns, t => t.ColumnId, c => (Guid?)c.Id, (_, c) => c.Name).SingleAsync();
    }

    private sealed partial class Escenario
    {
        public Almacen Archivos { get; } = new();
        private readonly PtIntentos _intentos = new(TimeProvider.System);

        private TaskAdvanceGate Puerta(EcorexDbContext ctx) => new([new PtAdvanceGuard(ctx, _intentos)], NullLogger<TaskAdvanceGate>.Instance);
        private WorkflowEngine Motor(EcorexDbContext ctx, ITenantContext t) => new(ctx, t, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster(), null, Puerta(ctx));
        public TaskItemService Tareas(EcorexDbContext ctx, Usuario u)
        {
            var t = new Ctx(tenant, u.PlatformUserId);
            return new TaskItemService(ctx, t, new SequenceService(ctx, t), Motor(ctx, t), new NoOpEmailSender(), new NodeAssigneeResolver(ctx), advanceGate: Puerta(ctx));
        }

        public async Task<T> Form<T>(Usuario u, Func<IPtFormulariosService, Task<T>> f)
        {
            await using var ctx = fixture.CreateContext(tenant);
            var t = new Ctx(tenant, u.PlatformUserId);
            return await f(new PtFormulariosService(ctx, t, new PtParametrosService(ctx, t, new PtReloj(new Reloj(Hoy), [])), new PtFlujos(ctx, Motor(ctx, t)), Archivos, new PtReloj(new Reloj(Hoy), []), new PtArchivosOpciones(1), _intentos));
        }

        /// <summary>Intenta completar el paso vigente con el guarda puesto, como lo hace la app.</summary>
        public async Task<WorkflowResult<WorkflowInstanceDto>> AvanzarAsync(string tarea, Usuario u)
        {
            await using var ctx = fixture.CreateContext(tenant);
            var paso = await ctx.WorkflowStepHistories.SingleAsync(s => s.IsCurrent && s.Status == WorkflowStepStatus.Pending && ctx.TaskItems.Any(x => x.Number == tarea && x.Id == s.Instance!.TaskItemId));
            return await Motor(ctx, new Ctx(tenant, u.PlatformUserId)).CompleteStepAsync(paso.InstanceId, paso.Id, u.TenantUserId);
        }

        public async Task<TaskAdvanceVerdict> VeredictoAsync(Guid tarea, TaskAdvanceKind k, Usuario u, int? desde = null, int? hasta = null)
        {
            await using var ctx = fixture.CreateContext(tenant);
            return await Puerta(ctx).CheckAsync(new TaskAdvanceRequest(tenant, tarea, k, FromColumnOrder: desde, ToColumnOrder: hasta, ActorTenantUserId: u.TenantUserId), default);
        }

        public async Task EscribirIntentosAsync()
        {
            while (_intentos.Pendientes.TryRead(out var i))
            {
                await using var ctx = fixture.CreateContext(tenant);
                await new PtIntentosBitacora(ctx, new PtReloj(new Reloj(Hoy), [])).EscribirAsync(i);
            }
        }
    }

    /// <summary>Almacenamiento en memoria: lee de verdad el archivo, para que se mida y se corte en el tope.</summary>
    private sealed class Almacen : IFileStorageService
    {
        private readonly Dictionary<Guid, FileStorageContent> _archivos = [];
        public List<string?> Tipos { get; } = [];
        public int Borrados { get; private set; }
        private readonly Dictionary<Guid, (string, string?, string?, string)> _llaves = [];

        // Como el indice unico de stored_files: el mismo nombre en la misma referencia revienta.
        private void Unico(Guid id, string modulo, string? ref1, string? ref2, string nombre)
            => _llaves[id] = _llaves.ContainsValue((modulo, ref1, ref2, nombre)) ? throw new InvalidOperationException($"Ya existe {ref1}/{ref2}/{nombre}") : (modulo, ref1, ref2, nombre);

        public Task<StoredFileDto> SaveAsync(FileStorageSaveRequest r, CancellationToken ct = default)
        {
            var id = Guid.CreateVersion7();
            Unico(id, r.Module, r.Ref1, r.Ref2, r.FileName);
            _archivos[id] = new FileStorageContent(r.Content, r.ContentType ?? "", r.FileName);
            Tipos.Add(r.ContentType);
            return Task.FromResult(new StoredFileDto(id, r.Module, r.Ref1, r.Ref2, r.FileName, r.ContentType, r.Content.Length, DateTimeOffset.UtcNow, "prueba"));
        }

        public Task<IReadOnlyList<StoredFileDto>> ListAsync(string module, string? ref1 = null, string? ref2 = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<StoredFileDto>>([]);
        public Task<StoredFileDto?> GetAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult<StoredFileDto?>(null);
        public Task<FileStorageContent?> ReadAsync(Guid fileId, CancellationToken ct = default) => Task.FromResult(_archivos.GetValueOrDefault(fileId));
        public Task<FileStorageContent?> ReadForTenantAsync(Guid fileId, Guid tenantId, CancellationToken ct = default) => ReadAsync(fileId, ct);
        public Task<StoredFileDto?> FindAsync(string module, string? ref1, string? ref2, string fileName, CancellationToken ct = default) => Task.FromResult<StoredFileDto?>(null);
        public Task<IReadOnlyCollection<string>> ListRefsWithFilesAsync(string module, CancellationToken ct = default) => Task.FromResult<IReadOnlyCollection<string>>([]);
        public Task<bool> DeleteAsync(Guid fileId, CancellationToken ct = default) { Borrados++; _llaves.Remove(fileId); return Task.FromResult(_archivos.Remove(fileId)); }
    }
}
