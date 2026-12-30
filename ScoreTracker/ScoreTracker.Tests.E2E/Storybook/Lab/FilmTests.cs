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

    private IFrame Player => Page.Frames.Single(frame => frame.Url.StartsWith(YouTube, StringComparison.Ordinal));

    private ILocator Slider => Page.GetByRole(AriaRole.Slider);

    private ILocator Mark => Page.Locator(".piu-song > [data-video] > .now");

    [Theory]
    [Trait("Verifies", "CHARTKIT-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task NothingIsAskedOfYouTubeBeforeAPressAndThenItPlaysWhereThePictureWasFromThePagesSecond(Engine engine)
    {
        await OpenWithAMadeUpPlayerAsync(engine);
        await RedrawAsync();
        Assert.DoesNotContain(Asked, address => address.StartsWith(YouTube, StringComparison.Ordinal));
        var picture = (await Page.Locator("#film > .screen").BoundingBoxAsync())!;

        await Page.Mouse.ClickAsync(picture.X + 12, picture.Y + 12);

        await Expect(Page.Locator("#film .reel[data-state=playing]")).ToHaveCountAsync(1);
        await Page.EvaluateAsync("document.querySelector('iframe').isTheOne = true");
        await RedrawAsync();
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
        await Page.Locator(".piu-walk").ClickAsync();
        await Expect(Button("Watch Altale")).ToBeVisibleAsync();
        await Expect(Frames).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task OneThatWasAskedForAlreadyStartsByItselfAndWithoutAConnectionItSaysSoInstead()
    {
        await OpenWithAMadeUpPlayerAsync(Engine.Chrome, "FilmThatPlays");
        await ExpectOnlyAsync("odin");
        await Button("Close video").ClickAsync();
        await Page.Context.SetOfflineAsync(true);

        await Button("Watch Odin").ClickAsync();
        await Expect(Page.GetByText("No connection. Press again when you’re back.")).ToBeVisibleAsync();
        await Expect(Frames).ToHaveCountAsync(0);

        await Page.Context.SetOfflineAsync(false);
        await Expect(Page.GetByText("No connection.")).ToBeHiddenAsync();
        await Button("Watch Odin").ClickAsync();
        await ExpectOnlyAsync("odin");
    }

    [Theory]
    [Trait("Verifies", "CHARTKIT-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnTheLineStartsTheVideoThereAndThenMovesItAndTheLineShowsWhereItIs(Engine engine)
    {
        await OpenWithAMadeUpPlayerAsync(engine);

        await PressTheLineAsync(.5f);
        await Expect(Page.Locator("iframe[src$='&start=72']")).ToHaveCountAsync(1);
        await ExpectTheMarkAsync(59.6);

        await PressTheLineAsync(.25f);
        await ExpectToldAsync("seekTo 42.4 true", "playVideo");
        await ExpectTheMarkAsync(30);

        await Player.EvaluateAsync("isAt(48.4)");
        await ExpectTheMarkAsync(36);

        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Hardest 1:00" }).ClickAsync();
        await ExpectToldAsync("seekTo 69.4 true", "playVideo");

        await Button("Close video").ClickAsync();
        await Expect(Mark).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-002")]
    public async Task TheArrowKeysMoveFiveSecondsAtATimeAndAVideoThatPlaysGoesAlong()
    {
        await OpenWithAMadeUpPlayerAsync(Engine.Chrome);
        await Slider.FocusAsync();
        foreach (var _ in Enumerable.Range(0, 3)) await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(Slider).ToHaveAttributeAsync("aria-valuetext", "0:10");
        await Expect(Frames).ToHaveCountAsync(0);

        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.Locator("iframe[src$='&start=22']")).ToHaveCountAsync(1);
        await ExpectTheMarkAsync(9.6);
        await Player.EvaluateAsync("isAt(52.4)");
        await ExpectTheMarkAsync(40);

        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectToldAsync("seekTo 57.4 true", "playVideo");
        await Expect(Slider).ToHaveAttributeAsync("aria-valuetext", "0:45");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatDoesNotFitUnderTheBarsStepsAsideWholeAndTheSkillFirst(Engine engine)
    {
        await OpenAsync("Films", engine);

        var rows = await Page.EvaluateAsync<string[]>("""
            async () => {
              await document.fonts.ready;
              const box = document.getElementById('row'), row = box.querySelector('.spots'), whole = part => part.checkVisibility() && part.getBoundingClientRect().bottom <= part.parentElement.getBoundingClientRect().bottom + 2;
              return [[700, 'You 1:23'], [400, 'You 1:23'], [400, 'In a language with longer words 1:23']].map(([width, you]) => {
                box.style.width = `${width}px`; row.querySelector('.mine > span').textContent = you;
                const seen = [...row.querySelectorAll('.spot > span:not(.why), .why > small, .mine > span, .end')].filter(whole), at = seen.map(part => part.getBoundingClientRect()), fits = at.every((part, i) => part.right <= (at[i + 1]?.left ?? row.getBoundingClientRect().right + 1));
                return `${fits ? '' : 'over each other: '}${seen.map(part => part.textContent).join(', ')}`;
              });
            }
            """);

        Assert.Equal(new[] { "Hardest 1:46, Anchor Run, Runs often end 0:34, You 1:23, 2:00", "Hardest 1:46, Runs often end 0:34, You 1:23", "Hardest 1:46, Runs often end 0:34" }, rows);
    }

    [Fact]
    public async Task JGoesToTheNextChartUnlessSomebodyIsTypingOrADialogIsOpen()
    {
        await OpenWithAMadeUpPlayerAsync(Engine.Chrome);
        await Box("word").FocusAsync();
        await Page.Keyboard.PressAsync("j");
        await Expect(Box("word")).ToHaveValueAsync("j");
        await Box("word").BlurAsync();
        await OpenDialogAsync("box");
        await Page.Keyboard.PressAsync("j");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("box");
        await RedrawAsync();
        await Expect(Button("Watch Odin")).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("j");

        await Expect(Button("Watch Altale")).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-003")]
    public async Task AnotherGoalHasItsWordsUnderTheRowAndTheArrowKeysMoveAlong()
    {
        await OpenWithAMadeUpPlayerAsync(Engine.Chrome);
        var words = Page.Locator(".piu-goals .takes:visible > .need");
        await Expect(words).ToHaveTextAsync("4 Greats from SSS");

        await Page.GetByRole(AriaRole.Radio, new PageGetByRoleOptions { Name = "SSS+, 15 Greats" }).ClickAsync();
        await Expect(words).ToHaveTextAsync("15 Greats from SSS+");
        await RedrawAsync();
        await Expect(words).ToHaveTextAsync("15 Greats from SSS+");

        await Page.Keyboard.PressAsync("ArrowLeft");
        await Expect(words).ToHaveTextAsync("11 Greats from Rocío");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADialogsTwoColumnsScrollByThemselvesAndOnAPhoneAsOne(Engine engine)
    {
        await OpenAsync("LiveFilms", engine);
        await OpenDialogAsync("wide");
        Assert.Equal(new[] { 1080, 752, 0, 1, 1 }, await HowTheColumnsLieAsync());
        await Page.CloseAsync();

        await OpenAsync("LiveFilms", engine, phone: true);
        await OpenDialogAsync("wide");
        Assert.Equal(new[] { 390, 760, 1, 0, 0 }, await HowTheColumnsLieAsync());
    }

    private Task<int[]> HowTheColumnsLieAsync() => Page.EvaluateAsync<int[]>("""
        () => {
          const box = document.getElementById('wide'), body = box.querySelector('.body'), scrolls = each => { each.scrollTop = 40; return each.scrollTop === 40 ? 1 : 0; };
          return [box.offsetWidth, box.offsetHeight, ...[body, ...body.children].map(scrolls)];
        }
        """);

    private Task OpenWithAMadeUpPlayerAsync(Engine engine, string what = "LiveFilms") => OpenAsync(what, engine, before: page => page.RouteAsync($"{YouTube}**",
        route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = MadeUpPlayer })));

    private async Task PressTheLineAsync(float part)
    {
        var line = (await Slider.BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(line.X + line.Width * part, line.Y + line.Height / 2);
    }

    private Task ExpectTheMarkAsync(double second) => Page.WaitForFunctionAsync("""
        second => { const mark = document.querySelector('.piu-song > [data-video] > .now'); return !mark.hidden && Math.abs(parseFloat(mark.style.left) - second / 1.2) < .01; }
        """, second);

    private async Task ExpectToldAsync(params string[] commands)
    {
        await Player.WaitForFunctionAsync("many => heard.length >= many", commands.Length);
        Assert.Equal(commands, await Player.EvaluateAsync<string[]>("heard.splice(0)"));
    }

    private async Task ExpectOnlyAsync(string film)
    {
        await Expect(Page.Locator($"iframe[src*='/{film}?']")).ToBeVisibleAsync();
        await Expect(Frames).ToHaveCountAsync(1);
    }
}
