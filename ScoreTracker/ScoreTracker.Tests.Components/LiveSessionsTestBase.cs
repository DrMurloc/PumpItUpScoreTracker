using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;

namespace ScoreTracker.Tests.Components;

public abstract class LiveSessionsTestBase : BuiltOnTestBase
{
    protected static readonly Guid Reno = Guid.NewGuid();

    protected LiveSessionsTestBase()
    {
        Services.AddSingleton<IUiNotificationHub>(Hub);
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddTheImport(Device.Object);
        ComponentFactories.AddStub<ChartDetailsDialog>();
        ComponentFactories.AddStub<ScoreBreakdownDialog>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(() => Nights.Mix);
        Answer<GetUserByIdQuery, User?>(_ => Person(Reno, "RENO"));
        Answer<GetSessionHistoryQuery, SessionHistory>(_ => Nights.History);
        Answer<GetChartsQuery, IEnumerable<Chart>>(asked => Nights.ChartsFor(asked));
        Answer<GetPlayerStatsQuery, PlayerStatsRecord>(_ => Nights.Today!);
        Answer<GetPlayerMilestonesQuery, IEnumerable<PlayerMilestoneRecord>>(_ => Nights.Milestones);
        Answer<GetScoreHighlightsQuery, IEnumerable<ScoreHighlightRecord>>(_ => Nights.Highlights.Concat(Highlights));
        Answer<GetPlayerBoardsQuery, PlayerBoards>(_ => Nights.Boards);
        Answer<GetUserUiSettingsQuery, IDictionary<string, string>>(_ => Settings);
        Answer<GetTitleRarityQuery, TitleRarityRecord>(_ => new TitleRarityRecord(Nights.TitleHolders, 0));
        Answer<GetScoreSessionsQuery, IReadOnlyList<ScoreSessionRecord>>(_ => Stored);
        Answer<GetPhoenixRecordsQuery, IEnumerable<RecordedPhoenixScore>>(_ => PhoenixBests.Select(best => new RecordedPhoenixScore(best.Key, PhoenixScore.From(best.Value), null, false, default)));
        Answer<DetectMoMSessionQuery, MoMOnRamp?>(_ => March);
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsForScoresQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<IReadOnlyDictionary<ScoreOnChart, PeerStanding>> _, CancellationToken _) =>
        {
            if (PeersTakeUntil != null) await PeersTakeUntil;
            return Standings;
        });
    }

    protected UiNotificationHub Hub { get; } = new();

    private protected ClockInHand Clock { get; } = new();

    protected Mock<IImportCredentialClientStore> Device { get; } = new();

    protected Dictionary<string, string> Settings { get; } = [];

    protected List<ScoreHighlightRecord> Highlights { get; } = [];

    protected List<ScoreSessionRecord> Stored { get; } = [];

    protected Dictionary<ScoreOnChart, PeerStanding> Standings { get; } = [];

    protected Task? PeersTakeUntil { get; set; }

    protected MoMOnRamp? March { get; set; }

    protected static User Person(Guid id, string name) => new(id, Name.From(name), true, null, new Uri("https://piu.test/avatar.png"), null);

    protected static PeerStanding Fourth(params PeerStandingSource[] sources) => new(12, 9, 3, 0, 0, sources, null);

    protected static PeerStandingSource Source(PeerSourceKind kind, string? community = null) => new(kind, community == null ? null : Guid.NewGuid(), community, false, false, 12, 9, 3, 0);

    protected void Answer<TAsked, TAnswer>(Func<TAsked, TAnswer> answer) where TAsked : IRequest<TAnswer> =>
        Mediator.Setup(m => m.Send(It.IsAny<TAsked>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<TAnswer> asked, CancellationToken _) => answer((TAsked)asked));

    protected IRenderedComponent<LiveSessions> Live(bool isYours = true, Guid? session = null)
    {
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(isYours ? Person(Reno, "RENO") : Person(Guid.NewGuid(), "Visitor"));
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo($"/Player/{Reno}/Sessions{(session is { } id ? $"?session={id}" : "")}");
        return RenderComponent<LiveSessions>(p => p.Add(page => page.Player, Reno));
    }

    private protected SkylineNights.Play[] Passes(int many) => Nights.New(ChartType.Single, 15, many);
}
