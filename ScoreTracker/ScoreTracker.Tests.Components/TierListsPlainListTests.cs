using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Internal;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.TierLists;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class TierListsPlainListTests : ComponentTestBase
{
    private readonly DefaultHttpContext _request = new();
    private readonly List<Chart> _charts = new();
    private readonly List<SongTierListEntry> _ranked = new();
    private readonly Dictionary<Guid, double> _scoringLevels = new();
    private DateTimeOffset _now = new(2026, 12, 24, 5, 0, 0, TimeSpan.Zero);

    public TierListsPlainListTests()
    {
        var clock = new Mock<ISystemClock>();
        clock.SetupGet(c => c.UtcNow).Returns(() => _now);
        Services.AddMemoryCache(o => o.Clock = clock.Object);
        Services.AddScoped<PlainTierLists>();
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<ChartSkills>("<live></live>");
        ViewMix(MixEnum.Phoenix2);
    }

    private void ViewMix(MixEnum mix)
    {
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Mediator.Setup(m => m.Send(new GetChartsQuery(mix), It.IsAny<CancellationToken>())).ReturnsAsync(_charts);
        Mediator.Setup(m => m.Send(new GetChartScoringLevelsQuery(mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<Guid, double>(_scoringLevels));
        Mediator.Setup(m => m.Send(It.Is<GetBlendedTierListQuery>(q =>
                    q.Mix == mix && q.Lens == "Pass" && !q.Personalized && q.UserId == null),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(_ranked, false));
    }

    private Chart Add(string song, ChartType type, int level, TierListCategory? tier = null, double? scoringLevel = null,
        int order = 0)
    {
        var chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2), "Doin", null),
            type, level, MixEnum.Phoenix2, null, null);
        _charts.Add(chart);
        if (tier is { } rated) _ranked.Add(new SongTierListEntry("Final", chart.Id, rated, order));
        if (scoringLevel is { } measured) _scoringLevels[chart.Id] = measured;
        return chart;
    }

    private IRenderedComponent<TierListsPage> Open(string? type = null, int? level = null)
    {
        return RenderComponent<TierListsPage>(p => p
            .AddCascadingValue<HttpContext>(_request)
            .Add(c => c.ChartTypeRoute, type)
            .Add(c => c.LevelRoute, level));
    }

    private static string[] Texts(IParentNode scope, string selector)
    {
        return scope.QuerySelectorAll(selector).Select(e => e.TextContent.Trim()).ToArray();
    }

    private static string[] Links(IParentNode scope, string selector)
    {
        return scope.QuerySelectorAll(selector).Select(e => $"{e.TextContent.Trim()} {e.GetAttribute("href")}").ToArray();
    }

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    [Trait("Verifies", "TIERS-006")]
    [Trait("Verifies", "TIERS-008")]
    public void AFoldersListNamesEachTierOverItsChartsEasiestFirst()
    {
        Add("Vacuum", ChartType.Single, 20, TierListCategory.Unrecorded);
        Add("Conflict", ChartType.Single, 20, TierListCategory.Hard);
        Add("Iolite Sky", ChartType.Single, 20, TierListCategory.Easy, 20.4);
        Add("8 6", ChartType.Single, 20, TierListCategory.Easy, 20.1);
        Add("Digitalis", ChartType.Single, 20, TierListCategory.Overrated, 20.9, 2);
        Add("Altale", ChartType.Single, 20, TierListCategory.Overrated, 20.9, 1);
        Add("Next door", ChartType.Single, 21, TierListCategory.Easy);
        Add("Other type", ChartType.Double, 20, TierListCategory.Easy);

        var page = Open("Single", 20);

        page.HasWhatItsScriptLooksFor(".tier-lists > .tier-plain[data-plain-list] li a", "script[src*='js/plain-list.js']");
        Assert.Equal(new[] { "S20 Tier List" }, Texts(page.Find(".tier-plain"), "h1"));
        Assert.Contains("Phoenix 2", page.Find(".tier-plain").TextContent);
        var sections = page.FindAll(".tier-section");
        Assert.Equal(new[] { "1+ Level Easier", "Easy", "Hard", "Not Rated" },
            sections.Select(s => s.QuerySelector("h5")!.TextContent.Trim()));
        Assert.Equal(new[] { "Altale /Charts/phoenix-2/altale/s20", "Digitalis /Charts/phoenix-2/digitalis/s20" },
            Links(sections[0], "a"));
        Assert.Equal(new[] { "8 6 /Charts/phoenix-2/8-6/s20", "Iolite Sky /Charts/phoenix-2/iolite-sky/s20" },
            Links(sections[1], "a"));
        Assert.Equal(new[] { "Conflict /Charts/phoenix-2/conflict/s20" }, Links(sections[2], "a"));
        Assert.Equal(new[] { "Vacuum /Charts/phoenix-2/vacuum/s20" }, Links(sections[3], "a"));
    }

    [Theory]
    [InlineData(new[] { 19, 20, 21 }, new[]
    {
        "Tier Lists /TierLists", "S19 Tier List /TierLists/Single/19", "S21 Tier List /TierLists/Single/21"
    })]
    [InlineData(new[] { 18, 20, 21 }, new[] { "Tier Lists /TierLists", "S21 Tier List /TierLists/Single/21" })]
    [InlineData(new[] { 20 }, new[] { "Tier Lists /TierLists" })]
    [Trait("Verifies", "TIERS-028")]
    public void UnderTheTiersAreTheWayUpAndTheLevelsNextDoorTheMixHas(int[] levels, string[] links)
    {
        foreach (var level in levels) Add($"Song {level}", ChartType.Single, level, TierListCategory.Medium);

        var page = Open("single", 20);

        Assert.Equal(links, Links(page.Find(".tier-plain"), ".tier-plain-folder"));
    }

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    public void WithoutAFolderEveryOneTheMixHoldsIsLinkedUnderItsType()
    {
        Add("A", ChartType.CoOp, 3);
        Add("B", ChartType.Double, 22);
        Add("C", ChartType.Double, 9);
        Add("D", ChartType.Double, 22);
        Add("E", ChartType.Single, 20);

        var page = Open();

        Assert.Equal(new[] { "Tier Lists" }, Texts(page.Find(".tier-plain"), "h1"));
        Assert.Contains("Phoenix 2", page.Find(".tier-plain").TextContent);
        Assert.Equal(new[] { "Singles", "Doubles", "CoOp" }, Texts(page.Find(".tier-plain"), "h2"));
        Assert.Equal(new[]
        {
            "S20 /TierLists/Single/20", "D9 /TierLists/Double/9", "D22 /TierLists/Double/22",
            "CoOp ×3 /TierLists/CoOp/3"
        }, Links(page.Find(".tier-plain"), "a"));
    }

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    public void RisesSecondFolderIsReadAndWrittenAsHalfDouble()
    {
        ViewMix(MixEnum.Rise);
        Add("Conflict", ChartType.HalfDouble, 20, TierListCategory.Medium);

        var page = Open("Double", 20);

        Assert.Equal(new[] { "HD20 Tier List" }, Texts(page.Find(".tier-plain"), "h1"));
        Mediator.Verify(m => m.Send(
            new GetBlendedTierListQuery(ChartType.HalfDouble, 20, "Pass", false, null, MixEnum.Rise),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Single", 20)]
    [Trait("Verifies", "TIERS-028")]
    public void ASignedInPlayerGetsNoPlainList(string? type, int? level)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        Add("Conflict", ChartType.Single, 20, TierListCategory.Medium);

        AssertOnlyTheLivePage(type, level);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Single", 20)]
    [Trait("Verifies", "TIERS-028")]
    public void AMixWithLegacyScoringHasNoPlainList(string? type, int? level)
    {
        ViewMix(MixEnum.XX);
        Add("Conflict", ChartType.Single, 20, TierListCategory.Medium);

        AssertOnlyTheLivePage(type, level);
    }

    [Theory]
    [InlineData("Single", 21)]
    [InlineData("Double", 20)]
    [InlineData("Single", 99)]
    [InlineData("Single", -1)]
    [InlineData("Banana", 20)]
    [Trait("Verifies", "TIERS-028")]
    public void AFolderTheMixDoesNotHoldHasNoPlainList(string type, int level)
    {
        Add("Conflict", ChartType.Single, 20, TierListCategory.Medium);

        AssertOnlyTheLivePage(type, level);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Single", 20)]
    [Trait("Verifies", "TIERS-028")]
    public void BackAndForwardAskForNoPlainListBecauseTheLivePageIsUpAlready(string? type, int? level)
    {
        _request.Request.Headers.Accept = "text/html; blazor-enhanced-nav=on";
        Add("Conflict", ChartType.Single, 20, TierListCategory.Medium);

        AssertOnlyTheLivePage(type, level);
    }

    [Fact]
    [Trait("Verifies", "SEO-017")]
    public async Task TheHeadAndThePageReadTheListOnceAndALaterVisitReadsNoScoringLevels()
    {
        Add("Conflict", ChartType.Single, 20, TierListCategory.Medium);
        var lists = Services.GetRequiredService<PlainTierLists>();

        var head = await lists.Folder(MixEnum.Phoenix2, "Single", 20, CancellationToken.None);
        Open("Single", 20);
        using (var visit = Services.CreateScope())
            await visit.ServiceProvider.GetRequiredService<PlainTierLists>()
                .Folder(MixEnum.Phoenix2, "Single", 20, CancellationToken.None);

        Assert.NotNull(head);
        Mediator.Verify(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    public async Task ScoringLevelsMeasuredAgainOrderTheListWithinTheHour()
    {
        var conflict = Add("Conflict", ChartType.Double, 20, TierListCategory.Medium, 20.1);
        Add("Digitalis", ChartType.Double, 20, TierListCategory.Medium, 20.4);
        Assert.Equal(new[] { "Conflict", "Digitalis" }, await ListedToAnotherVisitor());

        _scoringLevels[conflict.Id] = 20.9;
        _now = _now.AddMinutes(59);
        Assert.Equal(new[] { "Conflict", "Digitalis" }, await ListedToAnotherVisitor());

        _now = _now.AddMinutes(1);
        Assert.Equal(new[] { "Digitalis", "Conflict" }, await ListedToAnotherVisitor());
    }

    private async Task<string[]> ListedToAnotherVisitor()
    {
        using var visit = Services.CreateScope();
        var list = await visit.ServiceProvider.GetRequiredService<PlainTierLists>()
            .Folder(MixEnum.Phoenix2, "Double", 20, CancellationToken.None);
        return list!.Sections.SelectMany(s => s.Charts).Select(c => c.Song.Name.ToString()).ToArray();
    }

    private void AssertOnlyTheLivePage(string? type, int? level)
    {
        var page = Open(type, level);

        Assert.Empty(page.FindAll(".tier-plain"));
        Assert.Empty(page.FindAll("script"));
        Assert.Single(page.FindAll("live"));
        Mediator.Verify(m => m.Send(It.IsAny<GetBlendedTierListQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
