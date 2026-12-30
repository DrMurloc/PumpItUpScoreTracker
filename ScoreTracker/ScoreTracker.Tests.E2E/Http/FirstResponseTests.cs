using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class FirstResponseTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private HttpClient _owner = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _owner = fixture.NewVisitor();
        await _owner.SignInAsync(await fixture.Seed.SeedOwnerAsync());
    }

    public Task DisposeAsync()
    {
        _owner.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "PAGE-001")]
    public async Task ItHasTheBarAndTheWholeMenuAndItsScriptsInTheOrderTheyNeed()
    {
        var html = await _owner.GetStringAsync("/About");

        Assert.All(["data-panel=\"menu\"", "data-entry=\"rivals\"", "data-panel=\"sheet\"", "data-panel=\"slots\""], piece => Assert.Contains(piece, html));
        var scripts = new[] { "src=\"js/shell-recents.", "src=\"js/shell-tally.", "src=\"js/shell-panel.", "src=\"_content/ScoreTracker.Components/overlays.", "src=\"_framework/blazor.web", "src=\"js/reconnect." }
            .Select(script => html.IndexOf(script, StringComparison.Ordinal)).ToArray();
        Assert.All(scripts, place => Assert.True(place > 0, "a script of the menu's is missing"));
        Assert.Equal(scripts.Order(), scripts);
        Assert.All(["src=\"js/dashboard-grid.", "src=\"js/credential-storage.", "src=\"js/pumbility-calculator.", "src=\"js/phoenix-calculator."], script => Assert.Contains(script, html));
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "STORY-003")]
    [Trait("Verifies", "STORY-004")]
    public async Task TheStorybooksIsWholeAndOfItsOwnAndNoOtherPageNamesItsFiles()
    {
        var html = await _owner.ReadAsync("/Components/Button");

        Assert.All(["<title>Button · PIU Scores components</title>", "Delete account</span></button>", "<Button Tone=\"Tone.Danger\" Icon=\"IconName.Delete\">Delete account</Button>", "The reason it’s off, printed under it and read with it."], words => Assert.Contains(words, html));
        Assert.All(["MudBlazor", "site.css", "data-panel=\"bar\"", "data-panel=\"slots\""], part => Assert.DoesNotContain(part, html));
        var another = await _owner.GetStringAsync("/About");
        Assert.Contains("\"./js/page-dock.js\"", another);
        Assert.All(["\"./_content/ScoreTracker.", "ScoreTracker.Storybook"], file => Assert.DoesNotContain(file, another));
    }
}
