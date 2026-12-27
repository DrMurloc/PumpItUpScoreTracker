using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ToolPageTests(E2EAppFixture fixture) : ToolPageBrowserTests(fixture)
{
    private ILocator Open => Picture.Locator(".stop[aria-current] .words b");

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task APressedStopChangesTheAddressAndKeepsThePictureAndBackAndForwardDoToo(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await Page.GotoAsync("/About");
        await OpenAsync(Address);
        await Expect(Open).ToHaveCountAsync(0);

        await PressAsync("What ran");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await IsAt($"{Address}/insights");
        await IsTheSamePicture();
        await Expect(Picture.Locator(".shows h2")).ToBeFocusedAsync();
        await Expect(Picture.Locator(".shows h2")).ToBeInViewportAsync();

        await Page.GoBackAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await IsAt(Address);
        await IsTheSamePicture();

        await Page.GoForwardAsync();
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await IsTheSamePicture();

        await Page.ReloadAsync();
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await Page.GoBackAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await Page.GoBackAsync();
        await IsAt("/About");
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public async Task APressOrAStepBackWhileTheConnectionIsLostStillShowsWhatTheAddressSays()
    {
        await using var line = new Relay(new Uri(Fixture.BaseUrl));
        await SignInAsync(await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = line.Address.ToString() }));
        await OpenAsync(Address);

        await Page.LoseTheLineAsync(line);
        await PressAsync("What ran");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await Expect(Page).ToHaveURLAsync($"{line.Address}{Address[1..]}/insights");

        await Page.UnrouteAllAsync();
        await OpenAsync(Address);
        await Page.LoseTheLineAsync(line);
        await PressAsync("Directory");
        await Expect(Page.GetByText("What the directory shows")).ToBeVisibleAsync();
        await Expect(Page).ToHaveURLAsync($"{line.Address}{Address[1..]}#directory");

        await Page.UnrouteAllAsync();
        await OpenAsync(Address);
        await PressAsync("What ran");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
        await Page.LoseTheLineAsync(line);
        await Page.GoBackAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Picture).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    [Trait("Verifies", "INSIGHT-010")]
    public async Task ASentLinkAndAnOldAddressOpenTheSameLine()
    {
        await OpenAsync($"{Address}/insights");
        await Expect(Open).ToHaveTextAsync("PIU Scores");

        await OpenAsync($"{Address}/Console");
        await IsAt($"{Address}/insights");
        await Expect(Open).ToHaveTextAsync("PIU Scores");
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-025")]
    [Trait("Verifies", "CONSOLE-013")]
    [InlineData("Integrated", "", "Only you can use this tool right now.")]
    [InlineData("ListingOnly", "#directory", "Not linked")]
    public async Task AMakerWithoutDiscordHasTheWayToLinkItOnceAtEverySize(string kind, string line, string says)
    {
        await using var context = await Fixture.DbContextFactory.CreateDbContextAsync();
        await context.Database.ExecuteSqlAsync($"DELETE FROM [scores].[ExternalLogin]; UPDATE [scores].[Tool] SET [Kind] = {kind};");
        await OpenAsync(Address + line);
        await Expect(Page.GetByText(says, new PageGetByTextOptions { Exact = true })).ToBeVisibleAsync();

        foreach (var (width, height) in new[] { (1280, 820), (750, 740), (390, 844) })
        {
            await Page.SetViewportSizeAsync(width, height);
            await Expect(Page.Locator("a[data-discord]:visible")).ToHaveCountAsync(1);
        }
    }

    [Theory]
    [Trait("Verifies", "INSIGHT-008")]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task ATableOfDaysThatFitsHasNothingToScrollThoughADeliveryFailed(int width, int height)
    {
        await using (var context = await Fixture.DbContextFactory.CreateDbContextAsync())
            await context.Database.ExecuteSqlAsync($"""
                INSERT INTO [scores].[WebhookDelivery] ([Id], [ToolId], [UserId], [MixId], [Mode], [DeliveryId], [QueuedAt], [Attempt], [Status], [RemoteStatusCode], [FailureReason], [IsTest])
                SELECT NEWID(), {Tool}, {Maker}, {MixIds.For(MixEnum.Phoenix2)}, 'ScorePush', CONCAT('d-', [value]), SYSDATETIMEOFFSET(), 1, IIF([value] = 0, 'Failed', 'Succeeded'), IIF([value] = 0, 500, 200), IIF([value] = 0, 'ServerError', 'None'), 0 FROM GENERATE_SERIES(0, 3)
                """);
        await Page.SetViewportSizeAsync(width, height);
        await OpenAsync(Address);

        await Page.GetByText("Day by day").ClickAsync();
        await Expect(Page.Locator(".tp-days td > a").First).ToBeVisibleAsync();

        Assert.Equal(0, await Page.Locator(".tp-days .piu-tablebox > .scroll").EvaluateAsync<int>("table => table.scrollWidth - table.clientWidth"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-003")]
    public async Task AMakerWithOneToolLandsOnItsPageAndBackLeadsToWhereTheyCameFrom()
    {
        await Page.GotoAsync("/About");
        await Page.GotoAsync("/Developers");
        await Expect(Picture).ToBeVisibleAsync();
        await IsAt(Address);

        await Page.GoBackAsync();
        await IsAt("/About");

        await OpenAsync(Address);
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "More" }).ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Make another tool" }).ClickAsync();
        await Expect(Page.GetByText("I have read these, and my tool follows them.")).ToBeVisibleAsync();
        await IsAt("/Developers?new");
    }

    [Theory]
    [InlineData(1280, 820)]
    [InlineData(750, 740)]
    [InlineData(390, 844)]
    public async Task TheGreyPictureIsAsTallAsTheOneThatComes(int width, int height)
    {
        await Page.SetViewportSizeAsync(width, height);
        await Page.AddInitScriptAsync("""
            new MutationObserver(() => {
                const grey = document.querySelector('.tp-waits');
                if (grey) window.greyHeight = grey.getBoundingClientRect().height;
            }).observe(document, { subtree: true, childList: true });
            """);

        await OpenAsync(Address);

        var grey = await Page.EvaluateAsync<double>("() => window.greyHeight");
        var real = await Page.EvaluateAsync<double>("""
            () => {
                const parts = [...document.querySelectorAll('.piu-linemap :is(.stop, .strand)')].map(part => part.getBoundingClientRect());
                return Math.max(...parts.map(part => part.bottom)) - Math.min(...parts.map(part => part.top));
            }
            """);
        Assert.InRange(grey, real - 24, real + 24);
    }
}
