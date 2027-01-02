using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Storage;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Formularios, compuerta C-ARR y personas del cliente de los encargos ficticios.</summary>
public sealed partial class PtEjemplos
{
    private const PtFormEstado Pe = PtFormEstado.Pendiente, Di = PtFormEstado.EnDiligenciamiento, En = PtFormEstado.Enviado, De = PtFormEstado.Devuelto, Ac = PtFormEstado.Aceptado;

    /// <summary>Estado de F1, F2, F3, F4, F5, F6 y MAT. Los demas encargos empiezan con todo pendiente.</summary>
    private static readonly Dictionary<string, PtFormEstado[]> Estados = new()
    {
        ["ENC-25-001"] = [Di, Pe, Pe, Pe, Pe, Pe, En],
        ["ENC-25-002"] = [Pe, Ac, Ac, Ac, Ac, Ac, En],
        ["ENC-25-003"] = [Ac, Ac, Ac, Ac, Ac, Ac, Ac],
        ["ENC-25-004"] = [Ac, Ac, Ac, Ac, Ac, Ac, Ac],
        ["ENC-25-006"] = [Ac, Ac, Ac, Ac, Ac, Ac, Ac],
        ["ENC-25-007"] = [De, Pe, Pe, Pe, Pe, Pe, Ac],
        ["ENC-25-008"] = [Ac, Ac, Ac, Ac, Ac, Ac, Ac],
        ["ENC-25-009"] = [En, Pe, Pe, Pe, Pe, Pe, Pe],
        // Un solo formulario por aceptar: el F3 ya esta enviado. Es de la otra empresa que administra Mario.
        ["ENC-25-013"] = [Ac, Ac, En, Ac, Ac, Ac, Ac],
        ["ENC-24-011"] = [Ac, Ac, Ac, Ac, Ac, Ac, Ac],
    };

    /// <summary>Personas ficticias de EMPRESA DEMO. No tienen clave: solo entran por el atajo de desarrollo /dev/login.</summary>
    public static readonly IReadOnlyList<(string Correo, string Nombre, PtAccesoRol Rol, PtForm[] Formularios)> Personas =
    [
        ("mario.cliente@empresa-demostracion.local", "Mario Cliente", PtAccesoRol.Administrador, []),
        ("paula.colaboradora@empresa-demostracion.local", "Paula Colaboradora", PtAccesoRol.Colaborador, [PtForm.MAT, PtForm.F4]),
        ("helga.externa@empresa-demostracion.local", "Helga Holding", PtAccesoRol.Externo, [PtForm.F6]),
    ];

    private async Task<int> FormulariosAsync(Guid tenantId, IReadOnlyCollection<PtEncargo> encargos, DateTimeOffset ahora, CancellationToken ct)
    {
        var conFilas = await db.PtFormularios.Select(f => f.EncargoId).Distinct().ToListAsync(ct);
        var conEventos = await db.PtCompuertaEventos.Select(f => f.EncargoId).Distinct().ToListAsync(ct);
        var n = 0;
        StoredFileDto? soporte = null;
        foreach (var e in encargos.Where(e => Estados.ContainsKey(e.Codigo) && !conFilas.Contains(e.Id) && !conEventos.Contains(e.Id)))
        {
            var ins = (await PtInsumos.CargarAsync(db, e.Id, false, ct))!;
            var numero = 0;
            foreach (var f in ins.Formularios.Where(f => f.Aplica && Estados[e.Codigo][(int)f.Clave - 1] != Pe))
            {
                var estado = Estados[e.Codigo][(int)f.Clave - 1];
                var fila = new PtFormulario { TenantId = tenantId, EncargoId = e.Id, Clave = f.Clave, Estado = estado, GuardadoEn = ahora };
                db.PtFormularios.Add(fila);
                n++;
                if (estado == Di) { fila.DatosJson = new JsonObject { ["negocio"] = "Manufactura y venta local de envases." }.ToJsonString(); continue; }

                var datos = Datos(f.Def, ins.Contexto);
                foreach (var c in f.Def.Campos.Where(c => c.Tipo == PtCampoTipo.Archivo && datos.ContainsKey(c.Clave)))
                {
                    soporte ??= await archivos.SaveAsync(new FileStorageSaveRequest(PtFormulariosService.Modulo, "ejemplos", PtFormulariosService.RefUnica(), "documento-ficticio.pdf", "application/pdf", Pdf), ct);
                    var a = new PtArchivo
                    {
                        TenantId = tenantId,
                        EncargoId = e.Id,
                        Numero = ++numero,
                        Formulario = f.Clave,
                        Campo = c.Clave,
                        Nombre = PtFormReglas.Texto(datos, c.Clave),
                        Bytes = Pdf.Length,
                        Sha256 = Convert.ToHexStringLower(SHA256.HashData(Pdf)),
                        StoredFileId = soporte.Id,
                        PorNombre = "Carga de ejemplos",
                        DelCliente = true,
                        Fecha = ahora,
                    };
                    db.PtArchivos.Add(a);
                    datos[c.Clave] = a.Id.ToString();
                }
                fila.DatosJson = datos.ToJsonString();
                fila.EnviadoEn = ahora;
                fila.EnviadoPor = "Carga de ejemplos";
                if (estado == Ac) { fila.AceptadoEn = ahora; fila.AceptadoPor = "Carga de ejemplos"; }
                if (estado == De) { fila.UltimaDevolucion = "Falta el detalle de las funciones que asume la compa\u00f1\u00eda"; fila.CorreccionDesde = reloj.Hoy(); }
                db.PtFormularioVersiones.Add(new PtFormularioVersion
                {
                    TenantId = tenantId,
                    FormularioId = fila.Id,
                    Numero = 1,
                    Motivo = PtVersionMotivo.Enviada,
                    DatosJson = fila.DatosJson,
                    UserNombre = "Carga de ejemplos",
                    Fecha = ahora,
                });
            }
            if (Estados[e.Codigo].All(x => x == Ac))
            {
                db.PtCompuertaEventos.Add(new PtCompuertaEvento { TenantId = tenantId, EncargoId = e.Id, Compuerta = PtCompuerta.ARR, Orden = 1, Accion = PtCompuertaAccion.Aprobada, UserNombre = "Carga de ejemplos", Fecha = ahora });
            }
        }
        return n;
    }

    /// <param name="hermana">Otra empresa del mismo grupo: la ve solo el administrador (caso H12).</param>
    private async Task PersonasAsync(Guid tenantId, Guid clienteId, Guid hermana, IReadOnlyCollection<PtEncargo> encargos, CancellationToken ct)
    {
        // Las cuentas solo existen en la Empresa de demostracion; la carga entera solo corre en desarrollo.
        if (tenantId != EmpresaDemostracion) { return; }
        foreach (var (correo, nombre, rol, formularios) in Personas)
        {
            var p = await db.PlatformUsers.FirstOrDefaultAsync(u => u.Email == correo, ct);
            if (p is null) { db.PlatformUsers.Add(p = new PlatformUser { Email = correo, DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active }); }
            var u = await db.TenantUsers.FirstOrDefaultAsync(x => x.PlatformUserId == p.Id, ct);
            if (u is null) { db.TenantUsers.Add(u = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = correo, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active }); }
            u.ExternalPortal = PtFormulariosService.Modulo;
            if (rol == PtAccesoRol.Administrador && !await db.PtAccesos.AnyAsync(a => a.TenantUserId == u.Id && a.ClienteId == hermana, ct))
            {
                db.PtAccesos.Add(new PtAcceso { TenantId = tenantId, ClienteId = hermana, TenantUserId = u.Id, Rol = rol });
            }
            if (await db.PtAccesos.AnyAsync(a => a.TenantUserId == u.Id && a.ClienteId == clienteId, ct)) { continue; }
            var acceso = new PtAcceso { TenantId = tenantId, ClienteId = clienteId, TenantUserId = u.Id, Rol = rol, VenceEl = rol == PtAccesoRol.Externo ? reloj.Hoy().AddDays(90) : null };
            db.PtAccesos.Add(acceso);
            var suyos = encargos.Where(e => e.ClienteId == clienteId && e.Codigo == "ENC-25-001");
            db.PtAccesoFormularios.AddRange(suyos.SelectMany(e => formularios.Select(k => new PtAccesoFormulario { TenantId = tenantId, AccesoId = acceso.Id, EncargoId = e.Id, Formulario = k })));
        }
    }

    /// <summary>Respuestas ficticias que pasan todas las validaciones. Los archivos traen su nombre.</summary>
    public static JsonObject Datos(PtFormDef def, PtFormContexto x)
    {
        var d = PtFormReglas.Datos(def, null, x);
        foreach (var (campo, valor) in Respuestas(def.Clave, x)) { d[campo] = valor?.DeepClone(); }
        foreach (var c in def.Campos.Where(c => c.Tipo != PtCampoTipo.Calculo && !d.ContainsKey(c.Clave)))
        {
            if (x.Estimado(def.Clave, c.Clave) is string est) { d[c.Clave] = est; }
        }
        return d;
    }

    private static JsonObject Fila(params (string, string)[] celdas) => new(celdas.Select(c => KeyValuePair.Create(c.Item1, (JsonNode?)JsonValue.Create(c.Item2))));

    private static JsonObject Respuestas(PtForm k, PtFormContexto x) => k switch
    {
        PtForm.F1 => new()
        {
            ["certExist"] = "certificado-existencia.pdf",
            ["negocio"] = "Manufactura y venta local; compras de materia prima al grupo. Ventas estables en los \u00faltimos tres a\u00f1os.",
            ["ventasCiudad"] = new JsonArray(Fila(("ciudad", "Bogot\u00e1"), ("pct", "60")), Fila(("ciudad", "Medell\u00edn"), ("pct", "25")), Fila(("ciudad", "Cali"), ("pct", "15"))),
            ["funciones"] = "Manufactura y venta local; compras de materia prima al grupo.",
            ["activos"] = "Planta de producci\u00f3n y marca licenciada.",
            ["riesgos"] = new JsonArray("Mercado", "Inventario"),
            ["reestr"] = PtFormCatalogo.No,
        },
        PtForm.F2 => new() { ["matriz"] = Matriz() },
        PtForm.F3 => new()
        {
            ["mercado"] = "Mercado nacional concentrado en cuatro fabricantes.",
            ["ciclo"] = "Madurez",
            ["barreras"] = "Inversi\u00f3n en planta y certificaciones sanitarias.",
            ["competidores"] = new JsonArray(Fila(("nombre", "Envases Ficticios"), ("pais", "Colombia"), ("pct", "30")), Fila(("nombre", "Pack Simulado"), ("pais", "M\u00e9xico"), ("pct", "20"))),
            ["participacion"] = "18",
            ["ventasSegmento"] = new JsonArray(Fila(("segmento", "Alimentos"), ("pct", "70")), Fila(("segmento", "Farmac\u00e9utico"), ("pct", "30"))),
            ["factoresPrecio"] = new JsonArray("Costo", "Competencia"),
        },
        PtForm.F4 => new()
        {
            ["prestVinc"] = "Grupo Demo Holdings",
            ["principal"] = "1800000000",
            ["tasaRef"] = "6,8",
            ["plazo"] = "36",
            ["otorgados"] = PtFormCatalogo.No,
            ["tasaEspecial"] = PtFormCatalogo.No,
            ["garantias"] = new JsonArray(Fila(("tipo", "Aval"), ("otorgante", "Matriz"), ("monto", "1800000000"))),
            ["terminos"] = new JsonArray(Fila(("operacion", "Pr\u00e9stamo matriz"), ("terminos", "36 meses, cuota semestral"), ("forma", "Transferencia"), ("cuenta", "2305"))),
            ["patrimonioLiq"] = "3000000000",
            ["deudaProm"] = "1800000000",
            ["interesesPag"] = "95000000",
            ["interesesRec"] = "0",
            ["coberturas"] = PtFormCatalogo.No,
        },
        PtForm.F5 => new()
        {
            ["serviciosTabla"] = new JsonArray(Fila(("servicio", "Servicios administrativos"), ("prestador", "Demo Servicios Corporativos"), ("monto", "380000000"))),
            ["pruebaPrestacion"] = "evidencia-servicios.zip",
            ["beneficio"] = "Centraliza contabilidad, tesorer\u00eda y sistemas; evita contratar un equipo propio.",
            ["noDuplicidad"] = PtFormCatalogo.Si,
            ["bajoValor"] = PtFormCatalogo.Si,
            ["tipoIntang"] = new JsonArray("Marca"),
            ["licencia"] = "contrato-licencia-marca.pdf",
            ["dempe"] = "La matriz desarrolla, protege y mantiene la marca; la compa\u00f1\u00eda la explota en Colombia.",
        },
        PtForm.F6 => new()
        {
            ["paisMatriz"] = x.Matriz is { } m && m.IndexOf('(') is var i and > 0 ? m[(i + 1)..].TrimEnd(')') : "Panam\u00e1",
            ["organigrama"] = "organigrama-grupo.pdf",
            ["reestrGrupo"] = PtFormCatalogo.No,
            ["cbc"] = x.Matriz ?? "Grupo Demo Holdings (Panam\u00e1)",
            ["politicaPT"] = "politica-pt-grupo.pdf",
            ["intangiblesGrupo"] = "Marca y know-how de producci\u00f3n.",
            ["financGrupo"] = "Pr\u00e9stamos de la matriz a las filiales a tasa fija.",
            ["ingresosConsol"] = x.Estimado(PtForm.F6, "ingresosConsol") ?? "900000000000",
        },
        _ => new()
        {
            ["matrizXls"] = "matriz-operaciones.xlsx",
            ["contratos"] = "contratos-intercompania.zip",
            ["costos"] = "4563000000",
            ["egresosVinc"] = "3100000000",
            ["eeff"] = "eeff-firmados.pdf",
            ["otrosIngresos"] = new JsonArray(Fila(("concepto", "Arrendamientos"), ("monto", "40000000"))),
        },
    };

    private static JsonObject Matriz()
    {
        var m = new JsonObject();
        for (var i = 0; i < PtFormCatalogo.Riesgos.Count; i++)
        {
            m[PtFormCatalogo.Riesgos[i].Id] = i % 3 == 1 ? Fila(("aplica", PtFormCatalogo.No))
                : Fila(("aplica", PtFormCatalogo.Si), ("prob", $"{1 + i * 7 % 5}"), ("imp", $"{1 + i * 3 % 5}"), ("ctrl", PtFormCatalogo.Controles[i % 3]));
        }
        return m;
    }

    /// <summary>PDF minimo de una pagina que dice que es ficticio.</summary>
    private static readonly byte[] Pdf = CrearPdf("Documento ficticio de ejemplo. No contiene datos reales.");

    private static byte[] CrearPdf(string texto)
    {
        var contenido = $"BT /F1 14 Tf 60 760 Td ({texto}) Tj ET";
        string[] objetos =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {contenido.Length} >>\nstream\n{contenido}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        ];
        var s = new StringBuilder("%PDF-1.4\n");
        var pos = new List<int>();
        for (var i = 0; i < objetos.Length; i++)
        {
            pos.Add(s.Length);
            s.Append($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }
        var xref = s.Length;
        s.Append($"xref\n0 {objetos.Length + 1}\n0000000000 65535 f \n");
        foreach (var p in pos) { s.Append($"{p:0000000000} 00000 n \n"); }
        s.Append($"trailer\n<< /Size {objetos.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(s.ToString());
    }
}
