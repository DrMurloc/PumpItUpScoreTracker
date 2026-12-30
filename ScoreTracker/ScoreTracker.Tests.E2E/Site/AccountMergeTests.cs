using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class AccountMergeTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Other = "2027-01-01";

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;
    private Guid _other;

    private ILocator Heading => _page.Locator("#account-setting > .head h2");

    private ILocator Said => _page.Locator("#account-setting .ac-pane figcaption .said");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.AccountPage), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        _other = await fixture.Seed.SeedUserAsync(Other, false);
        foreach (var (player, song) in new[] { (_player, "Conflict"), (_other, "ALiVE") })
            await fixture.Seed.SeedPhoenix2ScoresAsync([(player, await fixture.Seed.SeedPhoenix2ChartAsync(song, 20, "Single"), 950_000, false)]);
        foreach (var (player, way) in new[] { (_player, "Discord"), (_player, "Google"), (_other, "PiuGame"), (_other, "Facebook") })
        {
            await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
            await database.Database.ExecuteSqlAsync($"INSERT [scores].[ExternalLogin] ([LoginProvider], [ExternalId], [UserId]) VALUES ({way}, {way + "-1"}, {player})");
        }

        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        await _browser.AddInitScriptAsync(PressesFarApart.Script);
        _page = await _browser.NewPageAsync();
        await fixture.SignInAsync(_page, _player);
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "MERGE-003")]
    [Trait("Verifies", "MERGE-012")]
    [Trait("Verifies", "MERGE-014")]
    [Trait("Verifies", "MERGE-015")]
    public async Task AMergeMovesEverythingOverAndUndoingItPutsItBack()
    {
        fixture.Site.GetRequiredService<AccountProofService>().RecordProof(_player, _other);
        await _page.GotoAsync($"/Account?linkResult=Conflict&mergeWith={_other}");
        await _page.GetByText("Review and merge").ClickAsync();
        await _page.Locator(".ac-acc").First.GetByText("Keep this account").ClickAsync();
        await _page.GetByLabel($"Type {Other} to confirm").FillAsync(Other);
        await _page.Locator(".ac-step [data-for-good]").ClickAsync();

        await Expect(Said).ToHaveTextAsync("Accounts merged");
        await Expect(Heading).ToHaveTextAsync("Your merge");
        Assert.Equal(("Active", "Discord, Facebook, Google, PiuGame", ""), await StandsAsync());

        await _page.GotoAsync("/Account");
        await _page.Locator(".ac-notices").GetByText("Undo Merge").ClickAsync();
        await Expect(_page.Locator(".ac-ask li").First).ToHaveTextAsync($"Facebook and PIUGAME open {Other} again, and no longer this account.");
        await _page.Locator(".ac-ask [data-for-good]").ClickAsync();

        await Expect(Said).ToHaveTextAsync("Merge undone");
        await Expect(Heading).ToHaveTextAsync("Merge another account");
        Assert.Equal(("Undone", "Discord, Google", "Facebook, PiuGame"), await StandsAsync());
    }

    private async Task<(string Merge, string Mine, string Theirs)> StandsAsync()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var merge = await database.Database.SqlQuery<string>($"SELECT [State] AS [Value] FROM [scores].[MergeRequest] WHERE [SurvivorUserId] = {_player}").SingleAsync();
        return (merge, await WaysAsync(_player), await WaysAsync(_other));

        async Task<string> WaysAsync(Guid player) => string.Join(", ", await database.Database.SqlQuery<string>($"SELECT [LoginProvider] AS [Value] FROM [scores].[ExternalLogin] WHERE [UserId] = {player} ORDER BY [LoginProvider]").ToArrayAsync());
    }
}
