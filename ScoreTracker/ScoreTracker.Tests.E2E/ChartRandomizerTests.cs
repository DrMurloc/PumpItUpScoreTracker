using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ChartRandomizerTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Cards = ".rz-line > [data-card]";
    private const string Draw = ".rz-draw button";

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        foreach (var level in Enumerable.Range(14, 10))
        foreach (var song in new[] { "Alba", "Brisa", "Cielo", "Duna" })
        {
            await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level}", level, "Single");
            await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level} D", level, "Double");
        }

        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.Randomizer), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("PlayerOne");
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AReloadRightAfterThreeQuickPressesShowsAllThree()
    {
        await OpenAsync();

        for (var i = 0; i < 3; i++) await _page.Locator(".rz-more button").First.TapAsync();
        await Expect(_page.Locator(Cards)).ToHaveCountAsync(6);
        var dealt = await NamesAsync();
        await _page.ReloadAsync();
        await ReadyAsync();

        Assert.Equal(dealt, await NamesAsync());
        await Expect(_page.Locator(Draw)).ToHaveAttributeAsync("aria-label", new Regex("Draw 6$"));
    }

    private async Task OpenAsync()
    {
        _browser = await fixture.NewBrowserContextAsync(new BrowserNewContextOptions
        {
            BaseURL = fixture.BaseUrl, HasTouch = true, IsMobile = true, ViewportSize = new ViewportSize { Width = 390, Height = 844 }
        });
        await _browser.AddCookiesAsync([new Cookie { Name = ShellModelFactory.MixCookieName, Value = nameof(MixEnum.Phoenix2), Url = fixture.BaseUrl }, new Cookie { Name = ".AspNetCore.Culture", Value = "c=en-US|uic=en-US", Url = fixture.BaseUrl }]);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
        await _page.GotoAsync("/ChartRandomizer");
        await ReadyAsync();
    }

    private Task ReadyAsync() => Expect(_page.Locator("html[data-rz] .rz-line [data-card]").First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

    private async Task<string[]> NamesAsync() => await _page.EvaluateAsync<string[]>($"[...document.querySelectorAll('{Cards}')].map(card => card.querySelector('.called, .name').textContent.trim())");
}
