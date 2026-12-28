using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class LibraryTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [Trait("Verifies", "LIB-005")]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(390, Engine.Chrome)]
    [InlineData(1280, Engine.Safari)]
    [InlineData(390, Engine.Safari)]
    public async Task AHelpMarkOpensOnAPressAndClosesOnTheNextBesideItOrWithEscape(int width, Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/HelpTip", width, engine);
        var mark = page.Locator(".pg-two > figure:last-child .piu-term");
        var box = page.Locator(".piu-help:popover-open");

        await mark.HoverAsync();
        await page.WaitForTimeoutAsync(500);
        await Expect(box).ToHaveCountAsync(0);

        foreach (var close in new Func<Task>[] { () => mark.ClickAsync(), () => page.Mouse.ClickAsync(2, 400), () => page.Keyboard.PressAsync("Escape") })
        {
            await mark.ClickAsync();
            await Expect(box).ToContainTextAsync("at most 500 below yours");
            await Expect(mark).ToHaveAttributeAsync("aria-expanded", "true");
            var (at, its) = ((await mark.BoundingBoxAsync())!, (await box.BoundingBoxAsync())!);
            Assert.InRange(Math.Max(its.Y - at.Y - at.Height, at.Y - its.Y - its.Height), 0, 10);
            Assert.InRange(its.X, 0, width - its.Width);

            await close();
            await Expect(box).ToHaveCountAsync(0);
            await Expect(mark).ToHaveAttributeAsync("aria-expanded", "false");
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AHelpMarkAtABigNumberOpensUnderTheNumberAndNotOverIt(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/HelpTip", engine: engine);
        var asked = page.Locator(".pg-lead > figure:last-child >> visible=true");
        var box = page.Locator(".piu-help:popover-open");

        await asked.Locator(".piu-info").ClickAsync();
        await Expect(box).ToContainTextAsync("The sum of your 50 best-rated charts.");
        await page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");

        var number = (await asked.Locator(".n").BoundingBoxAsync())!;
        Assert.InRange((await box.BoundingBoxAsync())!.Y - number.Y - number.Height, 0, 20);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task CutWordsUnfoldOnAPressAndWithEnter(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Text", engine: engine);
        var comment = page.Locator(".piu-text[data-unfold]");
        var end = "e => e.scrollHeight - e.clientHeight";
        await Expect(comment).ToHaveAttributeAsync("aria-expanded", "false");
        Assert.True(await comment.EvaluateAsync<int>(end) > 1);

        await comment.ClickAsync();
        await Expect(comment).ToHaveAttributeAsync("aria-expanded", "true");
        Assert.InRange(await comment.EvaluateAsync<int>(end), 0, 1);

        await comment.PressAsync("Enter");
        await Expect(comment).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineOfWorkingThatIsTooLongScrollsWithTheArrowKeys(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Text", engine: engine);
        var (fits, tooLong) = (page.Locator(".piu-formula").First, page.Locator(".piu-formula").Last);
        await Expect(tooLong).ToHaveAttributeAsync("tabindex", "0");
        await Expect(fits).Not.ToHaveAttributeAsync("tabindex", "0");

        await tooLong.FocusAsync();
        await page.Keyboard.PressAsync("ArrowRight");

        await Expect(tooLong).Not.ToHaveJSPropertyAsync("scrollLeft", 0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnlyCodeThatRunsOutOfItsBoxTakesTheKeyboardAndScrollsWithTheArrowKeys(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/CodeBlock", engine: engine);
        var (tooLong, fits) = (page.Locator("#long-text .piu-code > pre").First, page.Locator("#every-state .piu-code > pre").First);
        await Expect(tooLong).ToHaveAttributeAsync("tabindex", "0");
        await Expect(fits).Not.ToHaveAttributeAsync("tabindex", "0");

        await tooLong.FocusAsync();
        await page.Keyboard.PressAsync("ArrowDown");

        await Expect(tooLong).Not.ToHaveJSPropertyAsync("scrollTop", 0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EverySecretOnThePageOfCodeBlockIsShownAndCopied(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/CodeBlock", engine: engine);
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        var secrets = page.Locator("#examples .piu-code:has([aria-expanded])");
        await Expect(secrets).ToHaveCountAsync(6);
        await page.Clock.InstallAsync();
        await page.Clock.PauseAtAsync(DateTime.UtcNow.AddHours(1));

        foreach (var secret in await secrets.AllAsync())
        {
            var (press, copy) = (secret.Locator("figcaption button").First, secret.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Copy", Exact = true }));
            await copy.ClickAsync();
            await Expect(copy).ToHaveAttributeAsync("data-done", "yes");

            var before = await press.InnerTextAsync();
            await press.ClickAsync();
            await Expect(press).ToHaveTextAsync(before == "Show" ? "Hide" : "Show");
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ANoticeThatWasClosedForGoodComesBackInTheStorybookWithAPress(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Notice", engine: engine);
        var (notice, close, again) = (page.Locator("#closed-for-good .piu-notice"), page.Locator("#closed-for-good .piu-notice > button"), page.Locator("#closed-for-good").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show it again" }));
        await Expect(notice).ToBeVisibleAsync();
        await Expect(again).ToBeHiddenAsync();

        await close.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(notice).ToBeHiddenAsync();
        await Expect(again).ToBeFocusedAsync();
        await page.ReloadAsync();
        await Expect(again).ToBeVisibleAsync();
        await Expect(notice).ToBeHiddenAsync();

        await again.FocusAsync();
        await page.Keyboard.PressAsync("Enter");
        await Expect(notice).ToBeVisibleAsync();
        await Expect(close).ToBeFocusedAsync();
        await Expect(again).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADialogWithAKeyIsLeftOnlyOnceTheKeyIsSaved(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Dialog", engine: engine);
        await Expect(page.Locator(".live:not([aria-busy]) > #key")).ToHaveCountAsync(1);
        var dialog = page.Locator("#key:modal");
        await page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "a new API key" }).ClickAsync();
        await Expect(dialog).ToHaveCountAsync(1);

        await page.Keyboard.PressAsync("Escape");
        await page.Mouse.ClickAsync(5, 300);
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show" }).ClickAsync();
        await Expect(dialog.Locator("pre")).ToHaveTextAsync("piu_example_not_a_key");

        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "I’ve saved it" }).ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task WhatAppearsIsMetOnceHoweverItIsPutTogether()
    {
        var page = await storybook.OpenAsync("/Components/Button", 1280, Engine.Chrome);

        var met = await page.EvaluateAsync<int[]>("""
            async () => {
              const met = new Map(), list = document.createElement('ul'); PIU.arrives('[data-probe]', el => met.set(el, (met.get(el) ?? 0) + 1));
              document.body.append(list);
              for (let row = 0; row < 3; row++) { const item = document.createElement('li'), name = document.createElement('b'); item.dataset.probe = name.dataset.probe = ''; list.append(item); item.append(name); }
              await new Promise(requestAnimationFrame);
              return [...met.values()];
            }
            """);

        Assert.Equal([1, 1, 1, 1, 1, 1], met);
    }

    [Theory]
    [InlineData(Engine.Safari)]
    public async Task ALineThatFitsInItsOwnFontStopsScrollingOnceTheFontIsThere(Engine engine)
    {
        var page = await storybook.BlankAsync(engine, new BrowserNewPageOptions(), _ => { });
        var fonts = new TaskCompletionSource();
        await page.RouteAsync("**/*.woff2", async route =>
        {
            await fonts.Task;
            await route.ContinueAsync();
        });
        await page.AddInitScriptAsync("""
            new MutationObserver((_, watch) => {
              if (!document.head) return;
              document.head.insertAdjacentHTML('beforeend', `<style>:root { --font-display: 'Barlow Condensed', Verdana, 'DejaVu Sans' !important }</style>`);
              watch.disconnect();
            }).observe(document, { childList: true, subtree: true });
            """);
        await page.GotoAsync("/Components/Text", new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });
        var fits = page.Locator(".piu-formula").First;
        await Expect(fits).ToHaveAttributeAsync("tabindex", "0");

        fonts.SetResult();

        await Expect(fits).Not.ToHaveAttributeAsync("tabindex", "0");
        await page.CloseAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARowThatWasPulledToItsEndAndThenFitsIsNotLeftFaded(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Tabs", engine: engine);

        var seen = await page.EvaluateAsync<string[]>("""
            async () => {
              const rows = [['piu-tabs', 'a'], ['piu-rail', 'span'], ['piu-chips', 'span'], ['piu-formula', 'span']].map(([name, part]) => {
                const box = document.createElement('div'); box.style.cssText = 'container-type:inline-size;width:12rem';
                box.innerHTML = `<div class="${name}" ${name === 'piu-chips' ? 'data-rail' : ''} style="--item:5rem">${`<${part} class="${name === 'piu-chips' ? 'piu-chip' : ''}" style="display:inline-block;width:5rem">1</${part}>`.repeat(4)}</div>`;
                document.querySelector('main').append(box); return box.firstElementChild;
              });
              const look = () => rows.some(row => row.scrollWidth > row.clientWidth) + ' ' + rows.map(row => ['--fade-l', '--fade-r'].map(side => Math.round(Number.parseFloat(getComputedStyle(row).getPropertyValue(side)) || 0)).join(' ')).join(', ');
              const comesTo = async what => { for (const until = performance.now() + 30_000; look() !== what && performance.now() < until;) await new Promise(done => setTimeout(done, 50)); return look(); }, start = 'true 0 28, 0 28, 0 28, 0 28', seen = [await comesTo(start)];
              for (const row of rows) row.scrollLeft = 999; seen.push(await comesTo('true 28 0, 28 0, 28 0, 28 0'));
              for (const row of rows) row.parentElement.style.width = '29rem'; seen.push(await comesTo('false 0 0, 0 0, 0 0, 0 0'));
              for (const row of rows) { row.parentElement.style.width = '12rem'; row.scrollLeft = 0; } seen.push(await comesTo(start)); return seen;
            }
            """);

        const string atTheStart = "true 0 28, 0 28, 0 28, 0 28";
        Assert.Equal([atTheStart, "true 28 0, 28 0, 28 0, 28 0", "false 0 0, 0 0, 0 0, 0 0", atTheStart], seen);
        await page.CloseAsync();
    }

    [Theory]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(390, Engine.Chrome)]
    [InlineData(390, Engine.Safari)]
    public async Task ARailStartsAtTheOneThatIsPickedAndStaysWhereItIsOnTheNextPress(int width, Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Layout", width, engine);
        var rail = page.Locator(".live:not([aria-busy]) .piu-rail");
        var picked = rail.Locator("[aria-current]");
        const string inside = "e => { const rail = e.closest('.piu-rail').getBoundingClientRect(), own = e.getBoundingClientRect(); return own.left >= rail.left && own.right <= rail.right; }";
        Assert.True(await picked.EvaluateAsync<bool>(inside));

        await rail.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Jul 2026" }).ClickAsync();

        await Expect(picked).ToContainTextAsync("Jul");
        Assert.True(await picked.EvaluateAsync<bool>(inside));
    }

    [Theory]
    [Trait("Verifies", "LIB-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task GreyShapesHoldTheirRoomFromTheStartAndShowAfterHalfASecond(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Loading", engine: engine);
        await Expect(page.Locator(".live:not([aria-busy]) .piu-charts >> visible=true").GetByText("Clematis Rapsodia").First).ToBeVisibleAsync();
        await page.Locator(".live:not([aria-busy]) .piu-seg > label:has-text('12 s') >> visible=true").ClickAsync();

        var seen = await page.Locator(".live .shapes >> visible=true").EvaluateAsync<string[]>("""
            shapes => {
              shapes.style.animation = 'none';
              shapes.getBoundingClientRect();
              shapes.style.animation = '';
              const fades = shapes.getAnimations();
              return [0, 400, 1000].map(ms => {
                for (const each of fades) { each.pause(); each.currentTime = ms; }
                return `${Math.round(shapes.offsetHeight)} high, ${getComputedStyle(shapes).opacity === '0' ? 'nothing shows' : 'shapes show'}`;
              });
            }
            """);

        var height = seen[0].Split(' ')[0];
        Assert.True(int.Parse(height) > 200);
        Assert.Equal([$"{height} high, nothing shows", $"{height} high, nothing shows", $"{height} high, shapes show"], seen);
    }

    [Theory]
    [InlineData("LevelMap", ".piu-levelmap")]
    [InlineData("FilterField", ".piu-filterfield")]
    public async Task ManyThatComeAtOnceAreMeasuredTogetherAndNotOneByOne(string name, string part)
    {
        const int many = 40;
        var page = await storybook.OpenAsync($"/Components/{name}", 390);
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        var chrome = await page.Context.NewCDPSessionAsync(page);
        await chrome.SendAsync("Performance.enable");
        var before = await LayoutsAsync();

        await page.EvaluateAsync("""
            async ([part, many]) => {
              const one = [...document.querySelectorAll(part)].find(each => each.checkVisibility()), all = document.createElement('div');
              while (all.childElementCount < many) all.append(one.cloneNode(true));
              one.parentElement.append(all);
              for (let i = 0; i < 5; i++) await new Promise(requestAnimationFrame);
            }
            """, new object[] { part, many });

        Assert.InRange(await LayoutsAsync() - before, 1, many / 4);

        async Task<double> LayoutsAsync() => (await chrome.SendAsync("Performance.getMetrics"))!.Value.GetProperty("metrics").EnumerateArray().Single(each => each.GetProperty("name").GetString() == "LayoutCount").GetProperty("value").GetDouble();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutAConnectionTheMainButtonSaysSoAndTakesNoPressAndALinkStillWorks(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Button", engine: engine);
        var button = page.Locator(".live:not([aria-busy]) .play-stage .piu-btn");
        await button.EvaluateAsync("b => { b.taps = 0; b.addEventListener('click', () => b.taps++); }");

        await page.EvaluateAsync("document.documentElement.toggleAttribute('data-offline', true)");
        await Expect(button).ToHaveTextAsync("Record a scoreWaiting for the connection");
        await Expect(button.GetByText("Record a score")).ToBeHiddenAsync();
        await button.ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(page.Locator("a.piu-btn").First).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await page.GetByRole(AriaRole.Radio, new PageGetByRoleOptions { Name = "secondary" }).CheckAsync();
        await Expect(button.GetByText("Record a score")).ToBeVisibleAsync();
        await Expect(button.GetByText("Waiting for the connection")).ToBeHiddenAsync();

        await page.EvaluateAsync("document.documentElement.toggleAttribute('data-offline', false)");
        await Expect(button).ToHaveTextAsync("Record a score");
        await button.ClickAsync();
        Assert.Equal(1, await button.EvaluateAsync<int>("b => b.taps"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASongNameThatIsCutShowsWholeUnderAMouseAndOneThatFitsSaysNothingMore(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/ChartName", engine: engine);
        var names = page.Locator("#tight-places .piu-chartname >> visible=true");
        var tip = page.Locator(".piu-tip:popover-open");
        await names.First.ScrollIntoViewIfNeededAsync();
        await page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");

        await names.First.HoverAsync();
        await Expect(tip).ToBeVisibleAsync();
        Assert.Equal(SampleCharts.LongestName.Song.Name.ToString(), (await tip.InnerTextAsync()).Replace("\u200b", ""));

        await names.Nth(1).HoverAsync();
        await Expect(tip).ToHaveCountAsync(0);
        await Expect(names.Nth(1)).Not.ToHaveAttributeAsync("data-tip", new Regex(".", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ANameShowsWholeForAsLongAsTheMouseRestsOnItThoughThePageGrowsAboveIt(Engine engine)
    {
        const string grows = "() => new Promise(done => { addEventListener('scroll', done, { once: true }); document.querySelector('#examples').prepend(Object.assign(document.createElement('p'), { textContent: 'Late', style: 'height: 200px' })); })";
        var page = await storybook.OpenAsync("/Components/ChartName", engine: engine);
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        var name = page.Locator("#tight-places .piu-chartname >> visible=true").First;
        var tip = page.Locator(".piu-tip:popover-open");

        await name.HoverAsync();
        await GrowAsync();
        await Expect(tip).ToBeVisibleAsync();
        await GrowAsync();
        await GrowAsync();
        await Expect(tip).ToBeVisibleAsync();

        await page.Mouse.WheelAsync(0, 400);
        await Expect(tip).ToHaveCountAsync(0);
        return;

        Task GrowAsync() => page.EvaluateAsync(grows).WaitAsync(StorybookFixture.LongerThanItEverTakes);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AChartOnAPageOfTheStorybookIsALinkThatStaysThere(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/ChartName", engine: engine);
        var name = page.Locator("main .piu-chartname[href^='/Chart/'] >> visible=true").First;

        await name.ClickAsync();
        await page.EvaluateAsync("() => new Promise(requestAnimationFrame)");

        Assert.EndsWith("/Components/ChartName", page.Url);
        await Expect(name).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "WIRE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheMarkOfAStepFollowsWhatIsTypedAndHasAShapeForEachStateInGreyToo(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/FormSteps", engine: engine);
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        var step = page.Locator(".live .piu-formstep").Nth(1);
        await Expect(step).ToHaveAttributeAsync("data-state", "open");

        await step.Locator("textarea").PressSequentiallyAsync("One page");
        await Expect(step).ToHaveAttributeAsync("data-state", "changed");
        await Expect(step.Locator("textarea")).ToBeFocusedAsync();
        await step.Locator("textarea").FillAsync("");
        await Expect(step).ToHaveAttributeAsync("data-state", "open");

        var shapes = await page.Locator("#every-state .piu-formstep:first-child").EvaluateAllAsync<string[]>("""
            steps => steps.map(step => { const knot = step.querySelector('.knot'), { borderTopStyle, backgroundImage } = getComputedStyle(knot); return [borderTopStyle, backgroundImage === 'none' ? 'empty' : 'dot', getComputedStyle(knot.firstElementChild).opacity === '1' ? 'check' : ''].join(' ').trim(); })
            """);
        Assert.Equal(["solid empty", "solid dot", "solid empty check", "dashed empty", "dotted empty"], shapes);
    }

    [Theory]
    [Trait("Verifies", "WIRE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineInARowOrASentenceHasTheShapesOfTheLargeOnes(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Line", engine: engine);
        const string shape = """
            line => {
              const wire = line.querySelector('i'), { height, borderTopStyle, borderBottomStyle, borderTopWidth, backgroundImage } = getComputedStyle(wire), cross = getComputedStyle(line.matches('[data-large]') ? line.querySelector('.run') : wire, '::after');
              const isCut = line.dataset.wire === 'broken' && (backgroundImage !== 'none' || parseFloat(getComputedStyle(wire).right) > 10) && cross.backgroundImage.split('gradient').length === 3;
              return `${line.dataset.wire}: ${borderTopWidth === '0px' ? height : `${borderTopStyle}${borderBottomStyle === 'none' ? '' : ', twice'}`}${isCut ? ', cut with a cross' : ''}`;
            }
            """;

        var small = await page.Locator(".pg-kinds .piu-line").EvaluateAllAsync<string[]>($"lines => lines.map({shape})");
        Assert.Equal(["picked: 3px", "shared: 1.75px", "careful: solid, twice", "could-be: dotted", "waiting: dashed", "broken: 3px, cut with a cross", "broken: 2px, cut with a cross", "off: 1.5px", "picked: 3px"], small);

        var large = await page.Locator(".pg-pair .piu-line").EvaluateAllAsync<string[]>($"lines => lines.map({shape})");
        Assert.Equal(["careful: dashed, twice", "waiting: dashed", "broken: 2px, cut with a cross"], large);
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALargeLineDrawsItselfOnceAfterThePressThatConnects(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Line", engine: engine);
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        await page.EvaluateAsync("() => { window.drew = []; addEventListener('animationstart', e => drew.push(e.animationName), true); }");
        var line = page.Locator(".pg-invite .piu-line");
        await Expect(line).ToHaveAttributeAsync("data-wire", "could-be");

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Connect Set Planner", Exact = true }).ClickAsync();

        await Expect(line).ToHaveAttributeAsync("data-wire", "picked");
        await page.WaitForFunctionAsync("drew.length > 0");
        Assert.Equal(["piu-line-reaches"], await page.EvaluateAsync<string[]>("drew"));
    }

    [Theory]
    [Trait("Verifies", "WIRE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADayNobodyKnowsIsFainterThanADayWithNoneAndWhatFailedStandsOnTopInItsOwnColor(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/SmallBars", engine: engine);
        var rows = page.Locator("#examples .piu-listrow");
        await Expect(rows.Nth(2).Locator(".note")).ToHaveTextAsync("89 times in 3 days");

        const string looks = "bars => bars.map(bar => { const { opacity, height } = getComputedStyle(bar); return `${opacity} ${bar.style.getPropertyValue('--all') === '0' ? height : 'high'}`; })";
        var threeDays = await rows.Nth(2).Locator(".piu-smallbars > i").EvaluateAllAsync<string[]>(looks);
        Assert.Equal(Enumerable.Repeat("0.35 2px", 11).Concat(Enumerable.Repeat("1 high", 3)), threeDays);
        var withNone = await page.Locator("#every-state .state").Nth(2).Locator(".piu-smallbars > i").EvaluateAllAsync<string[]>(looks);
        Assert.Equal(["1 high", "1 2px", "1 high", "1 2px", "1 high"], withNone);
        Assert.True(await rows.Nth(1).Locator(".piu-smallbars > i").Nth(7).EvaluateAsync<bool>("""
            bar => {
              const { backgroundImage } = getComputedStyle(bar), red = bar.appendChild(document.createElement('b')); red.style.color = 'var(--danger)'; const danger = getComputedStyle(red).color;
              return backgroundImage.startsWith(`linear-gradient(${danger} `) && backgroundImage.split(danger).length === 2;
            }
            """));
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnTheOverviewWhereItIsDrawnSmallerEachLineStillEndsAtItsRow(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components", engine: engine);
        var board = page.Locator(".piu-lineboard").First;
        await Expect(board.Locator(".piu-lines > [data-id]")).ToHaveCountAsync(3);

        var astray = await board.EvaluateAsync<double[]>("""
            board => [...board.querySelectorAll('.piu-lineend')].map(end => {
              const line = board.querySelector(`.piu-lines > [data-id="${end.dataset.end}"] > .line`).getBoundingClientRect(), tap = end.querySelector('.tap').getBoundingClientRect();
              return Math.max(Math.abs(line.right - tap.left), Math.abs(line.bottom - (tap.top + tap.bottom) / 2));
            })
            """);

        Assert.All(astray, far => Assert.InRange(far, 0, 3));
    }
}
