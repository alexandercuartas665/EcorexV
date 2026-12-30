using System.Text.Json;
using Ecorex.Application.Marketing;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>
/// ADR-0273: perfil del publico para promocionar en Meta (intereses, cargos, industrias, comportamientos): armado del
/// targeting con UN grupo de flexible_spec (llega a quien cumpla al menos uno), validaciones, JSON viejo sin perfiles,
/// lectura de las busquedas de Meta y de la propuesta de la IA.
/// </summary>
public sealed class MarketingMetaAdsPublicoTests
{
    private static readonly MetaAdsPerfil Clinica = new(MetaAdsPerfilTipo.Interes, "6003107902433", "Clinica", 2_000_000);
    private static readonly MetaAdsPerfil Gerente = new(MetaAdsPerfilTipo.Cargo, "105763692790962", "Gerente general");
    private static readonly MetaAdsPerfil Salud = new(MetaAdsPerfilTipo.Industria, "6008888980183", "Servicios de salud y medicos");
    private static readonly MetaAdsPerfil Empresario = new(MetaAdsPerfilTipo.Comportamiento, "6002714898572", "Duenos de pequenas empresas");

    private static MetaAdsPublico ConPerfiles(params MetaAdsPerfil[] perfiles)
        => new(["CO"], [], 30, 60, 0, perfiles);

    [Fact]
    public void Perfiles_van_en_un_solo_grupo_flexible_unidos_con_O()
    {
        var json = MetaAdsRules.Targeting(ConPerfiles(Clinica, Gerente, Salud, Empresario), MarketingChannel.Instagram);
        using var doc = JsonDocument.Parse(json);
        var flex = doc.RootElement.GetProperty("flexible_spec");
        var grupo = Assert.Single(flex.EnumerateArray());
        Assert.Equal("6003107902433", Assert.Single(grupo.GetProperty("interests").EnumerateArray()).GetProperty("id").GetString());
        Assert.Equal("Gerente general", Assert.Single(grupo.GetProperty("work_positions").EnumerateArray()).GetProperty("name").GetString());
        Assert.Single(grupo.GetProperty("industries").EnumerateArray());
        Assert.Single(grupo.GetProperty("behaviors").EnumerateArray());
        // El resto del publico sigue igual: lugar, edad y sin Advantage+.
        Assert.Equal(30, doc.RootElement.GetProperty("age_min").GetInt32());
        Assert.Equal(0, doc.RootElement.GetProperty("targeting_automation").GetProperty("advantage_audience").GetInt32());
    }

    [Fact]
    public void Sin_perfiles_no_hay_flexible_spec()
    {
        var json = MetaAdsRules.Targeting(MetaAdsPublico.Colombia, MarketingChannel.Facebook);
        Assert.DoesNotContain("flexible_spec", json);
        Assert.DoesNotContain("flexible_spec", MetaAdsRules.Targeting(new MetaAdsPublico(["CO"], [], Perfiles: []), MarketingChannel.Facebook));
    }

    [Fact]
    public void Valida_perfiles_repetidos_id_y_maximo()
    {
        Assert.Null(MetaAdsRules.ValidarPerfiles([Clinica, Gerente]));
        Assert.NotNull(MetaAdsRules.ValidarPerfiles([Clinica, Clinica]));
        Assert.NotNull(MetaAdsRules.ValidarPerfiles([Clinica with { Id = "abc" }]));
        Assert.NotNull(MetaAdsRules.ValidarPerfiles([Clinica with { Nombre = " " }]));
        var muchos = Enumerable.Range(1, MetaAdsRules.MaxPerfiles + 1)
            .Select(i => new MetaAdsPerfil(MetaAdsPerfilTipo.Interes, i.ToString(System.Globalization.CultureInfo.InvariantCulture), "I" + i)).ToList();
        Assert.NotNull(MetaAdsRules.ValidarPerfiles(muchos));
        // El mismo id en otro tipo no es repetido.
        Assert.Null(MetaAdsRules.ValidarPerfiles([Clinica, Clinica with { Tipo = MetaAdsPerfilTipo.Cargo }]));
    }

    [Fact]
    public void La_promocion_valida_los_perfiles()
    {
        var pieza = new MetaAdsPieza(MarketingChannel.Facebook, MarketingPublicationFormat.Feed, MarketingPublicationStatus.Publicada, "1_2", "1", null, "Hola", false);
        var cuenta = new MetaAdsCuenta("act_1", "USD", 1, true, 100, 5m, 50m, false);
        var ahora = new DateTimeOffset(2026, 12, 29, 15, 0, 0, TimeSpan.Zero);
        MetaAdsPedido Pedido(MetaAdsPublico p) => new(MarketingAdObjective.Alcance, MarketingAdBudgetType.Diario, 1m, ahora.AddHours(1), ahora.AddDays(3), p);
        Assert.Null(MetaAdsRules.Validar(pieza, cuenta, Pedido(ConPerfiles(Clinica, Gerente)), ahora));
        Assert.NotNull(MetaAdsRules.Validar(pieza, cuenta, Pedido(ConPerfiles(Clinica, Clinica)), ahora));
    }

    [Fact]
    public void Json_viejo_sin_perfiles_y_ida_y_vuelta()
    {
        var viejo = MetaAdsRules.PublicoDeJson("{\"paises\":[\"CO\"],\"ciudades\":[],\"edadMin\":18,\"edadMax\":65,\"genero\":0}");
        Assert.Null(viejo.Perfiles);
        Assert.Empty(viejo.PerfilesOVacio);

        var p = ConPerfiles(Clinica, Gerente);
        var back = MetaAdsRules.PublicoDeJson(MetaAdsRules.PublicoAJson(p));
        Assert.Equal(2, back.PerfilesOVacio.Count);
        Assert.Equal(MetaAdsPerfilTipo.Cargo, back.PerfilesOVacio[1].Tipo);
        Assert.Equal(2_000_000, back.PerfilesOVacio[0].Tamano);
    }

    [Fact]
    public void Describe_el_publico_con_sus_perfiles()
    {
        Assert.DoesNotContain("perfiles", MetaAdsRules.DescribirPublico(MetaAdsPublico.Colombia));
        var texto = MetaAdsRules.DescribirPublico(ConPerfiles(Clinica, Gerente));
        Assert.Contains("al menos uno", texto);
        Assert.Contains("Clinica, Gerente general", texto);
        var muchos = ConPerfiles(Enumerable.Range(1, 9).Select(i => new MetaAdsPerfil(MetaAdsPerfilTipo.Interes, i.ToString(System.Globalization.CultureInfo.InvariantCulture), "I" + i)).ToArray());
        Assert.Contains("y 3 mas", MetaAdsRules.DescribirPublico(muchos));
    }

    [Fact]
    public void Unir_perfiles_sin_repetir_ni_pasar_el_maximo()
    {
        var r = MetaAdsRules.UnirPerfiles([Clinica], [Clinica, Gerente]);
        Assert.Equal(2, r.Count);
        var muchos = Enumerable.Range(1, 40).Select(i => new MetaAdsPerfil(MetaAdsPerfilTipo.Interes, i.ToString(System.Globalization.CultureInfo.InvariantCulture), "I" + i));
        Assert.Equal(MetaAdsRules.MaxPerfiles, MetaAdsRules.UnirPerfiles([], muchos).Count);
    }

    [Fact]
    public void Lee_intereses_y_cargos_de_la_busqueda_de_Meta()
    {
        const string intereses = """
            {"data":[
              {"id":"6003107902433","name":"Cl\u00ednica","audience_size_lower_bound":1000000,"audience_size_upper_bound":1200000,"path":["Negocios e industria","Salud"]},
              {"id":"6003107902433","name":"Duplicado"},
              {"id":"no-numero","name":"Malo"},
              {"id":"6003020834693","name":"Hospital"}
            ]}
            """;
        var r = MetaAdsRules.LeerPerfiles(intereses, MetaAdsPerfilTipo.Interes);
        Assert.Equal(2, r.Count);
        Assert.Equal("Negocios e industria > Salud", r[0].Ruta);
        Assert.Equal(1_200_000, r[0].Tamano);
        Assert.Null(r[1].Tamano);

        var cargos = MetaAdsRules.LeerPerfiles("""{"data":[{"id":105763692790962,"name":"Gerente general","coverage":45000}]}""", MetaAdsPerfilTipo.Cargo);
        Assert.Equal("105763692790962", Assert.Single(cargos).Id);
        Assert.Equal(45000, cargos[0].Tamano);
        Assert.Empty(MetaAdsRules.LeerPerfiles("no es json", MetaAdsPerfilTipo.Interes));
    }

    [Fact]
    public void Las_categorias_se_filtran_por_nombre_sin_tildes()
    {
        const string industrias = """
            {"data":[
              {"id":"6008888980183","name":"Servicios de salud y m\u00e9dicos","type":"industries"},
              {"id":"6008888961983","name":"Administraci\u00f3n","type":"industries"},
              {"id":"6012903126783","name":"Tecnolog\u00eda","type":"industries"}
            ]}
            """;
        Assert.Equal("6008888980183", Assert.Single(MetaAdsRules.LeerPerfiles(industrias, MetaAdsPerfilTipo.Industria, "MEDICOS")).Id);
        Assert.Single(MetaAdsRules.LeerPerfiles(industrias, MetaAdsPerfilTipo.Industria, "administracion"));
        Assert.Equal(3, MetaAdsRules.LeerPerfiles(industrias, MetaAdsPerfilTipo.Industria).Count);
    }

    [Fact]
    public void Lee_la_propuesta_de_la_IA()
    {
        const string texto = """
            Claro, aqui va:
            ```json
            {"industrias":["salud","servicios medicos"],"cargos":["gerente","director medico","gerente"],"intereses":["clinica","hospital"],
             "edad_min":60,"edad_max":30,"explicacion":"Duenos y directivos de clinicas."}
            ```
            """;
        var s = MetaAdsRules.LeerSugerenciaIa(texto);
        Assert.NotNull(s);
        Assert.Equal(2, s!.Industrias.Count);
        Assert.Equal(2, s.Cargos.Count);
        Assert.Equal(30, s.EdadMin);
        Assert.Equal(60, s.EdadMax);
        Assert.Equal("Duenos y directivos de clinicas.", s.Explicacion);

        Assert.Null(MetaAdsRules.LeerSugerenciaIa("no se"));
        Assert.Null(MetaAdsRules.LeerSugerenciaIa("{\"industrias\":[],\"cargos\":[],\"intereses\":[]}"));
        Assert.Equal(65, MetaAdsRules.LeerSugerenciaIa("{\"intereses\":[\"clinica\"],\"edad_max\":90}")!.EdadMax);
    }

    [Fact]
    public void El_prompt_de_la_IA_pide_JSON_y_evita_datos_sensibles()
    {
        var prompt = MetaAdsAudienceService.PromptSistema();
        Assert.Contains("\"industrias\"", prompt);
        Assert.Contains("condiciones de salud", prompt);
    }

    [Fact]
    public void El_filtro_de_la_IA_recibe_lista_numerada_con_ruta_y_tamano()
    {
        var lista = MetaAdsRules.ListaParaFiltro([
            new MetaPerfilHallado(MetaAdsPerfilTipo.Interes, "1", "Gobierno del Reino Unido", "Intereses > Derecho y gobierno", 1000000),
            new MetaPerfilHallado(MetaAdsPerfilTipo.Cargo, "2", "Gerente Propietario", null, null)
        ]);
        Assert.Contains("1. Interes: Gobierno del Reino Unido [Intereses > Derecho y gobierno] (~1000000 personas)", lista);
        Assert.Contains("2. Cargo: Gerente Propietario\n", lista);

        var prompt = MetaAdsAudienceService.PromptFiltro();
        Assert.Contains("\"quedan\"", prompt);
        Assert.Contains("datos sensibles", prompt);
    }

    [Fact]
    public void Lee_el_filtro_de_la_IA()
    {
        Assert.Equal([0, 2], MetaAdsRules.LeerFiltroIa("```json\n{\"quedan\":[3,1,3]}\n```", 3));
        Assert.Equal([1], MetaAdsRules.LeerFiltroIa("{\"quedan\":[0,2,9,\"x\"]}", 3));
        Assert.Empty(MetaAdsRules.LeerFiltroIa("{\"quedan\":[]}", 3)!);
        Assert.Null(MetaAdsRules.LeerFiltroIa("{\"industrias\":[\"salud\"]}", 3));
        Assert.Null(MetaAdsRules.LeerFiltroIa("no se", 3));
        Assert.Null(MetaAdsRules.LeerFiltroIa("{\"quedan\":[1]}", 0));
    }

    [Fact]
    public void Recorta_las_sugerencias_sin_dejar_un_tipo_por_fuera()
    {
        static IEnumerable<MetaPerfilHallado> De(MetaAdsPerfilTipo tipo, int n)
            => Enumerable.Range(1, n).Select(i => new MetaPerfilHallado(tipo, $"{tipo}{i}", $"{tipo} {i}", null, null));
        var todos = De(MetaAdsPerfilTipo.Industria, 13).Concat(De(MetaAdsPerfilTipo.Cargo, 13)).Concat(De(MetaAdsPerfilTipo.Interes, 2)).ToList();

        var r = MetaAdsRules.RepartirPorTipo(todos, 18);
        Assert.Equal(18, r.Count);
        Assert.Equal(8, r.Count(x => x.Tipo == MetaAdsPerfilTipo.Industria));
        Assert.Equal(8, r.Count(x => x.Tipo == MetaAdsPerfilTipo.Cargo));
        Assert.Equal(2, r.Count(x => x.Tipo == MetaAdsPerfilTipo.Interes));
        Assert.Equal(todos.Where(r.Contains), r);
        Assert.Equal(todos.Take(5), MetaAdsRules.RepartirPorTipo(todos.Take(5), 18));
    }

    [Fact]
    public void Las_industrias_se_eligen_de_la_lista_de_Meta_por_numero_o_nombre()
    {
        var lista = new List<MetaPerfilHallado>
        {
            new(MetaAdsPerfilTipo.Industria, "1", "Servicios de asistencia m\u00e9dica y sanitaria", null, 12200000),
            new(MetaAdsPerfilTipo.Industria, "2", "Servicios administrativos", null, null),
            new(MetaAdsPerfilTipo.Industria, "3", "Servicios de administraci\u00f3n p\u00fablica", null, null),
            new(MetaAdsPerfilTipo.Industria, "4", "Tecnolog\u00eda", null, null)
        };
        var r = MetaAdsRules.ElegirCategorias(lista, ["SERVICIOS DE ASISTENCIA MEDICA Y SANITARIA", "servicios", "salud", "medica"]);
        // Exacto primero; "servicios" no es exacto y trae los 2 primeros que lo contienen; "salud" no existe; sin repetir.
        Assert.Equal(["1", "2"], r.Select(x => x.Id));

        // Por numero (desde 1): solo los que existen, sin repetir, en el orden de la IA.
        Assert.Equal(["3", "1"], MetaAdsRules.ElegirPorNumero(lista, [3, 0, 9, 1, 3]).Select(x => x.Id));
        var sug = MetaAdsRules.LeerSugerenciaIa("{\"industrias\":[2,4],\"cargos\":[\"gerente\"]}")!;
        Assert.Equal([2, 4], sug.IndustriasNumerosOVacio);
        Assert.Empty(sug.Industrias);
        Assert.NotNull(MetaAdsRules.LeerSugerenciaIa("{\"industrias\":[2]}"));

        var prompt = MetaAdsAudienceService.PromptSistema(["Servicios administrativos", "Tecnolog\u00eda"]);
        Assert.Contains("1. Servicios administrativos", prompt);
        Assert.Contains("2. Tecnolog", prompt);
        Assert.Contains("EN INGLES", prompt);
        Assert.DoesNotContain("1. Servicios administrativos", MetaAdsAudienceService.PromptSistema());
    }

    [Fact]
    public void Valida_el_publico_guardado()
    {
        Assert.Null(MetaAdsAudienceService.ValidarPublico(ConPerfiles(Clinica)));
        Assert.NotNull(MetaAdsAudienceService.ValidarPublico(new MetaAdsPublico([], [])));
        Assert.NotNull(MetaAdsAudienceService.ValidarPublico(new MetaAdsPublico(["CO"], [], 50, 20)));
        Assert.NotNull(MetaAdsAudienceService.ValidarPublico(ConPerfiles(Clinica, Clinica)));
    }
}
