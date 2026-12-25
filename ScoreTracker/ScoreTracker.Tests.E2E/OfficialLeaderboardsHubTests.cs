using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class OfficialLeaderboardsHubTests : IAsyncLifetime
{
    private static readonly DateTimeOffset SealedAt = DateTimeOffset.UtcNow.AddHours(-2);
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public OfficialLeaderboardsHubTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        var chartId = await _fixture.Seed.SeedPhoenixChartAsync("Wire Inferno", 26, "Double");
        await _fixture.Seed.SeedOfficialSnapshotAsync(chartId, "Wire Inferno D26", SealedAt);
        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-001")]
    public async Task ThisWeekRendersTheSeededWorldFirstFromTheSealedSnapshot()
    {
        await _page.GotoAsync("/OfficialLeaderboards");

        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(_page.GetByText("E2ECHAMP").First).ToBeVisibleAsync(timeout);
        await Expect(_page.GetByText("Wire Inferno").First).ToBeVisibleAsync();
        await Expect(_page.Locator("img[src*='plates/pg.png']")).ToHaveCountAsync(1);
        await Expect(_page.GetByText("Last Updated")).ToBeVisibleAsync();
        await Expect(_page.Locator(".olb-section-nav").GetByText("What It Takes"))
            .ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-001")]
    public async Task RankingsDeepLinkOpensTheMirroredBoardWithTheSeededPlayers()
    {
        await _page.GotoAsync("/OfficialLeaderboards/Rankings");

        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(_page.GetByText("1,040.25", new PageGetByTextOptions { Exact = false }))
            .ToBeVisibleAsync(timeout);
        await Expect(_page.GetByText("E2ECHAMP").First).ToBeVisibleAsync();
        await Expect(_page.GetByText("E2ERUNNER").First).ToBeVisibleAsync();
        var rows = _page.Locator(".olb-rank-card", new PageLocatorOptions { HasTextString = "E2E" });
        await Expect(rows).ToHaveCountAsync(2);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-015")]
    public async Task OnAPhoneTheLaddersTiersAreNamedClearOfEachOtherTheFirstAndTheLastAmongThem()
    {
        await _fixture.Seed.SeedRestOfOfficialRankingAsync(1_000);
        await _page.SetViewportSizeAsync(390, 844);

        await _page.GotoAsync("/OfficialLeaderboards/WhatItTakes");

        await Expect(_page.Locator(".apexcharts-xaxis-label").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        const string named = "[...document.querySelectorAll('.apexcharts-xaxis-label tspan')].filter(tier => tier.textContent)";
        Assert.Equal(new[] { "#1000", "#500", "#100", "#10", "#1" },
            await _page.EvaluateAsync<string[]>($"() => {named}.map(tier => tier.textContent)"));
        Assert.True(await _page.EvaluateAsync<bool>(
            $"() => {named}.map(tier => tier.getBoundingClientRect()).every((tier, i, all) => i === 0 || all[i - 1].right < tier.left)"));
    }
}
