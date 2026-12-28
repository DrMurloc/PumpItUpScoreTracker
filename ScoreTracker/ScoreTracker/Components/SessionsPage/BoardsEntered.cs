using ScoreTracker.Domain.Services;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record WeeklyPlace(PlayerBoards.WeeklyChart Board, int At, SessionPlay Best, int Place)
{
    public Chart Chart => Best.Chart;

    public bool IsFirst => Place == 1;
}

public sealed record DailyPlace(PlayerBoards.DailyStep Board, int At, SessionPlay Best)
{
    public Chart Chart => Best.Chart;

    public bool IsFirst => Board.Place == 1;

    public bool IsFirstOfSeveral => IsFirst && Board.Players > 1;
}

public sealed record WeekEntered(DateOnly Monday, int Charts, int Firsts);

public sealed class BoardsEntered
{
    private const int DaysInAWeek = 7;

    private readonly IReadOnlyList<WeeklyPlace> _weekly;
    private readonly IReadOnlyList<DailyPlace> _daily;
    private readonly IReadOnlyList<PlayerBoards.WeeklyChart> _weeklyOfNoSession;
    private readonly IReadOnlyList<PlayerBoards.DailyStep> _dailyOfNoSession;

    public BoardsEntered(PlayerSkyline skyline, PlayerBoards boards, IEnumerable<PlayerMilestoneRecord> milestones)
    {
        var noted = milestones.Where(each => each is { Kind: MilestoneKind.WeeklyPlacement, NewValue: not null }).OrderBy(each => each.OccurredAt)
            .ToLookup(each => (each.Title, each.Detail, Week: PlayWeek.Of(PlayDay.Of(each.OccurredAt))));
        _weekly = (from board in boards.WeeklyCharts
            where skyline.Charts.ContainsKey(board.ChartId)
            let chart = skyline.Charts[board.ChartId]
            let plays = skyline.PlaysOn(chart).ToArray()
            where plays.Any(kept => kept.Play.Score == (int)board.Score)
            from place in noted[(chart.Song.Name.ToString(), chart.DifficultyString, board.Week)]
            let held = plays.Where(kept => kept.Play.OccurredAt <= place.OccurredAt).ToArray()
            where held.Length > 0
            group (int)place.NewValue!.Value by (Board: board, Chart: chart, At: held.Max(kept => kept.At))
            into taken
            select new WeeklyPlace(taken.Key.Board, taken.Key.At, BestIn(taken.Key.At, taken.Key.Chart, skyline.PlaysOn(taken.Key.Chart), taken.Key.Board.Score), taken.Last())).ToArray();
        _daily = (from board in boards.DailySteps
            where skyline.Charts.ContainsKey(board.ChartId)
            let chart = skyline.Charts[board.ChartId]
            let plays = skyline.PlaysOn(chart).Where(kept => PlayDay.Of(kept.Play.OccurredAt) == board.Day).ToArray()
            where plays.Length > 0
            let at = plays.Max(kept => kept.At)
            select new DailyPlace(board, at, BestIn(at, chart, plays, board.Score))).ToArray();
        _weeklyOfNoSession = boards.WeeklyCharts.Except(_weekly.Select(place => place.Board)).ToArray();
        _dailyOfNoSession = boards.DailySteps.Except(_daily.Select(place => place.Board)).ToArray();
    }

    public IReadOnlyList<WeeklyPlace> WeeklyOf(SkylineSession session) => _weekly.Where(place => place.At == session.At)
        .OrderBy(place => place.Place).ThenByDescending(place => (int)place.Chart.Level).ThenBy(place => place.Chart.Type).ThenBy(place => place.Chart.Song.Name.ToString(), StringComparer.Ordinal).ToArray();

    public IReadOnlyList<WeekEntered> WeeksUpTo(SkylineSession session)
    {
        var weeks = _weekly.Where(place => place.At <= session.At).ToLookup(place => place.Board.Week);
        if (weeks.Count == 0) return [];

        var last = weeks.Max(week => week.Key);
        var others = _weeklyOfNoSession.Where(board => board.Week <= last).ToLookup(board => board.Week);
        var first = weeks.Select(week => week.Key).Concat(others.Select(week => week.Key)).Min();
        return Enumerable.Range(0, (last.DayNumber - first.DayNumber) / DaysInAWeek + 1).Select(at => first.AddDays(at * DaysInAWeek))
            .Select(monday => new WeekEntered(monday, ChartsIn(weeks[monday]) + others[monday].Count(), ChartsIn(weeks[monday].Where(place => place.IsFirst)) + others[monday].Count(board => board.Place == 1))).ToArray();
    }

    public DailyPlace? DailyOf(SkylineSession session) => _daily.Where(place => place.At == session.At)
        .OrderByDescending(place => place.IsFirstOfSeveral).ThenBy(place => place.Board.Place).ThenByDescending(place => place.Board.Day).FirstOrDefault();

    public IReadOnlyList<DailyPlace> DailyUpTo(SkylineSession session) => _daily.Where(place => place.At <= session.At).OrderByDescending(place => place.Board.Day).ToArray();

    public int DailyStepsUpTo(SkylineSession session)
    {
        var played = DailyUpTo(session);
        return played.Count + _dailyOfNoSession.Count(board => board.Day <= played.Max(place => place.Board.Day));
    }

    private static int ChartsIn(IEnumerable<WeeklyPlace> places) => places.DistinctBy(place => place.Board.ChartId).Count();

    private static SessionPlay BestIn(int session, Chart chart, IEnumerable<KeptPlay> plays, int entered) =>
        new(0, plays.Where(kept => kept.At == session).OrderByDescending(kept => kept.Play.Score <= entered).ThenByDescending(kept => kept.Play.Score).First().Play, chart);
}
