using System.Net;
using System.Web;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RecapPageTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private HttpClient _client = null!;
    private IPage _page = null!;
    private string _deck = null!;

    public RecapPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        var lastSong = await _fixture.Seed.SeedPhoenix2ChartAsync("Log In", 20, "Single");
        _deck = $$"""
                  {
                    "facts": [],
                    "cover": { "mixes": ["Phoenix2", "Phoenix"], "isOnKeyboard": false },
                    "goodbye": { "passedCharts": 415, "lastSong": { "day": "2026-08-01", "chartId": "{{lastSong}}" } }
                  }
                  """;
        _client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            { BaseAddress = new Uri(_fixture.BaseUrl) };
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _browser.DisposeAsync();
    }

    private async Task<string> ARecap(bool isPublic = true, string name = "PLAYERONE", bool isLive = true)
    {
        if (isLive) await _fixture.Seed.SeedToggleAsync("Recap2026", "Live");
        var player = await _fixture.Seed.SeedUserAsync(name, isPublic);
        await _fixture.Seed.SeedRecapAsync(player, _deck);
        return $"/Player/{player}/Recap/2026";
    }

    private async Task SignInAs(Guid userId)
    {
        using var answer = await _client.PostAsync("/Login/Dev",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["userId"] = userId.ToString() }));
    }

    private Task Open(string recap, int width = 1440, int height = 900)
    {
        return OpenIn(_page, recap, width, height);
    }

    private static async Task OpenIn(IPage page, string recap, int width, int height)
    {
        await page.SetViewportSizeAsync(width, height);
        await page.GotoAsync(recap);
        await page.WaitForFunctionAsync(
            "[...document.querySelectorAll('.s')].every(s => s.style.contentVisibility === 'visible' && !s.classList.contains('in'))");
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

    private Task ExpectSlide(string slide)
    {
        return ExpectToRest(slide, "Math.abs(slide.getBoundingClientRect().top) < 3");
    }

    private Task ExpectTheFootOf(string slide)
    {
        return ExpectToRest(slide, "Math.abs(slide.getBoundingClientRect().bottom - innerHeight) < 3");
    }

    private async Task ExpectToRest(string name, string isInPlace)
    {
        const string marked = "[...document.querySelectorAll('.s')][[...document.querySelectorAll('.life i')].findIndex(bar => bar.className === 'at')]";
        try
        {
            await _page.WaitForFunctionAsync(
                $$"""name => { const slide = document.querySelector('.s.' + name); return slide === {{marked}} && {{isInPlace}}; }""", name);
        }
        catch (TimeoutException)
        {
            Assert.Fail($"expected to rest on {name}, but the page says it is on \"{await _page.EvaluateAsync<string>($"{marked}?.className")}\", {await _page.EvaluateAsync<double>("document.querySelector('.deck').scrollTop / innerHeight")} screens down");
        }
    }

    private Task GivenMoreSlides(int more, string last = "")
    {
        return _page.RouteAsync("**/Recap/2026", async route =>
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

    private Task GoTo(string slide)
    {
        return _page.EvaluateAsync(
            "slide => document.querySelector('.deck').scrollTo({ top: document.querySelector('.s.' + slide).offsetTop, behavior: 'instant' })",
            slide);
    }

    private async Task PushTheTrackpad(int way)
    {
        const int peak = 140;
        const int twoArriveAsOne = 45;
        var sizes = new[] { .15, .4, .7, .9 }.Concat(Enumerable.Range(0, 180).Select(i => Math.Exp(-i / 36.0)))
            .Select(share => way * Math.Max(1, Math.Round(peak * share))).ToArray();
        sizes[twoArriveAsOne] *= 2;
        await _page.EvaluateAsync("""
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
            if (isSignedIn) await SignInAs(await _fixture.Seed.SeedUserAsync("PLAYERTWO"));
            foreach (var address in new[] { recap, $"/Player/{Guid.NewGuid()}/Recap/2026", recap.Replace("2026", "2031") })
            {
                using var answer = await _client.GetAsync(address);
                var page = await answer.Content.ReadAsStringAsync();
                Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
                Assert.Contains("nf-miss", page);
                Assert.Contains($"redirectUrl={HttpUtility.UrlEncode(address)}", page);
            }
        }

        await SignInAs(await _fixture.Seed.SeedOwnerAsync());
        using var forTheOwner = await _client.GetAsync(recap);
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

        using var answer = await _client.GetAsync(recap);
        var page = await answer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Contains("PLAYERONE &#xB7; PIU Scores 2026</title>", page.Replace("·", "&#xB7;"));
        Assert.Contains("<html lang=\"en-US\">", page);
        Assert.Contains("name=\"robots\" content=\"noindex\"", page);
        foreach (var words in new[] { "PIU Scores presents", "Goodbye, Phoenix", "August 1", "Log In S20", ">415<" })
            Assert.Contains(words, page);
        foreach (var ofTheApp in new[] { "shell-appbar", "bottom-nav", "blazor.web.js", "--mix-", "googleapis" })
            Assert.DoesNotContain(ofTheApp, page);
        Assert.False(answer.Headers.Contains("Set-Cookie"), "a recap writes no cookie");

        using var switched = await _client.GetAsync("/Mix/Set?mix=Rise&redirectUrl=/");
        Assert.Equal(page, await _client.GetStringAsync(recap));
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
            if (isSignedIn) await SignInAs(await _fixture.Seed.SeedUserAsync("PLAYERTWO"));
            foreach (var address in new[] { recap, nobodys })
            {
                using var answer = await _client.GetAsync(address);
                Assert.Equal((HttpStatusCode.Redirect, "/"), (answer.StatusCode, answer.Headers.Location?.ToString()));
            }
        }

        await SignInAs(Guid.Parse(recap.Split('/')[2]));
        using var theirOwn = await _client.GetAsync(recap);
        Assert.Equal(HttpStatusCode.OK, theirOwn.StatusCode);
        Assert.True(theirOwn.Headers.CacheControl?.NoStore, "the browser keeps no copy");
    }

    [Fact]
    [Trait("Verifies", "DECK-015")]
    public async Task TheNameOverASlideLeadsToThePlayersPage()
    {
        var recap = await ARecap();
        await Open(recap);
        await _page.Keyboard.PressAsync("End");
        await ExpectSlide("bye");

        await _page.Locator(".bye .np").ClickAsync();

        await Expect(_page).ToHaveURLAsync(_fixture.BaseUrl + recap.Replace("/Recap/2026", string.Empty));
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task TheWheelTheKeysAndTheButtonGoOneSlideOnOrBack()
    {
        await Open(await ARecap());
        await _page.Mouse.MoveAsync(700, 450);

        await _page.Mouse.WheelAsync(0, 100);
        await ExpectSlide("bye");
        await _page.WaitForTimeoutAsync(200);
        await _page.Mouse.WheelAsync(0, -100);
        await ExpectSlide("cover");
        await _page.Locator(".step").ClickAsync();
        await ExpectSlide("bye");
        foreach (var (back, on) in new[] { ("ArrowUp", "ArrowDown"), ("PageUp", "PageDown"), ("ArrowLeft", "ArrowRight"), ("Home", "End"), ("Home", "Space") })
        {
            await _page.Keyboard.PressAsync(back);
            await ExpectSlide("cover");
            await _page.Keyboard.PressAsync(on);
            await ExpectSlide("bye");
        }
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task AStepRightAfterAJumpStartsFromWhereItWent()
    {
        await Open(await ARecap());
        await _page.Keyboard.PressAsync("End");
        await ExpectSlide("bye");

        await _page.EvaluateAsync("""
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
        await _page.Mouse.MoveAsync(700, 450);
        await _page.Keyboard.PressAsync("End");
        await ExpectSlide("long");

        await _page.Mouse.WheelAsync(0, 100);
        await _page.WaitForFunctionAsync("document.querySelector('.inside').scrollTop === 100");
        await ExpectSlide("long");
        await _page.WaitForTimeoutAsync(200);
        await _page.Mouse.WheelAsync(0, -100);
        await _page.WaitForFunctionAsync("document.querySelector('.inside').scrollTop === 0");
        await ExpectSlide("long");
        await _page.WaitForTimeoutAsync(200);
        await _page.Mouse.WheelAsync(0, -100);
        await ExpectSlide("more1");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task PastTheFootOfTheLastSlideThereIsNowhereToGo()
    {
        await Open(await ARecap(), 1200, 500);
        await _page.Mouse.MoveAsync(600, 250);
        await _page.Keyboard.PressAsync("End");
        await ExpectSlide("bye");
        await _page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheFootOf("bye");

        await _page.Mouse.WheelAsync(0, 100);
        await _page.WaitForTimeoutAsync(400);
        await ExpectTheFootOf("bye");
        await _page.Keyboard.PressAsync("ArrowDown");
        await _page.WaitForTimeoutAsync(400);
        await ExpectTheFootOf("bye");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task OnAPhoneOnItsSideASwipeStopsAtTheFootBeforeTheNextSlide()
    {
        await Open(await ARecap(), 844, 390);

        await _page.EvaluateAsync("document.querySelector('.deck').scrollBy({ top: innerHeight * 1.2, behavior: 'instant' })");

        await ExpectTheFootOf("cover");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task AScrollThatStopsBetweenTwoSlidesComesToRestOnOne()
    {
        await Open(await ARecap(), 390, 844);

        await _page.EvaluateAsync("document.querySelector('.deck').scrollBy({ top: innerHeight * .6, behavior: 'instant' })");

        await ExpectSlide("bye");
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task FoldingUnfoldingAndTurningKeepTheSlideAndFitItToTheNewScreen()
    {
        var recap = await ARecap();
        var openedAnew = await _browser.NewPageAsync();
        await Open(recap, 411, 860);
        await _page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");

        foreach (var (width, height) in new[] { (750, 740), (844, 390), (390, 844), (984, 970) })
        {
            await OpenIn(openedAnew, recap, width, height);
            await _page.SetViewportSizeAsync(width, height);
            await ExpectTheTitleOf(_page, openedAnew);
            await ExpectSlide("bye");
        }
    }

    [Fact]
    [Trait("Verifies", "DECK-017")]
    public async Task ASlideTallerThanTheScreenIsReadToItsEndFirst()
    {
        await Open(await ARecap(), 844, 390);

        await _page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheFootOf("cover");
        await _page.Keyboard.PressAsync("ArrowDown");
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

        var cut = await _page.EvaluateAsync<string[]>("""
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
        await Expect(_page.Locator(".s.bye")).ToHaveClassAsync("s bye wait");

        await _page.Keyboard.PressAsync("ArrowDown");
        await Expect(_page.Locator(".s.bye")).ToHaveClassAsync("s bye");
        await _page.Keyboard.PressAsync("ArrowUp");
        await ExpectSlide("cover");
        await _page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");

        Assert.Equal(0, await _page.EvaluateAsync<int>("document.getAnimations().length"));
    }

    [Fact]
    [Trait("Verifies", "DECK-019")]
    public async Task WithLessMotionNothingMoves()
    {
        await _page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await _page.GotoAsync(await ARecap());

        Assert.Equal(0, await _page.EvaluateAsync<int>("document.getAnimations().length"));
        await _page.WaitForFunctionAsync("document.querySelectorAll('.life i').length === 2");
        await _page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlide("bye");
        Assert.Equal(0, await _page.EvaluateAsync<int>("document.getAnimations().length"));
        Assert.Equal(0, await _page.EvaluateAsync<int>("document.querySelectorAll('.wait, .in').length"));
    }

    [Theory]
    [InlineData("en-US", 390, 844)]
    [InlineData("ja-JP", 750, 740)]
    [InlineData("fr-FR", 1440, 900)]
    [Trait("Verifies", "DECK-016")]
    public async Task WithoutScriptsTheSlidesStandFinishedOneUnderTheOther(string language, int width, int height)
    {
        var recap = await ARecap(name: "Somebody Who Typed A Very Long Name In Here");
        await using var browser = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            { BaseURL = _fixture.BaseUrl, JavaScriptEnabled = false, ViewportSize = new ViewportSize { Width = width, Height = height } });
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
