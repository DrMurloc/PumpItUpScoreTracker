using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityMapTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Page = "/Communities";
    private const string Stranger = "<img src=x onerror=window.strangers=1>";
    private const string SecretTitle = "[S] ADVANCED LV.7";
    private const string SecretSong = "Curiosity Overdrive";
    private const int BetweenTwoSessions = 4_200;

    private const string IsLaid = "() => { const map = document.querySelector('.piu-lightmap'); return map?.dataset.laid !== undefined && !map.hasAttribute('data-flies'); }";

    private const string HowTheContentStands = "() => ['.cm-mineside', '.cm-stats', '.cm-world', '.cm-now', '.cm-when', '.cm-all'].map(part => Math.round(document.querySelector(part).getBoundingClientRect().top))";

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly DateTimeOffset ATitleWasEarned = Now.AddHours(-30);

    private readonly Dictionary<string, Guid> _players = [];
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    private ILocator Lede => _page.Locator("[data-cm-lede]");

    private ILocator Covers => _page.Locator("[data-cm-covers]");

    private ILocator Card => _page.Locator("[data-cm-card]:not([hidden])");

    private ILocator Tick => _page.Locator("[data-cm-tick]");

    private ILocator Level => _page.Locator(".piu-lightmap > .places:not([hidden])");

    private ILocator Of(string key) => _page.Locator($".piu-lightmap [data-of=\"{key}\"]:visible");

    private ILocator Community(string name) => _page.Locator(".piu-lightmap .row button", new PageLocatorOptions { HasText = name });

    private ILocator Ask => _page.Locator(".piu-askbar");

    private ILocator Small => _page.Locator(".cm-yours > li:first-child > .cm-mine");

    private ILocator Window => _page.Locator("#set-your-home");

    private ILocator Home(string name) => Window.Locator(".cm-lands button", new LocatorLocatorOptions { HasText = name });

    private ILocator Stat(string stat) => _page.Locator($".piu-statpicks [data-of={stat}]");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        var seed = fixture.Seed;
        var chart = await seed.SeedPhoenix2ChartAsync(SecretSong, 20, "Single");
        await seed.SeedToggleAsync(nameof(FeatureToggle.CommunityMap), nameof(FeatureState.Live));
        await seed.SeedToggleAsync(nameof(FeatureToggle.Leaderboards), nameof(FeatureState.Live));

        foreach (var name in new[] { "NIGHTJAR", "PlayerOne", "PlayerTwo", "PlayerThree", "PlayerFour", Stranger }) _players[name] = await seed.SeedUserAsync(name);
        _players["PlayerHidden"] = await seed.SeedUserAsync("PlayerHidden", isPublic: false);
        await LivesAsync("Peru", null, "NIGHTJAR", "PlayerFour");
        await LivesAsync("Spain", null, "PlayerOne", "PlayerHidden", Stranger);
        await LivesAsync("France", null, "PlayerTwo");
        await LivesAsync(Places.UnitedStates, "OR", "PlayerThree");
        await seed.SeedPlaceAsync("Latin America", In("NIGHTJAR", "PlayerFour"));
        await seed.SeedPlaceAsync("Europe", In("PlayerOne", "PlayerHidden", Stranger, "PlayerTwo"));
        await seed.SeedPlaceAsync("Oregon", In("PlayerThree"));
        await seed.SeedWorldAsync(In("NIGHTJAR", "PlayerOne", "PlayerTwo", "PlayerThree", "PlayerFour", Stranger));
        await seed.SeedCommunityAsync("Example Crew", "Public", _players["PlayerOne"], In("PlayerOne", "PlayerThree", "PlayerHidden"));
        await seed.SeedCommunityAsync(Stranger, "PublicWithCode", _players[Stranger], In(Stranger, "NIGHTJAR"));

        foreach (var name in _players.Keys) await seed.SeedSessionAsync(MixEnum.Phoenix2, _players[name], Now.AddDays(-60), 400);
        await PlaysAsync("PlayerOne", ATitleWasEarned, 21, 1, chart);
        await PlaysAsync("PlayerTwo", Now.AddHours(-31), 4);
        await PlaysAsync("PlayerThree", Now.AddHours(-32), 1);
        await PlaysAsync(Stranger, Now.AddHours(-33), 2);
        await PlaysAsync("PlayerHidden", Now.AddHours(-34), 7);
        await PlaysAsync("PlayerOne", Now.AddDays(-13), 9);

        await OpenABrowserAsync(1280, 820);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private Guid[] In(params string[] names) => names.Select(name => _players[name]).ToArray();

    private async Task LivesAsync(string country, string? state, params string[] names)
    {
        await fixture.Seed.SeedHomeAsync(country, state, In(names));
        await fixture.Seed.SeedPlaceAsync(country, In(names));
    }

    private async Task PlaysAsync(string name, DateTimeOffset at, int passes, int upscores = 0, Guid? chart = null)
    {
        var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _players[name], at, passes, upscores);
        if (chart is not { } id) return;
        await fixture.Seed.SeedMilestoneAsync(_players[name], session, at, "TitleCompleted", title: SecretTitle, mix: MixEnum.Phoenix2);
        await fixture.Seed.SeedWinAsync(MixEnum.Phoenix2, _players[name], session, at, new SignificantWin(WinKind.BigTitle, TitleName: SecretTitle));
        await fixture.Seed.SeedWinAsync(MixEnum.Phoenix2, _players[name], session, at, new SignificantWin(WinKind.TopPumbility, id, SecretSong, "S20", Rank: 3));
    }

    private async Task OpenABrowserAsync(int width, int height, bool isCalm = true)
    {
        if (_browser != null) await _browser.DisposeAsync();
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await _page.SetViewportSizeAsync(width, height);
        if (isCalm) await _page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await _page.AddInitScriptAsync("window.lines = []; window.WebSocket = class extends WebSocket { constructor(...given) { super(...given); lines.push(this); } };");
    }

    private async Task CutTheLineAsync()
    {
        await _page.RouteAsync("**/_blazor/**", route => route.AbortAsync());
        await _page.EvaluateAsync("() => lines.forEach(line => line.close())");
        await Expect(_page.Locator("#components-reconnect-modal")).ToHaveClassAsync(new Regex("components-reconnect-(show|failed)", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    private async Task SignInAsync(string name)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _players[name].ToString());
    }

    private async Task OpenAsync(string address = Page)
    {
        await _page.GotoAsync(address);
        await IsStillAsync();
    }

    private async Task IsStillAsync() => await _page.WaitForFunctionAsync(IsLaid, null, new PageWaitForFunctionOptions { Timeout = 60_000 });

    private async Task ComesFromNowhereAsync(string name)
    {
        await fixture.Seed.SeedCountriesAsync("France", "Peru", "Spain", Places.UnitedStates);
        _players[name] = await fixture.Seed.SeedUserAsync(name);
        await fixture.Seed.SeedCommunityAsync("Another Crew", "Public", _players[name]);
        await SignInAsync(name);
    }

    private Task IsAt(string address) => Expect(_page).ToHaveURLAsync(fixture.BaseUrl + address);

    private Task PickADayAsync(int ago) => _page.Locator(".piu-daybars .bars > i").Nth(27 - ago).ClickAsync(new LocatorClickOptions { Force = true });

    [Fact]
    [Trait("Verifies", "CMAP-001")]
    [Trait("Verifies", "CMAP-005")]
    public async Task AVisitorReadsCountsAndNeverWhichTitleOrChartOrAPrivateName()
    {
        await OpenAsync();

        await Expect(Lede).ToHaveTextAsync("0 played today, 5 in 7 days, in 3 countries.");
        await Expect(_page.Locator(".piu-askbar")).ToContainTextAsync("Every light is a player. Sign in to find yours.");
        await Expect(Tick).ToContainTextAsync("PlayerOne");
        await Expect(Tick.Locator("[data-cm-did]")).ToHaveTextAsync("21 new passes · 1 upscore");
        await Stat("Titles").ClickAsync();
        await Expect(Lede).ToHaveTextAsync("+1 title in 7 days, by 1 player.");
        await Expect(Tick.Locator("[data-cm-did]")).ToHaveTextAsync("+1 title");

        var page = await _page.ContentAsync();
        foreach (var secret in new[] { SecretTitle, SecretSong, "PlayerHidden", _players["PlayerHidden"].ToString() }) Assert.DoesNotContain(secret, page);
    }

    [Fact]
    [Trait("Verifies", "CMAP-011")]
    public async Task SomebodySignedInReadsTheBiggestThingASessionBrought()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();

        await Expect(Tick.Locator("[data-cm-did]")).ToContainTextAsync($"#3 PUMBILITY · {SecretSong}");
        await Expect(Tick.Locator(".when")).ToHaveTextAsync("1d ago, Spain");
        await Stat("Titles").ClickAsync();
        await Expect(Tick.Locator("[data-cm-did]")).ToHaveTextAsync(SecretTitle);
        await Expect(_page.Locator(".piu-lightmap > .face .piu-face")).ToHaveCountAsync(1);

        await Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Spain" }).ClickAsync();
        await Expect(Level).ToHaveAttributeAsync("data-level", "Europe");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Spain");
        await Expect(Tick).ToBeHiddenAsync();
        await Expect(Card.Locator("h2 a")).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "CMAP-003")]
    [Trait("Verifies", "CMAP-004")]
    public async Task ComingCloserTurnsThePageToThePlaceAndBackFromARankingReturnsThere()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await Expect(Covers).ToHaveTextAsync("Last 7 days");

        await Of("Europe").ClickAsync();
        await IsAt($"{Page}?place=Europe");
        await Expect(Lede).ToHaveTextAsync("0 played today, 4 in 7 days, in 2 countries.");
        await Expect(Covers).ToHaveTextAsync("Europe, last 7 days");
        await Expect(_page.Locator("[data-cm-rank]:visible")).ToHaveAttributeAsync("href", "/Community/Leaderboard?CommunityName=Europe");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Europe");
        await Expect(Card.Locator("[data-cm-shut]")).ToBeHiddenAsync();
        await Expect(Card).ToContainTextAsync("4 played in the last 7 days. The last 1d ago.");

        await IsStillAsync();
        await Of("Spain").ClickAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Spain");
        await Card.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Ranking of Spain" }).ClickAsync();
        await IsAt("/Community/Leaderboard?CommunityName=Spain");
        await _page.GoBackAsync();
        await IsStillAsync();
        await Expect(Level).ToHaveAttributeAsync("data-level", "Europe");
        await Expect(Covers).ToHaveTextAsync("Europe, last 7 days");

        await Of("France").ClickAsync();
        await _page.Keyboard.PressAsync("Escape");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Europe");
        await _page.Keyboard.PressAsync("Escape");
        await Expect(Card).ToHaveCountAsync(0);
        await IsAt(Page);
        await Expect(Lede).ToContainTextAsync("5 in 7 days, in 3 countries.");
    }

    [Fact]
    [Trait("Verifies", "CMAP-005")]
    [Trait("Verifies", "CMAP-006")]
    [Trait("Verifies", "CMAP-007")]
    [Trait("Verifies", "CMAP-013")]
    public async Task WithTheConnectionGoneTheStatsTheDaysComingCloserAndPickingGoOn()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await CutTheLineAsync();

        await Stat("Passes").ClickAsync();
        await Expect(Lede).ToHaveTextAsync("+35 passes in 7 days, by 5 players.");
        await Expect(Of("Europe").Locator("b")).ToHaveTextAsync("+34");
        await Of(Places.UnitedStates).ClickAsync();
        await Expect(Lede).ToHaveTextAsync("+1 pass in 7 days, by 1 player.");
        await Expect(Of("Oregon").Locator("b")).ToHaveTextAsync("+1");
        await _page.Locator(".piu-lightmap > .back").ClickAsync();

        await PickADayAsync(13);
        var day = new DateTime(DateOnly.FromDateTime(Now.UtcDateTime).AddDays(-13), TimeOnly.MinValue).ToString("dddd d MMMM", System.Globalization.CultureInfo.InvariantCulture);
        await Expect(Lede).ToHaveTextAsync($"+9 passes on {day}, by 1 player.");
        await Stat("Played").ClickAsync();
        await Expect(Of("Europe").Locator("b")).ToHaveTextAsync("1");
        await Community("Example Crew").ClickAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Example Crew");
        await Expect(Card.Locator("[data-cm-line]")).ToHaveTextAsync($"1 played on {day}.");
        await Expect(Of("Europe").Locator("b")).ToHaveTextAsync("1");
        await Expect(Of(Places.UnitedStates).Locator("b")).ToHaveTextAsync("1");
        await Expect(Card.Locator("[data-cm-homes] button")).ToHaveCountAsync(2);

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Back to now" }).ClickAsync();
        await Expect(Card.Locator("[data-cm-line]")).ToContainTextAsync("3 played in the last 7 days.");
        await Card.Locator("[data-cm-homes] button").First.ClickAsync();
        await Expect(Level).Not.ToHaveAttributeAsync("data-level", "");
    }

    [Fact]
    [Trait("Verifies", "CMAP-014")]
    public async Task UnfoldingAndFoldingAPhoneKeepsWhatIsOpen()
    {
        await OpenABrowserAsync(390, 844);
        await SignInAsync("NIGHTJAR");
        await OpenAsync($"{Page}?place=Europe");
        await Stat("Titles").ClickAsync();
        await PickADayAsync((Now.UtcDateTime.Date - ATitleWasEarned.UtcDateTime.Date).Days);
        await Of("Spain").ClickAsync();
        await _page.Locator(".cm-tools input").FillAsync("crew");
        await Expect(_page.Locator(".cm-row")).ToHaveCountAsync(1);
        await _page.Locator("[data-cm-make]").ClickAsync();
        var name = _page.Locator("#create-community input[type=text]");
        await name.FillAsync("Another Crew");
        await _page.EvaluateAsync("() => { window.isTheSamePage = true; }");
        var lede = await Lede.TextContentAsync();
        Assert.StartsWith("+1 title", lede);

        foreach (var (width, height) in new[] { (750, 740), (390, 844) })
        {
            await _page.SetViewportSizeAsync(width, height);
            await _page.WaitForFunctionAsync("() => { const map = document.querySelector('.piu-lightmap'); return map.querySelector('canvas').style.width === `${map.clientWidth}px`; }");

            await Expect(Level).ToHaveAttributeAsync("data-level", "Europe");
            await Expect(Lede).ToHaveTextAsync(lede!);
            await Expect(Card.Locator("h2")).ToHaveTextAsync("Spain");
            await Expect(Stat("Titles")).ToHaveAttributeAsync("aria-pressed", "true");
            await Expect(_page.Locator(".cm-tools input")).ToHaveValueAsync("crew");
            await Expect(_page.Locator(".cm-row")).ToHaveCountAsync(1);
            await Expect(name).ToBeVisibleAsync();
            await Expect(name).ToHaveValueAsync("Another Crew");
            Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
            Assert.True(await _page.EvaluateAsync<bool>("() => window.isTheSamePage"));
        }
    }

    [Fact]
    [Trait("Verifies", "CMAP-011")]
    public async Task TheLatestSessionsGoByAndStopForAMouseTheFocusAndWhoeverStopsThem()
    {
        await OpenABrowserAsync(1280, 820, isCalm: false);
        await OpenAsync();
        var name = Tick.Locator("[data-cm-name] .name");
        await Expect(name).ToHaveTextAsync("PlayerOne");
        await Expect(name).ToHaveTextAsync("PlayerTwo", new LocatorAssertionsToHaveTextOptions { Timeout = 15_000 });

        await Tick.HoverAsync();
        await StaysAsync();
        await _page.Mouse.MoveAsync(2, 2);
        await Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "The one before" }).FocusAsync();
        await StaysAsync();
        await Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Stop" }).ClickAsync();
        await Expect(Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Go on by itself" })).ToBeFocusedAsync();
        await _page.EvaluateAsync("() => document.activeElement.blur()");
        await _page.Mouse.MoveAsync(2, 2);
        await StaysAsync();

        async Task StaysAsync()
        {
            var was = await name.TextContentAsync();
            await _page.WaitForTimeoutAsync(BetweenTwoSessions + 500);
            await Expect(name).ToHaveTextAsync(was!);
        }
    }

    [Fact]
    [Trait("Verifies", "CMAP-011")]
    public async Task ForWhoeverAskedForLessMotionNothingGoesBy()
    {
        await OpenAsync();
        await Expect(Tick).ToContainTextAsync("PlayerOne");

        await _page.WaitForTimeoutAsync(BetweenTwoSessions + 500);

        await Expect(Tick).ToContainTextAsync("PlayerOne");
        await Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "The one before" }).ClickAsync();
        await Expect(Tick).ToContainTextAsync("PlayerTwo");
    }

    [Fact]
    [Trait("Verifies", "CMAP-008")]
    [Trait("Verifies", "CMAP-010")]
    public async Task JoiningAsAGuestAndLeavingAgainFromTheCard()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync($"{Page}?place=Europe");
        await PickADayAsync(3);
        await Of("Spain").ClickAsync();

        await Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Join as guest" }).ClickAsync();
        await Expect(_page.Locator(".piu-toast")).ToContainTextAsync("You’re a guest in Spain. Your light stays at home.");
        await Expect(_page.Locator(".cm-mine", new PageLocatorOptions { HasText = "Spain" })).ToContainTextAsync("Guest");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Spain");
        await Expect(Card).ToContainTextAsync("3 members, 1 guest");
        await Expect(Card).ToContainTextAsync("3 played in the last 7 days.");
        await Expect(Covers).ToHaveTextAsync("Europe, last 7 days");

        await Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Leave Spain" }).Or(Card.Locator("[data-ask]")).First.ClickAsync();
        await Expect(Card).ToContainTextAsync("Leave Spain?It’s open: you can join again whenever you like.");
        await _page.WaitForTimeoutAsync(500);
        await Card.Locator("[data-yes]").ClickAsync();
        await Expect(_page.Locator(".cm-mine", new PageLocatorOptions { HasText = "Spain" })).ToHaveCountAsync(0);
        await Expect(Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Join as guest" })).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "CMAP-015")]
    [Trait("Verifies", "CMAP-017")]
    public async Task APickedCountrySendsTheLightThereWithoutLoadingThePageAgain()
    {
        await OpenABrowserAsync(1280, 820, isCalm: false);
        await ComesFromNowhereAsync("PlayerNew");
        await OpenAsync();
        await Expect(Ask).ToContainTextAsync("You’re not on the map yet. Pick your country, and your light comes on.");
        await _page.EvaluateAsync("() => { window.isTheSamePage = true; window.flew = 0; new MutationObserver(() => { window.flew += document.querySelector('.piu-lightmap > .fly').hidden ? 0 : 1; }).observe(document.querySelector('.piu-lightmap > .fly'), { attributes: true, attributeFilter: ['hidden'] }); }");

        await _page.Locator(".piu-lightmap > .waiting").ClickAsync();
        await Window.Locator("input[type=search]").FillAsync("per");
        await Expect(Home("")).ToHaveCountAsync(1);
        await Home("Peru").ClickAsync();

        await Expect(_page.Locator(".piu-toast")).ToContainTextAsync("Peru is your country, and your light is on there.");
        await Expect(Level).ToHaveAttributeAsync("data-level", "Latin America");
        await Expect(Of("Peru")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Peru");
        await IsAt($"{Page}?place=Latin+America");
        await Expect(_page.Locator(".piu-askbar, .piu-lightmap > .waiting, dialog[open]")).ToHaveCountAsync(0);
        Assert.Equal((true, 1), (await _page.EvaluateAsync<bool>("() => window.isTheSamePage"), await _page.EvaluateAsync<int>("() => window.flew")));

        await OpenAsync();
        await Expect(_page.Locator(".piu-lightmap")).ToHaveAttributeAsync("data-you", "Peru");
        await Expect(_page.Locator(".cm-mine", new PageLocatorOptions { HasText = "Peru" })).ToHaveCountAsync(1);
        await Expect(Ask).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CMAP-015")]
    [Trait("Verifies", "CMAP-017")]
    public async Task FromACommunitysPageToTheUnitedStatesAndThenToTheState()
    {
        await ComesFromNowhereAsync("PlayerNew");
        await _page.GotoAsync("/Community/Leaderboard?CommunityName=Another+Crew");
        await Ask.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Set your country" }).ClickAsync();
        await IsStillAsync();
        await Expect(Window.Locator("h2")).ToHaveTextAsync("Set your country");
        await Expect(Window).ToBeVisibleAsync();
        await IsAt(Page);

        await Home(Places.UnitedStates).PressAsync("Enter");
        await Expect(Window.Locator("h2")).ToHaveTextAsync("Set your state");
        await Expect(Window.Locator("[data-cm-asking]")).ToBeFocusedAsync();
        await Expect(_page.Locator(".piu-lightmap:not([data-you])")).ToHaveCountAsync(1);
        await Home("Oregon").ClickAsync();

        await Expect(Level).ToHaveAttributeAsync("data-level", Places.UnitedStates);
        await Expect(Of("Oregon")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Oregon");
        await OpenAsync();
        await Expect(_page.Locator(".piu-lightmap")).ToHaveAttributeAsync("data-you", "Oregon");
        await Expect(Ask).ToHaveCountAsync(0);
        await Expect(Window).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CMAP-003")]
    public async Task TheAddressKeepsThePlaceAfterEachPickHoweverLateTheWindowSettles()
    {
        const int late = 1_000;
        var inside = $"{Page}?place=United+States+of+America";
        await _page.AddInitScriptAsync($"const soon = window.setTimeout; window.setTimeout = (does, ms, ...given) => soon(does, ms || (window.isSlow ? {late} : 0), ...given);");
        await ComesFromNowhereAsync("PlayerNew");
        await OpenAsync();
        await Ask.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Set your country" }).ClickAsync();
        await Expect(Window).ToBeVisibleAsync();
        await _page.EvaluateAsync("() => { window.isSlow = true; }");

        await Home(Places.UnitedStates).ClickAsync();
        await Window.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Not now" }).ClickAsync();
        await Expect(Of("not-set")).ToHaveAttributeAsync("aria-pressed", "true");
        await _page.WaitForTimeoutAsync(late * 2);
        await IsAt(inside);

        await _page.Locator(".piu-lightmap > .waiting").ClickAsync();
        await Home("Oregon").ClickAsync();
        await Expect(Of("Oregon")).ToHaveAttributeAsync("aria-pressed", "true");
        await _page.WaitForTimeoutAsync(late * 2);
        await IsAt(inside);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "CMAP-003")]
    public async Task AWindowThatClosesLeavesTheAddressOfThePlaceBehindIt(bool withBack)
    {
        var window = _page.Locator("dialog[open]");
        async Task OpensAndClosesOneAsync(bool isBack)
        {
            await _page.Locator("[data-cm-make]").ClickAsync();
            await Expect(window).ToBeVisibleAsync();
            if (isBack) await _page.EvaluateAsync("() => history.back()"); else await _page.Keyboard.PressAsync("Escape");
            await Expect(window).ToHaveCountAsync(0);
            await _page.WaitForTimeoutAsync(500);
        }

        await SignInAsync("PlayerOne");
        await OpenAsync();
        await OpensAndClosesOneAsync(false);
        await Of("Europe").ClickAsync();
        await IsAt($"{Page}?place=Europe");

        await OpensAndClosesOneAsync(withBack);

        await IsAt($"{Page}?place=Europe");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Europe");
    }

    [Fact]
    [Trait("Verifies", "CMAP-016")]
    public async Task NotNowOnAPhoneIsNotNowOnAComputerToo()
    {
        await OpenABrowserAsync(390, 844);
        await ComesFromNowhereAsync("PlayerNew");
        await OpenAsync();
        await Ask.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Not now" }).ClickAsync();
        await Expect(Small).ToContainTextAsync("Set your country");
        await Expect(Ask).ToHaveCountAsync(0);

        await OpenABrowserAsync(1280, 820);
        await SignInAsync("PlayerNew");
        await OpenAsync();
        await Expect(Small).ToContainTextAsync("Set your country");
        await Expect(Ask).ToHaveCountAsync(0);
        await Small.ClickAsync();
        await Expect(Window).ToBeVisibleAsync();
        await _page.GotoAsync("/Community/Leaderboard?CommunityName=Another+Crew");
        await Expect(_page.Locator("[data-cm-ready]")).ToHaveCountAsync(1);
        await Expect(Ask).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CMAP-017")]
    public async Task APickWithoutAConnectionSavesNothingAndSaysNothingElse()
    {
        await ComesFromNowhereAsync("PlayerNew");
        await OpenAsync();
        await Ask.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Set your country" }).ClickAsync();
        await CutTheLineAsync();

        await Home("Peru").ClickAsync();

        await Expect(Window).ToBeVisibleAsync();
        await Expect(Ask).ToContainTextAsync("You’re not on the map yet.");
        await Expect(_page.Locator(".piu-toast")).ToHaveCountAsync(0);
        await _page.UnrouteAsync("**/_blazor/**");
        await Expect(_page.Locator("#components-reconnect-modal")).ToHaveClassAsync("components-reconnect-hide");
        await Home("Peru").ClickAsync();
        await Expect(_page.Locator(".piu-lightmap")).ToHaveAttributeAsync("data-you", "Peru");
    }

    [Fact]
    [Trait("Verifies", "CMAP-018")]
    public async Task GoingPublicFromWorldsCardBringsThePlayerHomeAndIntoWorld()
    {
        await SignInAsync("PlayerHidden");
        await OpenAsync();
        await _page.Locator(".piu-lightmap .globe button").ClickAsync();
        await Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Join by going public" }).ClickAsync();
        var offer = _page.Locator("#go-public");
        await offer.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Stay private" }).ClickAsync();
        await Expect(offer).ToBeHiddenAsync();
        await Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Join by going public" }).ClickAsync();

        await offer.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Make Public" }).ClickAsync();

        await Expect(_page.Locator(".piu-toast")).ToContainTextAsync("Account made Public");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Spain");
        await Expect(_page.Locator("[data-cm-card] [commandfor=go-public]")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CMAP-012")]
    public async Task APlaceFoundInTheListIsShownOnTheMap()
    {
        await OpenAsync();
        await _page.Locator(".cm-tools input").FillAsync("oregon");

        await _page.Locator(".cm-onmap button").ClickAsync();

        await Expect(Level).ToHaveAttributeAsync("data-level", Places.UnitedStates);
        await Expect(Of("Oregon")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Oregon");
        await Expect(Card).ToContainTextAsync("Lit by PlayerThree, 1d ago, 1 session in 7 days.");
        await Card.Locator("[data-cm-shut]").ClickAsync();
        await Expect(Of("Oregon")).ToBeFocusedAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync("United States");
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-026")]
    public async Task TheStateOnTodaysAccountPageHasRoomForItsAccent()
    {
        await fixture.Seed.SeedCountriesAsync("Peru", Places.UnitedStates);
        await fixture.Seed.SeedCultureAsync(_players["PlayerThree"], "fr-FR");
        await OpenABrowserAsync(390, 844);
        await SignInAsync("PlayerThree");
        await _page.GotoAsync("/Account");
        var label = _page.Locator("label.mud-input-label", new PageLocatorOptions { HasTextRegex = new Regex("^État$", RegexOptions.None, TimeSpan.FromSeconds(1)) });

        var room = await label.EvaluateAsync<double>("""
            label => {
              const { fontWeight, fontSize, fontFamily, lineHeight } = getComputedStyle(label), pen = document.createElement('canvas').getContext('2d');
              pen.font = `${fontWeight} ${fontSize} ${fontFamily}`;
              const { fontBoundingBoxAscent: up, fontBoundingBoxDescent: down, actualBoundingBoxAscent: ink } = pen.measureText('É');
              return (parseFloat(lineHeight) - up - down) / 2 + up - ink;
            }
            """);

        Assert.True(room >= 1, $"The accent has {room} pixels over it");
    }

    [Fact]
    public async Task ACountryWhoseFirstPlayerMovedInAMomentAgoWaitsForItsNumbers()
    {
        var problems = new List<string>();
        _page.PageError += (_, problem) => problems.Add(problem);
        await fixture.Seed.SeedPlaceAsync("Mongolia", In("PlayerFour"));
        await fixture.Seed.SeedCommunityAsync("Another Crew", "Public", _players["PlayerTwo"], In("PlayerOne", "PlayerTwo", "PlayerThree"));
        await OpenAsync();
        await Expect(Tick.Locator("[data-cm-from]")).ToHaveTextAsync(", Spain");

        await fixture.Seed.SeedHomeAsync("Mongolia", null, In("PlayerOne"));
        await OpenAsync();
        await Expect(Tick).ToContainTextAsync("PlayerOne");
        await Expect(Tick.Locator("[data-cm-from]")).ToBeHiddenAsync();
        await Community("Another Crew").ClickAsync();

        await Expect(Card.Locator("h2")).ToHaveTextAsync("Another Crew");
        await Expect(Card.Locator("[data-cm-homes] button")).ToHaveCountAsync(2);
        await Expect(Tick).ToBeHiddenAsync();
        Assert.Empty(problems);
    }

    [Fact]
    public async Task NamesThatStrangersTypedAreOnlyWords()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync($"{Page}?place=Europe");
        for (var i = 0; i < 2; i++) await Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "The one before" }).ClickAsync();
        await Expect(Tick.Locator("[data-cm-name] .name")).ToHaveTextAsync(Stranger);

        await Community(Stranger).ClickAsync();

        await Expect(Card.Locator("[data-cm-line]")).ToContainTextAsync($"Lit by {Stranger}, 1d ago");
        await Expect(_page.Locator(".cm-row", new PageLocatorOptions { HasText = Stranger })).ToHaveCountAsync(1);
        await Expect(_page.Locator("img[src=x]")).ToHaveCountAsync(0);
        Assert.True(await _page.EvaluateAsync<bool>("() => window.strangers === undefined"));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(750, 740)]
    [InlineData(1280, 820)]
    public async Task ThePageStandsWhereItsSkeletonStood(int width, int height)
    {
        await OpenABrowserAsync(width, height);
        await SignInAsync("NIGHTJAR");
        await _page.AddInitScriptAsync($$"""
            window.stood = null; const where = {{HowTheContentStands}};
            new MutationObserver(() => { if (document.querySelector('[data-waits-for-the-map]')) window.stood = where(); }).observe(document, { childList: true, subtree: true });
            """);

        await OpenAsync();

        var stood = await _page.EvaluateAsync<int[]>("() => window.stood");
        var stands = await _page.EvaluateAsync<int[]>(HowTheContentStands);
        var rows = width < 960 ? stood.Zip(stands) : stood.Zip(stands).Where((_, i) => i != 3);
        Assert.All(rows, part => Assert.InRange(Math.Abs(part.First - part.Second), 0, 6));
    }
}
