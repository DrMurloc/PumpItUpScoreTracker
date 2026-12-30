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
          const isLoading = one => one.matches(inTheApp() ? '.mud-progress-circular, .mud-skeleton, [aria-busy=true]' : '.live[aria-busy]') && one.checkVisibility();
          const named = one => `<${one.localName}${one.id ? `#${one.id}` : ''}${[...one.classList].map(name => `.${name}`).join('')}>`;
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
              const loading = [...main().querySelectorAll('*')].find(isLoading);
              if (loading) waits.push(`something on it is still loading: ${named(loading)}`);
              if (!main().innerText.trim() && !main().querySelector('img, svg, canvas, input')) waits.push('there is nothing on it');
              return waits;
            },
            rests: () => document.readyState === 'complete' && document.fonts.status === 'loaded' && !asks && !leaves && !look.waitsFor().length && performance.now() - changed > 500,
            wrong(phone) {
              const wrong = [...errors, ...look.waitsFor()];
              if (look.broke()) wrong.push('it shows the error bar');
              if (document.querySelector('.dash-widget-error')) wrong.push('a widget on it broke');
              const wide = document.documentElement.scrollWidth;
              if (phone && isOurs() && wide > phone) {
                const from = [...document.body.querySelectorAll('*')].filter(one => rightOf(one) > phone + 1 && !(rightOf(one.parentElement) > phone + 1) && !isCutOff(one)).slice(0, 3).map(named);
                wrong.push(`it is ${wide} pixels wide on a phone of ${phone}: ${from.join(', ')}`);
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
        var address = Addresses.Of(visit.Page, _site);
        var wrong = new List<string>();
        var answers = new ConcurrentQueue<IResponse>();
        var page = await _browsers[visit.Who].NewPageAsync();
        page.Response += (_, answer) => answers.Enqueue(answer);
        try
        {
            if (before != null) await before(page);
            var first = await page.GotoAsync(address);
            if (first!.Status != arrival.Status) wrong.Add($"it answered {first.Status}, and not {arrival.Status}");
            if (arrival.At is { } elsewhere) await ArriveAsync(page, elsewhere, patience);
            if (after != null)
            {
                await RestAsync(page, patience);
                await after(page);
            }

            wrong.AddRange(await LookAsync(page, visit.IsOnAPhone ? Phone : 0, visit.FoldsUp ? null : arrival.Known, after == null ? patience : ALittle));
            var (at, expected) = (PathOf(page.Url), arrival.At ?? PathOf(fixture.BaseUrl + address));
            if (!IsAt(at, expected)) wrong.Add($"it ended on {at}, and not on {expected}");
            if (visit.FoldsUp && wrong.Count == 0) wrong.AddRange((await FoldAsync(page, arrival.Known, patience)).Select(each => $"folded to a phone, {each}"));
            foreach (var answer in answers.Where(answer => answer.Status >= 400 && answer.Url != first.Url && answer.Url.StartsWith(fixture.BaseUrl, StringComparison.Ordinal)))
                wrong.Add($"{PathOf(answer.Url)} answered {answer.Status}");
            return wrong.Distinct().ToArray();
        }
        finally
        {
            await page.CloseAsync();
        }
    }

    private static async Task<string[]> FoldAsync(IPage page, KnownToday? known, int patience)
    {
        await page.SetViewportSizeAsync(Phone, 844);
        if (known == null && (await LookAsync(page, Phone, known, patience)).Length == 0) return [];
        await page.ReloadAsync();
        return await LookAsync(page, Phone, known, patience);
    }

    private static async Task<string[]> LookAsync(IPage page, int phone, KnownToday? known, int patience)
    {
        for (var began = Stopwatch.StartNew(); ; await Task.Delay(ALittle))
        {
            await RestAsync(page, known == null ? patience : Math.Min(patience, LongEnoughToFinish));
            try
            {
                var seen = await page.EvaluateAsync<string[]>("phone => look.wrong(phone)", phone);
                if (known == null || known.IsSeenIn(seen) || began.ElapsedMilliseconds > patience) return seen;
            }
            catch (PlaywrightException wentOn) when (wentOn.Message.Contains("navigation", StringComparison.Ordinal))
            {
            }
        }
    }

    private string PathOf(string address) => address.StartsWith(fixture.BaseUrl, StringComparison.Ordinal) ? Uri.UnescapeDataString(new Uri(address).AbsolutePath) : address;

    private static bool IsAt(string at, string expected) => Regex.IsMatch(at, $"^{Regex.Escape(expected).Replace("\\*", ".+")}$", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));

    private Task ArriveAsync(IPage page, string at, int patience) => UnlessItTakesTooLongAsync(page.WaitForURLAsync(url => IsAt(PathOf(url), at), new PageWaitForURLOptions { Timeout = patience }));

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

    private async Task OpenAllAsync(ConcurrentQueue<Visit> waiting)
    {
        while (waiting.TryDequeue(out var visit))
            try
            {
                _findings[visit].SetResult(await LookAtAsync(visit, Addresses.ArrivalOf(visit)));
            }
            catch (Exception problem)
            {
                _findings[visit].SetResult([$"nobody could look at it: {problem.Message}"]);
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
}
