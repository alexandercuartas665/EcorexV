using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Ecorex.Application.Common;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0263: repite en el servicio real, contra PostgreSQL, lo que hace cada caso del manual simulado y compara el
/// resultado despues de cada operacion. La grabacion vive fuera del repo (trae datos de una empresa): CBAN_CASOS.
/// </summary>
public sealed partial class ConciliacionBancariaCasosTests(PostgresTenantIsolationFixture fixture) : IClassFixture<PostgresTenantIsolationFixture>
{
    [Fact]
    public async Task CasosDelManual()
    {
        if (Environment.GetEnvironmentVariable("CBAN_CASOS") is not { Length: > 0 } ruta) { return; }
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(ruta));
        var casos = doc.RootElement.EnumerateArray().ToList();
        var res = new object[casos.Count];
        await CbanFabrica.ProveedorAsync(fixture);
        await Parallel.ForEachAsync(Enumerable.Range(0, casos.Count), new ParallelOptions { MaxDegreeOfParallelism = 4 }, async (i, _) =>
        {
            var k = new Caso(fixture, casos[i]);
            try { await k.CorrerAsync(); } catch (Exception ex) { k.Nota("EXCEPCION", ex.ToString()); }
            res[i] = new { id = casos[i].GetProperty("id").GetString(), comparadas = k.Comparadas, pasos = k.Pasos, dif = k.Diferencias };
        });
        await File.WriteAllTextAsync(ruta + ".real.json", JsonSerializer.Serialize(res, new JsonSerializerOptions { WriteIndented = true }));
    }

    private sealed class Quien(Guid t, Guid u) : ITenantContext { public Guid? TenantId => t; public Guid? UserId => u; }
    private sealed class Reloj(DateTimeOffset f) : TimeProvider { public override DateTimeOffset GetUtcNow() => f; }

    private sealed partial class Caso(PostgresTenantIsolationFixture fx, JsonElement k)
    {
        public List<string> Diferencias { get; } = [];
        public List<string> Pasos { get; } = [];
        public int Comparadas { get; private set; }
        private readonly Guid _t = Guid.CreateVersion7();
        private readonly Dictionary<string, (Guid P, Guid T)> _u = [];
        private readonly Dictionary<string, Guid> _cta = [];
        private readonly Dictionary<string, byte[]> _bytes = [];
        private readonly Dictionary<string, List<JsonElement>> _aux = [];
        private JsonElement _op;
        private string _donde = "";

        public void Nota(string que, string detalle) => Diferencias.Add($"{_donde} {que}: {detalle}");
        private static string? S(JsonElement e, string p) => e.TryGetProperty(p, out var v) && v.ValueKind != JsonValueKind.Null ? v.ToString() : null;
        private static string N(string s) => Esp().Replace(s, " ").Trim();
        private static string D(decimal v) => v.ToString("0.00", CultureInfo.InvariantCulture);

        public async Task CorrerAsync()
        {
            await using (var c = fx.CreateContext(null)) { c.Tenants.Add(new Tenant { Id = _t, Name = "Caso " + k.GetProperty("id") }); await c.SaveChangesAsync(); }
            await using (var c = fx.CreateContext(_t))
            {
                foreach (var n in new[] { "u-aux", "u-aux2", "u-con", "u-rep", "u-car", "u-adm" })
                {
                    var p = new PlatformUser { Email = $"{n}-{Guid.NewGuid():N}@cban.test", DisplayName = n, EmailVerified = true, Status = PlatformUserStatus.Active };
                    var tu = new TenantUser { TenantId = _t, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
                    c.Add(p); c.Add(tu); _u[n] = (p.Id, tu.Id);
                }
                await c.SaveChangesAsync();
            }
            var ops = k.GetProperty("ops").EnumerateArray().ToList();
            var usadas = ops.Select(o => S(o, "op") == "tarea" ? "BOG" : Cta(o)).OfType<string>().ToHashSet();
            var cfg0 = k.GetProperty("cfg0");
            foreach (var q in cfg0.GetProperty("cuentas").EnumerateArray()) { await CuentaAsync(q); }
            await SemillaAsync();
            await CbanFabrica.ConfigurarAsync(fx, _t, new Quien(_t, _u["u-adm"].P), TimeProvider.System);
            _donde = "preparacion";
            var prep = k.GetProperty("prep").EnumerateArray().Where(o => Cta(o) is string c && usadas.Contains(c)).ToList();
            await SerieAsync(prep);
            foreach (var f in k.GetProperty("fotos0").EnumerateArray().Where(f => usadas.Contains(S(f, "cta")!))) { await CompararAsync(f); }
            _cfg = cfg0;
            await SerieAsync(ops);
        }

        private JsonElement _cfg;
        private static string? Cta(JsonElement o) => o.TryGetProperty("c", out var c) ? S(c, "cta") : null;

        private async Task SerieAsync(List<JsonElement> ops)
        {
            for (var i = 0; i < ops.Count; i++)
            {
                _op = ops[i];
                var op = S(_op, "op")!;
                if (_op.TryGetProperty("paso", out var ps) && ps.ValueKind == JsonValueKind.Number) { _donde = $"paso {ps} {op}"; }
                // La maqueta exporta uno por uno; el modulo, todos los aprobados en un archivo.
                if (op == "exportarAj" && i + 1 < ops.Count && S(ops[i + 1], "op") == "exportarAj") { continue; }
                var esperado = S(_op, "err");
                var (corrio, error, mensaje) = await HacerAsync(op);
                if (corrio)
                {
                    Pasos.Add($"{_donde} | maqueta: {(esperado is null ? "bien" : "RECHAZA " + esperado)} | real: {(error is null ? "bien " + mensaje : "RECHAZA " + error)}");
                    if ((error is null) != (esperado is null)) { Nota("RESPUESTA", $"maqueta {(esperado ?? "bien")} // real {(error ?? "bien")}"); }
                }
                if (_op.TryGetProperty("fotos", out var fs)) { foreach (var f in fs.EnumerateArray()) { await CompararAsync(f); } }
            }
        }

        private async Task<T> Con<T>(Func<IConciliacionBancariaService, Task<T>> f, string? quien = null, bool corte = false)
        {
            await using var ctx = fx.CreateContext(_t);
            if (corte) { ctx.SavedChanges += (_, _) => throw new IOException("corte de conexion"); }
            var hoy = DateTimeOffset.Parse(S(_op, "reloj") + "T15:00:00Z", CultureInfo.InvariantCulture);
            var q = new Quien(_t, _u[quien ?? S(_op, "u")!].P); var r = new Reloj(hoy);
            return await f(new ConciliacionBancariaService(ctx, q, r, CbanFabrica.Tareas(fx, ctx, q, r).Cban));
        }

        /// <summary>La grabacion no dice el renglon: es el que nombra la pregunta. La otra persona contesta y termina la tarea.</summary>
        private async Task<CbanResult> PreguntarAsync(string texto, string para)
        {
            var id = (await IdAsync("BOG", "2025-02"))!.Value; var clave = texto.Contains("Pereira") ? "Pereira" : "HIDRAULICOS";
            var ren = (await RenglonesAsync(id)).First(r => r.Movimientos.Any(m => m.Descripcion.Contains(clave)));
            await using var ctx = fx.CreateContext(_t);
            var (yo, ella) = (new Quien(_t, _u[S(_op, "u")!].P), new Quien(_t, _u[para].P));
            var r = await CbanFabrica.Tareas(fx, ctx, yo, TimeProvider.System).Cban.PedirInformacionAsync(id, ren.Id, _u[para].T, texto);
            if (!r.Ok) { return r; }
            await using var ctx2 = fx.CreateContext(_t);
            var ts = CbanFabrica.Tareas(fx, ctx2, ella, TimeProvider.System); var item = (await ctx2.CbanTareas.SingleAsync(z => z.Id == r.Id)).TaskItemId!.Value;
            await ts.Tareas.AddCommentAsync(item, "Respuesta de prueba", ella.UserId!.Value, para);
            await ts.Tareas.ChangeStatusAsync(item, TaskItemStatus.Done, null, ella.UserId!.Value, para);
            var d = (await Con(s => s.AbrirAsync(id)))!.Tareas.Single(z => z.RenglonId == ren.Id);
            if (!d.Terminada || d.Comentario != "Respuesta de prueba") { Nota("TAREA", "la respuesta no llego al renglon"); }
            return r;
        }

        /// <summary>La IA de prueba devuelve los renglones que la grabacion dice que se ven en la ventana.</summary>
        private async Task<(CbanLecturaPdf? L, string? E)> PdfAsync(Guid id, byte[] b, JsonElement f)
        {
            static decimal V(string z) => decimal.Parse(z.Replace(".", "").Replace(',', '.'), CultureInfo.InvariantCulture);
            var ms = f.GetProperty("rows").EnumerateArray().Select(r => (object)new { fecha = r[0].GetString(), descripcion = r[1].GetString(), referencia = r[2].GetString(), valor = V(r[3].GetString()!), saldo = V(r[4].GetString()!) }).ToArray();
            var ia = S(_op, "falla") == "ia" ? new CbanFabrica.Ia() : new CbanFabrica.Ia([CbanFabrica.Movimientos(ms), CbanFabrica.Terminar(S(f, "num"), f.GetProperty("ini").GetDecimal(), f.GetProperty("fin").GetDecimal())]);
            await using var ctx = fx.CreateContext(_t);
            return await new CbanPdfService(ctx, ia, new CbanFabrica.Secreto(), new CbanFabrica.Uso()).LeerAsync(id, b);
        }

        private async Task<Guid?> IdAsync(string cta, string per)
        {
            await using var ctx = fx.CreateContext(_t);
            var (c, p) = (_cta[cta], DateOnly.Parse(per + "-01"));
            return await ctx.CbanConciliaciones.Where(z => z.CuentaId == c && z.Periodo == p && z.Estado != CbanEstado.Anulada).Select(z => (Guid?)z.Id).FirstOrDefaultAsync();
        }

        private static string Llave(CbanMovimiento m) => N($"{(m.Lado == CbanLado.Banco ? "B" : "L")}|{m.Fecha:yyyy-MM-dd}|{m.Descripcion}|{m.Comprobante ?? m.Referencia}|{D(m.Valor)}");
        private static string Llave(CbanRenglon r) => string.Join("~", r.Movimientos.Select(Llave).Order(StringComparer.Ordinal));
        private static string Llave(JsonElement x) => string.Join("~", x.EnumerateArray().Select(z => N(z.GetString()!)).Order(StringComparer.Ordinal));

        private async Task<List<CbanRenglon>> RenglonesAsync(Guid id)
        {
            await using var ctx = fx.CreateContext(_t);
            return await ctx.CbanRenglones.AsNoTracking().Include(r => r.Movimientos).Where(r => r.ConciliacionId == id).OrderBy(r => r.Numero).ToListAsync();
        }

        private async Task<List<CbanComprobante>> CompsAsync(Guid id)
        {
            await using var ctx = fx.CreateContext(_t);
            return await ctx.CbanComprobantes.AsNoTracking().Include(r => r.Lineas).Where(r => r.ConciliacionId == id).OrderBy(r => r.Codigo).ToListAsync();
        }

        private async Task CompararAsync(JsonElement f)
        {
            var (cta, per) = (S(f, "cta")!, S(f, "per")!);
            if (await IdAsync(cta, per) is not Guid id) { Nota("FALTA", $"no existe {cta} {per}"); return; }
            var d = (await Con(s => s.AbrirAsync(id), "u-con"))!;
            Comparadas++;
            void Es(string que, string? a, string? b) { if (a != b) { Nota(que, $"{cta} {per}: maqueta {a} // real {b}"); } }
            decimal? Dec(string p) => f.GetProperty(p).ValueKind == JsonValueKind.Null ? null : f.GetProperty(p).GetDecimal();
            string? T(decimal? v) => v is decimal z ? D(z) : null;
            Es("estado", S(f, "est"), CbanCatalogo.Estado(d.Estado));
            Es("version", S(f, "ver"), d.Revision.ToString(CultureInfo.InvariantCulture));
            Es("responsable", S(f, "resp"), d.Responsable);
            Es("en pausa", S(f, "pausa") is null ? "no" : "si", d.EnPausaPor is null ? "no" : "si");
            Es("inicial banco", T(Dec("iniB")), T(d.SaldoInicialBanco)); Es("inicial libros", T(Dec("iniL")), T(d.SaldoInicialLibros));
            Es("banco conciliado", T(Dec("cb")), T(d.Estados.BancoConciliado)); Es("libros conciliado", T(Dec("cl")), T(d.Estados.LibrosConciliado));
            Es("por explicar", T(Dec("dif")), T(d.Estados.PorExplicar)); Es("abiertos", S(f, "abiertos"), d.Estados.Abiertos.ToString(CultureInfo.InvariantCulture));
            Es("centavos", S(f, "nCent"), d.Estados.RenglonesConCentavos.ToString(CultureInfo.InvariantCulture)); Es("cambio", T(Dec("cambio")), T(d.Estados.DiferenciaEnCambio));
            var nombres = CbanCatalogo.Clases.ToDictionary(z => z.Codigo, z => z.Nombre);
            Lista("renglon", f.GetProperty("lin").EnumerateArray().Select(z => { var p = z.GetString()!.Split(" => "); return string.Join("~", p[0].Split('~').Select(N).Order(StringComparer.Ordinal)) + " => " + p[1].Trim(); }),
                (await RenglonesAsync(id)).Select(r => $"{Llave(r)} => {CbanCatalogo.Estado(r.Estado)} / {(r.ClaseCodigo is null ? "" : nombres[r.ClaseCodigo])}".Trim()));
            Lista("comprobante", f.GetProperty("comps").EnumerateArray().Select(z => z.GetString()!),
                (await CompsAsync(id)).Select(a => $"{Aj().Replace(a.Concepto, "AJ")} [{CbanCatalogo.Estado(a.Estado)}] " + string.Join(";", a.Lineas.GroupBy(l => l.CuentaContable).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => (g.Key, V: g.Sum(l => l.Debito - l.Credito))).Where(g => g.V != 0).Select(g => $"{g.Key}:{D(g.V)}"))));
        }

        private void Lista(string que, IEnumerable<string> maqueta, IEnumerable<string> real)
        {
            var b = real.ToList(); var a = maqueta.Where(z => !b.Remove(z)).ToList();
            foreach (var z in a) { Nota(que, "solo maqueta: " + z); }
            foreach (var z in b) { Nota(que, "solo real: " + z); }
        }

        // ------------------------------------------ Archivos ------------------------------------------

        private byte[] Libro(string nombre, IReadOnlyList<string> hdr, IEnumerable<string[]> filas, string titulo, bool csv)
        {
            if (_bytes.TryGetValue(nombre, out var ya)) { return ya; }
            if (csv) { return _bytes[nombre] = System.Text.Encoding.UTF8.GetBytes(titulo + "\n" + string.Join(";", hdr) + "\n" + string.Join("\n", filas.Select(f => string.Join(";", f)))); }
            using var wb = new XLWorkbook(); var ws = wb.AddWorksheet("Hoja1"); var i = 3;
            ws.Cell(1, 1).Value = titulo;
            for (var j = 0; j < hdr.Count; j++) { ws.Cell(3, j + 1).Value = hdr[j]; }
            foreach (var f in filas)
            {
                i++;
                for (var j = 0; j < f.Length; j++)
                {
                    if (DateTime.TryParseExact(f[j], "dd/MM/yyyy", null, DateTimeStyles.None, out var fe)) { ws.Cell(i, j + 1).Value = fe; }
                    else if (Num().IsMatch(f[j])) { ws.Cell(i, j + 1).Value = decimal.Parse(f[j].Replace(".", "").Replace(',', '.'), CultureInfo.InvariantCulture); }
                    else { ws.Cell(i, j + 1).SetValue(f[j]); }
                }
            }
            using var ms = new MemoryStream(); wb.SaveAs(ms);
            return _bytes[nombre] = ms.ToArray();
        }

        private (byte[] B, string N, CbanLado L, decimal? Ini, decimal? Fin) Archivo(JsonElement f)
        {
            var n = S(f, "n")!; var lado = S(f, "lado") == "B" ? CbanLado.Banco : CbanLado.Libros;
            if (S(f, "clave") == "True") { return ([0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0, 0, 0, 0], n, lado, null, null); }
            if (S(f, "pdf") == "True") { return ("%PDF-1.7"u8.ToArray(), n, lado, null, null); }
            var hdr = f.GetProperty("hdr").EnumerateArray().Select(z => z.GetString()!).ToList();
            var filas = f.GetProperty("rows").EnumerateArray().Select(r => r.EnumerateArray().Select(z => z.GetString() ?? "").ToArray()).ToList();
            decimal ini = f.GetProperty("ini").GetDecimal(), fin = f.GetProperty("fin").GetDecimal();
            decimal? escribeIni = null, escribeFin = null;
            if (lado == CbanLado.Libros)
            {
                // Los auxiliares reales traen el saldo corriendo; la maqueta lo guarda aparte.
                hdr.Add("Saldo"); var s = ini;
                static decimal V(string z) => z.Length == 0 ? 0 : decimal.Parse(z.Replace(".", "").Replace(',', '.'), CultureInfo.InvariantCulture);
                filas = filas.Select(r => { s += V(r[5]) - V(r[6]); return r.Append(s.ToString("#,##0.00", CultureInfo.GetCultureInfo("es-CO"))).ToArray(); }).ToList();
                _aux[Cta(_op)!] = [f];
            }
            else if (n.Contains("incompleto", StringComparison.Ordinal)) { escribeIni = ini; escribeFin = fin; }
            return (Libro(n, hdr, filas, "Cuenta " + S(f, "num"), n.EndsWith(".csv", StringComparison.Ordinal)), n, lado, escribeIni, escribeFin);
        }

        private byte[] Partidas(JsonElement f)
            => Libro(S(f, "n")!, ["Fecha", "Tipo", "Comprobante", "Tercero", "Descripci\u00f3n", "Valor"], f.GetProperty("rows").EnumerateArray().Select(r => new[]
            {
                DateOnly.Parse(r[0].GetString()!).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), r[1].GetString()!, r[2].GetString()!, r[3].GetString()!, r[4].GetString()!, r[5].GetDecimal().ToString("#,##0.00", CultureInfo.GetCultureInfo("es-CO"))
            }), "Partidas iniciales", false);

        private byte[] Erp(JsonElement op)
        {
            var f = _aux[Cta(op)!][0];
            var filas = f.GetProperty("rows").EnumerateArray().Select(r => r.EnumerateArray().Select(z => z.GetString() ?? "").ToArray()).ToList();
            foreach (var r in op.GetProperty("rows").EnumerateArray())
            {
                var v = r.GetProperty("v").GetDecimal(); var t = Math.Abs(v).ToString("#,##0.00", CultureInfo.GetCultureInfo("es-CO"));
                filas.Add([DateOnly.Parse(S(r, "f")!).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), S(r, "tipo")!, S(r, "cbte")!, "BANCO", S(r, "d")!, v > 0 ? t : "", v < 0 ? t : ""]);
            }
            return Libro($"erp-{Guid.NewGuid():N}.xlsx", ["Fecha", "Tipo", "Comprobante", "Tercero", "Descripci\u00f3n", "D\u00e9bito", "Cr\u00e9dito"], filas, "Auxiliar", false);
        }

        // ------------------------------------------ Operaciones ------------------------------------------

        private async Task<(bool Corrio, string? Error, string? Mensaje)> HacerAsync(string op)
        {
            static (bool, string?, string?) R(CbanResult r) => (true, r.Ok ? null : r.Error, r.Mensaje);
            if (op == "tarea") { return R(await PreguntarAsync(S(_op, "t")!, S(_op, "resp")!)); }
            if (op == "cfg") { await ConfigAsync(_op.GetProperty("cfg")); return default; }
            if (op == "revisarIni")
            {
                var occ = (await IdAsync("OCC", "2025-02"))!.Value; var v0 = (await Con(s => s.AbrirAsync(occ)))!.Version;
                if (S(_op, "b") is null || S(_op, "l") is null || S(_op, "f") is null) { return default; } // campos a medio llenar: lo cubre la pantalla
                return R(await Con(s => s.SaldosInicialesAsync(occ, v0, _op.GetProperty("b").GetDecimal(), _op.GetProperty("l").GetDecimal(), Partidas(_op.GetProperty("f")), "p.xlsx", ",", false)));
            }
            var c = _op.GetProperty("c"); var (cta, per) = (S(c, "cta")!, S(c, "per")!);
            if (op == "nueva") { return R(await Con(s => s.CrearAsync(_cta[cta], DateOnly.Parse(per + "-01")))); }
            if (await IdAsync(cta, per) is not Guid id) { Pasos.Add($"{_donde} | no aplica: el modulo real no dejo crear {cta} {per}"); return default; }
            var v = (await Con(s => s.AbrirAsync(id)))!.Version;
            var rs = await RenglonesAsync(id); var usados = new HashSet<Guid>();
            Guid Ren(JsonElement x) { var ll = Llave(x); var r = rs.FirstOrDefault(z => !usados.Contains(z.Id) && Llave(z) == ll) ?? throw new InvalidOperationException("No esta el renglon " + ll); usados.Add(r.Id); return r.Id; }
            string? Clase(string? n) => n is null ? null : CbanCatalogo.Clases.First(z => z.Nombre == n).Codigo;
            async Task<Guid> Comp() { var a = _op.GetProperty("a"); return (await CompsAsync(id)).Where(z => z.Concepto == S(a, "con")).ElementAt(a.GetProperty("n").GetInt32()).Id; }
            var mot = S(_op, "mot") ?? "";
            var obs = S(_op, "obs");
            switch (op)
            {
                case "revisar":
                case "cargar":
                    var f = _op.GetProperty("f"); var (b, n, lado, ini, fin) = Archivo(f);
                    if (S(f, "pdf") == "True")
                    {
                        var (lp, ep) = await PdfAsync(id, b, f);
                        if (lp is null) { return (true, ep, null); }
                        var lecp = new CbanLectura(new Dictionary<string, string>(), ",", lp.InvertirSigno, null, null, new(lp.NumeroCuenta, lp.SaldoInicial, lp.SaldoFinal, lp.Filas, op == "cargar"));
                        if (op == "cargar") { return R(await Con(s => s.CargarArchivoAsync(id, v, lado, b, n, lecp, null))); }
                        var (rp, e3) = await Con(s => s.RevisarArchivoAsync(id, lado, b, n, lecp));
                        return (true, e3 ?? (rp!.HayError ? string.Join(" ", rp.Mensajes.Where(z => z.Tipo == "error").Select(z => z.Texto)) : null), $"{lp.Filas.Count(z => z.Dudoso)} en duda. " + string.Join(" ", rp?.Mensajes.Select(z => z.Texto) ?? []));
                    }
                    var (auto, e) = await Con(s => s.RevisarArchivoAsync(id, lado, b, n, null));
                    if (auto is null) { return (true, e, null); }
                    var m = new Dictionary<string, string>(auto.Columnas);
                    foreach (var z in _op.GetProperty("m").EnumerateObject().Where(z => !string.IsNullOrEmpty(z.Value.GetString()))) { m[z.Name] = z.Value.GetString()!; }
                    var lec = new CbanLectura(m, S(_op, "d") ?? ",", false, ini, fin);
                    if (op == "revisar")
                    {
                        var (rev, e2) = await Con(s => s.RevisarArchivoAsync(id, lado, b, n, lec));
                        return (true, e2 ?? (rev!.HayError ? string.Join(" ", rev.Mensajes.Where(z => z.Tipo == "error").Select(z => z.Texto)) : null), rev is null ? null : string.Join(" ", rev.Mensajes.Select(z => z.Texto)));
                    }
                    if (S(_op, "falla") == "corte")
                    {
                        try { return R(await Con(s => s.CargarArchivoAsync(id, v, lado, b, n, lec, null), null, true)); }
                        catch (IOException) { return (true, "Se corto la conexion; quedaron " + (await RenglonesAsync(id)).Count + " renglones", null); }
                    }
                    return R(await Con(s => s.CargarArchivoAsync(id, v, lado, b, n, lec, S(f, "cop") is null ? null : f.GetProperty("cop").GetDecimal())));
                case "iniciales": return R(await Con(s => s.SaldosInicialesAsync(id, v, _op.GetProperty("b").GetDecimal(), _op.GetProperty("l").GetDecimal(), Partidas(_op.GetProperty("f")), "p.xlsx", ",", true)));
                case "aplicarReglas": return R(await Con(s => s.AplicarReglasAsync(id, v, false)));
                case "reaplicar": return R(await Con(s => s.AplicarReglasAsync(id, v, true)));
                case "deshacer": var xd = Ren(_op.GetProperty("x")); return R(await Con(s => s.DeshacerAsync(id, v, xd, mot)));
                case "cruzar": var xs = _op.GetProperty("xs").EnumerateArray().Select(Ren).ToList(); return R(await Con(s => s.CruzarAsync(id, v, xs, Clase(S(_op, "clase")), obs)));
                case "clasificar":
                    var xc = Ren(_op.GetProperty("x"));
                    if (S(_op, "falla") == "otro" && S(_op, "err") is not null) { var o = await Con(s => s.AnotarRenglonAsync(id, v, xc, "Ya llame al banco por este renglon.", null, new Dictionary<string, string>()), "u-aux2"); if (!o.Ok) { Nota("otro usuario", o.Error!); } }
                    // El modulo real pide el cliente en un recaudo: va a cartera.
                    return R(await Con(s => s.ClasificarAsync(id, v, [xc], Clase(S(_op, "clase")), obs, S(_op, "clase") == "Recaudo de cliente" ? "COOPERATIVA EL SOL" : null, null)));
                case "proponerIA":
                    var pp = await Con(s => s.ProponerAsync(id));
                    if (_op.TryGetProperty("props", out var es))
                    {
                        string De(CbanPropuesta p) => $"{p.Regla} {string.Join("~", p.Renglones.SelectMany(i => rs.First(r => r.Id == i).Movimientos.Select(Llave)).Order(StringComparer.Ordinal))} segura={p.Segura}";
                        Lista("propuesta", es.EnumerateArray().Select(p => $"{S(p, "regla")} {Llave(p.GetProperty("k"))} segura={p.GetProperty("seg").GetBoolean()}"), pp.Select(De));
                    }
                    return (true, null, pp.Count + " propuestas");
                case "confirmarIA":
                    var todas = await Con(s => s.ProponerAsync(id));
                    string Kp(IEnumerable<string> z) => string.Join("#", z.Order(StringComparer.Ordinal));
                    var pide = _op.GetProperty("ps").EnumerateArray().Select(p => Kp(p.GetProperty("xs").EnumerateArray().Select(Llave))).ToList();
                    var marc = todas.Where(p => pide.Remove(Kp(p.Renglones.Select(i => Llave(rs.First(r => r.Id == i)))))).ToList();
                    if (pide.Count > 0) { Nota("propuestas que faltan", string.Join(" ; ", pide)); }
                    return R(await Con(s => s.ConfirmarAsync(id, v, marc)));
                case "repartir":
                    var vs = _op.GetProperty("V").EnumerateArray().ToDictionary(z => Ren(z.GetProperty("x")), z => (IReadOnlyDictionary<string, decimal?>)z.GetProperty("v").EnumerateObject().ToDictionary(q => q.Name, q => q.Value.ValueKind == JsonValueKind.Null ? null : (decimal?)q.Value.GetDecimal()));
                    return R(await Con(s => s.RepartirAsync(id, v, vs)));
                case "tasa": return R(await Con(s => s.GuardarTasasAsync(id, v, _op.GetProperty("T").EnumerateObject().ToDictionary(z => DateOnly.Parse(z.Name), z => z.Value.GetDecimal()))));
                case "proponerAjustes": return R(await Con(s => s.ProponerAjustesAsync(id, v)));
                case "rechazarAj": var ar = await Comp(); return R(await Con(s => s.RechazarComprobanteAsync(id, v, ar, mot)));
                case "reversarAj": var av = await Comp(); return R(await Con(s => s.ReversarComprobanteAsync(id, v, av, mot)));
                case "exportarAj": var (rx, ax) = await Con(s => s.ExportarComprobantesAsync(id, v)); if (rx.Ok && !(ax!.Contenido.Length > 1000)) { Nota("archivo", "vacio"); } return R(rx);
                case "verificarErp": var be = Erp(_op); return R(await Con(s => s.ComprobarErpAsync(id, v, be, "erp.xlsx", ",")));
                case "enviar": return R(await Con(s => s.EnviarAsync(id, v)));
                case "aprobar": return R(await Con(s => s.AprobarAsync(id, v)));
                case "devolver": return R(await Con(s => s.DevolverAsync(id, v, mot)));
                case "cerrar": return R(await Con(s => s.CerrarAsync(id, v)));
                case "reabrir": return R(await Con(s => s.ReabrirAsync(id, v, mot)));
                case "suspender": return R(await Con(s => s.SuspenderAsync(id, v, mot)));
                case "reanudar": return R(await Con(s => s.ReanudarAsync(id, v)));
                case "anular": return R(await Con(s => s.AnularAsync(id, v, mot)));
                case "reasignar": return R(await Con(s => s.ReasignarAsync(id, v, _u[S(_op, "a")!].T, mot)));
                case "anota": var xa = Ren(_op.GetProperty("x")); return R(await Con(s => s.AnotarRenglonAsync(id, v, xa, _op.GetProperty("nota")[0].GetString(), null, new Dictionary<string, string>())));
                case "decidir": var xe = Ren(_op.GetProperty("x")); return R(await Con(s => s.DecidirSinDuenoAsync(xe, S(_op, "k")!, "CLIENTE", null, mot)));
                default: throw new NotSupportedException(op);
            }
        }

        // ------------------------------------------ Configuracion y enero ------------------------------------------

        private async Task<T> Cfg<T>(Func<CbanConfigService, Task<T>> f)
        {
            await using var ctx = fx.CreateContext(_t);
            return await f(new CbanConfigService(ctx, new Quien(_t, _u["u-adm"].P), TimeProvider.System));
        }

        private async Task CuentaAsync(JsonElement q)
        {
            var tipo = S(q, "tipo") switch { "Ahorros" => CbanTipoCuenta.Ahorros, "Tarjeta de cr\u00e9dito" => CbanTipoCuenta.TarjetaCredito, "D\u00f3lares" => CbanTipoCuenta.Dolares, "Fiducia" => CbanTipoCuenta.Fiducia, _ => CbanTipoCuenta.Corriente };
            var r = await Cfg(s => s.GuardarCuentaAsync(new(_cta.GetValueOrDefault(S(q, "id")!), S(q, "banco")!, S(q, "num")!, tipo, S(q, "puc")!, "ADM", null, null, _u["u-aux"].T, _u["u-con"].T, _u["u-rep"].T, q.GetProperty("rep").GetBoolean(), q.GetProperty("act").GetBoolean())));
            if (r.Ok) { _cta[S(q, "id")!] = r.Id!.Value; } else { Nota("cuenta", r.Error!); }
        }

        private static readonly Dictionary<string, string> Busca = new() { ["ia-neto"] = "b-neto", ["ia-dig"] = "b-digitos", ["ia-gem"] = "b-gemelos", ["ia-nom"] = "b-nomina", ["ia-dev"] = "b-devol", ["ia-dat"] = "b-datafono", ["ia-dup"] = "b-repetido" };

        private async Task ConfigAsync(JsonElement n)
        {
            var cambios = new List<string>();
            async Task Difs(string lista, string clave, Func<JsonElement, Task<CbanResult?>> f)
            {
                static string Sin(JsonElement z) => string.Join("|", z.EnumerateObject().Where(q => q.Name != "mapa").Select(q => q.Name + q.Value));
                var antes = _cfg.GetProperty(lista).EnumerateArray().ToDictionary(z => S(z, clave)!, Sin);
                foreach (var z in n.GetProperty(lista).EnumerateArray().Where(z => antes.GetValueOrDefault(S(z, clave)!) != Sin(z))) { var r = await f(z); cambios.Add($"{lista} {S(z, clave)}: {(r is null || r.Ok ? "bien" : r.Error)}"); if (r is { Ok: false }) { Nota("CONFIG", r.Error!); } }
            }
            var hoy = await Cfg(s => s.CargarAsync());
            await Difs("cuentas", "id", async z => { await CuentaAsync(z); return null; });
            await Difs("plantillas", "id", async z => await Cfg(s => s.GuardarPlantillaAsync(new(Guid.Empty, S(z, "n")!, S(z, "dec")!, false, new Dictionary<string, string>()))));
            await Difs("reglas", "id", async z => await Cfg(s => s.GuardarReglaAsync(hoy.Reglas.First(r => r.Codigo == S(z, "id")) with { Dias = z.GetProperty("dias").GetInt32(), Activa = z.GetProperty("act").GetBoolean() })));
            await Difs("ia", "id", async z => await Cfg(s => s.GuardarReglaAsync(hoy.Reglas.First(r => r.Codigo == Busca[S(z, "id")!]) with { Limite = z.TryGetProperty("lim", out var l) ? l.GetDecimal() : null, Activa = z.GetProperty("act").GetBoolean() })));
            await Difs("clases", "k", async z => await Cfg(s => s.GuardarClaseAsync(hoy.Clases.First(r => r.Nombre == S(z, "k")) with { CuentaContable = S(z, "cta"), NombreCuenta = S(z, "nom") })));
            await Difs("campos", "k", async z => await Cfg(s => s.GuardarCampoAsync(new(Guid.Empty, "", S(z, "l")!, "Text", []))));
            if (S(n, "gmf") != S(_cfg, "gmf")) { var r = await Cfg(s => s.GuardarAjustesAsync(hoy.Ajustes with { Gmf50 = S(n, "gmf") == "dos" })); cambios.Add("4x1000: " + (r.Error ?? "bien")); }
            _cfg = n;
            if (cambios.Count > 0) { Pasos.Add($"{_donde} | configuracion | {string.Join(", ", cambios)}"); }
        }

        private async Task SemillaAsync()
        {
            await using var ctx = fx.CreateContext(_t);
            var n = 0;
            foreach (var z in k.GetProperty("ene").EnumerateArray())
            {
                var c = new CbanConciliacion { TenantId = _t, CuentaId = _cta[S(z, "cta")!], Codigo = $"CB-9{++n:000}", Periodo = new(2025, 1, 1), Estado = CbanEstado.Cerrada, SaldoFinalBanco = z.GetProperty("finB").GetDecimal(), SaldoFinalLibros = z.GetProperty("finL").GetDecimal(), SaldoLibrosAjustado = z.GetProperty("finL").GetDecimal(), Vence = new(2025, 2, 10) };
                foreach (var m in z.GetProperty("movs").EnumerateArray())
                {
                    var r = new CbanRenglon { TenantId = _t, ConciliacionId = c.Id, Numero = ++c.ConsecutivoRenglon, Estado = CbanEstadoRenglon.EnEsperaDelBanco, Metodo = CbanMetodo.Persona, ClaseCodigo = CbanClases.ChequeGirado };
                    var q = new CbanMovimiento { TenantId = _t, ConciliacionId = c.Id, RenglonId = r.Id, Lado = CbanLado.Libros, Fecha = DateOnly.Parse(S(m, "f")!), TipoComprobante = S(m, "tipo"), Comprobante = S(m, "cbte"), Tercero = S(m, "ter"), Descripcion = S(m, "d")!, Valor = m.GetProperty("v").GetDecimal() };
                    r.Movimientos.Add(q); c.Renglones.Add(r); c.Movimientos.Add(q);
                }
                ctx.CbanConciliaciones.Add(c);
            }
            await ctx.SaveChangesAsync();
        }

        [GeneratedRegex(@"\s+")] private static partial Regex Esp();
        [GeneratedRegex(@"AJ-\d+")] private static partial Regex Aj();
        [GeneratedRegex(@"^-?\d{1,3}(\.\d{3})*,\d{2}$")] private static partial Regex Num();
    }
}
