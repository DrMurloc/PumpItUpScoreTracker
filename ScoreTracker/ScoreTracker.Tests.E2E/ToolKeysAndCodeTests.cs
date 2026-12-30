using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolKeysAndCodeTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture)
{
    private static readonly string Guide = $"{Address}/guide?in=python";

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task OnlyItsMakerGetsTheGuideAndEverybodyElseAnAddressNoPageHas()
    {
        Assert.Equal((200, true), await GuideAsync(Guide));

        await SignInAsSomebodyElseAsync();
        Assert.Equal((404, false), await GuideAsync(Guide));
        Assert.Equal((404, false), await GuideAsync($"/Developers/{Guid.NewGuid()}/guide"));
        Assert.Equal((404, false), await GuideAsync($"{Address}/no-such-page"));

        await Browser.ClearCookiesAsync();
        Assert.Equal((404, false), await GuideAsync(Guide));
    }

    private async Task<(int Code, bool IsTheGuide)> GuideAsync(string address)
    {
        var answer = await Page.APIRequest.GetAsync(address);
        var body = await answer.TextAsync();
        var isTheGuide = body.StartsWith("# Arrow Almanac", StringComparison.Ordinal);
        Assert.True(isTheGuide || (body.Contains("nf-miss") && !body.Contains("Almanac")), $"{address} answered {answer.Status} with neither the guide nor the page for addresses nobody has.");
        return (answer.Status, isTheGuide);
    }

    private async Task SignInAsSomebodyElseAsync()
    {
        var other = await Fixture.Seed.SeedUserAsync("LAPWING");
        await Page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", other.ToString());
    }
}
