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
        Chart[] charts = [WeekOf.Chart(ChartType.Single, 26, "Paradoxx"), WeekOf.Chart(ChartType.Double, 25, "1950"), WeekOf.Chart(ChartType.CoOp, 3, "Bee")];
        Answer(charts);
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Phoenix2));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartsNotYetFeaturedQuery>(), It.IsAny<CancellationToken>()), Times.Never);

        await OpenAsync(list);
        await OpenAsync(list, "wk-other");

        var links = list.FindAll("[data-for=wk-unseen] .piu-chartrow a");
        Assert.Equal(charts.Select(chart => $"/Chart/{chart.Id}"), links.Select(link => link.GetAttribute("href")!));
        Assert.Equal(new[] { "Paradoxx", "1950", "Bee" }, links.Select(link => link.FirstChild!.TextContent));
        Assert.DoesNotContain("Not played", list.Markup);
        Mediator.Verify(m => m.Send(new GetChartsNotYetFeaturedQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    public async Task WithNoneLeftItSaysThatEveryOneHasBeenFeatured()
    {
        Answer();
        var list = RenderComponent<NotYetFeatured>(p => p.Add(each => each.Mix, MixEnum.Phoenix2));

        await OpenAsync(list);

        Assert.Equal("Weekly Charts: Every eligible chart has been featured.", list.Find(".piu-empty").TextContent.Trim());
    }

    private static Task OpenAsync(IRenderedFragment list, string asked = NotYetFeatured.Slot) => list.Find(".piu-ondemand").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = asked, Open = true });

    private void Answer(params Chart[] charts)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsNotYetFeaturedQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(charts);
    }
}
