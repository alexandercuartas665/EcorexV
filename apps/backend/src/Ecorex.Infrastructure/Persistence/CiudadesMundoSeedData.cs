namespace Ecorex.Infrastructure.Persistence;

/// <summary>
/// Semilla de ciudades principales de los paises de GeoPaises.Todos distintos de Colombia (ADR-0243).
/// Lee el CSV embebido Persistence/Seed/ciudades-mundo.csv (formato "Pais;Nombre", lineas "#" = comentario),
/// generado desde GeoNames cities15000 (https://www.geonames.org, licencia CC BY 4.0): hasta 300 ciudades por
/// pais, las mas pobladas y siempre la capital; nombre = asciiname (convencion ASCII del proyecto).
/// </summary>
public static class CiudadesMundoSeedData
{
    public const string ResourceName = "Ecorex.Infrastructure.Seed.ciudades-mundo.csv";

    /// <summary>Pares (Pais, Nombre) del CSV embebido. Vacio si el recurso no esta.</summary>
    public static IReadOnlyList<(string Pais, string Nombre)> Leer()
    {
        using var stream = typeof(CiudadesMundoSeedData).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null) { return Array.Empty<(string, string)>(); }
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    /// <summary>Parsea el contenido del CSV; ignora lineas vacias, comentarios y filas mal formadas.</summary>
    public static IReadOnlyList<(string Pais, string Nombre)> Parse(string contenido)
    {
        var filas = new List<(string, string)>();
        foreach (var raw in contenido.Split('\n'))
        {
            var linea = raw.Trim();
            if (linea.Length == 0 || linea[0] == '#') { continue; }
            var sep = linea.IndexOf(';');
            if (sep <= 0 || sep == linea.Length - 1) { continue; }
            var pais = linea[..sep].Trim();
            var nombre = linea[(sep + 1)..].Trim();
            if (pais.Length == 0 || nombre.Length == 0 || nombre.Length > 160) { continue; }
            filas.Add((pais, nombre));
        }

        return filas;
    }
}
