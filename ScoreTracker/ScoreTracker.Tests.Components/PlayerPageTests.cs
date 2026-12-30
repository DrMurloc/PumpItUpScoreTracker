using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.Progress;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PlayerPageTests : ComponentTestBase
{
    private static readonly Guid TargetId = Guid.NewGuid();
    private readonly Mock<IUiSettingsAccessor> _settings = new();

    public PlayerPageTests()
    {
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(MixEnum.Phoenix2);
        Services.AddSingleton(_settings.Object);
        Services.AddScoped<ChartCatalogCache>();

        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Profile(new PlayerVisibility(true, false, true, false, Array.Empty<Name>())));
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerStandingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((OfficialPlayerStandingRecord?)null);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(Guid.NewGuid(), 0, 1, 0, 0, 0, 867, 0, 1,
                0, 0, 1, 0, 0, 1, 20.6, 20.8, 20.2));
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerHeadToHeadQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RivalHeadToHeadRecord(new HeadToHeadSubject(TargetId, "Reno", null), 0, 0, 0,
                Array.Empty<RivalHeadToHeadRow>()));
        Services.AddSingleton(new Mock<IRandomNumberGenerator>().Object);
        ComponentFactories.AddStub<ChartDetailsDialog>();
        GivenStandings(new PlayerInNumbers(new NumberFigures { Plays = 12, MostPlayedChart = new ChartFact(PlayedChart.Id, 4) },
            Array.Empty<PlayerPlace>()));
    }

    private static readonly Chart PlayedChart = new(Guid.NewGuid(), MixEnum.Phoenix2, new Song("Paradoxx", SongType.Arcade,
        new Uri("https://piu.test/paradoxx.png"), TimeSpan.FromMinutes(2), "Artist", null), ChartType.Single, 26, MixEnum.Phoenix2, null, 900);

    private void GivenStandings(PlayerInNumbers? inNumbers, params PlayerPlace[] boards)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { PlayedChart });
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStandings(boards.Length == 0
                ? new[] { new PlayerPlace(LeaderboardKind.Pumbility, 40, 104, 17_412) }
                : boards, inNumbers));
    }

    private void GivenYourOwnPage()
    {
        GivenViewer(TargetId);
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Profile(new PlayerVisibility(true, true, true, false, Array.Empty<Name>())));
    }

    private static string[] Sections(IRenderedComponent<Player> page)
    {
        return page.FindAll(".ph-page > .mud-paper").Select(p => p.GetAttribute("data-testid") ?? p.QuerySelector("h6")?.TextContent ?? "links")
            .ToArray();
    }

    [Theory]
    [Trait("Verifies", "PLAYER-001")]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [InlineData(MixEnum.XX)]
    public void WhileTheToggleIsOffNothingIsAskedAndThePageIsAsItWas(MixEnum mix)
    {
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(mix);
        GivenViewer(Guid.NewGuid());
        var somebodyElses = Render();
        GivenYourOwnPage();
        var yours = Render();

        Assert.Equal(new[] { "player-hero", "Folder Completion", "head-to-head", "links" }, Sections(somebodyElses));
        Assert.Single(somebodyElses.FindComponents<Bunit.TestDoubles.Stub<ChartDetailsDialog>>());
        Assert.Equal(new[] { "player-hero", "Folder Completion", "links" }, Sections(yours));
        Assert.Empty(yours.FindComponents<Bunit.TestDoubles.Stub<ChartDetailsDialog>>());
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "PLAYER-001")]
    [Trait("Verifies", "PLAYER-015")]
    [Trait("Verifies", "PLAYER-016")]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void TheTwoCardsStandBetweenOfficialBoardsAndFolderCompletion(MixEnum mix)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(mix);
        GivenViewer(Guid.NewGuid());
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerStandingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialPlayerStandingRecord("RENO", 88, 61, 2, 4, 90, 85, null));

        var official = mix.HasOfficialBoards() ? new[] { "official-boards" } : Array.Empty<string>();
        Assert.Equal(new[] { "player-hero" }.Concat(official)
            .Concat(new[] { "player-boards", "player-numbers", "Folder Completion", "head-to-head", "links" }), Sections(Render()));
        Mediator.Verify(m => m.Send(new GetPlayerStandingsQuery(mix, TargetId), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PLAYER-015")]
    [Trait("Verifies", "PLAYER-016")]
    public void AnOlderMixHasNeitherCardAndAsksForNothing()
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(MixEnum.XX);
        GivenYourOwnPage();

        Assert.Equal(new[] { "player-hero", "Folder Completion", "links" }, Sections(Render()));
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PLAYER-015")]
    [Trait("Verifies", "PLAYER-016")]
    public void APlayerOnNoBoardOrWhoseNumbersYouMayNotSeeHasNoSuchCard()
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        GivenViewer(Guid.NewGuid());
        GivenStandings(null);
        Assert.Equal(new[] { "player-hero", "player-boards", "Folder Completion", "head-to-head", "links" }, Sections(Render()));

        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStandings(Array.Empty<PlayerPlace>(), null));
        Assert.Equal(new[] { "player-hero", "Folder Completion", "head-to-head", "links" }, Sections(Render()));
    }

    [Theory]
    [Trait("Verifies", "PLAYER-016")]
    [InlineData("your own page")]
    [InlineData("somebody else's")]
    [InlineData("signed out")]
    public async Task AChartOpensItsDetailsOnEveryPage(string whose)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        if (whose == "your own page") GivenYourOwnPage();
        if (whose == "somebody else's") GivenViewer(Guid.NewGuid());
        var page = Render();

        await page.Find("button.lb-moment").ClickAsync(new MouseEventArgs());

        var dialog = page.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsDialog>>().Instance.Parameters;
        Assert.True(dialog.Get(d => d.Visible));
        Assert.Equal(PlayedChart, dialog.Get(d => d.Chart));
    }

    private static PlayerProfileRecord Profile(PlayerVisibility visibility) => new(TargetId, Name.From("Reno"),
        new Uri("https://piu.test/avatar.png"), Name.From("United States"), visibility,
        17_412, 61_240, 30_118, 31_122, 21.63, 22.05, 24, 812,
        new[]
        {
            new PlayerFolderCompletionRecord(ChartType.Single, 20, 25, 50,
                new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.AA] = 25 }),
            new PlayerFolderCompletionRecord(ChartType.Double, 20, 24, 48,
                new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.A] = 24 })
        });

    private void GivenViewer(Guid id)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(id, Name.From("Viewer"), true, null,
            new Uri("https://piu.test/viewer.png"), null));
    }

    private IRenderedComponent<Player> Render()
    {
        this.RenderInteractive();
        return RenderComponent<Player>(p => p.Add(x => x.UserIdParam, TargetId));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-002")]
    public void ADeniedOrMissingPlayerGoesHome()
    {
        GivenViewer(Guid.NewGuid());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlayerProfileRecord?)null);

        var cut = Render();

        Assert.Contains(Services.GetRequiredService<FakeNavigationManager>().History, h => h.Uri == "/");
        Assert.Empty(cut.FindAll("[data-testid='player-hero']"));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-001")]
    [Trait("Verifies", "PLAYER-005")]
    [Trait("Verifies", "PLAYER-006")]
    [Trait("Verifies", "PLAYER-007")]
    public void TheHeroShowsThePlayerAndBothCompetitiveLevelsNeverTheOverall()
    {
        GivenViewer(Guid.NewGuid());

        var cut = Render();

        Assert.Contains("Reno", cut.Markup);
        Assert.Contains("17,412", cut.Markup);
        Assert.Contains("21.63", cut.Markup);
        Assert.Contains("22.05", cut.Markup);
        Assert.Contains("Competitive Level", cut.Markup);
        Assert.DoesNotContain("Official Top", cut.Markup);
        Assert.NotEmpty(cut.FindComponents<PumbilityLevelBadge>());
    }

    [Fact]
    [Trait("Verifies", "PLAYER-007")]
    [Trait("Verifies", "PLAYER-008")]
    public void ALinkedPlayerGetsTheOfficialCardWithTheBoardLink()
    {
        GivenViewer(Guid.NewGuid());
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPlayerStandingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OfficialPlayerStandingRecord("RENO", 88, 61, 2, 4, 90, 85, null));

        var cut = Render();

        Assert.Contains("61 Official Top 300s", cut.Markup);
        Assert.Contains("/OfficialLeaderboards/Players?player=RENO", cut.Markup);
        Assert.Contains("#88", cut.Markup);
        Assert.Contains("#90", cut.Markup);
        Assert.Contains("#85", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PLAYER-012")]
    public void TheHeadToHeadRendersForAnotherPlayerButNotYourself()
    {
        GivenViewer(Guid.NewGuid());
        Assert.NotEmpty(Render().FindAll("[data-testid='head-to-head']"));

        GivenViewer(TargetId);
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Profile(new PlayerVisibility(true, true, true, false, Array.Empty<Name>())));
        Assert.Empty(Render().FindAll("[data-testid='head-to-head']"));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-003")]
    [Trait("Verifies", "PLAYER-014")]
    public void TheTagsNameTheBasisYouSeeAPrivatePlayerOn()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenViewer(Guid.NewGuid());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerProfileQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Profile(new PlayerVisibility(true, false, false, true, new[] { Name.From("Seoul Pump") })));

        var cut = Render();

        Assert.Contains("Seoul Pump", cut.Markup);
        Assert.Contains("rvl-tag-rival", cut.Markup);
        Assert.DoesNotContain($"/Player/{TargetId}/Sessions", cut.Markup);
        Assert.DoesNotContain($"/Player/{TargetId}/Recap", cut.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, FeatureState.Dark, "PhoenixRecap", "Phoenix Recap →")]
    [InlineData(MixEnum.Phoenix2, FeatureState.Dark, null, null)]
    [InlineData(MixEnum.Phoenix, FeatureState.Live, "Recap/2026", "2026 Recap →")]
    [InlineData(MixEnum.Rise, FeatureState.Live, "Recap/2026", "2026 Recap →")]
    [Trait("Verifies", "DECK-023")]
    [Trait("Verifies", "PLAYER-014")]
    public void ThePageLeadsToTheOldRecapUntilTheNewOneIsOn(MixEnum mix, FeatureState state, string? page, string? says)
    {
        Toggles.Set(FeatureToggle.Recap2026, state);
        GivenViewer(Guid.NewGuid());
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(mix);

        var recap = Render().FindAll(".ph-links a").SingleOrDefault(link => !link.GetAttribute("href")!.EndsWith("/Sessions"));

        Assert.Equal((page == null ? null : $"/Player/{TargetId}/{page}", says), (recap?.GetAttribute("href"), recap?.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "PLAYER-005")]
    public void OnPhoenixThereIsNoGemAndOnXXThereAreNoPhoenixNumbers()
    {
        GivenViewer(Guid.NewGuid());
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(MixEnum.Phoenix);
        var phoenix = Render();
        Assert.Empty(phoenix.FindComponents<PumbilityLevelBadge>());
        Assert.Contains("17,412", phoenix.Markup);

        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(MixEnum.XX);
        var xx = Render();
        Assert.DoesNotContain("PUMBILITY", xx.Markup);
        Assert.DoesNotContain("Total Rating", xx.Markup);
        Assert.Contains("Folder Completion", xx.Markup);
    }

    [Fact]
    [Trait("Verifies", "PLAYER-005")]
    [Trait("Verifies", "PLAYER-006")]
    public void OnRiseThePumbilityTilesAndTheGemShowBesideTheCompetitiveLevels()
    {
        GivenViewer(Guid.NewGuid());
        _settings.Setup(u => u.GetSelectedMix()).ReturnsAsync(MixEnum.Rise);

        var cut = Render();

        Assert.Contains("Competitive Level", cut.Markup);
        Assert.Contains("21.63", cut.Markup);
        Assert.Contains("22.05", cut.Markup);
        Assert.Contains(">HD<", cut.Markup);
        Assert.Contains("Total Rating", cut.Markup);
        Assert.Contains("17,412", cut.Markup);
        Assert.Single(cut.FindComponents<PumbilityLevelBadge>());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task ChartDetailsGoesThroughTheComparisonAsItIsSortedAndAScoreSavedThereSortsItAgainOnceTheyAreClosed()
    {
        var charts = new[] { "Bee", "Conflict", "Digitalis" }.Select(song => PlayedChart with { Id = Guid.NewGuid(), Song = PlayedChart.Song with { Name = song } }).ToArray();
        var record = new RivalHeadToHeadRecord(new HeadToHeadSubject(TargetId, "Reno", null), 0, 3, 3,
            charts.Select((chart, at) => new RivalHeadToHeadRow(chart.Id, 950_000 + 10_000 * at, 990_000, RivalScoreSource.Site)).Reverse().ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayerHeadToHeadQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => record);
        GivenViewer(Guid.NewGuid());
        var page = Render();
        await page.FindAll("[data-testid=rival-compare-table] .mud-table-sort-label")[1].ClickAsync(new MouseEventArgs());
        await page.Find(".rvl-cmp-chart").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Bee", "Conflict", "Digitalis"], page.Handed());

        await page.SaveInDetailsAsync(charts[0], 995_000);
        Assert.Equal(["Bee 995,000", "Conflict 960,000", "Digitalis 970,000"], Yours(page));

        record = record with { YouAhead = 1, TheyAhead = 2, Rows = record.Rows.Select(row => row.ChartId == charts[0].Id ? row with { YourScore = 995_000 } : row).ToArray() };
        await page.CloseDetailsAsync();
        Assert.Equal(["Conflict 960,000", "Digitalis 970,000", "Bee 995,000"], Yours(page));
        Assert.StartsWith("1", page.Find(".rvl-tile-win").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public async Task ChartDetailsGoesThroughTheChartsOfInNumbers()
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        var rarest = PlayedChart with { Id = Guid.NewGuid(), Song = PlayedChart.Song with { Name = "Conflict" } };
        GivenStandings(new PlayerInNumbers(new NumberFigures { Plays = 12, MostPlayedChart = new ChartFact(PlayedChart.Id, 4), RarestPass = new ChartFact(rarest.Id, 2) }, []));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([PlayedChart, rarest]);
        GivenYourOwnPage();
        var page = Render();

        await page.Find(".lb-moment").ClickAsync(new MouseEventArgs());

        Assert.Equal(["Paradoxx", "Conflict"], page.Handed());
    }

    private static string[] Yours(IRenderedFragment page) => page.FindAll("[data-testid=rival-compare-table] tbody tr")
        .Select(row => $"{row.QuerySelector(".rvl-cmp-song")!.TextContent} {string.Concat(row.QuerySelectorAll("td")[1].TextContent.Where(c => char.IsDigit(c) || c == ','))}").ToArray();
}
