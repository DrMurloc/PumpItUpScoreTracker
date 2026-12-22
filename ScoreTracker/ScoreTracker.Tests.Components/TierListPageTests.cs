using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.TierLists;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TierListPageTests : ComponentTestBase
{
    private const string RiseName = "Channel: R!SE Vol.1";

    private static readonly Guid Me = Guid.NewGuid();

    private bool _signedIn = true;

    [Fact]
    [Trait("Verifies", "CTIER-001")]
    [Trait("Verifies", "FSTATS-004")]
    public async Task ARiseFolderShowsItsScoreDifficultyAndItsPassesInFolder()
    {
        var hard = RiseHalfDouble("Hard to score");
        var easy = RiseHalfDouble("Easy to score");
        var cut = RenderRiseFolder(new[] { hard, easy });

        var sections = cut.FindAll(".tier-section-header").Select(s => s.TextContent.Trim()).ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Contains("Easy", sections[0]);
        Assert.Contains("Hard", sections[1]);

        await cut.Find("button[aria-label='Folder Stats']").ClickAsync(new MouseEventArgs());

        var passes = Assert.Single(cut.FindAll(".tier-cohort-bar"));
        Assert.Contains("Passes in Folder", passes.TextContent);
        Assert.Contains("75%", passes.TextContent);
        Assert.Contains("You: 1 · similar players average 1.5", passes.TextContent);
    }

    [Fact]
    [Trait("Verifies", "FSTATS-002")]
    public async Task ARiseFoldersLampsAreRisesOwnLetters()
    {
        Assert.Equal(new[] { "Pass 2/2", "AA 2/2", "S 2/2", "SS 1/2", "SSS 0/2", "PG 0/2" },
            await LampsOf(MixEnum.Rise, ChartType.HalfDouble));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "FSTATS-002")]
    public async Task TheOtherMixesKeepAllTwelveLamps(MixEnum mix)
    {
        Assert.Equal(new[]
        {
            "Pass 2/2", "AA 2/2", "AA+ 2/2", "AAA 2/2", "AAA+ 1/2", "S 1/2", "S+ 0/2", "SS 0/2", "SS+ 0/2", "SSS 0/2",
            "SSS+ 0/2", "PG 0/2"
        }, await LampsOf(mix, ChartType.Double));
    }

    [Fact]
    [Trait("Verifies", "TIERS-010")]
    [Trait("Verifies", "SCLVL-008")]
    public void GroupedByScoringLevelAChartReadAtItsListedLevelSitsUnderIt()
    {
        var charts = new[]
        {
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Nobody Near"),
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Measured")
        };
        UiSettings.Setup(s => s.GetSetting("TierLists__GroupBy", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync("Scoring Level");
        Mediator.Setup(m => m.Send(new GetChartScoringLevelsQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [charts[0].Id] = 24, [charts[1].Id] = 22.6 });

        var cut = RenderFolder(MixEnum.Phoenix2, charts);

        var sections = cut.FindAll(".tier-section").Select(s => s.TextContent).ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Contains("22.6", sections[0]);
        Assert.Contains("24.0", sections[1]);
    }

    [Theory]
    [InlineData("Comfortable", ".tier-chart-card-jacket .rise-mark", ".tier-chart-card")]
    [InlineData("Compact", ".tier-chart-card-compact-jacket .rise-mark", ".tier-chart-card-compact")]
    [InlineData("Table", "td:nth-child(2) .rise-mark", ".tier-table tbody tr")]
    [Trait("Verifies", "TIERS-013")]
    [Trait("Verifies", "CHANNEL-015")]
    public void InEveryDensityOnlyAChartThatNeedsTheLinkWearsTheRiseWordmark(string density, string mark, string chart)
    {
        _signedIn = false;
        UiSettings.Setup(s => s.GetSetting("Density__TierLists", It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync(density);

        var cut = RenderFolder(MixEnum.Phoenix2, Phoenix2Folder());

        Assert.Equal(4, cut.FindAll(chart).Count);
        Assert.Equal(2, cut.FindAll(".rise-mark").Count);
        Assert.All(cut.FindAll(mark), m => Assert.Equal(RiseName, m.GetAttribute("alt")));
        var marked = cut.FindAll(chart).Where(c => c.QuerySelector(mark) != null)
            .Select(c => c.GetAttribute("aria-label") ?? c.TextContent).ToArray();
        Assert.Equal(2, marked.Length);
        Assert.Contains(marked, m => m.Contains("Skybound"));
        Assert.Contains(marked, m => m.Contains("The Last Stand"));
    }

    private async Task<string[]> LampsOf(MixEnum mix, ChartType type)
    {
        var charts = new[] { ChartOn(mix, type, "First"), ChartOn(mix, type, "Second") };
        var cut = RenderFolder(mix, charts, Pass(charts[0], 972_000), Pass(charts[1], 951_000));

        await cut.Find("button[aria-label='Folder Stats']").ClickAsync(new MouseEventArgs());

        return cut.FindAll(".lamp-chip")
            .Select(l => $"{l.Children[0].TextContent.Trim()} {l.Children[1].TextContent.Trim()}").ToArray();
    }

    private static Chart[] Phoenix2Folder()
    {
        return new[]
        {
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Skybound", Channel.RiseVol1),
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "The Last Stand", Channel.RiseVol1),
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "Halcyon", Channel.Original),
            ChartOn(MixEnum.Phoenix2, ChartType.Double, "4NT")
        };
    }

    private IRenderedComponent<ChartSkills> RenderRiseFolder(Chart[] charts)
    {
        return RenderFolder(MixEnum.Rise, charts, Pass(charts[0], 965_000));
    }

    private IRenderedComponent<ChartSkills> RenderFolder(MixEnum mix, Chart[] charts,
        params RecordedPhoenixScore[] scores)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(_signedIn);
        if (_signedIn)
            CurrentUser.SetupGet(c => c.User)
                .Returns(new User(Me, "Tester", true, null, new Uri("https://piu.test/me.png"), null));
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Services.AddSingleton(Mock.Of<IRandomNumberGenerator>());

        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(scores);
        Mediator.Setup(m => m.Send(It.Is<GetPlayerStatsQuery>(q => q.UserId == Me && q.Mix == mix),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(Me, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 24.6, 23.4, 24.6));
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
        Mediator.Setup(m => m.Send(
                new GetBlendedTierListQuery(charts[0].Type, 24, "Score", false, null, mix),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(charts.Select((c, i) => i == 0
                ? new SongTierListEntry("Final", c.Id, TierListCategory.Hard, 100)
                : new SongTierListEntry("Final", c.Id, TierListCategory.Easy, -100)).ToArray(), false));
        Mediator.Setup(m => m.Send(new GetFolderCohortStatsQuery(mix, charts[0].Type, 24, 24.6, 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FolderCohortSummaryRecord(4, 1.5, .75));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartBadgePresenceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartBadgePresenceRecord>>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PeerStanding>());
        Mediator.Setup(m => m.Send(It.IsAny<GetCrossMixPassesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        this.RenderInteractive();
        Services.GetRequiredService<NavigationManager>().NavigateTo("/TierLists/Double/24?TierListType=Score");
        return RenderComponent<ChartSkills>(page => page
            .Add(p => p.ChartTypeRoute, "Double")
            .Add(p => p.LevelRoute, 24));
    }

    private static RecordedPhoenixScore Pass(Chart chart, int score)
    {
        return new RecordedPhoenixScore(chart.Id, score, null, false, new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
    }

    private static Chart RiseHalfDouble(string song)
    {
        return ChartOn(MixEnum.Rise, ChartType.HalfDouble, song);
    }

    private static Chart ChartOn(MixEnum mix, ChartType type, string song, Channel? channel = null)
    {
        return new Chart(Guid.NewGuid(), mix,
            new Song(song, SongType.Arcade, new Uri($"https://piu.test/{Uri.EscapeDataString(song)}.png"),
                TimeSpan.FromSeconds(125), "BanYa", Bpm.From(160, 160), channel),
            type, 24, mix, "SUNNY", 700);
    }
}
