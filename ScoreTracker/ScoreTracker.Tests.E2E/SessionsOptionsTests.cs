using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SessionsOptionsTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const float OnceImported = 120_000;
    private const string OldAddress = "/UploadPhoenixScores";

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private string Address => $"/Player/{_player}/Sessions";

    private ILocator Options => _page.GetByRole(AriaRole.Dialog, new PageGetByRoleOptions { Name = "Import options" });

    private ILocator Bar => _page.Locator("[data-sn-live] .piu-importbar");

    private ILocator Says => Bar.Locator(".words > b");

    private ILocator Headline => _page.Locator("[data-sn-live] .sn-head > .piu-num");

    private ILocator Login => _page.Locator("dialog:has(.sn-login)");

    private static LocatorAssertionsToHaveTextOptions InTime => new() { Timeout = OnceImported };

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        await _browser.RouteAsync(new Regex(@"googleapis\.com|gstatic\.com|e2e-files\.invalid", RegexOptions.None, AMoment), route => route.AbortAsync());
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "SESSIMP-011")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheOldAddressOpensTheOptionsOnceAndBackStaysOnThePage(int wide, int high)
    {
        await SeedANightAsync();
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync("/About");

        await _page.GotoAsync(OldAddress);

        await Expect(Options.GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Name = "Score check" })).ToBeVisibleAsync();
        await Expect(_page).ToHaveURLAsync(fixture.BaseUrl + Address);
        foreach (var fold in await Options.Locator("summary").AllAsync()) await fold.ClickAsync();
        await Expect(Options.Locator("details[open]")).ToHaveCountAsync(4);
        Assert.Equal(0, await Options.Locator(".body").EvaluateAsync<int>("body => body.scrollWidth - body.clientWidth"));
        Assert.Equal(0, await _page.EvaluateAsync<int>("() => document.documentElement.scrollWidth - innerWidth"));

        await _page.GoBackAsync();
        await Expect(Options).ToBeHiddenAsync();
        await Expect(_page).ToHaveURLAsync(fixture.BaseUrl + Address);
        await _page.ReloadAsync();
        await Expect(Bar.Locator(".piu-btn")).ToBeEnabledAsync(new LocatorAssertionsToBeEnabledOptions { Timeout = OnceImported });
        await Expect(Options).ToBeHiddenAsync();

        await Bar.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import options" }).ClickAsync();
        await Expect(Options).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "SESSIMP-009")]
    public async Task BeforeTheFirstSessionTheOldAddressEndsAtTheLoginWithNothingOverIt()
    {
        await _page.GotoAsync(OldAddress);

        var login = _page.Locator("[data-sn-live] .sn-login");
        await Expect(login.Locator("[name=username]")).ToBeEditableAsync(new LocatorAssertionsToBeEditableOptions { Timeout = OnceImported });
        await login.Locator("[name=username]").ClickAsync();
        await Expect(_page.Locator("dialog[open]")).ToHaveCountAsync(0);

        await login.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import options" }).ClickAsync();
        await Expect(Options.GetByRole(AriaRole.Switch)).ToBeVisibleAsync();
        await Expect(Options.GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Name = "Score check" })).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "IMPORT-001")]
    [Trait("Verifies", "IMPORT-003")]
    [InlineData(MixEnum.Phoenix2, true, OldAddress, true)]
    [InlineData(MixEnum.Phoenix, true, "/uploadphoenixscores/?from=discord", true)]
    [InlineData(MixEnum.Phoenix2, true, "/Login?returnUrl=%2FUploadPhoenixScores", true)]
    [InlineData(MixEnum.Rise, true, "/Mix/Set?mix=Phoenix2&redirectUrl=/UploadPhoenixScores", true)]
    [InlineData(MixEnum.Phoenix2, true, "/Mix/Set?mix=Rise&redirectUrl=/UploadPhoenixScores", false)]
    [InlineData(MixEnum.Rise, true, OldAddress, false)]
    [InlineData(MixEnum.RiseArcade, true, OldAddress, false)]
    [InlineData(MixEnum.XX, true, OldAddress, false)]
    [InlineData(MixEnum.Phoenix2, false, OldAddress, false)]
    public async Task EveryWayToTheOldAddressArrivesWhereItShould(MixEnum mix, bool isSignedIn, string way, bool leadsToThePage)
    {
        var cookies = new HttpClientHandler();
        cookies.CookieContainer.Add(new Uri(fixture.BaseUrl), new System.Net.Cookie(ShellModelFactory.MixCookieName, $"{mix}"));
        using var reader = new HttpClient(cookies) { BaseAddress = new Uri(fixture.BaseUrl) };
        if (isSignedIn) await reader.PostAsync("/Login/Dev", new FormUrlEncodedContent([new("userId", $"{_player}")]));

        var answer = await reader.GetAsync(way);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var arrived = answer.RequestMessage!.RequestUri!.PathAndQuery;
        Assert.Equal(leadsToThePage ? $"{Address}?options=open" : OldAddress, arrived);
    }

    [Fact]
    [Trait("Verifies", "SHEET-006")]
    [Trait("Verifies", "SHEET-007")]
    [Trait("Verifies", "SHEET-009")]
    [Trait("Verifies", "SHEET-013")]
    [Trait("Verifies", "SHEET-014")]
    [Trait("Verifies", "SHEET-015")]
    public async Task TheCopiedScriptWritesAFileThatBecomesTheNextSession()
    {
        await SeedANightAsync();
        var iolite = await fixture.Seed.SeedPhoenix2ChartAsync("Iolite Sky", 21, "Double");
        var kugutsu = await fixture.Seed.SeedPhoenix2ChartAsync("KUGUTSU", 25, "Single");
        fixture.PiuGame.MapPhoenix2BestScorePages();
        await _browser.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await _page.GotoAsync(OldAddress);
        await Options.GetByText("Import without your password").ClickAsync();
        await Options.GetByRole(AriaRole.Spinbutton, new LocatorGetByRoleOptions { Name = "To page" }).FillAsync("2");
        await Expect(Options.Locator("[data-copy]")).ToHaveAttributeAsync("data-copy", new Regex("const lastPage = 2;", RegexOptions.None, AMoment));
        await Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Copy the script" }).ClickAsync();
        var script = await _page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        var site = await _browser.NewPageAsync();
        await site.GotoAsync(fixture.PiuGame.Urls[0] + "/");
        var download = await site.RunAndWaitForDownloadAsync(() => site.EvaluateAsync(script));
        var file = Path.Combine(Path.GetTempPath(), $"piu-scores-{Guid.NewGuid():N}.csv");
        await download.SaveAsAsync(file);

        await Options.GetByText("A spreadsheet of scores", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
        await Options.Locator("input[type=file]").SetInputFilesAsync(file);
        await Expect(Options.Locator(".piu-notice b")).ToHaveTextAsync("2 scores read", InTime);
        await Expect(Options.Locator(".piu-notice p")).ToContainTextAsync("3 rows couldn’t be read.");
        Assert.Null(await RecordOfAsync(iolite));
        await Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Save scores" }).ClickAsync();
        await Expect(Options.Locator(".piu-notice b")).ToHaveTextAsync("2 scores saved from your file", InTime);
        var failures = await _page.RunAndWaitForDownloadAsync(() => Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Download Failures" }).ClickAsync());
        Assert.Equal("failedUploads.csv", failures.SuggestedFilename);
        File.Delete(file);

        Assert.Equal((995140, false), await RecordOfAsync(iolite));
        Assert.Equal((706197, true), await RecordOfAsync(kugutsu));
        await Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync();
        await Expect(Headline).ToHaveTextAsync("1 new pass", InTime);
        await Expect(_page.Locator("[data-sn-live] [data-sn-total]")).ToHaveTextAsync("4");
    }

    [Fact]
    [Trait("Verifies", "CHECK-002")]
    [Trait("Verifies", "CHECK-003")]
    [Trait("Verifies", "CHECK-014")]
    [Trait("Verifies", "CHECK-015")]
    [Trait("Verifies", "IMPHIST-003")]
    public async Task ACheckFindsWhatTheImportNeverReached()
    {
        await SeedANightAsync();
        await fixture.Seed.SeedPhoenix2ChartAsync("Fresh", 17, "Single");
        await fixture.Seed.SeedPhoenix2ChartAsync("Never reached", 20, "Double");
        var fresh = new PretendBest("Fresh", "Single", 17, 950_000, DateTimeOffset.UtcNow.AddMinutes(-5));
        PretendBestScores.On(fixture.PiuGame, [fresh]);
        var site = PretendPlayData.On(fixture.PiuGame, [fresh, new PretendBest("Never reached", "Double", 20, 960_000, DateTimeOffset.UtcNow.AddYears(-1))]).WaitingAt(20);
        await _page.GotoAsync(Address);
        await Bar.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import options" }).ClickAsync(new LocatorClickOptions { Timeout = OnceImported });
        await Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import and check" }).ClickAsync();

        await Login.Locator("[name=username]").FillAsync(PiuGameLoginFlow.Username);
        await Login.Locator("[name=password]").FillAsync(PiuGameLoginFlow.Password);
        await Login.Locator("[name=password]").PressAsync("Enter");
        await Expect(Login.Locator(".ask")).ToBeVisibleAsync();
        await Login.Locator(".go .piu-btn").ClickAsync();
        await Expect(Says).ToHaveTextAsync("Counting your scores level by level (2 of 2)", InTime);
        await Expect(Headline).ToHaveTextAsync("1 new pass");
        await Bar.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import options" }).ClickAsync();
        await Expect(Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import and check" })).ToBeDisabledAsync();
        site.GoOn();

        await Expect(Says).ToHaveTextAsync("Added 1 scores PIUGAME had that were missing here.", InTime);
        await Expect(Headline).ToHaveTextAsync("2 new passes");
        await Expect(Options.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import and check" })).ToBeEnabledAsync();
        await Expect(Options.GetByRole(AriaRole.Combobox)).ToBeVisibleAsync();
        Assert.True(await Options.Locator("selectedcontent").EvaluateAsync<bool>("shown => shown.scrollWidth <= shown.clientWidth"));
        await _page.ReloadAsync();
        await Expect(Says).ToHaveTextAsync(new Regex("^Last import ", RegexOptions.None, AMoment), InTime);
        await Bar.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Import options" }).ClickAsync();
        await Options.GetByText("Recent imports").ClickAsync();
        await Expect(Options.Locator(".piu-listrow .note")).ToHaveTextAsync(new Regex(@"^Import and check, Phoenix 2\. Finished in \d:\d\d$", RegexOptions.None, AMoment));
        await Expect(Options.Locator(".piu-listrow .end")).ToHaveTextAsync("2 scores");
    }

    private async Task SeedANightAsync()
    {
        var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, FirstNight.AddMinutes(30), 3);
        for (var play = 0; play < 3; play++)
            await fixture.Seed.SeedJudgedPlayAsync(MixEnum.Phoenix2, _player, await fixture.Seed.SeedPhoenix2ChartAsync($"Song {play}", 15 + play, play % 2 == 0 ? "Single" : "Double"), session, FirstNight.AddMinutes(play * 3), 960_000, "SuperbGame", new JudgementCounts(900, 20, 5, 1, 2, 400));
        await fixture.Seed.SeedMilestoneAsync(_player, session, FirstNight.AddMinutes(31), "PumbilityGain", 15_000, 15_010, mix: MixEnum.Phoenix2);
    }

    private async Task<(int Score, bool IsBroken)?> RecordOfAsync(Guid chart)
    {
        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var asks = connection.CreateCommand();
        asks.CommandText = "SELECT Score, IsBroken FROM [scores].[PhoenixRecord] WHERE ChartId = @chart AND MixId = @mix";
        asks.Parameters.AddWithValue("@chart", chart);
        asks.Parameters.AddWithValue("@mix", E2ESeedData.Phoenix2MixId);
        await using var reader = await asks.ExecuteReaderAsync();
        return await reader.ReadAsync() ? (reader.GetInt32(0), reader.GetBoolean(1)) : null;
    }
}
