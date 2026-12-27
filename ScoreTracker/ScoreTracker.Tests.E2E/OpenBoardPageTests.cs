using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class OpenBoardPageTests : IAsyncLifetime
{
    private const int MostForEverybody = 5;
    private const int MostForAReader = 8;

    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);
    private static readonly string[] Countries = ["Brazil", "Peru", "Korea"];

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;
    private Guid _napalm;

    public OpenBoardPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _napalm = await _fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Single");
        var conflict = await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Double");
        foreach (var chart in new[] { _napalm, conflict }) await _fixture.Seed.SeedWeeklyChartAsync(chart, DateTimeOffset.UtcNow.AddDays(3));
        _player = await _fixture.Seed.SeedUserAsync("PLAYERONE");
        var others = await _fixture.Seed.SeedUsersAsync(Enumerable.Range(1, 12).Select(at => $"PLAYER{at}"));
        for (var at = 0; at < others.Count; at++) await _fixture.Seed.SeedWeeklyEntryAsync(others[at], at < 9 ? _napalm : conflict, 990_000 - at * 1_000);
        await using (var context = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            context.Country.AddRange(Countries.Select(name => new CountryEntity { Name = name, ImagePath = $"https://e2e-files.invalid/{name}.png" }));
            await context.SaveChangesAsync();
            for (var at = 0; at < Countries.Length; at++)
            {
                var (id, country) = (others[at], Countries[at]);
                await context.User.Where(user => user.Id == id).ExecuteUpdateAsync(user => user.SetProperty(each => each.CountryName, country));
            }
        }

        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-003")]
    public async Task TheFirstResponseHasEveryBoardWithAllItsRowsUnderTheHeadTheOldPageHas()
    {
        var before = await ResponseAsync();
        await ShowTheNewPageAsync();
        var after = await ResponseAsync();

        Assert.Equal(9 + 3, Regex.Count(after, "<li class=\"row", RegexOptions.None, AMoment));
        foreach (var words in new[] { "Napalm", "Conflict", "990,000", "982,000", "979,000", "9 players", "3 players" }) Assert.Contains(words, after);
        Assert.Equal(HeadOf(before), HeadOf(after));
        Assert.Contains(HeadOf(after), line => line.Contains("2 Pump It Up challenge charts this week", StringComparison.Ordinal));
        Assert.Contains(HeadOf(after), line => line.Contains("application/ld+json", StringComparison.Ordinal) && line.Contains("Conflict", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-005")]
    [Trait("Verifies", "WEEKPAGE-005")]
    public async Task RecordOpensTheFormWithoutAPhotoAndComesBackToTheSameBoardWithTheEntryOnIt()
    {
        await ShowTheNewPageAsync();
        await SignInAsync();
        await _page.GotoAsync("/WeeklyCharts");
        await ConnectedAsync();
        await _page.Locator(".wk-side [data-key=d20]").ClickAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("chart=d20$", RegexOptions.None, AMoment));

        await Now.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Record" }).ClickAsync();
        var form = _page.Locator(".mud-dialog");
        await Expect(form).ToContainTextAsync("Conflict");
        await Expect(form.GetByText("Add photo")).ToHaveCountAsync(0);
        await form.Locator("input").First.FillAsync("987654");
        await form.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Submit" }).ClickAsync();

        var yours = Now.Locator("[data-mark=you]");
        await Expect(yours).ToContainTextAsync("987,654", new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await Expect(yours.Locator(".place")).ToHaveTextAsync("1");
        await Expect(Now).ToHaveAttributeAsync("data-key", "d20");
        await Expect(_page).ToHaveURLAsync(new Regex("chart=d20$", RegexOptions.None, AMoment));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    [Trait("Verifies", "WEEKPAGE-003")]
    public async Task OnceConnectedAChartsNameOpensItsDetailsAndWithTheLineDownEveryChartStillOpens()
    {
        await ShowTheNewPageAsync();
        await _page.GotoAsync("/WeeklyCharts?chart=s22");
        await ConnectedAsync();

        await Now.Locator("h2 > a").ClickAsync();
        await Expect(_page.Locator(".mud-dialog")).ToContainTextAsync("Napalm", new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?chart=s22$", RegexOptions.None, AMoment));
        await _page.Keyboard.PressAsync("Escape");
        await Expect(_page.Locator(".mud-dialog")).ToHaveCountAsync(0);

        await _browser.SetOfflineAsync(true);
        await _page.Locator(".wk-side [data-key=d20]").ClickAsync();
        await Expect(Now).ToHaveAttributeAsync("data-key", "d20");
        await Expect(Now.Locator(".row")).ToHaveCountAsync(3);
        await Expect(_page).ToHaveURLAsync(new Regex("chart=d20$", RegexOptions.None, AMoment));
    }

    [Fact]
    public async Task ThePageAsksAtMostFiveThingsForEverybodyAndEightForWhoeverIsSignedInAndAllFlagsAtOnce()
    {
        await ShowTheNewPageAsync();
        await using var scope = _fixture.Site.CreateAsyncScope();
        var heads = scope.ServiceProvider.GetRequiredService<StaticHeadResolver>();

        var cold = await _fixture.Statements.During(() => ResponseAsync());
        Assert.Single(cold, asked => asked.Contains("[Country]", StringComparison.Ordinal));
        var head = await _fixture.Statements.During(() => heads.Resolve("/WeeklyCharts", MixEnum.Phoenix, CancellationToken.None));
        AssertAtMost(MostForEverybody, await _fixture.Statements.During(() => ResponseAsync()), head);

        await SignInAsync();
        await ResponseAsync("/Privacy");
        AssertAtMost(MostForAReader, await _fixture.Statements.During(() => ResponseAsync()), head);
    }

    private static void AssertAtMost(int most, IReadOnlyList<string> page, IReadOnlyList<string> head)
    {
        var own = page.ToList();
        foreach (var asked in head) Assert.True(own.Remove(asked), $"The page's head asked this, and the page didn't: {asked}");
        Assert.True(own.Count <= most, $"{own.Count} statements, {most} at most:{Environment.NewLine}{string.Join(Environment.NewLine, own)}");
    }

    private static string[] HeadOf(string html)
    {
        return Regex.Matches(html, "<title>[^<]*|<meta [^>]*>|<link rel=\"canonical\"[^>]*>|<script type=\"application/ld\\+json\">.*?</script>", RegexOptions.None, AMoment).Select(found => found.Value).ToArray();
    }

    private Task ShowTheNewPageAsync() => _fixture.Seed.SeedToggleAsync("OpenBoard", "Live");

    private async Task<string> ResponseAsync(string address = "/WeeklyCharts")
    {
        using var client = new HttpClient { BaseAddress = new Uri(_fixture.BaseUrl) };
        client.DefaultRequestHeaders.Add("Cookie", string.Join("; ", (await _browser.CookiesAsync()).Select(cookie => $"{cookie.Name}={cookie.Value}")));
        return await client.GetStringAsync(address);
    }

    private async Task SignInAsync()
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync("id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })", _player.ToString());
    }

    private Task ConnectedAsync() => _page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-week-ready')", null, new PageWaitForFunctionOptions { Timeout = 60_000 });
}
