using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class Groups
{
    private const int PlayersToBeRanked = 5;
    private const int TopThree = 3;
    private const int RematchesToJudge = 20;

    private static readonly IReadOnlyDictionary<GroupBoard2026, Func<YearForOthers, double>> Numbers =
        new Dictionary<GroupBoard2026, Func<YearForOthers, double>>
        {
            [GroupBoard2026.PerfectGames] = player => player.PerfectGames,
            [GroupBoard2026.Songs] = player => player.DatedPlays,
            [GroupBoard2026.Days] = player => player.DaysOnPhoenix2.Length
        };

    private static readonly IReadOnlyDictionary<GroupBoard2026, Func<YearForOthers, Crowd, double?>> Shares =
        new Dictionary<GroupBoard2026, Func<YearForOthers, Crowd, double?>>
        {
            [GroupBoard2026.FullSongsAndRemixes] = Measured(Badge2026.AreWeThereYet),
            [GroupBoard2026.Hardmode] = Measured(Badge2026.EasyModeIsRightThere),
            [GroupBoard2026.KPop] = Measured(Badge2026.MainDancer),
            [GroupBoard2026.CoOps] = Measured(Badge2026.WhosGotPlayer2),
            [GroupBoard2026.SkippedCharts] = Measured(Badge2026.BeforeItWasCool),
            [GroupBoard2026.NewCharts] = Measured(Badge2026.NoSecondDates),
            [GroupBoard2026.Revenge] = Measured(Badge2026.ThisIsntOver),
            [GroupBoard2026.TitleCharts] = Measured(Badge2026.WillDanceForTitles),
            [GroupBoard2026.WeeklyCharts] = (player, _) =>
                player is { HasFiftyPlays: true, WeeksOfTheWeeklyCharts: { All: > 0 } weeks } ? weeks.Value : null,
            [GroupBoard2026.SongsFromBeforeFiesta] = Measured(Badge2026.BanYaRaisedYouRight),
            [GroupBoard2026.PlayedTogether] = Measured(Badge2026.JoinedAtTheBar),
            [GroupBoard2026.OldScoresBeaten] = (player, _) => player.RematchesWon is { All: >= RematchesToJudge } won ? won.Value : null
        };

    private readonly Crowd _crowd;
    private readonly ILookup<Guid, Guid> _firstPasses;
    private readonly ILookup<Guid, Guid> _topScores;

    public Groups(Everybody everybody)
    {
        _crowd = everybody.Crowd;
        _topScores = everybody.TopScores();
        var firstPasses = _crowd.People.SelectMany(player => player.Finishes.Where(finish => !finish.IsBroken)
            .DistinctBy(pass => pass.ChartId).Select(pass => (player.Person, pass.ChartId, Second: pass.At / TimeSpan.TicksPerSecond))).ToArray();
        var first = firstPasses.AggregateBy(pass => pass.ChartId, long.MaxValue, (earliest, pass) => Math.Min(earliest, pass.Second)).ToDictionary();
        _firstPasses = firstPasses.Where(pass => pass.Second == first[pass.ChartId]).ToLookup(pass => pass.Person, pass => pass.ChartId);

        Flags = BoardsOf(_crowd.People.Where(player => player.Country != null)
                .GroupBy(player => player.Country.ToString()!, StringComparer.Ordinal).ToDictionary(flag => flag.Key, flag => flag.ToArray()),
            player => player.DaysForTheFlag);

        var byId = _crowd.People.ToDictionary(player => player.Person);
        Communities = BoardsOf(everybody.There.Communities.ToDictionary(community => community.Id, community => community.Members
            .Where(byId.ContainsKey).Select(member => byId[member]).ToArray()), player => player.DaysOnPhoenix2);
    }

    public GroupBoards<string> Flags { get; }

    public GroupBoards<Guid> Communities { get; }

    public static bool IsRanked(IEnumerable<YearForOthers> players)
    {
        return players.Count(player => player.DatedPlays > 0) >= PlayersToBeRanked;
    }

    private GroupBoards<TGroup> BoardsOf<TGroup>(IReadOnlyDictionary<TGroup, YearForOthers[]> groups,
        Func<YearForOthers, DateOnly[]> daysOf) where TGroup : notnull
    {
        var ranked = groups.Where(group => IsRanked(group.Value)).ToArray();
        var figures = ranked.SelectMany(group => FiguresOf(group.Value.Where(player => player.DatedPlays > 0).ToArray())
                .Append((Board: GroupBoard2026.BestScores, Figure: Together(group.Value, player => _topScores[player.Person])))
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

    private IEnumerable<(GroupBoard2026 Board, double Figure)> FiguresOf(IReadOnlyCollection<YearForOthers> players)
    {
        yield return (GroupBoard2026.FirstPasses, Together(players, player => _firstPasses[player.Person]));
        yield return (GroupBoard2026.WorldBoards, Together(players, player => player.WorldBoards));
        yield return (GroupBoard2026.CoOpsPassedTogether, Together(players, player => player.Charts
            .Where(chart => chart.IsPassed && _crowd.Charts.All.GetValueOrDefault(chart.ChartId)?.Type == ChartType.CoOp).Select(chart => chart.ChartId)));
        yield return (GroupBoard2026.HardPasses, players.Sum(player => player.HardPasses));
        foreach (var (board, numberOf) in Numbers)
            yield return (board, Middle.Of(players.Select(numberOf)));
        foreach (var (board, shareOf) in Shares)
            if (players.Select(player => shareOf(player, _crowd)).OfType<double>().ToArray() is { Length: >= PlayersToBeRanked } measured)
                yield return (board, measured.Average());
    }

    private static Func<YearForOthers, Crowd, double?> Measured(Badge2026 badge)
    {
        return (player, crowd) => crowd.Measured(player, badge)?.Value;
    }

    private static int Together(IEnumerable<YearForOthers> players, Func<YearForOthers, IEnumerable<Guid>> chartsOf)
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
