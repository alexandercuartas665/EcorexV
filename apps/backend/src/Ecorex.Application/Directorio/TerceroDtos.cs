using Ecorex.Domain.Enums;

namespace Ecorex.Application.Directorio;

/// <summary>
/// Fila del listado del Directorio General (modulo 000232). Solo aparecen empresas y
/// personas individuales (una persona asignada a una empresa se oculta y cuenta como
/// contacto de esa empresa).
/// </summary>
/// <param name="Filtrables">
/// Valores de los campos marcados "ofrecer como filtro" (ADR-0029), por FieldKey. Solo esos: el
/// listado no necesita cargar toda la ficha para filtrar. Vacio si el tenant no marco ninguno. Con
/// <see cref="TerceroListFilter.IncludeAllFields"/> trae TODOS los campos de ficha (grilla, ADR-0207).
/// </param>
public sealed record TerceroListItemDto(
    Guid Id,
    string Nombre,
    TerceroTipo Tipo,
    TerceroPerfil Perfiles,
    string Identificacion,
    string? Vendedor,
    TerceroEstado Estado,
    string? Ciudad,
    string? Sub,
    int ContadorContactos,
    bool EsEmpresa,
    bool EsPersona,
    IReadOnlyDictionary<string, string>? Filtrables = null,
    // Vendedor asignado desde el catalogo de asesores (000074). Null = sin asesor; en ese caso la UI
    // cae al texto libre legado de <see cref="Vendedor"/>.
    Guid? VendedorAsesorId = null,
    string? VendedorAsesorNombre = null,
    // Foto/logo del tercero (avatar circular; null = iniciales).
    string? ImagenUrl = null,
    // Empresa a la que esta vinculada una persona (sub-contacto). El motor Modular muestra estas personas
    // tambien a nivel raiz con un enlace a su organizacion (como el prototipo); en Clasico van null.
    Guid? EmpresaId = null,
    string? EmpresaNombre = null,
    // Datos de contacto para las columnas de la grilla (ADR-0207).
    string? Email = null,
    string? Telefono = null);

/// <summary>Detalle completo de un tercero: campos + fichas dinamicas + contactos.</summary>
public sealed record TerceroDetailDto(
    Guid Id,
    string Nombre,
    TerceroTipo Tipo,
    TerceroPerfil Perfiles,
    TerceroEstado Estado,
    string? Vendedor,
    string? Ciudad,
    TerceroIdTipo IdTipo,
    string? IdValor,
    string Identificacion,
    string? Sector,
    string? Cargo,
    string? Email,
    string? Telefono,
    Guid? EmpresaId,
    string? EmpresaNombre,
    bool EsEmpresa,
    bool EsPersona,
    string? FichasJson,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string?>> Fichas,
    IReadOnlyList<TerceroContactoDto> Contactos,
    Guid? VendedorAsesorId = null,
    string? VendedorAsesorNombre = null,
    // Foto/logo del tercero (avatar circular; null = iniciales).
    string? ImagenUrl = null);

/// <summary>Contacto embebido de una empresa.</summary>
public sealed record TerceroContactoDto(
    Guid Id,
    Guid TerceroId,
    string Nombre,
    string? Cargo,
    string? Email,
    string? Telefono,
    // true = es un Tercero tipo Persona vinculado a la empresa (EmpresaId): se edita con el modal
    // completo y su Id es el del tercero. false = contacto ligero heredado (entidad TerceroContacto).
    bool EsTercero = false);

/// <summary>Claves existentes del tenant para de-duplicar una importacion: numeros de documento
/// (IdValor) y nombres, ambos ya normalizados (trim + minusculas) por el servicio. La UI marca una
/// fila como duplicada si su documento (o, si no tiene, su nombre) ya esta aqui.</summary>
public sealed record TerceroDedupKeys(
    IReadOnlyCollection<string> Documentos,
    IReadOnlyCollection<string> Nombres);

/// <summary>Que paso con una fila del Excel de importacion de terceros.</summary>
public enum TerceroImportAccion
{
    Creado,
    Actualizado,
    SinCambios,
    Omitido,
    Fallido
}

/// <summary>Resultado de importar una fila (<see cref="ITerceroService.ImportRowAsync"/>).</summary>
public sealed record TerceroImportOutcome(TerceroImportAccion Accion, Guid? Id = null, string? Error = null);

/// <summary>Alta/edicion de un tercero.</summary>
public sealed record SaveTerceroRequest(
    string Nombre,
    TerceroTipo Tipo = TerceroTipo.Empresa,
    TerceroPerfil Perfiles = TerceroPerfil.Ninguno,
    TerceroEstado Estado = TerceroEstado.Activo,
    string? Vendedor = null,
    string? Ciudad = null,
    TerceroIdTipo IdTipo = TerceroIdTipo.Nit,
    string? IdValor = null,
    string? Sector = null,
    string? Cargo = null,
    string? Email = null,
    string? Telefono = null,
    Guid? EmpresaId = null,
    string? FichasJson = null,
    Guid? VendedorAsesorId = null,
    // Foto/logo del tercero (URL a wwwroot/uploads/terceros/{tenant}). Null = sin foto.
    string? ImagenUrl = null);

/// <summary>Alta/edicion de un contacto embebido de una empresa.</summary>
public sealed record SaveContactoRequest(
    string Nombre,
    string? Cargo = null,
    string? Email = null,
    string? Telefono = null);

/// <summary>Nota / gestion "Contacto cliente" de un tercero (timeline).</summary>
public sealed record TerceroNotaDto(
    Guid Id,
    Guid TerceroId,
    string Texto,
    string Accion,
    string? Categoria,
    string? Subcategoria,
    string? Autor,
    DateTimeOffset CreatedAt,
    Guid? ConceptoActividadId = null,
    string? ConceptoNombre = null,
    Guid? FormResponseId = null,
    decimal? Valor = null);

/// <summary>Alta de una nota / gestion del tercero.</summary>
public sealed record SaveNotaRequest(
    string Texto,
    string Accion = "Nota",
    string? Categoria = null,
    string? Subcategoria = null,
    string? Autor = null,
    Guid? ConceptoActividadId = null,
    Guid? FormResponseId = null,
    decimal? Valor = null);

/// <summary>KPIs de cabecera del modulo (como el prototipo).</summary>
public sealed record TerceroKpisDto(
    int Clientes,
    int Empresas,
    int Personas,
    int ContactosAsociados);

/// <summary>Tab por perfil de negocio del listado.</summary>
public enum TerceroTabTipo
{
    Todos = 0,
    Clientes,
    Proveedores,
    Empleados
}

/// <summary>Tab por naturaleza del listado (empresa vs persona individual).</summary>
public enum TerceroTabNaturaleza
{
    Todos = 0,
    Empresas,
    Contactos
}

/// <summary>Filtros del listado del Directorio General.</summary>
public sealed record TerceroListFilter(
    TerceroTabTipo Tipo = TerceroTabTipo.Todos,
    TerceroTabNaturaleza Naturaleza = TerceroTabNaturaleza.Todos,
    string? Busqueda = null,
    bool IncludeInactive = false,
    // Motor de directorio del que traer los terceros. Null = todos (comportamiento Clasico sin cambios);
    // el listado Modular pasa DirectoryEngine.Modular para ver solo sus registros.
    DirectoryEngine? Engine = null,
    // Incluir sub-contactos (personas con EmpresaId) como filas de nivel raiz. Clasico = false (los oculta);
    // el motor Modular = true, para mostrarlas con enlace a su organizacion, como el prototipo.
    bool IncludeSubContacts = false,
    // Grilla del Directorio (ADR-0207): trae en Filtrables los valores de TODOS los campos de ficha (no solo
    // los marcados "ofrecer como filtro") para mostrarlos como columnas, agrupar, filtrar y exportar.
    bool IncludeAllFields = false);
