using System.Text.RegularExpressions;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using Microsoft.AspNetCore.Components;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.TierLists;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PersonalizedBreakdownPageTests : ComponentTestBase
{
    private static readonly Guid UserId = Guid.NewGuid();

    private static readonly (string Name, int Projected, int? Mine)[] Folder =
    {
        ("Hardest for your level", 905_000, 960_000),
        ("Middling", 940_000, 900_000),
        ("Easiest for your level", 975_000, 930_000),
        ("Never touched", 950_000, null)
    };

    [Fact]
    [Trait("Verifies", "PERSBRK-009")]
    public void TheSpreadSortsByProjectionUntilToldOtherwise()
    {
        var cut = RenderPage();

        Assert.Equal(
            new[] { "Hardest for your level", "Middling", "Never touched", "Easiest for your level" },
            SpreadOrder(cut));
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-009")]
    public void SortingByMyScoresOrdersOnWhatYouDidAndParksTheUnplayedAtTheEnd()
    {
        var cut = RenderPage("Mine");

        Assert.Equal(
            new[] { "Middling", "Easiest for your level", "Hardest for your level", "Never touched" },
            SpreadOrder(cut));
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-009")]
    public async Task ChoosingASortReordersTheSpreadAndRemembersIt()
    {
        var cut = RenderPage();
        Assert.Equal("Hardest for your level", SpreadOrder(cut)[0]);

        await cut.FindAll(".mud-menu button")[0].ClickAsync(new MouseEventArgs());
        var items = cut.FindAll("*")
            .Where(e => e.Children.Length == 0 && e.TextContent.Trim() == "My Scores")
            .ToArray();
        var byMyScores = Assert.Single(items);
        await byMyScores.ClickAsync(new MouseEventArgs());

        Assert.Equal("Middling", SpreadOrder(cut)[0]);
        Settings().Verify(s => s.SetSetting("Breakdown__SpreadSort", "Mine",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-009")]
    public void AnUnrecognisedSavedSortFallsBackToTheProjection()
    {
        var cut = RenderPage("SomethingRetired");

        Assert.Equal(
            new[] { "Hardest for your level", "Middling", "Never touched", "Easiest for your level" },
            SpreadOrder(cut));
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-006")]
    public void TheVerdictCountsTheProjectionsGapsNotTheRetiredSourcesSilence()
    {
        var cut = RenderPage(movers: true);

        Assert.Contains("1 not enough data", cut.Markup);
        Assert.Contains("1 match the community tier", cut.Markup);
        Assert.DoesNotContain("−1 match", cut.Markup);
        Assert.DoesNotContain("-1 match", cut.Markup);
    }

    private static string[] SpreadOrder(IRenderedFragment cut)
    {
        return Regex.Matches(cut.Markup, @"class=""spread-title[^""]*"">([^<]+)<")
            .Select(m => m.Groups[1].Value)
            .ToArray();
    }

    private Mock<IUiSettingsAccessor> Settings()
    {
        return Mock.Get((IUiSettingsAccessor)Services.GetService(typeof(IUiSettingsAccessor))!);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-007")]
    public void OnPhoenix2TheStatsNameThePumbilityPeersAndTheirPoolWindow()
    {
        var cut = RenderPage(peers: PeerGroup.Pumbility(17_609.59, 23, 50));

        Assert.Contains("PUMBILITY peers", cut.Markup);
        Assert.Contains("pools within 500 below and 250 above yours", cut.Markup);
        Assert.Contains("17,110 – 17,860", cut.Markup);
        Assert.Contains("your doubles pool is 17,610", cut.Markup);
        Assert.DoesNotContain("you sit at", cut.Markup);
        Assert.DoesNotContain("Stale weight", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-008")]
    public void OnPhoenix2AShortPoolSaysSoRatherThanBlamingThePeers()
    {
        var cut = RenderPage(peers: PeerGroup.Pumbility(9_000, 0, 29), projectedCount: 0);

        Assert.Contains("Doubles: 29/50 charts", cut.Markup);
        Assert.Contains("Peer projections show once your doubles pool has 50 charts.", cut.Markup);
        Assert.DoesNotContain("players at your level have only scored", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-007")]
    public void OnACompetitiveBandTheStatsKeepTheLevelFigures()
    {
        var cut = RenderPage(peers: PeerGroup.Competitive(18.4, 0.5, 148));

        Assert.Contains("you sit at 18.4", cut.Markup);
        Assert.Contains("Stale weight", cut.Markup);
        Assert.DoesNotContain("PUMBILITY peers", cut.Markup);
    }

    private IRenderedFragment RenderPage(string? savedSort = null, bool movers = false, PeerGroup? peers = null,
        int? projectedCount = null)
    {
        var charts = Folder
            .Select(f => ChartNamed(f.Name))
            .ToArray();

        var settings = Settings();
        settings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);
        settings.Setup(s => s.GetSetting("Breakdown__SpreadSort", It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(savedSort);

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(UserId, "Tester", true, null, new Uri("https://piu.test/me.png"), null));

        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Folder.Zip(charts)
                .Where(p => p.First.Mine != null)
                .Select(p => new RecordedPhoenixScore(p.Second.Id, p.First.Mine!.Value, null, false,
                    new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero)))
                .ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPersonalizedTierListBreakdownQuery>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PersonalizedTierListBreakdown(
                Folder.Zip(charts)
                    .Select((p, i) => new BreakdownChartRecord(p.Second.Id,
                        TierListCategory.Medium,
                        movers && i < 2 ? TierListCategory.Hard : TierListCategory.Medium,
                        TierListCategory.Medium,
                        movers && i == 3 ? null : p.First.Projected))
                    .ToArray(),
                0, 1, projectedCount ?? Folder.Length, Folder.Length, 148, 18.4, 0.5, 0.7, false, peers));

        this.RenderInteractive();
        var nav = (NavigationManager)Services.GetService(typeof(NavigationManager))!;
        nav.NavigateTo("/TierLists/Double/18/Breakdown?Lens=Score");
        return Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<PersonalizedBreakdown>(1);
            builder.AddAttribute(2, nameof(PersonalizedBreakdown.ChartTypeRoute), "Double");
            builder.AddAttribute(3, nameof(PersonalizedBreakdown.LevelRoute), 18);
            builder.CloseComponent();
        });
    }

    private static Chart ChartNamed(string name)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(name, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromSeconds(125), "BanYa", Bpm.From(160, 160)),
            ScoreTracker.SharedKernel.Enums.ChartType.Double, 18, MixEnum.Phoenix, "SUNNY", 700);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task ChartDetailsGoesThroughTheListAChartStandsInAndAScoreSavedThereMovesItOnceTheyAreClosed()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        var cut = RenderPage(movers: true);
        await cut.Find(".bd-mover-name").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Hardest for your level", "Middling"], cut.Handed());
        await cut.CloseDetailsAsync();
        await cut.FindAll(".bd-gap-name").Single(name => name.TextContent.Contains("Middling")).ClickAsync(new MouseEventArgs());
        Assert.Equal(["Easiest for your level", "Middling", "Hardest for your level"], cut.Handed());

        await cut.SaveInDetailsAsync(cut.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsDialog>>().Instance.Parameters.Get(d => d.Chart)!, 999_000);
        Assert.Equal(["Easiest for your level −45,000", "Middling +59,000", "Hardest for your level +55,000"], Gaps(cut));

        await cut.CloseDetailsAsync();
        Assert.Equal(["Easiest for your level −45,000", "Hardest for your level +55,000", "Middling +59,000"], Gaps(cut));
    }

    private static string[] Gaps(IRenderedFragment cut) => cut.FindAll(".bd-gap-row").Where(row => row.QuerySelector(".bd-gap-fill") != null)
        .Select(row => $"{row.QuerySelector(".bd-gap-title")!.TextContent} {string.Concat(row.QuerySelector(".bd-gap-num")!.TextContent.Where(c => char.IsDigit(c) || ",+−".Contains(c)))}").ToArray();
}
