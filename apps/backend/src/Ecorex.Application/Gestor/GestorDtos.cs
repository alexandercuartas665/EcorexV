using Ecorex.Domain.Enums;

namespace Ecorex.Application.Gestor;

/// <summary>
/// KPIs de cabecera del Gestor de Clientes (000740): embudo del pipeline y valor abierto.
/// </summary>
public sealed record GestorKpisDto(
    int ProspectosFiltrados,
    int Contactados,
    int CalificadosLead,
    int OportunidadesAbiertas,
    decimal ValorPipeline);

/// <summary>Prospecto capturado por scraping (pestana "Prospectos scrapeados").</summary>
public sealed record ProspectoDto(
    Guid Id,
    string Fuente,
    string NombreCompleto,
    string? Cargo,
    string? Empresa,
    string? Ciudad,
    string? Metrica,
    string? Badge,
    string? Telefono,
    string? Correo,
    Guid? TerceroId,
    bool Promovido,
    DateTimeOffset? FechaCaptura,
    string? ImagenUrl = null,
    string? OrigenUrl = null,
    // Amarre FUERTE (enriquecimiento Maps->LinkedIn): empresa-prospecto a la que pertenece esta persona.
    // Null = es una empresa (o un prospecto suelto). Sirve para anidar personas bajo su empresa en la Bolsa.
    Guid? EmpresaProspectoId = null,
    // Ficha Base: se muestran en el preview "Ver contacto" y se guardan al promover (BuildBaseFichaJson).
    // OrigenUrl (arriba) es la ficha del lugar en Maps (maps_url); SitioWeb es el sitio propio del negocio.
    string? Direccion = null,
    string? SitioWeb = null,
    string? FraseBusqueda = null,
    // Resumen del perfil (persona: headline/about; empresa: que hace). Va a la ficha Base como "perfil".
    string? Perfil = null,
    // Datos crudos del scraping (JSON). Incluye web_contacts { sitio, correos[], telefonos[] } del
    // enriquecimiento web (ETAPA 3), que la ficha muestra como "Correos/Telefonos del sitio".
    string? DataJson = null);

/// <summary>Columna/estado configurable de la Bolsa de contactos (kanban de terceros).</summary>
public sealed record BolsaColumnaDto(
    Guid Id,
    string Nombre,
    string Color,
    int SortOrder,
    bool EsCliente,
    int TerceroCount);

/// <summary>Tarjeta de un tercero dentro de la Bolsa (kanban por columna).</summary>
public sealed record BolsaTerceroDto(
    Guid TerceroId,
    Guid ColumnaId,
    string Nombre,
    string? Sub,
    string? Vendedor,
    int OportunidadesAbiertas,
    decimal Valor);

/// <summary>Oportunidad de negocio (kanban por etapa y panel de la ficha del cliente).
/// La etapa CONFIGURABLE (EstadoId/EstadoNombre/EstadoColor/EstadoTipo) es opcional durante la
/// transicion; cuando es null la UI cae al enum heredado <see cref="OportunidadEtapa"/> Etapa.</summary>
public sealed record OportunidadDto(
    Guid Id,
    Guid TerceroId,
    string TerceroNombre,
    string Nombre,
    OportunidadEtapa Etapa,
    decimal Valor,
    string? Responsable,
    int Probabilidad,
    DateTimeOffset? FechaCierre,
    string? Fuente,
    string? Descripcion,
    Guid? EstadoId = null,
    string? EstadoNombre = null,
    string? EstadoColor = null,
    OportunidadEstadoTipo? EstadoTipo = null);

/// <summary>Alta/edicion de una oportunidad.</summary>
public sealed record SaveOportunidadRequest(
    string Nombre,
    OportunidadEtapa Etapa = OportunidadEtapa.Nueva,
    decimal Valor = 0m,
    string? Responsable = null,
    int Probabilidad = 0,
    DateTimeOffset? FechaCierre = null,
    string? Fuente = null,
    string? Descripcion = null);

/// <summary>Cita / evento de la Agenda.</summary>
public sealed record CitaDto(
    Guid Id,
    Guid? TerceroId,
    string? TerceroNombre,
    Guid? OportunidadId,
    string Titulo,
    CitaTipo Tipo,
    DateTimeOffset Inicio,
    int DuracionMinutos,
    string? Nota,
    bool Completada);

/// <summary>Alta/edicion de una cita.</summary>
public sealed record SaveCitaRequest(
    Guid? TerceroId,
    Guid? OportunidadId,
    string Titulo,
    CitaTipo Tipo = CitaTipo.Reunion,
    DateTimeOffset Inicio = default,
    int DuracionMinutos = 0,
    string? Nota = null);

/// <summary>Criterio de un filtro dinamico (campo / operador / valor). <see cref="Conector"/> es como se
/// une con el criterio ANTERIOR: "Y" (AND) u "O" (OR). En el primer criterio se ignora (es el "DONDE").
/// Se evalua en cadena de izquierda a derecha (sin precedencia).</summary>
public sealed record FiltroCriterio(string Campo, string Operador, string Valor, string Conector = "Y");

/// <summary>
/// Filtro dinamico guardado: segmento con su conteo en vivo y el % de crecimiento
/// frente al snapshot del periodo anterior.
/// </summary>
public sealed record FiltroDto(
    Guid Id,
    string Nombre,
    string? Descripcion,
    string? Fuente,
    int Conteo,
    int ConteoAnterior,
    int Crecimiento,
    IReadOnlyList<FiltroCriterio> Criterios);

/// <summary>
/// Vista previa de un segmento SIN enviar nada (ADR-0214, MCP de marketing). <see cref="Conteo"/> es lo que muestra
/// el gestor (terceros + prospectos aun no promovidos); <see cref="AlcanceMotor"/> son SOLO los terceros no
/// inactivos que cumplen: a ellos les envia el motor de acciones. <see cref="Correos"/> = correos normalizados del
/// alcance (para cruzar bajas); <see cref="Muestra"/> = primeros contactos del alcance.
/// </summary>
public sealed record FiltroPreviewDto(
    int Conteo,
    int AlcanceMotor,
    int ProspectosSinPromover,
    int ConCorreo,
    int ConTelefonoValido,
    IReadOnlyList<string> Correos,
    IReadOnlyList<FiltroMiembroDto> Muestra);

/// <summary>Un contacto de la muestra de <see cref="FiltroPreviewDto"/>.</summary>
public sealed record FiltroMiembroDto(
    Guid Id, string Nombre, string? Empresa, string? Ciudad, string? Cargo, string? Correo, string? Telefono);

/// <summary>Alta/edicion de un filtro dinamico.</summary>
public sealed record SaveFiltroRequest(
    string Nombre,
    string? Descripcion,
    string? Fuente,
    IReadOnlyList<FiltroCriterio> Criterios);
