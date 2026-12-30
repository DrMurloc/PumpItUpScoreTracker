using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class FilmTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string YouTube = "https://www.youtube.com/";

    private const string MadeUpPlayer = """
                                        <!doctype html><title>A made-up player</title><script>
                                          window.heard = [];
                                          window.isAt = second => parent.postMessage(JSON.stringify({ event: 'infoDelivery', info: { currentTime: second, playerState: 1 } }), '*');
                                          addEventListener('message', e => {
                                            const { event, func, args } = JSON.parse(e.data);
                                            if (event === 'command') heard.push([func, ...args].join(' ')); else if (!window.greeted) { window.greeted = true; isAt(+new URLSearchParams(location.search).get('start')); }
                                          });
                                        </script>
                                        """;

    private ILocator Frames => Page.Locator("iframe");

    [Theory]
    [Trait("Verifies", "CHARTKIT-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task NothingIsAskedOfYouTubeBeforeAPressAndThenItPlaysWhereThePictureWasFromThePagesSecond(Engine engine)
    {
        await OpenWithAMadeUpPlayerAsync(engine);
        await TicksAsync(2);
        Assert.DoesNotContain(Asked, address => address.StartsWith(YouTube, StringComparison.Ordinal));
        var picture = (await Page.Locator("#film > .screen").BoundingBoxAsync())!;

        await Page.Mouse.ClickAsync(picture.X + 12, picture.Y + 12);

        await Expect(Page.Locator("#film .reel[data-state=playing]")).ToHaveCountAsync(1);
        await Page.EvaluateAsync("document.querySelector('iframe').isTheOne = true");
        await TicksAsync(2);
        Assert.Equal(["https://www.youtube.com/embed/odin?autoplay=1&enablejsapi=1&playsinline=1&start=73"], Asked.Where(address => address.StartsWith(YouTube, StringComparison.Ordinal)));
        Assert.True(await Page.EvaluateAsync<bool>("document.querySelector('iframe').isTheOne"));
        var frame = (await Frames.BoundingBoxAsync())!;
        Assert.Equal((picture.X, picture.Y, picture.Width, picture.Height), (frame.X, frame.Y, frame.Width, frame.Height));
    }

    [Fact]
    public async Task OnePlaysAtATimeAndItStopsWithItsDialogAndWithTheNextChart()
    {
        await OpenWithAMadeUpPlayerAsync(Engine.Chrome);
        await Button("Watch Odin").ClickAsync();
        await ExpectOnlyAsync("odin");

        await OpenDialogAsync("box");
        await Button("Watch INFINITY").ClickAsync();
        await ExpectOnlyAsync("infinity");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Frames).ToHaveCountAsync(0);

        await Button("Watch Odin").ClickAsync();
        await ExpectOnlyAsync("odin");
        await PressAsync("next");
        await Expect(Button("Watch Altale")).ToBeVisibleAsync();
        await Expect(Frames).ToHaveCountAsync(0);
    }

    private Task OpenWithAMadeUpPlayerAsync(Engine engine) => OpenAsync("LiveFilms", engine, before: page => page.RouteAsync($"{YouTube}**",
        route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = MadeUpPlayer })));

    private async Task ExpectOnlyAsync(string film)
    {
        await Expect(Page.Locator($"iframe[src*='/{film}?']")).ToBeVisibleAsync();
        await Expect(Frames).ToHaveCountAsync(1);
    }
}
