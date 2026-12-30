using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.Components;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal sealed class SampleNights : MadeUpMediator
{
    private const int EarlierNights = 5;
    private const int Perfect = 1_000_000;

    public static readonly SampleNights All = new();

    private static readonly User Nightjar = new(Guid.Parse("4b0c7a1e-59d2-4f7e-9b1a-c2d60e8f3a75"), "NIGHTJAR", true, null, new Uri("https://piuimages.arroweclip.se/avatars/player.png"), null);

    private readonly SkylineNights _nights = new();
    private readonly List<Guid> _sessions = [];
    private readonly Dictionary<ScoreOnChart, PeerStanding> _standings = [];

    private SampleNights()
    {
        var tried = Enumerable.Range(0, 3).Select(at => _nights.Chart(ChartType.Single, 15, $"Tried {at}")).ToArray();
        var known = _nights.Chart(ChartType.Double, 20, "Known");
        for (var night = 0; night < EarlierNights; night++)
            Add(SkylineNights.At(9, 1 + 2 * night), night == 0 ? [.. tried.Select(SkylineNights.Fail), SkylineNights.New(known)] : _nights.New(ChartType.Single, 15 + night, night + 1));

        var last = SkylineNights.At(9, 21);
        var (perfect, far) = (_nights.Chart(ChartType.Single, 23, "Perfect"), _nights.Chart(ChartType.Single, 22, "Far behind"));
        var weekly = Enumerable.Range(0, 4).Select(at => _nights.Chart(ChartType.Double, 20 - at, $"Weekly {at}")).ToArray();
        var session = Add(last, [
            SkylineNights.New(perfect).Told(row => row with { Score = Perfect, Plate = "PerfectGame" }), SkylineNights.New(far), .. tried.Select(SkylineNights.New), SkylineNights.Better(known).Scoring(965_000, 960_000),
            .. weekly.Select(SkylineNights.New), .. _nights.New(ChartType.Double, 18, 2)
        ]);
        foreach (var (chart, at) in weekly.Select((chart, at) => (chart, at))) _nights.Placed(chart, last.AddHours(1), at + 1);
        _nights.OnTheDay(weekly[0], last, 1, 3);
        _nights.Moved(session, MilestoneKind.TitleCompleted, null, null, title: "SCROOGE");
        _nights.Moved(session, MilestoneKind.FolderProgress, null, null, "S15|80|AA|60|");
        _nights.Moved(session, MilestoneKind.SinglesPumbilityGain, 5_000, 5_700);
        _nights.Moved(session, MilestoneKind.SinglesCompetitiveGain, 14.8, 15.1);
        _nights.Today = SkylineNights.Stats(pumbility: 17_000 + 10 * _sessions.Count, singles: 15.1);
        _standings[new ScoreOnChart(perfect.Id, Perfect)] = new PeerStanding(120, 120, 0, 12, 0, [], null);
        _standings[new ScoreOnChart(far.Id, 960_000)] = new PeerStanding(120, 120, 104, 0, 0, [], null);
    }

    public static DateTimeOffset Now => SkylineNights.At(9, 28);

    public Guid EarlierImportOfTheLast => _nights.FirstImportOf(_sessions[^1]);

    public LaterAnswers Later => new() { Standings = _standings, March = new MoMOnRamp(Guid.NewGuid(), null, null) };

    public Guid Session(int number) => _sessions[number - 1];

    public async Task<SessionsAnswers> ReadAsync(Guid? linked, FeatureGate features) => (await SessionsAnswers.ReadAsync(Nightjar.Id, linked, _nights.Mix, Nightjar, Now, this, features))!;

    protected override object? AnswerTo(object request) => request switch
    {
        GetUserByIdQuery => Nightjar,
        GetUserUiSettingsQuery => new Dictionary<string, string>(),
        GetImportInProgressQuery => false,
        GetLastImportQuery => null,
        GetScoreSessionsQuery => Array.Empty<ScoreSessionRecord>(),
        GetSessionHistoryQuery => _nights.History,
        GetChartsQuery asked => _nights.ChartsFor(asked),
        GetPlayerMilestonesQuery => _nights.Milestones,
        GetScoreHighlightsQuery => _nights.Highlights,
        GetPlayerStatsQuery => _nights.Today,
        GetTitleRarityQuery => new TitleRarityRecord(_nights.TitleHolders, 0),
        GetPlayerBoardsQuery => _nights.Boards,
        GetLeaderboardQuery => HardmodeBoardPage.Of(LeaderboardKind.Hardmode, null, 0),
        GetHardmodeChartsQuery => Array.Empty<HardmodeChartRecord>(),
        GetPhoenixRecordsQuery => Array.Empty<RecordedPhoenixScore>(),
        _ => throw Nobody(request)
    };

    private Guid Add(DateTimeOffset at, SkylineNights.Play[] plays)
    {
        var session = _nights.Night(at, plays);
        _nights.Moved(session, MilestoneKind.PumbilityGain, 17_000 + 10 * _sessions.Count, 17_010 + 10 * _sessions.Count);
        _sessions.Add(session);
        return session;
    }
}
