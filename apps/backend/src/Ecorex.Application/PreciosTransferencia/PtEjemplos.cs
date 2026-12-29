using Ecorex.Application.Common;
using Ecorex.Application.Directorio;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Encargos ficticios de la maqueta para recorrer los casos del manual. Solo se carga en desarrollo (ECOREX_PT_EJEMPLOS) y
/// necesita los parametros de 2024 y 2025 aprobados. Idempotente por NIT y codigo. Se reconocen para borrarlos por los NIT
/// 999000001 a 999000012, el correo contacto@NIT.test y la nota "Encargo de ejemplo con datos ficticios". La correccion ENC-24-012 llega con su entrega.
/// </summary>
public sealed partial class PtEjemplos(IApplicationDbContext db, ITenantContext tenant, ITerceroService terceros, IPtEncargosService encargos, IPtReloj reloj, PtKitService kit,
    IFileStorageService archivos)
{
    /// <summary>Unica empresa donde el arranque carga los ejemplos.</summary>
    public static readonly Guid EmpresaDemostracion = new("01900000-0000-7000-a000-000000000001");

    private const decimal MM = 1_000_000m;

    private sealed record V(string Nombre, string Pais, int Tipo, string? TaxId, string Ciudad);
    private sealed record O(string Tipo, int Vinculado, decimal Millones, string Metodo, string? Pli = null, decimal? Principal = null, decimal? Tasa = null);
    private sealed record E(string Codigo, string Nit, int Ag, PtEncargoEstado Estado, decimal Patrimonio, decimal Ingresos, bool Grupo, string? Matriz, V[] Vinculados, O[] Operaciones,
        decimal Consolidados = 0, PtRolCbc Rol = PtRolCbc.Notifica);

    private static readonly (string Nit, string Nombre, string Actividad, string Ciudad)[] Clientes =
    [
        ("999000001", "EMPRESA DEMO S.A.S.", "Manufactura de envases", "Bogot\u00e1"),
        ("999000002", "COMERCIAL EJEMPLO S.A.S.", "Comercializaci\u00f3n de repuestos", "Medell\u00edn"),
        ("999000003", "INDUSTRIAS MUESTRA S.A.", "Qu\u00edmicos industriales", "Cali"),
        ("999000004", "SERVICIOS PRUEBA LTDA", "Servicios de software", "Bogot\u00e1"),
        ("999000005", "AGRO FICTICIO S.A.S.", "Exportaci\u00f3n de flores", "Rionegro"),
        ("999000006", "TECNOLOG\u00cdA SIMULADA S.A.S.", "Equipos de c\u00f3mputo", "Barranquilla"),
        ("999000007", "LOG\u00cdSTICA EJEMPLAR S.A.S.", "Transporte de carga", "Cartagena"),
        ("999000008", "FARMA DEMOSTRATIVA S.A.", "Farmac\u00e9utica", "Bogot\u00e1"),
        ("999000009", "DEMO ENSAMBLES S.A.S.", "Ensamble (territorio aduanero nacional)", "Bogot\u00e1"),
        ("999000010", "DEMO LOG\u00cdSTICA S.A.S.", "Distribuci\u00f3n del grupo", "Bogot\u00e1"),
        ("999000012", "DEMO ENVASES ANDINA S.A.S.", "Envases para el grupo", "Bogot\u00e1"),
    ];

    private const string Holding = "Grupo Demo Holdings (Panam\u00e1)";
    private static readonly V VHolding = new("Grupo Demo Holdings", "Panam\u00e1", 1, "PA-778812", "Ciudad de Panam\u00e1");
    private static readonly V VTrading = new("Demo Trading Ltd.", "Bahamas", 5, "BS-55120", "Nassau");

    private static readonly E[] Encargos =
    [
        new("ENC-25-001", "999000001", 2025, PtEncargoEstado.EnRecoleccion, 9000, 4700, true, Holding,
            [VHolding, VTrading, new("Demo Servicios Corporativos", "Espa\u00f1a", 5, "ES-B99887766", "Madrid"), new("Demo Envases M\u00e9xico", "M\u00e9xico", 5, null, "Monterrey")],
            [new("30", 1, 2600, "TU", "MCG"), new("33", 2, 380, "TU", "MCG"), new("01", 3, 2450, "TU", "MCG"), new("42", 0, 95, "PC", null, 1800, 6.8m), new("55", 0, 120, "TU", "MCG")], 900000),
        new("ENC-25-002", "999000002", 2025, PtEncargoEstado.EnValidacion, 3200, 3500, true, "Ejemplo Parts Inc. (Estados Unidos)",
            [new("Ejemplo Parts Inc.", "Estados Unidos", 1, "US-45-0099", "Miami"), new("Ejemplo Parts Chile SpA", "Chile", 5, "CL-76.111.222-3", "Santiago")],
            [new("31", 0, 2700, "PR", "MB"), new("02", 1, 310, "TU", "MO")]),
        new("ENC-25-003", "999000003", 2025, PtEncargoEstado.EnElaboracion, 12000, 8800, true, "Muestra Chemicals AG (Suiza)",
            [new("Muestra Chemicals AG", "Suiza", 1, "CHE-101.202.303", "Basilea"), new("Muestra Brasil Ltda.", "Brasil", 5, "BR-11222333000144", "S\u00e3o Paulo")],
            [new("30", 0, 5400, "TU", "MCG"), new("34", 0, 900, "TU", "MCG"), new("01", 1, 1700, "TU", "MO")]),
        new("ENC-25-004", "999000004", 2025, PtEncargoEstado.EnRevisionCalidad, 6100, 5200, true, "Prueba Software LLC (Estados Unidos)",
            [new("Prueba Software LLC", "Estados Unidos", 1, "US-88-7766", "Austin")], [new("04", 0, 2900, "TU", "MCG"), new("54", 0, 640, "TU", "MO")]),
        new("ENC-25-005", "999000005", 2025, PtEncargoEstado.Activo, 1900, 2100, false, null,
            [new("Flores Ficticias BV", "Pa\u00edses Bajos", 5, "NL-8899", "\u00c1msterdam")], [new("01", 0, 640, "PC")]),
        new("ENC-25-006", "999000006", 2025, PtEncargoEstado.EnRevisionCalidad, 7300, 6400, true, "Simulada Tech Corp (Estados Unidos)",
            [new("Simulada Tech Corp", "Estados Unidos", 1, "US-12-3456", "San Jos\u00e9"), new("Simulada Qatar LLC", "Qatar", 5, "QA-7781", "Doha")],
            [new("31", 0, 3900, "PR", "MB"), new("36", 1, 560, "TU", "MCG")]),
        new("ENC-25-007", "999000007", 2025, PtEncargoEstado.EnRecoleccion, 5300, 3300, false, null,
            [new("Ejemplar Shipping Inc.", "Panam\u00e1", 5, "PA-6610", "Col\u00f3n")], [new("43", 0, 2350, "PC")]),
        new("ENC-25-008", "999000008", 2025, PtEncargoEstado.Entregado, 22000, 15000, true, "FARMA DEMOSTRATIVA S.A. (Colombia)",
            [new("Farma Demo Per\u00fa S.A.C.", "Per\u00fa", 1, "PE-20555", "Lima"), new("Farma Demo Espa\u00f1a S.L.", "Espa\u00f1a", 1, "ES-B11223344", "Barcelona")],
            [new("01", 0, 6200, "TU", "MO"), new("25", 1, 2600, "TU", "MO")], 4400000, PtRolCbc.MatrizResidente),
        new("ENC-25-009", "999000009", 2025, PtEncargoEstado.EnRecoleccion, 2600, 3400, true, Holding,
            [new("DEMO ZONA FRANCA S.A.S. (usuario industrial)", "Colombia (zona franca)", 6, "999000019", "Bogot\u00e1")], [new("01", 0, 2500, "CA", "MB2")]),
        new("ENC-25-010", "999000010", 2025, PtEncargoEstado.Activo, 1200, 3150, true, Holding, [VHolding], [new("33", 0, 210, "TU", "MCG")]),
        new("ENC-24-011", "999000001", 2024, PtEncargoEstado.Entregado, 8400, 4300, true, Holding,
            [VHolding, VTrading, new("Demo Envases M\u00e9xico", "M\u00e9xico", 5, "MX-DEM-440912", "Monterrey")],
            [new("30", 1, 2400, "TU", "MCG"), new("01", 2, 2250, "TU", "MCG"), new("55", 0, 110, "TU", "MCG")], 860000),
        new("ENC-25-013", "999000012", 2025, PtEncargoEstado.EnRecoleccion, 5400, 3900, true, Holding,
            [VHolding, new("Demo Envases M\u00e9xico", "M\u00e9xico", 5, null, "Monterrey")], [new("01", 1, 2300, "TU", "MO"), new("33", 0, 180, "TU", "MCG")]),
    ];

    /// <summary>Carga lo que falte. Devuelve cuantos encargos creo, o un error si faltan parametros aprobados.</summary>
    public async Task<PtResult> CargarAsync(CancellationToken ct = default)
    {
        if (tenant.TenantId is not Guid tenantId) { return PtResult.Mal("No hay empresa activa."); }
        var reglas = (await encargos.ReglasAsync(ct)).Where(r => r.Aprobado).ToDictionary(r => r.AnioGravable);
        if (Encargos.Select(e => e.Ag).Distinct().Where(ag => !reglas.ContainsKey(ag)).ToList() is { Count: > 0 } faltan)
        {
            return PtResult.Mal($"Apruebe primero los par\u00e1metros de {string.Join(" y ", faltan.Order())}");
        }
        if (await kit.InstalarAsync(tenantId, ct) is { Ok: false } sinFlujos) { return sinFlujos; }
        var equipo = await encargos.EquipoAsync(ct);
        Guid? De(PtRol r) => equipo.FirstOrDefault(m => m.Rol == r)?.TenantUserId;
        var yo = new PtYoDto(Guid.Empty, "Carga de ejemplos", null, false);
        var ahora = reloj.Ahora();

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var clientes = await db.PtClientes.ToDictionaryAsync(c => c.Nit, ct);
        foreach (var (nit, nombre, actividad, ciudad) in Clientes.Where(c => !clientes.ContainsKey(c.Nit)))
        {
            var t = await terceros.CreateAsync(new SaveTerceroRequest(nombre, TerceroTipo.Empresa, TerceroPerfil.Cliente, Ciudad: ciudad, IdTipo: TerceroIdTipo.Nit,
                IdValor: PtEncargoTextos.NitConDv(nit), Email: $"contacto@{nit}.test"), ct);
            if (!t.IsOk) { return PtResult.Mal($"{nombre}: {t.Error}"); }
            var c = new PtCliente { TenantId = tenantId, TerceroId = t.Value!.Id, Nit = nit, Actividad = actividad, AdminCorreo = $"contacto@{nit}.test" };
            db.PtClientes.Add(c);
            clientes[nit] = c;
        }
        var existentes = await db.PtEncargos.Select(e => new { e.ClienteId, e.AnioGravable, e.Codigo }).ToListAsync(ct);
        var n = 0;
        foreach (var x in Encargos)
        {
            var cliente = clientes[x.Nit];
            if (existentes.Any(e => e.Codigo == x.Codigo || (e.ClienteId == cliente.Id && e.AnioGravable == x.Ag))) { continue; }
            var e = new PtEncargo
            {
                TenantId = tenantId,
                Codigo = x.Codigo,
                ClienteId = cliente.Id,
                AnioGravable = x.Ag,
                Estado = x.Estado,
                Patrimonio = x.Patrimonio * MM,
                Ingresos = x.Ingresos * MM,
                GrupoMultinacional = x.Grupo,
                RolCbc = x.Rol,
                IngresosConsolidados = x.Consolidados * MM,
                Matriz = x.Matriz,
                GerenteId = De(PtRol.Gerente),
                SocioId = De(PtRol.Socio),
                DocumentadorId = De(PtRol.Documentador),
                CalidadId = De(PtRol.Calidad),
            };
            db.PtEncargos.Add(e);
            var vs = x.Vinculados.Select((v, i) => new PtEncargoVinculado { TenantId = tenantId, EncargoId = e.Id, Orden = i + 1, Nombre = v.Nombre, Pais = v.Pais, TipoVinculacion = v.Tipo, TaxId = v.TaxId, Ciudad = v.Ciudad }).ToList();
            db.PtEncargoVinculados.AddRange(vs);
            db.PtEncargoOperaciones.AddRange(x.Operaciones.Select((o, i) => new PtEncargoOperacion
            {
                TenantId = tenantId,
                EncargoId = e.Id,
                VinculadoId = vs[o.Vinculado].Id,
                Orden = i + 1,
                Tipo = o.Tipo,
                Monto = o.Millones * MM,
                Metodo = o.Metodo,
                Pli = o.Pli,
                Principal = o.Principal * MM,
                Tasa = o.Tasa,
            }));
            PtRecalculo.Aplicar(db, e, x.Nit, reglas[x.Ag], ahora);
            if (x.Estado == PtEncargoEstado.Entregado) { Presentar(e); }
            PtRecalculo.Anotar(db, e, yo, ahora, "Encargo de ejemplo con datos ficticios");
            n++;
        }
        // Un ejemplo entregado no se recalcula en pantalla: si se cargo con otros parametros, se pone al dia aqui.
        var codigos = Encargos.Where(x => x.Estado == PtEncargoEstado.Entregado).Select(x => x.Codigo).ToList();
        var alDia = 0;
        foreach (var e in await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(e => codigos.Contains(e.Codigo) && e.Estado == PtEncargoEstado.Entregado), ct))
        {
            if (Encargos.First(x => x.Codigo == e.Codigo).Nit != e.Cliente!.Nit) { continue; }
            if (PtRecalculo.Aplicar(db, e, e.Cliente.Nit, reglas[e.AnioGravable], ahora).Count == 0) { continue; }
            Presentar(e);
            PtRecalculo.Anotar(db, e, yo, ahora, "Ejemplo entregado puesto al d\u00eda con los par\u00e1metros vigentes");
            alDia++;
        }
        // Los ejemplos en curso no pasaron por la ventana de activar: reciben aqui su fecha limite de insumos. EMPRESA DEMO, la del caso IN-06.
        var ejemplos = Encargos.Select(x => x.Codigo).ToList();
        var nuevos = db.PtEncargos.Local.Where(e => e.LimiteInsumos is null && ejemplos.Contains(e.Codigo)).ToList();
        foreach (var e in nuevos.Concat(await PtRecalculo.CargarAsync(db, db.PtEncargos.Where(e => e.LimiteInsumos == null && ejemplos.Contains(e.Codigo)), ct)).DistinctBy(e => e.Id))
        {
            if (!PtDisparador.EnCurso.Contains(e.Estado) || !reglas.TryGetValue(e.AnioGravable, out var r)) { continue; }
            e.LimiteInsumos = e.Codigo == "ENC-25-001" ? new DateOnly(2026, 7, 28)
                : PtLimite.Proponer(reloj.Hoy(), e.Obligaciones.Where(o => o.Aplica).Min(o => o.Vence), [], r).Fecha;
        }
        await db.SaveChangesAsync(ct);
        var suyos = await db.PtEncargos.AsNoTracking().Include(e => e.Cliente).Where(e => ejemplos.Contains(e.Codigo)).ToListAsync(ct);
        suyos.RemoveAll(e => Encargos.First(x => x.Codigo == e.Codigo).Nit != e.Cliente!.Nit);
        var n2 = await FormulariosAsync(tenantId, suyos, ahora, ct);
        await PersonasAsync(tenantId, clientes[Clientes[0].Nit].Id, clientes["999000012"].Id, suyos, ct);
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return PtResult.Bien($"{n} encargo(s) y {n2} formulario(s) de ejemplo cargados, {alDia} entregado(s) puesto(s) al d\u00eda");
    }

    private static void Presentar(PtEncargo e)
    {
        foreach (var o in e.Obligaciones.Where(o => o.Aplica)) { o.Estado = o.Obligacion == PtObligacion.CBC && !o.Presenta ? PtObligacionEstado.Notificada : PtObligacionEstado.Presentada; }
    }
}
