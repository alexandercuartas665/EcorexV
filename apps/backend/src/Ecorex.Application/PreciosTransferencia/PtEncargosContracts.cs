using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

public sealed record PtObligacionDto(PtObligacion Obligacion, bool Exigida, bool Contratada, bool Presenta, PtObligacionEstado Estado,
    string Regla, string Motivo, string Cifra, string Fuente, DateOnly? Vence)
{
    public bool Aplica => Exigida || Contratada;
    /// <summary>RN-PT-17: se contrato sin que la ley lo exija.</summary>
    public bool SoloContratada => Contratada && !Exigida;
}

/// <summary>Fila de la grilla de encargos.</summary>
public sealed record PtEncargoRowDto(Guid Id, string Codigo, Guid ClienteId, string Cliente, string Nit, int AnioGravable, PtEncargoEstado Estado,
    IReadOnlyList<PtObligacionDto> Obligaciones, DateOnly? Vence, int? Ordinal, decimal Operaciones, int Vinculados, bool TieneJnc,
    decimal PatrimonioUvt, decimal IngresosUvt, string? Gerente, string? Socio)
{
    public bool Terminado => PtEncargoTextos.Terminado(Estado);
    /// <summary>Primer vencimiento entre las obligaciones del encargo.</summary>
    public DateOnly? PrimerVence => Obligaciones.Where(o => o.Aplica).Min(o => o.Vence);
    public required PtSemaforoDto Semaforo { get; init; }
    /// <summary>Un formulario se reabrio despues de aprobar el arranque: la etapa no cambia, pero la aprobacion ya no vale.</summary>
    public bool Reaprobar { get; init; }
}

public sealed record PtClienteRowDto(Guid Id, string Nombre, string Nit, string? Actividad, string? Ciudad, string? Contacto,
    IReadOnlyList<PtClienteEncargoDto> Encargos);

public sealed record PtClienteEncargoDto(Guid Id, string Codigo, int AnioGravable, PtEncargoEstado Estado, DateOnly? Vence, IReadOnlyList<PtObligacionDto> Obligaciones);

public sealed record PtDireccionDto(string Direccion, string Fuente);

public sealed record PtVinculadoDto(Guid Id, string Nombre, string Pais, int TipoVinculacion, string? TaxId, string? Ciudad, bool EsJnc,
    IReadOnlyList<PtDireccionDto> Direcciones, Guid? MismoTaxIdQue)
{
    /// <summary>Motivo y numero de la serie 444444001 de quien no tiene identificacion fiscal.</summary>
    public string? SinIdMotivo { get; init; }
    public int? SinIdNumero { get; init; }
    public PtPersona Persona { get; init; } = PtPersona.Juridica;
    public string? PrimerApellido { get; init; }
    public string? SegundoApellido { get; init; }
    public string? PrimerNombre { get; init; }
    public string? OtrosNombres { get; init; }
    /// <summary>RN-PT-32: cuantas direcciones distintas hay entre todas las fuentes.</summary>
    public int DireccionesDistintas => Direcciones.Select(d => d.Direccion.Trim().ToLowerInvariant()).Distinct().Count();
}

public sealed record PtOperacionDto(Guid Id, string Tipo, Guid VinculadoId, decimal Monto, decimal? Principal, decimal? Tasa, string? Metodo, string? Pli, bool? Deducible)
{
    /// <summary>Saldo del principal a 31 de diciembre (casilla 68).</summary>
    public decimal? Saldo { get; init; }
    /// <summary>Casilla 64, solo tipos 61 a 63: 1 credito, 2 debito.</summary>
    public int? Naturaleza { get; init; }
}

public enum PtProgramaEstado { Programada, Pausada, Disparada, Cumplida, PorRevisar, Omitida }

/// <summary>Paso del flujo de una tarea. <paramref name="Compuerta"/>: decide una persona.</summary>
public sealed record PtPasoDto(string Nombre, bool Compuerta, bool Actual, bool Hecho);

public sealed record PtProgramacionDto(Guid Id, PtObligacion Obligacion, int DiasAntes, Guid? ResponsableId, string? Responsable, bool Activa, DateOnly? Dispara,
    PtProgramaEstado Estado, Guid? TareaId, string? Tarea, DateOnly? LeTocaba, string? MotivoOmision, IReadOnlyList<PtPasoDto> Pasos);

/// <summary>Fila del Programador.</summary>
public sealed record PtProgramaRowDto(Guid EncargoId, long Version, string Codigo, string Cliente, string Nit, PtEncargoEstado EstadoEncargo, PtProgramacionDto Programacion, DateOnly? Vence);

public enum PtEventoTipo { Vencimiento, Cbc, Disparo, Aviso }

/// <summary>Evento del calendario. <paramref name="Listo"/>: ya se cumplio. <paramref name="Tarde"/>: paso su fecha sin cumplirse.</summary>
public sealed record PtEventoDto(DateOnly Fecha, PtEventoTipo Tipo, string Texto, Guid EncargoId, bool Listo, bool Tarde);

public enum PtAvisoEstado { Pendiente, Enviado, FechaPasada }

public sealed record PtAvisoDto(PtAvisoTipo Tipo, int Dias, string Nombre, DateOnly Fecha, PtAvisoEstado Estado, DateTimeOffset? EnviadoEn, Guid? TareaId, string? Tarea);

public sealed record PtLimiteDto(DateOnly? Anterior, DateOnly Nueva, string Motivo, string Por, DateTimeOffset Fecha);

/// <summary>Lo que muestra la ventana de activar.</summary>
public sealed record PtActivacionDto(string Codigo, int AnioGravable, string? Contacto, DateOnly? Vence, DateOnly Hoy, DateOnly Limite, string Porque, IReadOnlyList<string> Flujos);

public sealed record PtBitacoraDto(string Texto, string Por, PtRol? Rol, DateTimeOffset Fecha);

public sealed record PtPersonaDto(PtRol Rol, Guid? TenantUserId, string? Nombre)
{
    /// <summary>Quienes hicieron el trabajo de ese rol sin ser la persona asignada.</summary>
    public IReadOnlyList<string> Actuaron { get; init; } = [];
}

public sealed record PtEncargoFichaDto(Guid Id, long Version, string Codigo, string Cliente, string Nit, string? Ciudad, int AnioGravable, PtEncargoEstado Estado,
    decimal Patrimonio, decimal Ingresos, bool GrupoMultinacional, PtRolCbc RolCbc, decimal IngresosConsolidados, string? Matriz,
    PtReglas Reglas, IReadOnlyList<PtObligacionDto> Obligaciones, IReadOnlyList<PtTipoResultado> Tipos,
    IReadOnlyList<PtVinculadoDto> Vinculados, IReadOnlyList<PtOperacionDto> Operaciones,
    IReadOnlyList<PtProgramacionDto> Programaciones, IReadOnlyList<PtPersonaDto> Equipo, IReadOnlyList<PtBitacoraDto> Bitacora)
{
    public bool SoloLectura => PtEncargoTextos.SoloLectura(Estado);

    /// <summary>Obligaciones con un pedido de No aplica, decidido o por decidir (RN-PT-108).</summary>
    public IReadOnlyDictionary<PtObligacion, PtNoAplicaDto> NoAplica { get; init; } = new Dictionary<PtObligacion, PtNoAplicaDto>();
    /// <summary>Correcciones y requerimientos abiertos a partir de este encargo.</summary>
    public IReadOnlyList<PtDerivadoDto> Derivados { get; init; } = [];
    /// <summary>Suspendido o cancelado desde la ficha; null en los demas.</summary>
    public PtLateralDto? Lateral { get; init; }
    /// <summary>Requerimiento sin responder que congela el expediente.</summary>
    public PtDerivadoDto? Congela => Derivados.FirstOrDefault(d => d is { Tipo: PtDerivado.Requerimiento, Abierto: true });
    public PtDerivado? Derivado { get; init; }
    public PtObligacion? SoloObligacion { get; init; }
    public PtSituacion? Situacion { get; init; }
    public DateOnly? Notificado { get; init; }
    public DateOnly? Plazo { get; init; }
    public (Guid Id, string Codigo)? Origen { get; init; }

    public DateOnly? LimiteInsumos { get; init; }
    public DateTimeOffset? ActivadoEn { get; init; }
    public string? ActivadoPor { get; init; }
    public required PtSemaforoDto Semaforo { get; init; }
    /// <summary>Cambios de la fecha limite, del mas nuevo al mas viejo.</summary>
    public IReadOnlyList<PtLimiteDto> Limites { get; init; } = [];
    public IReadOnlyList<PtAvisoDto> Avisos { get; init; } = [];
    /// <summary>Validaciones de la matriz (V1, V2, V3 y reglas del 1125).</summary>
    public IReadOnlyList<PtMatAlerta> Alertas { get; init; } = [];
    /// <summary>Formularios del cliente que faltan por aceptar para que la sujecion quede en firme.</summary>
    public IReadOnlyList<PtForm> FaltaFirme { get; init; } = [];

    /// <summary>Por que el socio que mira no puede aprobar aun C-ARR; null si puede o si no es socio.</summary>
    public string? FaltaArr { get; init; }
    /// <summary>Se reabrio un formulario despues de aprobar C-ARR y el socio no la ha vuelto a aprobar.</summary>
    public bool Reaprobar { get; init; }

    /// <summary>Encargo cerrado cuyo calculo guardado ya no coincide con los parametros vigentes: que seria distinto hoy.</summary>
    public IReadOnlyList<string> CambiosTrasCierre { get; init; } = [];
    /// <summary>Opciones de sujecion con que se calcula este encargo.</summary>
    public PtCriterio Criterio { get; init; }
    /// <summary>Encargo activado con una opcion distinta de la del ano: que cambia y que efecto tendria. Vacio si no hay nada por aplicar.</summary>
    public IReadOnlyList<string> OpcionPorAplicar { get; init; } = [];
    public IReadOnlyList<string> Incompletos => Tipos.Where(t => t.Incompleta).Select(t => t.Tipo).ToList();
}

public sealed record PtNuevoVinculado(string Nombre, string Pais, int TipoVinculacion, string? TaxId, string? Ciudad = null);

/// <summary>Operacion del asistente; <paramref name="Vinculado"/> es la posicion en la lista de vinculados.</summary>
public sealed record PtNuevaOperacion(string Tipo, int Vinculado, decimal Monto, decimal? Principal = null, string? Metodo = null, string? Pli = null);

public sealed record PtNuevaProgramacion(PtObligacion Obligacion, int DiasAntes, Guid? ResponsableId, bool Activa);

public sealed record PtNuevoEncargo(Guid? ClienteId, string Nombre, string Nit, string Dv, string? Actividad, string? Ciudad, string? AdminNombre, string? AdminCorreo,
    int AnioGravable, bool GrupoMultinacional, PtRolCbc RolCbc, decimal IngresosConsolidados, string? Matriz, decimal Patrimonio, decimal Ingresos,
    IReadOnlyList<PtNuevoVinculado> Vinculados, IReadOnlyList<PtNuevaOperacion> Operaciones, IReadOnlyList<PtObligacion> Contratadas,
    IReadOnlyList<PtNuevaProgramacion> Programaciones);

public sealed record PtCrearResult(bool Ok, string Mensaje, Guid? EncargoId = null, string? Codigo = null);

/// <summary>Textos y listas del encargo que comparten servicio y pantalla.</summary>
public static class PtEncargoTextos
{
    public static readonly IReadOnlyDictionary<int, string> Vinculaciones = new Dictionary<int, string>
    {
        [1] = "Subordinada (filial)",
        [2] = "Sucursal",
        [3] = "Agencia",
        [4] = "Establecimiento permanente",
        [5] = "Otra vinculaci\u00f3n econ\u00f3mica",
        [6] = "Vinculado en zona franca",
        [7] = "Operaci\u00f3n con JNC (sin vinculaci\u00f3n)",
        [8] = "R\u00e9gimen tributario preferencial",
    };

    /// <summary>Paises de uso frecuente; la pantalla agrega los de la lista JNC del ano y los que ya tenga el encargo.</summary>
    public static readonly IReadOnlyList<string> Paises =
    [
        "Alemania", "Brasil", "Canad\u00e1", "Chile", "China", "Colombia (zona franca)", "Costa Rica", "Ecuador", "Espa\u00f1a", "Estados Unidos",
        "Francia", "Hong Kong", "India", "Irlanda", "Italia", "Jap\u00f3n", "Luxemburgo", "Mauricio", "M\u00e9xico", "Pa\u00edses Bajos",
        "Panam\u00e1", "Per\u00fa", "Portugal", "Reino Unido", "Singapur", "Suecia", "Suiza", "Uruguay",
    ];

    public static readonly IReadOnlyDictionary<string, string> Metodos = new Dictionary<string, string>
    {
        ["PC"] = "Precio comparable no controlado",
        ["PR"] = "Precio de reventa",
        ["CA"] = "Costo adicionado",
        ["PU"] = "Partici\u00f3n de utilidades",
        ["TU"] = "M\u00e1rgenes transaccionales de utilidad de operaci\u00f3n",
    };

    public static readonly IReadOnlyDictionary<string, string> Indicadores = new Dictionary<string, string>
    {
        ["MB"] = "Margen bruto sobre ventas",
        ["MB2"] = "Margen bruto sobre costo de ventas",
        ["MO"] = "Margen operacional",
        ["MCG"] = "Margen sobre costos y gastos totales",
        ["ROA"] = "Rendimiento sobre activos",
        ["Otros"] = "Otro indicador",
    };

    public static string Estado(PtEncargoEstado e) => e switch
    {
        PtEncargoEstado.EnRecoleccion => "En recolecci\u00f3n",
        PtEncargoEstado.EnValidacion => "En validaci\u00f3n",
        PtEncargoEstado.ArranqueAprobado => "Arranque aprobado",
        PtEncargoEstado.EnElaboracion => "En elaboraci\u00f3n",
        PtEncargoEstado.EnRevisionCalidad => "En revisi\u00f3n de calidad",
        PtEncargoEstado.EmisionAprobada => "Emisi\u00f3n aprobada",
        _ => e.ToString(),
    };

    /// <summary>Sirve para cualquier estado: "esta emision aprobada" no se lee bien.</summary>
    public static string Actual(PtEncargoEstado e) => $"Estado actual: {Estado(e)}";

    public static string RolCbc(PtRolCbc r) => r switch
    {
        PtRolCbc.MatrizResidente => "Matriz \u00faltima residente en Colombia (num. 1)",
        PtRolCbc.SustitutaDesignada => "Designada como sustituta por la matriz extranjera (num. 2)",
        PtRolCbc.FallaSistemica => "Matriz extranjera no obligada, sin intercambio o con incumplimiento sist\u00e9mico (num. 3)",
        _ => "Integrante del grupo: otra entidad presenta, esta notifica",
    };

    public static string Tipo(string codigo) => $"{codigo} {PtSujecion.Tipo(codigo)?.Nombre}".Trim();

    public static string NitConDv(string nit)
    {
        var s = nit;
        for (var i = s.Length - 3; i > 0; i -= 3) { s = s.Insert(i, "."); }
        return $"{s}-{PtCalendario.DigitoVerificacion(nit)}";
    }

    /// <summary>La obligacion ya se presento, se notifico o se corrigio.</summary>
    public static bool Lista(PtObligacionEstado e) => e is PtObligacionEstado.Presentada or PtObligacionEstado.Notificada or PtObligacionEstado.Corregida;
    public static bool Terminado(PtEncargoEstado e) => e is PtEncargoEstado.Entregado or PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado or PtEncargoEstado.Cancelado;

    public static bool SoloLectura(PtEncargoEstado e) => e is PtEncargoEstado.Entregado or PtEncargoEstado.Cerrado or PtEncargoEstado.Archivado
        or PtEncargoEstado.Suspendido or PtEncargoEstado.Cancelado;
}
