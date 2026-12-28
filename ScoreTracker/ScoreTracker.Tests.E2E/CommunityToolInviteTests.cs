using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityToolInviteTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly Guid Invite = Guid.Parse("2f1c7a9e-0b4d-4e8a-9c1f-5d6e7f8a9b0c");

    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _player;

    private static string Address => $"/CommunityTools/Invite/{Invite}";

    private ILocator Heading => _page.Locator(".ct-card h1");

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedSnapshotCatalogAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("NIGHTJAR", false);
        var maker = await fixture.Seed.SeedUserAsync("KAIJU7");
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"""
            DECLARE @tool UNIQUEIDENTIFIER = NEWID();
            INSERT INTO [scores].[ExternalLogin] ([LoginProvider], [ExternalId], [UserId]) VALUES ('Discord', 'e2e-tool-maker', {maker}), ('PiuGame', {$"mbid:{PiuGameLoginFlow.Username}"}, {_player});
            INSERT INTO [scores].[Tool] ([Id], [OwnerUserId], [Name], [Description], [Visibility], [AcceptsAllToolsShare], [WebhookMode], [CreatedAt], [AgreedToRulesAt], [Kind])
            VALUES (@tool, {maker}, 'Step Stats', 'Your score spread in every folder.', 'Private', 1, 'None', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 'Integrated');
            INSERT INTO [scores].[ToolInviteCode] ([InviteCode], [ToolId], [CreatedAt]) VALUES ({Invite}, @tool, SYSDATETIMEOFFSET());
            """);
        _browser = await fixture.NewBrowserContextAsync();
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        await _page.SetViewportSizeAsync(390, 844);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task OpenAsync()
    {
        await _page.GotoAsync(Address);
        await Expect(Heading).ToHaveTextAsync("Step Stats", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
    }

    private ILocator Button(string name) => _page.Locator(".ct-card").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private async Task<int> ToolsReadingThePlayer()
    {
        await using var context = await fixture.DbContextFactory.CreateDbContextAsync();
        return await context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolShare] WHERE [UserId] = {_player} AND [RevokedAt] IS NULL").SingleAsync();
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-016")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task AVisitorComesBackFromSigningInAndNothingIsSharedUntilTheyPressConnect()
    {
        await OpenAsync();

        await _page.Locator(".ct-card").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Sign in to continue" }).ClickAsync();
        await _page.Locator("a.btn[href^='/PiuGameLogin']").ClickAsync();
        await _page.Locator("input[name='username']").FillAsync(PiuGameLoginFlow.Username);
        await _page.Locator("input[name='password']").FillAsync(PiuGameLoginFlow.Password);
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Log In" }).ClickAsync();

        await _page.WaitForURLAsync(url => new Uri(url).AbsolutePath == Address);
        await Expect(Button("Connect Step Stats")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.Equal(0, await ToolsReadingThePlayer());

        await Button("Connect Step Stats").ClickAsync();

        await Expect(Heading).ToHaveTextAsync("Step Stats can now read your scores");
        await Expect(Heading).ToBeFocusedAsync();
        Assert.Equal(1, await ToolsReadingThePlayer());
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-009")]
    [Trait("Verifies", "PGSESS-004")]
    public async Task ASessionToolIsConnectedByTheButtonOfItsWarningAndByNothingBefore()
    {
        await using (var context = await fixture.DbContextFactory.CreateDbContextAsync())
            await context.Database.ExecuteSqlAsync($"UPDATE [scores].[Tool] SET [WebhookMode] = 'PiuGameSession'");
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
        await OpenAsync();
        var warning = _page.Locator("dialog.piu-dialog:modal");
        var trust = warning.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "I trust KAIJU7" });

        await Button("Connect Step Stats").ClickAsync();
        await warning.GetByRole(AriaRole.Checkbox).CheckAsync();
        await Expect(trust).ToBeEnabledAsync();
        await warning.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Cancel" }).ClickAsync();
        await Expect(warning).ToHaveCountAsync(0);
        await Button("Connect Step Stats").ClickAsync();
        await Expect(trust).ToBeDisabledAsync();
        await warning.GetByRole(AriaRole.Checkbox).CheckAsync();
        await Expect(trust).ToBeEnabledAsync();
        Assert.Equal(0, await ToolsReadingThePlayer());

        await trust.ClickAsync();

        await Expect(Heading).ToHaveTextAsync("Step Stats can now read your scores");
        await Expect(warning).ToHaveCountAsync(0);
        await Expect(Heading).ToBeFocusedAsync();
        Assert.Equal(1, await ToolsReadingThePlayer());
    }

    [Fact]
    public async Task InJapaneseAFullStopNeverStandsAloneUnderADay()
    {
        await using (var context = await fixture.DbContextFactory.CreateDbContextAsync())
            await context.Database.ExecuteSqlAsync($"INSERT INTO [scores].[ToolShare] ([Id], [ToolId], [UserId], [Source], [GrantedAt]) SELECT NEWID(), [Id], {_player}, 'Direct', '2026-10-28' FROM [scores].[Tool]");
        await fixture.Seed.SeedCultureAsync(_player, "ja-JP");
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _player.ToString());
        await _page.SetViewportSizeAsync(360, 780);
        await _page.GotoAsync(Address);
        await Expect(_page.Locator(".ct-card .lead time")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        var lastLine = await _page.Locator(".ct-card .lead").First.EvaluateAsync<double>("""
            async words => {
                await document.fonts.ready;
                const range = document.createRange(); range.selectNodeContents(words);
                const pieces = [...range.getClientRects()], foot = Math.max(...pieces.map(piece => piece.bottom)), last = pieces.filter(piece => foot - piece.bottom < 4);
                return Math.max(...last.map(piece => piece.right)) - Math.min(...last.map(piece => piece.left));
            }
            """);
        Assert.True(lastLine > 40, $"The last line is {lastLine:0} pixels wide.");
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-014")]
    public async Task ACodeThatIsNoneIsNotFound()
    {
        var answer = await _page.APIRequest.GetAsync("/CommunityTools/Invite/step-stats");

        Assert.Equal(404, answer.Status);
    }
}
