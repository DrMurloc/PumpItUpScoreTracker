using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class ArtistTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Songs => Page.Locator(".piu-songcard:visible");

    private ILocator Way(string words) => Page.Locator("[data-sp-stays] a").Filter(new LocatorFilterOptions { HasText = words });

    private ILocator More => Page.Locator("[data-sp-more]:visible");

    private async Task OpenArtistAsync(Engine engine, Func<string, Task>? before = null, bool phone = false)
    {
        await OpenAsync("SongArtist", engine, phone, FromAnotherPageAsync);
        await Page.RouteAsync("**/Artists/banya*", async route =>
        {
            var query = new Uri(route.Request.Url).Query;
            if (before != null) await before(query);
            await route.FulfillAsync(new RouteFulfillOptions { Response = await route.FetchAsync(new RouteFetchOptions { Url = $"{Line.Address}Lab/SongArtist{query}" }) });
        });
    }

    private Task AddressIsAsync(string address) => Page.WaitForFunctionAsync("address => location.pathname + location.search === address", $"/{address}");

    [Theory]
    [Trait("Verifies", "ARTIST-005")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheRestOfTheSongsComeTwentyFourAtATimeWithoutAskingAndWithoutMovingThePage(Engine engine, bool phone)
    {
        await OpenArtistAsync(engine, phone: phone);
        await Expect(Songs).ToHaveCountAsync(24);
        await More.EvaluateAsync("more => more.scrollIntoView({ block: 'center' })");
        await FramesAsync(2);
        await Page.EvaluateAsync("document.addEventListener('click', () => { window.pressedAt = scrollY; }, true)");
        var asked = Asked.Count(address => !address.Contains("piuimages", StringComparison.Ordinal));

        await More.ClickAsync();

        await Expect(Songs).ToHaveCountAsync(30);
        await Expect(More).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("document.activeElement.textContent === 'Song 25'");
        await FramesAsync(2);
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY - window.pressedAt"));
        Assert.Equal(asked, Asked.Count(address => !address.Contains("piuimages", StringComparison.Ordinal)));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherWayToLookIsDrawnWhereItStandsAndBackBringsTheFormerOne(Engine engine)
    {
        await OpenArtistAsync(engine);
        await Page.EvaluateAsync("document.querySelector('h1').dataset.still = 'here'");
        var steps = await Page.EvaluateAsync<int>("history.length");

        await Way("All").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Way("All")).ToHaveAttributeAsync("aria-current", "page");
        await AddressIsAsync("Artists/banya?Show=All");
        await Expect(Page.Locator(".piu-songcard")).ToHaveCountAsync(60);
        await Expect(Songs).ToHaveCountAsync(24);
        await Expect(Way("All")).ToBeFocusedAsync();
        Assert.Equal(steps + 1, await Page.EvaluateAsync<int>("history.length"));
        await BackAsync();
        await AddressIsAsync("Lab/SongArtist");
        await Expect(Page.Locator(".piu-songcard")).ToHaveCountAsync(30);
        await Expect(Page.Locator("[data-still]")).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackBeforeTheAnswerIsThereLeavesWhatTheAddressSays(Engine engine)
    {
        var answers = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await OpenArtistAsync(engine, _ => answers.Task);

        await Page.RunAndWaitForRequestAsync(() => Way("All").ClickAsync(), "**/Artists/banya?Show=All");
        await AddressIsAsync("Artists/banya?Show=All");
        await Page.RunAndWaitForResponseAsync(BackAsync, "**/Lab/SongArtist");
        await Page.RunAndWaitForResponseAsync(() =>
        {
            answers.SetResult();
            return Task.CompletedTask;
        }, "**/Artists/banya?Show=All");
        await FramesAsync(10);

        Assert.Equal("/Lab/SongArtist", await Page.EvaluateAsync<string>("location.pathname + location.search"));
        await Expect(Way("On Phoenix 2")).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Page.Locator(".piu-songcard")).ToHaveCountAsync(30);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAnswerThatOvertakesTheBrowsersNextFrameIsDrawnWhereItStandsToo(Engine engine)
    {
        await OpenArtistAsync(engine);
        Line.EachWay = TimeSpan.Zero;
        await Page.EvaluateAsync("window.isTheSamePage = true; window.requestAnimationFrame = frame => setTimeout(frame, 5_000); window.setTimeout = (later => (what, after, ...more) => later(what, after === 300 ? 2_000 : after, ...more))(window.setTimeout);");

        await Way("All").EvaluateAsync("way => way.click()");
        await Expect(Page.Locator(".piu-songcard")).ToHaveCountAsync(60);
        await Page.WaitForTimeoutAsync(2_500);

        Assert.True(await Page.EvaluateAsync<bool>("window.isTheSamePage === true"));
        await AddressIsAsync("Artists/banya?Show=All");
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressWhoseAnswerNeverArrivesFollowsItsLink(Engine engine)
    {
        await OpenArtistAsync(engine);
        await Page.RouteAsync("**/Artists/banya?Show=All", route => route.AbortAsync(), new PageRouteOptions { Times = 1 });
        await Page.EvaluateAsync("window.isTheSamePage = true");

        await Way("All").ClickAsync();

        await Expect(Page.Locator(".piu-songcard")).ToHaveCountAsync(60);
        await AddressIsAsync("Artists/banya?Show=All");
        await Expect(Way("All")).ToHaveAttributeAsync("aria-current", "page");
        Assert.False(await Page.EvaluateAsync<bool>("window.isTheSamePage === true"));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "CHLIST-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheListOfStepArtistsIsNarrowedAndBackUndoesItAndATabPressedTwiceIsNoStep(Engine engine)
    {
        await OpenAsync("StepArtists", engine, phone: true, before: FromAnotherPageAsync);
        await Expect(Page.Locator("[data-cl-first]")).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => history.state?.chartList");
        Assert.True(await Page.EvaluateAsync<bool>("document.querySelector('.cl-tabs [aria-current]').getBoundingClientRect().right <= innerWidth"));

        await Page.Locator("input[type=search]").PressSequentiallyAsync("nim");
        await AddressIsAsync("StepArtists?Text=nim");
        await Expect(Page.Locator(".cl-people li")).ToHaveCountAsync(1);
        var steps = await Page.EvaluateAsync<int>("history.length");
        await BackAsync();

        await Expect(Page.Locator(".cl-people li")).ToHaveCountAsync(3);
        await Page.Locator(".cl-tabs [aria-current]").ClickAsync();
        await FramesAsync(5);
        Assert.Equal(steps, await Page.EvaluateAsync<int>("history.length"));
        await ExpectOneBackToLeaveAsync();
    }
}
