using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class ChartListTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string TheConnection = "**/_blazor/negotiate**";

    private readonly TaskCompletionSource _connects = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ILocator List => Page.Locator("[data-cl-live]");

    private ILocator First => Page.Locator("[data-cl-first]");

    private ILocator Field => Page.Locator("input[type=search]");

    private ILocator Cards => Page.Locator(".piu-chart");

    private static string Tenth => "document.querySelector('.piu-chart:nth-child(10)').getBoundingClientRect().top";

    private Task OpenListAsync(Engine engine, string query = "", bool phone = false) => OpenAsync($"ChartList{query}", engine, phone, FromAnotherPageAsync);

    private Task OpenBeforeItConnectsAsync(Engine engine, string query = "") => OpenAsync($"ChartList{query}", engine, phone: true, async page =>
    {
        await FromAnotherPageAsync(page);
        await page.RouteAsync(TheConnection, async route =>
        {
            await _connects.Task;
            await route.ContinueAsync();
        });
    });

    private async Task UntilItIsLiveAsync()
    {
        await Expect(List).ToHaveCountAsync(1);
        await Expect(First).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => history.state?.chartList");
    }

    private Task ShowsAsync(string query) => Page.WaitForFunctionAsync(
        "query => decodeURIComponent(location.search.replaceAll('+', ' ')) === query && !document.querySelector('[data-cl-live][aria-busy]') && decodeURIComponent(new URL(document.querySelector('[data-cl-live]').dataset.address, location.href).search.replaceAll('+', ' ')) === query", query, new PageWaitForFunctionOptions { Timeout = 20_000 });

    private ILocator Quick(string words) => Page.Locator("[data-cl-live] .piu-quick").Filter(new LocatorFilterOptions { HasText = words });

    private Task<double> DownAsync() => Page.EvaluateAsync<double>("scrollY");

    private Task ExpectDownAsync(double top) => Page.WaitForFunctionAsync("top => Math.abs(scrollY - top) < 2", top, new PageWaitForFunctionOptions { Timeout = 20_000 });

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachChangeIsOneStepAndBackBringsTheListAsItWasAtTheHeightItWasLeft(Engine engine)
    {
        await OpenListAsync(engine);
        await UntilItIsLiveAsync();
        await Page.EvaluateAsync("() => { window.isTheSamePage = true; }");
        var steps = await Page.EvaluateAsync<int>("history.length");

        await Field.PressSequentiallyAsync("love", new LocatorPressSequentiallyOptions { Delay = 150 });
        await ShowsAsync("?Text=love");
        await Quick("Not passed").ClickAsync();
        await ShowsAsync("?Text=love&Filter=passed = false");
        await Page.EvaluateAsync("scrollTo(0, 260)");
        var left = await DownAsync();
        await Page.Locator("[data-cl-live] .piu-pager a[href*='Page=2']").First.EvaluateAsync("link => link.click()");
        await ShowsAsync("?Text=love&Filter=passed = false&Page=2");
        await ExpectDownAsync(0);
        Assert.Equal(steps + 3, await Page.EvaluateAsync<int>("history.length"));

        await BackAsync();
        await ShowsAsync("?Text=love&Filter=passed = false");
        await ExpectDownAsync(left);
        await BackAsync();
        await ShowsAsync("?Text=love");
        await Expect(Quick("Not passed").Locator("input")).Not.ToBeCheckedAsync();
        await BackAsync();
        await ShowsAsync("");
        await Expect(Field).ToHaveValueAsync("");
        await Page.GoForwardAsync();
        await ShowsAsync("?Text=love");
        await Expect(Field).ToHaveValueAsync("love");
        await Field.FillAsync("bee");
        await ShowsAsync("?Text=bee");
        await BackAsync();
        await ShowsAsync("?Text=love");
        await Expect(Field).ToHaveValueAsync("love");
        Assert.True(await Page.EvaluateAsync<bool>("window.isTheSamePage"));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackClosesWhatsOpenOverTheListFirstAndADialogLeavesNoStepBehind(Engine engine)
    {
        await OpenListAsync(engine, "?Text=love", phone: true);
        await UntilItIsLiveAsync();
        var steps = await Page.EvaluateAsync<int>("history.length");
        await Cards.First.Locator(".foot button").First.ClickAsync();
        await ExpectStepAsync();

        await BackAsync();
        await Expect(Page.Locator("dialog:modal")).ToHaveCountAsync(0);
        await ShowsAsync("?Text=love");

        await Cards.First.Locator(".foot button").First.ClickAsync();
        await ExpectStepAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator("dialog:modal")).ToHaveCountAsync(0);
        await Quick("Not passed").ClickAsync();
        await ShowsAsync("?Text=love&Filter=passed = false");
        Assert.Equal(steps + 1, await Page.EvaluateAsync<int>("history.length"));
        await BackAsync();
        await ShowsAsync("?Text=love");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnOlderAddressIsWrittenAnewWithoutAStep(Engine engine)
    {
        await OpenListAsync(engine, "?Song=love&State=Passed");

        await UntilItIsLiveAsync();
        await ShowsAsync("?Text=love&Filter=passed = true");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-009")]
    [InlineData(Engine.Chrome, "")]
    [InlineData(Engine.Chrome, "?Mixes=All")]
    [InlineData(Engine.Safari, "")]
    [InlineData(Engine.Safari, "?Mixes=All")]
    public async Task OnceItsLiveNothingHasMovedUnderTheReader(Engine engine, string query)
    {
        await OpenBeforeItConnectsAsync(engine, query);
        await Cards.Nth(9).ScrollIntoViewIfNeededAsync();
        var (down, stood) = (await DownAsync(), await Page.EvaluateAsync<double>(Tenth));

        var tops = await WatchAsync($"String(Math.round({Tenth}))", async () =>
        {
            _connects.SetResult();
            await UntilItIsLiveAsync();
            await FramesAsync(2);
        });

        Assert.Equal([$"{Math.Round(stood, MidpointRounding.AwayFromZero)}"], tops);
        Assert.Equal(down, await DownAsync());
    }

    [Theory]
    [Trait("Verifies", "CHLIST-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatsTypedBeforeItsLiveIsSearchedForOnceItIs(Engine engine)
    {
        await OpenBeforeItConnectsAsync(engine);
        await Field.PressSequentiallyAsync("love");

        _connects.SetResult();
        await UntilItIsLiveAsync();

        await ShowsAsync("?Text=love");
        await Expect(Field).ToBeFocusedAsync();
        await Expect(Field).ToHaveValueAsync("love");
        await BackAsync();
        await ShowsAsync("");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [InlineData(Engine.Chrome)]
    public async Task AListThatWasPutInAnewIsTheOnlyOneWhoseAddressCountsOnceTheLineIsBackAgain(Engine engine)
    {
        await OpenListAsync(engine);
        await UntilItIsLiveAsync();
        await Quick("Not passed").ClickAsync();
        await ShowsAsync("?Filter=passed = false");
        await PutInAnewAsync();
        await Field.PressSequentiallyAsync("love");
        await ShowsAsync("?Text=love&Filter=passed = false");
        await Page.EvaluateAsync("() => { window.written = []; for (const how of ['pushState', 'replaceState']) { const was = history[how]; history[how] = function (state, title, address) { window.written.push(address); return was.apply(this, arguments); }; } }");

        Line.Cut();
        await Expect(Page.Locator("[data-cl-live][data-offline]")).ToHaveCountAsync(1, Patiently);
        Line.Restore();
        await Expect(Page.Locator("[data-cl-live][data-offline]")).ToHaveCountAsync(0, Patiently);
        await Page.Locator("[data-cl-live] .piu-pager a[href*='Page=2']").First.EvaluateAsync("link => link.click()");
        await ShowsAsync("?Text=love&Filter=passed = false&Page=2");

        Assert.DoesNotContain(await Page.EvaluateAsync<string?[]>("window.written"), address => address is not null && !address.Contains("Text=love", StringComparison.Ordinal));
    }

    private async Task PutInAnewAsync()
    {
        await List.EvaluateAsync("list => { list.dataset.before = ''; }");
        await Page.EvaluateAsync("Blazor.pauseCircuit()");
        await Page.EvaluateAsync("Blazor.resumeCircuit()");
        await Expect(Page.Locator("[data-cl-live]:not([data-before])")).ToHaveCountAsync(1);
        await Expect(List).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-005")]
    [InlineData(390, 844, 2)]
    [InlineData(844, 390, 1)]
    [InlineData(1280, 800, 5)]
    public async Task TheSkillsOfACardTakeTheRowsThereIsRoomFor(int width, int height, int rows)
    {
        await OpenListAsync(Engine.Chrome);
        await UntilItIsLiveAsync();
        await Page.SetViewportSizeAsync(width, height);

        var tops = await Cards.First.EvaluateAsync<int[]>("card => [...new Set([...card.querySelectorAll('.piu-skill')].filter(skill => { const at = skill.getBoundingClientRect(), box = skill.parentElement.getBoundingClientRect(); return at.bottom <= box.bottom + 1; }).map(skill => Math.round(skill.getBoundingClientRect().top)))]");
        Assert.Equal(rows, tops.Length);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-014")]
    [InlineData(959, false)]
    [InlineData(960, true)]
    public async Task From960OnTheTableHasColumnsAndNarrowerRowsWithoutHeads(int width, bool hasColumns)
    {
        await OpenAsync("ChartList?visitor", Engine.Chrome, before: page => page.Context.AddCookiesAsync([new Cookie { Name = "Density__Charts", Value = "Table", Url = Line.Address.ToString() }]));
        await UntilItIsLiveAsync();
        await Page.SetViewportSizeAsync(width, 800);

        await Expect(Page.Locator(".cl-table table:visible")).ToHaveCountAsync(hasColumns ? 1 : 0);
        await Expect(Page.Locator(".piu-chartrow:visible")).ToHaveCountAsync(hasColumns ? 0 : 24);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-001")]
    [Trait("Verifies", "MIXKIT-011")]
    [InlineData(Engine.Chrome, 390, 844, false)]
    [InlineData(Engine.Chrome, 844, 340, false)]
    [InlineData(Engine.Safari, 844, 340, false)]
    [InlineData(Engine.Chrome, 1280, 800, true)]
    public async Task OnAPhoneTheSearchLineLeavesTheMixOutAndTheFieldHasRoomForANameWhateverTheListIsSortedBy(Engine engine, int width, int height, bool isNamed)
    {
        const string aNameFits = """
            () => {
              const at = what => document.querySelector(`[data-cl-live] ${what}`).getBoundingClientRect(), field = at('.piu-searchline .piu-box'), own = at('.cl-tools'), sort = at('.cl-sort');
              const beside = ['.cl-where', '.cl-filters', '.cl-tools'].map(at).filter(box => box.width && box.top < field.bottom && box.bottom > field.top).map(box => box.left);
              return at('.piu-searchline input').width >= 50 && Math.min(...beside, innerWidth) >= field.right && sort.left >= own.left - 1 && sort.right <= own.right + 1;
            }
            """;
        await OpenListAsync(engine, "?Mixes=xx");
        await UntilItIsLiveAsync();
        await Page.SetViewportSizeAsync(width, height);

        await Expect(Page.Locator("[data-cl-live] .piu-searchline > .count:visible")).ToHaveTextAsync(new Regex(isNamed ? @"charts? on XX with$" : @"^[\d,]+ charts? with$"));
        foreach (var sort in new[] { "Level", "In how many of the mixes it stood" })
        {
            await Page.EvaluateAsync("sort => { document.querySelector('[data-cl-live] .cl-sort .label').firstChild.data = sort; }", sort);
            Assert.True(await Page.EvaluateAsync<bool>(aNameFits), sort);
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereALanguageNeedsMoreRoomTheSortsWayGoesFirstThenTheNumbersAndThenTheToolsTakeALineOfTheirOwn(Engine engine)
    {
        await OpenListAsync(engine, "?Mixes=All");
        await UntilItIsLiveAsync();

        var seen = await Page.EvaluateAsync<string[]>("""
            () => {
              const top = document.querySelector('[data-cl-live] .cl-top'), find = what => top.querySelector(what), at = el => el.getBoundingClientRect(), shows = (el, within) => at(el).top < at(within).bottom - 2;
              const name = find('.cl-tabs h1'), sort = find('.cl-sort'), where = find('.cl-where'), numbers = [...top.querySelectorAll('.cl-tabs small')], seen = [];
              for (let more = 0; at(where).top < at(name).bottom; more += 5) {
                name.style.paddingRight = `${more}px`;
                const isBeside = Math.abs(at(sort).top - at(where).top) < 20, edge = Math.max(...[...top.querySelectorAll('.cl-tabs > a')].map(tab => at(tab).right));
                const says = [shows(find('.cl-sort .as'), find('.cl-sort .label')) && 'the way', numbers.every(number => shows(number, number.parentElement)) && 'the numbers', isBeside && 'one line', (at(where).top < at(name).bottom && at(where).left < edge || isBeside && at(sort).left < at(where).right) && 'OVER EACH OTHER'].filter(Boolean).join(', ');
                if (seen.at(-1) !== says) seen.push(says);
              }
              return seen;
            }
            """);

        Assert.Equal(["the way, the numbers, one line", "the numbers, one line", "one line", "the way, the numbers"], seen.Take(4));
        Assert.DoesNotContain(seen, each => each.Contains("OVER", StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-012")]
    [InlineData(".piu-pager a[href*='Page=2']", "Page=2")]
    [InlineData(".piu-chart .name", "/Charts/phoenix-2/")]
    public async Task OnceTheSessionIsOverALinkOfTheListLoadsItsPage(string link, string leadsTo)
    {
        await OpenListAsync(Engine.Chrome);
        await UntilItIsLiveAsync();
        await Quick("Not passed").ClickAsync();
        await ShowsAsync("?Filter=passed = false");
        await Page.EvaluateAsync("() => { window.isTheSamePage = true; document.getElementById('components-reconnect-modal').dispatchEvent(new CustomEvent('components-reconnect-state-changed', { detail: { state: 'rejected' } })); }");

        await Page.Locator($"[data-cl-live] {link}").First.EvaluateAsync("link => link.click()");

        await Page.WaitForFunctionAsync("to => window.isTheSamePage === undefined && location.href.includes(to)", leadsTo, new PageWaitForFunctionOptions { Timeout = 20_000 });
    }
}
