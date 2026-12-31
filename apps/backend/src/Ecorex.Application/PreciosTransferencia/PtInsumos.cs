using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Un formulario de un encargo. Sin fila guardada esta Pendiente, o No aplica si asi lo dicen los datos del encargo.</summary>
public sealed class PtFormVivo(PtFormDef def, PtFormContexto contexto)
{
    public PtFormDef Def { get; } = def;
    public PtForm Clave => Def.Clave;
    public PtFormulario? Fila { get; set; }
    public List<PtBrecha> BrechasFila { get; } = [];

    /// <summary>Motivo por el que el sistema lo tiene como No aplica; null si lo decidio una persona o ya se empezo.</summary>
    private string? Automatico => Fila is null or { Estado: PtFormEstado.Pendiente, AplicaManual: false } ? contexto.NoAplica(Clave) : null;

    public PtFormEstado Estado => Automatico is not null ? PtFormEstado.NoAplica : Fila?.Estado ?? PtFormEstado.Pendiente;
    public string? MotivoNoAplica => Automatico ?? (Fila?.Estado == PtFormEstado.NoAplica ? Fila.MotivoNoAplica : null);
    public bool Aplica => Estado != PtFormEstado.NoAplica;

    /// <summary>Avance del borrador que la firma no puede leer; null si lo que hay cargado es lo que se ve.</summary>
    public int? AvanceBorrador { get; set; }
    /// <summary>Con un borrador en curso, la ultima version que la firma conoce; null si el cliente nunca lo ha enviado.</summary>
    public PtFormularioVersion? Conocida { get; set; }

    public IEnumerable<PtBrecha> Brechas => BrechasFila.Where(b => !b.IsDeleted);
    public IReadOnlyDictionary<string, PtBrechaEstado> EstadoBrechas => Brechas.ToDictionary(b => b.Campo, b => b.Estado);
    public JsonObject Datos() => PtFormReglas.Datos(Def, Fila?.DatosJson, contexto);
    /// <summary>Lo que impide aceptarlo: datos obligatorios o mal escritos.</summary>
    public IReadOnlyDictionary<string, string> Errores() => PtFormReglas.Validar(Def, Datos(), EstadoBrechas, Estado == PtFormEstado.Aceptado ? Control.YaAceptado() : Control);
    public PtControl Control => contexto.Control;
    public bool LlegoVacio() => PtFormReglas.Propios(Def, Datos()) == 0 && Errores().Count > 0;
}

/// <summary>Formularios que la firma no deja marcar No aplica. Opcion del ano, por validar con la firma.</summary>
public static class PtFormFijos
{
    public static readonly IReadOnlyList<PtForm> Base = [PtForm.F1, PtForm.F6, PtForm.MAT];

    public static IReadOnlyList<PtForm> Lista(string? guardado) => guardado is null ? Base
        : guardado.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => Enum.TryParse<PtForm>(x, out var k) ? k : (PtForm?)null).OfType<PtForm>().ToList();

    public static string Texto(IReadOnlyList<PtForm> l) => l.Count == 0 ? "ninguno" : string.Join(", ", l);
}

/// <summary>
/// Insumos de un encargo: sus siete formularios y las decisiones de la compuerta C-ARR. Es la unica lectura de esas reglas: la usan la
/// ficha, la sincronizacion de los flujos y el guarda de avance.
/// </summary>
public sealed class PtInsumos
{
    public const string RnVacio = "RN-PT-40";

    public required PtFormContexto Contexto { get; init; }
    public required IReadOnlyList<PtFormVivo> Formularios { get; init; }
    /// <summary>Decisiones de C-ARR, de la primera a la ultima.</summary>
    public required List<PtCompuertaEvento> Arr { get; init; }

    /// <summary>Decisiones de C-AM, de la primera a la ultima.</summary>
    public IReadOnlyList<PtCompuertaEvento> Am { get; init; } = [];
    public bool AmAprobada => Am.Count > 0 && Am[^1].Accion == PtCompuertaAccion.Aprobada;

    /// <summary>Lo que falta para que el socio apruebe C-AM: el F6 y la propiedad del grupo (RN-PT-33).</summary>
    public IReadOnlyList<string> FaltasAm(PtEncargo e)
    {
        var r = new List<string>();
        if (De(PtForm.F6) is { Aplica: true } f && f.Estado != PtFormEstado.Aceptado) { r.Add("el F6 (grupo) est\u00e1 sin aceptar"); }
        if (string.IsNullOrWhiteSpace(e.Matriz)) { r.Add("falta la matriz \u00faltima del grupo (RN-PT-33)"); }
        if (string.IsNullOrWhiteSpace(e.MatrizDirecta)) { r.Add("falta la matriz directa (RN-PT-33)"); }
        if (e.MatrizSoporteId is null) { r.Add("falta el soporte de la propiedad (RN-PT-33)"); }
        return r;
    }

    public IReadOnlyList<PtForm> Fijos { get; init; } = [];
    /// <summary>Obligaciones que hoy se atienden en el encargo.</summary>
    public IReadOnlyList<PtObligacion> Obligaciones { get; init; } = [];

    /// <summary>Por que este formulario no se puede marcar No aplica; null si se puede. El F6 solo lo piden el informe maestro y el pais por pais.</summary>
    public string? PorQueFijo(PtForm k)
    {
        if (!Fijos.Contains(k)) { return null; }
        var piden = Obligaciones.Where(o => k != PtForm.F6 || o is PtObligacion.IM or PtObligacion.CBC).Order().Select(PtObligaciones.Corto).ToList();
        return piden.Count == 0 ? null : $"{k} no se puede marcar No aplica: lo necesita {string.Join(", ", piden)}";
    }

    /// <summary>Marcados a mano No aplica que el encargo si necesita: la obligacion o la opcion del ano cambiaron despues.</summary>
    public IReadOnlyList<PtForm> MalMarcados => Formularios.Where(f => f.Fila?.Estado == PtFormEstado.NoAplica && PorQueFijo(f.Clave) is not null).Select(f => f.Clave).ToList();

    public PtFormVivo De(PtForm k) => Formularios[(int)k - 1];
    public IEnumerable<PtFormVivo> Aplican => Formularios.Where(f => f.Aplica);
    public IReadOnlyList<PtFormVivo> SinAceptar => Aplican.Where(f => f.Estado != PtFormEstado.Aceptado).ToList();
    public bool Completos => SinAceptar.Count == 0;
    /// <summary>Aceptados a los que les falta algo obligatorio.</summary>
    public IReadOnlyList<PtFormVivo> SinContenido => Aplican.Where(f => f.Estado == PtFormEstado.Aceptado && f.Errores().Count > 0).ToList();
    public PtCompuertaEvento? UltimoArr => Arr.Count == 0 ? null : Arr[^1];
    public bool ArrAprobada => UltimoArr?.Accion == PtCompuertaAccion.Aprobada;
    public bool Reaprobar => UltimoArr?.Accion == PtCompuertaAccion.RequiereReaprobacion;
    public IReadOnlyList<(PtFormVivo Form, PtBrecha Brecha)> Admitidas => Aplican.SelectMany(f => f.Brechas.Where(b => b.Estado == PtBrechaEstado.Admitida).Select(b => (f, b))).ToList();

    /// <summary>Formularios que el cliente aun no manda; null si ya mando todos.</summary>
    public string? FaltaCliente()
    {
        var faltan = Aplican.Where(f => f.Estado is not (PtFormEstado.Enviado or PtFormEstado.Aceptado)).Select(f => f.Clave).ToList();
        return faltan.Count == 0 ? null : $"El cliente no ha enviado {string.Join(", ", faltan)}";
    }

    /// <summary>Lo que impide aprobar C-ARR hoy; null si el socio ya puede decidir.</summary>
    public string? FaltaArr()
        => !Completos ? $"Faltan aceptar: {string.Join(", ", SinAceptar.Select(f => f.Clave))}"
            : SinContenido is { Count: > 0 } sin ? $"Figuran aceptados sin lo obligatorio: {string.Join(", ", sin.Select(f => f.Clave))} ({RnVacio})"
            : MalMarcados is { Count: > 0 } mal ? $"Reactive {string.Join(", ", mal)}: est\u00e1 en No aplica y el encargo lo necesita" : null;

    /// <summary>Por que C-ARR no deja pasar; null si esta aprobada.</summary>
    public string? MotivoArr()
    {
        if (ArrAprobada) { return null; }
        if (FaltaArr() is string falta) { return falta; }
        var n = Admitidas.Count;
        return "Formularios aceptados: falta " + (Reaprobar ? "volver a aprobarla: cambi\u00f3 un insumo despu\u00e9s de la aprobaci\u00f3n" : "la aprobaci\u00f3n del socio") + (n > 0 ? $" \u00b7 {n} brecha(s) admitida(s) a la vista" : "");
    }

    /// <param name="rastrear">True para modificar las filas en el mismo contexto.</param>
    public static async Task<PtInsumos?> CargarAsync(IApplicationDbContext db, Guid encargoId, bool rastrear, CancellationToken ct)
    {
        var e = await db.PtEncargos.AsNoTracking().Where(x => x.Id == encargoId).Select(x => new
        {
            Cliente = x.Cliente!.Tercero!.Nombre,
            x.Cliente.Nit,
            x.Cliente.Actividad,
            x.Cliente.AdminCorreo,
            x.GrupoMultinacional,
            x.Matriz,
            x.Ingresos,
            x.Patrimonio,
            x.IngresosConsolidados,
            Encargo = x,
            Anio = db.PtParametrosAnio.FirstOrDefault(p => p.AnioGravable == x.AnioGravable),
            Vinculados = db.PtEncargoOperaciones.Where(o => o.EncargoId == x.Id).Select(o => o.VinculadoId).Distinct().Count(),
        }).FirstOrDefaultAsync(ct);
        if (e is null) { return null; }
        var tipos = await db.PtEncargoOperaciones.AsNoTracking().Where(o => o.EncargoId == encargoId).Select(o => o.Tipo).ToListAsync(ct);
        var obligaciones = await db.PtEncargoObligaciones.AsNoTracking().Where(o => o.EncargoId == encargoId && (o.Exigida || o.Contratada)).Select(o => o.Obligacion).ToListAsync(ct);
        var x0 = new PtFormContexto(e.Cliente, e.Nit, e.Actividad, e.AdminCorreo, e.GrupoMultinacional, e.Matriz, tipos, e.Vinculados, e.Ingresos, e.Patrimonio, e.IngresosConsolidados, 0, 0)
        {
            Control = e.Anio is null ? PtControl.Base : new(e.Encargo.Estado == PtEncargoEstado.Borrador ? PtCriterio.De(e.Anio) : PtCriterio.De(e.Encargo),
                e.Anio.TasaAlerta ?? PtControl.TasaAlertaBase, e.Anio.ToleranciaEeff ?? PtControl.ToleranciaBase)
            {
                SumaExigida = e.Anio.SumaExigida ?? false,
                ToleranciaSuma = e.Anio.ToleranciaSuma ?? 0,
            },
        };

        IQueryable<T> Q<T>(IQueryable<T> q) where T : class => rastrear ? q : q.AsNoTracking();
        var filas = await Q(db.PtFormularios.Where(f => f.EncargoId == encargoId)).ToListAsync(ct);
        var brechas = (await Q(db.PtBrechas.Where(b => b.Formulario!.EncargoId == encargoId && !b.IsDeleted)).ToListAsync(ct)).ToLookup(b => b.FormularioId);
        var formularios = PtFormCatalogo.Todos.Select(d =>
        {
            var f = new PtFormVivo(d, x0) { Fila = filas.FirstOrDefault(x => x.Clave == d.Clave) };
            if (f.Fila is not null) { f.BrechasFila.AddRange(brechas[f.Fila.Id]); }
            return f;
        }).ToList();
        var eventos = await db.PtCompuertaEventos.AsNoTracking().Where(v => v.EncargoId == encargoId && (v.Compuerta == PtCompuerta.ARR || v.Compuerta == PtCompuerta.AM)).OrderBy(v => v.Orden).ToListAsync(ct);
        return new PtInsumos
        {
            Contexto = x0,
            Formularios = formularios,
            Fijos = PtFormFijos.Lista(e.Anio?.FormulariosFijos),
            Obligaciones = obligaciones,
            Arr = eventos.Where(v => v.Compuerta == PtCompuerta.ARR).ToList(),
            Am = eventos.Where(v => v.Compuerta == PtCompuerta.AM).ToList(),
        };
    }
}
