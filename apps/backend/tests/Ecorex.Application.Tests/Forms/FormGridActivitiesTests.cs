using Ecorex.Application.Forms;
using Ecorex.Application.Forms.Calc;
using Ecorex.Domain.Enums;
using Xunit;

namespace Ecorex.Application.Tests.Forms;

// ADR-0216: plan de ACTIVIDADES por linea de un GridDetail (columna "type":"activities").
public class FormGridActivitiesTests
{
    private static FormGridColumn ActCol(string extra = "")
        => FormGridCalculator.ParseColumns(
            "[{\"id\":\"descripcion\",\"label\":\"Descripcion\"},{\"id\":\"actividad\",\"label\":\"Actividades\",\"type\":\"activities\"" + extra + "}]")[1];

    private static FormGridActivity Act(string id, int n, string label, string? objetivo = "obj", string? fecha = "2026-12-05")
        => new(id, n, label, objetivo, fecha, "Ana", "2026-12-01T00:00:00.0000000Z");

    [Fact]
    public void Columna_activities_se_parsea_con_assigneeFrom_y_catalogo_por_defecto()
    {
        var col = ActCol(",\"assigneeFrom\":\"asesor\"");
        Assert.True(col.IsActivities);
        Assert.False(col.IsSelect);
        Assert.Equal("asesor", col.AssigneeFrom);
        var catalog = FormGridActivities.CatalogOf(col);
        Assert.Equal(11, catalog.Count);
        Assert.Equal("Capacitacion", catalog[0].Label);
        Assert.Equal("Visita tecnica", catalog[10].Label);
    }

    [Fact]
    public void Columna_con_options_propias_usa_su_catalogo_y_conserva_desc()
    {
        var col = ActCol(",\"options\":[{\"id\":\"a\",\"label\":\"Llamada\",\"desc\":\"Llamar al cliente\"},{\"id\":\"b\",\"label\":\"Visita\"}]");
        var catalog = FormGridActivities.CatalogOf(col);
        Assert.Equal(2, catalog.Count);
        Assert.Equal("Llamar al cliente", catalog[0].Desc);
        Assert.Null(catalog[1].Desc);
    }

    [Fact]
    public void Upsert_y_Remove_mantienen_una_sola_vez_por_actividad_y_ordenan_por_numero()
    {
        string? cell = null;
        cell = FormGridActivities.Upsert(cell, Act("visita_tecnica", 11, "Visita tecnica"));
        cell = FormGridActivities.Upsert(cell, Act("capacitacion", 1, "Capacitacion"));
        cell = FormGridActivities.Upsert(cell, Act("capacitacion", 1, "Capacitacion", objetivo: "nuevo"));
        var list = FormGridActivities.Parse(cell);
        Assert.Equal(2, list.Count);
        Assert.Equal("capacitacion", list[0].Id);
        Assert.Equal("nuevo", list[0].Objetivo);

        cell = FormGridActivities.Remove(cell, "capacitacion");
        Assert.Single(FormGridActivities.Parse(cell));
        cell = FormGridActivities.Remove(cell, "visita_tecnica");
        Assert.Null(cell);   // vacia -> null: una columna requerida exige al menos una
    }

    [Fact]
    public void Available_excluye_las_ya_asignadas_y_conserva_el_numero_de_catalogo()
    {
        var col = ActCol();
        var cell = FormGridActivities.Upsert(null, Act("contacto_cliente", 2, "Contacto con el cliente"));
        var available = FormGridActivities.Available(col, cell);
        Assert.Equal(10, available.Count);
        Assert.DoesNotContain(available, a => a.Option.Id == "contacto_cliente");
        Assert.Equal(3, available.Single(a => a.Option.Id == "demostracion").N);
    }

    [Fact]
    public void Formato_guardado_es_un_arreglo_json_con_claves_cortas()
    {
        var cell = FormGridActivities.Upsert(null, Act("reunion", 9, "Reunion presencial"));
        Assert.StartsWith("[{\"id\":\"reunion\",\"n\":9,\"label\":\"Reunion presencial\",\"objetivo\":\"obj\",\"fecha\":\"2026-12-05\",\"asignacion\":\"Ana\"", cell);
    }

    [Fact]
    public void Parse_tolera_vacio_json_invalido_y_elementos_sin_id()
    {
        Assert.Empty(FormGridActivities.Parse(null));
        Assert.Empty(FormGridActivities.Parse("texto libre"));
        Assert.Single(FormGridActivities.Parse("[{\"label\":\"sin id\"},{\"id\":\"reunion\",\"n\":9,\"label\":\"Reunion\"}]"));
    }

    [Fact]
    public void Summary_es_legible_y_no_pierde_texto_viejo()
    {
        var cell = FormGridActivities.Upsert(null, Act("reunion", 9, "Reunion presencial"));
        cell = FormGridActivities.Upsert(cell, Act("capacitacion", 1, "Capacitacion", fecha: null));
        Assert.Equal("1. Capacitacion (Ana); 9. Reunion presencial (2026-12-05, Ana)", FormGridActivities.Summary(cell));
        // Una celda vieja de texto plano (columna "actividad" antes de ser de tipo activities) se muestra tal cual.
        Assert.Equal("Llamar el lunes", FormGridActivities.Summary("Llamar el lunes"));
    }

    private static Dictionary<string, FormGridActivityValue> Vals(params (string Id, string? V, string? T)[] v)
        => v.ToDictionary(x => x.Id, x => new FormGridActivityValue(x.V, x.T));

    private static readonly FormOption Reunion = new("reunion", "Reunion presencial");
    private const string AnaId = "0199a000-0000-7000-8000-000000000001";

    [Fact]
    public void Validate_exige_objetivo_y_fecha()
    {
        var f = FormGridActivities.DefaultFields;
        Assert.NotNull(FormGridActivities.Validate(f, Vals(("objetivo", " ", null), ("fecha", "2026-12-05", null))));
        Assert.NotNull(FormGridActivities.Validate(f, Vals(("objetivo", "Cerrar", null))));
        Assert.Null(FormGridActivities.Validate(f, Vals(("objetivo", "Cerrar", null), ("fecha", "2026-12-05", null))));
    }

    // ---- ADR-0257: campos configurables y asignacion enlazada a un usuario ----

    [Fact]
    public void Sin_fields_usa_los_de_fabrica_con_asignacion_de_usuario()
    {
        var fields = FormGridActivities.FieldsOf(ActCol());
        Assert.Equal(["objetivo", "fecha", "asignacion"], fields.Select(f => f.Id));
        Assert.True(fields[2].IsUser);
        // Un arreglo vacio o invalido no deja el mini formulario sin campos.
        Assert.Equal(3, FormGridActivities.FieldsOf(ActCol(",\"fields\":[]")).Count);
        Assert.Equal(3, FormGridActivities.FieldsOf(ActCol(",\"fields\":\"x\"")).Count);
    }

    [Fact]
    public void Fields_propios_ida_y_vuelta_y_los_base_no_cambian_de_naturaleza()
    {
        var col = ActCol(",\"fields\":[{\"id\":\"fecha\",\"label\":\"Cuando\",\"type\":\"number\"},"
            + "{\"id\":\"prioridad\",\"label\":\"Prioridad\",\"type\":\"select\",\"required\":true,\"options\":[{\"id\":\"a\",\"label\":\"Alta\"}]},"
            + "{\"id\":\"prioridad\",\"label\":\"Repetido\"},{\"label\":\"sin id\"}]");
        var fields = FormGridActivities.FieldsOf(col);
        Assert.Equal(2, fields.Count);
        Assert.Equal(FormGridActivityField.Date, fields[0].Kind);
        Assert.True(fields[1].Required);
        Assert.Equal("Alta", fields[1].Options![0].Label);

        var again = FormGridActivities.FieldsOf(ActCol(",\"fields\":" + FormGridActivities.FieldsToJson(fields).ToJsonString()));
        Assert.Equal(fields.Select(f => (f.Id, f.Label, f.Kind, f.Required)), again.Select(f => (f.Id, f.Label, f.Kind, f.Required)));
        Assert.Equal("a", again[1].Options![0].Id);
    }

    [Fact]
    public void Build_guarda_el_usuario_enlazado_y_la_foto_del_nombre()
    {
        var act = FormGridActivities.Build(Reunion, 9, "ts", FormGridActivities.DefaultFields,
            Vals(("objetivo", " Cerrar ", null), ("fecha", "2026-12-05", null), ("asignacion", AnaId, "Ana Perez")), null);
        var read = Assert.Single(FormGridActivities.Parse(FormGridActivities.Upsert(null, act)));
        Assert.Equal("Cerrar", read.Objetivo);
        Assert.Equal("Ana Perez", read.Asignacion);
        Assert.Equal(AnaId, read.AsignacionId);
        Assert.Equal("9. Reunion presencial (2026-12-05, Ana Perez)", FormGridActivities.Summary(FormGridActivities.Upsert(null, act)));
    }

    [Fact]
    public void Build_conserva_nombre_viejo_sin_enlazar_y_campos_retirados_de_la_config()
    {
        var old = Act("reunion", 9, "Reunion presencial") with
        {
            Campos = new() { ["zona"] = new FormGridActivityValue("n", "Norte", "Zona") }
        };
        var fields = FormGridActivities.DefaultFields;
        var values = fields.ToDictionary(f => f.Id, f => FormGridActivities.CaptureOf(old, f));
        Assert.Null(values["asignacion"].V);
        var act = FormGridActivities.Build(Reunion, 9, old.Ts!, fields, values, old);
        Assert.Equal("Ana", act.Asignacion);
        Assert.Null(act.AsignacionId);
        Assert.Equal("Norte", act.Campos!["zona"].Display);
        Assert.Equal("9. Reunion presencial (2026-12-05, Ana, Zona: Norte)", FormGridActivities.Summary(FormGridActivities.Upsert(null, act)));
    }

    [Fact]
    public void Sin_lista_de_usuarios_no_se_pierde_el_enlace_si_no_se_toca()
    {
        var old = Act("reunion", 9, "Reunion presencial") with { Asignacion = "Ana Perez", AsignacionId = AnaId };
        var text = new FormGridActivityField("asignacion", "Asignacion", FormGridActivityField.Text);
        var same = FormGridActivities.Build(Reunion, 9, "ts", [text],
            new Dictionary<string, FormGridActivityValue> { ["asignacion"] = FormGridActivities.CaptureOf(old, text) }, old);
        Assert.Equal((AnaId, "Ana Perez"), (same.AsignacionId, same.Asignacion));
        var changed = FormGridActivities.Build(Reunion, 9, "ts", [text], Vals(("asignacion", "Luis", null)), old);
        Assert.Null(changed.AsignacionId);
        Assert.Equal("Luis", changed.Asignacion);
    }

    [Fact]
    public void Campos_propios_se_guardan_con_su_etiqueta_y_se_vacian()
    {
        FormGridActivityField[] fields = [new("horas", "Horas", FormGridActivityField.Number), new("apoyo", "Apoyo", FormGridActivityField.User, true)];
        Assert.NotNull(FormGridActivities.Validate(fields, Vals(("horas", "dos", null), ("apoyo", AnaId, "Ana"))));
        // Usuario obligatorio: un nombre sin enlazar no alcanza.
        Assert.NotNull(FormGridActivities.Validate(fields, Vals(("apoyo", null, "Ana"))));
        Assert.Null(FormGridActivities.Validate(fields, Vals(("horas", "2.5", null), ("apoyo", AnaId, "Ana"))));

        var act = FormGridActivities.Build(Reunion, 9, "ts", fields, Vals(("horas", "2.5", null), ("apoyo", AnaId, "Ana")), null);
        var read = Assert.Single(FormGridActivities.Parse(FormGridActivities.Upsert(null, act)));
        Assert.Equal(AnaId, read.Campos!["apoyo"].V);
        Assert.Equal("Horas", read.Campos["horas"].L);
        Assert.Null(FormGridActivities.Build(Reunion, 9, "ts", fields, Vals(), read).Campos);
    }

    [Fact]
    public void MatchUser_enlaza_por_id_correo_o_nombre_unico()
    {
        FormGridActivityUser[] users =
        [
            new(AnaId, "Ana P\u00e9rez", "ana@x.test"), new("2", "Luis Gil", "luis@x.test"), new("3", "Luis Gil", "lgil@x.test")
        ];
        Assert.Equal(AnaId, FormGridActivities.MatchUser(AnaId.ToUpperInvariant(), users)?.Id);
        Assert.Equal(AnaId, FormGridActivities.MatchUser("ana  perez", users)?.Id);
        Assert.Equal("3", FormGridActivities.MatchUser("LGIL@x.test", users)?.Id);
        Assert.Null(FormGridActivities.MatchUser("Luis Gil", users));   // repetido: no se adivina
        Assert.Null(FormGridActivities.MatchUser("Otra persona", users));
        Assert.Null(FormGridActivities.MatchUser(" ", users));
    }

    // ---- ADR-0258: la actividad como formulario hijo ----

    [Fact]
    public void Columna_lee_el_codigo_del_formulario_hijo()
    {
        Assert.Equal("FRM-ACT", ActCol(",\"def\":\" FRM-ACT \"").ActivityDefCode);
        Assert.Null(ActCol(",\"def\":\"\"").ActivityDefCode);
        Assert.Null(ActCol().ActivityDefCode);
    }

    [Fact]
    public void RecordPrefill_convierte_cada_valor_a_lo_que_guarda_el_campo()
    {
        const string estados = "[{\"id\":\"pen\",\"label\":\"Pendiente\"},{\"id\":\"rea\",\"label\":\"Realizada\"}]";
        var doc = FormGridActivities.RecordPrefill(
        [
            ("actividad", FormControlType.Text, FormSourceKind.Options, null),
            ("objetivo", FormControlType.TextArea, FormSourceKind.Options, null),
            ("fecha", FormControlType.DateTime, FormSourceKind.Options, null),
            ("asignacion", FormControlType.Select, FormSourceKind.SystemUser, null),
            ("estado", FormControlType.Select, FormSourceKind.Options, estados),
            ("otro", FormControlType.Select, FormSourceKind.Options, estados),
            ("foto", FormControlType.File, FormSourceKind.Options, null),
        ], Vals(("actividad", "reunion", "Reunion presencial"), ("objetivo", "Cerrar", null), ("fecha", "2026-12-05", null),
            ("asignacion", AnaId, "Ana"), ("estado", "x", "realizada"), ("otro", "x", "No existe"), ("foto", "a", null), ("sobra", "z", null)));

        Assert.Equal("Reunion presencial", doc["actividad"].Value);
        Assert.Equal("Cerrar", doc["objetivo"].Value);
        Assert.Equal("2026-12-05T00:00", doc["fecha"].Value);
        Assert.Equal(AnaId, doc["asignacion"].Value);
        Assert.Equal("rea", doc["estado"].Value);
        Assert.Equal(5, doc.Count);

        // Un nombre viejo sin enlazar no entra en una lista de usuarios, pero si en un campo de texto.
        var viejo = Vals(("asignacion", null, "Ana"));
        Assert.Empty(FormGridActivities.RecordPrefill([("asignacion", FormControlType.Select, FormSourceKind.SystemUser, null)], viejo));
        Assert.Equal("Ana", FormGridActivities.RecordPrefill([("asignacion", FormControlType.Text, FormSourceKind.Options, null)], viejo)["asignacion"].Value);
    }

    [Fact]
    public void FromRecord_deja_la_foto_y_el_enlace_sin_perder_lo_que_el_hijo_no_tiene()
    {
        FormGridActivityUser[] users = [new(AnaId, "Ana", null)];
        var reg = Guid.NewGuid();
        var previa = new FormGridActivity("reunion", 9, "Reunion", "viejo", "2026-01-01", "Luis", "ts", "u-9",
            new() { ["horas"] = new("2"), ["estado"] = new("pen") });
        Dictionary<string, FormFieldValue> data = new()
        {
            ["fecha"] = new("2026-12-05T10:30", "DateTime"),
            ["asignacion"] = new(AnaId, "Select"),
            ["estado"] = new("rea", "Select"),
        };

        var act = FormGridActivities.FromRecord(Reunion, 9, "ts", reg, ["fecha", "asignacion", "estado"], data, users, previa);
        var read = Assert.Single(FormGridActivities.Parse(FormGridActivities.Upsert(null, act)));
        Assert.Equal(reg.ToString(), read.Reg);
        Assert.Equal("2026-12-05", read.Fecha);
        Assert.Equal(AnaId, read.AsignacionId);
        Assert.Equal("Ana", read.Asignacion);
        Assert.Equal("viejo", read.Objetivo);                  // el hijo no tiene ese campo
        Assert.Equal("horas", Assert.Single(read.Campos!).Key); // "estado" ya vive en el hijo

        // Usuario que ya no esta en la lista: conserva el enlace y su nombre. Campo vaciado en el hijo: queda vacio.
        var retirado = FormGridActivities.FromRecord(Reunion, 9, "ts", reg, ["objetivo", "asignacion"],
            new Dictionary<string, FormFieldValue> { ["asignacion"] = new(AnaId, "Select") }, [], read);
        Assert.Equal("Ana", retirado.Asignacion);
        Assert.Equal(AnaId, retirado.AsignacionId);
        Assert.Null(retirado.Objetivo);
    }

    [Theory]
    [InlineData(FormControlType.TextArea, null, "col-12")]
    [InlineData(FormControlType.Date, "col-12", "col-12 col-sm-6")]
    [InlineData(FormControlType.Select, "", "col-12 col-sm-6")]
    [InlineData(FormControlType.Text, "col-md-4", "col-md-4")]
    public void RecordColumn_pone_dos_por_fila_y_respeta_el_ancho_del_disenador(FormControlType type, string? gridCol, string expected)
        => Assert.Equal(expected, FormGridActivities.RecordColumn(type, gridCol));
}
