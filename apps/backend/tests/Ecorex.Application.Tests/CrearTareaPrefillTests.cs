using System.Reflection;
using System.Text.Json;
using Ecorex.Application.Forms;
using Ecorex.Application.Rules;
using Ecorex.Application.Rules.Verbs;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>
/// CREAR_TAREA con prellenado (caso SOLDARCO, v0.16.452): el formulario de la tarea nueva nace en borrador con los
/// datos del formulario origen. Armado del documento (codigo igual, mapeo, valor crudo) y comportamiento del verbo
/// (orden respecto a la marca, nunca tumba la creacion de la tarea).
/// </summary>
public class CrearTareaPrefillTests
{
    private static readonly (string, string)[] Destino =
    {
        ("nombre", "Text"), ("empresa", "Text"), ("ubicacion", "Geografia"), ("necesidad", "TextArea")
    };

    [Fact]
    public void Documento_CopiaPorCodigo_AplicaMapeo_YConservaElValorCrudo()
    {
        const string geo = """{"pais":"Colombia","ciudad":"Cali"}""";
        var doc = FormResponseService.BuildPrefillDocument(
            new Dictionary<string, string?>
            {
                ["nombre"] = "Ana",
                ["empresa"] = "  ",           // vacio: se omite
                ["ubicacion"] = geo,
                ["interes"] = "MIG",          // mapeado a necesidad
                ["solo_origen"] = "x"         // no existe en el destino
            },
            new Dictionary<string, string> { ["interes"] = "necesidad" },
            Destino);

        Assert.Equal(new[] { "necesidad", "nombre", "ubicacion" }, doc.Keys.Order().ToArray());
        Assert.Equal(new FormFieldValue("Ana", "Text"), doc["nombre"]);
        Assert.Equal(new FormFieldValue(geo, "Geografia"), doc["ubicacion"]);
        Assert.Equal(new FormFieldValue("MIG", "TextArea"), doc["necesidad"]);
    }

    [Fact]
    public async Task Verbo_PrellenaConElNumero_AntesDeEscribirLaMarca()
    {
        var tasks = new RuleVerbTests.FakeTaskItemService();
        var forms = PrefillFormsProxy.Create((_, _, _, _) => FormResult<PrefillDraftOutcome>.Ok(new PrefillDraftOutcome(Guid.CreateVersion7(), true, 3)));
        var context = Context("""{"prefillFormCode":"FRM-LEAD","prefillMapping":{"interes":"necesidad"},"marcaCreadaField":"tarea"}""");

        var result = await new CrearTareaVerb(tasks, (IFormResponseService)forms).ExecuteAsync(context, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Contains("Formulario FRM-LEAD prellenado (3 campos)", result.Message);
        var call = Assert.Single(forms.Calls);
        Assert.Equal("FRM-LEAD", call.Code);
        Assert.Equal("T00001", call.Reference);
        Assert.False(call.Values.ContainsKey("tarea")); // la marca se escribe DESPUES
        Assert.Equal("necesidad", call.Mapping!["interes"]);
        Assert.Equal("T00001", context.FormData["tarea"]);
    }

    [Fact]
    public async Task Verbo_FormularioInexistenteOError_NoTumbaLaTarea()
    {
        var tasks = new RuleVerbTests.FakeTaskItemService();
        var noExiste = PrefillFormsProxy.Create((_, _, _, _) => FormResult<PrefillDraftOutcome>.NotFound("No hay un formulario activo con codigo 'X'."));
        var r1 = await new CrearTareaVerb(tasks, (IFormResponseService)noExiste).ExecuteAsync(Context("""{"prefillFormCode":"X"}"""), CancellationToken.None);
        Assert.True(r1.Success);
        Assert.Contains("No se prellena X", r1.Message);

        var revienta = PrefillFormsProxy.Create((_, _, _, _) => throw new InvalidOperationException("bd caida"));
        var r2 = await new CrearTareaVerb(tasks, (IFormResponseService)revienta).ExecuteAsync(Context("""{"prefillFormCode":"X"}"""), CancellationToken.None);
        Assert.True(r2.Success);
        Assert.Contains("bd caida", r2.Message);
        Assert.Equal(2, tasks.Created.Count);
    }

    [Fact]
    public async Task Verbo_SinParametro_NoLlamaAlServicio()
    {
        var forms = PrefillFormsProxy.Create((_, _, _, _) => throw new InvalidOperationException("no debia llamarse"));
        var result = await new CrearTareaVerb(new RuleVerbTests.FakeTaskItemService(), (IFormResponseService)forms)
            .ExecuteAsync(Context("{}"), CancellationToken.None);
        Assert.True(result.Success, result.Message);
        Assert.Empty(forms.Calls);
        Assert.Equal("Tarea T00001 creada.", result.Message);
    }

    [Fact]
    public void Descriptor_ExponeLosParametrosOpcionales()
    {
        var p = new CrearTareaVerb(new RuleVerbTests.FakeTaskItemService()).Descriptor.Params.ToDictionary(x => x.Name);
        Assert.Equal(RuleParamType.Text, p["prefillFormCode"].Type);
        Assert.False(p["prefillFormCode"].Required);
        Assert.Equal(RuleParamType.Json, p["prefillMapping"].Type);
    }

    private static RuleContext Context(string extraParams)
    {
        using var extra = JsonDocument.Parse(extraParams);
        var parameters = new Dictionary<string, JsonElement>(StringComparer.Ordinal)
        {
            ["subcategoriaId"] = JsonDocument.Parse($"\"{Guid.CreateVersion7()}\"").RootElement.Clone(),
            ["titleTemplate"] = JsonDocument.Parse("\"Lead - {nombre}\"").RootElement.Clone()
        };
        foreach (var p in extra.RootElement.EnumerateObject())
        {
            parameters[p.Name] = p.Value.Clone();
        }

        return new RuleContext
        {
            TenantId = Guid.CreateVersion7(),
            RuleId = Guid.CreateVersion7(),
            TriggerKind = RuleTriggerKind.FormSubmit,
            Params = parameters,
            FormData = new Dictionary<string, string?>(StringComparer.Ordinal) { ["nombre"] = "Ana", ["interes"] = "MIG" }
        };
    }
}

/// <summary>Doble de IFormResponseService que solo implementa PrefillDraftAsync (el resto lanza).</summary>
public class PrefillFormsProxy : DispatchProxy
{
    public sealed record Call(string Code, string Reference, IReadOnlyDictionary<string, string?> Values, IReadOnlyDictionary<string, string>? Mapping);

    public List<Call> Calls { get; } = new();

    private Func<string, string, IReadOnlyDictionary<string, string?>, IReadOnlyDictionary<string, string>?, FormResult<PrefillDraftOutcome>> _handler = null!;

    public static PrefillFormsProxy Create(
        Func<string, string, IReadOnlyDictionary<string, string?>, IReadOnlyDictionary<string, string>?, FormResult<PrefillDraftOutcome>> handler)
    {
        var proxy = (PrefillFormsProxy)(object)DispatchProxy.Create<IFormResponseService, PrefillFormsProxy>();
        proxy._handler = handler;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod?.Name != nameof(IFormResponseService.PrefillDraftAsync) || args is null)
        {
            throw new NotSupportedException(targetMethod?.Name);
        }

        var code = (string)args[0]!;
        var reference = (string)args[1]!;
        // Copia: el verbo escribe la marca en el FormData despues de llamar.
        var values = new Dictionary<string, string?>((IReadOnlyDictionary<string, string?>)args[2]!, StringComparer.Ordinal);
        var mapping = (IReadOnlyDictionary<string, string>?)args[3];
        Calls.Add(new Call(code, reference, values, mapping));
        return Task.FromResult(_handler(code, reference, values, mapping));
    }
}
