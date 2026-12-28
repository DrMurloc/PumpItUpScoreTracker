using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Crew = "Example Crew";
    private const string Stranger = "<img src=x onerror=window.strangers=1>";
    private const string SecretTitle = "[S] ADVANCED LV.7";
    private const string SecretSong = "Curiosity Overdrive";
    private const int Others = 56;

    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private readonly Dictionary<string, Guid> _players = [];
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _chart;

    private ILocator Session => _page.Locator("[data-cm-session]");

    private ILocator Field => _page.Locator(".piu-facefield");

    private ILocator Rows => _page.Locator(".piu-board > .row:not(.pinned)");

    private ILocator Stat(string stat) => _page.Locator($".piu-statpicks [data-of={stat}]");

    private ILocator RowOf(string player) => Rows.Filter(new LocatorFilterOptions { Has = _page.Locator($".piu-player > .name:text-is('{player}')") });

    private ILocator Late => _page.Locator("[data-cm-feed] > .one");

    private ILocator Members => _page.Locator("[data-cm-member]:visible");

    private ILocator Tab(string name) => _page.Locator(".piu-tabs > a", new PageLocatorOptions { HasText = name });

    private ILocator MemberNamed(string player) => Members.Filter(new LocatorFilterOptions { Has = _page.Locator($".piu-player > .name:text-is('{player}')") });

    private ILocator Face(string player) => Field.Locator("li > button", new LocatorLocatorOptions { HasText = player });

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        var seed = fixture.Seed;
        _chart = await seed.SeedPhoenix2ChartAsync(SecretSong, 20, "Single");
        await seed.SeedToggleAsync(nameof(FeatureToggle.CommunityMap), nameof(FeatureState.Live));
        foreach (var (name, pumbility) in new[] { ("PlayerOne", 18_000), ("PlayerTwo", 17_500), (Stranger, 17_400), ("NIGHTJAR", 12_000) }) await RatedAsync(name, pumbility);
        await RatedAsync("PlayerHidden", 19_000, isPublic: false);
        var others = await seed.SeedUsersAsync(Enumerable.Range(1, Others).Select(i => $"Player{i:00}"));
        for (var i = 0; i < Others; i++) await seed.SeedRatingsAsync(MixEnum.Phoenix2, others[i], 16_000 - i * 10);
        await seed.SeedHomeAsync("Peru", null, In("NIGHTJAR"));
        await seed.SeedHomeAsync("Spain", null, In("PlayerOne", "PlayerTwo", "PlayerHidden"));
        await seed.SeedPlaceAsync("Spain", In("PlayerOne", "PlayerTwo", "PlayerHidden"));
        await seed.SeedCommunityAsync(Crew, "Public", _players["PlayerOne"], [.. In("PlayerOne", "PlayerTwo", "PlayerHidden", Stranger, "NIGHTJAR"), .. others]);
        await seed.SeedCommunityAsync("Private Crew", "Private", _players["PlayerOne"], In("PlayerOne"));

        foreach (var name in _players.Keys) await seed.SeedSessionAsync(MixEnum.Phoenix2, _players[name], Now.AddDays(-60), 400);
        await PlayedAsync("PlayerOne", Now.AddHours(-30), 21, 1, winsATitle: true);
        await PlayedAsync("PlayerTwo", Now.AddHours(-31), 4);
        await PlayedAsync(Stranger, Now.AddHours(-32), 2);
        await PlayedAsync("PlayerHidden", Now.AddHours(-29), 7, winsATitle: true);

        await OpenABrowserAsync(1280, 820);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private Guid[] In(params string[] names) => names.Select(name => _players[name]).ToArray();

    private async Task RatedAsync(string name, double pumbility, bool isPublic = true)
    {
        _players[name] = await fixture.Seed.SeedUserAsync(name, isPublic);
        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _players[name], pumbility);
    }

    private async Task PlayedAsync(string name, DateTimeOffset at, int passes, int upscores = 0, bool winsATitle = false)
    {
        var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _players[name], at, passes, upscores);
        if (!winsATitle) return;
        await fixture.Seed.SeedMilestoneAsync(_players[name], session, at, "TitleCompleted", title: SecretTitle, mix: MixEnum.Phoenix2);
        await fixture.Seed.SeedWinAsync(MixEnum.Phoenix2, _players[name], session, at, new SignificantWin(WinKind.BigTitle, TitleName: SecretTitle));
        await fixture.Seed.SeedWinAsync(MixEnum.Phoenix2, _players[name], session, at, new SignificantWin(WinKind.TopPumbility, _chart, SecretSong, "S20", Rank: 3, Score: 987_654));
    }

    private async Task OpenABrowserAsync(int width, int height)
    {
        if (_browser != null) await _browser.DisposeAsync();
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await _page.SetViewportSizeAsync(width, height);
        await _page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await _page.AddInitScriptAsync("window.lines = []; window.WebSocket = class extends WebSocket { constructor(...given) { super(...given); lines.push(this); } };");
    }

    private async Task SignInAsync(string name)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _players[name].ToString());
    }

    private async Task OpenAsync(string community = Crew)
    {
        await _page.GotoAsync($"/Community/Leaderboard?CommunityName={Uri.EscapeDataString(community)}");
        await Expect(Session).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
    }

    private async Task CutTheLineAsync()
    {
        await _page.RouteAsync("**/_blazor/**", route => route.AbortAsync());
        await _page.EvaluateAsync("() => lines.forEach(line => line.close())");
        await Expect(_page.Locator("#components-reconnect-modal")).ToHaveClassAsync(new Regex("components-reconnect-(show|failed)", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    private async Task StaysTheSamePageAsync(Func<Task> doing)
    {
        await _page.EvaluateAsync("() => { window.isTheSamePage = true; }");
        await doing();
        Assert.True(await _page.EvaluateAsync<bool>("() => window.isTheSamePage === true"));
    }

    [Fact]
    [Trait("Verifies", "CMTY-006")]
    [Trait("Verifies", "ACTIVITY-007")]
    [Trait("Verifies", "CBOARD-015")]
    public async Task AVisitorsPageHoldsNoPrivatePlayerAndNoTitleOrChart()
    {
        await OpenAsync();

        await Expect(_page.Locator(".cm-about > span").First).ToHaveTextAsync("61 members");
        await Expect(Session.Locator("[data-cm-name] .name")).ToHaveTextAsync("PlayerOne");
        await Expect(Session.Locator("[data-cm-gains]")).ToHaveTextAsync("21 new passes · 1 upscore");
        await Expect(RowOf("PlayerOne").Locator(".place")).ToHaveTextAsync("1");
        await Expect(Stat("Titles")).ToHaveTextAsync("+2 titles");
        await Stat("Titles").ClickAsync();
        await Expect(Face("PlayerOne")).ToHaveAttributeAsync("data-v", "1");
        await Expect(Face("PlayerTwo")).ToHaveAttributeAsync("data-v", "0");

        var page = await _page.ContentAsync();
        foreach (var secret in new[] { "PlayerHidden", _players["PlayerHidden"].ToString(), SecretTitle, SecretSong }) Assert.DoesNotContain(secret, page);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-015")]
    public async Task WithTheConnectionGoneTheStatsTheFacesAndTheSessionsGoOn()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await CutTheLineAsync();

        await Session.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "The one before" }).ClickAsync();
        await Expect(Session.Locator("[data-cm-name] .name")).ToHaveTextAsync("PlayerTwo");
        await Session.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "The one after" }).ClickAsync();
        await Expect(Session.Locator("[data-cm-name] .name")).ToHaveTextAsync("PlayerOne");
        await Expect(Session.Locator("[data-cm-wins] .piu-chartname .name")).ToHaveTextAsync(SecretSong);
        await Expect(Session.Locator("[data-cm-wins] .piu-score .n")).ToHaveTextAsync("987,654");
        await Expect(Session.Locator("[data-cm-wins] .said b")).ToHaveTextAsync(SecretTitle);
        await Expect(Face("PlayerOne")).ToHaveAttributeAsync("aria-current", "true");

        await Face("PlayerTwo").ClickAsync();
        await Expect(Session.Locator("[data-cm-gains]")).ToHaveTextAsync("4 new passes");
        await Stat("Titles").ClickAsync();
        await Expect(Session.Locator("[data-cm-name] .name")).ToHaveTextAsync("PlayerOne");
        await Expect(Session.Locator("[data-cm-wins] > li")).ToHaveCountAsync(1);
        await Expect(_page.Locator("[data-cm-aloud]")).ToContainTextAsync("the last by PlayerOne");
        await Face("PlayerTwo").ClickAsync();
        await Expect(Stat("Played")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Session.Locator("[data-cm-name] .name")).ToHaveTextAsync("PlayerTwo");
    }

    [Fact]
    [Trait("Verifies", "CBOARD-019")]
    public async Task TheLatestSessionsStandByDayAndAStatOrADayNarrowsThemWithTheConnectionGone()
    {
        for (var ago = 3; ago < 16; ago++) await PlayedAsync("PlayerTwo", Now.Date.AddDays(-ago).AddHours(12), ago);
        await OpenABrowserAsync(390, 844);
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await StaysTheSamePageAsync(async () =>
        {
            await Tab("Latest").ClickAsync();
            await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Community/Leaderboard?CommunityName=Example+Crew&Tab=Latest");
            await Expect(_page.Locator(".cm-board")).ToBeHiddenAsync();
            await CutTheLineAsync();

            await Expect(Late).ToHaveCountAsync(12);
            await Expect(Late.First.Locator(".piu-player > .name")).ToHaveTextAsync("PlayerOne");
            await Expect(Late.First.Locator("[data-cm-did]")).ToHaveTextAsync("21 new passes · 1 upscore");
            await Expect(Late.First.Locator(".cm-wins .piu-chartname .name")).ToHaveTextAsync(SecretSong);
            await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Show 4 more" }).ClickAsync();
            await Expect(Late).ToHaveCountAsync(16);
            await Expect(_page.Locator("[data-cm-later]")).ToBeHiddenAsync();

            await Stat("Titles").ClickAsync();
            await Expect(Late).ToHaveCountAsync(1);
            await Expect(Late.Locator(".said b")).ToHaveTextAsync(SecretTitle);
            await Expect(Late.Locator(".piu-chartname")).ToHaveCountAsync(0);
            await Stat("Titles").ClickAsync();

            var days = _page.Locator("[data-cm-days] input");
            await days.FocusAsync();
            for (var i = 0; i < 5; i++) await days.PressAsync("ArrowLeft");
            await Expect(Late).ToHaveCountAsync(1);
            await Expect(Late.Locator("[data-cm-did]")).ToHaveTextAsync("5 new passes");
            await Expect(Stat("Played")).ToHaveTextAsync("1 played");
            await Expect(Stat("Passes")).ToHaveTextAsync("+5 passes");
            await Expect(Session.Locator("[data-cm-gains]")).ToHaveTextAsync("5 new passes");
            await Stat("Titles").ClickAsync();
            await Expect(_page.Locator("[data-cm-feed]")).ToHaveTextAsync("No titles that day.");
            await Expect(Session).ToBeHiddenAsync();

            await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Back to now" }).ClickAsync();
            await Expect(Late).ToHaveCountAsync(1);
            await Expect(_page.Locator("[data-cm-covers]")).ToHaveTextAsync("Last 7 days");
        });
    }

    [Fact]
    [Trait("Verifies", "CBOARD-012")]
    public async Task ARowOpenedWhileTheConnectionIsGoneGetsItsTopChartsOnceItIsBack()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await CutTheLineAsync();
        await RowOf("PlayerOne").Locator(".open").ClickAsync();
        await Expect(RowOf("PlayerOne").Locator(".cm-open")).ToBeVisibleAsync();
        await Expect(RowOf("PlayerOne").Locator(".cm-open")).Not.ToContainTextAsync("Top charts");

        await StaysTheSamePageAsync(async () =>
        {
            await _page.UnrouteAsync("**/_blazor/**");
            await Expect(_page.Locator("#components-reconnect-modal.components-reconnect-hide")).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });

            await Expect(RowOf("PlayerOne").Locator(".cm-open")).ToContainTextAsync("Top charts");
            await Expect(RowOf("PlayerOne").Locator(".piu-empty")).ToHaveTextAsync("No scores in this mix yet");
        });
    }

    [Theory]
    [InlineData(".piu-pager > .no >> nth=1")]
    [InlineData(".row.pinned a.go")]
    [Trait("Verifies", "CBOARD-011")]
    public async Task WithTheConnectionGoneTheLinksToAPageOpenThatPage(string link)
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await CutTheLineAsync();

        await _page.Locator(link).ClickAsync();

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Community/Leaderboard?CommunityName=Example+Crew&Board=Combined&Page=2");
        await _page.UnrouteAsync("**/_blazor/**");
        await _page.ReloadAsync();
        await Expect(RowOf("NIGHTJAR")).ToHaveAttributeAsync("data-mark", "you", new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "CBOARD-011")]
    [Trait("Verifies", "CBOARD-012")]
    [Trait("Verifies", "CBOARD-013")]
    public async Task PagesTurnTheReadersPlaceIsFoundAndARowOpensWithoutLeavingThePage()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await StaysTheSamePageAsync(async () =>
        {
            await _page.Locator(".row.pinned a.go").ClickAsync();
            await Expect(RowOf("NIGHTJAR")).ToHaveAttributeAsync("data-mark", "you");
            await Expect(RowOf("NIGHTJAR").Locator(".place")).ToHaveTextAsync("61");
            await Expect(RowOf("NIGHTJAR").Locator(".open")).ToBeFocusedAsync();

            await _page.Locator(".piu-pager > .no").First.ClickAsync();
            await Expect(Rows).ToHaveCountAsync(50);

            await _page.Locator(".cm-boardbar label", new PageLocatorOptions { HasText = "Singles" }).ClickAsync();
            await Expect(_page.Locator("[data-cm-board=Singles]")).ToHaveCountAsync(1);
            await _page.Locator(".piu-pager > .no").Nth(1).ClickAsync();
            await Expect(Rows).ToHaveCountAsync(11);
            await Session.Locator("[data-cm-row]").ClickAsync();
            await Expect(_page.Locator("[data-cm-board=Combined]")).ToHaveCountAsync(1);
            await Expect(RowOf("PlayerOne").Locator(".open")).ToBeFocusedAsync();
            await Expect(RowOf("PlayerOne")).ToBeInViewportAsync();

            await RowOf("PlayerOne").Locator(".open").PressAsync("Enter");
            await Expect(RowOf("PlayerOne").Locator(".cm-open")).ToContainTextAsync("Top charts");
            await Expect(RowOf("PlayerOne").Locator(".piu-empty")).ToHaveTextAsync("No scores in this mix yet");
        });
    }

    [Fact]
    [Trait("Verifies", "CBOARD-010")]
    public async Task JoiningAsAGuestPutsThemOnTheBoardBesideThePrivatePlayers()
    {
        await SignInAsync("NIGHTJAR");
        await OpenAsync("Spain");
        await Expect(Rows).ToHaveCountAsync(2);

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Join as guest" }).ClickAsync();

        await Expect(_page.Locator(".piu-toast")).ToContainTextAsync("You’re a guest in Spain. Your light stays at home.");
        await Expect(Rows).ToHaveCountAsync(4);
        await Expect(RowOf("NIGHTJAR").Locator(".who > .piu-tag")).ToHaveTextAsync("Guest");
        await Expect(RowOf("PlayerHidden")).ToHaveCountAsync(1);
        await Expect(_page.Locator("[data-cm-guests] input")).ToBeCheckedAsync();
        await Expect(Field.Locator("li")).ToHaveCountAsync(3);
        await _page.ReloadAsync();
        await Expect(_page.Locator("[data-cm-guests] input")).Not.ToBeCheckedAsync(new LocatorAssertionsToBeCheckedOptions { Timeout = 60_000 });
        await Expect(Rows).ToHaveCountAsync(3);
    }

    [Fact]
    public async Task UnfoldingAndFoldingAPhoneKeepsTheBoardTheStatTheOpenRowAndTheGuests()
    {
        await fixture.Seed.SeedCommunityAsync("Peru", "Public", Guid.Empty, In("NIGHTJAR", "PlayerOne", "PlayerTwo"), isRegional: true);
        await OpenABrowserAsync(390, 844);
        await _page.GotoAsync("/Community/Leaderboard?CommunityName=Peru");
        await _page.Locator("[data-cm-guests] label, label[data-cm-guests]").First.ClickAsync(new LocatorClickOptions { Timeout = 60_000 });
        await Expect(Rows).ToHaveCountAsync(3);
        await _page.Locator(".cm-boardbar label", new PageLocatorOptions { HasText = "Singles" }).ClickAsync();
        await Expect(_page.Locator("[data-cm-board=Singles]")).ToHaveCountAsync(1);
        await RowOf("PlayerTwo").Locator(".open").ClickAsync();
        await StaysTheSamePageAsync(async () =>
        {
            foreach (var (width, height) in new[] { (750, 740), (390, 844) })
            {
                await _page.SetViewportSizeAsync(width, height);
                await Expect(_page.Locator("[data-cm-board=Singles]")).ToHaveCountAsync(1);
                await Expect(_page.Locator("[data-cm-guests] input")).ToBeCheckedAsync();
                await Expect(RowOf("PlayerTwo").Locator(".cm-open")).ToBeVisibleAsync();
                await Expect(RowOf("PlayerTwo").Locator(".cm-gem")).ToBeVisibleAsync();
                Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
            }
        });

        await OpenAsync();
        await Stat("Passes").ClickAsync();
        await _page.SetViewportSizeAsync(750, 740);
        await _page.WaitForFunctionAsync("() => { const field = document.querySelector('.piu-facefield'); return field.querySelector('canvas').style.width === `${field.clientWidth}px`; }");
        await Expect(Stat("Passes")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Session.Locator("[data-cm-did]")).ToHaveTextAsync("+21 passes");
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-001")]
    public async Task ASearchAnswersAtOnceAndFoldingAPhoneKeepsItTheTabAnOpenMenuAndAQuestion()
    {
        await fixture.Seed.SeedRoleAsync(Crew, _players["NIGHTJAR"], "Admin", CommunityPermission.ManageUsers);
        await OpenABrowserAsync(390, 844);
        await SignInAsync("NIGHTJAR");
        await OpenAsync();
        await StaysTheSamePageAsync(async () =>
        {
            await _page.Locator(".piu-pagehead .piu-btn", new PageLocatorOptions { HasText = "Manage" }).ClickAsync();
            await Expect(Members).ToHaveCountAsync(40);
            await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Community/Members?CommunityName=Example+Crew");
            await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Show 21 more" }).ClickAsync();
            await Expect(Members).ToHaveCountAsync(61);

            var find = _page.GetByRole(AriaRole.Searchbox, new PageGetByRoleOptions { Name = "Find a member" });
            Assert.Equal(1, await find.EvaluateAsync<int>("box => { box.value = 'playerTWO'; box.dispatchEvent(new Event('input', { bubbles: true })); return document.querySelectorAll('[data-cm-member]:not([hidden])').length; }"));
            await find.FillAsync("nobody");
            await Expect(_page.Locator("[data-cm-nobody]")).ToHaveTextAsync("Nobody by that name.");
            await find.FillAsync("playert");

            var menu = _page.Locator(".piu-menu:popover-open");
            await MemberNamed("PlayerTwo").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "What you can do with PlayerTwo" }).ClickAsync();
            foreach (var (width, height) in new[] { (750, 740), (390, 844) })
            {
                await _page.SetViewportSizeAsync(width, height);
                await Expect(Tab("Members")).ToHaveAttributeAsync("aria-current", "page");
                await Expect(find).ToHaveValueAsync("playert");
                await Expect(Members).ToHaveCountAsync(1);
                await Expect(menu).ToHaveTextAsync("Ban");
                Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
            }

            await menu.GetByRole(AriaRole.Menuitem, new LocatorGetByRoleOptions { Name = "Ban" }).ClickAsync();
            foreach (var (width, height) in new[] { (750, 740), (390, 844) })
            {
                await _page.SetViewportSizeAsync(width, height);
                await Expect(MemberNamed("PlayerTwo").Locator(".ask")).ToContainTextAsync("Ban PlayerTwo from Example Crew?");
            }

            await _page.WaitForTimeoutAsync(600);
            await MemberNamed("PlayerTwo").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel" }).ClickAsync();
            await CutTheLineAsync();
            await find.FillAsync("");
            await Expect(Members).ToHaveCountAsync(40);
            await Tab("Ranking").ClickAsync();
            await Expect(Rows).ToHaveCountAsync(50);
        });
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-005")]
    public async Task AMemberFoundWhileTheConnectionWasGoneGetsTheirMenuWithIt()
    {
        await fixture.Seed.SeedRoleAsync(Crew, _players["NIGHTJAR"], "Admin", CommunityPermission.ManageUsers);
        await SignInAsync("NIGHTJAR");
        await _page.GotoAsync("/Community/Members?CommunityName=Example%20Crew");
        await Expect(Members).ToHaveCountAsync(40, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await CutTheLineAsync();

        await _page.Locator("[data-cm-find] input").FillAsync("Player55");
        await Expect(Members).ToHaveCountAsync(1);
        await Expect(MemberNamed("Player55").Locator(".piu-iconbtn")).ToHaveCountAsync(0);

        await _page.UnrouteAsync("**/_blazor/**");
        await Expect(MemberNamed("Player55").Locator(".piu-iconbtn")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "MEMBERS-009")]
    [Trait("Verifies", "MEMBERS-017")]
    public async Task ABanIsAskedForInTheRowAndIsSavedAndSomebodyElseWhoComesTooLateReadsThatItDidNotWork()
    {
        await fixture.Seed.SeedRoleAsync(Crew, _players["NIGHTJAR"], "Admin", CommunityPermission.ManageUsers | CommunityPermission.PromoteAdmins);
        await SignInAsync("NIGHTJAR");
        var late = await _browser.NewPageAsync();
        foreach (var page in new[] { _page, late })
        {
            await page.GotoAsync("/Community/Members?communityName=Example%20Crew");
            await page.Locator("[data-cm-find] input").FillAsync("PlayerTwo", new LocatorFillOptions { Timeout = 60_000 });
        }

        await MemberNamed("PlayerTwo").Locator(".piu-iconbtn").ClickAsync();
        await _page.Locator(".piu-menu:popover-open [data-cm-act=Ban]").ClickAsync();
        await _page.WaitForTimeoutAsync(600);
        await MemberNamed("PlayerTwo").Locator("[data-yes]").ClickAsync();

        await Expect(MemberNamed("PlayerTwo").Locator(".piu-tag")).ToHaveTextAsync("Banned");
        await Tab("Ranking").ClickAsync();
        await Expect(RowOf("PlayerOne")).ToHaveCountAsync(1);
        await Expect(RowOf("PlayerTwo")).ToHaveCountAsync(0);

        var hers = late.Locator("[data-cm-member]").Filter(new LocatorFilterOptions { Has = late.Locator(".piu-player > .name:text-is('PlayerTwo')") });
        await hers.Locator(".piu-iconbtn").ClickAsync();
        await late.Locator(".piu-menu:popover-open [data-cm-act=Promote]").ClickAsync();
        await Expect(late.Locator(".piu-toast")).ToContainTextAsync("Could not promote this member.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("PlayerBanned")]
    [Trait("Verifies", "CMTY-006")]
    [Trait("Verifies", "MEMBERS-014")]
    public async Task NeitherThePageNorItsConnectionTellsAReaderWhatTheyMayNotKnow(string? reader)
    {
        var link = Guid.NewGuid();
        foreach (var name in new[] { "PlayerBanned", "PlayerGone" }) await RatedAsync(name, 11_000);
        await fixture.Seed.SeedCommunityAsync("Guarded Crew", "PublicWithCode", _players["PlayerOne"], In("PlayerOne", "PlayerTwo", "PlayerHidden", "PlayerBanned", "PlayerGone"));
        foreach (var name in new[] { "PlayerBanned", "PlayerGone" }) await fixture.Seed.SeedRoleAsync("Guarded Crew", _players[name], "Banned");
        await fixture.Seed.SeedInviteLinkAsync("Guarded Crew", link);
        if (reader != null) await SignInAsync(reader);
        var sent = new System.Text.StringBuilder();
        _page.WebSocket += (_, line) => line.FrameReceived += (_, frame) => sent.Append(System.Text.Encoding.UTF8.GetString(frame.Binary ?? System.Text.Encoding.UTF8.GetBytes(frame.Text ?? "")));

        await _page.GotoAsync("/Community/Members?CommunityName=Guarded%20Crew");
        await Expect(MemberNamed("PlayerTwo")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(Members).ToHaveCountAsync(2);

        Assert.Contains("PlayerTwo", sent.ToString());
        foreach (var all in new[] { sent.ToString(), await _page.ContentAsync() })
        foreach (var secret in new[] { "PlayerHidden", _players["PlayerHidden"].ToString(), "PlayerGone", link.ToString()[..8] })
            Assert.DoesNotContain(secret, all);
    }

    [Fact]
    public async Task APlaceWithHundredsWhoPlayedTodayIsNotEmptyOnAPhone()
    {
        var many = await fixture.Seed.SeedUsersAsync(Enumerable.Range(1, 450).Select(i => $"Brazilian{i:000}"));
        await fixture.Seed.SeedHomeAsync("Brazil", null, [.. many]);
        await fixture.Seed.SeedPlaceAsync("Brazil", many);
        foreach (var player in many) await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, player, Now.AddMinutes(-5), 3);
        await OpenABrowserAsync(390, 844);

        await OpenAsync("Brazil");

        await Expect(Field.Locator("li:visible")).ToHaveCountAsync(250);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-019")]
    public async Task WhatOnlyAPrivatePlayerDidIsSaidAsTheNumbersBesideItSayIt()
    {
        var hidden = _players["PlayerHidden"];
        DateTimeOffset lately = Now.Date.AddDays(-5).AddHours(12), before = Now.Date.AddDays(-10).AddHours(12);
        var folder = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, hidden, lately, 6);
        await fixture.Seed.SeedMilestoneAsync(hidden, folder, lately, "FolderPassLamp", detail: "S7", mix: MixEnum.Phoenix2);
        var rise = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, hidden, before, 2);
        await fixture.Seed.SeedMilestoneAsync(hidden, rise, before, "PumbilityGain", 18_960, 18_985, mix: MixEnum.Phoenix2);
        ILocator feed = _page.Locator("[data-cm-feed]"), days = _page.Locator("[data-cm-days] input");
        await OpenAsync();
        await Expect(Late).ToHaveCountAsync(3);

        await Stat("Folders").ClickAsync();
        await Expect(feed).ToHaveTextAsync("+1 folder cleared");
        await Stat("Folders").ClickAsync();
        await days.FocusAsync();
        for (var i = 0; i < 5; i++) await days.PressAsync("ArrowLeft");
        await Expect(feed).ToHaveTextAsync("1 played");
        await Expect(Stat("Played")).ToHaveTextAsync("1 played");
        await Stat("Folders").ClickAsync();
        await Expect(feed).ToHaveTextAsync("+1 folder cleared");
        await Stat("Titles").ClickAsync();
        await Expect(feed).ToHaveTextAsync("No titles that day.");

        for (var i = 0; i < 5; i++) await days.PressAsync("ArrowLeft");
        await Stat("Pumbility").ClickAsync();
        await Expect(feed).ToHaveTextAsync("+25 PUMBILITY");
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Back to now" }).ClickAsync();
        await Expect(feed).ToHaveTextAsync("No PUMBILITY");

        var page = await _page.ContentAsync();
        foreach (var secret in new[] { "PlayerHidden", hidden.ToString() }) Assert.DoesNotContain(secret, page);
    }

    [Theory]
    [InlineData(390, 844, "Latest")]
    [InlineData(1280, 820, "Ranking")]
    public async Task ALongNameDoesNotMakeThePageScrollSideways(int width, int height, string tab)
    {
        var name = string.Concat(Enumerable.Repeat("LONGNAME", 6))[..43];
        await RatedAsync(name, 11_000);
        await fixture.Seed.SeedCommunityAsync("Long Crew", "Public", _players["PlayerOne"], In("PlayerOne", name));
        await PlayedAsync(name, Now.AddHours(-1), 3);
        await OpenABrowserAsync(width, height);
        await OpenAsync("Long Crew");

        await Tab(tab).ClickAsync();

        await Expect(Late.First.Locator(".piu-player > .name")).ToHaveTextAsync(name);
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
    }

    [Theory]
    [InlineData("ko-KR", "이 시리즈에는 아직 점수가 없습니다")]
    [InlineData("it-IT", "Ancora nessun punteggio in questo Mix")]
    public async Task OnAPhoneTheNoteWrapsAndTheNameBesideItDoesNot(string culture, string note)
    {
        _players["KiwiIguana84"] = await fixture.Seed.SeedUserAsync("KiwiIguana84");
        await fixture.Seed.SeedCommunityAsync("Small Crew", "Public", _players["PlayerOne"], In("PlayerOne", "PlayerTwo", "KiwiIguana84"));
        await fixture.Seed.SeedCultureAsync(_players["NIGHTJAR"], culture);
        await OpenABrowserAsync(390, 844);
        await SignInAsync("NIGHTJAR");
        await OpenAsync("Small Crew");

        var line = Field.Locator("li > button", new LocatorLocatorOptions { HasText = "KiwiIguana84" });
        await Expect(line.Locator(".note")).ToHaveTextAsync(note);
        Assert.Equal(1, await line.Locator(".name > [translate]").EvaluateAsync<int>("name => { const words = document.createRange(); words.selectNodeContents(name); return words.getClientRects().length; }"));
        Assert.Equal(390, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
    }

    [Fact]
    public async Task NamesThatStrangersTypedAreOnlyWords()
    {
        await OpenAsync();

        await Face(Stranger).ClickAsync();

        await Expect(Session.Locator("[data-cm-name] .name")).ToHaveTextAsync(Stranger);
        await Expect(_page.Locator("img[src=x]")).ToHaveCountAsync(0);
        Assert.True(await _page.EvaluateAsync<bool>("() => window.strangers === undefined"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-001")]
    public async Task APrivateCommunityIsNotFoundByAnOutsiderAndTheWayBackLeadsToTheMap()
    {
        await SignInAsync("NIGHTJAR");
        await _page.GotoAsync("/Community/Leaderboard?CommunityName=Private%20Crew");
        await Expect(_page.Locator(".piu-gate h1")).ToHaveTextAsync("Community was not found.", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });

        await OpenAsync("Spain");
        await _page.Locator(".piu-pagehead .way a").First.ClickAsync();
        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Communities");
    }
}
