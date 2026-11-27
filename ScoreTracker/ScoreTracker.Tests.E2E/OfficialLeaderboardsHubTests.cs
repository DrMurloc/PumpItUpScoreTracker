using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

/// <summary>
///     The Official Leaderboards section end to end: a sealed snapshot in real SQL renders
///     through the real Kestrel app — the weekly world-first on the This Week front page,
///     and the computed rankings on their own routed page. The sweep that produces
///     snapshots is pinned by unit and integration tests; this covers the whole stack.
/// </summary>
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
        _browser = await _fixture.NewBrowserContextAsync();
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
        // The world-first row: the band as art, the chart's song, and the champion's tag.
        // A perfect game reads as its plate picture — asserted by src, since the art itself
        // is served from a CDN this suite never reaches.
        await Expect(_page.GetByText("E2ECHAMP").First).ToBeVisibleAsync(timeout);
        await Expect(_page.GetByText("Wire Inferno").First).ToBeVisibleAsync();
        await Expect(_page.Locator("img[src*='plates/pg.png']")).ToHaveCountAsync(1);
        // The subtitle reads the sealed run's timestamp, not a stored value.
        await Expect(_page.GetByText("Last Updated")).ToBeVisibleAsync();
        // The section nav links every page in the group. Scoped to the page's nav —
        // the shell mega-menu also carries these labels, hidden until hover.
        await Expect(_page.Locator(".olb-section-nav").GetByText("What It Takes"))
            .ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-001")]
    public async Task RankingsDeepLinkOpensTheMirroredBoardWithTheSeededPlayers()
    {
        await _page.GotoAsync("/OfficialLeaderboards/Rankings");

        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        // The rankings are the mirrored PUMBILITY board, so the seeded values render as
        // official ones (two decimals) and in the board's own order. A snapshot without
        // that board ranks nobody rather than computing a stand-in.
        await Expect(_page.GetByText("1,040.25", new PageGetByTextOptions { Exact = false }))
            .ToBeVisibleAsync(timeout);
        await Expect(_page.GetByText("E2ECHAMP").First).ToBeVisibleAsync();
        await Expect(_page.GetByText("E2ERUNNER").First).ToBeVisibleAsync();
        // The board is compact rows, not a table: the rankings board is the leaderboard
        // golden standard (UX rule 5), so a row is .olb-rank-card and never a <tr>. The
        // count is exact — one row per player, so a re-introduced twin fails here.
        var rows = _page.Locator(".olb-rank-card", new PageLocatorOptions { HasTextString = "E2E" });
        await Expect(rows).ToHaveCountAsync(2);
    }
}
