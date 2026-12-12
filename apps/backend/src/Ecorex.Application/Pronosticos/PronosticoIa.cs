using System.Text;
using System.Text.Json;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Pronosticos;

/// <summary>Un renglon de la propuesta: que se decidio, o que falta confirmar.</summary>
public sealed record PronosticoPropuestaRenglon(string Titulo, string Texto, bool Falta = false);

/// <summary>Lo que propone la IA (ADR-0241). <paramref name="Modelo"/> va al asistente: no se crea nada hasta que la persona guarda.</summary>
public sealed record PronosticoPropuesta(bool Ok, string? Error, string? Respuesta, PronosticoModeloEdit? Modelo, IReadOnlyList<PronosticoPropuestaRenglon> Renglones)
{
    public static PronosticoPropuesta Mal(string error) => new(false, error, null, null, []);
}

/// <summary>Armar un modelo de pronostico con la IA de la empresa (ola 7, ADR-0241). Propone; la persona revisa y aprueba.</summary>
public interface IPronosticoIaService
{
    Task<PronosticoPropuesta> ProponerAsync(string pedido, CancellationToken ct = default);
}

public sealed class PronosticoIaService(
    IApplicationDbContext db, ISecretProtector secretos, IAiProviderClient ia, IAiUsageService consumo,
    IHistoricoService historicos, IExistenciaService existencias) : IPronosticoIaService
{
    /// <summary>Lo que se anota en el consumo de IA.</summary>
    public const string Fuente = "pronosticos-armar";
    public const int MaximoPedido = 600;

    /// <summary>Los nombres que entiende la IA para cada tipo.</summary>
    private static readonly (string Clave, PronosticoTipo Tipo, string Que)[] Tipos =
    [
        ("inventario", PronosticoTipo.Inventario, "cuanto se vendera de cada articulo y que comprar (repuestos, insumos, mercancia en general)"),
        ("ropa", PronosticoTipo.Ropa, "inventario de ropa por referencia y talla"),
        ("ferreteria", PronosticoTipo.Ferreteria, "inventario de ferreteria que se compra por cajas o empaques"),
        ("medicamentos", PronosticoTipo.Medicamentos, "inventario de medicamentos o productos que se vencen por lote"),
        ("presupuesto", PronosticoTipo.Presupuesto, "el gasto o el ingreso por cuenta, contra el presupuesto aprobado"),
        ("redes", PronosticoTipo.Redes, "el alcance o las interacciones de las publicaciones en redes sociales"),
        ("produccion", PronosticoTipo.Produccion, "lo que hay que producir por linea, contra la capacidad de la planta")
    ];

    public async Task<PronosticoPropuesta> ProponerAsync(string pedido, CancellationToken ct = default)
    {
        pedido = (pedido ?? "").Trim();
        if (pedido.Length == 0) { return PronosticoPropuesta.Mal("Cuenta qu\u00e9 te gustar\u00eda predecir."); }
        if (pedido.Length > MaximoPedido) { return PronosticoPropuesta.Mal($"Escr\u00edbelo en menos de {MaximoPedido} letras."); }

        var hs = (await historicos.ListarAsync(ct)).Where(h => h.Registros > 0).ToList();
        if (hs.Count == 0) { return PronosticoPropuesta.Mal("Todav\u00eda no hay ventas cargadas. Primero c\u00e1rgalas en Hist\u00f3ricos."); }
        var es = await existencias.ListarAsync(ct);

        var agente = await db.AiAgents.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).FirstOrDefaultAsync(ct);
        if (agente is null) { return PronosticoPropuesta.Mal("La empresa no tiene un agente de IA activo. Puedes crear el modelo con el asistente."); }
        var cfg = await db.AiProviderConfigs.AsNoTracking().FirstOrDefaultAsync(c => c.Provider == agente.Provider, ct);
        if (cfg is null || !cfg.IsEnabled || string.IsNullOrWhiteSpace(cfg.ApiKeyEncrypted)) { return PronosticoPropuesta.Mal("La IA no est\u00e1 habilitada para la empresa. Puedes crear el modelo con el asistente."); }
        string clave;
        try { clave = secretos.Unprotect(cfg.ApiKeyEncrypted); }
        catch { return PronosticoPropuesta.Mal("No se pudo usar la IA. Puedes crear el modelo con el asistente."); }
        var modelo = !string.IsNullOrWhiteSpace(agente.Model) ? agente.Model! : !string.IsNullOrWhiteSpace(cfg.Model) ? cfg.Model! : AiProviderCatalog.For(agente.Provider).DefaultModel;

        AiChatResult r;
        try { r = await ia.CompleteAsync(agente.Provider, clave, cfg.BaseUrl, modelo, Instrucciones(), [new AiChatTurn("user", Pregunta(pedido, hs, es))], ct); }
        catch (OperationCanceledException) { throw; }
        catch
        {
            await AnotarAsync(agente.Id, agente.Provider, modelo, 0, 0, false, ct);
            return PronosticoPropuesta.Mal("La IA no respondi\u00f3. Intenta de nuevo o usa el asistente.");
        }
        await AnotarAsync(agente.Id, agente.Provider, modelo, r.InputTokens, r.OutputTokens, r.Ok, ct);
        if (!r.Ok || string.IsNullOrWhiteSpace(r.Text)) { return PronosticoPropuesta.Mal("La IA no respondi\u00f3. Intenta de nuevo o usa el asistente."); }
        return Leer(r.Text, hs, es);
    }

    private async Task AnotarAsync(Guid agente, Domain.Enums.AiProvider proveedor, string modelo, int entra, int sale, bool ok, CancellationToken ct)
    {
        try { await consumo.RecordAsync(agente, proveedor, modelo, entra, sale, Fuente, ok, ct); }
        catch { /* el conteo del consumo no debe tumbar la propuesta */ }
    }

    internal static string Instrucciones()
    {
        var s = new StringBuilder();
        s.AppendLine("Ayudas a una persona de una empresa a armar un modelo de pronostico. No eres quien decide: propones y la persona revisa.");
        s.AppendLine("Tipos de modelo (usa la clave exacta):");
        foreach (var (clave, _, que) in Tipos) { s.AppendLine($"- {clave}: {que}"); }
        s.AppendLine("Responde SOLO un objeto JSON, sin texto antes ni despues, con estas claves:");
        s.AppendLine("{\"tipo\": clave del tipo, \"nombre\": nombre corto del modelo (maximo 60 letras), \"historico\": numero del historico de ventas a usar,");
        s.AppendLine(" \"existencias\": numero de las existencias a usar o null, \"cada\": \"dia\" | \"semana\" | \"mes\" | null (cada cuanto recalcular; null si no lo dijo),");
        s.AppendLine(" \"dia\": dia de la semana 0 domingo a 6 sabado, o del mes 1 a 28 (solo si cada es semana o mes),");
        s.AppendLine(" \"falta\": lista de cosas que la persona debe confirmar (maximo 3, frases cortas), \"respuesta\": una frase corta y amable en espanol}");
        s.AppendLine("Elige solo historicos y existencias de la lista que te dan. Si nada encaja, elige el que mas se parezca y dilo en falta.");
        s.AppendLine("No inventes datos de la empresa. Escribe en espanol sencillo.");
        return s.ToString();
    }

    internal static string Pregunta(string pedido, IReadOnlyList<HistoricoDto> hs, IReadOnlyList<ExistenciaDto> es)
    {
        var s = new StringBuilder();
        s.AppendLine("Lo que quiere predecir: " + pedido);
        s.AppendLine("Historicos de ventas que hay:");
        for (var i = 0; i < hs.Count; i++) { s.AppendLine($"{i + 1}. {hs[i].Nombre} ({hs[i].Registros} registros{(hs[i].Desde is { } d && hs[i].Hasta is { } h ? $", de {d:yyyy-MM} a {h:yyyy-MM}" : "")})"); }
        s.AppendLine(es.Count == 0 ? "No hay existencias cargadas." : "Existencias que hay:");
        for (var i = 0; i < es.Count; i++) { s.AppendLine($"{i + 1}. {es[i].Nombre} ({es[i].Articulos} articulos)"); }
        return s.ToString();
    }

    /// <summary>Lee lo que respondio la IA y lo vuelve un modelo para el asistente. Lo que no entiende lo deja en lo de ejemplo.</summary>
    internal static PronosticoPropuesta Leer(string texto, IReadOnlyList<HistoricoDto> hs, IReadOnlyList<ExistenciaDto> es)
    {
        var i = texto.IndexOf('{');
        var j = texto.LastIndexOf('}');
        if (i < 0 || j <= i) { return PronosticoPropuesta.Mal("No entend\u00ed la respuesta de la IA. Intenta decirlo de otra forma o usa el asistente."); }
        JsonElement o;
        try { o = JsonDocument.Parse(texto[i..(j + 1)]).RootElement.Clone(); }
        catch (JsonException) { return PronosticoPropuesta.Mal("No entend\u00ed la respuesta de la IA. Intenta decirlo de otra forma o usa el asistente."); }
        if (o.ValueKind != JsonValueKind.Object) { return PronosticoPropuesta.Mal("No entend\u00ed la respuesta de la IA. Intenta decirlo de otra forma o usa el asistente."); }

        string? Texto(string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()?.Trim() : null;
        int? Numero(string k) => o.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;

        var falta = new List<string>();
        var clave = (Texto("tipo") ?? "").ToLowerInvariant();
        var t = Tipos.FirstOrDefault(x => x.Clave == clave);
        if (t.Clave is null) { t = Tipos[0]; falta.Add("No tengo claro qu\u00e9 tipo de modelo es: dej\u00e9 inventario."); }
        var h = Numero("historico") is { } nh && nh >= 1 && nh <= hs.Count ? hs[nh - 1] : null;
        if (h is null) { h = hs[0]; falta.Add($"Confirma de d\u00f3nde salen las ventas: dej\u00e9 {hs[0].Nombre}."); }
        var inventario = PronosticoTipos.Inventario(t.Tipo);
        var e = inventario && Numero("existencias") is { } ne && ne >= 1 && ne <= es.Count ? es[ne - 1] : null;
        if (inventario && e is null) { falta.Add(es.Count == 0 ? "No hay existencias cargadas: sin ellas no se sabe qu\u00e9 comprar." : "No encontr\u00e9 qu\u00e9 existencias usar. \u00bfPuedes elegirlas?"); }
        var cada = Texto("cada")?.ToLowerInvariant() switch { "dia" or "d\u00eda" => PronosticoCada.Dia, "semana" => (PronosticoCada?)PronosticoCada.Semana, "mes" => PronosticoCada.Mes, _ => null };
        var dia = Numero("dia");
        var horario = cada switch
        {
            PronosticoCada.Dia => new PronosticoHorario(PronosticoCada.Dia, 0, new TimeOnly(5, 0)),
            PronosticoCada.Semana => new PronosticoHorario(PronosticoCada.Semana, dia is >= 0 and <= 6 ? dia.Value : 1, new TimeOnly(5, 0)),
            PronosticoCada.Mes => new PronosticoHorario(PronosticoCada.Mes, dia is >= 1 and <= 28 ? dia.Value : 1, new TimeOnly(5, 0)),
            _ => null
        };
        if (o.TryGetProperty("falta", out var f) && f.ValueKind == JsonValueKind.Array)
        {
            foreach (var x in f.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Take(3))
            {
                if (x.GetString()?.Trim() is { Length: > 0 and <= 200 } s && !falta.Contains(s)) { falta.Add(s); }
            }
        }
        var nombre = Texto("nombre") is { Length: > 0 } n ? n[..Math.Min(60, n.Length)] : "Modelo armado con la IA";

        var m = new PronosticoModeloEdit
        {
            Nombre = nombre,
            Tipo = t.Tipo,
            HistoricoId = h.ContainerId,
            ExistenciaId = e?.ContainerId,
            Metodos = [.. PronosticoMetodos.Todos.Select(x => x.Id)],
            Anios = 5,
            Oculto = 12,
            Horario = horario,
            Opciones = PronosticoOpciones.Ejemplo(t.Tipo)
        };
        var renglones = new List<PronosticoPropuestaRenglon>
        {
            new("Qu\u00e9 predice", char.ToUpperInvariant(t.Que[0]) + t.Que[1..]),
            new("Con qu\u00e9 datos", $"El Hist\u00f3rico {h.Nombre}, que ya existe" + (e is null ? "" : $", y las existencias {e.Nombre}")),
            new("M\u00e9todos", $"Los {PronosticoMetodos.Todos.Count}. Cada art\u00edculo mezcla sus 3 mejores"),
            new("Prueba", "Aprende con 5 a\u00f1os y esconde el \u00faltimo"),
            new("Avisos", inventario ? "Comprar ya y Pedir pronto" : "Los de ejemplo para este tipo"),
            new("Se calcula", horario?.Texto() ?? "Cuando lo pidas")
        };
        renglones.AddRange(falta.Select(x => new PronosticoPropuestaRenglon("Me falta", x, true)));
        var respuesta = Texto("respuesta") is { Length: > 0 and <= 300 } rr ? rr : "Te propongo este modelo:";
        return new(true, null, respuesta, m, renglones);
    }
}
