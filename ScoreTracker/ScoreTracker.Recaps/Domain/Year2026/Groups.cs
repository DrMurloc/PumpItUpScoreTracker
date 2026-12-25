using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Groups
{
    private const int PlayersToBeRanked = 5;
    private const int TopThree = 3;

    private readonly IReadOnlyDictionary<Guid, long> _firstPassOf;

    public Groups(IReadOnlyCollection<PlaysOfAMember> players, Everybody everybody)
    {
        _firstPassOf = players.SelectMany(player => player.FirstPasses).GroupBy(pass => pass.ChartId, pass => pass.At)
            .ToDictionary(chart => chart.Key, chart => chart.Min());
        Flags = BoardsOf(players.Where(player => player.Country != null)
                .GroupBy(player => player.Country!, StringComparer.Ordinal).ToDictionary(flag => flag.Key, flag => flag.ToArray()),
            player => player.Member.DaysForTheFlag);

        var byId = players.ToDictionary(player => player.Member.Id);
        Communities = BoardsOf(everybody.Communities.ToDictionary(community => community.Id, community => community.Members
            .Where(byId.ContainsKey).Select(member => byId[member]).ToArray()), player => player.Member.DaysOnPhoenix2);
    }

    public GroupBoards<string> Flags { get; }

    public GroupBoards<Guid> Communities { get; }

    private GroupBoards<TGroup> BoardsOf<TGroup>(IReadOnlyDictionary<TGroup, PlaysOfAMember[]> groups,
        Func<PlaysOfAMember, IReadOnlySet<DateOnly>> daysOf) where TGroup : notnull
    {
        var ranked = groups.Where(group => group.Value.Count(player => player.Songs > 0) >= PlayersToBeRanked).ToArray();
        var figures = ranked.SelectMany(group => FiguresOf(group.Value.Where(player => player.Songs > 0).ToArray())
                .Append((Board: GroupBoard2026.BestScores, Figure: Together(group.Value, player => player.BestScores)))
                .Append((Board: GroupBoard2026.DaysInARow, Figure: LongestRun(group.Value.SelectMany(daysOf))))
                .Select(figure => (figure.Board, Group: group.Key, figure.Figure)))
            .ToLookup(figure => figure.Board, figure => (figure.Group, figure.Figure));
        var boards = Enum.GetValues<GroupBoard2026>()
            .ToDictionary(board => board, board => StandingsOf(figures[board].ToArray()));
        return new GroupBoards<TGroup>(ranked.Length, boards)
        {
            EveryGroupIsTopThreeAtSomething = ranked.Length > 0 && ranked.All(group => boards.Values
                .Any(standings => standings.Any(standing => standing is { Place: <= TopThree, Figure: > 0 } && standing.Group.Equals(group.Key))))
        };
    }

    private IEnumerable<(GroupBoard2026 Board, double Figure)> FiguresOf(IReadOnlyCollection<PlaysOfAMember> players)
    {
        yield return (GroupBoard2026.FirstPasses, Together(players, player => player.FirstPasses
            .Where(pass => pass.At == _firstPassOf[pass.ChartId]).Select(pass => pass.ChartId)));
        yield return (GroupBoard2026.WorldBoards, Together(players, player => player.WorldBoards));
        yield return (GroupBoard2026.CoOpsPassedTogether, Together(players, player => player.CoOps));
        foreach (var board in PlaysOfAMember.Numbers.Keys)
            yield return (board, Middle.Of(players.Select(player => player.NumberOn(board))));
        foreach (var board in PlaysOfAMember.Shares.Keys)
            if (players.Select(player => player.ShareOn(board)).OfType<double>().ToArray()
                is { Length: >= PlayersToBeRanked } measured)
                yield return (board, measured.Average());
    }

    private static int Together(IEnumerable<PlaysOfAMember> players, Func<PlaysOfAMember, IEnumerable<Guid>> chartsOf)
    {
        return players.SelectMany(chartsOf).Distinct().Count();
    }

    private static IReadOnlyList<Standing<TGroup>> StandingsOf<TGroup>(IReadOnlyCollection<(TGroup Group, double Figure)> figures)
        where TGroup : notnull
    {
        return figures.OrderByDescending(group => group.Figure).ThenBy(group => group.Group.ToString(), StringComparer.Ordinal)
            .Select(group => new Standing<TGroup>(group.Group, 1 + figures.Count(other => other.Figure > group.Figure), group.Figure))
            .ToArray();
    }

    private static double LongestRun(IEnumerable<DateOnly> days)
    {
        var (longest, run, before) = (0, 0, DateOnly.MinValue);
        foreach (var day in days.Distinct().Order())
        {
            run = day == before.AddDays(1) ? run + 1 : 1;
            longest = Math.Max(longest, run);
            before = day;
        }

        return longest;
    }
}
