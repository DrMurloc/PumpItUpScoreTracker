using System.Collections.Concurrent;
using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

internal sealed class Window : IAsyncDisposable
{
    public static readonly TimeSpan LongerThanALookEverTakes = TimeSpan.FromMinutes(5);

    private const int OffThePage = -1;

    private readonly Engine _engine;
    private readonly int _width;
    private ConcurrentQueue<string> _wrong = new();

    private Window(Engine engine, int width) => (_engine, _width) = (engine, width);

    public IPage Page { get; private set; } = null!;

    public IReadOnlyList<string> Wrong => _wrong.Distinct().ToArray();

    public static async Task<Window> OpenAsync(StorybookFixture storybook, Opening opening)
    {
        var window = new Window(opening.Engine, opening.Width);
        window.Page = await storybook.BlankAsync(opening.Engine, new BrowserNewPageOptions
        {
            ViewportSize = new ViewportSize { Width = opening.Width, Height = 800 }, IsMobile = opening.OnAPhone, HasTouch = opening.OnAPhone,
            ReducedMotion = ReducedMotion.Reduce
        }, address => window.Add($"asks the internet for {address}"));
        window.Page.Console += (_, said) =>
        {
            if (said.Type is "error" or "warning" && !said.Text.StartsWith("Failed to load resource", StringComparison.Ordinal)) window.Add($"the console says: {said.Text}");
        };
        window.Page.PageError += (_, error) => window.Add($"a script failed: {error}");
        window.Page.Response += (_, answer) =>
        {
            if (answer.Status >= 400) window.Add($"{answer.Url} answered {answer.Status}");
        };
        return window;
    }

    public bool Fits(Opening opening) => (opening.Engine, opening.Width) == (_engine, _width);

    public async Task GoToAsync(string address)
    {
        _wrong = new ConcurrentQueue<string>();
        await Page.Mouse.MoveAsync(OffThePage, OffThePage);
        await Page.GotoAsync(address);
    }

    public async Task LeaveAsync()
    {
        await Page.EvaluateAsync("() => { localStorage.clear(); sessionStorage.clear(); }");
        await Page.GotoAsync("about:blank");
    }

    public void Add(params string[] found)
    {
        foreach (var each in found) _wrong.Enqueue(each);
    }

    public async Task CheckAsync(string script, object? given = null)
    {
        Add(await Page.EvaluateAsync<string[]>(script, given).WaitAsync(LongerThanALookEverTakes));
    }

    public async Task LookAsync(string script, object? given, string foundNothing)
    {
        var seen = await Page.EvaluateAsync<Seen>(script, given).WaitAsync(LongerThanALookEverTakes);
        Add(seen.Looked > 0 ? seen.Found : [foundNothing]);
    }

    public async ValueTask DisposeAsync() => await Page.CloseAsync();

    private sealed class Seen
    {
        public string[] Found { get; set; } = [];

        public int Looked { get; set; }
    }
}
