using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>Configuracion de la conciliacion bancaria (ADR-0263): cuentas, plantillas, clases, reglas, campos y plazos.</summary>
public interface ICbanConfigService
{
    Task<CbanConfigDto> CargarAsync(CancellationToken ct = default);
    Task<CbanResult> GuardarCuentaAsync(CbanCuentaDto cuenta, CancellationToken ct = default);
    Task<CbanResult> EliminarCuentaAsync(Guid id, CancellationToken ct = default);
    Task<CbanResult> GuardarPlantillaAsync(CbanPlantillaDto plantilla, CancellationToken ct = default);
    Task<CbanResult> EliminarPlantillaAsync(Guid id, CancellationToken ct = default);
    Task<CbanResult> GuardarClaseAsync(CbanClaseDto clase, CancellationToken ct = default);
    Task<CbanResult> GuardarReglaAsync(CbanReglaDto regla, CancellationToken ct = default);
    Task<CbanResult> GuardarCampoAsync(CbanCampoDto campo, CancellationToken ct = default);
    Task<CbanResult> EliminarCampoAsync(Guid id, CancellationToken ct = default);
    Task<CbanResult> GuardarAjustesAsync(CbanAjustesDto ajustes, CancellationToken ct = default);
    /// <summary>Cambia la cuenta de un asiento que no sale de una clase. Sin cuenta, vuelve a la de ejemplo.</summary>
    Task<CbanResult> GuardarCuentaDeAsientoAsync(string clave, string? cuenta, string? nombre, CancellationToken ct = default);
}

public sealed partial class CbanConfigService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock) : ICbanConfigService
{
    private static readonly string[] TiposCampo = ["Text", "Number", "Date", "Bool", "Select"];

    public async Task<CbanConfigDto> CargarAsync(CancellationToken ct = default)
    {
        await SembrarAsync(db, tenant, ct);
        var ajustes = await db.CbanAjustes.AsNoTracking().FirstAsync(ct);
        var reglas = await db.CbanReglas.AsNoTracking().ToDictionaryAsync(r => r.Codigo, ct);
        return new(
            (await db.CbanCuentas.AsNoTracking().OrderBy(c => c.Banco).ThenBy(c => c.Numero).ToListAsync(ct)).Select(Dto).ToList(),
            (await db.CbanPlantillas.AsNoTracking().OrderBy(p => p.Nombre).ToListAsync(ct)).Select(p => new CbanPlantillaDto(p.Id, p.Nombre, p.SeparadorDecimal, p.InvertirSigno, Mapa(p.ColumnasJson))).ToList(),
            await db.CbanClases.AsNoTracking().OrderBy(c => c.Orden).Select(c => new CbanClaseDto(c.Id, c.Codigo, c.Nombre, c.Tipo, c.CuentaContable, c.NombreCuenta)).ToListAsync(ct),
            CbanCatalogo.Reglas.Where(d => reglas.ContainsKey(d.Codigo)).Select(d => { var r = reglas[d.Codigo]; return new CbanReglaDto(d.Codigo, d.Nombre, d.Descripcion, d.EsBusqueda, r.Activa, d.UsaDias, d.UsaTolerancia, r.Dias, r.Tolerancia, r.Limite, d.Unidad); }).ToList(),
            (await db.CbanCampos.AsNoTracking().OrderBy(c => c.Orden).ToListAsync(ct)).Select(c => new CbanCampoDto(c.Id, c.FieldKey, c.Label, c.Type, Opciones(c.OptionsJson))).ToList(),
            new(ajustes.DiasChequeVencido, ajustes.DiasConsignacionSinDueno, ajustes.Gmf50, ajustes.CuentaGmfNoDeducible, ajustes.SubcategoriaTareasId, ajustes.AgentePdfId),
            CbanCatalogo.CuentasDeAsiento.Select(d => { var c = CbanCatalogo.CuentaDe(ajustes, d.Clave); return new CbanCuentaAsientoDto(d.Clave, d.Concepto, c.Cuenta, c.Nombre, c != new CbanCta(d.Cuenta, d.NombreCuenta)); }).ToList(),
            await PersonasAsync(db, ct),
            // Un concepto con flujo arrancaria su propio proceso: aqui se necesita una tarea sencilla que caiga en un tablero.
            (await db.ActividadSubcategorias.AsNoTracking().Where(s => !s.IsArchived && s.TaskBoardId != null && s.WorkflowDefinitionId == null)
                .Select(s => new { s.Id, s.Nombre, Tablero = s.TaskBoard!.Name }).ToListAsync(ct)).Select(s => new CbanOpcion(s.Id, $"{s.Nombre} (tablero {s.Tablero})")).OrderBy(s => s.Nombre).ToList(),
            (await db.AiAgents.AsNoTracking().Select(a => new { a.Id, a.Name }).ToListAsync(ct)).Select(a => new CbanOpcion(a.Id, a.Name)).OrderBy(a => a.Nombre).ToList());
    }

    /// <summary>Siembra clases, reglas y ajustes la primera vez, y agrega los que traiga una version nueva. Idempotente.</summary>
    internal static async Task SembrarAsync(IApplicationDbContext db, ITenantContext tenant, CancellationToken ct)
    {
        if (tenant.TenantId is not Guid tid) { throw new InvalidOperationException("La conciliacion bancaria necesita un tenant."); }
        var clases = await db.CbanClases.Select(c => c.Codigo).ToListAsync(ct);
        var reglas = await db.CbanReglas.Select(r => r.Codigo).ToListAsync(ct);
        var cambia = false;
        var orden = 0;
        foreach (var k in CbanCatalogo.Clases)
        {
            orden++;
            if (clases.Contains(k.Codigo)) { continue; }
            db.CbanClases.Add(new() { TenantId = tid, Codigo = k.Codigo, Nombre = k.Nombre, Tipo = k.Tipo, CuentaContable = k.Cuenta, NombreCuenta = k.NombreCuenta, Orden = orden }); cambia = true;
        }
        foreach (var r in CbanCatalogo.Reglas.Where(r => !reglas.Contains(r.Codigo)))
        {
            db.CbanReglas.Add(new() { TenantId = tid, Codigo = r.Codigo, Dias = r.Dias, Tolerancia = r.Tolerancia, Limite = r.Limite }); cambia = true;
        }
        if (!await db.CbanAjustes.AnyAsync(ct)) { db.CbanAjustes.Add(new() { TenantId = tid }); cambia = true; }
        if (cambia) { await db.SaveChangesAsync(ct); }
    }

    internal static async Task<IReadOnlyList<CbanOpcion>> PersonasAsync(IApplicationDbContext db, CancellationToken ct)
        => (await db.TenantUsers.AsNoTracking().Where(u => u.Status == PlatformUserStatus.Active)
            .Join(db.PlatformUsers, u => u.PlatformUserId, p => p.Id, (u, p) => new { u.Id, p.DisplayName, p.Email }).ToListAsync(ct))
            .Select(u => new CbanOpcion(u.Id, string.IsNullOrWhiteSpace(u.DisplayName) ? u.Email : u.DisplayName)).OrderBy(u => u.Nombre).ToList();

    internal static CbanCuentaDto Dto(CbanCuenta c) => new(c.Id, c.Banco, c.Numero, c.Tipo, c.CuentaContable, c.CentroCosto, c.Nit, c.PlantillaId,
        c.ResponsableTenantUserId, c.RevisorTenantUserId, c.AprobadorTenantUserId, c.PideAprobacion, c.Activa);

    public async Task<CbanResult> GuardarCuentaAsync(CbanCuentaDto d, CancellationToken ct = default)
    {
        string banco = d.Banco.Trim(), numero = d.Numero.Trim(), puc = d.CuentaContable.Trim();
        if (banco.Length == 0 || numero.Length == 0 || puc.Length == 0) { return CbanResult.Mal("Escriba el banco, el n\u00famero y la cuenta contable."); }
        if (banco.Length > 120 || numero.Length > 40) { return CbanResult.Mal("El banco o el n\u00famero son demasiado largos."); }
        if (!Cuenta().IsMatch(puc)) { return CbanResult.Mal("La cuenta contable son solo n\u00fameros, entre 4 y 20."); }
        if (d.RevisorId is not null && d.RevisorId == d.ResponsableId) { return CbanResult.Mal("Quien la trabaja no puede ser quien la revisa."); }
        if (d.PideAprobacion && d.AprobadorId is null) { return CbanResult.Mal("Elija qui\u00e9n la aprueba o quite la firma del representante."); }
        var gente = new[] { d.ResponsableId, d.RevisorId, d.AprobadorId }.OfType<Guid>().Distinct().ToList();
        if (await db.TenantUsers.CountAsync(u => gente.Contains(u.Id), ct) != gente.Count) { return CbanResult.Mal("Una de las personas ya no est\u00e1 en la empresa. El\u00edjala de nuevo."); }
        if (d.PlantillaId is Guid pl && !await db.CbanPlantillas.AnyAsync(p => p.Id == pl, ct)) { return CbanResult.Mal("Esa plantilla ya no existe."); }
        if (await db.CbanCuentas.AnyAsync(c => c.Id != d.Id && c.CuentaContable == puc, ct)) { return CbanResult.Mal($"La cuenta contable {puc} ya la tiene otra cuenta."); }
        if (await db.CbanCuentas.AnyAsync(c => c.Id != d.Id && c.Banco == banco && c.Numero == numero, ct)) { return CbanResult.Mal("Esa cuenta del banco ya existe."); }
        var e = d.Id == Guid.Empty ? null : await db.CbanCuentas.FirstOrDefaultAsync(c => c.Id == d.Id, ct);
        if (e is null)
        {
            if (d.Id != Guid.Empty) { return CbanResult.Mal("Esa cuenta ya no existe."); }
            db.CbanCuentas.Add(e = new() { TenantId = tenant.TenantId!.Value });
        }
        else if ((e.Tipo != d.Tipo || e.CuentaContable != puc) && await db.CbanConciliaciones.AnyAsync(c => c.CuentaId == e.Id && c.Estado != CbanEstado.Anulada, ct))
        {
            return CbanResult.Mal("La cuenta ya tiene conciliaciones: no se cambian el tipo ni la cuenta contable.");
        }
        e.Banco = banco; e.Numero = numero; e.Tipo = d.Tipo; e.CuentaContable = puc; e.CentroCosto = V(d.CentroCosto, 40); e.Nit = V(d.Nit, 30); e.PlantillaId = d.PlantillaId;
        e.ResponsableTenantUserId = d.ResponsableId; e.RevisorTenantUserId = d.RevisorId; e.AprobadorTenantUserId = d.AprobadorId; e.PideAprobacion = d.PideAprobacion; e.Activa = d.Activa;
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Cuenta guardada.", e.Id);
    }

    public async Task<CbanResult> EliminarCuentaAsync(Guid id, CancellationToken ct = default)
    {
        var e = await db.CbanCuentas.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (e is null) { return CbanResult.Mal("Esa cuenta ya no existe."); }
        if (await db.CbanConciliaciones.AnyAsync(c => c.CuentaId == id, ct)) { return CbanResult.Mal("La cuenta tiene conciliaciones y no se puede eliminar. Desact\u00edvela."); }
        e.IsDeleted = true; e.DeletedAt = clock.GetUtcNow(); e.DeletedByTenantUserId = await YoAsync(db, tenant, ct);
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Cuenta eliminada.");
    }

    public async Task<CbanResult> GuardarPlantillaAsync(CbanPlantillaDto d, CancellationToken ct = default)
    {
        var nombre = d.Nombre.Trim();
        if (nombre.Length is 0 or > 120) { return CbanResult.Mal("Escriba el nombre de la plantilla."); }
        if (d.SeparadorDecimal is not ("," or ".")) { return CbanResult.Mal("El separador decimal es coma o punto."); }
        if (await db.CbanPlantillas.AnyAsync(p => p.Id != d.Id && p.Nombre == nombre, ct)) { return CbanResult.Mal("Ya hay una plantilla con ese nombre."); }
        var e = d.Id == Guid.Empty ? null : await db.CbanPlantillas.FirstOrDefaultAsync(p => p.Id == d.Id, ct);
        if (e is null) { db.CbanPlantillas.Add(e = new() { TenantId = tenant.TenantId!.Value }); }
        e.Nombre = nombre; e.SeparadorDecimal = d.SeparadorDecimal; e.InvertirSigno = d.InvertirSigno;
        e.ColumnasJson = JsonSerializer.Serialize(d.Columnas.Where(k => CbanLector.CamposBanco.Contains(k.Key) && !string.IsNullOrWhiteSpace(k.Value)).ToDictionary(k => k.Key, k => k.Value.Trim()));
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Plantilla guardada.", e.Id);
    }

    public async Task<CbanResult> EliminarPlantillaAsync(Guid id, CancellationToken ct = default)
    {
        if (await db.CbanCuentas.AnyAsync(c => c.PlantillaId == id, ct)) { return CbanResult.Mal("Hay cuentas que usan esta plantilla. C\u00e1mbielas primero."); }
        var e = await db.CbanPlantillas.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (e is null) { return CbanResult.Mal("Esa plantilla ya no existe."); }
        db.CbanPlantillas.Remove(e);
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Plantilla eliminada.");
    }

    public async Task<CbanResult> GuardarClaseAsync(CbanClaseDto d, CancellationToken ct = default)
    {
        var nombre = d.Nombre.Trim(); var cuenta = d.CuentaContable?.Trim();
        if (nombre.Length is 0 or > 80) { return CbanResult.Mal("Escriba el nombre de la clase."); }
        if (await db.CbanClases.AnyAsync(c => c.Id != d.Id && c.Nombre == nombre, ct)) { return CbanResult.Mal("Ya hay una clase con ese nombre."); }
        var e = d.Id == Guid.Empty ? null : await db.CbanClases.FirstOrDefaultAsync(c => c.Id == d.Id, ct);
        var tipo = e?.Tipo ?? d.Tipo; // el tipo de una clase existente no cambia: hay renglones que dependen de el
        if (tipo == CbanTipoClase.Ajuste && (cuenta is null || !Cuenta().IsMatch(cuenta))) { return CbanResult.Mal("Escriba la cuenta contable: solo n\u00fameros, entre 4 y 20."); }
        if (e is null)
        {
            db.CbanClases.Add(e = new() { TenantId = tenant.TenantId!.Value, Codigo = "propia_" + Guid.CreateVersion7().ToString("N"), Tipo = tipo, Orden = 1 + await db.CbanClases.MaxAsync(c => (int?)c.Orden, ct) ?? 1 });
            if (e.Codigo.Length > 40) { e.Codigo = e.Codigo[..40]; }
        }
        e.Nombre = nombre;
        if (tipo == CbanTipoClase.Ajuste) { e.CuentaContable = cuenta; e.NombreCuenta = V(d.NombreCuenta, 120) ?? nombre; }
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Clase guardada.", e.Id);
    }

    public async Task<CbanResult> GuardarReglaAsync(CbanReglaDto d, CancellationToken ct = default)
    {
        var def = CbanCatalogo.Reglas.FirstOrDefault(r => r.Codigo == d.Codigo);
        var e = await db.CbanReglas.FirstOrDefaultAsync(r => r.Codigo == d.Codigo, ct);
        if (def is null || e is null) { return CbanResult.Mal("Esa regla no existe."); }
        if (def.UsaDias && d.Dias is < 0 or > 31) { return CbanResult.Mal("Los d\u00edas van de 0 a 31."); }
        if (def.UsaTolerancia && d.Tolerancia is < 0 or > 1000) { return CbanResult.Mal("La tolerancia va de 0 a 1.000 pesos."); }
        if (def.Unidad is not null && (d.Limite is null or <= 0 || d.Limite > (def.Unidad == "%" ? 20 : 15))) { return CbanResult.Mal(def.Unidad == "%" ? "El l\u00edmite va de 1 a 20 %." : "El l\u00edmite va de 1 a 15 d\u00edas."); }
        e.Activa = d.Activa;
        if (def.UsaDias) { e.Dias = d.Dias; }
        if (def.UsaTolerancia) { e.Tolerancia = d.Tolerancia; }
        if (def.Unidad is not null) { e.Limite = d.Limite; }
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Regla guardada. Se usa la pr\u00f3xima vez que se apliquen las reglas.");
    }

    public async Task<CbanResult> GuardarCampoAsync(CbanCampoDto d, CancellationToken ct = default)
    {
        var nombre = d.Nombre.Trim();
        if (nombre.Length is 0 or > 120) { return CbanResult.Mal("Escriba el nombre del campo."); }
        if (!TiposCampo.Contains(d.Tipo)) { return CbanResult.Mal("Elija el tipo del campo."); }
        var ops = d.Opciones.Select(o => o.Trim()).Where(o => o.Length > 0).Distinct().ToList();
        if (d.Tipo == "Select" && ops.Count == 0) { return CbanResult.Mal("Escriba las opciones de la lista."); }
        if (await db.CbanCampos.AnyAsync(c => c.Id != d.Id && c.Label == nombre, ct)) { return CbanResult.Mal("Ya hay un campo con ese nombre."); }
        var e = d.Id == Guid.Empty ? null : await db.CbanCampos.FirstOrDefaultAsync(c => c.Id == d.Id, ct);
        if (e is null)
        {
            db.CbanCampos.Add(e = new() { TenantId = tenant.TenantId!.Value, Type = d.Tipo, Orden = await db.CbanCampos.CountAsync(ct) + 1 });
            e.FieldKey = "cf_" + e.Id.ToString("N");
        }
        else if (e.Type != d.Tipo) { return CbanResult.Mal("El tipo de un campo que ya existe no se cambia. Cree otro campo."); }
        e.Label = nombre; e.OptionsJson = d.Tipo == "Select" ? JsonSerializer.Serialize(ops) : null;
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Campo guardado.", e.Id);
    }

    public async Task<CbanResult> EliminarCampoAsync(Guid id, CancellationToken ct = default)
    {
        var e = await db.CbanCampos.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (e is null) { return CbanResult.Mal("Ese campo ya no existe."); }
        db.CbanCampos.Remove(e);
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Campo eliminado. Deja de verse en la tabla.");
    }

    public async Task<CbanResult> GuardarAjustesAsync(CbanAjustesDto d, CancellationToken ct = default)
    {
        if (d.DiasChequeVencido is < 1 or > 1000 || d.DiasConsignacionSinDueno is < 1 or > 1000) { return CbanResult.Mal("Los plazos van de 1 a 1.000 d\u00edas."); }
        if (!Cuenta().IsMatch(d.CuentaGmfNoDeducible.Trim())) { return CbanResult.Mal("La cuenta contable son solo n\u00fameros, entre 4 y 20."); }
        if (d.ConceptoTareasId is Guid k && !await db.ActividadSubcategorias.AnyAsync(s => s.Id == k && !s.IsArchived && s.TaskBoardId != null && s.WorkflowDefinitionId == null, ct)) { return CbanResult.Mal("Elija un concepto activo, con tablero y sin flujo."); }
        if (d.AgentePdfId is Guid ag && !await db.AiAgents.AnyAsync(z => z.Id == ag, ct)) { return CbanResult.Mal("Ese agente de IA ya no existe. Elija otro."); }
        await SembrarAsync(db, tenant, ct);
        var e = await db.CbanAjustes.FirstAsync(ct);
        e.SubcategoriaTareasId = d.ConceptoTareasId; e.AgentePdfId = d.AgentePdfId;
        e.DiasChequeVencido = d.DiasChequeVencido; e.DiasConsignacionSinDueno = d.DiasConsignacionSinDueno; e.Gmf50 = d.Gmf50; e.CuentaGmfNoDeducible = d.CuentaGmfNoDeducible.Trim();
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Ajustes guardados.");
    }

    public async Task<CbanResult> GuardarCuentaDeAsientoAsync(string clave, string? cuenta, string? nombre, CancellationToken ct = default)
    {
        if (CbanCatalogo.CuentasDeAsiento.FirstOrDefault(d => d.Clave == clave) is not { } def) { return CbanResult.Mal("Esa cuenta no existe."); }
        await SembrarAsync(db, tenant, ct);
        var e = await db.CbanAjustes.FirstAsync(ct);
        var propias = CbanCatalogo.CuentasPropias(e);
        if (string.IsNullOrWhiteSpace(cuenta)) { propias.Remove(clave); }
        else
        {
            var n = cuenta.Trim();
            if (!Cuenta().IsMatch(n)) { return CbanResult.Mal("La cuenta contable son solo n\u00fameros, entre 4 y 20."); }
            // Contra la misma cuenta del banco el asiento se anularia solo y el mes no cuadraria.
            if (await db.CbanCuentas.AnyAsync(c => c.CuentaContable == n, ct)) { return CbanResult.Mal("Esa es la cuenta contable de un banco. Escriba la cuenta del gasto, el ingreso o el tercero."); }
            propias[clave] = new(n, V(nombre, 120) ?? def.NombreCuenta);
        }
        e.CuentasJson = propias.Count == 0 ? null : JsonSerializer.Serialize(propias);
        await db.SaveChangesAsync(ct);
        return CbanResult.Bien("Cuenta guardada. Se usa en los pr\u00f3ximos comprobantes.");
    }

    internal static async Task<Guid?> YoAsync(IApplicationDbContext db, ITenantContext tenant, CancellationToken ct)
        => tenant.UserId is Guid u ? await db.TenantUsers.Where(x => x.PlatformUserId == u).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct) : null;

    internal static IReadOnlyDictionary<string, string> Mapa(string? json) => string.IsNullOrEmpty(json) ? new Dictionary<string, string>() : JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new();
    private static IReadOnlyList<string> Opciones(string? json) => string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<string>>(json) ?? [];
    private static string? V(string? s, int max) => string.IsNullOrWhiteSpace(s) ? null : s.Trim() is var t && t.Length > max ? t[..max] : t;

    [GeneratedRegex(@"^\d{4,20}$")] private static partial Regex Cuenta();
}
