using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.Progress;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;
using PumbilityBreakdown = ScoreTracker.Web.Pages.Progress.PumbilityBreakdown;

namespace ScoreTracker.Tests.Components;

public sealed class PumbilityBehindDetailsTests : ComponentTestBase
{
    private static readonly DateTimeOffset When = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly Chart[] _charts = new[] { "Bee", "Conflict", "Digitalis" }.Select(song => new Chart(Guid.NewGuid(), MixEnum.Phoenix2,
        new Song(song, SongType.Arcade, new Uri("https://piu.test/i.png"), TimeSpan.FromMinutes(2), "Artist", 180), ChartType.Single, 21, MixEnum.Phoenix2, null, null)).ToArray();

    private PumbilityPageRecord _page;
    private HardmodePageRecord _hardmode;

    public PumbilityBehindDetailsTests()
    {
        _page = new PumbilityPageRecord(MixEnum.Phoenix2, null, 1_046, null, null, [Held(1, _charts[0], 976_358, 350), Held(2, _charts[1], 970_000, 348), Held(3, _charts[2], 960_000, 348)], [], []);
        _hardmode = new HardmodePageRecord(MixEnum.Phoenix2, null, HardmodePoolTotals.Empty, HardmodePoolTotals.Empty, HardmodePoolTotals.Empty, [Held(1, _charts[0], 976_358, 350)], [Held(0, _charts[1], 970_000, 0)], [], 3);
        ComponentFactories.AddStub<ChartDetailsDialog>();
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(Owner);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(_charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPageQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _page);
        Mediator.Setup(m => m.Send(It.IsAny<GetHardmodePageQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _hardmode);
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersPageQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => new PumbilityPeersPageRecord(MixEnum.Phoenix2, null, new Dictionary<ChartType, PeerGroup>(),
            _charts.Select((chart, at) => new PeerPoolEntry(chart.Id, ChartType.Single, 17 - at, 23, 500 - at, TierListCategory.Overrated, at, 20, null, _page.Pool[at].Score, null, .5, null)).ToArray(), [], [], 0, null));
        Mediator.Setup(m => m.Send(It.IsAny<GetHardmodeChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(_charts.Select((chart, at) => new HardmodeChartRecord(chart.Id, chart.Type, chart.Level, at, at, 3, 3)).ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, PeerStanding>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetHardmodeBoardQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(HardmodeBoardRecord.Empty);
        Services.AddSingleton(Mock.Of<IUserReader>());
        Services.AddScoped<CommunityGlowReader>();
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task ATargetsNewScoreAndItsBookmarkShowAtOnceAndThePageIsReadAgainOnceTheDetailsAreClosed()
    {
        UiSettings.Setup(s => s.GetSetting(PeersSection.GainsOnlySettingKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("False");
        var page = RenderComponent<Pumbility>();
        await page.Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Bee", "Conflict", "Digitalis"], page.Handed());

        await page.SaveInDetailsAsync(_charts[1], 991_204);
        await page.ListedAsync(_charts[1], ChartListType.ToDo, true);

        var card = page.FindComponents<TierListChartCard>()[1];
        Assert.Contains("991,204", card.Markup);
        Assert.True(card.Instance.IsToDo);
        ReadAgain(1);
        _page = _page with { Pool = _page.Pool.Select(entry => entry.ChartId == _charts[1].Id ? entry with { Score = 991_204 } : entry).ToArray() };
        await page.CloseDetailsAsync();
        ReadAgain(2);
        Mediator.Verify(m => m.Send(It.IsAny<GetPumbilityPeersPageQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        Assert.Contains("991,204", page.FindComponents<TierListChartCard>()[1].Markup);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task AChartOfThePoolShowsItsNewScoreInItsPlaceAndTakesItsNewOneOnceTheDetailsAreClosed()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityTitleCohortQuery>(), It.IsAny<CancellationToken>())).Returns(new TaskCompletionSource<PumbilityCohortRecord>().Task);
        var page = RenderComponent<PumbilityBreakdown>();
        await page.Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Bee", "Conflict", "Digitalis"], page.Handed());

        await page.SaveInDetailsAsync(_charts[2], 991_204);
        Assert.Equal(["Bee", "Conflict", "Digitalis 991,204"], Cards(page, 991_204));
        ReadAgain(1);

        _page = _page with { Pool = [Held(1, _charts[2], 991_204, 355), Held(2, _charts[0], 976_358, 350), Held(3, _charts[1], 970_000, 348)] };
        await page.CloseDetailsAsync();
        Assert.Equal(["Digitalis 991,204", "Bee", "Conflict"], Cards(page, 991_204));
        ReadAgain(2);

        await page.CloseDetailsAsync();
        ReadAgain(2);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task AHardmodeChartsFirstScoreShowsWhereItStandsAndItMovesOnceTheDetailsAreClosed()
    {
        var page = RenderComponent<PumbilityHardmode>();
        await Section<HardmodePoolList>(page).Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Bee"], page.Handed());
        await Section<HardmodeQualifyingSection>(page).Find(".tier-chart-card-jacket").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Digitalis", "Conflict", "Bee"], page.Handed());

        await page.SaveInDetailsAsync(_charts[2], 991_204);
        Assert.Equal(["Digitalis 991,204", "Conflict", "Bee"], Cards(Section<HardmodeQualifyingSection>(page), 991_204));
        Assert.Equal(3, Section<HardmodeQualifyingSection>(page).FindAll(".tier-section").Count);

        _hardmode = _hardmode with { Pool = [Held(1, _charts[2], 991_204, 355), .. _hardmode.Pool] };
        await page.CloseDetailsAsync();
        Assert.Equal(["Conflict", "Bee", "Digitalis 991,204"], Cards(Section<HardmodeQualifyingSection>(page), 991_204));
        Assert.Equal(["Digitalis 991,204", "Bee"], Cards(Section<HardmodePoolList>(page), 991_204));
    }

    private static PoolEntry Held(int place, Chart chart, int score, double value) => new(place, chart.Id, score, PhoenixPlate.MarvelousGame, false, When, value);

    private static IRenderedComponent<T> Section<T>(IRenderedFragment page) where T : Microsoft.AspNetCore.Components.IComponent => page.FindComponent<T>();

    private static string[] Cards(IRenderedFragment page, int score) => page.FindComponents<TierListChartCard>()
        .Select(card => $"{card.Instance.Chart.Song.Name}{(card.Markup.Contains(score.ToString("N0")) ? $" {score:N0}" : "")}").ToArray();

    private void ReadAgain(int times) => Mediator.Verify(m => m.Send(It.IsAny<GetPumbilityPageQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(times));
}
