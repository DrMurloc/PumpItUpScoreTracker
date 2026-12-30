using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChartsPlainListTests : ComponentTestBase
{
    private readonly DefaultHttpContext _request = new();
    private readonly List<Chart> _found = new();
    private int _total;

    public ChartsPlainListTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<Charts>("<live></live>");
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Mediator.Setup(m => m.Send(new GetChartListFirstPageQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new ChartListFirstPage(_found, _total));
    }

    private void Find(string song, ChartType type, int level, string artist, Bpm? bpm, LegacySlot? slot = null)
    {
        _found.Add(new Chart(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2), artist, bpm),
            type, level, MixEnum.Phoenix2, null, null, slot));
    }

    private IRenderedComponent<ChartsPage> Open()
    {
        return RenderComponent<ChartsPage>(p => p.AddCascadingValue<HttpContext>(_request));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "CHARTS-025")]
    [Trait("Verifies", "CHARTS-001")]
    public void TheFirstResponseCarriesTheCountAndTheFirstPageInItsOrder(bool signedIn)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(signedIn);
        _total = 1234;
        Find("1948", ChartType.Double, 29, "SLAM", Bpm.From(240));
        Find("Conflict", ChartType.Single, 20, "Siromaru + Cranky", Bpm.From(87.5m, 175));
        Find("Beethoven Virus", ChartType.Double, 7, "BanYa", null, LegacySlot.Crazy);

        var page = Open();

        Assert.Equal("Charts", page.Find("h1").TextContent);
        Assert.Equal("Phoenix 2", page.Find(".srp-head-mix").TextContent);
        Assert.Equal("1,234 charts", page.Find("[data-plain-list] > p").TextContent);
        Assert.Equal(new[]
        {
            "1948 D29|/Charts/phoenix-2/1948/d29|SLAM|BPM 240",
            "Conflict S20|/Charts/phoenix-2/conflict/s20|Siromaru + Cranky|BPM 87.5 ~ 175",
            "Beethoven Virus Crazy 7|/Charts/phoenix-2/beethoven-virus/crazy-7|BanYa"
        }, page.FindAll("[data-plain-list] li").Select(row => string.Join('|', new[]
        {
            row.QuerySelector("a")!.TextContent, row.QuerySelector("a")!.GetAttribute("href")!
        }.Concat(row.QuerySelectorAll("div").Select(d => d.TextContent)))));
        Assert.Single(page.FindAll("live"));
        page.HasWhatItsScriptLooksFor(".srp > .srp-plain[data-plain-list][data-gives-way-at-end] li a", "script[src*='js/plain-list.js']");
    }

    [Fact]
    [Trait("Verifies", "CHARTS-025")]
    public void AVisitorWhoLeavesDoesNotStopAReadTheNextOneNeeds()
    {
        using var leaving = new CancellationTokenSource();
        _request.RequestAborted = leaving.Token;

        Open();

        Mediator.Verify(m => m.Send(new GetChartListFirstPageQuery(MixEnum.Phoenix2), CancellationToken.None),
            Times.Once);
        Mediator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("?LevelMin=20")]
    [InlineData("?Page=2")]
    [InlineData("?culture=ko-KR")]
    [Trait("Verifies", "CHARTS-025")]
    public void AnAddressWithAQueryHasTheHeadingAndSearchesNothing(string query)
    {
        _request.Request.QueryString = new QueryString(query);

        AssertOnlyTheHeadingAndTheLivePage();
    }

    [Fact]
    [Trait("Verifies", "CHARTS-025")]
    public void BackAndForwardAskForNoPlainListBecauseTheLivePageIsUpAlready()
    {
        _request.Request.Headers.Accept = "text/html; blazor-enhanced-nav=on";

        AssertOnlyTheHeadingAndTheLivePage();
    }

    private void AssertOnlyTheHeadingAndTheLivePage()
    {
        Find("1948", ChartType.Double, 29, "SLAM", Bpm.From(240));

        var page = Open();

        Assert.Equal("Charts", page.Find("h1").TextContent);
        Assert.Equal("Phoenix 2", page.Find(".srp-head-mix").TextContent);
        Assert.Empty(page.FindAll("[data-plain-list]"));
        Assert.Empty(page.FindAll("script"));
        Assert.Single(page.FindAll("live"));
        Mediator.VerifyNoOtherCalls();
    }
}
