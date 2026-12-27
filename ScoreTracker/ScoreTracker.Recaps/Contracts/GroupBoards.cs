namespace ScoreTracker.Recaps.Contracts;

public sealed record GroupBoards<TGroup>(int Groups,
    IReadOnlyDictionary<GroupBoard2026, IReadOnlyList<Standing<TGroup>>> Boards) where TGroup : notnull
{
    private const int TopThree = 3;

    public bool EveryGroupIsTopThreeAtSomething { get; init; }

    public GroupBoards<TGroup> Among(IReadOnlyCollection<TGroup> groups)
    {
        var boards = Boards.ToDictionary(board => board.Key, board => PlacedAnew(board.Value.Where(standing => groups.Contains(standing.Group)).ToArray()));
        return this with
        {
            Groups = boards.Values.SelectMany(standings => standings).Select(standing => standing.Group).Distinct().Count(), Boards = boards
        };
    }

    public Standing<TGroup>? PlaceOf(TGroup group, GroupBoard2026 board)
    {
        return Boards.GetValueOrDefault(board)?.FirstOrDefault(standing => standing.Group.Equals(group));
    }

    public bool IsRanked(TGroup group)
    {
        return Boards.Keys.Any(board => PlaceOf(group, board) != null);
    }

    public BestAt BestAt(TGroup group, int boardsAtMost, IReadOnlyCollection<GroupBoard2026> toldAlready)
    {
        var places = PlacesOf(group).Where(standing => standing.Place <= TopThree && !toldAlready.Contains(standing.Board)
                && PlaceOf(group, standing.Board)!.Figure > 0)
            .ToArray();
        var isFirst = places is [{ Place: 1 }, ..];
        return new BestAt(isFirst, places.Where(standing => !isFirst || standing.Place == 1)
            .Take(boardsAtMost).Select(standing => standing.Board).ToArray());
    }

    public IReadOnlyList<GroupBoard2026> WhereItStandsBest(TGroup group)
    {
        return PlacesOf(group).Take(1).Select(standing => standing.Board).ToArray();
    }

    private static IReadOnlyList<Standing<TGroup>> PlacedAnew(IReadOnlyCollection<Standing<TGroup>> standings)
    {
        return standings.Select(standing => standing with { Place = 1 + standings.Count(other => other.Figure > standing.Figure) }).ToArray();
    }

    private IEnumerable<(GroupBoard2026 Board, int Place)> PlacesOf(TGroup group)
    {
        return Boards.Keys.Where(board => board != GroupBoard2026.CoOpsPassedTogether)
            .Select(board => (Board: board, PlaceOf(group, board)?.Place)).Where(standing => standing.Place != null)
            .Select(standing => (standing.Board, standing.Place!.Value)).OrderBy(standing => standing.Value)
            .ThenBy(standing => standing.Board);
    }
}

[ExcludeFromCodeCoverage]
public sealed record Standing<TGroup>(TGroup Group, int Place, double Figure);

[ExcludeFromCodeCoverage]
public sealed record BestAt(bool IsFirst, IReadOnlyList<GroupBoard2026> Boards);
