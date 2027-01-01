using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Site;

public sealed class EveryPage(E2EAppFixture fixture) : IAsyncLifetime
{
    public const int Phone = 390;

    private const int Patience = 180_000;
    private const int LongEnoughToFinish = 10_000;
    private const int ALittle = 250;
    private const string LeftBehind = "net::ERR_ABORTED";

    private const string Look = """
        (() => {
          let changed = performance.now(), asks = 0, leaves = false;
          const errors = [], say = console.error, ask = window.fetch;
          console.error = (...said) => { say(...said); if (!`${said[0]}`.includes('Circuit has been shut down')) errors.push(`the console says: ${said.join(' ')}`); };
          window.fetch = (...asked) => { asks++; return ask(...asked).finally(() => { asks--; }); };
          addEventListener('error', failed => { if (failed.message) errors.push(`a script failed: ${failed.message}`); });
          addEventListener('unhandledrejection', failed => { errors.push(`a script failed: ${failed.reason}`); });
          addEventListener('beforeunload', () => { leaves = true; });
          const main = () => document.querySelector('main') ?? document.body;
          const isOurs = () => location.hostname === '127.0.0.1';
          const inTheApp = () => !!document.querySelector('[data-panel=bar]');
          const LOADERS = '.mud-progress-circular, .mud-progress-linear.mud-progress-indeterminate, .mud-skeleton, .patience-card, .title-skeleton, .piu-patience, .piu-skel, [aria-busy=true]';
          const isLoading = one => one.matches(inTheApp() ? LOADERS : '.live[aria-busy]') && one.checkVisibility({ opacityProperty: true, visibilityProperty: true });
          const named = one => `${one.id || one.classList.length || !one.parentElement ? '' : `${named(one.parentElement)} > `}<${one.localName}${one.id ? `#${one.id}` : ''}${[...one.classList].map(name => `.${name}`).join('')}>`;
          const rightOf = one => one.getBoundingClientRect().right;
          const isCutOff = one => { for (let around = one; around && around !== document.body; around = around.parentElement) if (getComputedStyle(around).position === 'fixed' || around !== one && getComputedStyle(around).overflowX !== 'visible') return true; };
          addEventListener('DOMContentLoaded', () => {
            document.querySelector('head > title')?.setAttribute('data-first', '');
            if (document.body) new MutationObserver(() => { changed = performance.now(); }).observe(document.body, { childList: true, subtree: true, characterData: true });
          });
          window.look = {
            broke: () => document.getElementById('blazor-error-ui')?.style.display === 'block',
            waitsFor() {
              const waits = [];
              if (look.broke() || !isOurs()) return waits;
              if (inTheApp() && document.querySelector('head > title[data-first]')) waits.push('its live connection never came up');
              for (const one of main().querySelectorAll('*')) if (isLoading(one)) waits.push(`still loading: ${named(one)}`);
              if (!main().innerText.trim() && !main().querySelector('img, svg, canvas, input')) waits.push('there is nothing on it');
              return waits;
            },
            rests: () => document.readyState === 'complete' && document.fonts.status === 'loaded' && !asks && !leaves && !look.waitsFor().length && performance.now() - changed > 500,
            wrong(phone) {
              const isAnEcho = said => look.broke() && said.includes("not in the 'Connected' State");
              const wrong = [...errors.filter(said => !isAnEcho(said)), ...look.waitsFor()];
              if (look.broke()) wrong.push('it shows the error bar');
              if (document.querySelector('.dash-widget-error')) wrong.push('a widget on it broke');
              const wide = document.documentElement.scrollWidth;
              if (phone && isOurs() && wide > phone) {
                const out = [...document.body.querySelectorAll('*')].filter(one => rightOf(one) > phone + 1 && !(rightOf(one.parentElement) > phone + 1) && !isCutOff(one));
                wrong.push(...out.map(one => `${named(one)} sticks out of a phone`));
                if (!out.length) wrong.push(`it is ${wide} pixels wide on a phone of ${phone}`);
              }
              return wrong;
            }
          };
        })();
        """;

    private static readonly int SideBySide = Math.Clamp(Environment.ProcessorCount, 4, 8);

    private readonly MadeUpInternet _internet = new();
    private readonly MadeUpSite _site = new(fixture);
    private readonly ConcurrentDictionary<Visit, TaskCompletionSource<IReadOnlyList<string>>> _findings = new();
    private readonly Dictionary<Who, IBrowserContext> _browsers = [];

    public async Task InitializeAsync()
    {
        await _site.SeedAsync();
        foreach (var who in Enum.GetValues<Who>()) _browsers[who] = await NewBrowserAsync(who);
    }

    public async Task DisposeAsync()
    {
        foreach (var browser in _browsers.Values) await browser.DisposeAsync();
    }

    public Task<IReadOnlyList<string>> FindingsOfAsync(Visit visit)
    {
        if (_findings.TryGetValue(visit, out var known)) return known.Task;
        var waiting = new ConcurrentQueue<Visit>(SelectedVisits.With(visit).Where(each => _findings.TryAdd(each, new TaskCompletionSource<IReadOnlyList<string>>())));
        for (var i = 0; i < SideBySide; i++) _ = OpenAllAsync(waiting);
        return _findings[visit].Task;
    }

    public async Task<IReadOnlyList<string>> LookAtAsync(Visit visit, Arrival arrival, int patience = Patience, Func<IPage, Task>? before = null, Func<IPage, Task>? after = null)
    {
        return await CloseAsync(await OpenAsync(visit, arrival, patience, before, after));
    }

    private async Task OpenAllAsync(ConcurrentQueue<Visit> waiting)
    {
        Opened? last = null;
        while (waiting.TryDequeue(out var visit))
        {
            var opened = await OpenOrSayWhyNotAsync(visit);
            if (last != null) await LookAgainAsync(last);
            last = opened;
        }

        if (last != null) await LookAgainAsync(last);
    }

    private async Task<Opened?> OpenOrSayWhyNotAsync(Visit visit)
    {
        try
        {
            return await OpenAsync(visit, Addresses.ArrivalOf(visit), Patience);
        }
        catch (Exception problem)
        {
            _findings[visit].SetResult([$"nobody could open a window for it: {problem.Message}"]);
            return null;
        }
    }

    private async Task<Opened> OpenAsync(Visit visit, Arrival arrival, int patience, Func<IPage, Task>? before = null, Func<IPage, Task>? after = null)
    {
        var opened = new Opened(await _browsers[visit.Who].NewPageAsync(), visit, arrival) { Phone = visit.IsOnAPhone ? Phone : 0 };
        await TryAsync(opened, async page =>
        {
            page.Response += (_, answer) => opened.Answers.Enqueue(answer);
            page.RequestFailed += (_, lost) =>
            {
                if (lost.Failure != LeftBehind && lost.Url.StartsWith(fixture.BaseUrl, StringComparison.Ordinal)) opened.Lost.Enqueue($"{PathOf(lost.Url)} never came: {lost.Failure}");
            };
            if (before != null) await before(page);
            var address = Addresses.Of(visit.Page, _site);
            var first = await page.GotoAsync(address);
            opened.First = first!.Url;
            if (first.Status != arrival.Status) opened.Wrong.Add($"it answered {first.Status}, and not {arrival.Status}");
            if (arrival.At is { } elsewhere) await ArriveAsync(page, elsewhere, patience);
            if (after != null)
            {
                await RestAsync(page, patience);
                await after(page);
            }

            opened.Wrong.AddRange(await LookAsync(opened, visit.FoldsUp ? null : arrival.Known, after == null ? patience : ALittle));
            var (at, expected) = (PathOf(page.Url), arrival.At ?? PathOf(fixture.BaseUrl + address));
            if (!IsAt(at, expected)) opened.Wrong.Add($"it ended on {at}, and not on {expected}");
            if (visit.FoldsUp && opened.Wrong.Count == 0) opened.Wrong.AddRange(await FoldAsync(opened, patience));
        });
        return opened;
    }

    private async Task LookAgainAsync(Opened opened)
    {
        await TryAsync(opened, async _ => opened.Wrong.AddRange(await LookAsync(opened, null, opened.Arrival.Known == null ? Patience : LongEnoughToFinish)));
        _findings[opened.Visit].SetResult(await CloseAsync(opened));
    }

    private async Task<IReadOnlyList<string>> CloseAsync(Opened opened)
    {
        await TryAsync(opened, page => page.CloseAsync());
        var missing = opened.Answers.Where(answer => answer.Status >= 400 && answer.Url != opened.First && answer.Url.StartsWith(fixture.BaseUrl, StringComparison.Ordinal));
        return opened.Wrong.Concat(missing.Select(answer => $"{PathOf(answer.Url)} answered {answer.Status}")).Concat(opened.Lost).Distinct().ToArray();
    }

    private static async Task TryAsync(Opened opened, Func<IPage, Task> what)
    {
        try
        {
            await what(opened.Page);
        }
        catch (Exception problem)
        {
            opened.Wrong.Add($"nobody could look at it: {problem.Message}");
        }
    }

    private static async Task<string[]> FoldAsync(Opened opened, int patience)
    {
        opened.Phone = Phone;
        await opened.Page.SetViewportSizeAsync(Phone, 844);
        if (opened.Arrival.Known == null && (await LookAsync(opened, null, patience)).Length == 0) return [];
        await opened.Page.ReloadAsync();
        return await LookAsync(opened, opened.Arrival.Known, patience);
    }

    private static async Task<string[]> LookAsync(Opened opened, KnownToday? known, int patience)
    {
        for (var began = Stopwatch.StartNew(); ; await Task.Delay(ALittle))
        {
            await RestAsync(opened.Page, known == null ? patience : Math.Min(patience, LongEnoughToFinish));
            try
            {
                var seen = await opened.Page.EvaluateAsync<string[]>("phone => look.wrong(phone)", opened.Phone);
                if (known == null || known.IsAllThatIs(seen) || began.ElapsedMilliseconds > patience) return seen;
            }
            catch (PlaywrightException wentOn) when (wentOn.Message.Contains("navigation", StringComparison.Ordinal))
            {
            }
        }
    }

    private string PathOf(string address) => address.StartsWith(fixture.BaseUrl, StringComparison.Ordinal) ? Uri.UnescapeDataString(new Uri(address).AbsolutePath) : address;

    private static bool IsAt(string at, string expected) => Regex.IsMatch(at, $"^{Regex.Escape(expected).Replace("\\*", ".+")}$", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

    private async Task ArriveAsync(IPage page, string at, int patience)
    {
        for (var began = Stopwatch.StartNew(); !IsAt(PathOf(page.Url), at) && began.ElapsedMilliseconds < patience;) await Task.Delay(ALittle);
    }

    private static Task RestAsync(IPage page, int patience) => UnlessItTakesTooLongAsync(page.WaitForFunctionAsync("() => look.rests()", null, new PageWaitForFunctionOptions { Timeout = patience }));

    private static async Task UnlessItTakesTooLongAsync(Task waiting)
    {
        try
        {
            await waiting;
        }
        catch (TimeoutException)
        {
        }
    }

    private async Task<IBrowserContext> NewBrowserAsync(Who who)
    {
        var isPhone = who != Who.TheOwnerOnADesktop;
        var browser = await fixture.NewBrowserContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = isPhone ? new ViewportSize { Width = Phone, Height = 844 } : new ViewportSize { Width = 1280, Height = 820 }, IsMobile = isPhone, HasTouch = isPhone,
            ReducedMotion = ReducedMotion.Reduce, IgnoreHTTPSErrors = true, Proxy = new Proxy { Server = _internet.Address, Bypass = "127.0.0.1" }
        });
        browser.SetDefaultTimeout(Patience);
        await browser.AddInitScriptAsync(Look);
        if (who == Who.SomebodySignedOutOnAPhone) return browser;
        var page = await browser.NewPageAsync();
        await fixture.SignInAsync(page, who == Who.TheOwnerOnADesktop ? _site.Owner : _site.Player);
        await page.CloseAsync();
        return browser;
    }

    private sealed record Opened(IPage Page, Visit Visit, Arrival Arrival)
    {
        public int Phone { get; set; }

        public string First { get; set; } = "";

        public List<string> Wrong { get; } = [];

        public ConcurrentQueue<IResponse> Answers { get; } = new();

        public ConcurrentQueue<string> Lost { get; } = new();
    }
}
