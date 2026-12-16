using System.Globalization;
using System.Text;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Directorio.CargaMasiva;

public sealed record ContactBulkIgnorada(string Columna, string Motivo);

/// <param name="Campos">Campo de cada columna del archivo, en orden. Null = no se usa.</param>
/// <param name="DeEmpresas">El archivo solo trae nombres de empresa: las filas sin tipo son empresas.</param>
public sealed record ContactBulkColumnas(IReadOnlyList<string?> Campos, IReadOnlyList<ContactBulkIgnorada> Ignoradas, bool DeEmpresas);

/// <summary>Campos base de un contacto en una carga masiva y como se reconocen sus columnas. Los de la ficha se nombran "ficha.clave".</summary>
public static class ContactBulkCampos
{
    public const string Id = "id", Nombre = "nombre", Tipo = "tipo", Identificacion = "identificacion",
        TipoIdentificacion = "tipo_identificacion", Telefono = "telefono", Email = "email", Ciudad = "ciudad", Sector = "sector",
        Cargo = "cargo", Estado = "estado", Perfiles = "perfiles", Vendedor = "vendedor", Empresa = "empresa";

    public static readonly IReadOnlyList<string> Base =
    [
        Id, Nombre, Tipo, Identificacion, TipoIdentificacion, Telefono, Email, Ciudad, Sector, Cargo, Estado, Perfiles, Vendedor, Empresa
    ];

    private static readonly Dictionary<string, string> Alias = Armar(
        (Id, "id contacto, contacto id, tercero id, id tercero, guid"),
        (Nombre, "nombres, nombre completo, nombre y apellido, nombres y apellidos, nombre contacto, nombre del contacto, contacto, cliente, " +
            "nombre cliente, nombre del cliente, tercero, persona, name, full name, proveedor"),
        (Tipo, "tipo contacto, tipo de contacto, tipo tercero, tipo de tercero, tipo persona, naturaleza"),
        (Identificacion, "nit, cedula, cc, documento, numero documento, numero de documento, no documento, numero identificacion, " +
            "numero de identificacion, numeroid, numero id, nit cc, nit cedula, rut, dni, ruc"),
        (TipoIdentificacion, "tipoid, tipo id, tipo documento, tipo de documento, tipo de identificacion"),
        (Telefono, "celular, movil, whatsapp, telefono celular, telefono movil, numero telefono, numero de telefono, numero celular, " +
            "numero de celular, tel, telefono contacto, telefono empresa, telefono 1, phone, mobile, numero whatsapp"),
        (Email, "correo, correo electronico, e mail, mail, correo contacto, correo del contacto, email contacto"),
        (Ciudad, "municipio, city"),
        (Sector, "industria, sector industria, actividad economica"),
        (Cargo, "puesto, rol, title, job title"),
        (Perfiles, "perfil"),
        (Vendedor, "asesor, comercial, comercial responsable, vendedor asignado, asesor comercial"),
        (Empresa, "nombre empresa, nombre de la empresa, razon social, compania, organizacion, company, nit empresa, nit de la empresa"));

    /// <summary>Claves de la seccion publica del Directorio Modular que son espejo de un campo base.</summary>
    private static readonly Dictionary<string, string> Espejo = new(StringComparer.Ordinal)
    {
        ["nombre_empresa"] = Nombre,
        ["contacto"] = Nombre,
        ["ide"] = Identificacion,
        ["correo"] = Email,
        ["correo_contacto"] = Email,
        ["ciudad"] = Ciudad,
        ["cargo"] = Cargo,
        ["telefono_empresa"] = Telefono,
        ["telefono_contacto"] = Telefono
    };

    /// <summary>Datos que pone el sistema al crear: nunca se cargan.</summary>
    private static readonly HashSet<string> DelSistema = new(StringComparer.Ordinal) { "codigo", "fecha_creacion", "usuario_creador" };

    /// <summary>Columnas que agrega el reporte de errores: si el archivo corregido las trae, se saltan sin avisar.</summary>
    private static readonly HashSet<string> DelReporte = new(StringComparer.Ordinal) { "fila", "resultado", "motivo", "aviso" };

    private static readonly string Publica = DirectorioModularDefaults.SeccionKey("publica");

    private static Dictionary<string, string> Armar(params (string Campo, string Nombres)[] def)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var c in Base) { d[Norma(c)] = c; }
        foreach (var (campo, nombres) in def) { foreach (var n in nombres.Split(',')) { d.TryAdd(Norma(n), campo); } }
        return d;
    }

    /// <summary>Minusculas, sin tildes y con un solo espacio entre palabras: para comparar encabezados, nombres y opciones.</summary>
    public static string Norma(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return string.Empty; }
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) { continue; }
            if (char.IsLetterOrDigit(ch)) { sb.Append(char.ToLowerInvariant(ch)); }
            else if (sb.Length > 0 && sb[^1] != ' ') { sb.Append(' '); }
        }
        return sb.ToString().TrimEnd();
    }

    public static bool Escribible(TerceroFieldDto f)
        => f.FieldType is not (TerceroFieldType.Separator or TerceroFieldType.Calculated or TerceroFieldType.Table)
            && !(f.FichaKey == Publica && DelSistema.Contains(f.FieldKey));

    public static string ClaveDe(TerceroFieldDto f) => $"{f.FichaKey}.{f.FieldKey}";

    /// <summary>Campo al que va un nombre: uno base, uno de la ficha ("ficha.clave") o null con el motivo.</summary>
    public static (string? Campo, string? Motivo) Resolver(string nombre, IReadOnlyList<TerceroFieldDto> defs)
    {
        var n = Norma(nombre);
        if (Alias.TryGetValue(n, out var b)) { return (b, null); }
        var hits = defs.Where(f => string.Equals(ClaveDe(f), nombre.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (hits.Count == 0) { hits = defs.Where(f => Norma(f.FieldKey) == n).ToList(); }
        if (hits.Count == 0) { hits = defs.Where(f => Norma(f.Label) == n).ToList(); }
        if (hits.Count == 0) { return (null, "no existe ese campo"); }
        if (hits.Count > 1) { return (null, "esta en varias fichas; usa " + string.Join(" o ", hits.Select(ClaveDe))); }
        var f0 = hits[0];
        if (f0.FichaKey == Publica && Espejo.TryGetValue(f0.FieldKey, out var esp)) { return (esp, null); }
        return Escribible(f0) ? (ClaveDe(f0), null) : (null, "ese campo lo calcula o lo pone el sistema");
    }

    /// <summary>Clave espejo en la seccion publica para un campo base, segun sea empresa o persona. Null = no tiene.</summary>
    public static string? EspejoDe(string campo, TerceroTipo tipo)
    {
        var empresa = tipo == TerceroTipo.Empresa;
        var k = campo switch
        {
            Nombre => empresa ? "nombre_empresa" : "contacto",
            Identificacion => "ide",
            Email => empresa ? "correo" : "correo_contacto",
            Ciudad => "ciudad",
            Cargo => empresa ? null : "cargo",
            Telefono => empresa ? "telefono_empresa" : "telefono_contacto",
            _ => null
        };
        return k is null ? null : $"{Publica}.{k}";
    }

    /// <summary>
    /// Reparte los encabezados entre los campos. Lo pedido a mano (<paramref name="pedidas"/>) manda; lo que no se
    /// reconoce se devuelve como ignorado con su motivo, para que quien carga lo corrija.
    /// </summary>
    public static ContactBulkColumnas Repartir(IReadOnlyList<string> encabezados, IReadOnlyDictionary<string, string>? pedidas,
        IReadOnlyList<TerceroFieldDto> defs)
    {
        var mapa = new string?[encabezados.Count];
        var ignoradas = new List<ContactBulkIgnorada>();
        var usados = new Dictionary<string, string>(StringComparer.Ordinal);
        var porNombre = (pedidas ?? new Dictionary<string, string>()).GroupBy(p => Norma(p.Key)).ToDictionary(g => g.Key, g => g.First().Value);

        void Asignar(int i, string campo)
        {
            if (usados.TryGetValue(campo, out var otra))
            {
                ignoradas.Add(new ContactBulkIgnorada(encabezados[i], $"la columna '{otra}' ya trae '{campo}'"));
                return;
            }
            usados[campo] = encabezados[i];
            mapa[i] = campo;
        }

        var pendientes = new List<int>();
        for (var i = 0; i < encabezados.Count; i++)
        {
            if (!porNombre.TryGetValue(Norma(encabezados[i]), out var destino)) { pendientes.Add(i); continue; }
            if (Norma(destino) is "ignorar" or "") { continue; }
            var (campo, motivo) = Resolver(destino, defs);
            if (campo is null) { ignoradas.Add(new ContactBulkIgnorada(encabezados[i], $"se pidio '{destino}': {motivo}")); }
            else { Asignar(i, campo); }
        }
        // Los nombres exactos primero: con "telefono" y "celular" gana "telefono" venga en el orden que venga.
        foreach (var i in pendientes.OrderBy(i => Base.Contains(Norma(encabezados[i]).Replace(' ', '_')) ? 0 : 1).ThenBy(i => i))
        {
            if (DelReporte.Contains(Norma(encabezados[i]))) { continue; }
            var (campo, motivo) = Resolver(encabezados[i], defs);
            if (campo is null) { ignoradas.Add(new ContactBulkIgnorada(encabezados[i], motivo!)); }
            else { Asignar(i, campo); }
        }

        // Solo viene el nombre de la empresa ("Razon social" sin columna de persona): el archivo es de empresas.
        var deEmpresas = false;
        if (!usados.ContainsKey(Nombre) && !usados.ContainsKey(Id) && !usados.ContainsKey(Cargo)
            && usados.TryGetValue(Empresa, out var columna) && !Norma(columna).Contains("nit", StringComparison.Ordinal))
        {
            mapa[Array.IndexOf(mapa, Empresa)] = Nombre;
            deEmpresas = true;
        }

        // Persona y empresa en la misma fila con un "NIT" suelto: casi siempre es el de la empresa. Ponerselo a la persona
        // seria un error que nadie veria, asi que se pide decirlo.
        if (usados.ContainsKey(Nombre) && usados.ContainsKey(Empresa) && !usados.ContainsKey(Tipo)
            && usados.TryGetValue(Identificacion, out var nit) && Norma(nit) == "nit" && !porNombre.ContainsKey("nit"))
        {
            mapa[Array.IndexOf(mapa, Identificacion)] = null;
            ignoradas.Add(new ContactBulkIgnorada(nit, "el archivo trae persona y empresa y no se sabe de quien es el NIT: " +
                "indicalo en 'columnas' (identificacion = de la persona; empresa = de la empresa)"));
        }
        return new ContactBulkColumnas(mapa, ignoradas, deEmpresas);
    }
}
