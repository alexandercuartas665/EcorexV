using Ecorex.Application.Historicos;
using Ecorex.Application.Pronosticos;
using Ecorex.Domain.Entities;
using Xunit;

namespace Ecorex.Application.Tests;

/// <summary>Armar un modelo con la IA (ADR-0241): la respuesta se lee con cuidado y nunca se crea nada sola.</summary>
public sealed class PronosticoIaTests
{
    private static readonly HistoricoDto[] Hs =
    [
        new(Guid.NewGuid(), null, "Ventas de repuestos", 1200, 0, new DateOnly(2021, 1, 1), new DateOnly(2025, 12, 1), null, null, true, 0),
        new(Guid.NewGuid(), null, "Ventas de ropa", 800, 0, null, null, null, null, true, 0)
    ];

    private static readonly ExistenciaDto[] Es = [new(Guid.NewGuid(), null, "Bodega ropa", 30, [], [], [], 0, 0, null)];

    [Fact]
    public void Una_respuesta_clara_llena_el_asistente_con_lo_elegido()
    {
        var p = PronosticoIaService.Leer("Claro: {\"tipo\":\"ropa\",\"nombre\":\"Tallas que faltan\",\"historico\":2,\"existencias\":1,\"cada\":\"semana\",\"dia\":1,\"falta\":[],\"respuesta\":\"Listo\"} fin", Hs, Es);
        Assert.True(p.Ok);
        var m = p.Modelo!;
        Assert.Equal((PronosticoTipo.Ropa, "Tallas que faltan", Hs[1].ContainerId, Es[0].ContainerId), (m.Tipo, m.Nombre, m.HistoricoId, m.ExistenciaId));
        Assert.Equal(new PronosticoHorario(PronosticoCada.Semana, 1, new TimeOnly(5, 0)), m.Horario);
        Assert.Equal(PronosticoMetodos.Todos.Count, m.Metodos.Count);
        Assert.Equal((5, 12), (m.Anios, m.Oculto));
        Assert.DoesNotContain(p.Renglones, r => r.Falta);
        Assert.Equal("Listo", p.Respuesta);
    }

    [Fact]
    public void Lo_que_no_se_entiende_queda_de_ejemplo_y_se_pide_confirmar()
    {
        var p = PronosticoIaService.Leer("{\"tipo\":\"otra cosa\",\"historico\":9,\"existencias\":7,\"falta\":[\"Quien carga las existencias?\"]}", Hs, Es);
        Assert.True(p.Ok);
        Assert.Equal((PronosticoTipo.Inventario, Hs[0].ContainerId, (Guid?)null, (PronosticoHorario?)null), (p.Modelo!.Tipo, p.Modelo.HistoricoId, p.Modelo.ExistenciaId, p.Modelo.Horario));
        Assert.Equal(4, p.Renglones.Count(r => r.Falta));
        Assert.Contains(p.Renglones, r => r.Texto == "Quien carga las existencias?");
    }

    [Fact]
    public void Un_presupuesto_no_usa_existencias_y_una_respuesta_rota_no_propone_nada()
    {
        var p = PronosticoIaService.Leer("{\"tipo\":\"presupuesto\",\"historico\":1,\"existencias\":1}", Hs, Es);
        Assert.Null(p.Modelo!.ExistenciaId);
        Assert.DoesNotContain(p.Renglones, r => r.Falta);
        Assert.False(PronosticoIaService.Leer("no se", Hs, Es).Ok);
        Assert.False(PronosticoIaService.Leer("{\"tipo\": ", Hs, Es).Ok);
        Assert.Null(PronosticoIaService.Leer("[1,2]", Hs, Es).Modelo);
    }
}
