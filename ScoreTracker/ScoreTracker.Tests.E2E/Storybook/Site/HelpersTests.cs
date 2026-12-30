using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class HelpersTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "SIGNIN-012")]
    [InlineData(Engine.Chrome)]
    public async Task ASignInIsMadeAgainByAskingItsOwnAddressForIt(Engine engine)
    {
        await OpenAsync("Rows", engine);
        var asked = new List<string>();
        await Page.RouteAsync("**/Logout/**", route =>
        {
            asked.Add($"{route.Request.Method} {new Uri(route.Request.Url).PathAndQuery}");
            return route.FulfillAsync(new RouteFulfillOptions { Status = 200 });
        });

        await Page.EvaluateAsync("async () => (await import('/js/helpers.js')).refreshLogin()");

        Assert.Equal(["GET /Logout/Refresh"], asked);
    }

    [Theory]
    [Trait("Verifies", "CLINK-007")]
    [InlineData(Engine.Chrome)]
    public async Task ALinkInACommentThatIsNotTrustedAsksWithEitherButtonAndOpensNothing(Engine engine)
    {
        await OpenAsync("LiveUnknownLink", engine);
        var opened = new List<string>();
        Page.Context.Page += (_, page) => opened.Add(page.Url);
        var link = Page.Locator("#comment a");

        await link.ClickAsync(new LocatorClickOptions { Button = MouseButton.Middle });
        await Assertions.Expect(Box("asked")).ToHaveTextAsync("https://stepcharts.example.net/x 1");
        await link.ClickAsync();
        await Assertions.Expect(Box("asked")).ToHaveTextAsync("https://stepcharts.example.net/x 2");

        Assert.Empty(opened);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task AFileOfTheServersIsSavedUnderItsName(Engine engine)
    {
        await OpenAsync("LiveDownload", engine);

        var saved = await Page.RunAndWaitForDownloadAsync(() => Button("Save it").ClickAsync());

        Assert.Equal("scores.csv", saved.SuggestedFilename);
        Assert.Equal(["Song,Score", "Odin,987654"], await File.ReadAllLinesAsync(await saved.PathAsync()));
    }
}
