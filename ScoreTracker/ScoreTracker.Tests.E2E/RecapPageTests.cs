using System.Net;
using System.Web;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapPageTests(E2EAppFixture fixture) : RecapBrowserTestBase(fixture)
{
    private string _deck = null!;

    protected override async Task SeedAsync()
    {
        var lastSong = await Fixture.Seed.SeedPhoenix2ChartAsync("Log In", 20, "Single");
        _deck = $$"""
                  {
                    "facts": [],
                    "cover": { "mixes": ["Phoenix2", "Phoenix"], "isOnKeyboard": false },
                    "goodbye": { "passedCharts": 415, "lastSong": { "day": "2026-08-01", "chartId": "{{lastSong}}" } }
                  }
                  """;
    }

    private async Task<string> ARecap(bool isPublic = true, string name = "PLAYERONE", bool isLive = true)
    {
        var recap = await ARecapOf(_deck, isPublic, name, isLive);
        await SignInTheBrowserAsThePlayerOf(recap);
        return recap;
    }

    private static async Task ExpectTheTitleOf(IPage page, IPage openedAnew)
    {
        const string sizeOfTheTitle = """
            (() => {
                const { fontSize, fontStretch } = getComputedStyle(document.querySelector('.bye h2'));
                return `${fontSize} ${fontStretch}`;
            })()
            """;
        await page.WaitForFunctionAsync($"size => {sizeOfTheTitle} === size",
            await openedAnew.EvaluateAsync<string>(sizeOfTheTitle));
    }

    private Task GivenMoreSlides(int more, string last = "")
    {
        return Page.RouteAsync("**/Recap/2026", async route =>
        {
            var answer = await route.FetchAsync();
            var page = await answer.TextAsync();
            var from = page.IndexOf("<section class=\"s bye\"", StringComparison.Ordinal);
            var to = page.IndexOf("</section>", from, StringComparison.Ordinal) + "</section>".Length;
            var copies = Enumerable.Range(1, more)
                .Select(n => page[from..to].Replace("s bye", $"s bye more{n}").Replace("t-bye", $"t-more{n}"));
            await route.FulfillAsync(new RouteFulfillOptions
                { Response = answer, Body = page.Insert(to, string.Concat(copies) + last) });
        });
    }

    private async Task PushTheTrackpad(int way)
    {
        const int peak = 140;
        const int twoArriveAsOne = 45;
        var sizes = new[] { .15, .4, .7, .9 }.Concat(Enumerable.Range(0, 180).Select(i => Math.Exp(-i / 36.0)))
            .Select(share => way * Math.Max(1, Math.Round(peak * share))).ToArray();
        sizes[twoArriveAsOne] *= 2;
        await Page.EvaluateAsync("""
            async sizes => {
                const began = performance.now();
                for (const [i, size] of sizes.entries()) {
                    while (performance.now() - began < i * 16) await new Promise(requestAnimationFrame);
                    const wheel = new WheelEvent('wheel', { deltaY: size, bubbles: true, cancelable: true });
                    Object.defineProperty(wheel, 'timeStamp', { value: began + i * 16 });
                    document.elementFromPoint(innerWidth / 2, innerHeight / 2).dispatchEvent(wheel);
                }
            }
            """, sizes);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "TOGGLE-002")]
    public async Task UntilItIsLiveTheAddressAnswersLikeOneNoPageHasButForTheOwner()
    {
        var recap = await ARecap(isLive: false);

        foreach (var isSignedIn in new[] { false, true })
        {
            if (isSignedIn) await SignInAs(await Fixture.Seed.SeedUserAsync("PLAYERTWO"));
            foreach (var address in new[] { "/Recap/2026", recap, $"/Player/{Guid.NewGuid()}/Recap/2026", recap.Replace("2026", "2031") })
            {
                using var answer = await Client.GetAsync(address);
                var page = await answer.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
                Assert.Contains("nf-miss", page);
                Assert.Contains($"redirectUrl={HttpUtility.UrlEncode(address)}", page);
            }
        }

        await SignInAs(await Fixture.Seed.SeedOwnerAsync());
        using var forTheOwner = await Client.GetAsync(recap);
        Assert.Equal(HttpStatusCode.OK, forTheOwner.StatusCode);
    }

    [Fact]
    [Trait("Verifies", "DECK-016")]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "THEME-002")]
    [Trait("Verifies", "LANG-005")]
    [Trait("Verifies", "CURMIX-007")]
    public async Task ThePageArrivesWholeOutsideTheAppWhateverTheMixInView()
    {
        var recap = await ARecap();

        using var answer = await Client.GetAsync(recap);
        var page = await answer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Contains("PLAYERONE &#xB7; PIU Scores 2026</title>", page.Replace("·", "&#xB7;"));
        Assert.Contains("<html lang=\"en-US\">", page);
        Assert.Contains("name=\"robots\" content=\"noindex\"", page);
        foreach (var words in new[] { "PIU Scores presents", "Goodbye, Phoenix", "August 1", "Log In S20", ">415<" })
            Assert.Contains(words, page);
        foreach (var ofTheApp in new[] { "data-panel=\"bar\"", "data-panel=\"slots\"", "blazor.web.js", "--mix-", "googleapis" })
            Assert.DoesNotContain(ofTheApp, page);
        Assert.False(answer.Headers.Contains("Set-Cookie"), "a recap writes no cookie");

        using var switched = await Client.GetAsync("/Mix/Set?mix=Rise&redirectUrl=/");
        Assert.Equal(page, await Client.GetStringAsync(recap));
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersRecapSendsEverybodyElseHome()
    {
        var recap = await ARecap(isPublic: false);
        var nobodys = $"/Player/{Guid.NewGuid()}/Recap/2026";

        foreach (var isSignedIn in new[] { false, true })
        {
            if (isSignedIn) await SignInAs(await Fixture.Seed.SeedUserAsync("PLAYERTWO"));
            foreach (var address in new[] { recap, nobodys })
            {
                using var answer = await Client.GetAsync(address);
                Assert.Equal((HttpStatusCode.Redirect, "/"), (answer.StatusCode, answer.Headers.Location?.ToString()));
            }
        }

        await SignInAs(Guid.Parse(recap.Split('/')[2]));
        using var theirOwn = await Client.GetAsync(recap);
        Assert.Equal(HttpStatusCode.OK, theirOwn.StatusCode);
        Assert.True(theirOwn.Headers.CacheControl?.NoStore, "the browser keeps no copy");
    }

    [Fact]
    [Trait("Verifies", "DECK-015")]
    public async Task TheNameOverASlideLeadsToThePlayersPage()
    {
        var recap = await ARecap();
        await Open(recap);
        await Page.Keyboard.PressAsync("End");
        await ExpectSlide("bye");

        await Page.Locator(".bye .np").ClickAsync();

        await Expect(Page).ToHaveURLAsync(Fixture.BaseUrl + recap.Replace("/Recap/2026", string.Empty));
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task TheWheelTheKeysAndTheButtonGoOneSlideOnOrBack()
    {
        await Open(await ARecap());
        await Page.Mouse.MoveAsync(700, 450);

        await Page.Mouse.WheelAsync(0, 100);
        await ExpectSlide("bye");
        await Page.WaitForTimeoutAsync(200);
        await Page.Mouse.WheelAsync(0, -100);
        await ExpectSlide("cover");
        await Page.Locator(".step").ClickAsync();
        await ExpectSlide("bye");
        foreach (var (back, on) in new[] { ("ArrowUp", "ArrowDown"), ("PageUp", "PageDown"), ("ArrowLeft", "ArrowRight"), ("Home", "End"), ("Home", "Space") })
        {
            await Page.Keyboard.PressAsync(back);
            await ExpectSlide("cover");
            await Page.Keyboard.PressAsync(on);
            await ExpectSlide("bye");
        }
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task AStepRightAfterAJumpStartsFromWhereItWent()
    {
        await Open(await ARecap());
        await Page.Keyboard.PressAsync("End");
        await ExpectSlide("bye");

        await Page.EvaluateAsync("""
            () => {
                dispatchEvent(new KeyboardEvent('keydown', { key: 'Home' }));
                document.querySelector('.step').click();
            }
            """);

        await ExpectSlide("bye");
    }

    [Theory]
    [InlineData(1, "more4")]
    [InlineData(-1, "more2")]
    [Trait("Verifies", "DECK-017")]
    public async Task OnePushOfATrackpadGoesOneSlideHoweverLongItRunsOut(int way, string next)
    {
        await GivenMoreSlides(6);
        await Open(await ARecap());
        await GoTo("more3");
        await ExpectSlide("more3");

        await PushTheTrackpad(way);

        await ExpectSlide(next);
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task APushInALowWindowReadsTheSlideToItsFootFirst()
    {
        await GivenMoreSlides(3);
        await Open(await ARecap(), 1200, 500);
        await GoTo("more1");
        await ExpectSlide("more1");

        await PushTheTrackpad(1);
        await ExpectTheFootOf("more1");
        await PushTheTrackpad(1);
        await ExpectSlide("more2");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task ASlideThatScrollsInsideItselfHasTheWheelUntilItsEnd()
    {
        await GivenMoreSlides(1, """
            <section class="s long" data-s="long" aria-labelledby="t-long"><h2 id="t-long">Long</h2>
            <div class="inside" style="position:absolute;inset:0;overflow-y:scroll"><div style="height:3000px"></div></div></section>
            """);
        await Open(await ARecap());
        await Page.Mouse.MoveAsync(700, 450);
        await Page.Keyboard.PressAsync("End");
        await ExpectSlide("long");

        await Page.Mouse.WheelAsync(0, 100);
        await Page.WaitForFunctionAsync("document.querySelector('.inside').scrollTop === 100");
        await ExpectSlide("long");
        await Page.WaitForTimeoutAsync(200);
        await Page.Mouse.WheelAsync(0, -100);
        await Page.WaitForFunctionAsync("document.querySelector('.inside').scrollTop === 0");
        await ExpectSlide("long");
        await Page.WaitForTimeoutAsync(200);
        await Page.Mouse.WheelAsync(0, -100);
        await ExpectSlide("more1");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task PastTheFootOfTheLastSlideThereIsNowhereToGo()
    {
        await Open(await ARecap(), 1200, 500);
        await Page.Mouse.MoveAsync(600, 250);
        await Page.Keyboard.PressAsync("End");
        await ExpectSlide("bye");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheFootOf("bye");

        await Page.Mouse.WheelAsync(0, 100);
        await Page.WaitForTimeoutAsync(400);
        await ExpectTheFootOf("bye");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.WaitForTimeoutAsync(400);
        await ExpectTheFootOf("bye");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task OnAPhoneOnItsSideASwipeStopsAtTheFootBeforeTheNextSlide()
    {
        await Open(await ARecap(), 844, 390);

        await Page.EvaluateAsync("document.querySelector('.deck').scrollBy({ top: innerHeight * 1.2, behavior: 'instant' })");

        await ExpectTheFootOf("cover");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task AScrollThatStopsBetweenTwoSlidesComesToRestOnOne()
    {
        await Open(await ARecap(), 390, 844);

        await Page.EvaluateAsync("document.querySelector('.deck').scrollBy({ top: innerHeight * .6, behavior: 'instant' })");

        await ExpectSlide("bye");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task FoldingUnfoldingAndTurningKeepTheSlideAndFitItToTheNewScreen()
    {
        var recap = await ARecap();
        var openedAnew = await Browser.NewPageAsync();
        await Open(recap, 411, 860);
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");

        foreach (var (width, height) in new[] { (750, 740), (844, 390), (390, 844), (984, 970) })
        {
            await OpenIn(openedAnew, recap, width, height);
            await Page.SetViewportSizeAsync(width, height);
            await ExpectTheTitleOf(Page, openedAnew);
            await ExpectSlide("bye");
        }
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task ASlideTallerThanTheScreenIsReadToItsEndFirst()
    {
        await Open(await ARecap(), 844, 390);

        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheFootOf("cover");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");
    }

    [Theory]
    [InlineData(360, 740)]
    [InlineData(750, 740)]
    [InlineData(844, 390)]
    [InlineData(1920, 1080)]
    [Trait("Verifies", "DECK-017")]
    public async Task ALongNameAndALongTitleGetSmallerAndAreNotCut(int width, int height)
    {
        await Open(await ARecap(name: "Somebody Who Typed A Very Long Name In Here") + "?culture=fr-FR", width, height);

        var cut = await Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('[data-fit]')].filter(title => {
                const words = document.createRange();
                words.selectNodeContents(title);
                const right = Math.max(...[...words.getClientRects()].map(line => line.right));
                return right > innerWidth || title.scrollWidth > title.clientWidth + 1;
            }).map(title => title.textContent)
            """);

        Assert.Empty(cut);
    }

    [Fact]
    [Trait("Verifies", "DECK-019")]
    public async Task ASlideArrivesOnceAndThenStandsStill()
    {
        await Open(await ARecap());
        await Expect(Page.Locator(".s.bye")).ToHaveClassAsync("s bye wait");

        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Page.Locator(".s.bye")).ToHaveClassAsync("s bye");
        await Page.Keyboard.PressAsync("ArrowUp");
        await ExpectSlide("cover");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");

        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
    }

    [Fact]
    [Trait("Verifies", "DECK-019")]
    public async Task WithLessMotionNothingMoves()
    {
        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(await ARecap());

        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
        await Page.WaitForFunctionAsync("document.querySelectorAll('.life i').length === 2");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.getAnimations().length"));
        Assert.Equal(0, await Page.EvaluateAsync<int>("document.querySelectorAll('.wait, .in').length"));
    }

    [Theory]
    [InlineData("en-US", 390, 844)]
    [InlineData("ja-JP", 750, 740)]
    [InlineData("fr-FR", 1440, 900)]
    [Trait("Verifies", "DECK-016")]
    public async Task WithoutScriptsTheSlidesStandFinishedOneUnderTheOther(string language, int width, int height)
    {
        var recap = await ARecap(name: "Somebody Who Typed A Very Long Name In Here");
        await using var browser = await Fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            { BaseURL = Fixture.BaseUrl, JavaScriptEnabled = false, ViewportSize = new ViewportSize { Width = width, Height = height } });
        var page = await browser.NewPageAsync();

        await page.GotoAsync($"{recap}?culture={language}");

        var wrong = await page.EvaluateAsync<string[]>("""
            () => {
                const linesOf = element => {
                    const words = document.createRange();
                    words.selectNodeContents(element);
                    return [...words.getClientRects()].filter(line => line.width > 1);
                };
                const [cover, bye] = [...document.querySelectorAll('.s')].map(slide => slide.getBoundingClientRect());
                const wrong = document.getAnimations().length ? ['something moves'] : [];
                if (cover.bottom > bye.top + 1) wrong.push('the slides are not one under the other');
                for (const words of document.querySelectorAll('.cover .by, .cover .who, .cover .mix, .bye .np b, .bye .tx')) {
                    const slide = words.closest('.s').getBoundingClientRect();
                    if (linesOf(words).some(line => line.top < slide.top - 1 || line.bottom > slide.bottom + 1 || line.right > slide.right + 1))
                        wrong.push(`cut: ${words.textContent}`);
                }
                const title = linesOf(document.querySelector('.bye h2'));
                if (title.some(line => line.right > innerWidth + 1)) wrong.push('the title is cut');
                const foot = Math.max(...title.map(line => line.bottom - line.height * .2));
                const isBeside = Math.max(...title.map(line => line.right)) < document.querySelector('.bye .tx').getBoundingClientRect().left;
                if (!isBeside && linesOf(document.querySelector('.bye .tx')).some(line => line.top < foot)) wrong.push('title and text lie on each other');
                return wrong;
            }
            """);
        Assert.Empty(wrong);
    }
}
