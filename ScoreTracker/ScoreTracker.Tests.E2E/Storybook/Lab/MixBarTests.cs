using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class MixBarTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int Steps = 8;
    private const int Rests = 130;

    private const string WhatIsOn = "() => [...document.querySelectorAll('#bar .stop[data-on]')].map(stop => stop.dataset.stop).join(' ')";

    private ILocator Bar => Box("bar");

    private ILocator Strip => Bar.Locator(".strip");

    private ILocator Glass => Bar.Locator(".glass");

    private ILocator Heard => Box("heard");

    [Theory]
    [Trait("Verifies", "MIXKIT-008")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    public async Task TheListFollowsTheThumbAndNoAnswerMovesIt(Engine engine, bool phone)
    {
        await OpenAsync("LiveMixBar", engine, phone);
        await using var hand = await Hand.OfAsync(Page, engine, phone);
        Server.Waits();

        await StopTheClockAsync();

        await MoveToAsync(hand, "Zero", isDown: true);
        await RestAsync(hand, "Nx2");
        await Expect(Heard).ToHaveTextAsync("Nx2 rests");
        await RestAsync(hand, "Fiesta");
        await Expect(Heard).ToHaveTextAsync("Nx2 rests | Fiesta rests");
        await Expect(Box("stopped")).ToHaveTextAsync("1");

        await MoveToAsync(hand, "XX");
        await Page.EvaluateAsync($"() => {{ window.seen = []; new MutationObserver(() => window.seen.push(({WhatIsOn})())).observe(document.getElementById('bar'), {{ subtree: true, attributes: true }}); }}");
        Server.AnswersSoFar();
        await Expect(Box("list")).ToHaveTextAsync("Fiesta");
        await RedrawAsync();
        Assert.Equal("XX", await OnAsync());
        Assert.All(await Page.EvaluateAsync<string[]>("window.seen"), on => Assert.Equal("XX", on));
        await Expect(Strip).ToHaveAttributeAsync("aria-valuetext", "XX, 4,000 charts");

        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("Nx2 rests | Fiesta rests | XX");
        await Server.IsAskedAsync();
        Assert.Equal("XX", await OnAsync());
        Server.AnswersSoFar();
        await Expect(Box("list")).ToHaveTextAsync("XX");
        await Expect(Box("stopped")).ToHaveTextAsync("1");
        Assert.Equal("XX", await OnAsync());
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task LettingGoWhereTheThumbRestedGoesOnWithItsQuestion()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome, phone: true);
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        Server.Waits();
        await StopTheClockAsync();

        await MoveToAsync(hand, "Zero", isDown: true);
        await Expect(Glass).ToContainTextAsync("Zero 310 charts Slide, or hold for a stretch");
        await RestAsync(hand, "Nx2");
        await Expect(Heard).ToHaveTextAsync("Nx2 rests");
        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("Nx2 rests | Nx2");

        Server.AnswersSoFar();
        await Expect(Box("list")).ToHaveTextAsync("Nx2");
        await Expect(Box("stopped")).ToHaveTextAsync("0");
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task AThumbThatHoldsStillPullsAStretchAndThePageHearsOfTheReleaseOnce()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome, phone: true);
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        await Expect(Glass).ToBeHiddenAsync();

        await MoveToAsync(hand, "Nx", isDown: true);
        await Expect(Glass).ToContainTextAsync("NX / New Xenesis 460 charts Now slide to the other end");
        await SlideAsync(hand, "Nx", "Rise");
        Assert.Equal("Nx Nx2 NxAbsolute Fiesta FiestaEx Fiesta2 Prime Prime2 XX Phoenix Phoenix2", await OnAsync());
        await SlideAsync(hand, "Rise", "Fiesta2");
        await Expect(Glass).ToContainTextAsync("NX to Fiesta 2 6 mixes");
        await hand.UpAsync();

        await Expect(Heard).ToHaveTextAsync(new Regex(@"^[^|]+ rests( \| [^|]+ rests)* \| Nx-Fiesta2$"));
        await Expect(Box("list")).ToHaveTextAsync("Nx-Fiesta2");
        await Expect(Glass).ToBeHiddenAsync();
        Assert.Equal("Nx Nx2 NxAbsolute Fiesta FiestaEx Fiesta2", await OnAsync());
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task AFingerThatMovesUpScrollsThePageAndPicksNothing()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome, phone: true);
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        var (x, y) = await AtAsync("Nx");
        await StopTheClockAsync();

        await hand.DownAsync(x, y);
        for (var step = 1; step <= 10; step++) await hand.MoveAsync(x + step, y - 20 * step);
        await hand.UpAsync();

        await Page.WaitForFunctionAsync("scrollY > 100");
        await RedrawAsync();
        await Expect(Heard).ToHaveTextAsync("");
        Assert.Equal("Phoenix2", await OnAsync());
        await Expect(Glass).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATapPicksAMix(Engine engine)
    {
        await OpenAsync("LiveMixBar", engine, phone: true);
        var (x, y) = await AtAsync("Nx2");
        await StopTheClockAsync();

        await Page.Touchscreen.TapAsync(x, y);

        await Expect(Heard).ToHaveTextAsync("Nx2");
        await Expect(Box("list")).ToHaveTextAsync("Nx2");
        Assert.Equal("Nx2", await OnAsync());
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMousePullsAnEndAndAStretchStaysOnItsSide(Engine engine)
    {
        await OpenAsync("LiveMixBar", engine);

        await PullAsync("first", "Fiesta2");
        await Expect(Heard).ToHaveTextAsync(new Regex(@"(^|\| )Fiesta2-Phoenix2$"));
        await PullAsync("last", "XX");
        await Expect(Heard).ToHaveTextAsync(new Regex(@"\| Fiesta2-XX$"));
        await PullAsync("last", "Infinity");
        await Expect(Heard).ToHaveTextAsync(new Regex(@"\| Fiesta2-Phoenix2$"));

        await Bar.GetByText("American").ClickAsync();
        await Expect(Heard).ToHaveTextAsync(new Regex(@"\| Pro-Infinity$"));
        await PullAsync("first", "Nx");
        await Expect(Heard).ToHaveTextAsync(new Regex(@"\| Rise-Infinity$"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-008")]
    public async Task TheKeysWalkAndMakeAStretch()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome);
        await Strip.FocusAsync();
        await StopTheClockAsync();
        foreach (var (key, on) in new[] { ("ArrowRight", "Rise"), ("ArrowUp", "RiseArcade"), ("ArrowRight", "Infinity"), ("ArrowRight", "Infinity"), ("ArrowLeft", "RiseArcade"), ("Home", "FirstDanceFloor"), ("ArrowDown", "FirstDanceFloor"), ("End", "Phoenix2"), ("Shift+ArrowLeft", "Phoenix-Phoenix2"), ("Shift+ArrowLeft", "XX-Phoenix2"), ("Shift+ArrowRight", "Phoenix-Phoenix2"), ("ArrowLeft", "Phoenix"), ("Shift+ArrowRight", "Phoenix-Phoenix2"), ("Shift+ArrowRight", "Phoenix-Phoenix2"), ("Home", "FirstDanceFloor"), ("Escape", "Phoenix2") }) await PressAndExpectAsync(key, on);

        foreach (var (key, on) in new[] { ("ArrowRight", "Rise"), ("Shift+ArrowRight", "Rise-RiseArcade"), ("Shift+ArrowRight", "Rise-Pro"), ("ArrowRight", "Infinity") }) await PressAndExpectAsync(key, on);
        await Bar.Locator(".fams").GetByText("American").ClickAsync();
        await Expect(Box("looked")).ToHaveTextAsync("Pro-Infinity");
        await Strip.FocusAsync();
        await PressAndExpectAsync("ArrowLeft", "RiseArcade");
        await PressAndExpectAsync("End", "Phoenix2");

        await Expect(Heard).Not.ToContainTextAsync("rests");
        await Page.Keyboard.DownAsync("ArrowLeft");
        await Page.Clock.RunForAsync(Rests);
        await Expect(Heard).ToHaveTextAsync(new Regex(@"\| Phoenix rests$"));
        await Page.Keyboard.UpAsync("ArrowLeft");
        await Expect(Heard).ToHaveTextAsync(new Regex(@"\| Phoenix rests \| Phoenix$"));
        await Page.Keyboard.PressAsync("Tab");
        await ExpectFocusAsync("You");
        await Page.Keyboard.PressAsync("Tab");
        await ExpectFocusAsync("Phoenix");
        await Page.Keyboard.PressAsync("Tab");
        await ExpectFocusAsync("search");
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-007")]
    public async Task YouAndAPressShowBeforeThePageHasHeard()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome);
        Line.Hold();

        await Bar.Locator(".you").ClickAsync();
        await Expect(Bar.Locator("[data-stop=Phoenix] > .p")).ToBeVisibleAsync();
        await Expect(Bar.Locator("[data-stop=Phoenix] > .n")).ToBeHiddenAsync();
        await Bar.Locator(".fams").GetByText("Fiesta", new LocatorGetByTextOptions { Exact = true }).ClickAsync();
        await Expect(Bar.Locator(".way")).ToHaveTextAsync(new Regex("^Fiesta.*not played$"));
        Assert.Equal("Fiesta FiestaEx Fiesta2", await OnAsync());
        Line.LetGo();

        await Expect(Box("you")).ToHaveTextAsync("True");
        await Expect(Heard).ToHaveTextAsync("Fiesta-Fiesta2");
        await Expect(Bar.Locator(".here")).ToHaveTextAsync(new Regex("^Fiesta.*not played$"));
        await PressAsync("all");
        await Expect(Bar.Locator(".here")).ToHaveTextAsync("Since Exceed 2, on 6 mixes");
        await Expect(Bar.Locator(".stop[data-on]")).ToHaveCountAsync(33);
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItTakesTheRoomThereIsWithEveryMixInIt(Engine engine)
    {
        await OpenAsync("LiveMixBar", engine, phone: true);
        var (x, y) = await AtAsync("Fiesta2");
        await StopTheClockAsync();
        await Page.Touchscreen.TapAsync(x, y);
        await Expect(Heard).ToHaveTextAsync("Fiesta2");
        await Expect(Bar.Locator(".stop > span:visible, .fam:visible")).ToHaveCountAsync(0);
        await ExpectEveryMixInsideAsync(390, 800);

        await Page.SetViewportSizeAsync(844, 340);
        var box = (await Bar.BoundingBoxAsync())!;
        Assert.Equal(844, box.X + box.Width);
        Assert.InRange(box.Width, 40, 80);
        Assert.True(box.Height > 200);
        Assert.Equal("Fiesta2", await OnAsync());
        Assert.True((await AtAsync("Phoenix2")).Y < (await AtAsync("Nx")).Y);
        await ExpectEveryMixInsideAsync(844, 340);

        await Page.SetViewportSizeAsync(960, 700);
        await Expect(Bar.Locator(".stop > span:visible")).ToHaveCountAsync(33);
        await Expect(Bar.Locator(".fam:visible")).ToHaveCountAsync(9);
        Assert.Equal("Fiesta2", await OnAsync());
        await ExpectEveryMixInsideAsync(960, 700);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-009")]
    public async Task AtTheRightEdgeASlideGoesUpAndDown()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome, phone: true);
        await Page.SetViewportSizeAsync(844, 340);
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        await AtAsync("Nx");
        await StopTheClockAsync();

        await MoveToAsync(hand, "Nx", isDown: true);
        await SlideAsync(hand, "Nx", "XX");
        await hand.UpAsync();

        await Expect(Box("looked")).ToHaveTextAsync("XX");
    }

    [Fact]
    public async Task WhereTheOldMixesNeedTheWordsRoomTheBarsGetLower()
    {
        await OpenAsync("LiveMixBar", Engine.Chrome, phone: true);
        const string high = "() => document.querySelector('#bar [data-stop=Phoenix2] > .bar').getBoundingClientRect().height";
        await Page.WaitForFunctionAsync($"({high})() > 35");

        await PressAsync("search");

        await Page.WaitForFunctionAsync("""
            () => { const words = document.querySelector('#bar .sky').getBoundingClientRect(), bars = [...document.querySelectorAll('#bar .stop')].filter(stop => stop.getBoundingClientRect().left < words.right);
              return bars.length > 3 && bars.every(stop => stop.querySelector('.bar').getBoundingClientRect().top > words.bottom); }
            """);
        await Page.WaitForFunctionAsync($"({high})() > 5 && ({high})() < 28");
    }

    private async Task PressAndExpectAsync(string key, string on)
    {
        await Page.Keyboard.PressAsync(key);
        await Expect(Box("looked")).ToHaveTextAsync(on);
    }

    private async Task ExpectEveryMixInsideAsync(int width, int height)
    {
        await Expect(Bar.Locator(".stop")).ToHaveCountAsync(33);
        Assert.True(await Bar.EvaluateAsync<bool>("(bar, [width, height]) => [...bar.querySelectorAll('.stop')].every(stop => { const { left, right, top, bottom } = stop.getBoundingClientRect(); return left >= 0 && top >= 0 && right <= width && bottom <= Math.max(height, innerHeight) && right > left && bottom > top; })", new[] { width, height }));
    }

    private async Task PullAsync(string end, string to)
    {
        await RedrawAsync();
        var grip = (await Bar.Locator($".grip[data-end={end}]").BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(grip.X + grip.Width / 2, grip.Y + grip.Height / 2);
        await Page.Mouse.DownAsync();
        var (x, y) = await AtAsync(to);
        await Page.Mouse.MoveAsync(x, y, new MouseMoveOptions { Steps = Steps });
        await Page.Mouse.UpAsync();
        await UntilThePageHasHeardAsync();
    }

    private async Task MoveToAsync(Hand hand, string mix, bool isDown = false)
    {
        var (x, y) = await AtAsync(mix);
        await (isDown ? hand.DownAsync(x, y) : hand.MoveAsync(x, y));
    }

    private async Task RestAsync(Hand hand, string mix)
    {
        await MoveToAsync(hand, mix);
        await Page.WaitForFunctionAsync($"mix => ({WhatIsOn})() === mix", mix);
        await Page.Clock.RunForAsync(Rests);
    }

    private async Task SlideAsync(Hand hand, string from, string to)
    {
        var (start, end) = (await AtAsync(from), await AtAsync(to));
        for (var step = 1; step <= Steps; step++) await hand.MoveAsync(start.X + (end.X - start.X) * step / Steps, start.Y + (end.Y - start.Y) * step / Steps);
    }

    private async Task<(float X, float Y)> AtAsync(string mix)
    {
        await Expect(Bar.Locator(".in[style*='--fits']")).ToHaveCountAsync(1);
        var stop = (await Bar.Locator($"[data-stop={mix}]").BoundingBoxAsync())!;
        return (stop.X + stop.Width / 2, stop.Y + stop.Height / 2);
    }

    private Task<string> OnAsync() => Page.EvaluateAsync<string>(WhatIsOn);
}
