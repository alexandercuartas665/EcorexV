using System.Text.Json;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests.ConciliacionBancaria;

/// <summary>
/// ADR-0263: el motor debe dar lo mismo que el manual simulado aprobado (reglas, busquedas, comprobantes y estado).
/// paridad-bog.json es la foto de la maqueta con datos ficticios. Con CBAN_PARIDAD_DIR se comparan otras fotos locales.
/// </summary>
public sealed class CbanParidadTests
{
    public static TheoryData<string> Fotos()
    {
        var d = new TheoryData<string> { Path.Combine(AppContext.BaseDirectory, "ConciliacionBancaria", "paridad-bog.json") };
        if (Environment.GetEnvironmentVariable("CBAN_PARIDAD_DIR") is { Length: > 0 } dir)
        {
            foreach (var f in Directory.GetFiles(dir, "*.json")) { d.Add(f); }
        }
        return d;
    }

    [Theory]
    [MemberData(nameof(Fotos))]
    public void ElMotorDaLoMismoQueLaMaqueta(string archivo)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(archivo));
        var f = doc.RootElement;
        var (motor, c, cuenta) = CbanPrueba.Desde(f);

        // 1. Reglas: los mismos cruces, estados y clases.
        var res = motor.AplicarReglas();
        Assert.Equal(f.GetProperty("res").GetProperty("cruces").GetInt32(), res.Cruces);
        Assert.Equal(f.GetProperty("res").GetProperty("clases").GetInt32(), res.Clasificados);
        Assert.Equal(Renglones(f.GetProperty("reglas")), c.Renglones.Select(r => Foto(r)).Order(StringComparer.Ordinal));
        var e1 = motor.EstadoCuenta();
        Assert.Equal(f.GetProperty("est1").GetProperty("dif").GetDecimal(), e1.PorExplicar);
        Assert.Equal(f.GetProperty("est1").GetProperty("abiertos").GetInt32(), e1.Abiertos);

        // 2. Busquedas avanzadas: las mismas propuestas.
        var props = motor.Proponer();
        Assert.Equal(f.GetProperty("props").EnumerateArray().Select(p => p.GetProperty("regla").GetString() + "=" + Claves(p.GetProperty("k")) + "|" + (p.GetProperty("conf").GetInt32() >= 80)).Order(StringComparer.Ordinal),
            props.Select(p => p.Regla + "=" + string.Join(";", p.Renglones.SelectMany(id => c.Renglones.Single(r => r.Id == id).Movimientos.Select(Clave)).Order(StringComparer.Ordinal)) + "|" + p.Segura).Order(StringComparer.Ordinal));
        if (props.Count > 0) { Assert.True(motor.Confirmar(props).Ok); }

        // 3. Una persona clasifica lo que queda y reparte.
        var nombres = CbanCatalogo.Clases.ToDictionary(k => k.Nombre, k => k.Codigo);
        var final = f.GetProperty("fin").EnumerateArray().GroupBy(r => Claves(r.GetProperty("k"))).ToDictionary(g => g.Key, g => g.First()); // cobros identicos comparten llave
        foreach (var r in c.Renglones.Where(CbanMotor.Abierto).ToList())
        {
            var k = final[Llave(r)].GetProperty("clase").GetString();
            if (k is not null && r.ClaseCodigo != nombres[k]) { var z = motor.Clasificar(r.Id, nombres[k], null, "CLIENTE"); Assert.True(z.Ok, z.Error); }
        }
        var partes = motor.Repartibles().ToDictionary(r => r.Id, r => (IReadOnlyDictionary<string, decimal?>)final[Llave(r)].GetProperty("partes").EnumerateObject().ToDictionary(p => p.Name, p => (decimal?)p.Value.GetDecimal()));
        if (partes.Count > 0) { var z = motor.Repartir(partes); Assert.True(z.Ok, z.Error); }

        // 4. Comprobantes: los mismos conceptos, cuentas y valores, y siempre con sumas iguales.
        var n = 0;
        var pa = motor.ProponerAjustes(() => $"AJ-{++n:0000}"); Assert.True(pa.Ok, pa.Error);
        Assert.All(c.Comprobantes, a => Assert.Equal(a.Lineas.Sum(l => l.Debito), a.Lineas.Sum(l => l.Credito)));
        static string Suma(IEnumerable<(string Cta, decimal V)> ls) => string.Join(";", ls.GroupBy(l => l.Cta).Select(g => $"{g.Key}:{g.Sum(l => l.V):0.00}").Order(StringComparer.Ordinal));
        Assert.Equal(f.GetProperty("comps").EnumerateArray().Select(a => a.GetProperty("con").GetString() + " " + Suma(a.GetProperty("as").EnumerateArray().Select(l => (l.GetProperty("cta").GetString()!, l.GetProperty("deb").GetDecimal() - l.GetProperty("cre").GetDecimal())))).Order(StringComparer.Ordinal),
            c.Comprobantes.Select(a => a.Concepto + " " + Suma(a.Lineas.Select(l => (l.CuentaContable, l.Debito - l.Credito)))).Order(StringComparer.Ordinal));

        // 5. Estado final: todo explicado y los mismos saldos conciliados.
        var e2 = motor.EstadoCuenta();
        Assert.Equal(0, e2.PorExplicar);
        Assert.Equal(0, e2.Abiertos);
        Assert.Equal(f.GetProperty("est2").GetProperty("cb").GetDecimal(), e2.BancoConciliado);
        Assert.Equal(f.GetProperty("est2").GetProperty("cl").GetDecimal(), e2.LibrosConciliado);
        Assert.Equal(e2.LibrosConciliado, c.SaldoFinalLibros!.Value + c.Comprobantes.Sum(motor.Efecto)); // cuenta independiente
        Assert.NotNull(cuenta);
    }

    private static string Clave(CbanMovimiento m) => CbanPrueba.Clave(m.Lado == CbanLado.Banco ? "B" : "L", m.Fecha.ToString("yyyy-MM-dd"), m.Descripcion, m.Comprobante ?? m.Referencia ?? "", m.Valor);
    private static string Llave(CbanRenglon r) => string.Join(";", r.Movimientos.Select(Clave).Order(StringComparer.Ordinal));
    private static string Claves(JsonElement k) => string.Join(";", k.EnumerateArray().Select(s => { var p = s.GetString()!.Split('|'); return CbanPrueba.Clave(p[0], p[1], p[2], p[3], decimal.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture)); }).Order(StringComparer.Ordinal));
    private static string Foto(CbanRenglon r) => Llave(r) + " => " + CbanCatalogo.Estado(r.Estado) + " / " + (r.ClaseCodigo is null ? "" : CbanCatalogo.Clases.First(k => k.Codigo == r.ClaseCodigo).Nombre);
    private static IEnumerable<string> Renglones(JsonElement rs) => rs.EnumerateArray().Select(r => Claves(r.GetProperty("k")) + " => " + r.GetProperty("est").GetString() + " / " + (r.GetProperty("clase").GetString() ?? "")).Order(StringComparer.Ordinal);
}

/// <summary>Arma conciliaciones en memoria para las pruebas del motor.</summary>
internal static class CbanPrueba
{
    public static readonly Guid Tenant = Guid.NewGuid(), Auxiliar = Guid.NewGuid(), Contador = Guid.NewGuid(), Representante = Guid.NewGuid();
    public static readonly DateTimeOffset Ahora = new(2025, 3, 3, 14, 0, 0, TimeSpan.Zero);

    public static string Clave(string lado, string fecha, string texto, string doc, decimal v) => $"{lado}|{fecha}|{texto}|{doc}|{v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)}";

    public static IReadOnlyList<CbanClase> Clases() => CbanCatalogo.Clases.Select(k => new CbanClase { TenantId = Tenant, Codigo = k.Codigo, Nombre = k.Nombre, Tipo = k.Tipo, CuentaContable = k.Cuenta, NombreCuenta = k.NombreCuenta }).ToList();
    public static IReadOnlyList<CbanRegla> Reglas() => CbanCatalogo.Reglas.Select(r => new CbanRegla { TenantId = Tenant, Codigo = r.Codigo, Dias = r.Dias, Tolerancia = r.Tolerancia, Limite = r.Limite }).ToList();

    public static CbanCuenta Cuenta(string banco = "Banco de prueba", CbanTipoCuenta tipo = CbanTipoCuenta.Corriente, string puc = "11100599") => new()
    {
        TenantId = Tenant,
        Banco = banco,
        Numero = "0456",
        Tipo = tipo,
        CuentaContable = puc,
        Nit = "999.000.001-1",
        ResponsableTenantUserId = Auxiliar,
        RevisorTenantUserId = Contador,
        AprobadorTenantUserId = Representante
    };

    public static CbanMotor Motor(CbanConciliacion c, CbanCuenta cuenta, Guid? usuario = null, IReadOnlyList<CbanRegla>? reglas = null, CbanAjustes? ajustes = null)
        => new(new CbanContexto(c, cuenta, Clases(), reglas ?? Reglas(), ajustes ?? new CbanAjustes { TenantId = Tenant }, usuario ?? Auxiliar, Ahora));

    public static CbanMovimiento Mov(CbanLado lado, string fecha, string texto, decimal valor, string? doc = null, string? tercero = null, string? tipo = null) => new()
    {
        Lado = lado,
        Fecha = DateOnly.Parse(fecha),
        Descripcion = texto,
        Valor = valor,
        Tercero = tercero,
        Referencia = lado == CbanLado.Banco ? doc : null,
        Comprobante = lado == CbanLado.Libros ? doc : null,
        TipoComprobante = tipo ?? (lado == CbanLado.Libros ? "CE" : null)
    };

    public static void Cargar(CbanMotor m, CbanConciliacion c, CbanLado lado, decimal saldoInicial, params CbanMovimiento[] movs)
    {
        if (lado == CbanLado.Banco) { c.SaldoInicialBanco ??= saldoInicial; } else { c.SaldoInicialLibros ??= saldoInicial; }
        for (var i = 0; i < movs.Length; i++) { movs[i].Orden = i; }
        m.Cargar(new CbanArchivo { TenantId = Tenant, ConciliacionId = c.Id, Lado = lado, Nombre = lado + ".xlsx", Huella = Guid.NewGuid().ToString("N") }, movs);
    }

    public static (CbanMotor Motor, CbanConciliacion Conc, CbanCuenta Cuenta) Desde(JsonElement f)
    {
        var cuenta = Cuenta(f.GetProperty("banco").GetString()!, CbanTipoCuenta.Corriente, f.GetProperty("puc").GetString()!);
        var c = CbanMotor.Crear(cuenta, DateOnly.Parse(f.GetProperty("per").GetString() + "-01"), "CB-0001", null, false);
        var motor = Motor(c, cuenta);
        c.SaldoInicialBanco = f.GetProperty("iniB").GetDecimal(); c.SaldoInicialLibros = f.GetProperty("iniL").GetDecimal();
        var movs = f.GetProperty("movs").EnumerateArray().ToList();
        CbanMovimiento M(JsonElement m) => new()
        {
            Lado = m.GetProperty("lado").GetString() == "B" ? CbanLado.Banco : CbanLado.Libros,
            Fecha = DateOnly.Parse(m.GetProperty("f").GetString()!),
            Descripcion = m.GetProperty("d").GetString()!,
            Referencia = m.GetProperty("ref").GetString(),
            TipoComprobante = m.GetProperty("tipo").GetString(),
            Comprobante = m.GetProperty("cbte").GetString(),
            Tercero = m.GetProperty("ter").GetString(),
            Valor = m.GetProperty("v").GetDecimal()
        };
        foreach (var p in movs.Where(m => m.GetProperty("prev").GetBoolean()))
        {
            var m = M(p); m.TenantId = Tenant; m.ConciliacionId = c.Id; m.DeMesAnterior = true;
            var r = new CbanRenglon { TenantId = Tenant, ConciliacionId = c.Id, Numero = ++c.ConsecutivoRenglon, Estado = CbanEstadoRenglon.EnEsperaDelBanco, DeMesAnterior = true, Metodo = CbanMetodo.MesAnterior, ClaseCodigo = CbanClases.ChequeGirado };
            m.Renglon = r; m.RenglonId = r.Id; r.Movimientos.Add(m); c.Renglones.Add(r); c.Movimientos.Add(m);
        }
        Cargar(motor, c, CbanLado.Banco, 0, movs.Where(m => !m.GetProperty("prev").GetBoolean() && m.GetProperty("lado").GetString() == "B").Select(M).ToArray());
        Cargar(motor, c, CbanLado.Libros, 0, movs.Where(m => !m.GetProperty("prev").GetBoolean() && m.GetProperty("lado").GetString() == "L").Select(M).ToArray());
        Assert.Equal(f.GetProperty("finB").GetDecimal(), c.SaldoFinalBanco);
        Assert.Equal(f.GetProperty("finL").GetDecimal(), c.SaldoFinalLibros);
        return (motor, c, cuenta);
    }
}
