using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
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
}
