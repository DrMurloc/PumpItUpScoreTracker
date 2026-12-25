using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class PlayerPageTests : IAsyncLifetime
{
    private const int LowestFolderDrawn = 6;
    private const int HighestFolder = 28;

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    public PlayerPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _player = await _fixture.Seed.SeedUserAsync("PlayerOne");
        for (var level = LowestFolderDrawn; level <= HighestFolder; level++)
        {
            await _fixture.Seed.SeedPhoenixChartAsync($"Single {level}", level, "Single");
            await _fixture.Seed.SeedPhoenixChartAsync($"Double {level}", level, "Double");
        }

        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Theory]
    [InlineData(390)]
    [InlineData(820)]
    [InlineData(1024)]
    [InlineData(1280)]
    [Trait("Verifies", "PLAYER-009")]
    public async Task BothFolderGraphsFitTheirCardAndTheScreen(int width)
    {
        await _page.SetViewportSizeAsync(width, 1000);

        await _page.GotoAsync($"/Player/{_player}");

        await Expect(_page.Locator(".cmp-folder-label")).ToHaveCountAsync(2 * (HighestFolder - LowestFolderDrawn + 1),
            new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
        Assert.True(await _page.EvaluateAsync<bool>("""
            () => {
                const card = document.querySelector('.cmp-folder-pair').getBoundingClientRect();
                return [...document.querySelectorAll('.cmp-folder-label')].every(label => label.getBoundingClientRect().right <= card.right + 1);
            }
            """));
    }
}
