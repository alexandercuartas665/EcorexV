using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Historicos;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Directorio.CargaMasiva;

/// <summary>Lo que hace falta de la base para validar valores: campos de la ficha, listas del Contenedor y asesores.</summary>
/// <param name="Listas">Por campo ("ficha.clave"): etiqueta normalizada -> Id de fila. Vacio = la etiqueta se repite.</param>
/// <param name="Asesores">Nombre normalizado -> asesor activo.</param>
public sealed record ContactBulkCatalogo(
    IReadOnlyDictionary<string, TerceroFieldDto> Campos,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, Guid>> Listas,
    IReadOnlyDictionary<string, (Guid Id, string Nombre)> Asesores);

/// <summary>Una fila ya validada. <see cref="Valores"/> trae solo lo que el archivo trae lleno, normalizado.</summary>
public sealed class ContactBulkFila
{
    public required int Fila { get; init; }
    public Dictionary<string, string> Valores { get; } = new(StringComparer.Ordinal);
    public List<string> Errores { get; } = [];
    public List<string> Avisos { get; } = [];
    public Guid? Id { get; set; }
    /// <summary>Empresa o persona segun el archivo (columna, valor fijo o lo que se deduce de la fila). Null = no se sabe.</summary>
    public TerceroTipo? Tipo { get; set; }
    /// <summary>Empresa de la persona tal como viene: nombre, NIT o id.</summary>
    public string? EmpresaTexto { get; set; }
    /// <summary>Campos que apuntan a otro contacto del Directorio, por resolver: campo -> texto.</summary>
    public Dictionary<string, string> Referencias { get; } = new(StringComparer.Ordinal);

    public string? Nombre => Valores.GetValueOrDefault(ContactBulkCampos.Nombre);
    public string? Doc => ContactBulkClaves.Documento(Valores.GetValueOrDefault(ContactBulkCampos.Identificacion));
    public string? Tel => ContactBulkClaves.Telefono(Valores.GetValueOrDefault(ContactBulkCampos.Telefono));
    public string? Correo => ContactBulkClaves.Correo(Valores.GetValueOrDefault(ContactBulkCampos.Email));
}

/// <summary>Formas comparables de documento, telefono, correo y nombre.</summary>
public static partial class ContactBulkClaves
{
    /// <summary>Sin puntos ni espacios y sin el digito de verificacion: "900.123.456-7" y "900123456" son el mismo.</summary>
    public static string? Documento(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        var t = s.Trim().Replace(".", "").Replace(" ", "").Replace(",", "");
        var dv = ConDigito().Match(t);
        if (dv.Success) { t = dv.Groups[1].Value; }
        t = t.Replace("-", "").ToUpperInvariant();
        return t.Length == 0 ? null : t;
    }

    /// <summary>Ultimos 10 digitos (absorbe el prefijo del pais). Con menos de 7 no identifica a nadie.</summary>
    public static string? Telefono(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        var d = new string(s.Where(char.IsAsciiDigit).ToArray());
        return d.Length < 7 ? null : d.Length > 10 ? d[^10..] : d;
    }

    public static string? Correo(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim().ToLowerInvariant();

    private static readonly HashSet<string> Comunes = new(StringComparer.Ordinal)
    {
        "sas", "ltda", "cia", "del", "las", "los", "por", "con", "the", "inc", "llc", "corp", "compania", "empresa", "grupo"
    };

    /// <summary>Dos nombres se parecen si comparten al menos una palabra con peso ("Ana Perez" y "Perez Ana Maria").</summary>
    public static bool Parecidos(string? a, string? b)
    {
        var na = ContactBulkCampos.Norma(a);
        var nb = ContactBulkCampos.Norma(b);
        if (na.Length == 0 || nb.Length == 0 || na == nb) { return true; }
        // Un "nombre" que es un numero (contacto guardado desde WhatsApp sin nombre) no contradice a nadie.
        if (!na.Any(char.IsLetter) || !nb.Any(char.IsLetter)) { return true; }
        var pa = na.Split(' ').Where(p => p.Length > 2 && !Comunes.Contains(p)).ToHashSet(StringComparer.Ordinal);
        return nb.Split(' ').Any(pa.Contains);
    }

    [GeneratedRegex(@"^(\d{6,})-\d$")]
    private static partial Regex ConDigito();
}

/// <summary>Validacion estricta de los valores de una fila: lo que no se entiende es un error de la fila, nunca se adivina.</summary>
public static class ContactBulkValores
{
    private static readonly string[] FormatosFecha = ["yyyy-MM-dd", "yyyy/MM/dd", "d/M/yyyy", "d-M-yyyy", "d.M.yyyy", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-dd HH:mm:ss", "d/M/yyyy HH:mm:ss"];

    public static ContactBulkFila Validar(int numero, IReadOnlyDictionary<string, string> datos, ContactBulkCatalogo cat)
    {
        var f = new ContactBulkFila { Fila = numero };
        foreach (var (campo, crudo) in datos)
        {
            var v = crudo.Trim();
            if (v.Length == 0) { continue; }
            if (campo.Contains('.', StringComparison.Ordinal)) { DeFicha(f, campo, v, cat); }
            else { DeBase(f, campo, v, cat); }
        }
        return f;
    }

    private static void DeBase(ContactBulkFila f, string campo, string v, ContactBulkCatalogo cat)
    {
        void Texto(int max)
        {
            if (v.Length > max) { f.Errores.Add($"{campo}: no puede pasar de {max} caracteres"); }
            else { f.Valores[campo] = v; }
        }

        switch (campo)
        {
            case ContactBulkCampos.Id:
                if (Guid.TryParse(v, out var id)) { f.Id = id; } else { f.Errores.Add($"id: '{Corto(v)}' no es un id de contacto"); }
                break;
            case ContactBulkCampos.Nombre: Texto(200); break;
            case ContactBulkCampos.Ciudad: Texto(120); break;
            case ContactBulkCampos.Sector or ContactBulkCampos.Cargo: Texto(150); break;
            case ContactBulkCampos.Identificacion: Texto(100); break;
            case ContactBulkCampos.Empresa: f.EmpresaTexto = v; break;
            case ContactBulkCampos.Tipo:
                f.Tipo = ContactBulkCampos.Norma(v) switch
                {
                    "empresa" or "organizacion" or "compania" or "juridica" or "persona juridica" => TerceroTipo.Empresa,
                    "persona" or "persona natural" or "natural" or "contacto" => TerceroTipo.Persona,
                    _ => null
                };
                if (f.Tipo is null) { f.Errores.Add($"tipo: '{Corto(v)}' no vale; usa empresa o persona"); }
                break;
            case ContactBulkCampos.TipoIdentificacion:
                TerceroIdTipo? it = ContactBulkCampos.Norma(v) switch
                {
                    "nit" or "rut" => TerceroIdTipo.Nit,
                    "identificacion" or "cedula" or "cc" or "c c" or "ce" or "ti" or "pasaporte" or "cedula de ciudadania" or "cedula de extranjeria" => TerceroIdTipo.Identificacion,
                    "correo" or "email" => TerceroIdTipo.Correo,
                    "telefono" => TerceroIdTipo.Telefono,
                    "ninguno" => TerceroIdTipo.Ninguno,
                    _ => null
                };
                if (it is null) { f.Errores.Add($"tipo_identificacion: '{Corto(v)}' no vale; usa nit, cedula, correo o telefono"); }
                else { f.Valores[campo] = it.Value.ToString(); }
                break;
            case ContactBulkCampos.Estado:
                TerceroEstado? es = ContactBulkCampos.Norma(v) switch
                {
                    "activo" => TerceroEstado.Activo,
                    "prospecto" => TerceroEstado.Prospecto,
                    _ => null
                };
                if (es is null) { f.Errores.Add($"estado: '{Corto(v)}' no vale; usa activo o prospecto"); }
                else { f.Valores[campo] = es.Value.ToString(); }
                break;
            case ContactBulkCampos.Perfiles:
                var perfil = TerceroPerfil.Ninguno;
                foreach (var p in v.Split([',', ';', '|', '/'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (Enum.TryParse<TerceroPerfil>(ContactBulkCampos.Norma(p), true, out var uno) && Enum.IsDefined(uno) && uno != TerceroPerfil.Ninguno) { perfil |= uno; }
                    else { f.Errores.Add($"perfiles: '{Corto(p)}' no vale; usa cliente, sospechoso, proveedor o empleado"); }
                }
                if (perfil != TerceroPerfil.Ninguno) { f.Valores[campo] = perfil.ToString(); }
                break;
            case ContactBulkCampos.Vendedor:
                if (cat.Asesores.TryGetValue(ContactBulkCampos.Norma(v), out var asesor)) { f.Valores[campo] = asesor.Id.ToString(); }
                else { f.Errores.Add($"vendedor: no hay un asesor activo llamado '{Corto(v)}'"); }
                break;
            case ContactBulkCampos.Telefono: PonerTelefono(f, campo, "telefono", v); break;
            case ContactBulkCampos.Email: PonerCorreo(f, campo, "email", v); break;
        }
    }

    private static void DeFicha(ContactBulkFila f, string campo, string v, ContactBulkCatalogo cat)
    {
        if (!cat.Campos.TryGetValue(campo, out var def)) { f.Errores.Add($"{campo}: el campo ya no existe"); return; }
        var nombre = def.Label;
        switch (def.FieldType)
        {
            case TerceroFieldType.Number or TerceroFieldType.Currency:
                if (Numero(v) is { } n) { f.Valores[campo] = n; } else { f.Errores.Add($"{nombre}: '{Corto(v)}' no es un numero"); }
                break;
            case TerceroFieldType.Date:
                if (DateTime.TryParseExact(v, FormatosFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) && fecha.Year is > 1900 and < 2200)
                {
                    f.Valores[campo] = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                }
                else { f.Errores.Add($"{nombre}: '{Corto(v)}' no es una fecha; usa 2026-12-31"); }
                break;
            case TerceroFieldType.Checkbox:
                var si = ContactBulkCampos.Norma(v);
                if (si is "si" or "true" or "1" or "x" or "verdadero" or "s" or "yes") { f.Valores[campo] = "true"; }
                else if (si is "no" or "false" or "0" or "falso" or "n") { f.Valores[campo] = "false"; }
                else { f.Errores.Add($"{nombre}: '{Corto(v)}' no vale; usa si o no"); }
                break;
            case TerceroFieldType.Phone: PonerTelefono(f, campo, nombre, v); break;
            case TerceroFieldType.Email: PonerCorreo(f, campo, nombre, v); break;
            case TerceroFieldType.Select:
                if (Opcion(def, v) is { } op) { f.Valores[campo] = op; }
                else { f.Errores.Add($"{nombre}: '{Corto(v)}' no esta en la lista{Muestra(def)}"); }
                break;
            case TerceroFieldType.MultiSelect:
                var varias = v.Split([';', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
                if (varias.Count == 1 && Opcion(def, varias[0]) is null) { varias = v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList(); }
                var buenas = new List<string>();
                foreach (var x in varias)
                {
                    if (Opcion(def, x) is { } o) { if (!buenas.Contains(o)) { buenas.Add(o); } }
                    else { f.Errores.Add($"{nombre}: '{Corto(x)}' no esta en la lista{Muestra(def)}"); }
                }
                if (buenas.Count > 0) { f.Valores[campo] = JsonSerializer.Serialize(buenas, ContactBulkJson.Opciones); }
                break;
            case TerceroFieldType.Lookup:
                var lista = cat.Listas.GetValueOrDefault(campo);
                if (lista is not null && lista.TryGetValue(ContactBulkCampos.Norma(v), out var fila))
                {
                    if (fila == Guid.Empty) { f.Errores.Add($"{nombre}: hay varios '{Corto(v)}' en la lista"); }
                    else { f.Valores[campo] = fila.ToString(); }
                }
                else if (lista is not null && Guid.TryParse(v, out var directo) && lista.Values.Contains(directo)) { f.Valores[campo] = directo.ToString(); }
                else { f.Errores.Add($"{nombre}: '{Corto(v)}' no esta en la lista"); }
                break;
            case TerceroFieldType.Asesor:
                if (cat.Asesores.TryGetValue(ContactBulkCampos.Norma(v), out var a)) { f.Valores[campo] = a.Nombre; }
                else { f.Errores.Add($"{nombre}: no hay un asesor activo llamado '{Corto(v)}'"); }
                break;
            case TerceroFieldType.DirectoryLookup: f.Referencias[campo] = v; break;
            default: f.Valores[campo] = v; break;
        }
    }

    /// <summary>Si el archivo no dice el tipo, se toma de lo que solo tiene uno de los dos.</summary>
    public static void Deducir(ContactBulkFila f)
    {
        f.Tipo ??= f.EmpresaTexto is not null || f.Valores.ContainsKey(ContactBulkCampos.Cargo) ? TerceroTipo.Persona
            : f.Valores.GetValueOrDefault(ContactBulkCampos.TipoIdentificacion) == nameof(TerceroIdTipo.Nit) || f.Valores.ContainsKey(ContactBulkCampos.Sector) ? TerceroTipo.Empresa
            : f.Valores.GetValueOrDefault(ContactBulkCampos.TipoIdentificacion) == nameof(TerceroIdTipo.Identificacion) ? TerceroTipo.Persona
            : null;
    }

    private static void PonerTelefono(ContactBulkFila f, string campo, string nombre, string v)
    {
        // "300 123 4567 / 310 765 4321" o "6012345 ext 12": se usa el primero.
        var partes = Regex.Split(v, @"[/;,|]|\s+(?:ext|y|o)\.?\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1))
            .Select(p => new string(p.Where(char.IsAsciiDigit).ToArray())).Where(p => p.Length > 0).ToList();
        if (partes.Count == 0 || partes[0].Length is < 7 or > 15) { f.Errores.Add($"{nombre}: '{Corto(v)}' no es un telefono"); return; }
        if (partes.Count > 1) { f.Avisos.Add($"{nombre}: traia varios numeros, se usa el primero ({partes[0]})"); }
        f.Valores[campo] = partes[0];
    }

    private static void PonerCorreo(ContactBulkFila f, string campo, string nombre, string v)
    {
        var partes = v.Split([';', ',', ' ', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (partes.Length == 0 || partes[0].Length > 200 || !MailAddress.TryCreate(partes[0], out var m) || m.Address != partes[0] || !m.Host.Contains('.', StringComparison.Ordinal))
        {
            f.Errores.Add($"{nombre}: '{Corto(v)}' no es un correo");
            return;
        }
        if (partes.Length > 1) { f.Avisos.Add($"{nombre}: traia varios correos, se usa el primero ({partes[0]})"); }
        f.Valores[campo] = partes[0];
    }

    /// <summary>"1.234.567,89", "1,234,567.89" o "1234.5". Con un solo separador y tres cifras despues ("1.234") es de miles.</summary>
    internal static string? Numero(string v)
    {
        // "0.125" y "0,125" nunca son miles.
        var t = v.Trim();
        var coma = t.StartsWith("0,", StringComparison.Ordinal) || (!t.StartsWith("0.", StringComparison.Ordinal) && HistoricoInterprete.DetectarComaDecimal([t]));
        return HistoricoInterprete.TryNumero(t, coma, out var n) ? n.ToString("0.####", CultureInfo.InvariantCulture) : null;
    }

    private static IReadOnlyList<string> Opciones(TerceroFieldDto def)
        => DependentSelectOptions.TryParse(def.Options) is { } dep
            ? dep.Groups.Values.SelectMany(g => g).Distinct(StringComparer.Ordinal).ToList()
            : TerceroFieldDefaults.SelectOptions(def.Options);

    private static string? Opcion(TerceroFieldDto def, string v)
    {
        var n = ContactBulkCampos.Norma(v);
        return Opciones(def).FirstOrDefault(o => o == v) ?? Opciones(def).FirstOrDefault(o => ContactBulkCampos.Norma(o) == n);
    }

    private static string Muestra(TerceroFieldDto def)
    {
        var ops = Opciones(def);
        return ops.Count == 0 ? " (el campo no tiene opciones configuradas)" : $" ({string.Join(", ", ops.Take(6).Select(Corto))}{(ops.Count > 6 ? "..." : "")})";
    }

    internal static string Corto(string s) => s.Length <= 60 ? s : s[..60] + "...";
}
