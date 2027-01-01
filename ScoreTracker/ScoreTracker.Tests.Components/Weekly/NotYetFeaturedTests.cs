using Bunit;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class NotYetFeaturedTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public async Task TheyAreAskedForOnceSomebodyOpensTheListAndEachLeadsToItsChartsPage()
    {
        Chart[] charts = [WeekOf.Chart(ChartType.Single, 26, "Paradoxx"), WeekOf.Chart(ChartType.Single, 26, "Uranium"), WeekOf.Chart(ChartType.Double, 25, "1950"), WeekOf.Chart(ChartType.CoOp, 3, "Bee")];
        Answer(charts);
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Phoenix2));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartsNotYetFeaturedQuery>(), It.IsAny<CancellationToken>()), Times.Never);

        await OpenAsync(list);
        await OpenAsync(list, "wk-other");

        var links = list.FindAll("[data-for=wk-unseen] .piu-chartrow a");
        Assert.Equal(charts[..2].Select(chart => chart.CanonicalPath()), links.Select(link => link.GetAttribute("href")!));
        Assert.Equal(new[] { "Paradoxx", "Uranium" }, links.Select(link => link.FirstChild!.TextContent));
        Assert.DoesNotContain("Not played", list.Markup);
        Mediator.Verify(m => m.Send(new GetChartsNotYetFeaturedQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-017")]
    [InlineData("s21", "s21", "2 charts", "Digitalis, Stager")]
    [InlineData("d29", "d28", "1 chart", "Paradoxx")]
    [InlineData("s10", "s12", "1 chart", "Bee")]
    [InlineData("coop3", "coop2", "1 chart", "Le Grand Bleu")]
    [InlineData("hd21", "d28", "1 chart", "Paradoxx")]
    [InlineData(null, "d28", "1 chart", "Paradoxx")]
    public async Task ItOpensAtTheLevelOfTheOpenChartOrTheNearestThatHasSomeAndShowsNoOther(string? open, string level, string many, string songs)
    {
        Answer(WeekOf.Chart(ChartType.Double, 28, "Paradoxx"), WeekOf.Chart(ChartType.Single, 21, "Digitalis"), WeekOf.Chart(ChartType.Single, 21, "Stager"), WeekOf.Chart(ChartType.Single, 12, "Bee"), WeekOf.Chart(ChartType.CoOp, 2, "Le Grand Bleu"));
        JSInterop.Setup<string?>("weeklyCharts.openFolder").SetResult(open);
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Phoenix2));

        await OpenAsync(list);

        Assert.Equal(level, list.Find(".piu-folderpicker").GetAttribute("value"));
        Assert.Equal((many, songs), (list.Find(".wk-pool > p").TextContent, SongsOf(list)));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public async Task AnotherLevelIsAPressAwayWithoutAskingAgainAndTheOnesWithNoneAreGrey()
    {
        Answer(WeekOf.Chart(ChartType.Double, 24, "Ultimatum"), WeekOf.Chart(ChartType.Single, 21, "Digitalis"), WeekOf.Chart(ChartType.Single, 12, "Bee"));
        JSInterop.Setup<string?>("weeklyCharts.openFolder").SetResult("s21");
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Phoenix2));
        await OpenAsync(list);
        Assert.Equal(new[] { "s12", "s21", "d24" }, list.FindAll(".lv:not([disabled])").Select(each => each.GetAttribute("data-folder")!));
        Assert.Equal("Weekly charts start at level 10.", list.Find(".piu-folders .why").TextContent);

        await list.Find(".piu-folderpicker").TriggerEventAsync("onfolderpicked", new FolderPickedEventArgs { Folder = "d24", Number = 1 });

        Assert.Equal("Ultimatum", SongsOf(list));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartsNotYetFeaturedQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public async Task OnRiseTheyLieInItsOwnFolders()
    {
        Answer(WeekOf.Chart(ChartType.HalfDouble, 21, "Digitalis"), WeekOf.Chart(ChartType.Single, 21, "Stager"));
        JSInterop.Setup<string?>("weeklyCharts.openFolder").SetResult("hd21");
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Rise));

        await OpenAsync(list);

        Assert.Equal("Digitalis", SongsOf(list));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public async Task WithNoneLeftItSaysThatEveryOneHasBeenFeatured()
    {
        Answer();
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Phoenix2));

        await OpenAsync(list);

        Assert.Equal("Weekly Charts: Every eligible chart has been featured.", list.Find(".piu-empty").TextContent.Trim());
        Assert.Empty(list.FindAll(".piu-folderpicker"));
    }

    private static string SongsOf(IRenderedFragment list) => string.Join(", ", list.FindAll(".piu-chartrow a").Select(link => link.FirstChild!.TextContent));

    private static Task OpenAsync(IRenderedFragment list, string asked = NotYetFeatured.Slot) => list.Find(".piu-ondemand").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = asked, Open = true });

    private void Answer(params Chart[] charts)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsNotYetFeaturedQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(charts);
    }
}
