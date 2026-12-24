using System.Collections.Concurrent;
using Deque.AxeCore.Commons;
using Microsoft.Playwright;
using ScoreTracker.Components.Theming;
using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class EveryPage(StorybookFixture storybook) : IAsyncLifetime
{
    private const int Patience = 30_000;

    private static readonly int SideBySide = Math.Clamp(Environment.ProcessorCount, 4, 8);
    private static readonly string Look = string.Join('\n', new[] { "page", "words", "beside" }
        .Select(name => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Storybook", "Look", $"{name}.js"))));
    private static readonly string Axe = new BundledAxeScriptProvider().GetScript();
    private static readonly string[] Mixes = Palettes.ThemedMixes.Select(Palettes.SlugFor).ToArray();

    private readonly ConcurrentDictionary<Opening, TaskCompletionSource<IReadOnlyList<string>>> _answers = new();
    private readonly ConcurrentDictionary<Engine, Lazy<Task<bool>>> _tabsToLinks = new();
    private string _mudBlazor = "";

    public async Task InitializeAsync() => _mudBlazor = await MudBlazorBeside.StylesAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    public Task<IReadOnlyList<string>> WrongWithAsync(Opening opening)
    {
        if (_answers.TryGetValue(opening, out var known)) return known.Task;
        var openings = SelectedPages.With(opening).Where(each => _answers.TryAdd(each, new TaskCompletionSource<IReadOnlyList<string>>())).ToArray();
        var waiting = new ConcurrentQueue<Opening>(openings.OrderBy(each => each.Engine).ThenBy(each => each.Width));
        for (var i = 0; i < Math.Min(SideBySide, openings.Length); i++) _ = LookAtAllAsync(waiting);
        return _answers[opening].Task;
    }

    public async Task<IReadOnlyList<string>> LookAtAsync(Opening opening, Func<IPage, Task> alter, int patience = Patience)
    {
        await using var window = await Window.OpenAsync(storybook, opening);
        return await LookAtAsync(window, opening, alter, patience);
    }

    private async Task LookAtAllAsync(ConcurrentQueue<Opening> waiting)
    {
        Window? window = null;
        while (waiting.TryDequeue(out var opening))
        {
            try
            {
                if (window?.Fits(opening) != true)
                {
                    if (window != null) await window.DisposeAsync();
                    window = await Window.OpenAsync(storybook, opening);
                }

                _answers[opening].SetResult(await LookAtAsync(window, opening, _ => Task.CompletedTask, Patience));
            }
            catch (Exception problem)
            {
                _answers[opening].SetResult([$"nobody could look at it: {problem.Message}"]);
                window = null;
            }
        }

        if (window != null) await window.DisposeAsync();
    }

    private async Task<IReadOnlyList<string>> LookAtAsync(Window window, Opening opening, Func<IPage, Task> alter, int patience)
    {
        await window.GoToAsync(Stories.Find(opening.Page)!.Href);
        await alter(window.Page);
        await window.Page.EvaluateAsync(Look);
        await window.CheckAsync("patience => look.ready(patience)", patience);
        await window.LookAsync("on => look.plain(on)", new { phone = opening.OnAPhone, narrowed = opening.IsWhole }, "nothing on it can be pressed");
        if (opening.ReadsWords) await window.LookAsync("mixes => look.readable(mixes)", Mixes, "no words were found on it");
        if (opening.IsWhole)
        {
            await window.Page.EvaluateAsync(Axe);
            await window.CheckAsync("look.accessible()");
            await window.LookAsync("mudBlazor => look.beside(mudBlazor)", _mudBlazor, "nothing of the library is on it");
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
        var page = await storybook.BlankAsync(engine, new BrowserNewPageOptions(), _ => { });
        await page.SetContentAsync("<button>One</button><a href='#'>Two</a>");
        await page.Locator("button").FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        var reached = await page.EvaluateAsync<bool>("document.activeElement.localName === 'a'");
        await page.CloseAsync();
        return reached;
    }
}
