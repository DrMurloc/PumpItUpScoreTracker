using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ZzDumpPages
{
    private readonly E2EAppFixture _fixture;

    public ZzDumpPages(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Dump()
    {
        var to = Environment.GetEnvironmentVariable("DUMP_TO");
        if (to == null) return;
        Directory.CreateDirectory(to);
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await _fixture.Seed.SeedPhoenix2ChartAsync("Conflict", 20, "Single");
        var player = await _fixture.Seed.SeedUserAsync("PLAYERONE");
        var owner = await _fixture.Seed.SeedOwnerAsync();
        foreach (var (who, id, mix) in new[] { ("visitor", (Guid?)null, "Phoenix2"), ("visitor-xx", null, "XX"), ("player", player, "Phoenix2"), ("owner", owner, "Phoenix2") })
        {
            await using var browser = await _fixture.NewBrowserContextAsync();
            await browser.AddCookiesAsync(new[] { new Cookie { Name = "CurrentMix", Value = mix, Url = _fixture.BaseUrl } });
            var page = await browser.NewPageAsync();
            if (id != null)
            {
                await page.GotoAsync("/Login");
                await page.EvaluateAsync("id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", id.ToString());
            }

            foreach (var address in new[] { "/", "/Welcome", "/Login", "/Privacy", "/Error", "/About", "/Charts", "/TierLists", "/WeeklyCharts", "/PumbilityCalculator", "/PhoenixCalculator", "/LifeCalculator", "/MixChanges", "/OfficialLeaderboards", "/Leaderboards", "/MarchOfMurlocs", "/MarchOfMurlocs/Rules", "/Account", "/Admin/Toggles", "/ChartRandomizer", "/not-found", "/nothing-here", "/Components", "/Components/Button", "/components/nothing" })
            {
                var response = await browser.APIRequest.GetAsync(_fixture.BaseUrl + address, new APIRequestContextOptions { MaxRedirects = 0 });
                var text = $"{address} {response.Status}\n{string.Join("\n", response.Headers.Where(h => h.Key is "content-type" or "location" or "x-frame-options" or "blazor-enhanced-nav").OrderBy(h => h.Key).Select(h => $"{h.Key}: {h.Value}"))}\n\n{await response.TextAsync()}";
                await File.WriteAllTextAsync(Path.Combine(to, $"{who}{address.Replace('/', '_')}.html"), text.Replace(_fixture.BaseUrl, "http://site"));
            }
        }
    }
}
