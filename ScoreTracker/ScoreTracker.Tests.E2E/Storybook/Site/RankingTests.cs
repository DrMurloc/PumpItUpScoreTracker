using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class RankingTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator OpenerOf(string player) => RowOf(player).Locator("[data-open-row]");

    private ILocator OpenedUnder(string player) => Page.Locator($".olb-grid-row:has-text('{player}') + .lb-open");

    private ILocator RowOf(string player) => Page.Locator(".olb-grid-row").Filter(new LocatorFilterOptions { HasText = player });

    [Theory]
    [Trait("Verifies", "BOARDS-010")]
    [InlineData(Engine.Chrome)]
    public async Task ARowOpensBeneathItselfSaysSoAndClosesAgainWhileAnotherStaysOpen(Engine engine)
    {
        await OpenAsync("LiveRankings", engine);

        await OpenerOf("NIGHTJAR").ClickAsync();
        await Expect(OpenedUnder("NIGHTJAR")).ToHaveCountAsync(1);
        await Expect(OpenerOf("NIGHTJAR")).ToHaveAttributeAsync("aria-expanded", "true");
        await OpenerOf("KESTREL").ClickAsync();
        await Expect(OpenedUnder("KESTREL")).ToHaveCountAsync(1);

        await OpenerOf("NIGHTJAR").ClickAsync();
        await Expect(OpenedUnder("NIGHTJAR")).ToHaveCountAsync(0);
        await Expect(OpenerOf("NIGHTJAR")).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(OpenedUnder("KESTREL")).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "NUMBERS-011")]
    [InlineData(Engine.Chrome)]
    public async Task AChartNamedInARowOpensItsDetailsAndLeadsToItsPageUntilThePageIsUp(Engine engine)
    {
        await OpenAsync("LiveRankings", engine);
        var chart = RowOf("WREN").Locator("[data-open-chart]");
        await chart.ClickAsync();
        await Expect(Box("chart")).ToHaveTextAsync($"{SampleCharts.Odin.Id}");
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/LiveRankings");

        await Page.RouteAsync("**/_blazor/negotiate**", _ => Task.CompletedTask);
        await Page.ReloadAsync();
        await chart.ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Uri(Line.Address, SampleCharts.Odin.CanonicalPath()).ToString());
    }
}
