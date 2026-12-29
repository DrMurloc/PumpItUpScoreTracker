using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolMakingTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture)
{
    private const string Named = "Pad Pal";

    private static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(60);

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Make a tool", Exact = true });

    private ILocator Tick => Page.Locator(".mk-accept label.piu-check");

    private ILocator NameBox => Page.GetByLabel("Name", new PageGetByLabelOptions { Exact = true });

    private ILocator WayOn => Page.Locator(".tp-onward");

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    private ILocator Link(string name) => Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = name, Exact = true });

    private async Task ChangeAsync(FormattableString sql)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync(sql);
    }

    private async Task<T> SavedAsync<T>(FormattableString sql)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        return await context.Database.SqlQuery<T>(sql).SingleAsync();
    }

    private Task HaveNoToolYetAsync() => ChangeAsync($"DELETE FROM [scores].[ToolApiKey]; DELETE FROM [scores].[ToolActivity]; DELETE FROM [scores].[Tool];");

    private Task<Guid> MadeAsync() => SavedAsync<Guid>($"SELECT [Id] AS [Value] FROM [scores].[Tool] WHERE [Name] = {Named}");

    private Task<int> ToolsAsync() => SavedAsync<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[Tool]");

    private Task<int> WholeToolsAsync() => SavedAsync<int>(
        $"SELECT COUNT(*) AS [Value] FROM [scores].[Tool] t JOIN [scores].[ToolShare] s ON s.[ToolId] = t.[Id] AND s.[UserId] = t.[OwnerUserId] AND s.[Source] = 'Direct' AND s.[RevokedAt] IS NULL");

    private static async Task UntilAsync(Func<Task<bool>> isSo)
    {
        using var limit = new CancellationTokenSource(LongerThanItEverTakes);
        while (!await isSo()) await Task.Delay(50, limit.Token);
    }

    private Task UntilTheSiteWaitsForTheDatabaseAsync() => UntilAsync(async () =>
        await SavedAsync<int>($"SELECT COUNT(*) AS [Value] FROM sys.dm_exec_requests WHERE [blocking_session_id] <> 0") > 0);

    private async Task AcceptTheRulesAsync()
    {
        await Expect(Button("Continue")).ToBeDisabledAsync();
        await Tick.ClickAsync();
        await Button("Continue").ClickAsync();
        await Expect(NameBox).ToBeVisibleAsync();
        await Expect(Page.Locator(".mk-head")).ToBeFocusedAsync();
        await Expect(Heading).ToBeInViewportAsync();
    }

    private async Task NameItAsync()
    {
        await Page.GotoAsync("/Developers?new");
        await AcceptTheRulesAsync();
        await Expect(Button("Create")).ToBeDisabledAsync();
        await NameBox.FillAsync(Named);
        await Expect(Button("Create")).ToBeEnabledAsync();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-028")]
    public async Task ALineOfThePictureLeavesTheWayOnAndBackBringsItBack()
    {
        await OpenAsync($"{Address}/players?new");
        await Expect(WayOn).ToBeVisibleAsync();

        await PressAsync("Invite links");
        await Expect(WayOn).ToHaveCountAsync(0);
        await IsAt($"{Address}/players");

        await Page.GoBackAsync();
        await Expect(WayOn).ToBeVisibleAsync();
        await IsAt($"{Address}/players?new");
        await IsTheSamePicture();
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-005")]
    [Trait("Verifies", "CONSOLE-008")]
    [InlineData("[scores].[Tool]")]
    [InlineData("[scores].[ToolShare]")]
    public async Task WhoLeavesWhileItIsMadeFindsAWholeToolUnderYourTool(string waitsAt)
    {
        await HaveNoToolYetAsync();
        await NameItAsync();
        await using (var held = await Fixture.DbContextFactory.CreateDbContextAsync())
        {
            await held.Database.BeginTransactionAsync();
            await held.Database.ExecuteSqlRawAsync($"SELECT TOP 0 1 FROM {waitsAt} WITH (TABLOCKX, HOLDLOCK)");
            await Button("Create").ClickAsync();
            await UntilTheSiteWaitsForTheDatabaseAsync();
            await LeaveAsync();
        }

        await UntilAsync(async () => await WholeToolsAsync() == 1);
        Assert.Equal(1, await ToolsAsync());
        await Page.GotoAsync("/CommunityTools");
        await Link("Your tool").First.ClickAsync();
        await Expect(Page.GetByText("Nothing yet.")).ToBeVisibleAsync();
        await IsAt($"/Developers/{await MadeAsync()}");
        await PressAsync("Key");
        await Expect(Page.GetByText("Create an API key")).ToBeVisibleAsync();
    }

    private async Task LeaveAsync()
    {
        var gone = Page.WaitForRequestAsync(new Regex("/_blazor/disconnect", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await Page.GotoAsync("/About");
        await gone;
    }
}
