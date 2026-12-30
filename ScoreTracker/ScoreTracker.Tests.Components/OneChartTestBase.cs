using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public abstract class OneChartTestBase : ComponentTestBase
{
    protected static readonly DateTimeOffset When = new(2026, 7, 10, 0, 0, 0, TimeSpan.Zero);

    protected static readonly Chart NineteenFifty = Named("1950", 20);

    protected OneChartTestBase()
    {
        Toggles.Set(FeatureToggle.ChartDetails, FeatureState.Live);
        Services.AddScoped<ChartOpening>();
        Services.AddScoped<ChartStats>();
        Users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<User>());
        Services.AddSingleton(Users.Object);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(false);

        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([NineteenFifty]);
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new TierListResult([], false));
        Mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new BestXXChartAttempt(NineteenFifty, null));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScoresAmongPeers.None);
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScoreWorths.None);
        Mediator.Setup(m => m.Send(It.IsAny<GetLimboChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IReadOnlySet<Guid>)new HashSet<Guid>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartCommentMarksQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartStepAnalysesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, ChartStepAnalysisRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, PeerStanding>());
        this.RenderInteractive();
    }

    protected Mock<IUserReader> Users { get; } = new();

    protected static Chart Named(string song, int level, ChartType type = ChartType.Single) => new(Guid.NewGuid(), MixEnum.Phoenix,
        new Song(song, SongType.Arcade, new Uri("https://piu.test/a.png"), TimeSpan.FromSeconds(120), "SLAM", null), type, level, MixEnum.Phoenix2, null, 1_173);

    protected static RecordedPhoenixScore Best(int score, PhoenixPlate? plate = PhoenixPlate.MarvelousGame, bool isBroken = false, Chart? on = null) =>
        new((on ?? NineteenFifty).Id, score, isBroken ? null : plate, isBroken, When);

    protected static UserPhoenixScore On(Guid player, string name, int score, bool isBroken = false) =>
        new(player, NineteenFifty.Id, name, score, null, isBroken);

    protected void SignIn()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(Owner);
    }

    protected void TheirBestIs(RecordedPhoenixScore? best)
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(best);
    }

    protected void Fails<TQuestion, TAnswer>() where TQuestion : IRequest<TAnswer> =>
        Mediator.Setup(m => m.Send(It.IsAny<TQuestion>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Raw words"));

    protected IRenderedComponent<ChartDetailsDialog> Open(Chart? chart = null, MixEnum mix = MixEnum.Phoenix2, Action<ComponentParameterCollectionBuilder<ChartDetailsDialog>>? more = null) =>
        RenderComponent<ChartDetailsDialog>(p =>
        {
            p.Add(d => d.Chart, chart ?? NineteenFifty).Add(d => d.Mix, mix).Add(d => d.Visible, true);
            more?.Invoke(p);
        });

    protected IRenderedComponent<ChartDetailsDialog> OpenOn(ChartDetailsDialog.DetailsTab tab, Chart? chart = null, MixEnum mix = MixEnum.Phoenix2, Action<ComponentParameterCollectionBuilder<ChartDetailsDialog>>? more = null) =>
        Open(chart, mix, p =>
        {
            p.Add(d => d.InitialTab, tab);
            more?.Invoke(p);
        });

    protected void AreAlike(params (Chart Chart, double Score)[] matches) => AreAlike(NineteenFifty, matches);

    protected void AreAlike(Chart to, params (Chart Chart, double Score)[] matches)
    {
        Mediator.Setup(m => m.Send(It.Is<GetSimilarChartsQuery>(q => q.ChartId == to.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(matches.Select(match => new ChartSimilarityRecord(match.Chart.Id, match.Score, .8, .8, [new("bracket", .5), new("drill", .08), new("run", .3), new("jump", .2), new("jack", .16)])).ToArray());
        var ids = matches.Select(match => match.Chart.Id).ToHashSet();
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.ChartIds != null && q.ChartIds.Any() && ids.IsSupersetOf(q.ChartIds)), It.IsAny<CancellationToken>())).ReturnsAsync(matches.Select(match => match.Chart).ToArray());
    }

    protected static string Plain(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    protected static string Plain(IRenderedFragment page, string what) => Plain(page.Find(what));
}
