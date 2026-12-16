using Ecorex.Application.Common;
using Ecorex.Application.DataLookups;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Directorio.CargaMasiva;

/// <summary>Lo que se decidio para una fila. Con esto se simula y, al confirmar, se guarda.</summary>
public sealed class ContactBulkResultado
{
    public required ContactBulkFila Fila { get; init; }
    public ContactBulkAccion Accion { get; set; }
    public Guid? TerceroId { get; set; }
    public string? Mensaje { get; set; }
    /// <summary>Estaba inactivo porque se deshizo la carga que lo creo: se reactiva.</summary>
    public bool Reactivar { get; set; }
    /// <summary>Tipo definitivo: el del contacto que ya existe o el del nuevo.</summary>
    public TerceroTipo Tipo { get; set; }
    public Guid? EmpresaId { get; set; }
    /// <summary>La empresa es nueva y viene en esta fila del mismo archivo (solo al simular).</summary>
    public int? EmpresaFila { get; set; }
    public IReadOnlyDictionary<string, string?> Antes { get; set; } = new Dictionary<string, string?>();
    public IReadOnlyDictionary<string, string?> Despues { get; set; } = new Dictionary<string, string?>();
    public int Conservados { get; set; }
}

/// <summary>
/// Decide que pasa con cada fila de una carga contra lo que HOY hay en el Directorio: de quien es, si se crea o se actualiza y
/// que cambia. No escribe. Se usa al simular y otra vez al guardar (entre una cosa y la otra el Directorio pudo cambiar).
/// </summary>
public sealed class ContactBulkEvaluador(IApplicationDbContext db, IDirectorioModularDbContext modular, ITerceroFieldService fields,
    IDataLookupService lookups)
{
    /// <summary>Marca de "vinculo adicional" en el rastro de cambios: la persona ya tenia empresa y se le suma otra.</summary>
    internal const string Vinculo = "vinculo_empresa";
    private const int TopeLista = 5000;

    public async Task<IReadOnlyList<TerceroFieldDto>> CamposAsync(bool esModular, CancellationToken ct)
        => (await fields.ListFieldsAsync(ct))
            .Where(f => f.FichaKey.StartsWith(DirectorioModularDefaults.SeccionPrefix, StringComparison.Ordinal) == esModular).ToList();

    /// <summary>Carga solo las listas que el archivo usa.</summary>
    public async Task<ContactBulkCatalogo> CatalogoAsync(IReadOnlyList<TerceroFieldDto> defs, IReadOnlySet<string> usados, CancellationToken ct)
    {
        var campos = defs.Where(ContactBulkCampos.Escribible).ToDictionary(ContactBulkCampos.ClaveDe, StringComparer.Ordinal);
        var listas = new Dictionary<string, IReadOnlyDictionary<string, Guid>>(StringComparer.Ordinal);
        foreach (var (clave, f) in campos.Where(c => c.Value.FieldType == TerceroFieldType.Lookup && usados.Contains(c.Key)))
        {
            var mapa = new Dictionary<string, Guid>(StringComparer.Ordinal);
            if (DataLookupConfig.TryParse(f.Options) is { } cfg)
            {
                for (int pagina = 1, vistas = 0; vistas < TopeLista; pagina++)
                {
                    // Sin los filtros de cascada del formulario: aqui solo se traduce el texto a su fila.
                    var p = await lookups.SearchAsync(new DataLookupQuery(cfg.TableId, DisplayColumnId: cfg.DisplayColumnId, Page: pagina, PageSize: 200), ct);
                    foreach (var r in p.Rows)
                    {
                        var k = ContactBulkCampos.Norma(r.Label);
                        if (k.Length > 0 && !mapa.TryAdd(k, r.RowId)) { mapa[k] = Guid.Empty; }
                    }
                    vistas += p.Rows.Count;
                    if (p.Rows.Count == 0 || vistas >= p.Total) { break; }
                }
            }
            listas[clave] = mapa;
        }
        var asesores = new Dictionary<string, (Guid, string)>(StringComparer.Ordinal);
        foreach (var a in await db.Asesores.AsNoTracking().Where(a => a.IsActive).Select(a => new { a.Id, a.Nombre }).ToListAsync(ct))
        {
            asesores.TryAdd(ContactBulkCampos.Norma(a.Nombre), (a.Id, a.Nombre));
        }
        return new ContactBulkCatalogo(campos, listas, asesores);
    }

    /// <param name="fijos">Valores para las filas que no traen el dato, ya validados.</param>
    /// <param name="tomados">Contactos que otra fila de esta carga ya guardo: contacto -> fila.</param>
    public async Task<List<ContactBulkResultado>> EvaluarAsync(IReadOnlyList<(int Fila, IReadOnlyDictionary<string, string> Datos)> filas,
        ContactBulkFila fijos, ContactBulkCatalogo cat, ContactBulkImport carga, IReadOnlyDictionary<Guid, int> tomados, CancellationToken ct)
    {
        var indice = new ContactBulkIndice((await db.Terceros.AsNoTracking()
                .Select(t => new { t.Id, t.Nombre, t.Tipo, t.Estado, t.IdValor, t.Telefono, t.Email }).ToListAsync(ct))
            .Select(t => new ContactBulkCandidato(t.Id, t.Nombre, t.Tipo, t.Estado, t.IdValor, t.Telefono, t.Email)));
        var delArchivo = new ContactBulkIndice();
        var deQuien = new Dictionary<Guid, int>(tomados);
        HashSet<Guid>? deshechos = null;

        var res = new List<ContactBulkResultado>(filas.Count);
        foreach (var (n, datos) in filas)
        {
            var f = ContactBulkValores.Validar(n, datos, cat);
            f.Tipo ??= fijos.Tipo;
            ContactBulkValores.Deducir(f);
            f.EmpresaTexto ??= fijos.EmpresaTexto;
            res.Add(new ContactBulkResultado { Fila = f });
        }

        // Las empresas primero: asi una persona encuentra la suya aunque venga mas abajo en el archivo.
        foreach (var r in res.OrderBy(r => r.Fila.Tipo == TerceroTipo.Empresa ? 0 : 1).ThenBy(r => r.Fila.Fila).ToList())
        {
            ct.ThrowIfCancellationRequested();
            var f = r.Fila;
            foreach (var (campo, texto) in f.Referencias)
            {
                var (otro, varios) = indice.BuscarTexto(texto, null);
                if (otro is not null) { f.Valores[campo] = otro.Id.ToString(); }
                else { f.Errores.Add($"{cat.Campos[campo].Label}: {(varios ? "hay varios contactos" : "no hay un contacto")} '{ContactBulkValores.Corto(texto)}'"); }
            }
            if (f.Errores.Count > 0) { Cerrar(r, ContactBulkAccion.Error, string.Join("; ", f.Errores)); continue; }

            ContactBulkHallazgo h;
            if (f.Id is { } id)
            {
                if (indice.PorId(id) is not { } c) { Cerrar(r, ContactBulkAccion.Error, "no existe un contacto con ese id"); continue; }
                h = new ContactBulkHallazgo(c);
            }
            else { h = indice.Buscar(f); }
            if (h.Duda is not null) { Cerrar(r, ContactBulkAccion.Revisar, h.Duda); continue; }
            if (h.Aviso is not null) { f.Avisos.Add(h.Aviso); }

            if (h.Contacto is { } ya)
            {
                r.TerceroId = ya.Id;
                r.Tipo = ya.Tipo;
                if (deQuien.TryGetValue(ya.Id, out var otra)) { Cerrar(r, ContactBulkAccion.Repetida, $"es el mismo contacto de la fila {otra}"); continue; }
                if (ya.Estado == TerceroEstado.Inactivo)
                {
                    deshechos ??= (await db.ContactBulkImportRows.AsNoTracking().Where(x => x.Deshecha && x.Accion == ContactBulkAccion.Crear && x.TerceroId != null)
                        .Select(x => x.TerceroId!.Value).ToListAsync(ct)).ToHashSet();
                    if (!deshechos.Contains(ya.Id)) { Cerrar(r, ContactBulkAccion.Revisar, $"'{ya.Nombre}' esta inactivo: reactivalo primero"); continue; }
                    r.Reactivar = true;
                }
                if (f.Doc is not null && indice.PorDocumento(f.Doc).FirstOrDefault(c => c.Id != ya.Id && c.Estado != TerceroEstado.Inactivo) is { } dueno
                    && ContactBulkClaves.Documento(ya.Documento) != f.Doc)
                {
                    Cerrar(r, ContactBulkAccion.Revisar, $"el documento {f.Doc} ya es de '{dueno.Nombre}'");
                    continue;
                }
                if (f.Tipo is { } pedido && pedido != ya.Tipo) { f.Avisos.Add($"en el Directorio es {(ya.Tipo == TerceroTipo.Empresa ? "empresa" : "persona")} y asi se queda"); }
                if (!carga.PermiteActualizar) { Cerrar(r, ContactBulkAccion.Omitida, "ya existe y la carga es solo para crear"); continue; }
                r.Accion = ContactBulkAccion.Actualizar;
                deQuien[ya.Id] = f.Fila;
                delArchivo.Agregar(new ContactBulkCandidato(ya.Id, f.Nombre ?? ya.Nombre, ya.Tipo, TerceroEstado.Activo,
                    f.Doc ?? ya.Documento, f.Tel ?? ya.Telefono, f.Correo ?? ya.Email)
                { Fila = f.Fila });
                continue;
            }

            var gemela = delArchivo.Buscar(f);
            if (gemela.Contacto is { } g) { Cerrar(r, ContactBulkAccion.Repetida, $"es el mismo contacto de la fila {g.Fila}"); continue; }
            if (gemela.Duda is not null) { f.Avisos.Add("se parece a otra fila del archivo: " + gemela.Duda); }
            if (!carga.PermiteCrear) { Cerrar(r, ContactBulkAccion.Omitida, "no esta en el Directorio y la carga es solo para actualizar"); continue; }
            if (f.Nombre is null) { Cerrar(r, ContactBulkAccion.Error, "es un contacto nuevo y no trae nombre"); continue; }
            if (f.Tipo is null) { Cerrar(r, ContactBulkAccion.Error, "no se sabe si es empresa o persona: agrega la columna tipo"); continue; }
            r.Accion = ContactBulkAccion.Crear;
            r.Tipo = f.Tipo.Value;
            delArchivo.Agregar(new ContactBulkCandidato(Guid.NewGuid(), f.Nombre, r.Tipo, TerceroEstado.Activo, f.Doc, f.Tel, f.Correo) { Fila = f.Fila });
        }

        var porFila = res.ToDictionary(r => r.Fila.Fila);
        foreach (var r in res.Where(r => r.Accion is ContactBulkAccion.Crear or ContactBulkAccion.Actualizar && r.Fila.EmpresaTexto is not null))
        {
            var texto = r.Fila.EmpresaTexto!;
            if (r.Tipo == TerceroTipo.Empresa) { r.Fila.Avisos.Add("una empresa no se vincula a otra: se omite la columna empresa"); continue; }
            var (emp, varias) = indice.BuscarEmpresa(texto);
            if (emp is not null) { r.EmpresaId = emp.Id; continue; }
            if (!varias && delArchivo.BuscarEmpresa(texto) is { Empresa: { } nueva })
            {
                var suya = porFila[nueva.Fila];
                if (suya.TerceroId is { } conocida) { r.EmpresaId = conocida; } else { r.EmpresaFila = nueva.Fila; }
                continue;
            }
            r.Fila.Avisos.Add($"empresa '{ContactBulkValores.Corto(texto)}': {(varias ? "hay varias con ese nombre" : "no esta en el Directorio ni en el archivo")}; queda sin vincular");
        }

        foreach (var tanda in res.Where(r => r.Accion == ContactBulkAccion.Actualizar).Chunk(400))
        {
            var ids = tanda.Select(r => r.TerceroId!.Value).ToList();
            var ts = await db.Terceros.AsNoTracking().Where(t => ids.Contains(t.Id)).ToDictionaryAsync(t => t.Id, ct);
            var vinculos = await VinculosAsync(ids, ct);
            foreach (var r in tanda)
            {
                if (!ts.TryGetValue(r.TerceroId!.Value, out var t)) { Cerrar(r, ContactBulkAccion.Error, "el contacto ya no existe"); continue; }
                Aplicar(t, r, fijos, carga.Reemplazar, vinculos);
            }
        }
        return res;
    }

    internal async Task<HashSet<(Guid, Guid)>> VinculosAsync(IReadOnlyCollection<Guid> personas, CancellationToken ct)
        => (await modular.TerceroVinculos.AsNoTracking().Where(v => personas.Contains(v.PersonaId)).Select(v => new { v.PersonaId, v.OrganizacionId }).ToListAsync(ct))
            .Select(v => (v.PersonaId, v.OrganizacionId)).ToHashSet();

    /// <summary>Aplica la fila sobre el contacto existente y deja en el resultado que cambio. Devuelve la empresa a sumar como vinculo adicional.</summary>
    internal static Guid? Aplicar(Tercero t, ContactBulkResultado r, ContactBulkFila fijos, bool reemplazar, HashSet<(Guid, Guid)> vinculos)
    {
        var ed = new ContactBulkEditor(t);
        if (r.Reactivar) { ed.Cambiar(ContactBulkCampos.Estado, r.Fila.Valores.GetValueOrDefault(ContactBulkCampos.Estado) ?? nameof(TerceroEstado.Activo)); }
        if (ed.Aplicar(r.Fila.Valores, reemplazar) is { } problema) { Cerrar(r, ContactBulkAccion.Error, problema); return null; }
        var conservados = ed.Conservados;
        // Un valor fijo es para lo que falta: nunca reemplaza, aunque la carga si.
        if (ed.Aplicar(fijos.Valores, reemplazar: false) is { } otro) { Cerrar(r, ContactBulkAccion.Error, otro); return null; }
        Guid? vinculo = null;
        if (t.Tipo == TerceroTipo.Persona)
        {
            if (t.EmpresaId is null && (r.EmpresaId is not null || r.EmpresaFila is not null))
            {
                if (r.EmpresaId is { } e) { ed.Cambiar(ContactBulkCampos.Empresa, e.ToString()); }
                else { ed.Despues[ContactBulkCampos.Empresa] = $"fila {r.EmpresaFila}"; }
            }
            else if (t.EmpresaId is { } actual && (r.EmpresaFila is not null || (r.EmpresaId is { } x && x != actual && !vinculos.Contains((t.Id, x)))))
            {
                vinculo = r.EmpresaId;
                ed.Despues[Vinculo] = r.EmpresaId?.ToString() ?? $"fila {r.EmpresaFila}";
            }
        }
        ed.Guardar();
        r.Antes = ed.Antes;
        r.Despues = ed.Despues;
        r.Conservados = conservados;
        if (ed.Despues.Count == 0) { r.Accion = ContactBulkAccion.SinCambios; }
        return vinculo;
    }

    internal static void Cerrar(ContactBulkResultado r, ContactBulkAccion accion, string mensaje)
    {
        r.Accion = accion;
        r.Mensaje = mensaje;
    }
}
