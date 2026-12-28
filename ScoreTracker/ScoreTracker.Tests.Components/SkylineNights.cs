using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.WeeklyChallenge.Contracts;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

internal sealed class SkylineNights(MixEnum mix = MixEnum.Phoenix2)
{
    private static readonly Song Song = new("A Song", SongType.Arcade, new Uri("https://piu.test/song.png"), TimeSpan.FromMinutes(2), "Artist", null);

    private readonly List<Chart> _charts = [];
    private readonly List<PlayerMilestoneRecord> _milestones = [];
    private readonly List<ScoreHighlightRecord> _highlights = [];
    private readonly List<SessionHistory.Session> _sessions = [];
    private readonly Dictionary<Guid, Guid> _firstImports = [];
    private readonly List<PlayerBoards.WeeklyChart> _weekly = [];
    private readonly List<PlayerBoards.DailyStep> _daily = [];
    private SessionHistory.Session? _before;

    public MixEnum Mix => mix;

    public IReadOnlyList<Chart> Charts => _charts;

    public IReadOnlyList<PlayerMilestoneRecord> Milestones => _milestones;

    public IReadOnlyList<ScoreHighlightRecord> Highlights => _highlights;

    public PlayerBoards Boards => new(_weekly, _daily);

    public Dictionary<Name, int> TitleHolders { get; } = [];

    public SessionHistory History => new(_sessions, _before, PlaysCountSince);

    public DateTimeOffset? PlaysCountSince { get; set; }

    public PlayerStatsRecord? Today { get; set; }

    public PlayerSkyline Skyline => new(mix, History, _charts.ToDictionary(chart => chart.Id), _milestones, Today, _highlights, Boards) { TitleHolders = TitleHolders };

    public static PlayerStatsRecord Stats(double pumbility = 0, double singles = 1, double doubles = 1, int? place = null, int? placeOnSingles = null, int? placeOnDoubles = null, DateTimeOffset? boardOf = null) =>
        new(Guid.NewGuid(), 0, 1, 0, 0, 0, pumbility, 0, 0, 0, 0, 0, 0, 0, 0, 1, singles, doubles, place, placeOnSingles, placeOnDoubles, boardOf);

    public static DateTimeOffset At(int month, int day, int hour = 20, int minute = 0) => new(new DateTime(2026, month, day, hour, minute, 0, DateTimeKind.Local));

    public Chart Chart(ChartType type, int level, string? song = null)
    {
        var chart = new Chart(Guid.NewGuid(), mix, song == null ? Song : Song with { Name = song }, type, level, mix, null, 900);
        _charts.Add(chart);
        return chart;
    }

    public Chart Ghost(ChartType type, int level, string? song = null)
    {
        Chart(type, level, song);
        return _charts[^1] = _charts[^1] with { IsGhost = true };
    }

    public IEnumerable<Chart> ChartsFor(GetChartsQuery asked) => _charts.Where(chart => asked.IncludeGhosts || !chart.IsGhost);

    public Play[] New(ChartType type, int level, int many = 1) => Enumerable.Range(0, many).Select(_ => New(Chart(type, level))).ToArray();

    public void Fill(ChartType type, int level, int size)
    {
        for (var held = _charts.Count(chart => chart.Type == type && chart.Level == level); held < size; held++) Chart(type, level);
    }

    public static Play New(Chart chart) => new(chart.Id, ScoreEventClassification.NewPass);

    public static Play Better(Chart chart) => new(chart.Id, ScoreEventClassification.Upscore);

    public static Play Fail(Chart chart) => new(chart.Id, ScoreEventClassification.Break);

    public Play[] Broken(ChartType type, int level) => [new(Chart(type, level).Id, ScoreEventClassification.Break)];

    public Guid Night(DateTimeOffset start, params Play[] plays) => Night(start, Sums(plays.Length), plays);

    public Guid Night(DateTimeOffset start, SessionHistory.SessionSums sums, params Play[] plays)
    {
        var id = Guid.NewGuid();
        _firstImports[id] = Guid.NewGuid();
        _sessions.Add(Told(id, start, plays) with { Sums = sums });
        return id;
    }

    public static SessionHistory.SessionSums Sums(int plays = 0, int arrows = 0, int perfects = 0, double hours = 0, int days = 1, int perfectGames = 0) => new(arrows, perfects, TimeSpan.FromHours(hours), plays, days, perfectGames);

    public void LastCameFrom(string source, string? gameTag = null) => _sessions[^1] = _sessions[^1] with { GameTag = gameTag, Group = _sessions[^1].Group with { Source = source } };

    public Guid FirstImportOf(Guid night) => _firstImports[night];

    public void BeforeSessions(DateTimeOffset start, params Play[] plays) => _before = Told(null, start, plays);

    public void Earned(Chart chart, HighlightFlags flags, HighlightDetail? detail = null) =>
        _highlights.Add(new ScoreHighlightRecord(chart.Id, _sessions[^1].Group.SessionId, At(8, 25).AddMinutes(_highlights.Count), flags, chart.Level, null, detail));

    public void Moved(Guid session, MilestoneKind kind, double? from, double? to, string? detail = null, string? title = null) =>
        _milestones.Add(new PlayerMilestoneRecord(kind, session, new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddMinutes(_milestones.Count), from, to, title, detail));

    public void Placed(Chart chart, DateTimeOffset noted, int place, int? now = null, int players = 5, bool isRunning = false, int score = 960_000)
    {
        var week = PlayWeek.Of(PlayDay.Of(noted));
        _weekly.RemoveAll(entry => (entry.Week, entry.ChartId) == (week, chart.Id));
        _weekly.Add(new PlayerBoards.WeeklyChart(week, chart.Id, score, now ?? place, players, isRunning));
        _milestones.Add(new PlayerMilestoneRecord(MilestoneKind.WeeklyPlacement, null, noted, null, place, chart.Song.Name, chart.DifficultyString));
    }

    public void OnTheBoard(Chart chart, DateTimeOffset at, int place) => _weekly.Add(new PlayerBoards.WeeklyChart(PlayWeek.Of(PlayDay.Of(at)), chart.Id, 950_000, place, 5, false));

    public void OnTheDay(Chart chart, DateTimeOffset at, int place, int players, bool isLimbo = false, int score = 960_000) => _daily.Add(new PlayerBoards.DailyStep(PlayDay.Of(at), chart.Id, score, place, players, false, isLimbo));

    private SessionHistory.Session Told(Guid? id, DateTimeOffset start, Play[] plays)
    {
        var rows = plays.Select((play, at) => new RecentSessionsPage.ScoreEventRecord(play.Chart, start.AddMinutes(play.After ?? at), 960_000, "SuperbGame", play.What == ScoreEventClassification.Break, "officialImport", id, play.What, null, PlayNumber: 1)).Zip(plays, (row, play) => play.Kept(row)).ToArray();
        return new SessionHistory.Session(new RecentSessionsPage.SessionGroup(id, id is { } stored ? [_firstImports[stored], stored] : [], null, mix, "officialImport", rows[0].OccurredAt, rows[^1].OccurredAt, rows.Reverse().ToArray()),
            null, Sums(rows.Length));
    }

    public sealed record Play(Guid Chart, ScoreEventClassification What, int? After = null)
    {
        public Func<RecentSessionsPage.ScoreEventRecord, RecentSessionsPage.ScoreEventRecord> Kept { get; init; } = row => row;

        public Play On(DateTimeOffset night, DateTimeOffset moment) => this with { After = (int)(moment - night).TotalMinutes };

        public Play Scoring(int score, int? was = null) => Told(row => row with { Score = score, PreviousBest = was });

        public Play PassedElsewhere() => Told(row => row with { IsReclear = true });

        public Play Told(Func<RecentSessionsPage.ScoreEventRecord, RecentSessionsPage.ScoreEventRecord> more) => this with { Kept = row => more(Kept(row)) };
    }
}
