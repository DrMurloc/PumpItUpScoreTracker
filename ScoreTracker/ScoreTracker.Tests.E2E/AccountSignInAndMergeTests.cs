using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountSignInAndMergeTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Other = "2027-01-01";

    private static readonly TimeSpan Slow = TimeSpan.FromMilliseconds(100);

    private Relay _line = null!;
    private static readonly LocatorAssertionsToHaveTextOptions OncePiugameHasAnswered = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;
    private Guid _other;

    private ILocator Sheet => _page.Locator("#account-setting");

    private ILocator Heading => Sheet.Locator("> .head h2");

    private ILocator Said => Sheet.Locator(".ac-pane figcaption .said");

    private ILocator Cards => Sheet.Locator(".ac-acc");

    private ILocator Merge => Sheet.Locator(".ac-step [data-for-good]");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        _other = await fixture.Seed.SeedUserAsync(Other, false);
        foreach (var (player, mix, charts) in new[] { (_player, MixEnum.Phoenix, 2), (_other, MixEnum.Phoenix2, 3) })
            for (var at = 0; at < charts; at++)
                await SqlAsync($"INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, RecordedDate, Score, IsBroken, Source) VALUES (NEWID(), {player}, {await fixture.Seed.SeedChartOnAsync(mix, $"Song {mix} {at}", 20, "Single")}, {MixIds.For(mix)}, SYSDATETIMEOFFSET(), 950000, 0, {ScoreJournalEntry.OfficialImportSource})");
        foreach (var (player, way, id) in new[] { (_player, "Discord", "discord-1"), (_player, "Google", "google-1"), (_other, "PiuGame", $"mbid:{PiuGameLoginFlow.Username}"), (_other, "Facebook", "facebook-1") })
            await SqlAsync($"INSERT scores.ExternalLogin (LoginProvider, ExternalId, UserId) VALUES ({way}, {id}, {player})");

        _line = new Relay(new Uri(fixture.BaseUrl));
        _browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = _line.Address.ToString(), ViewportSize = new ViewportSize { Width = 1280, Height = 900 } });
        _browser.SetDefaultTimeout(30_000);
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        await _line.DisposeAsync();
    }

    private async Task SqlAsync(FormattableString sql)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        await database.Database.ExecuteSqlInterpolatedAsync(sql);
    }

    private async Task<string> WaysAsync(Guid player)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return string.Join(", ", await database.Database.SqlQuery<string>($"SELECT LoginProvider AS Value FROM scores.ExternalLogin WHERE UserId = {player} ORDER BY LoginProvider").ToArrayAsync());
    }

    private async Task<string> MergesAsync()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return string.Join(", ", await database.Database.SqlQuery<string>($"SELECT CASE SurvivorUserId WHEN {_player} THEN 'mine ' ELSE 'theirs ' END + State AS Value FROM scores.MergeRequest").ToArrayAsync());
    }

    private void Prove() => fixture.Site.GetRequiredService<AccountProofService>().RecordProof(_player, _other);

    private async Task SignInWithPiugameAsync(ILocator box, string password = PiuGameLoginFlow.Password)
    {
        await box.Locator("input[name=username]").FillAsync(PiuGameLoginFlow.Username);
        await box.Locator("input[name=password]").FillAsync(password);
        await box.Locator("[data-do=piugame]").ClickAsync();
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 900)]
    [Trait("Verifies", "SIGNMETH-007")]
    [Trait("Verifies", "SIGNMETH-008")]
    [Trait("Verifies", "SIGNMETH-009")]
    public async Task ThePiugameBoxStandsOverThePageForgetsThePasswordAndConnects(int width, int height)
    {
        await SqlAsync($"DELETE scores.ExternalLogin WHERE UserId = {_other}");
        fixture.PiuGame.Reset();
        fixture.PiuGame.MapPiuGameInvalidLogin();
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync("/Account?open=signin");
        _line.EachWay = Slow;
        var box = _page.Locator("#account-piugame");

        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await Expect(_page.Locator("#account-piugame:modal")).ToBeVisibleAsync();
        await SignInWithPiugameAsync(box, "wrong-horse");
        await Expect(box.Locator(".error")).ToHaveTextAsync("piugame.com didn’t take that username and password.", OncePiugameHasAnswered);
        await Expect(box.Locator("input[name=password]")).ToHaveValueAsync("");
        await Expect(box.Locator("input[name=username]")).ToHaveValueAsync(PiuGameLoginFlow.Username);
        await Expect(box.Locator("[data-do=piugame]")).ToBeDisabledAsync();

        fixture.PiuGame.Reset();
        fixture.PiuGame.MapPiuGameSite();
        await SignInWithPiugameAsync(box);
        await Expect(Said).ToHaveTextAsync("Sign-in method connected", OncePiugameHasAnswered);
        await Expect(box).ToBeHiddenAsync();
        await Expect(Heading).ToHaveTextAsync("Ways to sign in");
        await Expect(Sheet.Locator("[data-disconnect=PIUGAME]")).ToBeVisibleAsync();
        await Expect(box.Locator("input[name=password]")).ToHaveValueAsync("");
        Assert.DoesNotContain("horse", await _page.ContentAsync(), StringComparison.Ordinal);
        Assert.DoesNotContain("horse", _page.Url, StringComparison.Ordinal);
        Assert.StartsWith("Discord, Google, PiuGame", await WaysAsync(_player));
    }

    [Theory]
    [InlineData(390, 844, 750, 740)]
    [InlineData(390, 844, 844, 390)]
    [InlineData(750, 740, 390, 844)]
    [Trait("Verifies", "ACCOUNT-021")]
    [Trait("Verifies", "SIGNMETH-007")]
    public async Task APhoneTurnedWithThePiugameBoxOpenKeepsItAndEverythingTyped(int width, int height, int then, int thenHeight)
    {
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync("/Account?open=signin");
        _line.EachWay = Slow;
        var (box, isNarrow) = (_page.Locator("#account-piugame"), then < 700);
        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await box.Locator("input[name=username]").FillAsync("nightjar");
        await box.Locator("input[name=password]").FillAsync("horse");

        await _page.SetViewportSizeAsync(then, thenHeight);

        await box.Locator("input[name=username]").ClickAsync();
        await Expect(_page.Locator("#account-piugame:modal")).ToBeInViewportAsync();
        await Expect(box.Locator("input[name=username]")).ToHaveValueAsync("nightjar");
        await Expect(box.Locator("input[name=password]")).ToHaveValueAsync("horse");
        await box.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel" }).ClickAsync();
        await Expect(box).ToBeHiddenAsync();
        await Expect(_page.Locator("#account-setting:modal")).ToHaveCountAsync(isNarrow ? 1 : 0);
        await Expect(Heading).ToBeInViewportAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/Account\\?open=signin$", RegexOptions.None, TimeSpan.FromSeconds(1)));

        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await box.Locator("input[name=username]").ClickAsync();
        await Expect(box.Locator("input[name=username]")).ToHaveValueAsync("");
        await Expect(box.Locator("input[name=password]")).ToHaveValueAsync("");
        await _page.Keyboard.PressAsync("Escape");
        await Expect(box).ToBeHiddenAsync();
        if (!isNarrow) return;
        await Sheet.GetByLabel("Close").First.ClickAsync();
        await Expect(Sheet).ToBeHiddenAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/Account$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Fact]
    [Trait("Verifies", "PAGE-006")]
    public async Task ALostLineIsSaidOnTopOfTheOpenSheetAndItsButtonCanBePressed()
    {
        var card = _page.Locator("#components-reconnect-modal");
        var asItWas = "body > #components-reconnect-modal:not([popover]) + #blazor-error-ui";
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/Account?open=signin");
        await Sheet.Locator("[data-connect=PIUGAME]").WaitForAsync();
        await Expect(_page.Locator(asItWas)).ToHaveCountAsync(1);

        _line.Cut();
        await Expect(_page.Locator("#account-setting:modal > #components-reconnect-modal")).ToContainTextAsync("Reconnecting…");
        await card.GetByText("Reconnecting…").ClickAsync();
        await Expect(card).ToBeInViewportAsync();
        await Expect(Sheet.GetByLabel("Close").First).ToBeInViewportAsync();
        await Sheet.GetByLabel("Close").First.ClickAsync();
        await Expect(_page.Locator(asItWas)).ToHaveCountAsync(1);
        await Expect(card).ToBeVisibleAsync();
        _line.Restore();
        await Expect(card).ToBeHiddenAsync();

        await _page.Locator("[data-row=signin] .title").ClickAsync();
        await Sheet.Locator("[data-connect=PIUGAME]").ClickAsync();
        await _page.EvaluateAsync("() => { Blazor.reconnect = async () => { document.title = 'pressed'; return true; }; document.getElementById('components-reconnect-modal').className = 'components-reconnect-failed'; }");
        await Expect(_page.Locator("#account-piugame:modal > #components-reconnect-modal")).ToBeVisibleAsync();
        await card.GetByText("Try again").ClickAsync();
        await Expect(_page).ToHaveTitleAsync("pressed");
        await _page.EvaluateAsync("() => { document.getElementById('components-reconnect-modal').className = ''; }");
        await Expect(_page.Locator(asItWas)).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-010")]
    [Trait("Verifies", "SIGNMETH-011")]
    public async Task TwoTabsOnASlowLineThatEachDisconnectAnotherWayLeaveOneAndBothSaySo()
    {
        var second = await _browser.NewPageAsync();
        foreach (var (tab, way) in new[] { (_page, "Discord"), (second, "Google") })
        {
            await tab.GotoAsync("/Account?open=signin");
            await tab.Locator($"[data-disconnect={way}] [data-ask]").ClickAsync();
            await Expect(tab.Locator($"[data-disconnect={way}] [data-yes]")).ToBeVisibleAsync();
        }

        await Task.Delay(500);
        _line.EachWay = Slow;
        await Task.WhenAll(_page.Locator("[data-disconnect=Discord] [data-yes]").ClickAsync(), second.Locator("[data-disconnect=Google] [data-yes]").ClickAsync());

        await Expect(_page.Locator(".ac-pane .said")).ToBeVisibleAsync();
        await Expect(second.Locator(".ac-pane .said")).ToBeVisibleAsync();
        var left = await WaysAsync(_player);
        Assert.True(left is "Discord" or "Google", left);
        var (refused, done) = left == "Discord" ? (_page, second) : (second, _page);
        await Expect(refused.Locator(".ac-pane .said")).ToHaveTextAsync("Nothing changed");
        await Expect(done.Locator(".ac-pane .said")).ToHaveTextAsync("Sign-in method disconnected");
        foreach (var tab in new[] { _page, second })
        {
            await Expect(tab.Locator($"[data-way-row={left}] .act")).ToHaveTextAsync("Your only way in, so it can’t be disconnected");
            await Expect(tab.Locator("[data-row=signin] .note")).ToHaveTextAsync($"{left} is your only way in");
        }
    }

    [Fact]
    [Trait("Verifies", "MERGE-004")]
    [Trait("Verifies", "MERGE-006")]
    public async Task NothingOfAPrivateAccountIsSentBeforeItIsProvedAndItLeavesThePageWithTheProof()
    {
        var received = new MemoryStream();
        _page.WebSocket += (_, socket) => socket.FrameReceived += (_, frame) =>
        {
            lock (received) received.Write(frame.Binary ?? Encoding.UTF8.GetBytes(frame.Text ?? ""));
        };
        await _page.GotoAsync($"/Account/Merge?with={_other}");
        await Expect(Sheet.Locator(".ac-prove .piu-btn")).ToHaveCountAsync(4);
        await Expect(Cards.Nth(1)).ToHaveTextAsync("Your other account");
        lock (received) Assert.DoesNotContain(Other, Encoding.UTF8.GetString(received.ToArray()), StringComparison.Ordinal);

        await Sheet.GetByText("Sign in with PIUGAME").First.ClickAsync();
        await SignInWithPiugameAsync(_page.Locator("#account-proof"));

        await Expect(Cards.Nth(1).Locator("header b")).ToHaveTextAsync(Other, OncePiugameHasAnswered);
        await Expect(Cards.Nth(1).Locator("dl > div").First).ToHaveTextAsync("Phoenix 23");
        await Expect(Cards.Nth(1).Locator(".piu-tag")).ToHaveTextAsync("Most history");
        await Expect(_page.Locator("#account-proof")).ToBeHiddenAsync();

        fixture.Site.GetRequiredService<IMemoryCache>().Remove($"{nameof(AccountProofService)}_{_player}_{_other}");
        await Expect(Cards.Nth(1)).ToHaveTextAsync("Your other account", new LocatorAssertionsToHaveTextOptions { Timeout = 20_000 });
        Assert.DoesNotContain(Other, await Sheet.InnerHTMLAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 900)]
    [Trait("Verifies", "MERGE-008")]
    [Trait("Verifies", "MERGE-011")]
    [Trait("Verifies", "MERGE-012")]
    public async Task KeepingTheOtherAccountSignsOutAndTheSignInPageSaysWhichOneOnce(int width, int height)
    {
        Prove();
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync($"/Account/Merge?with={_other}");
        await Cards.Nth(1).GetByText("Keep this account").ClickAsync();
        await Expect(Cards.Nth(0)).ToContainTextAsync("This account will be deleted");
        await Expect(Heading).ToBeFocusedAsync();
        await Sheet.GetByLabel("Type NIGHTJAR to confirm").FillAsync("nightjar");
        await Expect(Merge).ToBeEnabledAsync();
        _line.EachWay = Slow;

        await Merge.DblClickAsync();

        await Expect(_page).ToHaveURLAsync($"{_line.Address}Login");
        var line = _page.Locator(".signin .kept");
        await Expect(line).ToContainTextAsync("Accounts merged");
        await Expect(line).ToContainTextAsync($"You kept {Other}. Sign in again to go on with it: every way you had opens it now.");
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
        Assert.Equal(("theirs Active", "", "Discord, Facebook, Google, PiuGame"), (await MergesAsync(), await WaysAsync(_player), await WaysAsync(_other)));

        await _page.ReloadAsync();
        await Expect(_page.Locator(".signin h2")).ToBeVisibleAsync();
        await Expect(line).ToHaveCountAsync(0);
        await _page.GotoAsync("/Account");
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Login");
    }

    [Theory]
    [Trait("Verifies", "MERGE-012")]
    [InlineData("/Logout/Merged")]
    [InlineData("/Logout?AccountKept=Somebody")]
    public async Task WhoDidNotMergeReadsNothingOfItWhateverTheAddressSays(string wayOut)
    {
        await _page.GotoAsync(wayOut);
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Login");
        await _page.GotoAsync("/Login?AccountKept=Somebody&kept=Somebody");

        await Expect(_page.Locator(".signin h2")).ToBeVisibleAsync();
        await Expect(_page.Locator(".kept")).ToHaveCountAsync(0);
        await Expect(_page.Locator("main")).Not.ToContainTextAsync("Somebody");
        Assert.DoesNotContain((await _page.APIRequest.GetAsync("/Login")).HeadersArray, header => header.Value.Contains("TempData", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 900)]
    [Trait("Verifies", "MERGE-003")]
    [Trait("Verifies", "MERGE-012")]
    [Trait("Verifies", "MERGE-014")]
    [Trait("Verifies", "MERGE-015")]
    public async Task KeepingThisAccountOnASlowLineMergesOnceStandsOnTopAndCanBeUndone(int width, int height)
    {
        Prove();
        await _page.SetViewportSizeAsync(width, height);
        await _page.GotoAsync($"/Account?linkResult=Conflict&mergeWith={_other}");
        var invitation = _page.Locator(width < 700 ? "#account-setting:modal .ac-pane > .piu-notice" : ".ac-notices .piu-notice").Filter(new LocatorFilterOptions { HasText = "This sign-in method belongs to another account" });
        await invitation.GetByText("Review and merge").ClickAsync();
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Account/Merge?with={_other}");
        await Cards.Nth(0).GetByText("Keep this account").ClickAsync();
        await Sheet.GetByLabel($"Type {Other} to confirm").FillAsync(Other);
        await Expect(Merge).ToBeEnabledAsync();
        _line.EachWay = Slow;

        await Merge.DblClickAsync();

        await Expect(Heading).ToHaveTextAsync("Your merge");
        await Expect(Said).ToHaveTextAsync("Accounts merged");
        await Expect(Heading).ToBeFocusedAsync();
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Account?open=merged");
        Assert.Equal(("mine Active", "Discord, Facebook, Google, PiuGame", ""), (await MergesAsync(), await WaysAsync(_player), await WaysAsync(_other)));

        await _page.GotoAsync("/Account");
        await Expect(_page.Locator(".ac-notices .piu-notice")).ToContainTextAsync($"Until then {Other} can be brought back.");
        if (width > 700) await Expect(Sheet.Locator(".ac-window")).ToBeVisibleAsync();
        await _page.Locator(".ac-notices").GetByText("Undo Merge").ClickAsync();
        await Expect(Heading).ToHaveTextAsync("Your merge");
        await Expect(Heading).ToBeFocusedAsync();
        await Expect(Sheet.Locator(".ac-ask li").First).ToHaveTextAsync($"Facebook and PIUGAME open {Other} again, and no longer this account.");
        await Expect(Sheet.Locator(".ac-ask li").Nth(1)).ToHaveTextAsync($"{Other} is back as it was: 3 scores, its game tag, and public if it was.");
        await Task.Delay(500);

        await Sheet.Locator(".ac-ask [data-for-good]").DblClickAsync();

        await Expect(Said).ToHaveTextAsync("Merge undone");
        await Expect(Heading).ToHaveTextAsync("Merge another account");
        Assert.Equal(("mine Undone", "Discord, Google", "Facebook, PiuGame"), (await MergesAsync(), await WaysAsync(_player), await WaysAsync(_other)));
    }

    [Fact]
    [Trait("Verifies", "MERGE-009")]
    [Trait("Verifies", "MERGE-012")]
    public async Task AMergeStartedFromSetupComesBackThereAndASecondTabMergesNothing()
    {
        Prove();
        var second = await _browser.NewPageAsync();
        foreach (var tab in new[] { _page, second })
        {
            await tab.GotoAsync($"/Account/Merge?with={_other}&returnUrl=%2FSetup%3Ffrom%3DDiscord");
            await tab.Locator(".ac-acc").Nth(tab == _page ? 0 : 1).GetByText("Keep this account").ClickAsync();
            await tab.Locator(".ac-step .piu-field input").FillAsync(tab == _page ? Other : "NIGHTJAR");
            await Expect(tab.Locator(".ac-step [data-for-good]")).ToBeEnabledAsync();
        }

        await Merge.ClickAsync();
        await Expect(_page).ToHaveURLAsync($"{_line.Address}Setup?from=Discord");
        await second.Locator(".ac-step [data-for-good]").ClickAsync();

        await Expect(second.Locator(".ac-pane .piu-notice")).ToContainTextAsync("These two can’t be merged yet");
        await Expect(second.Locator(".ac-pane .piu-notice")).ToContainTextAsync("Nothing has changed on either account.");
        Assert.Equal("mine Active", await MergesAsync());
    }
}
