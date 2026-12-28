using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolMakingTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture)
{
    private const string AnotherTool = "/Developers?new";
    private const string Named = "Pad Pal";
    private const string Source = "https://git.example.com/pad-pal";
    private const string Discord = "https://discord.gg/AvS5PxnvSN";
    private const string Deleting = "Your account is scheduled for deletion, so you can't register a tool right now. Cancel the deletion first if you've changed your mind.";
    private const string Banned = "You can't register a tool. If you think that's wrong, ask in the PIU Scores Discord.";

    private static readonly TimeSpan LongerThanItEverTakes = TimeSpan.FromSeconds(60);

    private ILocator Heading => Page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Make a tool", Exact = true });

    private ILocator Tick => Page.Locator(".mk-accept label.piu-check");

    private ILocator NameBox => Page.GetByLabel("Name", new PageGetByLabelOptions { Exact = true });

    private ILocator SourceBox => Page.GetByLabel("Public source repository");

    private ILocator WayOn => Page.Locator(".tp-onward");

    private ILocator Registered => Page.Locator(".tp-born");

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

    private async Task NameItAsync(string address = AnotherTool, bool isTheirAccountGoing = false)
    {
        await Page.GotoAsync(address);
        if (isTheirAccountGoing) await Button("Not now").ClickAsync();
        await AcceptTheRulesAsync();
        await Expect(Button("Create")).ToBeDisabledAsync();
        await NameBox.FillAsync(Named);
        await Expect(Button("Create")).ToBeEnabledAsync();
    }

    private async Task IsAtTheHeadingAsync(string words)
    {
        await Expect(Page.GetByText(words)).ToBeFocusedAsync();
        await Expect(Page.GetByText(words)).ToBeInViewportAsync();
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-003")]
    [Trait("Verifies", "CONSOLE-008")]
    [Trait("Verifies", "CONSOLE-028")]
    [InlineData(1280, 820, false)]
    [InlineData(1280, 820, true)]
    [InlineData(750, 740, false)]
    [InlineData(750, 740, true)]
    [InlineData(390, 844, false)]
    [InlineData(390, 844, true)]
    public async Task FromMakeAToolToThatsAllForNow(int width, int height, bool hasAToolAlready)
    {
        await Page.SetViewportSizeAsync(width, height);
        if (hasAToolAlready)
        {
            await OpenAsync(Address);
            await Button("More").ClickAsync();
            await Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Make another tool" }).ClickAsync();
        }
        else
        {
            await HaveNoToolYetAsync();
            await Page.GotoAsync("/CommunityTools");
            await Link("Create a tool").First.ClickAsync();
        }

        await Tick.ClickAsync();
        await Expect(Button("Continue")).ToBeEnabledAsync();
        await Page.ReloadAsync();
        await AcceptTheRulesAsync();
        await NameBox.FillAsync(Named);
        await Expect(Page.GetByText("Discord: linked.")).ToBeVisibleAsync();
        await Button("Create").ClickAsync();

        await Expect(Registered).ToContainTextAsync($"{Named} is registered");
        var its = $"/Developers/{await MadeAsync()}";
        await IsAt($"{its}/api?new");
        await Expect(WayOn).ToHaveCountAsync(0);
        await Page.ReloadAsync();
        await Expect(Registered).ToContainTextAsync("Next, the key it asks with.");

        await Page.GetByLabel("Key name").FillAsync("nightly-sync");
        await Button("Create key").ClickAsync();
        await Expect(Button("I’ve saved it")).ToBeVisibleAsync();
        await Expect(Registered).ToHaveCountAsync(0);
        await Expect(WayOn).ToHaveCountAsync(0);
        await Button("I’ve saved it").ClickAsync();
        await Expect(WayOn).ToBeFocusedAsync();
        await Expect(Link("Next: let players in")).ToBeInViewportAsync();
        await Page.ReloadAsync();
        await Picture.EvaluateAsync("picture => { picture.isTheSameOne = true; }");

        await Link("Next: let players in").ClickAsync();
        await IsAtTheHeadingAsync("How players come in");
        await IsAt($"{its}/players?new");
        await Button("New invite link").ClickAsync();
        await Expect(Page.Locator(".tp-link")).ToHaveCountAsync(1);
        await Page.GoBackAsync();
        await IsAt($"{its}/api?new");
        await Expect(Link("Next: let players in")).ToBeVisibleAsync();
        await Page.GoForwardAsync();
        await Expect(Link("Next: hear about new scores")).ToBeVisibleAsync();

        await Link("Next: hear about new scores").ClickAsync();
        await IsAtTheHeadingAsync("What PIU Scores sends");
        await IsAt($"{its}/webhooks?new");
        await IsTheSamePicture();
        await Page.ReloadAsync();
        await Link("Next: the directory").ClickAsync();
        await IsAtTheHeadingAsync("What the directory shows");
        await IsAt($"{its}?new#directory");
        await Page.ReloadAsync();
        await Expect(Page.GetByText("What the directory shows")).ToBeVisibleAsync();
        await Expect(Registered).ToHaveCountAsync(0);
        await Page.GoBackAsync();
        await IsAt($"{its}/webhooks?new");

        await Link("That’s all for now").ClickAsync();
        await Expect(Page.GetByText("Nothing yet.")).ToBeVisibleAsync();
        await IsAt(its);
        await Expect(Picture.Locator(".strand")).ToHaveCountAsync(5);
        await PressAsync("Deliveries");
        await IsAtTheHeadingAsync("What PIU Scores sends");
        await IsAt($"{its}/webhooks");
        await Expect(WayOn).ToHaveCountAsync(0);
        Assert.Equal(hasAToolAlready ? 2 : 1, await ToolsAsync());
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

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    [Trait("Verifies", "CONSOLE-028")]
    public async Task BackToTheKeyDoesNotLoseTheWayOn()
    {
        await HaveNoToolYetAsync();
        await NameItAsync();
        await Button("Create").ClickAsync();
        await Expect(Registered).ToBeVisibleAsync();
        await Page.GetByLabel("Key name").FillAsync("nightly-sync");
        await Button("Create key").ClickAsync();
        await Page.WaitForFunctionAsync("() => !dispatchEvent(new Event('beforeunload', { cancelable: true }))");

        await Link("Community Tools").First.ClickAsync();
        var question = Page.GetByRole(AriaRole.Dialog, new PageGetByRoleOptions { Name = "Leave without this key?" });
        await question.GetByText("Back to the key").ClickAsync();
        await Expect(question).ToBeHiddenAsync();
        await Button("I’ve saved it").ClickAsync();

        await Expect(Link("Next: let players in")).ToBeVisibleAsync();
        var key = await SavedAsync<string>($"SELECT [Last4] AS [Value] FROM [scores].[ToolApiKey]");
        Assert.DoesNotContain(key, Page.Url[Page.Url.LastIndexOf('/')..]);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task CreatePressedAgainAndAgainMakesOneTool()
    {
        await HaveNoToolYetAsync();
        await NameItAsync();
        await using (var held = await Fixture.DbContextFactory.CreateDbContextAsync())
        {
            await held.Database.BeginTransactionAsync();
            await held.Database.ExecuteSqlAsync($"SELECT TOP 0 1 FROM [scores].[Tool] WITH (TABLOCKX, HOLDLOCK)");
            await Button("Create").DblClickAsync();
            await UntilTheSiteWaitsForTheDatabaseAsync();
            await Button("Create").ClickAsync(new LocatorClickOptions { Force = true });
            await NameBox.PressAsync("Enter");
        }

        await Expect(Registered).ToBeVisibleAsync();
        Assert.Equal((1, 1), (await ToolsAsync(), await WholeToolsAsync()));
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

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    public async Task WhoLeavesTheMomentTheyPressHasNoToolOrAWholeOne()
    {
        await HaveNoToolYetAsync();
        for (var time = 0; time < 4; time++)
        {
            await NameItAsync();
            await Button("Create").DispatchEventAsync("click");
            await LeaveAsync();
            await UntilAsync(async () => await ToolsAsync() == await WholeToolsAsync());
        }

        await Page.GotoAsync("/Developers");
        await Expect(Heading.Or(Picture).Or(Page.Locator(".tp-minis a").First).First).ToBeVisibleAsync();
        Assert.Equal(await ToolsAsync(), await WholeToolsAsync());
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-008")]
    [Trait("Verifies", "CONSOLE-016")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task ASiteGoesFromItsNameToTheReviewQueue(int width, int height)
    {
        await Browser.RouteAsync("https://discord.gg/**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "Discord" }));
        await Page.SetViewportSizeAsync(width, height);
        await HaveNoToolYetAsync();
        await NameItAsync("/Developers");
        await Page.Locator(".piu-card-choice").Filter(new LocatorFilterOptions { HasText = "Listing only" }).ClickAsync();
        await SourceBox.FillAsync("git.example.com/pad-pal");
        await Button("Create").ClickAsync();
        await Expect(Page.GetByText("“git.example.com/pad-pal” isn’t a valid link. Include https://")).ToBeVisibleAsync();
        Assert.Equal(0, await ToolsAsync());
        await SourceBox.FillAsync(Source);
        await SourceBox.PressAsync("Enter");

        await Expect(Registered).ToContainTextAsync($"{Named} is registered");
        await IsAt($"/Developers/{await MadeAsync()}?new#directory");
        await Expect(WayOn).ToHaveCountAsync(0);
        await Expect(Page.GetByText("Still open: a description and a link")).ToBeVisibleAsync();
        await Page.GetByLabel("Description").FillAsync("Finds a pad near you.");
        await Page.GetByLabel("Link", new PageGetByLabelOptions { Exact = true }).FillAsync("https://pad-pal.example");
        await Button("Save").ClickAsync();
        var write = Page.Locator(".piu-formstep a").Filter(new LocatorFilterOptions { HasText = "Message DrMurloc on Discord" });
        await Expect(write).ToHaveAttributeAsync("href", Discord);

        var tab = await Browser.RunAndWaitForPageAsync(() => write.ClickAsync());
        await Expect(tab).ToHaveURLAsync(Discord);
        await Expect(Page.Locator(".tp-chips .piu-tag")).ToHaveTextAsync("Awaiting review");
        Assert.Equal("Pad Pal|ListingOnly|https://pad-pal.example/|https://git.example.com/pad-pal|PendingApproval",
            await SavedAsync<string>($"SELECT CONCAT_WS('|', [Name], [Kind], [Url], [RepositoryUrl], [Visibility]) AS [Value] FROM [scores].[Tool]"));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-005")]
    [Trait("Verifies", "REVIEW-012")]
    [InlineData(true, false, Banned)]
    [InlineData(false, true, Deleting)]
    [InlineData(true, true, Deleting)]
    public async Task WhoMayNotMakeToolsIsToldSoAndNothingIsMade(bool isBanned, bool isBeingDeleted, string words)
    {
        await HaveNoToolYetAsync();
        if (isBanned) await ChangeAsync($"INSERT INTO [scores].[ToolMakerBan] ([UserId], [BannedAt], [BannedByUserId]) VALUES ({Maker}, SYSDATETIMEOFFSET(), NEWID())");
        if (isBeingDeleted) await ChangeAsync($"INSERT INTO [scores].[AccountDeletionRequest] ([Id], [UserId], [RequestedAt], [PurgeAfter], [WasPublic]) VALUES (NEWID(), {Maker}, SYSDATETIMEOFFSET(), DATEADD(day, 7, SYSDATETIMEOFFSET()), 1)");
        await NameItAsync(isTheirAccountGoing: isBeingDeleted);

        await Button("Create").ClickAsync();

        await Expect(Page.Locator(".piu-toast:not([data-gone])")).ToContainTextAsync(words);
        await Expect(NameBox).ToHaveValueAsync(Named);
        await Expect(Button("Create")).ToBeEnabledAsync();
        await IsAt(AnotherTool);
        Assert.Equal((0, 0), (await ToolsAsync(), await SavedAsync<int>($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolShare]")));
    }
}
