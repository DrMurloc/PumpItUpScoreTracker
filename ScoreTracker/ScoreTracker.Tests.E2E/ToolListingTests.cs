using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolListingTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture)
{
    private const string Discord = "https://discord.gg/AvS5PxnvSN";
    private const int TooSoonToAnswer = 500;
    private const int ALookLater = 100;
    private const int MostLooks = 200;

    private static readonly string Directory = $"{Address}#directory";
    private static readonly string Players = $"{Address}/players";

    private ILocator Bar => Page.Locator(".piu-savebar");

    private ILocator Question => Bar.GetByText("Leave without saving 1 change?");

    private ILocator Description => Page.GetByLabel("Description");

    private ILocator Chip => Page.Locator(".tp-chips .piu-tag");

    private ILocator Write => Page.Locator(".piu-formstep a").Filter(new LocatorFilterOptions { HasText = "Message DrMurloc on Discord" });

    private ILocator Link => Page.Locator(".tp-link");

    private ILocator Message => Page.Locator(".piu-toast:not([data-gone])");

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    private async Task ChangeAsync(FormattableString sql)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync(sql);
    }

    private async Task<string> SavedAsync(FormattableString sql)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        return await context.Database.SqlQuery<string>(sql).SingleAsync();
    }

    private Task<string> VisibilityAsync() => SavedAsync($"SELECT [Visibility] AS [Value] FROM [scores].[Tool]");

    private Task<string> SavedDescriptionAsync() => SavedAsync($"SELECT [Description] AS [Value] FROM [scores].[Tool]");

    private Task GiveItASourceAsync(string visibility = "Private") => ChangeAsync(
        $"UPDATE [scores].[Tool] SET [RepositoryUrl] = 'https://github.com/example/almanac', [Visibility] = {visibility}, [ApprovedAt] = SYSDATETIMEOFFSET()");

    private async Task OnAPhoneAsync() => await SignInAsync(await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions
    {
        BaseURL = Fixture.BaseUrl, HasTouch = true, IsMobile = true, ViewportSize = new ViewportSize { Width = 390, Height = 844 }
    }));

    [Theory]
    [Trait("Verifies", "CONSOLE-012")]
    [Trait("Verifies", "LIB-021")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task ALineALinkAndBackEachAskWhileSomethingIsNotSaved(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await Page.GotoAsync("/About");
        await OpenAsync(Address);
        await PressAsync("Directory");
        await Expect(Page.GetByText("What the directory shows")).ToBeFocusedAsync();
        await IsAt(Directory);

        await Description.FillAsync("Something else.");
        await Expect(Bar.Locator(".words").GetByText("1 change")).ToBeVisibleAsync();

        await PressAsync("Sharing with all tools");
        await Expect(Question).ToBeVisibleAsync();
        await Bar.Locator("[data-stay]").ClickAsync();
        await Expect(Question).ToBeHiddenAsync();

        await Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "Community Tools" }).First.ClickAsync();
        await Expect(Question).ToBeVisibleAsync();
        await Bar.Locator("[data-stay]").ClickAsync();
        await Expect(Question).ToBeHiddenAsync();

        await Page.GoBackAsync();
        await Expect(Question).ToBeVisibleAsync();
        await IsAt(Directory);
        await Bar.Locator("[data-stay]").ClickAsync();
        await Expect(Question).ToBeHiddenAsync();
        await Expect(Description).ToHaveValueAsync("Something else.");

        await Page.GoBackAsync();
        await Expect(Question).ToBeVisibleAsync();
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page.GetByText("What the directory shows")).ToHaveCountAsync(0);
        await IsAt(Address);
        await IsTheSamePicture();

        await PressAsync("Directory");
        await Expect(Description).ToHaveValueAsync("What to play next");
        await Description.FillAsync("Something else again.");
        await PressAsync("Invite links");
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page.GetByText("How players come in")).ToBeVisibleAsync();
        await IsAt(Players);
        await IsTheSamePicture();
        Assert.Equal("What to play next", await SavedDescriptionAsync());

        await Page.GoBackAsync();
        await Expect(Description).ToHaveValueAsync("What to play next");
        await Page.GoBackAsync();
        await Expect(Description).ToHaveCountAsync(0);
        await IsAt(Address);
        await Page.GoBackAsync();
        await IsAt("/About");
    }

    [Fact]
    public async Task OnAPhoneTheBarStandsOnTheMenuAndGoesDownWithIt()
    {
        await Page.SetViewportSizeAsync(390, 844);
        await OpenAsync(Directory);
        await Page.GetByLabel("Its site").FillAsync("https://almanac.example");
        await Expect(Bar.Locator(".words").GetByText("1 change")).ToBeVisibleAsync();

        await Page.EvaluateAsync("() => document.documentElement.classList.remove('nav-away')");
        await FootOfTheBarIsAsync("document.querySelector('.sh-slots').getBoundingClientRect().top");
        await Page.EvaluateAsync("() => document.documentElement.classList.add('nav-away')");
        await FootOfTheBarIsAsync("innerHeight");
    }

    private Task FootOfTheBarIsAsync(string at) => Page.WaitForFunctionAsync(
        $"() => Math.abs(document.querySelector('.piu-savebar > .in').getBoundingClientRect().bottom - {at}) < 1.5 && document.querySelector('.sh-slots').getAnimations().length === 0");

    [Fact]
    [Trait("Verifies", "CONSOLE-012")]
    [Trait("Verifies", "REVIEW-007")]
    public async Task OnlyAChangeTakesAListedToolOutOfTheDirectory()
    {
        await GiveItASourceAsync("Public");
        await OpenAsync(Directory);
        await Expect(Chip).ToHaveTextAsync("Listed");

        await Description.FillAsync("Something else.");
        await Expect(Bar.Locator(".words").GetByText("1 change")).ToBeVisibleAsync();
        await Description.FillAsync("What to play next");
        await Expect(Bar.Locator(".in")).ToBeHiddenAsync();
        await Page.GetByLabel("Name", new PageGetByLabelOptions { Exact = true }).PressAsync("Enter");
        await Page.ReloadAsync();
        await Expect(Chip).ToHaveTextAsync("Listed");
        Assert.Equal("Public", await VisibilityAsync());

        await Page.GetByLabel("Its site").FillAsync("almanac.example");
        await Button("Save, and back to review").ClickAsync();
        await Expect(Page.GetByText("“almanac.example” isn’t a valid link. Include https://")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("Its site")).ToBeFocusedAsync();
        Assert.Equal("Public", await VisibilityAsync());

        await Page.GetByLabel("Its site").FillAsync("https://almanac.example");
        await Description.FillAsync("Something else.");
        await Button("Save, and back to review").ClickAsync();
        await Expect(Chip).ToHaveTextAsync("Awaiting review");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("Saved");
        Assert.Equal(("PendingApproval", "Something else."), (await VisibilityAsync(), await SavedDescriptionAsync()));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-016")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OnePressOpensDiscordAndPutsTheToolInTheQueue(bool isOnAPhone)
    {
        if (isOnAPhone) await OnAPhoneAsync();
        await StandInForDiscordAsync();
        await OpenAsync(Directory);

        await Expect(Page.GetByText("Still open: a source link")).ToBeVisibleAsync();
        await PressOffAsync();
        await Page.GetByLabel("Public source repository").FillAsync("https://github.com/example/almanac");
        await Expect(Page.GetByText("Save first.")).ToBeVisibleAsync();
        await PressOffAsync();
        await Button("Save").ClickAsync();
        await Expect(Write).ToHaveAttributeAsync("href", Discord);
        Assert.Equal((1, "Private"), (Browser.Pages.Count, await VisibilityAsync()));

        await OpensDiscordAsync(isOnAPhone);
        await Expect(Chip).ToHaveTextAsync("Awaiting review");
        Assert.Equal("PendingApproval", await VisibilityAsync());

        await ChangeAsync($"UPDATE [scores].[Tool] SET [Visibility] = 'Rejected', [RejectionReason] = 'The repository is empty.'");
        await OpensDiscordAsync(isOnAPhone);
        await Page.ReloadAsync();
        await Expect(Chip).ToHaveTextAsync("Turned down");
        await Expect(Page.Locator(".tp-turned")).ToContainTextAsync("The repository is empty.");
    }

    private Task StandInForDiscordAsync() => Browser.RouteAsync("https://discord.gg/**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "Discord" }));

    [Fact]
    [Trait("Verifies", "CONSOLE-016")]
    public async Task WhileTheConnectionIsLostThePressOpensNothingAndAsksForNothing()
    {
        await using var line = new Relay(new Uri(Fixture.BaseUrl));
        await SignInAsync(await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = line.Address.ToString() }));
        await StandInForDiscordAsync();
        await GiveItASourceAsync();
        await OpenAsync(Directory);
        await Expect(Write).ToHaveAttributeAsync("href", Discord);
        await Page.EvaluateAsync("() => addEventListener('click', e => { window.opensNothing = e.defaultPrevented; })");

        await Page.LoseTheLineAsync(line);
        await Page.PressAsync(Write);
        Assert.True(await Page.EvaluateAsync<bool>("() => window.opensNothing"));
        Assert.Equal((1, "Private"), (Browser.Pages.Count, await VisibilityAsync()));

        await Page.GetTheLineBackAsync();
        await OpensDiscordAsync(false);
        await Expect(Chip).ToHaveTextAsync("Awaiting review");
    }

    private async Task PressOffAsync()
    {
        var box = await Write.BoundingBoxAsync();
        if (box == null || box.Y < 0 || box.Y + box.Height > Page.ViewportSize!.Height)
        {
            await Write.ScrollIntoViewIfNeededAsync();
            box = await Write.BoundingBoxAsync();
        }

        await Page.Mouse.ClickAsync(box!.X + box.Width / 2, box.Y + box.Height / 2);
        await Expect(Write).Not.ToHaveAttributeAsync("href", Discord);
    }

    private async Task OpensDiscordAsync(bool isOnAPhone)
    {
        var tab = await Browser.RunAndWaitForPageAsync(() => isOnAPhone ? Write.TapAsync() : Write.ClickAsync());
        await Expect(tab).ToHaveURLAsync(Discord);
        await tab.CloseAsync();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-022")]
    public async Task ALinkIsMadeCopiedNotedAndRevokedAndWhoCameInByItStays()
    {
        var player = await Fixture.Seed.SeedUserAsync("KAIJU7");
        await ChangeAsync($"INSERT INTO [scores].[ToolShare] ([Id], [ToolId], [UserId], [Source], [GrantedAt]) VALUES (NEWID(), {Tool}, {player}, 'Direct', SYSDATETIMEOFFSET())");
        await Browser.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await OpenAsync(Players);

        await Button("New invite link").ClickAsync();
        await Expect(Link).ToBeFocusedAsync();
        await Link.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Copy link" }).ClickAsync();
        await Expect(Link.Locator("[data-copy]")).ToContainTextAsync("Copied");
        var address = await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
        Assert.StartsWith($"{Fixture.BaseUrl}/CommunityTools/Invite/", address);

        await Link.GetByLabel("Where you shared it").FillAsync("posted in the club chat");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Link.Locator(".said")).ToContainTextAsync("Saved");
        await Page.ReloadAsync();
        await Expect(Link.GetByLabel("Where you shared it")).ToHaveValueAsync("posted in the club chat");

        await AskToRevokeAsync();
        await Link.Locator("[data-no]").ClickAsync();
        await Expect(Link.GetByText("Revoke the link “posted in the club chat”?")).ToBeHiddenAsync();
        await AskToRevokeAsync();
        await Link.Locator("[data-yes]").ClickAsync();
        await Expect(Link).ToHaveCountAsync(0);

        await Expect(Page.Locator(".tp-fact").Filter(new LocatorFilterOptions { HasText = "Connected" })).ToContainTextAsync("1 player, and you");
        await Page.GotoAsync(address);
        await Expect(Page.GetByText("This invite link doesn’t work")).ToBeVisibleAsync();
    }

    private async Task AskToRevokeAsync()
    {
        await Link.Locator("[data-ask]").ClickAsync();
        await Page.EvaluateAsync("() => { window.asked = performance.now(); }");
        await Expect(Link.GetByText("Revoke the link “posted in the club chat”?")).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("soon => performance.now() - window.asked > soon", TooSoonToAnswer);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-026")]
    public async Task TheSwitchIsSavedWhileThePageIsStillReadAgainAfterAnotherPress()
    {
        await OpenAsync($"{Players}#all");
        await using (var held = await Fixture.DbContextFactory.CreateDbContextAsync())
        {
            await held.Database.BeginTransactionAsync();
            await held.Database.ExecuteSqlAsync($"SELECT TOP 0 1 FROM [scores].[ToolApiKey] WITH (TABLOCKX, HOLDLOCK)");
            await Button("New invite link").ClickAsync();
            await UntilAsync(async () => await CountAsync($"SELECT COUNT(*) AS [Value] FROM sys.dm_exec_requests WHERE [blocking_session_id] <> 0") > 0);
            await Page.Locator("label.piu-check").Filter(new LocatorFilterOptions { Has = Page.GetByRole(AriaRole.Switch, new PageGetByRoleOptions { Name = "Accept players who share with all tools" }) }).ClickAsync();
            await UntilAsync(async () => await CountAsync($"SELECT CAST([AcceptsAllToolsShare] AS int) AS [Value] FROM [scores].[Tool]") == 0);
            await Page.GotoAsync("about:blank");
        }

        Assert.Equal((0, 1), (await CountAsync($"SELECT CAST([AcceptsAllToolsShare] AS int) AS [Value] FROM [scores].[Tool]"), await CountAsync($"SELECT COUNT(*) AS [Value] FROM [scores].[ToolInviteCode]")));
    }

    private async Task<int> CountAsync(FormattableString sql)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        return await context.Database.SqlQuery<int>(sql).SingleAsync();
    }

    private static async Task UntilAsync(Func<Task<bool>> isSo)
    {
        for (var looks = 0; looks < MostLooks && !await isSo(); looks++) await Task.Delay(ALookLater);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-026")]
    [InlineData(1280, 820)]
    [InlineData(390, 844)]
    public async Task TheSwitchSaysWhomItLosesAndUndoBringsThemBack(int width, int height)
    {
        foreach (var name in new[] { "KAIJU7", "WOLFGAIT", "TWISTR" })
        {
            var player = await Fixture.Seed.SeedUserAsync(name);
            await ChangeAsync($"INSERT INTO [scores].[ToolSharePreference] ([UserId], [ShareWithAllTools], [SetAt]) VALUES ({player}, 1, SYSDATETIMEOFFSET())");
        }

        await Page.SetViewportSizeAsync(width, height);
        await OpenAsync($"{Players}#all");
        var accepts = Page.GetByRole(AriaRole.Switch, new PageGetByRoleOptions { Name = "Accept players who share with all tools" });
        var press = Page.Locator("label.piu-check").Filter(new LocatorFilterOptions { Has = accepts });
        await Expect(accepts).ToBeInViewportAsync();
        await Expect(accepts).ToBeCheckedAsync();

        await press.ClickAsync();
        await Expect(Message).ToContainTextAsync("It can’t read 3 players who share with all tools any more");
        await Expect(Picture.Locator(".stop .n").First).ToHaveTextAsync("0");
        await Page.ReloadAsync();
        await Expect(accepts).Not.ToBeCheckedAsync();

        await press.ClickAsync();
        await Expect(Picture.Locator(".stop .n").First).ToHaveTextAsync("3");
        await press.ClickAsync();
        await Message.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Undo" }).ClickAsync();
        await Expect(Message).ToContainTextAsync("They’re back");
        await Expect(accepts).ToBeCheckedAsync();
        await Expect(Picture.Locator(".stop .n").First).ToHaveTextAsync("3");
        await Page.ReloadAsync();
        await Expect(accepts).ToBeCheckedAsync();
    }
}
