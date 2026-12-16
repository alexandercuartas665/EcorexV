using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mantenimientos;

/// <summary>
/// Configuracion del modulo de Mantenimientos (ADR-0225): tipos de equipo (estructuras), sus secciones, la
/// biblioteca de bloques compartidos y los campos de la grilla. Tenant-scoped por el filtro global. Las
/// operaciones de varias tablas van en transaccion (regla 4) y los agregados se borran logicamente (regla 5).
/// </summary>
public interface IMantenimientoConfigService
{
    Task<IReadOnlyList<MttoTipoDto>> ListTiposAsync(CancellationToken ct = default);
    Task<MttoResult> GuardarTipoAsync(GuardarTipoRequest req, CancellationToken ct = default);
    Task<MttoResult> EliminarTipoAsync(Guid tipoId, CancellationToken ct = default);
    Task<MttoResult> MoverTipoAsync(Guid tipoId, int delta, CancellationToken ct = default);

    /// <summary>Crea una seccion PROPIA (bloque nuevo) al final del tipo.</summary>
    Task<MttoResult> AgregarSeccionAsync(Guid tipoId, string nombre, MttoBloqueKind kind, CancellationToken ct = default);
    /// <summary>Asocia un bloque de la biblioteca al tipo (sin copiarlo).</summary>
    Task<MttoResult> AsociarBloqueAsync(Guid tipoId, Guid bloqueId, CancellationToken ct = default);
    /// <summary>Quita la seccion del tipo. Si el bloque era propio, se borra logicamente con ella.</summary>
    Task<MttoResult> QuitarSeccionAsync(Guid seccionId, CancellationToken ct = default);
    Task<MttoResult> MoverSeccionAsync(Guid seccionId, int delta, CancellationToken ct = default);
    /// <summary>Convierte una seccion vinculada a la biblioteca en una copia propia, remapeando los datos de los equipos.</summary>
    Task<MttoResult> DesvincularAsync(Guid seccionId, CancellationToken ct = default);
    /// <summary>Lleva una seccion propia a la biblioteca para poder asociarla a otros tipos.</summary>
    Task<MttoResult> PublicarEnBibliotecaAsync(Guid bloqueId, CancellationToken ct = default);

    Task<IReadOnlyList<MttoBloqueDto>> ListBibliotecaAsync(CancellationToken ct = default);
    Task<MttoResult> CrearBloqueBibliotecaAsync(string nombre, MttoBloqueKind kind, string? descripcion, CancellationToken ct = default);
    Task<MttoResult> RenombrarBloqueAsync(Guid bloqueId, string nombre, string? descripcion, CancellationToken ct = default);
    Task<MttoResult> EliminarBloqueAsync(Guid bloqueId, CancellationToken ct = default);

    /// <summary>Bloque de los campos de la grilla (se crea vacio la primera vez).</summary>
    Task<MttoBloqueDto> GetBloqueGrillaAsync(CancellationToken ct = default);

    Task<MttoResult> GuardarCampoAsync(GuardarCampoRequest req, CancellationToken ct = default);
    Task<MttoResult> EliminarCampoAsync(Guid campoId, CancellationToken ct = default);
    Task<MttoResult> MoverCampoAsync(Guid campoId, int delta, CancellationToken ct = default);

    /// <summary>Siembra tipos y bloques de ejemplo si el tenant aun no tiene ninguno. Idempotente.</summary>
    Task<MttoResult> CrearPlantillaInicialAsync(CancellationToken ct = default);
}

public sealed class MantenimientoConfigService : IMantenimientoConfigService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _clock;

    public MantenimientoConfigService(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
    }

    // ============================================== Tipos ==============================================

    public async Task<IReadOnlyList<MttoTipoDto>> ListTiposAsync(CancellationToken ct = default)
    {
        var tipos = await _db.MttoTiposEquipo.AsNoTracking().OrderBy(t => t.Orden).ThenBy(t => t.Nombre).ToListAsync(ct);
        var secciones = await _db.MttoTipoSecciones.AsNoTracking().OrderBy(s => s.Orden).ToListAsync(ct);
        var bloqueIds = secciones.Select(s => s.BloqueId).Distinct().ToList();
        var bloques = await LoadBloquesAsync(bloqueIds, ct);
        var conteo = await _db.MttoEquipos.AsNoTracking().GroupBy(e => e.TipoEquipoId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N, ct);
        var nombres = tipos.ToDictionary(t => t.Id, t => t.Nombre);
        var usoPorBloque = secciones.Where(s => nombres.ContainsKey(s.TipoEquipoId)).GroupBy(s => s.BloqueId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(s => nombres[s.TipoEquipoId]).Distinct().ToList());

        return tipos.Select(t => new MttoTipoDto(t.Id, t.Nombre, t.Ilustracion, t.Tono, t.FrecuenciaDias, MarcasFromJson(t.MarcasJson),
            t.Orden, t.Activo,
            secciones.Where(s => s.TipoEquipoId == t.Id && bloques.ContainsKey(s.BloqueId))
                .Select(s => new MttoSeccionDto(s.Id, s.Orden, ToBloqueDto(bloques[s.BloqueId], usoPorBloque)))
                .ToList(),
            conteo.GetValueOrDefault(t.Id))).ToList();
    }

    public async Task<MttoResult> GuardarTipoAsync(GuardarTipoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var nombre = Clip(req.Nombre, 120);
        if (nombre is null) { return MttoResult.Mal("El tipo necesita un nombre."); }
        if (req.FrecuenciaDias is < 1 or > 3650) { return MttoResult.Mal("La frecuencia debe estar entre 1 y 3650 d\u00edas."); }
        var ilustracion = MttoCampos.Ilustraciones.Contains(req.Ilustracion) ? req.Ilustracion : "motor";
        var tono = MttoCampos.Tonos.Contains(req.Tono) ? req.Tono : "blue";

        // Validar ANTES de agregar: una entidad agregada y rechazada quedaria rastreada y la guardaria el siguiente SaveChanges.
        var duplicado = await _db.MttoTiposEquipo.AnyAsync(t => t.Id != req.Id && t.Nombre == nombre, ct);
        if (duplicado) { return MttoResult.Mal($"Ya existe un tipo \"{nombre}\"."); }
        MttoTipoEquipo? tipo;
        if (req.Id is Guid id)
        {
            tipo = await _db.MttoTiposEquipo.FirstOrDefaultAsync(t => t.Id == id, ct);
            if (tipo is null) { return MttoResult.Mal("Tipo no encontrado."); }
        }
        else
        {
            var orden = await _db.MttoTiposEquipo.Select(t => (int?)t.Orden).MaxAsync(ct) ?? 0;
            tipo = new MttoTipoEquipo { TenantId = tenantId, Orden = orden + 1 };
            _db.MttoTiposEquipo.Add(tipo);
        }

        tipo.Nombre = nombre;
        tipo.Ilustracion = ilustracion;
        tipo.Tono = tono;
        tipo.FrecuenciaDias = req.FrecuenciaDias;
        tipo.Activo = req.Activo;
        tipo.MarcasJson = MarcasToJson(req.Marcas);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(tipo.Id);
    }

    public async Task<MttoResult> EliminarTipoAsync(Guid tipoId, CancellationToken ct = default)
    {
        var tipo = await _db.MttoTiposEquipo.FirstOrDefaultAsync(t => t.Id == tipoId, ct);
        if (tipo is null) { return MttoResult.Mal("Tipo no encontrado."); }
        var equipos = await _db.MttoEquipos.CountAsync(e => e.TipoEquipoId == tipoId, ct);
        if (equipos > 0) { return MttoResult.Mal($"No se puede eliminar: {equipos} equipo(s) usan este tipo."); }

        await using var tx = await _db.BeginTransactionAsync(ct);
        var quien = await TenantUserIdAsync(ct);
        var ahora = _clock.GetUtcNow();
        var secciones = await _db.MttoTipoSecciones.Where(s => s.TipoEquipoId == tipoId).ToListAsync(ct);
        var bloqueIds = secciones.Select(s => s.BloqueId).ToList();
        var propios = await _db.MttoBloques
            .Where(b => b.Ambito == MttoBloqueAmbito.Propio && bloqueIds.Contains(b.Id))
            .ToListAsync(ct);
        foreach (var b in propios) { MarcarBorrado(b, ahora, quien); }
        _db.MttoTipoSecciones.RemoveRange(secciones);
        tipo.IsDeleted = true;
        tipo.DeletedAt = ahora;
        tipo.DeletedByTenantUserId = quien;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(tipoId);
    }

    public async Task<MttoResult> MoverTipoAsync(Guid tipoId, int delta, CancellationToken ct = default)
    {
        var tipos = await _db.MttoTiposEquipo.OrderBy(t => t.Orden).ThenBy(t => t.Nombre).ToListAsync(ct);
        if (!Mover(tipos, t => t.Id == tipoId, delta, (t, i) => t.Orden = i)) { return MttoResult.Mal("Tipo no encontrado."); }
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(tipoId);
    }

    // ============================================ Secciones ============================================

    public async Task<MttoResult> AgregarSeccionAsync(Guid tipoId, string nombre, MttoBloqueKind kind, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var n = Clip(nombre, 120);
        if (n is null) { return MttoResult.Mal("La secci\u00f3n necesita un nombre."); }
        if (!await _db.MttoTiposEquipo.AnyAsync(t => t.Id == tipoId, ct)) { return MttoResult.Mal("Tipo no encontrado."); }

        await using var tx = await _db.BeginTransactionAsync(ct);
        var bloque = new MttoBloque { TenantId = tenantId, Nombre = n, Kind = kind, Ambito = MttoBloqueAmbito.Propio };
        _db.MttoBloques.Add(bloque);
        var orden = await _db.MttoTipoSecciones.Where(s => s.TipoEquipoId == tipoId).Select(s => (int?)s.Orden).MaxAsync(ct) ?? 0;
        _db.MttoTipoSecciones.Add(new MttoTipoSeccion { TenantId = tenantId, TipoEquipoId = tipoId, BloqueId = bloque.Id, Orden = orden + 1 });
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(bloque.Id);
    }

    public async Task<MttoResult> AsociarBloqueAsync(Guid tipoId, Guid bloqueId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        if (!await _db.MttoTiposEquipo.AnyAsync(t => t.Id == tipoId, ct)) { return MttoResult.Mal("Tipo no encontrado."); }
        var bloque = await _db.MttoBloques.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bloqueId, ct);
        if (bloque is null || bloque.Ambito != MttoBloqueAmbito.Biblioteca) { return MttoResult.Mal("Solo se asocian bloques de la biblioteca."); }
        if (await _db.MttoTipoSecciones.AnyAsync(s => s.TipoEquipoId == tipoId && s.BloqueId == bloqueId, ct))
        {
            return MttoResult.Mal($"El bloque \"{bloque.Nombre}\" ya est\u00e1 asociado a este tipo.");
        }
        var orden = await _db.MttoTipoSecciones.Where(s => s.TipoEquipoId == tipoId).Select(s => (int?)s.Orden).MaxAsync(ct) ?? 0;
        var seccion = new MttoTipoSeccion { TenantId = tenantId, TipoEquipoId = tipoId, BloqueId = bloqueId, Orden = orden + 1 };
        _db.MttoTipoSecciones.Add(seccion);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(seccion.Id);
    }

    public async Task<MttoResult> QuitarSeccionAsync(Guid seccionId, CancellationToken ct = default)
    {
        var seccion = await _db.MttoTipoSecciones.FirstOrDefaultAsync(s => s.Id == seccionId, ct);
        if (seccion is null) { return MttoResult.Mal("Secci\u00f3n no encontrada."); }
        var bloque = await _db.MttoBloques.FirstOrDefaultAsync(b => b.Id == seccion.BloqueId, ct);

        await using var tx = await _db.BeginTransactionAsync(ct);
        _db.MttoTipoSecciones.Remove(seccion);
        if (bloque is { Ambito: MttoBloqueAmbito.Propio })
        {
            // Los valores y filas de los equipos se conservan (el bloque queda borrado logicamente, no fisicamente).
            MarcarBorrado(bloque, _clock.GetUtcNow(), await TenantUserIdAsync(ct));
        }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(seccionId);
    }

    public async Task<MttoResult> MoverSeccionAsync(Guid seccionId, int delta, CancellationToken ct = default)
    {
        var tipoId = await _db.MttoTipoSecciones.Where(s => s.Id == seccionId).Select(s => (Guid?)s.TipoEquipoId).FirstOrDefaultAsync(ct);
        if (tipoId is null) { return MttoResult.Mal("Secci\u00f3n no encontrada."); }
        var secciones = await _db.MttoTipoSecciones.Where(s => s.TipoEquipoId == tipoId).OrderBy(s => s.Orden).ToListAsync(ct);
        Mover(secciones, s => s.Id == seccionId, delta, (s, i) => s.Orden = i);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(seccionId);
    }

    public async Task<MttoResult> DesvincularAsync(Guid seccionId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var seccion = await _db.MttoTipoSecciones.FirstOrDefaultAsync(s => s.Id == seccionId, ct);
        if (seccion is null) { return MttoResult.Mal("Secci\u00f3n no encontrada."); }
        var origen = await _db.MttoBloques.AsNoTracking().FirstOrDefaultAsync(b => b.Id == seccion.BloqueId, ct);
        if (origen is null || origen.Ambito != MttoBloqueAmbito.Biblioteca) { return MttoResult.Mal("La secci\u00f3n no est\u00e1 vinculada a la biblioteca."); }
        var camposOrigen = await _db.MttoCampos.AsNoTracking().Where(c => c.BloqueId == origen.Id).OrderBy(c => c.Orden).ToListAsync(ct);

        await using var tx = await _db.BeginTransactionAsync(ct);
        var copia = new MttoBloque
        {
            TenantId = tenantId,
            Nombre = origen.Nombre,
            Kind = origen.Kind,
            Ambito = MttoBloqueAmbito.Propio,
            Descripcion = origen.Descripcion
        };
        _db.MttoBloques.Add(copia);
        var mapa = new Dictionary<Guid, Guid>();
        foreach (var c in camposOrigen)
        {
            var nuevo = new MttoCampo
            {
                TenantId = tenantId,
                BloqueId = copia.Id,
                FieldKey = c.FieldKey,
                Label = c.Label,
                Type = c.Type,
                OptionsJson = c.OptionsJson,
                Unidad = c.Unidad,
                Required = c.Required,
                ShowInFilter = c.ShowInFilter,
                ShowInGrid = c.ShowInGrid,
                Description = c.Description,
                Orden = c.Orden
            };
            _db.MttoCampos.Add(nuevo);
            mapa[c.Id] = nuevo.Id;
        }
        seccion.BloqueId = copia.Id;
        await _db.SaveChangesAsync(ct);

        // Los equipos de ESTE tipo pasan sus datos a la copia (por campo); los de otros tipos siguen en la biblioteca.
        var equiposDelTipo = _db.MttoEquipos.IgnoreQueryFilters()
            .Where(e => e.TenantId == tenantId && e.TipoEquipoId == seccion.TipoEquipoId).Select(e => e.Id);
        var camposViejos = mapa.Keys.ToList();
        var valores = await _db.MttoEquipoValores
            .Where(v => equiposDelTipo.Contains(v.EquipoId) && camposViejos.Contains(v.CampoId)).ToListAsync(ct);
        foreach (var v in valores) { v.CampoId = mapa[v.CampoId]; }
        var filas = await _db.MttoEquipoFilas.Where(f => equiposDelTipo.Contains(f.EquipoId) && f.BloqueId == origen.Id).ToListAsync(ct);
        foreach (var f in filas) { f.BloqueId = copia.Id; }
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien(copia.Id);
    }

    public async Task<MttoResult> PublicarEnBibliotecaAsync(Guid bloqueId, CancellationToken ct = default)
    {
        var bloque = await _db.MttoBloques.FirstOrDefaultAsync(b => b.Id == bloqueId, ct);
        if (bloque is null || bloque.Ambito != MttoBloqueAmbito.Propio) { return MttoResult.Mal("Solo una secci\u00f3n propia se puede llevar a la biblioteca."); }
        bloque.Ambito = MttoBloqueAmbito.Biblioteca;
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(bloqueId);
    }

    // ============================================ Biblioteca ============================================

    public async Task<IReadOnlyList<MttoBloqueDto>> ListBibliotecaAsync(CancellationToken ct = default)
    {
        var ids = await _db.MttoBloques.AsNoTracking().Where(b => b.Ambito == MttoBloqueAmbito.Biblioteca)
            .Select(b => b.Id).ToListAsync(ct);
        var bloques = await LoadBloquesAsync(ids, ct);
        var uso = await UsoAsync(ids, ct);
        return bloques.Values.OrderBy(b => b.Nombre, StringComparer.OrdinalIgnoreCase).Select(b => ToBloqueDto(b, uso)).ToList();
    }

    public async Task<MttoResult> CrearBloqueBibliotecaAsync(string nombre, MttoBloqueKind kind, string? descripcion, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var n = Clip(nombre, 120);
        if (n is null) { return MttoResult.Mal("El bloque necesita un nombre."); }
        var bloque = new MttoBloque { TenantId = tenantId, Nombre = n, Kind = kind, Ambito = MttoBloqueAmbito.Biblioteca, Descripcion = Clip(descripcion, 300) };
        _db.MttoBloques.Add(bloque);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(bloque.Id);
    }

    public async Task<MttoResult> RenombrarBloqueAsync(Guid bloqueId, string nombre, string? descripcion, CancellationToken ct = default)
    {
        var n = Clip(nombre, 120);
        if (n is null) { return MttoResult.Mal("El bloque necesita un nombre."); }
        var bloque = await _db.MttoBloques.FirstOrDefaultAsync(b => b.Id == bloqueId, ct);
        if (bloque is null) { return MttoResult.Mal("Bloque no encontrado."); }
        bloque.Nombre = n;
        bloque.Descripcion = Clip(descripcion, 300);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(bloqueId);
    }

    public async Task<MttoResult> EliminarBloqueAsync(Guid bloqueId, CancellationToken ct = default)
    {
        var bloque = await _db.MttoBloques.FirstOrDefaultAsync(b => b.Id == bloqueId, ct);
        if (bloque is null) { return MttoResult.Mal("Bloque no encontrado."); }
        if (bloque.Ambito == MttoBloqueAmbito.Grilla) { return MttoResult.Mal("Los campos de la grilla no se eliminan como bloque."); }
        var usos = await _db.MttoTipoSecciones.CountAsync(s => s.BloqueId == bloqueId, ct);
        if (usos > 0) { return MttoResult.Mal($"No se puede eliminar: lo usan {usos} tipo(s) de equipo."); }
        MarcarBorrado(bloque, _clock.GetUtcNow(), await TenantUserIdAsync(ct));
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(bloqueId);
    }

    public async Task<MttoBloqueDto> GetBloqueGrillaAsync(CancellationToken ct = default)
    {
        var bloque = await EnsureBloqueGrillaAsync(ct);
        var bloques = await LoadBloquesAsync([bloque.Id], ct);
        return ToBloqueDto(bloques[bloque.Id], new Dictionary<Guid, IReadOnlyList<string>>());
    }

    // ============================================== Campos ==============================================

    public async Task<MttoResult> GuardarCampoAsync(GuardarCampoRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        var label = Clip(req.Label, 120);
        if (label is null) { return MttoResult.Mal("El campo necesita una etiqueta."); }
        var type = MttoCampos.NormalizeType(req.Type);
        var bloque = await _db.MttoBloques.AsNoTracking().FirstOrDefaultAsync(b => b.Id == req.BloqueId, ct);
        if (bloque is null) { return MttoResult.Mal("Bloque no encontrado."); }
        if (type == "Calculated")
        {
            var parse = Formulas.FormulaEngine.Parse(req.Formula);
            if (parse.Node is null) { return MttoResult.Mal("F\u00f3rmula inv\u00e1lida: " + (parse.Error ?? "vacia") + ". Usa claves entre llaves, p. ej. {potencia} * 0.746"); }
        }
        if (type is "Select" or "MultiSelect" && (req.Options is null || !req.Options.Any(o => !string.IsNullOrWhiteSpace(o))))
        {
            return MttoResult.Mal("Una lista necesita al menos una opci\u00f3n.");
        }

        // Todo se valida ANTES de agregar o modificar la entidad rastreada (un rechazo no debe quedar pendiente).
        MttoCampo? campo = null;
        string key;
        if (req.Id is Guid id)
        {
            campo = await _db.MttoCampos.FirstOrDefaultAsync(c => c.Id == id, ct);
            if (campo is null) { return MttoResult.Mal("Campo no encontrado."); }
            key = campo.FieldKey;
        }
        else
        {
            var claves = await _db.MttoCampos.Where(c => c.BloqueId == req.BloqueId).Select(c => c.FieldKey).ToListAsync(ct);
            var baseKey = MttoCampos.Slug(label);
            key = baseKey;
            for (var i = 2; claves.Contains(key); i++) { key = $"{baseKey}_{i}"; }
        }
        if (type == "Calculated")
        {
            var hermanos = await _db.MttoCampos.AsNoTracking()
                .Where(c => c.BloqueId == req.BloqueId && c.FieldKey != key && c.Type == "Calculated").ToListAsync(ct);
            var set = hermanos.Select(c => new Formulas.CalculatedField(c.FieldKey, MttoCampos.FormulaFromJson(c.Type, c.OptionsJson) ?? string.Empty))
                .Append(new Formulas.CalculatedField(key, req.Formula ?? string.Empty));
            var ciclo = Formulas.FormulaCalculator.FindCycle(set);
            if (ciclo is not null) { return MttoResult.Mal("La f\u00f3rmula forma un ciclo: " + ciclo); }
        }
        if (campo is null)
        {
            var orden = await _db.MttoCampos.Where(c => c.BloqueId == req.BloqueId).Select(c => (int?)c.Orden).MaxAsync(ct) ?? 0;
            campo = new MttoCampo { TenantId = tenantId, BloqueId = req.BloqueId, FieldKey = key, Orden = orden + 1 };
            _db.MttoCampos.Add(campo);
        }

        campo.Label = label;
        campo.Type = type;
        campo.OptionsJson = MttoCampos.OptionsToJson(type, req.Options, req.Formula);
        campo.Unidad = Clip(req.Unidad, 20);
        campo.Required = req.Required && !MttoCampos.EsNoEditable(type);
        campo.ShowInFilter = req.ShowInFilter;
        // En un bloque de tabla las columnas no van a la grilla (son N filas por equipo).
        campo.ShowInGrid = bloque.Kind == MttoBloqueKind.Campos && (req.ShowInGrid || bloque.Ambito == MttoBloqueAmbito.Grilla);
        campo.Description = Clip(req.Description, 300);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(campo.Id);
    }

    public async Task<MttoResult> EliminarCampoAsync(Guid campoId, CancellationToken ct = default)
    {
        var campo = await _db.MttoCampos.FirstOrDefaultAsync(c => c.Id == campoId, ct);
        if (campo is null) { return MttoResult.Mal("Campo no encontrado."); }
        // Cascada: los valores del campo en los equipos se van con el (es la definicion, no un agregado de negocio).
        _db.MttoCampos.Remove(campo);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(campoId);
    }

    public async Task<MttoResult> MoverCampoAsync(Guid campoId, int delta, CancellationToken ct = default)
    {
        var bloqueId = await _db.MttoCampos.Where(c => c.Id == campoId).Select(c => (Guid?)c.BloqueId).FirstOrDefaultAsync(ct);
        if (bloqueId is null) { return MttoResult.Mal("Campo no encontrado."); }
        var campos = await _db.MttoCampos.Where(c => c.BloqueId == bloqueId).OrderBy(c => c.Orden).ToListAsync(ct);
        Mover(campos, c => c.Id == campoId, delta, (c, i) => c.Orden = i);
        await _db.SaveChangesAsync(ct);
        return MttoResult.Bien(campoId);
    }

    // ========================================= Plantilla inicial =========================================

    public async Task<MttoResult> CrearPlantillaInicialAsync(CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        if (await _db.MttoTiposEquipo.AnyAsync(ct)) { return MttoResult.Mal("El tenant ya tiene tipos de equipo."); }

        await using var tx = await _db.BeginTransactionAsync(ct);
        MttoBloque Bloque(string nombre, MttoBloqueKind kind, MttoBloqueAmbito ambito, params (string Label, string Type, string? Unidad, string[]? Opc, bool Grid)[] campos)
        {
            var b = new MttoBloque { TenantId = tenantId, Nombre = nombre, Kind = kind, Ambito = ambito };
            _db.MttoBloques.Add(b);
            var i = 0;
            foreach (var c in campos)
            {
                i++;
                _db.MttoCampos.Add(new MttoCampo
                {
                    TenantId = tenantId,
                    BloqueId = b.Id,
                    FieldKey = MttoCampos.Slug(c.Label),
                    Label = c.Label,
                    Type = c.Type,
                    Unidad = c.Unidad,
                    OptionsJson = MttoCampos.OptionsToJson(c.Type, c.Opc, null),
                    ShowInGrid = c.Grid,
                    Orden = i
                });
            }
            return b;
        }

        // Plantilla de 13 tipos (la misma que se instalo en EPRING y EMPRESA DEMO el 2026-12-07): 4 bloques de biblioteca
        // compartidos, 5 bloques propios y el bloque de la grilla.
        var placa = Bloque("Placa el\u00e9ctrica", MttoBloqueKind.Campos, MttoBloqueAmbito.Biblioteca,
            ("Potencia", "Number", "kW", null, true), ("Voltaje", "Number", "V", null, false), ("Corriente nominal", "Number", "A", null, false),
            ("Frecuencia", "Select", null, ["60 Hz", "50 Hz"], false), ("Fases", "Select", null, ["Monof\u00e1sico", "Trif\u00e1sico"], false));
        var compra = Bloque("Datos de compra", MttoBloqueKind.Campos, MttoBloqueAmbito.Biblioteca,
            ("Proveedor", "Text", null, null, false), ("Fecha de compra", "Date", null, null, false),
            ("Valor del activo", "Number", "COP", null, false), ("Garant\u00eda hasta", "Date", null, null, false));
        var componentes = Bloque("Componentes y repuestos", MttoBloqueKind.Tabla, MttoBloqueAmbito.Biblioteca,
            ("Componente", "Text", null, null, false), ("Referencia", "Text", null, null, false), ("Cantidad", "Number", null, null, false),
            ("Vida \u00fatil", "Number", "h", null, false));
        var lecturas = Bloque("Lecturas de inspecci\u00f3n", MttoBloqueKind.Tabla, MttoBloqueAmbito.Biblioteca,
            ("Fecha", "Date", null, null, false), ("Variable", "Text", null, null, false), ("Valor", "Number", null, null, false),
            ("Resultado", "Select", null, ["Normal", "Alerta", "Cr\u00edtico"], false));
        // El bloque de la grilla puede existir ya (se crea vacio al abrir la configuracion): se reusa.
        var grilla = await _db.MttoBloques.FirstOrDefaultAsync(b => b.Ambito == MttoBloqueAmbito.Grilla, ct);
        if (grilla is null)
        {
            Bloque("Campos de la grilla", MttoBloqueKind.Campos, MttoBloqueAmbito.Grilla,
                ("Contrato", "Select", null, ["Sin contrato", "Mantenimiento integral", "Solo preventivo"], true));
        }
        else if (!await _db.MttoCampos.AnyAsync(c => c.BloqueId == grilla.Id && c.FieldKey == MttoCampos.Slug("Contrato"), ct))
        {
            var max = await _db.MttoCampos.Where(c => c.BloqueId == grilla.Id).Select(c => (int?)c.Orden).MaxAsync(ct) ?? 0;
            _db.MttoCampos.Add(new MttoCampo
            {
                TenantId = tenantId,
                BloqueId = grilla.Id,
                FieldKey = MttoCampos.Slug("Contrato"),
                Label = "Contrato",
                Type = "Select",
                OptionsJson = MttoCampos.OptionsToJson("Select", ["Sin contrato", "Mantenimiento integral", "Solo preventivo"], null),
                ShowInGrid = true,
                Orden = max + 1
            });
        }

        var orden = 0;
        void Tipo(string nombre, string ilus, string tono, int frecuencia, (string Marca, string[] Modelos)[] marcas, MttoBloque propio, params MttoBloque[] compartidos)
        {
            orden++;
            var t = new MttoTipoEquipo
            {
                TenantId = tenantId,
                Nombre = nombre,
                Ilustracion = ilus,
                Tono = tono,
                FrecuenciaDias = frecuencia,
                Orden = orden,
                MarcasJson = MarcasToJson(marcas.Select(m => new MttoMarcaDto(m.Marca, m.Modelos)).ToList())
            };
            _db.MttoTiposEquipo.Add(t);
            var s = 0;
            foreach (var b in new[] { propio }.Concat(compartidos))
            {
                _db.MttoTipoSecciones.Add(new MttoTipoSeccion { TenantId = tenantId, TipoEquipoId = t.Id, BloqueId = b.Id, Orden = ++s });
            }
        }

        Tipo("Motores el\u00e9ctricos", "motor", "blue", 90, [("WEG", ["W22", "W21"]), ("Siemens", ["1LE1", "Simotics"]), ("ABB", ["M3BP"])],
            Bloque("Datos del motor", MttoBloqueKind.Campos, MttoBloqueAmbito.Propio,
                ("Velocidad", "Number", "rpm", null, true), ("Carcasa", "Text", null, null, false), ("Rodamiento lado acople", "Text", null, null, false)),
            placa, compra, componentes);
        Tipo("Compresores", "compresor", "amber", 60, [("Atlas Copco", ["GA 30", "GA 37"]), ("Kaeser", ["SK 22"])],
            Bloque("Datos del compresor", MttoBloqueKind.Campos, MttoBloqueAmbito.Propio,
                ("Presi\u00f3n m\u00e1xima", "Number", "bar", null, false), ("Caudal", "Number", "m3/min", null, false), ("Horas de operaci\u00f3n", "Number", "h", null, true)),
            placa, compra, lecturas);
        Tipo("Aires acondicionados", "aire", "violet", 90, [("LG", ["Dual Inverter"]), ("Carrier", ["XPower"])],
            Bloque("Datos del equipo de clima", MttoBloqueKind.Campos, MttoBloqueAmbito.Propio,
                ("Capacidad", "Number", "BTU", null, true), ("Refrigerante", "Select", null, ["R410A", "R32", "R22"], false), ("Tipo", "Select", null, ["Mini split", "Cassette", "Piso techo"], false)),
            placa, compra);
        Tipo("Plantas el\u00e9ctricas", "planta", "green", 30, [("Cummins", ["C150D6"]), ("Caterpillar", ["DE110"])],
            Bloque("Datos de la planta", MttoBloqueKind.Campos, MttoBloqueAmbito.Propio,
                ("Capacidad", "Number", "kVA", null, true), ("Combustible", "Select", null, ["Di\u00e9sel", "Gas"], false), ("Hor\u00f3metro", "Number", "h", null, true)),
            compra, lecturas);
        Tipo("Paneles solares", "solar", "amber", 90, [("Jinko", ["Tiger Neo 580W"]), ("Canadian Solar", ["HiKu7"])], placa, compra, lecturas);
        Tipo("Servidores y centros de datos", "supercomputadora", "violet", 180, [("Dell", ["PowerEdge XE9680"]), ("HPE", ["Cray EX"])],
            placa, compra, componentes);
        Tipo("Ascensores", "ascensor", "slate", 30, [("Otis", ["Gen2"]), ("Schindler", ["3300"])], placa, compra, lecturas);
        Tipo("Tractores", "tractor", "green", 60, [("John Deere", ["6125J"]), ("Massey Ferguson", ["MF 4292"])], compra, componentes, lecturas);
        Tipo("Maquinaria CNC", "torno", "blue", 90, [("Haas", ["ST-20"]), ("Trumpf", ["TruLaser 3030"])], placa, compra, componentes);
        Tipo("M\u00e1quinas de soldar", "soldadora", "rose", 120, [("Lincoln Electric", ["Power MIG 360"]), ("Miller", ["Millermatic 255"])],
            placa, compra);
        Tipo("Calderas", "caldera", "rose", 60, [("Continental", ["CB 100"]), ("Cleaver-Brooks", ["CBEX"])], compra, lecturas);
        Tipo("Equipos de bodega", "banda", "amber", 90, [("Interroll", ["RollerDrive"]), ("Fanuc", ["M-410iC"])], placa, compra, componentes);
        Tipo("Bombas centr\u00edfugas", "bomba", "violet", 90, [("Grundfos", ["CR 32", "NB 50"]), ("Barnes", ["QS 4", "4SE"]), ("IHM", ["40-200", "50-250"])],
            Bloque("Datos hidr\u00e1ulicos", MttoBloqueKind.Campos, MttoBloqueAmbito.Propio,
                ("Caudal nominal", "Number", "m\u00b3/h", null, true), ("Altura din\u00e1mica total", "Number", "m", null, false)),
            componentes);

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return MttoResult.Bien();
    }

    // ============================================= Helpers =============================================

    internal static IReadOnlyList<MttoMarcaDto> MarcasFromJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return Array.Empty<MttoMarcaDto>(); }
        try
        {
            return JsonSerializer.Deserialize<List<MarcaJson>>(json)?
                .Where(m => !string.IsNullOrWhiteSpace(m.Marca))
                .Select(m => new MttoMarcaDto(m.Marca!, m.Modelos ?? new List<string>())).ToList() ?? new List<MttoMarcaDto>();
        }
        catch (JsonException)
        {
            return Array.Empty<MttoMarcaDto>();
        }
    }

    private static string? MarcasToJson(IReadOnlyList<MttoMarcaDto>? marcas)
    {
        var list = (marcas ?? Array.Empty<MttoMarcaDto>())
            .Where(m => !string.IsNullOrWhiteSpace(m.Marca))
            .GroupBy(m => m.Marca.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new MarcaJson
            {
                Marca = g.Key.Length > 80 ? g.Key[..80] : g.Key,
                Modelos = g.SelectMany(m => m.Modelos).Select(x => x.Trim()).Where(x => x.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Take(100).ToList()
            })
            .Take(100)
            .ToList();
        return list.Count == 0 ? null : JsonSerializer.Serialize(list);
    }

    private sealed class MarcaJson
    {
        [System.Text.Json.Serialization.JsonPropertyName("marca")]
        public string? Marca { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("modelos")]
        public List<string>? Modelos { get; set; }
    }

    private async Task<Dictionary<Guid, MttoBloque>> LoadBloquesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) { return new Dictionary<Guid, MttoBloque>(); }
        var bloques = await _db.MttoBloques.AsNoTracking().Where(b => ids.Contains(b.Id)).ToListAsync(ct);
        var campos = await _db.MttoCampos.AsNoTracking().Where(c => ids.Contains(c.BloqueId)).OrderBy(c => c.Orden).ToListAsync(ct);
        var porBloque = campos.GroupBy(c => c.BloqueId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var b in bloques) { b.Campos = porBloque.GetValueOrDefault(b.Id) ?? new List<MttoCampo>(); }
        return bloques.ToDictionary(b => b.Id);
    }

    private async Task<Dictionary<Guid, IReadOnlyList<string>>> UsoAsync(IReadOnlyCollection<Guid> bloqueIds, CancellationToken ct)
    {
        var filas = await _db.MttoTipoSecciones.AsNoTracking().Where(s => bloqueIds.Contains(s.BloqueId))
            .Join(_db.MttoTiposEquipo.AsNoTracking(), s => s.TipoEquipoId, t => t.Id, (s, t) => new { s.BloqueId, t.Nombre })
            .ToListAsync(ct);
        return filas.GroupBy(f => f.BloqueId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(f => f.Nombre).Distinct().OrderBy(n => n).ToList());
    }

    private static MttoBloqueDto ToBloqueDto(MttoBloque b, IReadOnlyDictionary<Guid, IReadOnlyList<string>> uso)
        => new(b.Id, b.Nombre, b.Kind, b.Ambito, b.Descripcion, b.Campos.OrderBy(c => c.Orden).Select(MttoCampos.ToDto).ToList(),
            uso.GetValueOrDefault(b.Id) ?? Array.Empty<string>());

    internal async Task<MttoBloque> EnsureBloqueGrillaAsync(CancellationToken ct)
    {
        var bloque = await _db.MttoBloques.FirstOrDefaultAsync(b => b.Ambito == MttoBloqueAmbito.Grilla, ct);
        if (bloque is not null) { return bloque; }
        bloque = new MttoBloque
        {
            TenantId = _tenant.TenantId ?? throw new InvalidOperationException("No hay tenant activo."),
            Nombre = "Campos de la grilla",
            Kind = MttoBloqueKind.Campos,
            Ambito = MttoBloqueAmbito.Grilla
        };
        _db.MttoBloques.Add(bloque);
        await _db.SaveChangesAsync(ct);
        return bloque;
    }

    private static bool Mover<T>(List<T> items, Func<T, bool> match, int delta, Action<T, int> setOrden)
    {
        var idx = items.FindIndex(x => match(x));
        if (idx < 0) { return false; }
        var dest = Math.Clamp(idx + Math.Sign(delta), 0, items.Count - 1);
        if (dest != idx)
        {
            var item = items[idx];
            items.RemoveAt(idx);
            items.Insert(dest, item);
        }
        for (var i = 0; i < items.Count; i++) { setOrden(items[i], i + 1); }
        return true;
    }

    private static void MarcarBorrado(MttoBloque b, DateTimeOffset ahora, Guid? quien)
    {
        b.IsDeleted = true;
        b.DeletedAt = ahora;
        b.DeletedByTenantUserId = quien;
    }

    private async Task<Guid?> TenantUserIdAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid userId) { return null; }
        return await _db.TenantUsers.Where(u => u.PlatformUserId == userId).Select(u => (Guid?)u.Id).FirstOrDefaultAsync(ct);
    }

    private static string? Clip(string? s, int max)
    {
        var t = s?.Trim();
        if (string.IsNullOrEmpty(t)) { return null; }
        return t.Length > max ? t[..max] : t;
    }
}
