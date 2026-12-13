using Ecorex.Application.Tenancy;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Tests;

/// <summary>Orden en cascada de las tarjetas por columna del tablero (preferencia por usuario).</summary>
public class BoardColumnSortTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static ActivityCardDto Card(
        string number, string title, TaskPriority prio = TaskPriority.Medium, DateTimeOffset? due = null,
        string? assignee = null, DateTimeOffset? entered = null, string? requester = null)
        => new(Guid.NewGuid(), number, title, null, prio, TaskItemStatus.Pending, null, due,
            0, 0, 0, null,
            assignee is null ? null : new ActivityBoardMemberDto(Guid.NewGuid(), "XX", assignee),
            Array.Empty<ActivityBoardMemberDto>(), 0, 0, Array.Empty<TaskItemTagDto>(),
            Guid.Empty, 0, 0, CreatedAt: T0, ColumnEnteredAt: entered, RequesterName: requester);

    private static string[] Numbers(IEnumerable<ActivityCardDto> cards) => cards.Select(c => c.Number).ToArray();

    [Fact]
    public void SinNiveles_DevuelveElOrdenManual()
    {
        var cards = new[] { Card("T3", "c"), Card("T1", "a") };
        Assert.Same(cards, BoardColumnSort.Apply(cards, Array.Empty<BoardSortLevel>()));
    }

    [Fact]
    public void Cascada_FechaLuegoPrioridad_VaciosAlFinal()
    {
        var cards = new[]
        {
            Card("T1", "a", TaskPriority.Low, T0.AddDays(2)),
            Card("T2", "b", TaskPriority.High, null),
            Card("T3", "c", TaskPriority.High, T0.AddDays(2)),
            Card("T4", "d", TaskPriority.Medium, T0.AddDays(1)),
        };

        var asc = BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("due", false), new BoardSortLevel("priority", true) });
        Assert.Equal(new[] { "T4", "T3", "T1", "T2" }, Numbers(asc));

        // Descendente: la sin fecha sigue al final.
        var desc = BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("due", true), new BoardSortLevel("priority", true) });
        Assert.Equal(new[] { "T3", "T1", "T4", "T2" }, Numbers(desc));
    }

    [Fact]
    public void Numero_EsNatural_Y_Empates_RespetanElOrdenManual()
    {
        var cards = new[] { Card("T00123", "x"), Card("T00017", "x"), Card("T00099", "x") };
        Assert.Equal(new[] { "T00017", "T00099", "T00123" }, Numbers(BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("number", false) })));
        // Mismo titulo para todos: el orden manual se conserva.
        Assert.Equal(new[] { "T00123", "T00017", "T00099" }, Numbers(BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("title", false) })));
    }

    [Fact]
    public void Titulo_UsaElContacto_CuandoLaTarjetaLoMuestra_Y_EncargadoVacioAlFinal()
    {
        var cards = new[]
        {
            Card("T1", "Zeta", assignee: "Bruno", requester: "Ana"),
            Card("T2", "Alfa", assignee: null, requester: "Carlos"),
            Card("T3", "Media", assignee: "Andrea", requester: "Beatriz"),
        };
        Assert.Equal(new[] { "T1", "T3", "T2" }, Numbers(BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("title", false) }, primaryContact: true)));
        Assert.Equal(new[] { "T2", "T3", "T1" }, Numbers(BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("title", false) }, primaryContact: false)));
        Assert.Equal(new[] { "T3", "T1", "T2" }, Numbers(BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("assignee", false) })));
    }

    [Fact]
    public void Llegada_ALaColumna_CaeAFechaDeCreacion()
    {
        var cards = new[] { Card("T1", "a", entered: T0.AddDays(3)), Card("T2", "b", entered: null), Card("T3", "c", entered: T0.AddDays(1)) };
        // T2 sin fecha de entrada usa CreatedAt (T0): es la mas antigua.
        Assert.Equal(new[] { "T2", "T3", "T1" }, Numbers(BoardColumnSort.Apply(cards, new[] { new BoardSortLevel("entered", false) })));
    }

    [Fact]
    public void Preferencias_IdaYVuelta_Normalizadas()
    {
        var col1 = Guid.NewGuid();
        var col2 = Guid.NewGuid();
        var json = BoardColumnSort.Serialize(new Dictionary<Guid, IReadOnlyList<BoardSortLevel>>
        {
            [col1] = new[] { new BoardSortLevel("due", false), new BoardSortLevel("priority", true) },
            [col2] = Array.Empty<BoardSortLevel>(),
        });
        var back = BoardColumnSort.Parse(json);
        Assert.Single(back);
        Assert.Equal(new[] { new BoardSortLevel("due", false), new BoardSortLevel("priority", true) }, back[col1]);

        // Campos desconocidos, repetidos y mas de 3 niveles se limpian; JSON roto = sin orden.
        var clean = BoardColumnSort.Normalize(new[]
        {
            new BoardSortLevel("nope", false), new BoardSortLevel("due", false), new BoardSortLevel("due", true),
            new BoardSortLevel("priority", false), new BoardSortLevel("title", false), new BoardSortLevel("number", false),
        });
        Assert.Equal(new[] { "due", "priority", "title" }, clean.Select(l => l.Field));
        Assert.Empty(BoardColumnSort.Parse("{roto"));
        Assert.Empty(BoardColumnSort.Parse(null));
    }
}
