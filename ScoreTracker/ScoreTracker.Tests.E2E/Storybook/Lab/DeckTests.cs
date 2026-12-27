using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DeckTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Reel = "#reel .rail";

    private const string WhatTheMiddleHolds = """
        rail => {
          const box = rail.getBoundingClientRect(), middle = box.left + box.width / 2, far = key => { const at = key.getBoundingClientRect(); return Math.abs(at.left + at.width / 2 - middle); };
          const key = [...rail.children].reduce((a, b) => far(b) < far(a) ? b : a); return `${key.dataset.key} ${far(key) < 1 ? 'in the middle' : `${far(key).toFixed(1)} beside it`}, ${rail.querySelector('[aria-selected=true]').dataset.key} open`;
        }
        """;

    private const string NotesWhatOpens = """
        document.addEventListener('DOMContentLoaded', () => {
          window.opened = []; window.rolled = 0; document.addEventListener('scroll', e => { if (e.target.matches?.('.rail')) window.rolled++; }, true);
          new MutationObserver(all => { for (const { target } of all) if (target.closest('#reel') && target.getAttribute('aria-selected') === 'true') window.opened.push(target.dataset.key); })
            .observe(document, { subtree: true, attributes: true, attributeFilter: ['aria-selected'] });
        });
        """;

    private ILocator Rail => Page.Locator(Reel);

    private ILocator Heard => Page.Locator("#heard");

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMouseThatDragsTheReelOpensEachChartInTheMiddleAndItSettlesOnOne(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);
        var box = (await Rail.BoundingBoxAsync())!;
        var (x, y) = (box.X + 300, box.Y + box.Height / 2);

        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x - 200, y, new MouseMoveOptions { Steps = 20 });
        await ExpectOpenInTheReelAsync("d20", resting: false);
        await StopHereAsync(x - 200, y);
        await Page.Mouse.UpAsync();

        await ExpectOpenInTheReelAsync("d20");
        Assert.Equal(["d21", "s20", "d20"], await OpenedAsync());
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AReelWhosePositionIsMovedOpensEachChartInTheMiddleAndComesToRestOnOne(Engine engine)
    {
        await OpenAsync("Decks", engine, true, NotesAsync);

        await Rail.EvaluateAsync("async rail => { for (let i = 0; i < 6; i++) { rail.scrollLeft += 60; await new Promise(requestAnimationFrame); await new Promise(requestAnimationFrame); } }");

        await ExpectOpenInTheReelAsync("s18");
        Assert.Equal(["d21", "s20", "d20", "s19", "d19", "s18"], await OpenedAsync());
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.rolled"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-027")]
    public async Task AFingerThatFlicksTheReelLetsItRollAndItComesToRestOnAChart()
    {
        await OpenAsync("Decks", Engine.Chrome, true, NotesAsync);
        var box = (await Rail.BoundingBoxAsync())!;

        await FlickAsync(box.X + 320, box.Y + box.Height / 2, -150, 100);

        await Page.WaitForFunctionAsync("() => window.opened.length > 3");
        await Page.WaitForFunctionAsync($"() => /^(\\w+) in the middle, \\1 open$/.test(({WhatTheMiddleHolds})(document.querySelector('{Reel}')))");
        var opened = await OpenedAsync();
        Assert.Equal(opened.Distinct(), opened);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnAJacketBringsItToTheMiddle(Engine engine)
    {
        await OpenAsync("Decks", engine, true);
        await ExpectOpenInTheReelAsync("s21");

        await Key("s20").ClickAsync();
        await ExpectOpenInTheReelAsync("s20");
        await Key("s22").ClickAsync();

        await ExpectOpenInTheReelAsync("s22");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePageHearsOnceWhereItCameToRestAndCanOpenAChartItself(Engine engine)
    {
        await OpenAsync("LiveDecks", engine, true);
        await Rail.FocusAsync();
        await Key("s21").FocusAsync();
        for (var i = 0; i < 3; i++) await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Heard).ToHaveTextAsync("d20");
        await ExpectOpenInTheReelAsync("d20");

        await PressAsync("elsewhere");

        await ExpectOpenInTheReelAsync("d16");
        await Expect(Heard).ToHaveTextAsync("d20");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AChartThatIsSwitchedOffIsASpineThatTheReelAndTheKeysPassByAndAPressOpens(Engine engine)
    {
        await OpenAsync("Decks?of=rivals", engine, true);
        Assert.Equal(12, (await Key("s20").BoundingBoxAsync())!.Width);

        await Key("d21").ClickAsync();
        await ExpectOpenInTheReelAsync("d21");
        await Page.Keyboard.PressAsync("ArrowRight");
        await ExpectOpenInTheReelAsync("s19");
        await Key("d20").ClickAsync();
        await ExpectOpenInTheReelAsync("d20");
        await Page.Keyboard.PressAsync("ArrowLeft");

        await ExpectOpenInTheReelAsync("d21");
    }

    private ILocator Key(string id) => Page.Locator($"{Reel} > [data-key={id}]");

    private static Task NotesAsync(IPage page) => page.AddInitScriptAsync(NotesWhatOpens);

    private Task<string[]> OpenedAsync() => Page.EvaluateAsync<string[]>("window.opened");

    private Task ExpectOpenInTheReelAsync(string id, bool resting = true) => resting
        ? Page.WaitForFunctionAsync($"is => ({WhatTheMiddleHolds})(document.querySelector('{Reel}')) === is", $"{id} in the middle, {id} open")
        : Expect(Key(id)).ToHaveAttributeAsync("aria-selected", "true");

    private async Task StopHereAsync(float x, float y)
    {
        await FramesAsync(10);
        for (var i = 0; i < 6; i++) await Page.Mouse.MoveAsync(x, y + i % 2);
    }

    private async Task FlickAsync(float x, float y, float by, int milliseconds)
    {
        const int steps = 10;
        var hand = await Page.Context.NewCDPSessionAsync(Page);
        var from = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
        var moves = new List<Task> { TouchAsync("touchStart", 0, x) };
        for (var i = 1; i <= steps; i++) moves.Add(TouchAsync("touchMove", milliseconds * i / steps, x + by * i / steps));
        moves.Add(TouchAsync("touchEnd", milliseconds + 1));
        await Task.WhenAll(moves);
        await hand.DetachAsync();
        return;

        Task TouchAsync(string type, int after, float? at = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type, ["timestamp"] = from + after / 1000d,
            ["touchPoints"] = at == null ? Array.Empty<object>() : [new Dictionary<string, object> { ["x"] = at.Value, ["y"] = y }]
        });
    }
}
