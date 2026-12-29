using System.Net;
using Microsoft.Playwright;
using static ScoreTracker.Tests.Production.DeployedSite;

namespace ScoreTracker.Tests.Production;

public sealed class DeployedSiteTests(DeployedSite site) : IClassFixture<DeployedSite>
{
    private const string AChart = "a chart's page";
    private const float LongestWait = 30_000;

    [Theory]
    [InlineData("/Welcome")]
    [InlineData("/Charts")]
    [InlineData(AChart)]
    [InlineData("/TierLists")]
    [InlineData("/WeeklyCharts")]
    [InlineData("/Leaderboards")]
    public Task APageAnswers(string page)
    {
        return UnlessItIsDownAsync(async () =>
        {
            var answer = await site.AskAsync(AddressOf(page));

            Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
            Assert.StartsWith($"/{AddressOf(page).Split('/')[1]}", answer.RequestMessage!.RequestUri!.AbsolutePath);
            Assert.Contains("</html>", await answer.Content.ReadAsStringAsync());
        });
    }

    [Fact]
    public Task TheApiRefusesWhoeverHasNoKey()
    {
        return UnlessItIsDownAsync(async () => Assert.Equal(HttpStatusCode.Unauthorized, (await site.AskAsync("/api/v2/mixes")).StatusCode));
    }

    [Theory]
    [InlineData("/Charts")]
    [InlineData(AChart)]
    [InlineData("/ChartRandomizer")]
    public Task APageComesToLife(string page)
    {
        return UnlessItIsDownAsync(async () =>
        {
            await using var visitor = await site.NewVisitorAsync();
            var tab = await visitor.NewPageAsync();
            await tab.AddInitScriptAsync("addEventListener('DOMContentLoaded', () => document.querySelector('head > title').dataset.first = '');");

            await tab.GotoAsync(AddressOf(page), new PageGotoOptions { Timeout = LongestWait });
            await tab.Locator("title[data-first]").WaitForAsync(new LocatorWaitForOptions { State = WaitForSelectorState.Detached, Timeout = LongestWait });
            await tab.WaitForFunctionAsync("document.querySelector('main').innerText.trim().length > 0", null, new PageWaitForFunctionOptions { Timeout = LongestWait });

            Assert.False(await tab.Locator("#blazor-error-ui").IsVisibleAsync(), $"{page} shows the error bar.");
        });
    }

    private string AddressOf(string page) => page == AChart ? site.AChartsPage : page;
}
