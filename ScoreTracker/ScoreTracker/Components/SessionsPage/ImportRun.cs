using ScoreTracker.Domain.Models;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.SessionsPage;

public enum ImportRunStage
{
    Unheard,
    SigningIn,
    Reading,
    Saving,
    Counting
}

public sealed record JustSaved(int Turn, Chart Chart, int? Score, bool IsBroken, int By);

public sealed class ImportRun
{
    private const int MostShown = 30;

    private readonly List<RecentSessionsPage.ScoreEventRecord> _saved = [];
    private readonly Dictionary<Guid, int?> _bests;
    private int _heard;

    public ImportRun(PlayerSkyline skyline, string? card, Guid? alreadyIn = null)
    {
        Card = string.IsNullOrWhiteSpace(card) ? null : card;
        var earlier = alreadyIn is { } session ? skyline.History.Sessions.SelectMany(told => told.Group.Rows).Where(play => play.SessionId == session && play.Classification != ScoreEventClassification.Played).OrderBy(play => play.OccurredAt).ToArray() : [];
        Before = alreadyIn is { } own && skyline.Holding(own) != null ? skyline.Of(Without(own, skyline.History)) : skyline;
        _bests = Before.Sessions.SelectMany(told => told.Told.Group.Rows).Where(IsAPass).GroupBy(play => play.ChartId).ToDictionary(chart => chart.Key, chart => chart.Max(play => play.Score));
        Skyline = Before;
        Add(earlier.Select(play => (play.ChartId, play.Score, play.Plate, play.IsBroken, play.OccurredAt)));
    }

    public static ImportRun? AlreadyGoing(SessionsAnswers answers) =>
        answers.Import is { IsRunning: true } import && import.Mix == answers.Skyline.Mix ? new ImportRun(answers.Skyline, import.NextCard, import.SessionStillOpen) : null;

    public string? Card { get; }

    public PlayerSkyline Before { get; }

    public PlayerSkyline Skyline { get; private set; }

    public ImportStep? Step { get; private set; }

    public ImportRunStage Stage { get; private set; }

    public bool HasBegunSaving => Stage == ImportRunStage.Saving || Saved > 0;

    public int At => Before.Sessions.Count;

    public int Saved => _saved.Count;

    public int New { get; private set; }

    public int Better { get; private set; }

    public int PassedSoFar => (Before.Latest?.PassedSoFar ?? 0) + New;

    public JustSaved? Hardest { get; private set; }

    public IReadOnlyList<JustSaved> JustIn { get; private set; } = [];

    public void Hear(ImportStep? step, bool isAnswering, IReadOnlyList<RecordedPhoenixScore> saved)
    {
        var news = saved.Skip(_heard).ToArray();
        _heard = saved.Count;
        Add(news.Select(score => (score.ChartId, (int?)score.Score, score.Plate?.ToString(), score.IsBroken, score.RecordedDate)));
        Step = step ?? Step;
        Stage = Step switch
        {
            { Total: > 0 } => ImportRunStage.Saving,
            { Levels: > 0 } => ImportRunStage.Counting,
            { Page: not null } => ImportRunStage.Reading,
            _ when isAnswering && _saved.Count == 0 => ImportRunStage.SigningIn,
            _ => Stage
        };
    }

    private void Add(IEnumerable<(Guid Chart, int? Score, string? Plate, bool IsBroken, DateTimeOffset At)> scores)
    {
        var before = _saved.Count;
        foreach (var (chart, score, plate, isBroken, at) in scores)
        {
            if (_saved.Any(play => play.ChartId == chart && play.Score == score)) continue;
            var wasPassed = _bests.TryGetValue(chart, out var best);
            var what = isBroken ? ScoreEventClassification.Break : wasPassed ? ScoreEventClassification.Upscore : ScoreEventClassification.NewPass;
            _saved.Add(new RecentSessionsPage.ScoreEventRecord(chart, at, score, plate, isBroken, "", null, what, best));
            if (!isBroken) _bests[chart] = score;
        }

        if (_saved.Count == before) return;
        New = _saved.Count(play => play.Classification == ScoreEventClassification.NewPass);
        Better = _saved.Count(play => play.Classification == ScoreEventClassification.Upscore);
        var known = _saved.Select((play, turn) => (play, turn)).Where(each => Before.Charts.ContainsKey(each.play.ChartId)).ToArray();
        JustIn = known.TakeLast(MostShown).Reverse().Select(each => Told(each.play, each.turn)).ToArray();
        Hardest = known.Where(each => each.play.Classification == ScoreEventClassification.NewPass).Select(each => Told(each.play, each.turn)).OrderByDescending(pass => (int)pass.Chart.Level).ThenByDescending(pass => pass.Score).FirstOrDefault();
        var rows = Enumerable.Reverse(_saved).ToArray();
        Skyline = new PlayerSkyline(Before.Mix, Before.History with
        {
            Sessions = [.. Before.History.Sessions, new SessionHistory.Session(new RecentSessionsPage.SessionGroup(Guid.Empty, [], null, Before.Mix, "", rows[^1].OccurredAt, rows[0].OccurredAt, rows), Card, new SessionHistory.SessionSums(0, 0, TimeSpan.Zero, rows.Length, 0, 0))]
        }, Before.Charts, []);
    }

    private JustSaved Told(RecentSessionsPage.ScoreEventRecord play, int turn) =>
        new(turn, Before.Charts[play.ChartId], play.Score, play.IsBroken, play is { Classification: ScoreEventClassification.Upscore, Score: { } score, PreviousBest: { } best } ? Math.Max(0, score - best) : 0);

    private static bool IsAPass(RecentSessionsPage.ScoreEventRecord play) => play.Classification is ScoreEventClassification.NewPass or ScoreEventClassification.Upscore;

    private static SessionHistory Without(Guid session, SessionHistory history) => history with
    {
        Sessions = history.Sessions.Select(told => told with { Group = told.Group with { SessionIds = told.Group.SessionIds.Where(id => id != session).ToArray(), Rows = told.Group.Rows.Where(play => play.SessionId != session).ToArray() } })
            .Where(told => told.Group.Rows.Count > 0).ToArray()
    };
}
