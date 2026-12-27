using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class AccountHardmodeAndRiseTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 20, 19, 0, 0, TimeSpan.Zero);

    private Relay _line = null!;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private ILocator Corner => _page.Locator(".ac-pane figcaption [role=status]");

    private ILocator Switch => _page.Locator(".ac-pane .piu-setting input[type=checkbox]");

    private ILocator Hardmodes => _page.Locator(".ac-miles [data-hard], .ac-session button.piu-earned > [data-kind=hard]");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedRatingsAsync(MixEnum.Phoenix2, _player, 17_738);
        _line = new Relay(new Uri(fixture.BaseUrl)) { EachWay = TimeSpan.FromMilliseconds(100) };
        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync($"{_line.Address}Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
        await _line.DisposeAsync();
    }

    private async Task ANightAsync(int plays)
    {
        var session = Guid.NewGuid();
        for (var at = 0; at < plays; at++)
        {
            var chart = await fixture.Seed.SeedPhoenix2ChartAsync($"Song {at}", 20 + at % 4, "Double");
            await fixture.Seed.SeedJournalRowAsync(_player, chart, Evening.AddMinutes(4 * at), 980_000 + at, "Talented Game", false, session, "officialImport", MixEnum.Phoenix2);
            if (at < 2) await fixture.Seed.SeedHighlightAsync(_player, chart, session, Evening.AddMinutes(4 * at), (int)HighlightFlags.HardmodeTop50, 20 + at % 4, hardmodeRank: at + 3, mix: MixEnum.Phoenix2);
        }

        await fixture.Seed.SeedMilestoneAsync(_player, session, Evening, nameof(MilestoneKind.PumbilityGain), 17_712, 17_738, mix: MixEnum.Phoenix2);
        await fixture.Seed.SeedMilestoneAsync(_player, session, Evening, nameof(MilestoneKind.HardmodePumbilityGain), 9_312, 9_480, detail: "48|1200", mix: MixEnum.Phoenix2);
        var onRise = await fixture.Seed.SeedRiseChartAsync("Later on RISE", 20, "Single");
        await fixture.Seed.SeedJournalRowAsync(_player, onRise, Evening.AddDays(3), 990_000, null, false, Guid.NewGuid(), "officialImport", MixEnum.Rise);
    }

    private async Task AFolderWithRiseSongsAsync()
    {
        foreach (var (song, channel) in new[] { ("Amor Fati", Channel.Original), ("Cleaner", Channel.Original), ("Skybound", Channel.RiseVol1), ("The Last Stand", Channel.RiseVol1) })
            await fixture.Seed.SeedSongChannelAsync(await fixture.Seed.SeedPhoenix2ChartAsync(song, 21, "Single"), MixIds.For(MixEnum.Phoenix2), channel.ToString());
    }

    private async Task<IReadOnlyList<string>> StatementsAsync(Func<IServiceProvider, Task> reads)
    {
        using var visit = fixture.Site.CreateScope();
        visit.ServiceProvider.GetRequiredService<ICurrentUserAccessor>().SetScopedUser(new User(_player, "NIGHTJAR", true, null, new Uri("https://e2e-files.invalid/avatar.png"), null));
        return await fixture.Statements.During(() => reads(visit.ServiceProvider));
    }

    private async Task<string?> SavedAsync(string setting)
    {
        using var visit = fixture.Site.CreateScope();
        return (await visit.ServiceProvider.GetRequiredService<IMediator>().Send(new GetUserUiSettingsQuery(_player))).TryGetValue(setting, out var value) ? value : null;
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-022")]
    [Trait("Verifies", "ACCOUNT-007")]
    [Trait("Verifies", "ACCOUNT-018")]
    [InlineData(3)]
    [InlineData(40)]
    public async Task HardmodeOpensWithElevenStatementsAtMostAndRiseSongsWithTwoHoweverLongTheNight(int plays)
    {
        await ANightAsync(plays);
        await AFolderWithRiseSongsAsync();
        await StatementsAsync(site => site.GetRequiredService<IMediator>().Send(new GetChartsQuery(MixEnum.Phoenix2)));
        SessionShown night = null!;
        RiseFolder? folder = null;

        var hardmode = await StatementsAsync(HardmodeAsync);
        var rise = await StatementsAsync(RiseAsync);
        var (hardmodeAgain, riseAgain) = (await StatementsAsync(HardmodeAsync), await StatementsAsync(RiseAsync));

        Assert.Equal((false, plays, 3), (night.IsExample, night.Session.Scores.Count, night.ScoresWith(true).Count));
        Assert.Equal((21, 2), (folder!.Level, folder.LeftOut));
        Assert.True((hardmode.Count, hardmodeAgain.Count, rise.Count, riseAgain.Count) == (11, 9, 2, 0), $"{hardmode.Count}, {hardmodeAgain.Count}, {rise.Count} and {riseAgain.Count} statements:{Environment.NewLine}{string.Join(Environment.NewLine, hardmodeAgain)}");

        async Task HardmodeAsync(IServiceProvider site) => night = await SessionShown.LatestAsync(_player, site.GetRequiredService<SessionBreakdownBuilder>(), site.GetRequiredService<IMediator>());

        async Task RiseAsync(IServiceProvider site) => folder = await RiseFolder.NearestAsync(_player, site.GetRequiredService<IMediator>());
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-007")]
    [Trait("Verifies", "ACCOUNT-023")]
    [Trait("Verifies", "HARDMODE-015")]
    public async Task OnASlowLineTheSwitchPressedTwiceInOneGoEndsWhereItWasAndOnceMorePutsHardmodeIn()
    {
        await ANightAsync(3);
        await _page.GotoAsync($"{_line.Address}Account?open=hardmode");
        await Expect(_page.Locator(".ac-session .piu-chartrow")).ToHaveCountAsync(3);
        await Expect(_page.Locator(".ac-miles .piu-tag")).ToHaveTextAsync("PUMBILITY 17,712 → 17,738");

        await Switch.EvaluateAsync("on => { on.click(); on.click(); }");
        await Expect(Corner).ToContainTextAsync("Saved");
        await Expect(Hardmodes).ToHaveCountAsync(0);
        await Expect(Switch).Not.ToBeCheckedAsync();
        await Expect(_page.Locator("[data-row=hardmode] .note")).ToHaveTextAsync("Not shown");
        Assert.Null(await SavedAsync(HardmodeOptIn.SettingKey));

        await Switch.EvaluateAsync("on => on.click()");
        await Expect(_page.Locator(".ac-miles [data-hard]")).ToHaveTextAsync("Hardmode 9,312 → 9,480, #48");
        await Expect(Hardmodes).ToHaveCountAsync(3);
        await Expect(_page.Locator("[data-row=hardmode] .note")).ToHaveTextAsync("Shown on your sessions, Discord cards and highlights");
        await Expect(Corner).ToContainTextAsync("Saved");
        Assert.Equal("true", await SavedAsync(HardmodeOptIn.SettingKey));
        await _page.GotoAsync($"{_line.Address}Player/{_player}/Sessions?session={Guid.Empty}");
        await Expect(_page.Locator(".hmd-card-tag").First).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-018")]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task OnASlowLineRiseTurnedOnAndTakenBackLeavesNoChoiceBehind()
    {
        await AFolderWithRiseSongsAsync();
        await _page.GotoAsync($"{_line.Address}Account?open=rise");
        var (tiles, line) = (_page.Locator(".ac-tiles .ac-rise"), _page.Locator(".ac-star"));
        await Expect(_page.Locator(".ac-pane figcaption b")).ToHaveTextAsync("Singles 21, on your tier list");
        await Expect(line).ToHaveTextAsync("* 2 R!SE Vol.1 charts aren't listed. They need a linked RISE account.");

        await Switch.EvaluateAsync("on => on.click()");
        await Expect(tiles).ToHaveCountAsync(2);
        await Expect(line).ToHaveCountAsync(0);
        await Corner.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Undo" }).ClickAsync();

        await Expect(tiles).ToHaveCountAsync(0);
        await Expect(line).ToHaveCountAsync(1);
        await Expect(Corner).ToHaveTextAsync("Put back");
        Assert.Null(await SavedAsync(RiseLink.SettingKey));
    }
}
