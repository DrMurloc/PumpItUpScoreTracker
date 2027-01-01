using System.Globalization;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public abstract class LabTest(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    protected const string MessagesStandAHundredTimesLonger = "const now = performance.now.bind(performance); performance.now = () => now() / 100;";

    protected static readonly LocatorAssertionsToHaveCountOptions Patiently = new() { Timeout = 60_000 };

    protected static readonly TimeSpan LongerThanItEverTakes = StorybookFixture.LongerThanItEverTakes;

    private static readonly TimeSpan LaterThanABusyMachineIsWithIt = TimeSpan.FromSeconds(20);

    private readonly List<string> _asked = [];
    private readonly List<string> _broken = [];

    private protected Relay Line { get; private set; } = null!;

    private protected Server Server => Server.Behind(Line.Address);

    protected IPage Page { get; private set; } = null!;

    protected IReadOnlyList<string> Asked => _asked;

    protected ILocator Offline => Page.Locator("html[data-offline]");

    protected IReadOnlyList<(string Name, Func<string, Task> Go)> WaysOut =>
    [
        ("the X", id => Page.Locator($"#{id} > .head > .piu-iconbtn:last-child").ClickAsync()),
        ("Escape", _ => Page.Keyboard.PressAsync("Escape")),
        ("a press beside it", _ => Page.Mouse.ClickAsync(5, 300)),
        ("Back", _ => BackAsync()),
        ("its own button", id => Page.Locator($"#{id} > .foot > .piu-btn").ClickAsync())
    ];

    public Task InitializeAsync()
    {
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        Line = new Relay(storybook.Http.BaseAddress!);
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await Page.CloseAsync();
        await Page.Context.CloseAsync();
        Server.Forget(Line.Address);
        await Line.DisposeAsync();
        Assert.True(_broken.Count == 0, string.Join("\n", _broken));
    }

    protected async Task OpenAsync(string what, Engine engine, bool phone = false, Func<IPage, Task>? before = null, bool ownClipboard = false, bool wholeChrome = false, bool backButton = false)
    {
        Page = await storybook.BlankAsync(engine, new BrowserNewPageOptions
        {
            BaseURL = Line.Address.ToString(), ViewportSize = new ViewportSize { Width = phone ? 390 : 1280, Height = 800 }, IsMobile = phone, HasTouch = phone
        }, _ => { }, ownClipboard, wholeChrome, backButton);
        Page.PageError += (_, error) =>
        {
            if (error.Contains("ScoreTracker.Components", StringComparison.Ordinal)) _broken.Add(error);
        };
        await Page.AddInitScriptAsync("addEventListener('popstate', () => setTimeout(() => window.wentBack?.()))");
        await Page.AddInitScriptAsync("window.drops = 0; addEventListener('components-reconnect-state-changed', e => { if (e.detail.state !== 'hide') window.drops++; }, true)");
        if (before != null) await before(Page);
        await StorybookFixture.OpenWithItsFilesAsync(Page, () => Page.GotoAsync($"/Lab/{what}"));
        await UntilItStandsAsync();

        Line.EachWay = TimeSpan.FromMilliseconds(75);
        Page.Request += (_, request) =>
        {
            if (!new Uri(request.Url).AbsolutePath.StartsWith("/_", StringComparison.Ordinal)) _asked.Add(request.Url);
        };
    }

    protected async Task VisitAsync(string what)
    {
        await StorybookFixture.UntilItHasLoadedAsync(Page);
        await StorybookFixture.OpenWithItsFilesAsync(Page, () => Page.GotoAsync($"/Lab/{what}"));
        await UntilItStandsAsync();
    }

    protected async Task ReloadAsync()
    {
        await Page.ReloadAsync();
        await UntilItStandsAsync();
    }

    protected async Task UntilItStandsAsync()
    {
        if (new Uri(Page.Url).AbsolutePath.StartsWith("/Lab/Live", StringComparison.Ordinal))
        {
            await Expect(Box("redraws")).ToHaveCountAsync(1);
            await FramesAsync(2);
        }

        await Page.EvaluateAsync("() => document.fonts.ready.then(() => { })").WaitAsync(LongerThanItEverTakes);
    }

    protected async Task LoseTheLineAsync()
    {
        Line.Cut();
        await Expect(Offline).ToHaveCountAsync(1, Patiently);
    }

    protected async Task BringTheLineBackAsync()
    {
        Line.LetGo();
        Line.Restore();
        await Expect(Offline).ToHaveCountAsync(0, Patiently);
    }

    protected async Task UntilItIsHeardAsync(Func<Task> press, string by, string words)
    {
        while (true)
        {
            var drops = await Page.EvaluateAsync<int>("window.drops");
            await press();
            await Page.WaitForFunctionAsync("([by, words, drops]) => document.getElementById(by).textContent === words || window.drops > +drops", new[] { by, words, $"{drops}" });
            if (await Page.EvaluateAsync<int>("window.drops") == drops) return;
            await Expect(Offline).ToHaveCountAsync(0, Patiently);
            await RedrawAsync();
            if (await Box(by).InnerTextAsync() == words) return;
        }
    }

    protected Task StopTheClockAsync() => Page.Clock.PauseAtAsync(DateTime.UtcNow + LaterThanABusyMachineIsWithIt);

    protected ILocator Box(string id) => Page.Locator($"#{id}");

    protected ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

    protected Task PressAsync(string id) => Box(id).ClickAsync();

    protected async Task OpenDialogAsync(string id)
    {
        await PressAsync($"open-{id}");
        await ExpectOpenAsync(id);
        await Page.WaitForFunctionAsync("id => document.getElementById(id).contains(document.activeElement)", id);
        await StillAsync(Box(id));
    }

    protected static Task StillAsync(ILocator box) => box.EvaluateAsync(
        "async box => { await new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done))); await Promise.allSettled(box.getAnimations().map(each => each.finished)); }").WaitAsync(LongerThanItEverTakes);

    protected static Task FromAnotherPageAsync(IPage page) => page.GotoAsync("/Lab/Rows");

    protected Task ExpectOpenAsync(string id) => Expect(Page.Locator($"#{id}:modal")).ToBeVisibleAsync();

    protected Task ExpectClosedAsync(string id) => Expect(Page.Locator($"#{id}:modal")).ToHaveCountAsync(0);

    protected Task ExpectFocusAsync(string on) => Page.WaitForFunctionAsync(
        "on => { const at = document.activeElement; return (at.id || at.getAttribute('aria-label') || at.textContent).trim().startsWith(on); }", on);

    protected Task ExpectStepAsync() => Page.WaitForFunctionAsync("history.state?.piuDialog !== undefined");

    protected async Task ExpectOneBackToLeaveAsync()
    {
        await Page.GoBackAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
    }

    protected async Task ExpectThePageAnswersAsync()
    {
        await PressAsync("word");
        await ExpectFocusAsync("word");
    }

    protected Task BackAsync() => Page.EvaluateAsync("() => new Promise(done => { window.wentBack = done; history.back(); })").WaitAsync(LongerThanItEverTakes);

    protected async Task RedrawAsync()
    {
        await UntilThePageHasHeardAsync();
        await ExpectRedrawAsync(await Server.RedrawAsync());
    }

    protected async Task UntilThePageHasHeardAsync()
    {
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await Page.EvaluateAsync($"() => DotNet.invokeMethodAsync('{typeof(LabPart).Assembly.GetName().Name}', '{nameof(LabPart.HearsYou)}')").WaitAsync(LongerThanItEverTakes);
    }

    protected Task ExpectRedrawAsync(int redraw) => Page.WaitForFunctionAsync("redraw => +document.getElementById('redraws').textContent >= redraw", redraw, new PageWaitForFunctionOptions { PollingInterval = 50 });

    protected async Task TypeWhileItIsDrawnAgainAsync(string words)
    {
        foreach (var letter in words)
        {
            await Page.Keyboard.TypeAsync($"{letter}");
            await Server.RedrawAsync();
        }
    }

    protected async Task<string[]> WatchAsync(string what, Func<Task> meanwhile)
    {
        await Page.EvaluateAsync($$"""
            () => { const seen = window.seen = [], look = () => { if (window.seen !== seen) return; const now = {{what}}; if (seen.at(-1) !== now) seen.push(now); requestAnimationFrame(look); }; look(); }
            """);
        await meanwhile();
        await FramesAsync(2);
        return await Page.EvaluateAsync<string[]>("() => { const seen = window.seen; window.seen = null; return seen; }");
    }

    protected Task<string[]> WatchTwoRedrawsAsync(string what) => WatchAsync(what, async () =>
    {
        await RedrawAsync();
        await RedrawAsync();
    });

    protected Task FramesAsync(int many) => Page.EvaluateAsync("async many => { while (many--) await new Promise(requestAnimationFrame); }", many);

    protected async Task PullAsync(string id, float from, float by) => await PullDownFromAsync((await Box(id).BoundingBoxAsync())!.Y + from, by);

    protected async Task PullDownFromAsync(float y, float by)
    {
        const int steps = 10;
        const float x = 60;
        if (Page.Context.Browser!.BrowserType.Name != "chromium")
        {
            await Page.Mouse.MoveAsync(x, y);
            await Page.Mouse.DownAsync();
            await Page.Mouse.MoveAsync(x, y + by, new MouseMoveOptions { Steps = steps });
            await Page.Mouse.UpAsync();
            return;
        }

        var hand = await Page.Context.NewCDPSessionAsync(Page);
        await TouchAsync("touchStart", y);
        for (var i = 1; i <= steps; i++) await TouchAsync("touchMove", y + by * i / steps);
        await FramesAsync(10);
        await TouchAsync("touchMove", y + by);
        await TouchAsync("touchEnd");
        await hand.DetachAsync();
        return;

        Task TouchAsync(string type, float? at = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type, ["touchPoints"] = at == null ? Array.Empty<object>() : [new Dictionary<string, object> { ["x"] = x, ["y"] = at.Value }]
        });
    }
}
