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

    private static readonly string Directory = $"{Address}#directory";
    private static readonly string Players = $"{Address}/players";

    private ILocator Bar => Page.Locator(".piu-savebar");

    private ILocator Question => Bar.GetByText("Leave without saving 1 change?");

    private ILocator Description => Page.GetByLabel("Description");

    private ILocator Chip => Page.Locator(".tp-chips .piu-tag");

    private ILocator Write => Page.Locator(".piu-formstep a").Filter(new LocatorFilterOptions { HasText = "Message DrMurloc on Discord" });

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
        await OpensDiscordAsync();
        await Expect(Chip).ToHaveTextAsync("Awaiting review");
    }

    private async Task OpensDiscordAsync()
    {
        var tab = await Browser.RunAndWaitForPageAsync(() => Write.ClickAsync());
        await Expect(tab).ToHaveURLAsync(Discord);
        await tab.CloseAsync();
    }
}
