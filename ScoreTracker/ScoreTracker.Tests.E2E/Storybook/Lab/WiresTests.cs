using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class WiresTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const double AHair = 1;

    private const string TheScript = "**/lines*.js";

    private const string WhatTheLinesDo = """
        window.moved = [];
        new MutationObserver(seen => seen.forEach(({ target: line, oldValue }) => {
          const { moves, id } = line.dataset; if (moves && moves !== oldValue && line.querySelector('.line').getAnimations().length > 0) moved.push(`${moves} ${id ?? ''}`.trim());
        })).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-moves'], attributeOldValue: true });
        window.linesOf = () => [...document.querySelectorAll('#board .piu-lines > [data-id]')]; const middle = at => (at.top + at.bottom) / 2;
        window.astray = () => {
          const board = document.getElementById('board'), svg = board.querySelector('.piu-lines').getBoundingClientRect(), isBeside = board.querySelector('.hub').getBoundingClientRect().right < board.querySelector('.ends').getBoundingClientRect().left;
          return Math.max(...[...board.querySelectorAll('.piu-lineend[data-wire]')].map(end => {
            const path = linesOf().find(g => g.dataset.id === end.dataset.end)?.querySelector('.line'), start = board.querySelector(`[data-start=${end.dataset.from}]`).getBoundingClientRect(), tap = end.querySelector('.tap').getBoundingClientRect(); if (!path) return 9999;
            const from = path.getPointAtLength(0), to = path.getPointAtLength(path.getTotalLength());
            return Math.max(Math.abs(svg.left + from.x - (isBeside ? start.right : start.left)), Math.abs(svg.top + from.y - middle(start)), Math.abs(svg.left + to.x - tap.left), Math.abs(svg.top + to.y - middle(tap)));
          }));
        };
        window.look = () => {
          let isOver = false, frames = 0, most = 0; const lastInEachFrame = document.body.appendChild(document.createElement('i')); lastInEachFrame.style = 'position:fixed;top:0;left:0;height:1px;width:1px';
          new ResizeObserver(() => { frames++; most = Math.max(most, astray()); }).observe(lastInEachFrame);
          const next = () => { if (isOver) { lastInEachFrame.remove(); return; } lastInEachFrame.style.width = `${1 + frames % 2}px`; requestAnimationFrame(next); }; requestAnimationFrame(next);
          window.seen = () => { isOver = true; return [frames, most]; };
        };
        window.switches = () => [...document.querySelectorAll('#board .ends input[role=switch]')].filter(box => box.checked).map(box => box.closest('.piu-lineend').dataset.end).join(', ');
        """;

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachLineRunsFromTheHubToItsRowInEveryFrameWhateverChanges(Engine engine)
    {
        await OpenWiresAsync(engine);
        await ExpectLinesAsync(7);

        await WithoutALineAstrayAsync("a row opens", async () => { await Title("two").ClickAsync(); await Expect(Box("about-two")).ToBeVisibleAsync(); });
        await WithoutALineAstrayAsync("the words get longer", async () => { await PressAsync("words"); await Expect(Title("two")).ToContainTextAsync("every mix"); });
        await WithoutALineAstrayAsync("a row asks", async () => { await Connect.ClickAsync(); await Expect(Button("Not now")).ToBeVisibleAsync(); await StillAsync(Box("row-asks")); await Page.WaitForTimeoutAsync(600); });
        await WithoutALineAstrayAsync("a phone is folded", () => WidthAsync(390));
        await WithoutALineAstrayAsync("it's opened", () => WidthAsync(750));
        await WithoutALineAstrayAsync("a row comes", async () => { await PressAsync("seven"); await Expect(Wire("seven")).ToHaveCountAsync(1); });
        await WithoutALineAstrayAsync("the row shuts", async () => { await Title("two").ClickAsync(); await Expect(Box("about-two")).ToHaveCountAsync(0); });
        await WithoutALineAstrayAsync("a desktop", () => WidthAsync(1280));
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnALongBoardWhoseWidthIsNoWholeNumberTheLastLineStillEndsAtItsRow(Engine engine)
    {
        await OpenWiresAsync(engine);
        await ExpectLinesAsync(7);

        await Page.EvaluateAsync("""() => { const board = document.getElementById('board'); board.style.width = '320.4px'; board.querySelector('.ends').style.paddingTop = '3000px'; }""");
        await FramesAsync(3);

        var astray = await Page.EvaluateAsync<double>("astray()");
        Assert.True(astray < AHair, $"a line was {astray:0.0} pixels from where it belongs");
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineMovesOnlyAfterAPressAndKeepsItsPlaceThroughEveryRedraw(Engine engine)
    {
        await OpenWiresAsync(engine, "?late=true");
        await ExpectLinesAsync(7);
        await Page.EvaluateAsync("linesOf().forEach(line => { line.isTheSame = true; })");
        await TicksAsync(2);
        Assert.Empty(await MovedAsync());
        Assert.True(await Page.EvaluateAsync<bool>("linesOf().every(line => line.isTheSame)"));

        await PressSwitchAsync("two");
        await Expect(Box("on")).ToHaveTextAsync("one, three, four, five, six");
        Assert.Equal(["back"], await MovedAsync());
        await PressAsync("seven");
        await ExpectLinesAsync(8);
        await Page.WaitForFunctionAsync("moved.length > 1");
        Assert.Equal(["back", "draws seven"], await MovedAsync());

        await PressAsync("seven");
        await ExpectLinesAsync(7);
        await Expect(Page.Locator("#board .piu-lines > g")).ToHaveCountAsync(7);
        Assert.Equal(["back", "draws seven", "back"], await MovedAsync());
        Assert.True(await Page.EvaluateAsync<bool>("linesOf().every(line => line.isTheSame)"));
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ForWhoWantsLessMotionItHappensAtOnce(Engine engine)
    {
        await OpenWiresAsync(engine, before: page => page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce }));

        await PressSwitchAsync("two");
        await PressAsync("seven");
        await ExpectLinesAsync(8);
        await Expect(Wire("two")).ToHaveAttributeAsync("data-wire", "off");

        Assert.Empty(await MovedAsync());
        await Expect(Page.Locator("#board .piu-lines > g")).ToHaveCountAsync(8);
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutItsScriptThereAreNoLinesAndEverythingElseIsThereAndWorks(Engine engine)
    {
        await OpenWiresAsync(engine, before: page => page.RouteAsync(TheScript, route => route.AbortAsync()));

        await PressSwitchAsync("two");
        await Expect(Box("on")).ToHaveTextAsync("one, three, four, five, six");
        await PressSwitchAsync("five");
        await Expect(Box("heard")).ToHaveTextAsync("two off | five off");
        await Expect(Switch("five")).ToBeCheckedAsync();
        await Title("three").ClickAsync();
        await Expect(Box("about-three")).ToBeVisibleAsync();

        Assert.Equal(0, await Page.Locator("#board .piu-lines > *").CountAsync());
        await Expect(Page.Locator("#board .piu-lines")).ToHaveAttributeAsync("aria-hidden", "true");
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheHubStandsAboveTheRowsOnAPhoneAndElsewhereBesideThemAndStaysWhileTheyScroll(Engine engine)
    {
        await OpenWiresAsync(engine);
        const string stands = "() => { const [hub, ends] = ['.hub', '.ends'].map(part => document.querySelector(`#board ${part}`).getBoundingClientRect()); return hub.bottom <= ends.top ? 'above' : hub.right <= ends.left ? 'beside' : 'over'; }";
        const string top = "() => document.querySelector('#board .hub').getBoundingClientRect().top";

        foreach (var (width, how) in new[] { (1280, "beside"), (750, "beside"), (390, "above") })
        {
            await WidthAsync(width);
            await Page.EvaluateAsync("scrollTo({ top: 0, behavior: 'instant' })");
            Assert.Equal(how, await Page.EvaluateAsync<string>(stands));

            await WithoutALineAstrayAsync($"the rows scroll at {width}", async () => { await Page.EvaluateAsync("scrollTo({ top: 260, behavior: 'instant' })"); await FramesAsync(3); });
            if (how == "beside") Assert.Equal(16, await Page.EvaluateAsync<double>(top), 0);
            else Assert.True(await Page.EvaluateAsync<double>(top) < 0);
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineLightsUpWithItsRowAndAPressOnItOpensTheRow(Engine engine)
    {
        await OpenWiresAsync(engine);
        await Title("four").HoverAsync();
        await Expect(Wire("four")).ToHaveAttributeAsync("data-lit", "");
        await Expect(Page.Locator("#board [data-lit]")).ToHaveCountAsync(1);

        var on = await Wire("three").Locator(".line").EvaluateAsync<double[]>("path => { const at = path.ownerSVGElement.getBoundingClientRect(), { x, y } = path.getPointAtLength(path.getTotalLength() * .6); return [at.left + x, at.top + y]; }");
        await Page.Mouse.MoveAsync((float)on[0], (float)on[1]);
        await Expect(Wire("three")).ToHaveAttributeAsync("data-lit", "");
        await Page.Mouse.ClickAsync((float)on[0], (float)on[1]);

        await Expect(Box("about-three")).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "WIRE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhileARowAsksItsLineIsDottedAndGoesWithTheQuestion(Engine engine)
    {
        await OpenWiresAsync(engine);
        await Expect(Wire("asks")).ToHaveCountAsync(0);

        await Connect.ClickAsync();
        await Expect(Wire("asks")).ToHaveAttributeAsync("data-wire", "could-be");
        await Page.Keyboard.PressAsync("Escape");

        await Expect(Wire("asks")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "WIRE-003")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task AFingerPulledOverSeveralSetsThemAllAndThePageHearsOnceWhenItIsLifted(Engine engine, bool phone)
    {
        await OpenWiresAsync(engine, phone: phone);
        await using var finger = await FingerAsync(engine, phone);

        await finger.DownAsync(await AtAsync("two"));
        await finger.MoveAsync(await AtAsync("five"));
        await ExpectSwitchedOnAsync("one, six");
        await TicksAsync(2);
        await finger.MoveAsync(await AtAsync("four"));
        await ExpectSwitchedOnAsync("one, five, six");
        await TicksAsync(2);
        await ExpectSwitchedOnAsync("one, five, six");
        await Expect(Box("heard")).ToHaveTextAsync("");
        await finger.UpAsync();

        await Expect(Box("on")).ToHaveTextAsync("one, five, six");
        await Expect(Box("heard")).ToHaveTextAsync("two, three, four off");
        await ExpectSwitchedOnAsync("one, five, six");
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY"));
        await TicksAsync(2);
        await Expect(Box("heard")).ToHaveTextAsync("two, three, four off");
    }

    [Theory]
    [Trait("Verifies", "WIRE-003")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    public async Task ARefusalInTheMiddleOfThreeGoesBackByItselfAndSoDoesItsLine(Engine engine, bool phone)
    {
        await OpenWiresAsync(engine, phone: phone);
        await using var finger = await FingerAsync(engine, phone);
        Line.Hold();
        await finger.DownAsync(await AtAsync("four"));
        await finger.MoveAsync(await AtAsync("six"));
        await finger.UpAsync();
        await ExpectSwitchedOnAsync("one, two, three");
        await Expect(Wire("five")).ToHaveAttributeAsync("data-wire", "off");
        await Page.EvaluateAsync("""
            window.shown = [switches()]; const look = () => { const now = switches(); if (shown.at(-1) !== now) shown.push(now); requestAnimationFrame(look); }; look();
            """);

        Line.LetGo();
        await Expect(Box("on")).ToHaveTextAsync("one, two, three, five");
        await ExpectSwitchedOnAsync("one, two, three, five");
        await Expect(Box("heard")).ToHaveTextAsync("four, five, six off");
        await Expect(Wire("five")).ToHaveAttributeAsync("data-wire", "shared");
        foreach (var off in new[] { "four", "six" }) await Expect(Wire(off)).ToHaveAttributeAsync("data-wire", "off");
        await TicksAsync(2);

        Assert.Equal(["one, two, three", "one, two, three, five"], await Page.EvaluateAsync<string[]>("shown"));

        await PressSwitchAsync("five");
        await Expect(Box("heard")).ToHaveTextAsync("four, five, six off | five off");
        await ExpectSwitchedOnAsync("one, two, three, five");
        await Expect(Wire("five")).ToHaveAttributeAsync("data-wire", "shared");
    }

    [Theory]
    [Trait("Verifies", "WIRE-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APullThatWentDownWithTheLineIsTakenBackOnceTheLineIsBack(Engine engine)
    {
        await OpenWiresAsync(engine);
        await using var finger = await FingerAsync(engine, phone: false);
        Line.Hold();
        await finger.DownAsync(await AtAsync("one"));
        await finger.MoveAsync(await AtAsync("three"));
        await finger.UpAsync();
        await ExpectSwitchedOnAsync("four, five, six");

        await LoseTheLineAsync();
        await BringTheLineBackAsync();

        await ExpectSwitchedOnAsync("one, two, three, four, five, six");
        foreach (var name in new[] { "one", "two", "three" }) await Expect(Wire(name)).ToHaveAttributeAsync("data-wire", "shared");
    }

    [Theory]
    [Trait("Verifies", "WIRE-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheClickAfterAPullReachesNothingAndTheNextOneDoes(Engine engine)
    {
        await OpenWiresAsync(engine);
        await using var finger = await FingerAsync(engine, phone: false);

        await UntilItIsHeardAsync(PullOverFourAndBackAsync, "heard", "three off");
        await Expect(Box("on")).ToHaveTextAsync("one, two, four, five, six");
        await TicksAsync(1);
        await Expect(Box("heard")).ToHaveTextAsync("three off");
        await ExpectSwitchedOnAsync("one, two, four, five, six");

        await UntilItIsHeardAsync(() => PressSwitchAsync("three"), "heard", "three off | three on");
        await Title("one").ClickAsync();
        await Expect(Box("about-one")).ToBeVisibleAsync();
        return;

        async Task PullOverFourAndBackAsync()
        {
            await finger.DownAsync(await AtAsync("three"));
            await finger.MoveAsync(await AtAsync("four"));
            await finger.MoveAsync(await AtAsync("three"));
            await finger.UpAsync();
        }
    }

    [Fact]
    [Trait("Verifies", "WIRE-003")]
    public async Task BesideTheSwitchesAFingerScrollsAndOnOneItDoesNot()
    {
        await OpenWiresAsync(Engine.Chrome, phone: true);
        await using var finger = await FingerAsync(Engine.Chrome, phone: true);
        var (x, y) = await AtAsync("five");

        await finger.DownAsync((x, y));
        await finger.MoveAsync((x, y - 60));
        await finger.UpAsync();
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY"));
        await Expect(Box("heard")).Not.ToHaveTextAsync("");

        var heard = await Box("heard").TextContentAsync();
        await finger.DownAsync((x + 180, y));
        await finger.MoveAsync((x + 180, y - 200));
        await finger.UpAsync();
        await Page.WaitForFunctionAsync("scrollY > 50");
        await Expect(Box("heard")).ToHaveTextAsync(heard!);
    }

    [Theory]
    [Trait("Verifies", "WIRE-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheUpAndDownKeysGoFromSwitchToSwitchAndSpaceTurnsOne(Engine engine)
    {
        await OpenWiresAsync(engine);
        await Switch("one").FocusAsync();

        foreach (var (key, at) in new[] { ("ArrowDown", "two"), ("ArrowDown", "three"), ("ArrowUp", "two") })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(Switch(at)).ToBeFocusedAsync();
        }

        await Page.Keyboard.PressAsync("Space");
        await Expect(Box("heard")).ToHaveTextAsync("two off");
        await Expect(Switch("two")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "WIRE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EveryKindOfLineHasAShapeOfItsOwnInEveryMix(Engine engine)
    {
        await OpenAsync("Kinds", engine);
        foreach (var mix in new[] { "phoenix2", "rise", "rise-arcade", "phoenix", "xx" })
        {
            var kinds = (await Page.EvaluateAsync<string[]>("""
                mix => {
                  document.documentElement.dataset.mix = mix;
                  const pixel = document.createElement('canvas').getContext('2d', { willReadFrequently: true }), light = color => { pixel.fillStyle = color; pixel.fillRect(0, 0, 1, 1); const [r, g, b] = [...pixel.getImageData(0, 0, 1, 1).data].map(part => (part / 255) ** 2.2); return r * .2126 + g * .7152 + b * .0722; };
                  const ground = light(getComputedStyle(document.body).backgroundColor), faint = color => (light(color) + .05) / (ground + .05) < 2;
                  return [...document.querySelectorAll('#map .piu-lines > [data-id]')].map(line => {
                    const { strokeWidth, strokeDasharray, stroke } = getComputedStyle(line.querySelector('.line')), cuts = line.querySelector('.line').getAttribute('d').match(/M/g).length - 1;
                    return [line.dataset.id, strokeWidth, strokeDasharray === 'none' ? 'whole' : strokeDasharray.replaceAll('px', ''), line.querySelector('.inner') ? 'double' : 'single', cuts ? 'cut' : 'uncut', faint(stroke) ? 'faint' : 'clear'].join(' ');
                  });
                }
                """, mix)).Order().ToArray();

            Assert.Equal(["Broken 3px whole single cut clear", "Careful 8.25px whole double uncut clear", "CouldBe 2px 1, 6 single uncut clear", "Off 1.5px whole single uncut faint", "Picked 3px whole single uncut clear",
                "Shared 1.75px whole single uncut clear", "Waiting 2px 9, 6 single uncut clear"], kinds);
        }
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMapStandsInThreeWaysAndItsLinesRunFromStopToStopInEach(Engine engine)
    {
        await OpenAsync("Kinds", engine);
        foreach (var (width, how) in new[] { (390, "right after its line"), (750, "beside the map"), (1280, "under the map") })
        {
            await WidthAsync(width);
            var (shows, astray) = (await Page.EvaluateAsync<string>("""
                () => {
                  const at = what => document.querySelector(`#map ${what}`).getBoundingClientRect(), shown = at('.shows'), open = at('[data-strand=Careful]'), next = at('[data-strand=CouldBe]'), last = at('.lines + .stop:last-child');
                  if (shown.top >= open.bottom && shown.bottom <= next.top + 1) return 'right after its line'; if (shown.left >= last.right) return 'beside the map'; return shown.top >= last.bottom ? 'under the map' : 'nowhere';
                }
                """), await Page.EvaluateAsync<double>("""
                () => {
                  const map = document.getElementById('map'), svg = map.querySelector('.piu-lines').getBoundingClientRect(), stops = [...map.querySelectorAll('.stop')].map(stop => stop.getBoundingClientRect());
                  const far = (at, stop) => Math.max(stop.left - at.x, at.x - stop.right, stop.top - at.y, at.y - stop.bottom), page = ({ x, y }) => ({ x: svg.left + x, y: svg.top + y });
                  return Math.max(...[...map.querySelectorAll('.piu-lines > [data-id]')].map(line => {
                    const path = line.querySelector('.line'), k = map.querySelector(`[data-side=in] [data-strand=${line.dataset.id}]`) ? 0 : 1;
                    return Math.max(Math.abs(far(page(path.getPointAtLength(0)), stops[k])), Math.abs(far(page(path.getPointAtLength(path.getTotalLength())), stops[k + 1])));
                  }));
                }
                """));

            Assert.Equal((width, how), (width, shows));
            Assert.InRange(astray, 0, AHair);
            await Expect(Page.Locator("#map a.strand, #map a.stop")).ToHaveCountAsync(9);
            await Expect(Button("Link Discord")).ToHaveCountAsync(width == 390 ? 1 : 0);
        }
    }

    [Theory]
    [Trait("Verifies", "WIRE-001")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALongLinkAndALongNameStayInsideTheMapAtEverySize(Engine engine)
    {
        await OpenAsync("LongWords", engine);
        foreach (var width in new[] { 1280, 750, 390, 360 })
        {
            await WidthAsync(width);

            var sticksOut = await Page.EvaluateAsync<string[]>("""
                () => [...document.querySelectorAll('#map :is(.strand, .stop) *')].filter(part => part.textContent.trim()).filter(part => {
                  const words = document.createRange(), box = part.closest('.strand, .stop').getBoundingClientRect(); words.selectNodeContents(part);
                  const { left, right } = words.getBoundingClientRect(); return right > box.right + 1 || left < box.left - 1;
                }).map(part => part.textContent).concat(document.documentElement.scrollWidth > innerWidth ? ['the page'] : [])
                """);

            Assert.True(sticksOut.Length == 0, $"At {width} these stick out: {string.Join(" | ", sticksOut)}");
        }
    }

    private ILocator Wire(string name) => Page.Locator($"#board .piu-lines > [data-id={name}]");

    private ILocator Switch(string name) => Page.GetByRole(AriaRole.Switch, new PageGetByRoleOptions { Name = $"{name} can read" });

    private ILocator Connect => Page.Locator("#row-asks [data-ask]");

    private ILocator Title(string name) => Page.Locator($"#row-{name} .title");

    private Task OpenWiresAsync(Engine engine, string how = "", bool phone = false, Func<IPage, Task>? before = null) => OpenAsync($"LiveWires{how}", engine, phone, async page =>
    {
        await page.AddInitScriptAsync(WhatTheLinesDo);
        if (before != null) await before(page);
    });

    private async Task PressSwitchAsync(string name)
    {
        var (x, y) = await AtAsync(name);
        await Page.Mouse.ClickAsync(x, y);
    }

    private async Task WidthAsync(int width)
    {
        await Page.SetViewportSizeAsync(width, 800);
        await Page.WaitForFunctionAsync("width => innerWidth === width", width);
        await FramesAsync(2);
    }

    private Task ExpectLinesAsync(int many) => Page.WaitForFunctionAsync("many => linesOf().length === many", many);

    private Task ExpectSwitchedOnAsync(string names) => Page.WaitForFunctionAsync("names => switches() === names", names);

    private Task<string[]> MovedAsync() => Page.EvaluateAsync<string[]>("moved");

    private async Task WithoutALineAstrayAsync(string when, Func<Task> change)
    {
        await Page.EvaluateAsync("look()");
        await FramesAsync(2);
        await change();
        await FramesAsync(3);
        var seen = await Page.EvaluateAsync<double[]>("seen()");
        Assert.True(seen[0] > 2 && seen[1] < AHair, $"{when}: a line was {seen[1]:0.0} pixels from where it belongs, in one of {seen[0]} frames");
    }

    private async Task<(float X, float Y)> AtAsync(string name)
    {
        var at = (await Switch(name).BoundingBoxAsync())!;
        return (at.X + at.Width / 2, at.Y + at.Height / 2);
    }

    private async Task<Finger> FingerAsync(Engine engine, bool phone) => new(Page, engine == Engine.Chrome && phone ? await Page.Context.NewCDPSessionAsync(Page) : null);

    private sealed class Finger(IPage page, ICDPSession? touch) : IAsyncDisposable
    {
        private const int Steps = 6;

        private (float X, float Y) _at;

        public async Task DownAsync((float X, float Y) at)
        {
            _at = at;
            if (touch != null)
            {
                await TouchAsync("touchStart", at);
                return;
            }

            await page.Mouse.MoveAsync(at.X, at.Y);
            await page.Mouse.DownAsync();
        }

        public async Task MoveAsync((float X, float Y) to)
        {
            for (var i = 1; i <= Steps; i++)
            {
                var now = (_at.X + (to.X - _at.X) * i / Steps, _at.Y + (to.Y - _at.Y) * i / Steps);
                if (touch != null) await TouchAsync("touchMove", now);
                else await page.Mouse.MoveAsync(now.Item1, now.Item2);
            }

            _at = to;
        }

        public Task UpAsync() => touch != null ? TouchAsync("touchEnd", null) : page.Mouse.UpAsync();

        public ValueTask DisposeAsync() => touch == null ? ValueTask.CompletedTask : new ValueTask(touch.DetachAsync());

        private Task TouchAsync(string type, (float X, float Y)? at) => touch!.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type, ["touchPoints"] = at is { } point ? [new Dictionary<string, object> { ["x"] = point.X, ["y"] = point.Y }] : Array.Empty<object>()
        });
    }
}
