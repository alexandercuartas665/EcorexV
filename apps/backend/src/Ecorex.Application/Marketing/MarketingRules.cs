using Ecorex.Domain.Entities;

namespace Ecorex.Application.Marketing;

/// <summary>
/// Reglas PURAS del Estudio de contenido (ADR-0217): transiciones de estado de una pieza, estado derivado de su
/// cola de publicaciones, composicion del texto y que medios admite cada canal. Sin BD: se prueban solas.
/// </summary>
public static class MarketingRules
{
    public const string FileModule = "marketing";

    public const long MaxImagenBytes = 20L * 1024 * 1024;
    public const long MaxVideoBytes = 500L * 1024 * 1024;

    /// <summary>Tope practico de un video en estados de WhatsApp (por encima suele fallar o recortarse).</summary>
    public const long MaxVideoEstadoBytes = 64L * 1024 * 1024;

    public static readonly string[] ImagenExt = [".jpg", ".jpeg", ".png", ".gif", ".webp"];
    public static readonly string[] VideoExt = [".mp4", ".m4v", ".mov", ".webm"];

    /// <summary>Etapas manuales del tablero (las que el usuario mueve a mano).</summary>
    public static readonly MarketingPostStatus[] Manuales =
        [MarketingPostStatus.Idea, MarketingPostStatus.EnDesarrollo, MarketingPostStatus.Listo];

    public static string Etiqueta(MarketingPostStatus s) => s switch
    {
        MarketingPostStatus.Idea => "Idea",
        MarketingPostStatus.EnDesarrollo => "En desarrollo",
        MarketingPostStatus.Listo => "Listo",
        MarketingPostStatus.Programado => "Programado",
        MarketingPostStatus.Publicado => "Publicado",
        MarketingPostStatus.Archivado => "Archivado",
        _ => s.ToString()
    };

    public static string Etiqueta(MarketingChannel c) => c switch
    {
        MarketingChannel.WhatsAppEstado => "Estado de WhatsApp",
        MarketingChannel.Facebook => "Facebook",
        MarketingChannel.Instagram => "Instagram",
        MarketingChannel.LinkedIn => "LinkedIn",
        MarketingChannel.TikTok => "TikTok",
        _ => c.ToString()
    };

    public static string Etiqueta(MarketingPublicationStatus s) => s switch
    {
        MarketingPublicationStatus.Programada => "Programada",
        MarketingPublicationStatus.Publicando => "Publicando",
        MarketingPublicationStatus.Publicada => "Publicada",
        MarketingPublicationStatus.Fallida => "Fallida",
        MarketingPublicationStatus.Cancelada => "Cancelada",
        _ => s.ToString()
    };

    /// <summary>Canales que ya publican de verdad. El resto se muestra como "proximamente".</summary>
    public static bool CanalDisponible(MarketingChannel c) => c == MarketingChannel.WhatsAppEstado;

    /// <summary>
    /// Valida un movimiento MANUAL en el tablero. Programado y Publicado no se ponen a mano (los pone la cola o
    /// "Marcar publicada"); una pieza Programado no se mueve hasta cancelar sus publicaciones.
    /// Devuelve null si se permite, o el error para el usuario.
    /// </summary>
    public static string? ValidarMovimiento(MarketingPostStatus desde, MarketingPostStatus hacia)
    {
        if (desde == hacia) { return null; }
        if (hacia is MarketingPostStatus.Programado)
        {
            return "Para programar una pieza usa \"Programar publicacion\" (debe estar en Listo).";
        }
        if (hacia is MarketingPostStatus.Publicado)
        {
            return "Una pieza pasa a Publicado cuando sale por un canal o con \"Marcar como publicada\".";
        }
        if (desde is MarketingPostStatus.Programado)
        {
            return "La pieza tiene publicaciones programadas: cancelalas antes de moverla.";
        }
        if (desde is MarketingPostStatus.Publicado && hacia is not MarketingPostStatus.Archivado)
        {
            return "Una pieza publicada solo se puede archivar.";
        }
        return null;
    }

    /// <summary>
    /// Estado de la pieza segun su cola: con algo pendiente (programada, publicando o fallida) queda Programado;
    /// si todo salio (o se cancelo y algo salio) queda Publicado; si todo se cancelo vuelve a Listo. Las piezas que
    /// no estaban en la cola (Idea/En desarrollo/Archivado) no cambian si no tienen publicaciones activas.
    /// </summary>
    public static MarketingPostStatus EstadoSegunPublicaciones(MarketingPostStatus actual, IEnumerable<MarketingPublicationStatus> publicaciones)
    {
        var lista = publicaciones.ToList();
        if (lista.Any(s => s is MarketingPublicationStatus.Programada or MarketingPublicationStatus.Publicando or MarketingPublicationStatus.Fallida))
        {
            return MarketingPostStatus.Programado;
        }
        if (lista.Any(s => s == MarketingPublicationStatus.Publicada))
        {
            return actual == MarketingPostStatus.Archivado ? actual : MarketingPostStatus.Publicado;
        }
        return actual == MarketingPostStatus.Programado ? MarketingPostStatus.Listo : actual;
    }

    /// <summary>
    /// Texto final de la publicacion: texto (del canal o base) + hashtags normalizados (#palabra) + enlace, en
    /// bloques separados por una linea en blanco. Vacios se omiten.
    /// </summary>
    public static string ComponerTexto(string? texto, string? hashtags, string? enlace)
    {
        var partes = new List<string>();
        if (!string.IsNullOrWhiteSpace(texto)) { partes.Add(texto.Trim()); }
        var tags = NormalizarHashtags(hashtags);
        if (tags.Length > 0) { partes.Add(tags); }
        if (!string.IsNullOrWhiteSpace(enlace)) { partes.Add(enlace.Trim()); }
        return string.Join("\n\n", partes);
    }

    /// <summary>"marca, #oferta  verano" -> "#marca #oferta #verano" (sin duplicados, orden de aparicion).</summary>
    public static string NormalizarHashtags(string? hashtags)
    {
        if (string.IsNullOrWhiteSpace(hashtags)) { return string.Empty; }
        var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var salida = new List<string>();
        foreach (var raw in hashtags.Split([' ', ',', ';', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries))
        {
            var t = raw.Trim().TrimStart('#');
            if (t.Length == 0) { continue; }
            var tag = "#" + t;
            if (vistos.Add(tag)) { salida.Add(tag); }
        }
        return string.Join(' ', salida);
    }

    /// <summary>Tipo de medio por extension; null si no se admite en la biblioteca.</summary>
    public static MarketingAssetKind? TipoPorExtension(string? fileName)
    {
        var ext = Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant();
        if (ImagenExt.Contains(ext)) { return MarketingAssetKind.Imagen; }
        if (VideoExt.Contains(ext)) { return MarketingAssetKind.Video; }
        return null;
    }

    /// <summary>MIME de una imagen por su CONTENIDO (no por el nombre). Null si no es PNG/JPEG/GIF/WEBP.</summary>
    public static string? MimeImagen(ReadOnlySpan<byte> d)
    {
        if (d.Length >= 8 && d[0] == 0x89 && d[1] == (byte)'P' && d[2] == (byte)'N' && d[3] == (byte)'G') { return "image/png"; }
        if (d.Length >= 3 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF) { return "image/jpeg"; }
        if (d.Length >= 6 && d[0] == (byte)'G' && d[1] == (byte)'I' && d[2] == (byte)'F') { return "image/gif"; }
        if (d.Length >= 12 && d[0] == (byte)'R' && d[1] == (byte)'I' && d[2] == (byte)'F' && d[3] == (byte)'F'
            && d[8] == (byte)'W' && d[9] == (byte)'E' && d[10] == (byte)'B' && d[11] == (byte)'P') { return "image/webp"; }
        return null;
    }

    public static string MimeVideo(string? fileName) => Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant() switch
    {
        ".webm" => "video/webm",
        ".mov" => "video/quicktime",
        _ => "video/mp4"
    };

    /// <summary>
    /// Que admite cada canal. Estados de WhatsApp: texto solo, o imagenes JPG/PNG y videos MP4 (cada medio sale
    /// como un estado aparte, en orden). Devuelve null si se puede publicar, o el error para el usuario.
    /// </summary>
    public static string? ValidarParaCanal(MarketingChannel canal, string textoCompuesto, IReadOnlyList<MarketingPublishItem> medios)
    {
        if (!CanalDisponible(canal))
        {
            return $"{Etiqueta(canal)} aun no esta disponible: llega en una fase siguiente del modulo.";
        }
        if (medios.Count == 0 && string.IsNullOrWhiteSpace(textoCompuesto))
        {
            return "La pieza no tiene texto ni medios: no hay nada que publicar.";
        }
        if (canal == MarketingChannel.WhatsAppEstado)
        {
            foreach (var m in medios)
            {
                var ext = Path.GetExtension(m.FileName).ToLowerInvariant();
                if (m.Kind == MarketingAssetKind.Imagen && ext is not (".jpg" or ".jpeg" or ".png"))
                {
                    return $"\"{m.FileName}\": los estados de WhatsApp admiten imagenes JPG o PNG.";
                }
                if (m.Kind == MarketingAssetKind.Video && ext is not (".mp4" or ".m4v"))
                {
                    return $"\"{m.FileName}\": los estados de WhatsApp admiten videos MP4.";
                }
                if (m.Kind == MarketingAssetKind.Video && m.SizeBytes > MaxVideoEstadoBytes)
                {
                    return $"\"{m.FileName}\" pesa mas de {MaxVideoEstadoBytes / (1024 * 1024)} MB: es muy pesado para un estado de WhatsApp.";
                }
            }
        }
        return null;
    }
}
