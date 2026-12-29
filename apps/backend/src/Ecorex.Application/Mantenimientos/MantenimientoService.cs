using System.Globalization;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Equipos y hoja de vida del modulo de Mantenimientos (ADR-0225): grilla con columnas dinamicas, ficha tecnica
/// (valores EAV y filas de tablas), historial de intervenciones. Tenant-scoped por el filtro global; borrado logico;
/// concurrencia optimista en el equipo; las altas de varias tablas van en transaccion.
/// </summary>
public interface IMantenimientoService
{
    Task<IReadOnlyList<MttoGridCampoDto>> GridCamposAsync(CancellationToken ct = default);
    Task<IReadOnlyList<MttoEquipoRowDto>> ListEquiposAsync(CancellationToken ct = default);
    Task<MttoEquipoDetalleDto?> GetEquipoAsync(Guid equipoId, CancellationToken ct = default);

    Task<MttoResult> CrearEquipoAsync(CrearEquipoRequest req, CancellationToken ct = default);
    Task<MttoResult> ActualizarEquipoAsync(ActualizarEquipoRequest req, CancellationToken ct = default);
    /// <summary>Reemplaza las filas de una seccion de tabla del equipo.</summary>
    Task<MttoResult> GuardarFilasAsync(Guid equipoId, Guid bloqueId, IReadOnlyList<IReadOnlyDictionary<string, string?>> filas, CancellationToken ct = default);
    Task<MttoResult> CambiarEstadoAsync(Guid equipoId, MttoEquipoEstado estado, CancellationToken ct = default);
    Task<MttoResult> MarcarColorAsync(Guid equipoId, string? color, CancellationToken ct = default);
    /// <summary>Ilustracion animada y tono propios del equipo; null en ambos = vuelve a la de su tipo.</summary>
    Task<MttoResult> CambiarIlustracionAsync(Guid equipoId, string? ilustracion, string? tono, CancellationToken ct = default);
    Task<MttoResult> DuplicarAsync(Guid equipoId, CancellationToken ct = default);
    Task<MttoResult> EliminarEquipoAsync(Guid equipoId, CancellationToken ct = default);

    Task<MttoResult> RegistrarIntervencionAsync(RegistrarIntervencionRequest req, CancellationToken ct = default);
    Task<MttoResult> EliminarIntervencionAsync(Guid intervencionId, CancellationToken ct = default);

    /// <summary>Clientes del Directorio para el asistente (busqueda por nombre o identificacion).</summary>
    Task<IReadOnlyList<MttoOpcionDto>> BuscarClientesAsync(string? texto, int max = 30, CancellationToken ct = default);
    Task<IReadOnlyList<MttoOpcionDto>> ListUsuariosAsync(CancellationToken ct = default);
    /// <summary>Nombre del tenant (duenio de los equipos propios).</summary>
    Task<string> NombreEmpresaAsync(CancellationToken ct = default);

    /// <summary>Plantilla .xlsx para importar equipos de un tipo (datos generales + campos de su ficha).</summary>
    Task<byte[]> PlantillaImportacionAsync(Guid tipoId, CancellationToken ct = default);
    /// <summary>Valida el Excel fila por fila; con <paramref name="aplicar"/> crea las filas validas en una transaccion.</summary>
    Task<MttoImportResultDto> ImportarEquiposAsync(Guid tipoId, Stream archivo, bool aplicar, CancellationToken ct = default);
}

public sealed partial class MantenimientoService : IMantenimientoService
{
    private const int MaxFilas = 500;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _clock;

    public MantenimientoService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
    }

    // ============================================== Lectura ==============================================

    public async Task<IReadOnlyList<MttoGridCampoDto>> GridCamposAsync(CancellationToken ct = default)
    {
        var (campos, bloques) = await GridCamposInternoAsync(ct);
        return campos.Select(c => new MttoGridCampoDto(c.Id, c.Label, c.Type, c.Unidad, c.ShowInFilter,
            bloques.GetValueOrDefault(c.BloqueId) ?? string.Empty, c.Options)).ToList();
    }

    public async Task<IReadOnlyList<MttoEquipoRowDto>> ListEquiposAsync(CancellationToken ct = default)
    {
        var equipos = await _db.MttoEquipos.AsNoTracking().OrderBy(e => e.Codigo).ToListAsync(ct);
        if (equipos.Count == 0) { return Array.Empty<MttoEquipoRowDto>(); }
        var ctx = await RowContextAsync(ct);

        // Valores de las columnas dinamicas (+ los campos de sus bloques, por si un calculado los referencia).
        var (gridCampos, _) = await GridCamposInternoAsync(ct);
        var bloquesGrid = gridCampos.Select(c => c.BloqueId).Distinct().ToList();
        var camposBloques = await _db.MttoCampos.AsNoTracking().Where(c => bloquesGrid.Contains(c.BloqueId))
            .OrderBy(c => c.Orden).ToListAsync(ct);
        var campoDtos = camposBloques.Select(MttoCampos.ToDto).ToList();
        var campoIds = campoDtos.Select(c => c.Id).ToList();
        var valores = await _db.MttoEquipoValores.AsNoTracking().Where(v => campoIds.Contains(v.CampoId))
            .Select(v => new { v.EquipoId, v.CampoId, v.Value }).ToListAsync(ct);
        var porEquipo = valores.GroupBy(v => v.EquipoId)
            .ToDictionary(g => g.Key, g => (IReadOnlyDictionary<Guid, string?>)g.ToDictionary(v => v.CampoId, v => v.Value));
        var gridIds = gridCampos.Select(c => c.Id).ToHashSet();
        var hayCalculados = campoDtos.Any(c => c.Type == "Calculated" && gridIds.Contains(c.Id));
        var vacio = new Dictionary<Guid, string?>();

        return equipos.Select(e =>
        {
            IReadOnlyDictionary<Guid, string?> vals = porEquipo.GetValueOrDefault(e.Id) ?? vacio;
            if (hayCalculados) { vals = MttoCampos.ConCalculados(campoDtos, vals); }
            var soloGrid = vals.Where(kv => gridIds.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
            return ToRow(e, ctx, soloGrid);
        }).ToList();
    }

    public async Task<MttoEquipoDetalleDto?> GetEquipoAsync(Guid equipoId, CancellationToken ct = default)
    {
        var e = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == equipoId, ct);
        if (e is null) { return null; }
        var ctx = await RowContextAsync(ct, e.Id);
        var tipo = await _db.MttoTiposEquipo.AsNoTracking().IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Id == e.TipoEquipoId && t.TenantId == e.TenantId, ct);

        var estructura = await EstructuraAsync(e.TipoEquipoId, ct);
        var bloqueIds = estructura.Select(s => s.Bloque.Id).ToList();
        var todosCampos = estructura.SelectMany(s => s.Campos).ToList();
        var campoIds = todosCampos.Select(c => c.Id).ToList();
        var valores = await _db.MttoEquipoValores.AsNoTracking().Where(v => v.EquipoId == equipoId && campoIds.Contains(v.CampoId))
            .ToDictionaryAsync(v => v.CampoId, v => v.Value, ct);
        var conCalc = MttoCampos.ConCalculados(todosCampos.Where(c => estructura.First(s => s.Bloque.Id == c.BloqueId).Bloque.Kind == MttoBloqueKind.Campos).ToList(), valores);
        var filas = await _db.MttoEquipoFilas.AsNoTracking().Where(f => f.EquipoId == equipoId && bloqueIds.Contains(f.BloqueId))
            .OrderBy(f => f.Orden).ToListAsync(ct);

        var secciones = estructura.Select(s => new MttoFichaSeccionDto(
            s.Bloque.Id, s.SeccionId, s.Bloque.Nombre, s.Bloque.Kind, s.Bloque.Ambito, s.Campos,
            s.Bloque.Kind == MttoBloqueKind.Campos
                ? s.Campos.ToDictionary(c => c.Id, c => conCalc.GetValueOrDefault(c.Id))
                : new Dictionary<Guid, string?>(),
            s.Bloque.Kind == MttoBloqueKind.Tabla
                ? filas.Where(f => f.BloqueId == s.Bloque.Id).Select(f => new MttoFilaDto(f.Id, f.Orden, CeldasFromJson(f.ValoresJson))).ToList()
                : new List<MttoFilaDto>())).ToList();

        var intervenciones = await _db.MttoIntervenciones.AsNoTracking().Where(i => i.EquipoId == equipoId)
            .OrderByDescending(i => i.Fecha).ThenByDescending(i => i.CreatedAt).ToListAsync(ct);
        var gridIds = (await GridCamposInternoAsync(ct)).Campos.Select(c => c.Id).ToHashSet();

        return new MttoEquipoDetalleDto(
            ToRow(e, ctx, conCalc.Where(kv => gridIds.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)),
            e.Version,
            e.Notas,
            MantenimientoConfigService.MarcasFromJson(tipo?.MarcasJson),
            secciones,
            intervenciones.Select(i => new MttoIntervencionDto(i.Id, i.Fecha, i.Tipo, i.Titulo, i.Descripcion, i.TecnicoTenantUserId,
                i.TecnicoNombre ?? (i.TecnicoTenantUserId is Guid t ? ctx.Usuarios.GetValueOrDefault(t) : null),
                i.Costo, i.Horas, i.TaskNumber)).ToList());
    }

    // ============================================== Escritura ==============================================

    public async Task<MttoResult> CrearEquipoAsync(CrearEquipoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var datos = await ValidarDatosAsync(req.Datos, ct);
        if (datos.Error is not null) { return MttoResult.Mal(datos.Error); }

        var estructura = await EstructuraAsync(req.Datos.TipoId, ct);
        var valores = NormalizarValores(estructura, req.Valores, exigirObligatorios: true, out var errorValores);
        if (errorValores is not null) { return MttoResult.Mal(errorValores); }

        // Filas validadas ANTES de agregar nada al contexto (un rechazo no debe quedar rastreado).
        var filasOk = new List<(Guid BloqueId, List<Dictionary<string, string?>> Filas)>();
        foreach (var (bloqueId, filas) in req.Filas ?? new Dictionary<Guid, IReadOnlyList<IReadOnlyDictionary<string, string?>>>())
        {
            var seccion = estructura.FirstOrDefault(s => s.Bloque.Id == bloqueId && s.Bloque.Kind == MttoBloqueKind.Tabla);
            if (seccion is null) { continue; }
            var (normalizadas, error) = NormalizarFilas(seccion.Campos, filas);
            if (error is not null) { return MttoResult.Mal(error); }
            filasOk.Add((bloqueId, normalizadas));
        }

        await using var tx = await _db.BeginTransactionAsync(ct);
        var equipo = new MttoEquipo { TenantId = tenantId, Codigo = await SiguienteCodigoAsync(tenantId, ct) };
        Aplicar(equipo, req.Datos, datos.Nombre!);
        _db.MttoEquipos.Add(equipo);
        foreach (var (campoId, value) in valores.Where(kv => kv.Value is not null))
        {
            _db.MttoEquipoValores.Add(new MttoEquipoValor { TenantId = tenantId, EquipoId = equipo.Id, CampoId = campoId, Value = value });
        }
        foreach (var (bloqueId, normalizadas) in filasOk)
        {
            var orden = 0;
            foreach (var celdas in normalizadas)
            {
                _db.MttoEquipoFilas.Add(new MttoEquipoFila
                {
                    TenantId = tenantId,
                    EquipoId = equipo.Id,
                    BloqueId = bloqueId,
                    Orden = ++orden,
                    ValoresJson = JsonSerializer.Serialize(celdas)
                });
            }
        }
        if (req.Datos.FechaInstalacion is DateOnly fi)
        {
            _db.MttoIntervenciones.Add(new MttoIntervencion
            {
                TenantId = tenantId,
                EquipoId = equipo.Id,
                Fecha = fi,
                Tipo = MttoIntervencionTipo.Instalacion,
                Titulo = "Instalacion y puesta en marcha"
            });
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(equipo.Id, equipo.Codigo);
    }

    public async Task<MttoResult> ActualizarEquipoAsync(ActualizarEquipoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == req.Id, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        if (equipo.Version != req.Version) { return MttoResult.Mal("Otra persona modific\u00f3 este equipo. Recarga la hoja de vida e intenta de nuevo."); }
        var datos = await ValidarDatosAsync(req.Datos, ct);
        if (datos.Error is not null) { return MttoResult.Mal(datos.Error); }

        var estructura = await EstructuraAsync(req.Datos.TipoId, ct);
        var valores = NormalizarValores(estructura, req.Valores, exigirObligatorios: req.Valores is not null, out var errorValores);
        if (errorValores is not null) { return MttoResult.Mal(errorValores); }

        await using var tx = await _db.BeginTransactionAsync(ct);
        Aplicar(equipo, req.Datos, datos.Nombre!);
        if (req.Valores is not null)
        {
            var ids = valores.Keys.ToList();
            var existentes = await _db.MttoEquipoValores.Where(v => v.EquipoId == equipo.Id && ids.Contains(v.CampoId)).ToListAsync(ct);
            foreach (var (campoId, value) in valores)
            {
                var actual = existentes.FirstOrDefault(v => v.CampoId == campoId);
                if (value is null)
                {
                    if (actual is not null) { _db.MttoEquipoValores.Remove(actual); }
                }
                else if (actual is null)
                {
                    _db.MttoEquipoValores.Add(new MttoEquipoValor { TenantId = tenantId, EquipoId = equipo.Id, CampoId = campoId, Value = value });
                }
                else
                {
                    actual.Value = value;
                }
            }
            // El interceptor solo sube la Version si cambia la fila del equipo: se toca para que los valores tambien cuenten.
            equipo.UpdatedAt = _clock.GetUtcNow();
        }
        try
        {
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MttoResult.Mal("Otra persona modific\u00f3 este equipo. Recarga la hoja de vida e intenta de nuevo.");
        }
        return MttoResult.Bien(equipo.Id, equipo.Codigo);
    }

    public async Task<MttoResult> GuardarFilasAsync(Guid equipoId, Guid bloqueId, IReadOnlyList<IReadOnlyDictionary<string, string?>> filas, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var equipo = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        var estructura = await EstructuraAsync(equipo.TipoEquipoId, ct);
        var seccion = estructura.FirstOrDefault(s => s.Bloque.Id == bloqueId && s.Bloque.Kind == MttoBloqueKind.Tabla);
        if (seccion is null) { return MttoResult.Mal("La tabla no pertenece a la estructura del equipo."); }
        var (normalizadas, error) = NormalizarFilas(seccion.Campos, filas);
        if (error is not null) { return MttoResult.Mal(error); }

        await using var tx = await _db.BeginTransactionAsync(ct);
        var actuales = await _db.MttoEquipoFilas.Where(f => f.EquipoId == equipoId && f.BloqueId == bloqueId).ToListAsync(ct);
        _db.MttoEquipoFilas.RemoveRange(actuales);
        var orden = 0;
        foreach (var celdas in normalizadas)
        {
            _db.MttoEquipoFilas.Add(new MttoEquipoFila
            {
                TenantId = tenantId,
                EquipoId = equipoId,
                BloqueId = bloqueId,
                Orden = ++orden,
                ValoresJson = JsonSerializer.Serialize(celdas)
            });
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(equipoId);
    }

    public async Task<MttoResult> CambiarEstadoAsync(Guid equipoId, MttoEquipoEstado estado, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(estado)) { return MttoResult.Mal("Estado inv\u00e1lido."); }
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        equipo.Estado = estado;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(equipoId);
    }

    public async Task<MttoResult> MarcarColorAsync(Guid equipoId, string? color, CancellationToken ct = default)
    {
        var c = string.IsNullOrWhiteSpace(color) ? null : color.Trim().ToLowerInvariant();
        if (c is not null && !MttoCampos.Colores.Contains(c)) { return MttoResult.Mal("Color inv\u00e1lido."); }
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        equipo.MarcaColor = c;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(equipoId);
    }

    public async Task<MttoResult> CambiarIlustracionAsync(Guid equipoId, string? ilustracion, string? tono, CancellationToken ct = default)
    {
        var ill = string.IsNullOrWhiteSpace(ilustracion) ? null : ilustracion.Trim().ToLowerInvariant();
        var ton = string.IsNullOrWhiteSpace(tono) ? null : tono.Trim().ToLowerInvariant();
        if (ill is not null && !MttoCampos.Ilustraciones.Contains(ill)) { return MttoResult.Mal("Ilustraci\u00f3n inv\u00e1lida."); }
        if (ton is not null && !MttoCampos.Tonos.Contains(ton)) { return MttoResult.Mal("Color inv\u00e1lido."); }
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        equipo.Ilustracion = ill;
        equipo.Tono = ton;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(equipoId);
    }

    public async Task<MttoResult> DuplicarAsync(Guid equipoId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var origen = await _db.MttoEquipos.AsNoTracking().FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (origen is null) { return MttoResult.Mal("Equipo no encontrado."); }
        var valores = await _db.MttoEquipoValores.AsNoTracking().Where(v => v.EquipoId == equipoId).ToListAsync(ct);
        var filas = await _db.MttoEquipoFilas.AsNoTracking().Where(f => f.EquipoId == equipoId).ToListAsync(ct);

        await using var tx = await _db.BeginTransactionAsync(ct);
        var copia = new MttoEquipo
        {
            TenantId = tenantId,
            Codigo = await SiguienteCodigoAsync(tenantId, ct),
            Nombre = Recortar(origen.Nombre + " (copia)", 200),
            TipoEquipoId = origen.TipoEquipoId,
            ClienteId = origen.ClienteId,
            Sede = origen.Sede,
            Ubicacion = origen.Ubicacion,
            Marca = origen.Marca,
            Modelo = origen.Modelo,
            Serial = null, // el serial identifica a un equipo fisico: no se copia
            Estado = MttoEquipoEstado.Operativo,
            Criticidad = origen.Criticidad,
            ResponsableTenantUserId = origen.ResponsableTenantUserId,
            Notas = origen.Notas,
            Ilustracion = origen.Ilustracion,
            Tono = origen.Tono
        };
        _db.MttoEquipos.Add(copia);
        foreach (var v in valores)
        {
            _db.MttoEquipoValores.Add(new MttoEquipoValor { TenantId = tenantId, EquipoId = copia.Id, CampoId = v.CampoId, Value = v.Value });
        }
        foreach (var f in filas)
        {
            _db.MttoEquipoFilas.Add(new MttoEquipoFila { TenantId = tenantId, EquipoId = copia.Id, BloqueId = f.BloqueId, Orden = f.Orden, ValoresJson = f.ValoresJson });
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(copia.Id, copia.Codigo);
    }

    public async Task<MttoResult> EliminarEquipoAsync(Guid equipoId, CancellationToken ct = default)
    {
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == equipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        equipo.IsDeleted = true;
        equipo.DeletedAt = _clock.GetUtcNow();
        equipo.DeletedByTenantUserId = await TenantUserIdAsync(ct);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(equipoId);
    }

    public async Task<MttoResult> RegistrarIntervencionAsync(RegistrarIntervencionRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var titulo = Clip(req.Titulo, 200);
        if (titulo is null) { return MttoResult.Mal("La intervenci\u00f3n necesita un t\u00edtulo."); }
        if (!Enum.IsDefined(req.Tipo)) { return MttoResult.Mal("Tipo de intervenci\u00f3n inv\u00e1lido."); }
        if (req.Costo is < 0 || req.Horas is < 0) { return MttoResult.Mal("Costo y horas no pueden ser negativos."); }
        var hoy = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        if (req.Fecha > hoy.AddDays(1)) { return MttoResult.Mal("La fecha de la intervenci\u00f3n no puede estar en el futuro."); }
        var equipo = await _db.MttoEquipos.FirstOrDefaultAsync(e => e.Id == req.EquipoId, ct);
        if (equipo is null) { return MttoResult.Mal("Equipo no encontrado."); }
        string? tecnico = null;
        if (req.TecnicoId is Guid tid)
        {
            var u = await _db.TenantUsers.AsNoTracking().Where(x => x.Id == tid)
                .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null }).FirstOrDefaultAsync(ct);
            if (u is null) { return MttoResult.Mal("T\u00e9cnico no encontrado."); }
            tecnico = string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre;
        }

        await using var tx = await _db.BeginTransactionAsync(ct);
        var i = new MttoIntervencion
        {
            TenantId = tenantId,
            EquipoId = equipo.Id,
            Fecha = req.Fecha,
            Tipo = req.Tipo,
            Titulo = titulo,
            Descripcion = Clip(req.Descripcion, 2000),
            TecnicoTenantUserId = req.TecnicoId,
            TecnicoNombre = tecnico is null ? null : Recortar(tecnico, 150),
            Costo = req.Costo,
            Horas = req.Horas,
            TaskNumber = Clip(req.TaskNumber, 20)
        };
        _db.MttoIntervenciones.Add(i);
        if (req.NuevoEstado is MttoEquipoEstado nuevo && Enum.IsDefined(nuevo)) { equipo.Estado = nuevo; }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(i.Id);
    }

    public async Task<MttoResult> EliminarIntervencionAsync(Guid intervencionId, CancellationToken ct = default)
    {
        var i = await _db.MttoIntervenciones.FirstOrDefaultAsync(x => x.Id == intervencionId, ct);
        if (i is null) { return MttoResult.Mal("Intervenci\u00f3n no encontrada."); }
        i.IsDeleted = true;
        i.DeletedAt = _clock.GetUtcNow();
        i.DeletedByTenantUserId = await TenantUserIdAsync(ct);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(intervencionId);
    }

    // ============================================== Opciones ==============================================

    public async Task<IReadOnlyList<MttoOpcionDto>> BuscarClientesAsync(string? texto, int max = 30, CancellationToken ct = default)
    {
        var q = _db.Terceros.AsNoTracking().Where(t => t.Estado == TerceroEstado.Activo);
        var s = texto?.Trim();
        if (!string.IsNullOrEmpty(s))
        {
            var like = $"%{s}%";
            q = q.Where(t => EF.Functions.Like(t.Nombre, like) || (t.IdValor != null && EF.Functions.Like(t.IdValor, like)));
        }
        // Primero los que ya tienen equipos, luego los marcados como cliente, luego el resto.
        var conEquipos = _db.MttoEquipos.Where(e => e.ClienteId != null).Select(e => e.ClienteId!.Value);
        var filas = await q
            .OrderByDescending(t => conEquipos.Contains(t.Id))
            .ThenByDescending(t => (t.Perfiles & TerceroPerfil.Cliente) == TerceroPerfil.Cliente)
            .ThenBy(t => t.Nombre)
            .Take(Math.Clamp(max, 1, 100))
            .Select(t => new { t.Id, t.Nombre, t.IdValor, t.Ciudad })
            .ToListAsync(ct);
        return filas.Select(t => new MttoOpcionDto(t.Id, t.Nombre,
            string.Join(" - ", new[] { t.IdValor, t.Ciudad }.Where(x => !string.IsNullOrWhiteSpace(x))))).ToList();
    }

    public async Task<IReadOnlyList<MttoOpcionDto>> ListUsuariosAsync(CancellationToken ct = default)
    {
        var usuarios = await _db.TenantUsers.AsNoTracking()
            .Where(u => u.Status == PlatformUserStatus.Active && u.ExternalPortal == null)
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
            .ToListAsync(ct);
        return usuarios.Select(u => new MttoOpcionDto(u.Id, string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre!, u.Email))
            .OrderBy(u => u.Nombre, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<string> NombreEmpresaAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return "Propio"; }
        return await _db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.Name).FirstOrDefaultAsync(ct) ?? "Propio";
    }

    // ============================================== Internos ==============================================

    private sealed record SeccionEstructura(Guid? SeccionId, MttoBloque Bloque, IReadOnlyList<MttoCampoDto> Campos);

    private sealed record RowContext(
        string Empresa,
        IReadOnlyDictionary<Guid, MttoTipoEquipo> Tipos,
        IReadOnlyDictionary<Guid, string> Clientes,
        IReadOnlyDictionary<Guid, string> Usuarios,
        IReadOnlyDictionary<Guid, (DateOnly Ultima, int N, decimal Costo)> Historial,
        IReadOnlyDictionary<Guid, DateOnly> Proximos);

    /// <summary>Secciones del tipo en orden + el bloque de la grilla al final (aplica a todos los equipos).</summary>
    private async Task<IReadOnlyList<SeccionEstructura>> EstructuraAsync(Guid tipoId, CancellationToken ct)
    {
        var secciones = await _db.MttoTipoSecciones.AsNoTracking().Where(s => s.TipoEquipoId == tipoId)
            .OrderBy(s => s.Orden).ToListAsync(ct);
        var ids = secciones.Select(s => s.BloqueId).ToList();
        var grilla = await _db.MttoBloques.AsNoTracking().FirstOrDefaultAsync(b => b.Ambito == MttoBloqueAmbito.Grilla, ct);
        if (grilla is not null) { ids.Add(grilla.Id); }
        var bloques = await _db.MttoBloques.AsNoTracking().Where(b => ids.Contains(b.Id)).ToDictionaryAsync(b => b.Id, ct);
        var campos = await _db.MttoCampos.AsNoTracking().Where(c => ids.Contains(c.BloqueId)).OrderBy(c => c.Orden).ToListAsync(ct);
        var porBloque = campos.GroupBy(c => c.BloqueId).ToDictionary(g => g.Key, g => (IReadOnlyList<MttoCampoDto>)g.Select(MttoCampos.ToDto).ToList());

        var result = secciones.Where(s => bloques.ContainsKey(s.BloqueId))
            .Select(s => new SeccionEstructura(s.Id, bloques[s.BloqueId], porBloque.GetValueOrDefault(s.BloqueId) ?? Array.Empty<MttoCampoDto>()))
            .ToList();
        if (grilla is not null && porBloque.TryGetValue(grilla.Id, out var cg) && cg.Count > 0)
        {
            result.Add(new SeccionEstructura(null, grilla, cg));
        }
        return result;
    }

    private async Task<(IReadOnlyList<MttoCampoDto> Campos, IReadOnlyDictionary<Guid, string> Bloques)> GridCamposInternoAsync(CancellationToken ct)
    {
        var bloquesEnUso = _db.MttoTipoSecciones.Select(s => s.BloqueId);
        var bloques = await _db.MttoBloques.AsNoTracking()
            .Where(b => b.Kind == MttoBloqueKind.Campos && (b.Ambito == MttoBloqueAmbito.Grilla || bloquesEnUso.Contains(b.Id)))
            .Select(b => new { b.Id, b.Nombre, b.Ambito }).ToListAsync(ct);
        var ids = bloques.Select(b => b.Id).ToList();
        var campos = await _db.MttoCampos.AsNoTracking().Where(c => ids.Contains(c.BloqueId) && c.ShowInGrid)
            .ToListAsync(ct);
        var orden = bloques.OrderBy(b => b.Ambito == MttoBloqueAmbito.Grilla ? 0 : 1).ThenBy(b => b.Nombre)
            .Select((b, i) => (b.Id, i)).ToDictionary(x => x.Id, x => x.i);
        var lista = campos.OrderBy(c => orden[c.BloqueId]).ThenBy(c => c.Orden).Select(MttoCampos.ToDto).ToList();
        return (lista, bloques.ToDictionary(b => b.Id, b => b.Nombre));
    }

    private async Task<RowContext> RowContextAsync(CancellationToken ct, Guid? soloEquipo = null)
    {
        var empresa = await NombreEmpresaAsync(ct);
        var tipos = await _db.MttoTiposEquipo.AsNoTracking().IgnoreQueryFilters()
            .Where(t => t.TenantId == _tenant.TenantId).ToDictionaryAsync(t => t.Id, ct);
        var clienteIds = soloEquipo is Guid id
            ? _db.MttoEquipos.Where(e => e.Id == id && e.ClienteId != null).Select(e => e.ClienteId!.Value)
            : _db.MttoEquipos.Where(e => e.ClienteId != null).Select(e => e.ClienteId!.Value);
        var clientes = await _db.Terceros.AsNoTracking().IgnoreQueryFilters()
            .Where(t => t.TenantId == _tenant.TenantId && clienteIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Nombre, ct);
        var usuarios = (await ListUsuariosTodosAsync(ct));
        var hist = _db.MttoIntervenciones.AsNoTracking();
        if (soloEquipo is Guid sid) { hist = hist.Where(i => i.EquipoId == sid); }
        var historial = await hist.GroupBy(i => i.EquipoId)
            .Select(g => new { g.Key, Ultima = g.Max(i => i.Fecha), N = g.Count(), Costo = g.Sum(i => i.Costo ?? 0m) })
            .ToDictionaryAsync(x => x.Key, x => (x.Ultima, x.N, x.Costo), ct);
        // Ola 2: proxima fecha de mantenimiento = la menor de sus programaciones activas.
        var progs = _db.MttoProgramaciones.AsNoTracking().Where(p => p.Activa);
        if (soloEquipo is Guid pid) { progs = progs.Where(p => p.EquipoId == pid); }
        var proximos = await progs.GroupBy(p => p.EquipoId)
            .Select(g => new { g.Key, F = g.Min(p => p.ProximaFecha) })
            .ToDictionaryAsync(x => x.Key, x => x.F, ct);
        return new RowContext(empresa, tipos, clientes, usuarios, historial, proximos);
    }

    private async Task<IReadOnlyDictionary<Guid, string>> ListUsuariosTodosAsync(CancellationToken ct)
    {
        var usuarios = await _db.TenantUsers.AsNoTracking()
            .Select(u => new { u.Id, u.Email, Nombre = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
            .ToListAsync(ct);
        return usuarios.ToDictionary(u => u.Id, u => string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre!);
    }

    private static MttoEquipoRowDto ToRow(MttoEquipo e, RowContext ctx, IReadOnlyDictionary<Guid, string?> valores)
    {
        var tipo = ctx.Tipos.GetValueOrDefault(e.TipoEquipoId);
        var h = ctx.Historial.TryGetValue(e.Id, out var x) ? x : ((DateOnly Ultima, int N, decimal Costo)?)null;
        return new MttoEquipoRowDto(
            e.Id, e.Codigo, e.Nombre, e.TipoEquipoId, tipo?.Nombre ?? "(sin tipo)", e.Ilustracion ?? tipo?.Ilustracion ?? "motor", e.Tono ?? tipo?.Tono ?? "slate",
            e.ClienteId,
            e.ClienteId is Guid c ? ctx.Clientes.GetValueOrDefault(c) ?? "(cliente no encontrado)" : ctx.Empresa,
            e.ClienteId is null,
            e.Sede, e.Ubicacion, e.Marca, e.Modelo, e.Serial, e.Estado, e.Criticidad,
            e.ResponsableTenantUserId,
            e.ResponsableTenantUserId is Guid r ? ctx.Usuarios.GetValueOrDefault(r) : null,
            e.FechaInstalacion, e.MarcaColor,
            h?.Ultima, h?.N ?? 0, h?.Costo ?? 0m,
            valores,
            ctx.Proximos.TryGetValue(e.Id, out var px) ? px : null,
            e.Ilustracion is not null || e.Tono is not null,
            e.Custodia);
    }

    private async Task<(string? Nombre, string? Error)> ValidarDatosAsync(MttoEquipoDatos d, CancellationToken ct)
    {
        var nombre = Clip(d.Nombre, 200);
        if (nombre is null) { return (null, "El equipo necesita un nombre."); }
        if (!Enum.IsDefined(d.Estado) || !Enum.IsDefined(d.Criticidad)) { return (null, "Estado o criticidad inv\u00e1lidos."); }
        if (!await _db.MttoTiposEquipo.AnyAsync(t => t.Id == d.TipoId, ct)) { return (null, "Elige un tipo de equipo valido."); }
        if (d.ClienteId is Guid cid && !await _db.Terceros.AnyAsync(t => t.Id == cid, ct))
        {
            return (null, "El cliente no existe en el Directorio.");
        }
        if (d.ResponsableId is Guid rid && !await _db.TenantUsers.AnyAsync(u => u.Id == rid, ct))
        {
            return (null, "El responsable no es un usuario de la empresa.");
        }
        return (nombre, null);
    }

    private static void Aplicar(MttoEquipo e, MttoEquipoDatos d, string nombre)
    {
        e.Nombre = nombre;
        e.TipoEquipoId = d.TipoId;
        e.ClienteId = d.ClienteId;
        e.Sede = Clip(d.Sede, 150);
        e.Ubicacion = Clip(d.Ubicacion, 200);
        e.Marca = Clip(d.Marca, 80);
        e.Modelo = Clip(d.Modelo, 80);
        e.Serial = Clip(d.Serial, 80);
        e.Estado = d.Estado;
        e.Criticidad = d.Criticidad;
        e.ResponsableTenantUserId = d.ResponsableId;
        e.FechaInstalacion = d.FechaInstalacion;
        e.Notas = Clip(d.Notas, 2000);
    }

    /// <summary>
    /// Normaliza los valores capturados contra la estructura (solo campos de bloques de tipo Campos que pertenezcan al
    /// tipo o a la grilla; los calculados/solo lectura se ignoran). Con <paramref name="exigirObligatorios"/> valida
    /// los obligatorios. Devuelve los valores por CampoId (null = vaciar).
    /// </summary>
    private static Dictionary<Guid, string?> NormalizarValores(IReadOnlyList<SeccionEstructura> estructura,
        IReadOnlyDictionary<Guid, string?>? valores, bool exigirObligatorios, out string? error)
    {
        error = null;
        var result = new Dictionary<Guid, string?>();
        var campos = estructura.Where(s => s.Bloque.Kind == MttoBloqueKind.Campos).SelectMany(s => s.Campos)
            .Where(c => !MttoCampos.EsNoEditable(c.Type)).ToList();
        var entrada = valores ?? new Dictionary<Guid, string?>();
        foreach (var c in campos)
        {
            if (!entrada.TryGetValue(c.Id, out var raw))
            {
                if (exigirObligatorios && c.Required) { error = $"\"{c.Label}\" es obligatorio."; return result; }
                continue;
            }
            var (ok, value, err) = MttoCampos.Normalize(c, raw);
            if (!ok) { error = err; return result; }
            if (exigirObligatorios && c.Required && value is null) { error = $"\"{c.Label}\" es obligatorio."; return result; }
            result[c.Id] = value;
        }
        return result;
    }

    private static (List<Dictionary<string, string?>> Filas, string? Error) NormalizarFilas(
        IReadOnlyList<MttoCampoDto> columnas, IReadOnlyList<IReadOnlyDictionary<string, string?>> filas)
    {
        var result = new List<Dictionary<string, string?>>();
        if (filas.Count > MaxFilas) { return (result, $"Una tabla admite hasta {MaxFilas} filas."); }
        foreach (var fila in filas)
        {
            var celdas = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var c in columnas.Where(c => !MttoCampos.EsNoEditable(c.Type)))
            {
                var (ok, value, err) = MttoCampos.Normalize(c, fila.GetValueOrDefault(c.FieldKey));
                if (!ok) { return (result, err); }
                if (value is not null) { celdas[c.FieldKey] = value; }
            }
            if (celdas.Count > 0) { result.Add(celdas); } // las filas vacias no se guardan
        }
        return (result, null);
    }

    private static IReadOnlyDictionary<string, string?> CeldasFromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string?>>(json) ?? new Dictionary<string, string?>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, string?>();
        }
    }

    /// <summary>Siguiente EQ-#### del tenant (incluye borrados: un codigo no se reutiliza).</summary>
    private async Task<string> SiguienteCodigoAsync(Guid tenantId, CancellationToken ct)
    {
        var codigos = await _db.MttoEquipos.IgnoreQueryFilters().Where(e => e.TenantId == tenantId)
            .Select(e => e.Codigo).ToListAsync(ct);
        var max = 0;
        foreach (var c in codigos)
        {
            if (c.StartsWith("EQ-", StringComparison.Ordinal)
                && int.TryParse(c.AsSpan(3), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > max)
            {
                max = n;
            }
        }
        return $"EQ-{max + 1:0000}";
    }

    private async Task<Guid?> TenantUserIdAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid userId) { return null; }
        return await _db.TenantUsers.Where(u => u.PlatformUserId == userId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct);
    }

    private static string Recortar(string s, int max) => s.Length > max ? s[..max] : s;

    private static string? Clip(string? s, int max)
    {
        var t = s?.Trim();
        if (string.IsNullOrEmpty(t)) { return null; }
        return t.Length > max ? t[..max] : t;
    }
}
