using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Directorio.CargaMasiva;

public static class ContactBulkJson
{
    public static readonly JsonSerializerOptions Opciones = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static Dictionary<string, string> Mapa(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) { return new(StringComparer.Ordinal); }
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new(StringComparer.Ordinal); }
        catch (JsonException) { return new(StringComparer.Ordinal); }
    }
}

/// <summary>Lo minimo de un contacto del Directorio para saber si una fila es suya.</summary>
public sealed record ContactBulkCandidato(Guid Id, string Nombre, TerceroTipo Tipo, TerceroEstado Estado, string? Documento, string? Telefono, string? Email)
{
    /// <summary>Fila del archivo, cuando el candidato es un contacto nuevo de la misma carga.</summary>
    public int Fila { get; init; }
}

/// <summary>De quien es una fila: de un contacto, de nadie (nuevo) o no es seguro (con el motivo).</summary>
public sealed record ContactBulkHallazgo(ContactBulkCandidato? Contacto, string? Duda = null, string? Aviso = null);

/// <summary>
/// Busca el contacto de una fila: documento, luego telefono o correo, luego nombre exacto. Nunca adivina: si hay dos
/// posibles, o el telefono es de alguien con otro nombre, lo dice. Pura, sobre lo ya cargado en memoria.
/// </summary>
public sealed class ContactBulkIndice
{
    private readonly Dictionary<Guid, ContactBulkCandidato> _id = [];
    private readonly Dictionary<string, List<ContactBulkCandidato>> _doc = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ContactBulkCandidato>> _tel = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ContactBulkCandidato>> _correo = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ContactBulkCandidato>> _nombre = new(StringComparer.Ordinal);

    public ContactBulkIndice(IEnumerable<ContactBulkCandidato>? contactos = null)
    {
        foreach (var c in contactos ?? []) { Agregar(c); }
    }

    public void Agregar(ContactBulkCandidato c)
    {
        _id[c.Id] = c;
        Poner(_doc, ContactBulkClaves.Documento(c.Documento), c);
        Poner(_tel, ContactBulkClaves.Telefono(c.Telefono), c);
        Poner(_correo, ContactBulkClaves.Correo(c.Email), c);
        Poner(_nombre, ContactBulkCampos.Norma(c.Nombre), c);
    }

    private static void Poner(Dictionary<string, List<ContactBulkCandidato>> d, string? k, ContactBulkCandidato c)
    {
        if (string.IsNullOrEmpty(k)) { return; }
        if (!d.TryGetValue(k, out var l)) { d[k] = l = []; }
        l.Add(c);
    }

    public ContactBulkCandidato? PorId(Guid id) => _id.GetValueOrDefault(id);

    public IReadOnlyList<ContactBulkCandidato> PorDocumento(string? doc) => Lista(_doc, doc);

    public ContactBulkHallazgo Buscar(ContactBulkFila f)
    {
        if (f.Doc is { } doc && PorDocumento(doc) is { Count: > 0 } porDoc)
        {
            return Elegir(Preferir(porDoc, f.Tipo), f, $"el documento {doc}");
        }

        string? aviso = null;
        var porDato = Lista(_tel, f.Tel).Concat(Lista(_correo, f.Correo)).Distinct().ToList();
        if (porDato.Count > 0)
        {
            var dato = Lista(_tel, f.Tel).Count > 0 ? "el telefono" : "el correo";
            // Con otro documento es otra persona, aunque compartan el telefono de la oficina.
            var otroDoc = porDato.Where(c => OtroDocumento(c, f.Doc)).ToList();
            if (otroDoc.FirstOrDefault(c => f.Nombre is not null && ContactBulkCampos.Norma(c.Nombre) == ContactBulkCampos.Norma(f.Nombre)) is { } mismo)
            {
                return new(null, $"{dato} y el nombre son de '{mismo.Nombre}', pero con otro documento ({mismo.Documento})");
            }
            if (otroDoc.Count > 0) { aviso = $"comparte {dato} con '{otroDoc[0].Nombre}'"; }
            // Una empresa y su contacto suelen compartir telefono y correo: solo cuenta el que es del mismo tipo.
            var posibles = porDato.Except(otroDoc).Where(c => f.Tipo is null || c.Tipo == f.Tipo).ToList();
            if (posibles.Count > 0)
            {
                var parecidos = posibles.Where(c => ContactBulkClaves.Parecidos(c.Nombre, f.Nombre)).ToList();
                return parecidos.Count == 0
                    ? new(null, $"{dato} ya es de '{posibles[0].Nombre}', que tiene otro nombre; agrega el documento o el id si son personas distintas o la misma")
                    : Elegir(parecidos, f, dato);
            }
        }

        // Sin coincidencias por dato, el mismo nombre exacto: asi se le pone el NIT a una empresa que solo tenia nombre.
        if (f.Nombre is null) { return new(null, null, aviso); }
        var porNombre = Lista(_nombre, ContactBulkCampos.Norma(f.Nombre)).Where(c => f.Tipo is null || c.Tipo == f.Tipo).ToList();
        if (porNombre.Count == 0) { return new(null, null, aviso); }
        if (porNombre.All(c => OtroDocumento(c, f.Doc)))
        {
            return new(null, $"ya existe '{porNombre[0].Nombre}' con otro documento ({porNombre[0].Documento})");
        }
        var mismos = porNombre.Where(c => !OtroDocumento(c, f.Doc)).ToList();
        if (mismos.Count == 1 && mismos[0].Tipo == TerceroTipo.Persona && OtroDato(mismos[0], f))
        {
            return new(null, "ya existe una persona con ese nombre y otros datos de contacto; agrega el documento o el id");
        }
        var h = Elegir(mismos, f, "el nombre");
        return h.Contacto is null || (f.Doc is null && f.Tel is null && f.Correo is null) ? h : h with { Aviso = "se reconocio por el nombre" };
    }

    /// <summary>Empresa de una persona: por id, documento o nombre exacto.</summary>
    public (ContactBulkCandidato? Empresa, bool Varias) BuscarEmpresa(string texto) => BuscarTexto(texto, TerceroTipo.Empresa);

    public (ContactBulkCandidato? Contacto, bool Varios) BuscarTexto(string texto, TerceroTipo? tipo)
    {
        if (Guid.TryParse(texto, out var id) && PorId(id) is { } d && (tipo is null || d.Tipo == tipo)) { return (d, false); }
        foreach (var l in new[] { PorDocumento(ContactBulkClaves.Documento(texto)), Lista(_nombre, ContactBulkCampos.Norma(texto)) })
        {
            var vivos = l.Where(c => (tipo is null || c.Tipo == tipo) && c.Estado != TerceroEstado.Inactivo).ToList();
            if (vivos.Count == 1) { return (vivos[0], false); }
            if (vivos.Count > 1) { return (null, true); }
        }
        return (null, false);
    }

    private static ContactBulkHallazgo Elegir(IReadOnlyList<ContactBulkCandidato> l, ContactBulkFila f, string por)
    {
        if (l.Count > 1 && l.Where(c => c.Estado != TerceroEstado.Inactivo).ToList() is { Count: > 0 } vivos) { l = vivos; }
        if (l.Count > 1 && f.Nombre is not null && l.Where(c => ContactBulkCampos.Norma(c.Nombre) == ContactBulkCampos.Norma(f.Nombre)).ToList() is { Count: 1 } igual) { l = igual; }
        return l.Count == 1 ? new(l[0]) : new(null, $"hay {l.Count} contactos con {por}: {string.Join(", ", l.Take(3).Select(c => $"'{c.Nombre}'"))}; usa el id");
    }

    private static List<ContactBulkCandidato> Preferir(IReadOnlyList<ContactBulkCandidato> l, TerceroTipo? tipo)
        => l.Where(c => c.Tipo == tipo).ToList() is { Count: > 0 } x ? x : l.ToList();

    private static bool OtroDocumento(ContactBulkCandidato c, string? doc)
        => doc is not null && ContactBulkClaves.Documento(c.Documento) is { } d && d != doc;

    private static bool OtroDato(ContactBulkCandidato c, ContactBulkFila f)
        => (f.Tel is not null && ContactBulkClaves.Telefono(c.Telefono) is { } t && t != f.Tel)
            || (f.Correo is not null && ContactBulkClaves.Correo(c.Email) is { } m && m != f.Correo);

    private static IReadOnlyList<ContactBulkCandidato> Lista(Dictionary<string, List<ContactBulkCandidato>> d, string? k)
        => !string.IsNullOrEmpty(k) && d.TryGetValue(k, out var l) ? l : [];
}

/// <summary>
/// Lee y escribe los campos de un <see cref="Tercero"/> por su nombre, incluida la ficha. Es el unico que aplica una fila,
/// tanto al simular (sobre una copia) como al guardar, y el que la deshace: asi la simulacion no puede prometer otra cosa.
/// </summary>
public sealed class ContactBulkEditor
{
    // Claves internas que no son columnas del archivo.
    internal const string VendedorLibre = "vendedor_texto";

    private readonly Tercero _t;
    private readonly JsonObject? _fichas;
    private bool _cambioFicha;

    public ContactBulkEditor(Tercero t)
    {
        _t = t;
        try { _fichas = string.IsNullOrWhiteSpace(t.FichasJson) ? new JsonObject() : JsonNode.Parse(t.FichasJson) as JsonObject; }
        catch (JsonException) { _fichas = null; }
    }

    public Dictionary<string, string?> Antes { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, string?> Despues { get; } = new(StringComparer.Ordinal);
    /// <summary>Datos del archivo que no entraron porque el contacto ya tenia otro valor (modo "solo llenar vacios").</summary>
    public int Conservados { get; private set; }

    public string? Leer(string campo)
    {
        switch (campo)
        {
            case ContactBulkCampos.Nombre: return _t.Nombre;
            case ContactBulkCampos.Identificacion: return _t.IdValor;
            case ContactBulkCampos.TipoIdentificacion: return _t.IdTipo.ToString();
            case ContactBulkCampos.Telefono: return _t.Telefono;
            case ContactBulkCampos.Email: return _t.Email;
            case ContactBulkCampos.Ciudad: return _t.Ciudad;
            case ContactBulkCampos.Sector: return _t.Sector;
            case ContactBulkCampos.Cargo: return _t.Cargo;
            case ContactBulkCampos.Estado: return _t.Estado.ToString();
            case ContactBulkCampos.Perfiles: return _t.Perfiles == TerceroPerfil.Ninguno ? null : _t.Perfiles.ToString();
            case ContactBulkCampos.Vendedor: return _t.VendedorAsesorId?.ToString();
            case VendedorLibre: return _t.Vendedor;
            case ContactBulkCampos.Empresa: return _t.EmpresaId?.ToString();
        }
        var (ficha, clave) = Partir(campo);
        return _fichas?[ficha] is JsonObject o && o[clave] is { } n
            ? n is JsonValue v && v.TryGetValue<string>(out var s) ? s : n.ToJsonString()
            : null;
    }

    private void Escribir(string campo, string? valor)
    {
        switch (campo)
        {
            case ContactBulkCampos.Nombre: _t.Nombre = valor ?? _t.Nombre; return;
            case ContactBulkCampos.Identificacion: _t.IdValor = valor; return;
            case ContactBulkCampos.TipoIdentificacion: _t.IdTipo = Enum.TryParse<TerceroIdTipo>(valor, out var it) ? it : _t.IdTipo; return;
            case ContactBulkCampos.Telefono: _t.Telefono = valor; return;
            case ContactBulkCampos.Email: _t.Email = valor; return;
            case ContactBulkCampos.Ciudad: _t.Ciudad = valor; return;
            case ContactBulkCampos.Sector: _t.Sector = valor; return;
            case ContactBulkCampos.Cargo: _t.Cargo = valor; return;
            case ContactBulkCampos.Estado: _t.Estado = Enum.TryParse<TerceroEstado>(valor, out var es) ? es : _t.Estado; return;
            case ContactBulkCampos.Perfiles: _t.Perfiles = Enum.TryParse<TerceroPerfil>(valor, out var pe) ? pe : TerceroPerfil.Ninguno; return;
            case ContactBulkCampos.Vendedor: _t.VendedorAsesorId = Guid.TryParse(valor, out var a) ? a : null; return;
            case VendedorLibre: _t.Vendedor = valor; return;
            case ContactBulkCampos.Empresa: _t.EmpresaId = Guid.TryParse(valor, out var e) ? e : null; return;
        }
        if (_fichas is null) { return; }
        var (ficha, clave) = Partir(campo);
        if (_fichas[ficha] is not JsonObject o) { _fichas[ficha] = o = new JsonObject(); }
        if (valor is null) { o.Remove(clave); } else { o[clave] = valor; }
        _cambioFicha = true;
    }

    private static (string Ficha, string Clave) Partir(string campo)
    {
        var i = campo.IndexOf('.');
        return i < 0 ? (campo, campo) : (campo[..i], campo[(i + 1)..]);
    }

    /// <summary>Cambia un campo y anota el valor anterior. True si de verdad cambio.</summary>
    internal bool Cambiar(string campo, string? valor)
    {
        var actual = Leer(campo);
        if (string.Equals(actual, valor, StringComparison.Ordinal)) { return false; }
        Antes.TryAdd(campo, actual);
        Despues[campo] = valor;
        Escribir(campo, valor);
        return true;
    }

    /// <summary>
    /// Aplica los valores de la fila. Sin <paramref name="reemplazar"/> solo entra lo que hoy esta en blanco. Devuelve los
    /// problemas (la ficha no se pudo leer); en ese caso no se debe guardar.
    /// </summary>
    public string? Aplicar(IReadOnlyDictionary<string, string> valores, bool reemplazar)
    {
        if (_fichas is null && valores.Keys.Any(k => k.Contains('.', StringComparison.Ordinal))) { return "la ficha del contacto no se puede leer: abrelo y guardalo primero"; }
        foreach (var (campo, valor) in valores)
        {
            switch (campo)
            {
                // Va junto con el documento: solo, no dice nada.
                case ContactBulkCampos.TipoIdentificacion: continue;
                case ContactBulkCampos.Estado:
                    if (_t.Estado != TerceroEstado.Inactivo && reemplazar) { Cambiar(campo, valor); }
                    continue;
                case ContactBulkCampos.Perfiles:
                    // Un perfil nunca se quita por carga: se suma.
                    if (Enum.TryParse<TerceroPerfil>(valor, out var p) && (reemplazar || _t.Perfiles == TerceroPerfil.Ninguno)) { Cambiar(campo, (_t.Perfiles | p).ToString()); }
                    continue;
                case ContactBulkCampos.Sector when _t.Tipo != TerceroTipo.Empresa: continue;
                case ContactBulkCampos.Cargo when _t.Tipo != TerceroTipo.Persona: continue;
                case ContactBulkCampos.Vendedor when !string.IsNullOrWhiteSpace(_t.Vendedor) && _t.VendedorAsesorId is null:
                    if (!reemplazar) { Conservados++; continue; }
                    if (Cambiar(campo, valor)) { Cambiar(VendedorLibre, null); }
                    continue;
            }
            var actual = Leer(campo);
            if (Igual(campo, actual, valor)) { continue; }
            if (!string.IsNullOrWhiteSpace(actual) && !reemplazar) { Conservados++; continue; }
            if (!Cambiar(campo, valor)) { continue; }
            if (campo == ContactBulkCampos.Identificacion)
            {
                var idTipo = valores.GetValueOrDefault(ContactBulkCampos.TipoIdentificacion)
                    ?? (_t.Tipo == TerceroTipo.Empresa ? nameof(TerceroIdTipo.Nit) : nameof(TerceroIdTipo.Identificacion));
                Cambiar(ContactBulkCampos.TipoIdentificacion, idTipo);
            }
            // El Directorio Modular muestra la ficha, no la columna: su seccion publica va al dia con ella.
            if (_t.DirectoryEngine == DirectoryEngine.Modular && _fichas is not null && ContactBulkCampos.EspejoDe(campo, _t.Tipo) is { } espejo) { Cambiar(espejo, valor); }
        }
        return null;
    }

    private static bool Igual(string campo, string? a, string b) => campo switch
    {
        ContactBulkCampos.Telefono => ContactBulkClaves.Telefono(a) is { } t && t == ContactBulkClaves.Telefono(b),
        ContactBulkCampos.Email => string.Equals(a?.Trim(), b, StringComparison.OrdinalIgnoreCase),
        ContactBulkCampos.Identificacion => ContactBulkClaves.Documento(a) is { } d && d == ContactBulkClaves.Documento(b),
        _ => string.Equals(a?.Trim(), b, StringComparison.Ordinal)
    };

    /// <summary>Devuelve cada campo a su valor anterior, salvo los que alguien cambio despues de la carga. (repuestos, conservados)</summary>
    public (int Repuestos, int Conservados) Deshacer(IReadOnlyDictionary<string, string?> antes, IReadOnlyDictionary<string, string?> despues)
    {
        int si = 0, no = 0;
        foreach (var (campo, puesto) in despues)
        {
            if (!string.Equals(Leer(campo), puesto, StringComparison.Ordinal)) { no++; continue; }
            Escribir(campo, antes.GetValueOrDefault(campo));
            si++;
        }
        Guardar();
        return (si, no);
    }

    /// <summary>Pasa la ficha editada al contacto. Llamar al terminar de aplicar.</summary>
    public void Guardar()
    {
        if (_cambioFicha && _fichas is not null) { _t.FichasJson = _fichas.ToJsonString(); }
    }
}
