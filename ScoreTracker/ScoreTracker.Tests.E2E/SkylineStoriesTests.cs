using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SkylineStoriesTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int Sessions = 12;

    private static readonly DateTimeOffset FirstNight = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private readonly List<Guid> _sessions = [];
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Story => _page.Locator("dialog[data-sn-story]");

    private ILocator Title => Story.Locator("h2");

    private ILocator Body => Story.Locator(".body");

    private ILocator Better => _page.Locator("[data-sn-live] .sn-built > .piu-built").Filter(new LocatorFilterOptions { HasText = "1 better score" });

    private ILocator Pumbility => _page.Locator("[data-sn-live] [data-number=Pumbility]");

    private ILocator Towers => _page.Locator("[data-sn-live] .piu-skyline .tower");

    private ILocator ChartDialog => _page.Locator(".mud-dialog.chart-details-dialog");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync("Skyline", "Live");
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        var known = await fixture.Seed.SeedPhoenix2ChartAsync("Known", 20, "Double");
        for (var at = 0; at < Sessions; at++)
        {
            var night = FirstNight.AddDays(at * 2);
            var session = await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, night.AddMinutes(30), 2);
            foreach (var type in new[] { "Single", "Double" }) await PlayAsync(await fixture.Seed.SeedPhoenix2ChartAsync($"{type} {at}", 20, type), session, night, 960_000);
            if (at is 0 or Sessions - 1) await PlayAsync(known, session, night.AddMinutes(3), 960_000 + at * 1_000);
            await fixture.Seed.SeedMilestoneAsync(_player, session, night.AddMinutes(31), "PumbilityGain", 17_000 + at * 10, 17_010 + at * 10, mix: MixEnum.Phoenix2);
            _sessions.Add(session);
        }

        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_000 + Sessions * 10, singlesLevel: 1);
        _browser = await fixture.NewBrowserContextAsync(MixEnum.Phoenix2);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [Trait("Verifies", "BUILTON-012")]
    [InlineData(1280, 820, true)]
    [InlineData(750, 740, true)]
    [InlineData(390, 844, false)]
    public async Task AStoryOpensOnItsTitleAndEveryWayOutLeadsBackToTheCard(int wide, int high, bool isBeside)
    {
        await OpenAsync(wide, high);
        Func<Task>[] waysOut = [() => _page.GoBackAsync(), () => _page.Keyboard.PressAsync("Escape"), () => Story.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync()];

        foreach (var goOut in waysOut)
        {
            await Better.ClickAsync();
            await Expect(Title).ToHaveTextAsync("1 better score");
            await Expect(Title).ToBeFocusedAsync();
            var (down, box) = (await DownAsync(), await RestsAtAsync());
            Assert.Equal((isBeside, wide, high), (box.Left > 0, box.Right, box.Bottom));

            await goOut();

            await Expect(Story).ToBeHiddenAsync();
            await Expect(Better).ToBeFocusedAsync();
            Assert.Equal(down, await DownAsync());
            await Expect(_page.Locator("h1")).ToContainTextAsync("Session 12, ");
        }
    }

    [Fact]
    [Trait("Verifies", "BUILTON-012")]
    public async Task TheTowersAreOneStopForTheKeyboardAndAPullOverThemOpensNothing()
    {
        await OpenAsync(1280, 820);
        await Towers.First.FocusAsync();
        await _page.Keyboard.PressAsync("ArrowRight");
        await Expect(_page.Locator("[data-sn-live] .piu-skyline .tower[tabindex='0']")).ToHaveCountAsync(1);

        await _page.Keyboard.PressAsync("Enter");
        await Expect(Title).ToHaveTextAsync("Double 20");
        await _page.Keyboard.PressAsync("Escape");
        await Expect(Story).ToBeHiddenAsync();
        await Expect(Towers.Nth(1)).ToBeFocusedAsync();

        var (bars, tower) = ((await _page.Locator("[data-sn-live] .piu-strip .bars").BoundingBoxAsync())!, (await Towers.First.BoundingBoxAsync())!);
        await _page.Mouse.MoveAsync(bars.X + bars.Width - 5, bars.Y + bars.Height / 2);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(tower.X + tower.Width / 2, tower.Y + tower.Height - 10, new MouseMoveOptions { Steps = 6 });
        await _page.Mouse.UpAsync();

        await Expect(_page.Locator("h1")).Not.ToContainTextAsync("Session 12, ");
        await Expect(Story).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "BUILTON-016")]
    [Trait("Verifies", "SESSION-004")]
    [InlineData(1280, 820)]
    [InlineData(390, 844)]
    public async Task ASessionInAStoryIsShownFromTheTopAndBackLeadsToTheOneBefore(int wide, int high)
    {
        await OpenAsync(wide, high);
        await Better.ScrollIntoViewIfNeededAsync();
        await Pumbility.ClickAsync();
        await Story.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Session 3", Exact = true }).ClickAsync();

        await Expect(_page.Locator("h1")).ToContainTextAsync("Session 3, ");
        await Expect(Story).ToBeHiddenAsync();
        await Expect(_page).ToHaveURLAsync(new Regex($"session={_sessions[2]}$", RegexOptions.None, AMoment));
        await _page.WaitForFunctionAsync("() => scrollY === 0");

        await _page.GoBackAsync();
        await Expect(_page.Locator("h1")).ToContainTextAsync("Session 12, ");
    }

    [Theory]
    [Trait("Verifies", "BUILTON-016")]
    [Trait("Verifies", "SESSION-004")]
    [Trait("Verifies", "SESSION-005")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BackLeadsToTheSessionOfALinkThatNamedAnEarlierImportOfItsNightOrOneThatWasUndone(bool isUndone)
    {
        var night = FirstNight.AddDays((Sessions - 1) * 2);
        var linked = isUndone ? Guid.NewGuid() : await fixture.Seed.SeedSessionAsync(MixEnum.Phoenix2, _player, night.AddMinutes(10), 1);
        if (!isUndone) await PlayAsync(await fixture.Seed.SeedPhoenix2ChartAsync("Earlier", 20, "Single"), linked, night.AddMinutes(6), 960_000);
        await OpenAsync(1280, 820, $"?session={linked}");
        await Expect(_page.Locator("h1")).ToContainTextAsync("Session 12, ");

        await Pumbility.ClickAsync();
        await Story.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Session 3", Exact = true }).ClickAsync();
        await Expect(_page.Locator("h1")).ToContainTextAsync("Session 3, ");

        await _page.GoBackAsync();

        await Expect(_page.Locator("[data-sn-live] h1")).ToContainTextAsync("Session 12, ", new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveURLAsync(new Regex($"session={linked}$", RegexOptions.None, AMoment));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    [Trait("Verifies", "SESSION-018")]
    public async Task AChartOpensOverTheStoryAndClosingItLeadsBackToTheSamePlaceInIt()
    {
        await OpenAsync(390, 844);
        await Towers.First.ClickAsync();
        await Expect(Title).ToHaveTextAsync("Single 20");
        await RestsAtAsync();
        await Body.EvaluateAsync("body => { body.scrollTop = 60; }");

        await Story.Locator(".piu-chartrow .name").ClickAsync();
        await Expect(ChartDialog).ToContainTextAsync("Single 11");
        await Expect(Story).ToBeHiddenAsync();
        await ChartDialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Close" }).ClickAsync();

        await Expect(ChartDialog).ToHaveCountAsync(0);
        await Expect(Story).ToBeVisibleAsync();
        Assert.Equal(60, await Body.EvaluateAsync<int>("body => Math.round(body.scrollTop)"));
        await _page.Keyboard.PressAsync("Escape");
        await Expect(Towers.First).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "BUILTON-013")]
    public async Task OnAPhoneTheLineUnderAChartsNameGoesOnBelow()
    {
        await OpenAsync(390, 844);
        await Better.ClickAsync();

        var line = Story.Locator(".piu-chartrow .note");
        await Expect(line).ToHaveTextAsync("960,000 → 971,000, first passed on 1 Sep");
        Assert.True(await line.EvaluateAsync<bool>("line => line.scrollWidth <= line.clientWidth && line.offsetHeight > parseFloat(getComputedStyle(line).lineHeight) * 1.5"));
    }

    private async Task OpenAsync(int wide, int high, string link = "")
    {
        await _page.SetViewportSizeAsync(wide, high);
        await _page.GotoAsync($"/Player/{_player}/Sessions{link}");
        await Expect(Better).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("[data-sn-first]")).ToHaveCountAsync(0);
    }

    private Task<double> DownAsync() => _page.EvaluateAsync<double>("() => scrollY");

    private Task<Edges> RestsAtAsync() => Story.EvaluateAsync<Edges>("""
        async story => {
          await Promise.allSettled(story.getAnimations().map(move => move.finished));
          const { left, right, bottom } = story.getBoundingClientRect(); return { Left: Math.round(left), Right: Math.round(right), Bottom: Math.round(bottom) };
        }
        """);

    private Task PlayAsync(Guid chart, Guid session, DateTimeOffset at, int score) => fixture.Seed.SeedJournalRowAsync(_player, chart, at, score, "SuperbGame", false, sessionId: session, mix: MixEnum.Phoenix2);

    private sealed record Edges
    {
        public int Left { get; set; }

        public int Right { get; set; }

        public int Bottom { get; set; }
    }
}
