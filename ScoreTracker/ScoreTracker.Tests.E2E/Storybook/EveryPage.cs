using System.Collections.Concurrent;
using Deque.AxeCore.Commons;
using Microsoft.Playwright;
using ScoreTracker.Components.Theming;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class EveryPage : IAsyncLifetime
{
    private const int Patience = 90_000;
    private const int MostPresses = 3;
    private const string OpenForAMomentOrAstray = """
        () => {
          if (window.wentAstray) return 'astray';
          const now = performance.now(); window.openSince = document.querySelector(':modal, :popover-open') ? window.openSince ?? now : undefined;
          return now - window.openSince > 400 ? 'open' : null;
        }
        """;
    private const string NotesWhetherItGoesAstray = """
        button => {
          const topOf = () => button.getBoundingClientRect().top; let top = 0; window.wentAstray = false;
          addEventListener('click', e => { top = topOf(); window.wentAstray = e.target !== button && e.target.contains(button) && !e.target.closest('label'); }, { capture: true, once: true });
          addEventListener('toggle', e => { if (e.newState === 'closed') window.wentAstray = Math.abs(topOf() - top) > 1; }, true);
        }
        """;

    private static readonly int SideBySide = Math.Clamp(Environment.ProcessorCount, 4, 8);
    private static readonly SemaphoreSlim Room = new(SideBySide);
    private static readonly string Look = string.Join('\n', new[] { "page", "words", "beside", "pictures" }
        .Select(name => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Storybook", "Look", $"{name}.js"))));
    private static readonly string Axe = new BundledAxeScriptProvider().GetScript();
    private static readonly string[] Mixes = Palettes.ThemedMixes.Select(Palettes.SlugFor).ToArray();
    private static readonly Lazy<Task<string>> MudBlazor = new(MudBlazorBeside.StylesAsync);
    private static readonly string InItsLanguage = Environment.GetEnvironmentVariable("LOOK_IN") is { Length: > 0 } language ? $"?language={language}&connects=1" : "";

    private readonly StorybookFixture _storybook = new();
    private readonly ConcurrentDictionary<Visit, TaskCompletionSource<Findings>> _findings = new();
    private readonly ConcurrentDictionary<Engine, Lazy<Task<bool>>> _tabsToLinks = new();

    public Task InitializeAsync() => _storybook.InitializeAsync();

    public Task DisposeAsync() => _storybook.DisposeAsync();

    public Task<Findings> FindingsOfAsync(Visit visit)
    {
        if (_findings.TryGetValue(visit, out var known)) return known.Task;
        var visits = SelectedVisits.With(visit).Where(each => _findings.TryAdd(each, new TaskCompletionSource<Findings>())).ToArray();
        var waiting = new ConcurrentQueue<Visit>(visits.OrderBy(each => each.Opening.Engine).ThenBy(each => each.Opening.Width));
        for (var i = 0; i < Math.Min(SideBySide, visits.Length); i++) _ = VisitAllAsync(waiting);
        return _findings[visit].Task;
    }

    public async Task<IReadOnlyList<string>> LookAtAsync(Opening opening, Func<IPage, Task> alter, int patience = Patience)
    {
        await using var window = await Window.OpenAsync(_storybook, opening);
        return await LookAtAsync(window, opening, alter, patience);
    }

    private async Task VisitAllAsync(ConcurrentQueue<Visit> waiting)
    {
        await Room.WaitAsync();
        Window? window = null;
        while (waiting.TryDequeue(out var visit))
        {
            try
            {
                if (window?.Fits(visit.Opening) != true)
                {
                    if (window != null) await window.DisposeAsync();
                    window = await Window.OpenAsync(_storybook, visit.Opening);
                }

                _findings[visit].SetResult(await VisitAsync(window, visit));
            }
            catch (Exception problem)
            {
                _findings[visit].SetResult(Findings.Of(problem));
                window = null;
            }
        }

        if (window != null) await window.DisposeAsync();
        Room.Release();
    }

    private async Task<Findings> VisitAsync(Window window, Visit visit)
    {
        var lost = new Lost();
        var wrong = await LookAtAsync(window, visit.Opening, async page =>
        {
            if (visit.Press is { } button)
            {
                await page.WaitForFunctionAsync("!document.querySelector('.live[aria-busy]')", null, new PageWaitForFunctionOptions { Timeout = Patience });
                await PressAsync(page, button);
                await page.WaitForFunctionAsync("document.querySelector(':modal, :popover-open')");
            }

            if (visit.LosesItsPictures)
            {
                await page.EvaluateAsync(Look);
                lost = await page.EvaluateAsync<Lost>("look.losePictures()").WaitAsync(Window.LongerThanALookEverTakes);
            }
        }, Patience);
        return new Findings(wrong, lost.Moved, lost.Silent);
    }

    private static async Task PressAsync(IPage page, string button)
    {
        var pressed = await page.Locator(button).ElementHandleAsync();
        for (var tries = 0; tries < MostPresses; tries++)
        {
            await pressed.ScrollIntoViewIfNeededAsync();
            await pressed.EvaluateAsync(NotesWhetherItGoesAstray);
            await pressed.ClickAsync();
            if (await (await page.WaitForFunctionAsync(OpenForAMomentOrAstray)).JsonValueAsync<string>() == "open") return;
        }
    }

    private async Task<IReadOnlyList<string>> LookAtAsync(Window window, Opening opening, Func<IPage, Task> alter, int patience)
    {
        await StorybookFixture.OpenWithItsStylesAsync(window.Page, () => window.GoToAsync(Stories.Find(opening.Page)!.Href + InItsLanguage));
        await alter(window.Page);
        await window.Page.EvaluateAsync(Look);
        await window.CheckAsync("patience => look.ready(patience)", patience);
        await window.LookAsync("on => look.plain(on)", new { phone = opening.OnAPhone, narrowed = opening.IsWhole }, "nothing on it can be pressed");
        if (opening.ReadsWords) await window.LookAsync("mixes => look.readable(mixes)", Mixes, "no words were found on it");
        if (opening.IsWhole)
        {
            await window.Page.EvaluateAsync(Axe);
            await window.CheckAsync("look.accessible()");
            await window.LookAsync("mudBlazor => look.beside(mudBlazor)", await MudBlazor.Value, "nothing of the library is on it");
        }

        if (opening.PressesKeys) await PressKeysAsync(window, opening.Engine);
        await window.LeaveAsync();
        return window.Wrong;
    }

    private async Task PressKeysAsync(Window window, Engine engine)
    {
        var links = await _tabsToLinks.GetOrAdd(engine, _ => new Lazy<Task<bool>>(() => TabsToLinksAsync(engine))).Value;
        foreach (var part in await window.Page.EvaluateAsync<string[]>("links => look.partsToReach(links)", links))
        {
            string[] passedBy = [];
            foreach (var key in await window.Page.EvaluateAsync<string[]>("part => look.standBefore(part)", part))
            {
                await window.Page.Keyboard.PressAsync(key);
                passedBy = await window.Page.EvaluateAsync<string[]>("look.passedBy()");
                if (passedBy.Length == 0) break;
            }

            window.Add(passedBy);
        }
    }

    private async Task<bool> TabsToLinksAsync(Engine engine)
    {
        var page = await _storybook.BlankAsync(engine, new BrowserNewPageOptions(), _ => { });
        await page.SetContentAsync("<button>One</button><a href='#'>Two</a>");
        await page.Locator("button").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        var reached = await page.EvaluateAsync<bool>("document.activeElement.localName === 'a'");
        await page.CloseAsync();
        return reached;
    }

    private sealed class Lost
    {
        public string[] Moved { get; set; } = [];

        public string[] Silent { get; set; } = [];
    }
}
