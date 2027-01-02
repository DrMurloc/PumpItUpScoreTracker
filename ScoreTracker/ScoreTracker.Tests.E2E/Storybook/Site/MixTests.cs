using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class MixTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [InlineData(Engine.Chrome, "en-US")]
    [InlineData(Engine.Chrome, "ja-JP")]
    [InlineData(Engine.Safari, "ja-JP")]
    public async Task OnAPhoneTheListOfMixesSaysItsNameWholeWhereTheRowOfListsIsTooLong(Engine engine, string language)
    {
        await OpenAsync($"Mixes?language={language}", engine, phone: true);

        await Expect(Page.Locator(".cl-tabs h1")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
    }

    private Task _held = Task.CompletedTask;

    private ILocator Rows => Page.Locator(".mp-moves .mv:visible");

    private ILocator Kind(string kind) => Page.Locator($".mp-kinds [data-kind={kind}]");

    private ILocator Folder(string words) => Page.Locator("[data-sp-folders] .piu-levelspread").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { NameString = words });

    private ILocator Picker => Page.Locator("[data-mp-compares] select");

    private async Task OpenMixAsync(Engine engine, string query = "")
    {
        await OpenAsync($"Mix{query}", engine, before: FromAnotherPageAsync);
        await Page.RouteAsync("**/Mixes/phoenix-2*", async route =>
        {
            await _held;
            await route.FulfillAsync(new RouteFulfillOptions { Response = await route.FetchAsync(new RouteFetchOptions { Url = $"{Line.Address}Lab/Mix{new Uri(route.Request.Url).Query}" }) });
        });
    }

    private async Task WhileTheAnswersWaitAsync(Func<Task> press)
    {
        var answers = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _held = answers.Task;
        await press();
        answers.SetResult();
    }

    private Task DrawYoursAgainAsync(string waiting = "") => Page.EvaluateAsync($"{waiting} import(document.querySelector('script[src*=song-page]').src).then(page => page.drawYoursAgain())");

    private Task AddressIsAsync(string address) => Page.WaitForFunctionAsync("address => location.pathname + location.search === address", $"/{address}");

    private int AskedOfTheSite() => Asked.Count(address => !address.Contains("piuimages", StringComparison.Ordinal));

    [Theory]
    [Trait("Verifies", "MIXPAGE-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABarShowsItsFolderAtOnceAndTheRestOfAFolderComesAtAPressWithoutAsking(Engine engine)
    {
        await OpenMixAsync(engine);
        await Expect(Rows).ToHaveCountAsync(36);
        var (asked, steps) = (AskedOfTheSite(), await Page.EvaluateAsync<int>("history.length"));

        await Page.Locator("[data-sp-more]:visible").ClickAsync();
        await Expect(Rows).ToHaveCountAsync(40);
        await Page.WaitForFunctionAsync("document.activeElement.textContent.includes('Uprated 37')");
        await Folder("Double 12: 5 charts").ClickAsync();

        await Expect(Rows).ToHaveCountAsync(5);
        await Expect(Rows.First).ToContainTextAsync("Lower 1");
        await Expect(Folder("Double 12: 5 charts")).ToHaveAttributeAsync("aria-current", "true");
        await Expect(Page.Locator("[data-sp-folders] [aria-current]")).ToHaveCountAsync(1);
        await Folder("Double 20: 40 charts").ClickAsync();
        await Expect(Rows).ToHaveCountAsync(40);
        await AddressIsAsync("Lab/Mix");
        Assert.Equal((asked, steps), (AskedOfTheSite(), await Page.EvaluateAsync<int>("history.length")));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherKindIsDrawnWhereItStandsAndBackBringsTheFormerOne(Engine engine)
    {
        await OpenMixAsync(engine);
        await Page.EvaluateAsync("document.querySelector('h1').dataset.still = 'here'");
        await Kind("NewSongs").FocusAsync();
        await Page.EvaluateAsync("window.pressedAt = scrollY");

        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page.Locator(".mp-songs > article:visible")).ToHaveCountAsync(24);
        await AddressIsAsync("Mixes/phoenix-2?Show=songs");
        await Expect(Kind("NewSongs")).ToBeFocusedAsync();
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY - window.pressedAt"));
        await BackAsync();
        await AddressIsAsync("Lab/Mix");
        await Expect(Kind("Uprated")).ToHaveAttributeAsync("aria-current", "true");
        await Expect(Rows).ToHaveCountAsync(36);
        await Expect(Page.Locator("[data-still]")).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherMixToCompareWithIsPickedAndThePickerFollowsBack(Engine engine)
    {
        await OpenMixAsync(engine);

        await Picker.SelectOptionAsync("XX");

        await AddressIsAsync("Mixes/phoenix-2?From=xx");
        await Expect(Rows.First).ToContainTextAsync("Since XX 1");
        await Expect(Picker).ToHaveValueAsync("XX");
        await BackAsync();
        await Expect(Rows.First).ToContainTextAsync("Uprated 1");
        await Expect(Picker).ToHaveValueAsync("Phoenix");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task OfTwoPressesInOneWaitBothCount(Engine engine, bool isTheMixFirst)
    {
        await OpenMixAsync(engine);

        await WhileTheAnswersWaitAsync(async () =>
        {
            if (isTheMixFirst) await Picker.SelectOptionAsync("XX");
            await Kind("NewSongs").ClickAsync();
            if (!isTheMixFirst) await Picker.SelectOptionAsync("XX");
            await AddressIsAsync("Mixes/phoenix-2?From=xx&Show=songs");
        });

        await Expect(Kind("NewSongs")).ToHaveAttributeAsync("aria-current", "true");
        await Expect(Page.Locator(".mp-others > [aria-current]")).ToHaveTextAsync("XX");
        await Expect(Picker).ToHaveValueAsync("XX");
        await WhileTheAnswersWaitAsync(async () =>
        {
            await Kind("Uprated").ClickAsync();
            await Picker.SelectOptionAsync("Phoenix");
            await AddressIsAsync("Mixes/phoenix-2?Show=up");
        });
        await Expect(Rows.First).ToContainTextAsync("Uprated 1");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task APressWhoseAnswerNeverArrivesFollowsItsLink(Engine engine, bool isOfTheMix)
    {
        await OpenMixAsync(engine);
        await Page.RouteAsync("**/Mixes/phoenix-2?*", route => route.AbortAsync(), new PageRouteOptions { Times = 1 });
        await Page.EvaluateAsync("window.isTheSamePage = true");

        if (isOfTheMix) await Picker.SelectOptionAsync("XX");
        else await Kind("NewSongs").ClickAsync();

        await Page.WaitForFunctionAsync("window.isTheSamePage !== true");
        await AddressIsAsync(isOfTheMix ? "Mixes/phoenix-2?From=xx" : "Mixes/phoenix-2?Show=songs");
        await Expect(Kind(isOfTheMix ? "Uprated" : "NewSongs")).ToHaveAttributeAsync("aria-current", "true");
        await Expect(Picker).ToHaveValueAsync(isOfTheMix ? "XX" : "Phoenix");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressIsFollowedToWhenASavedScoreAsksAgainInItsWaitAndGetsNoAnswer(Engine engine)
    {
        await OpenMixAsync(engine);

        await WhileTheAnswersWaitAsync(async () =>
        {
            await Page.RunAndWaitForRequestAsync(() => Picker.SelectOptionAsync("XX"), "**/Mixes/phoenix-2?From=xx");
            await Page.RouteAsync("**/Mixes/phoenix-2?*", route => route.AbortAsync(), new PageRouteOptions { Times = 1 });
            await DrawYoursAgainAsync("void");
        });

        await Expect(Rows.First).ToContainTextAsync("Since XX 1");
        await AddressIsAsync("Mixes/phoenix-2?From=xx");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereThePageCantBeLeftEitherThePickerSaysWhatStandsThereAndTheMixCanBePickedAgain(Engine engine)
    {
        await OpenMixAsync(engine);
        await Page.RouteAsync("**/Mixes/phoenix-2?*", route => route.AbortAsync("aborted"), new PageRouteOptions { Times = 2 });

        await Picker.SelectOptionAsync("XX");
        await Expect(Picker).ToHaveValueAsync("Phoenix");
        await Expect(Rows.First).ToContainTextAsync("Uprated 1");
        await Picker.SelectOptionAsync("XX");

        await Expect(Rows.First).ToContainTextAsync("Since XX 1");
        await Expect(Picker).ToHaveValueAsync("XX");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFolderOutlastsASavedScoreButNotItsPage(Engine engine)
    {
        await OpenMixAsync(engine);
        await WhileTheAnswersWaitAsync(async () =>
        {
            await Picker.SelectOptionAsync("XX");
            await Folder("Double 12: 5 charts").ClickAsync();
            await Expect(Rows).ToHaveCountAsync(5);
        });
        await Expect(Rows.First).ToContainTextAsync("Since XX 1");

        await DrawYoursAgainAsync();
        await Expect(Rows).ToHaveCountAsync(36);

        await Page.EvaluateAsync("document.querySelector('.mp-kinds').dataset.old = ''");
        await WhileTheAnswersWaitAsync(async () =>
        {
            await Page.RunAndWaitForRequestAsync(() => DrawYoursAgainAsync("void"), "**/Mixes/phoenix-2?From=xx");
            await Folder("Double 12: 5 charts").ClickAsync();
        });
        await Expect(Page.Locator("[data-old]")).ToHaveCountAsync(0);
        await Expect(Rows).ToHaveCountAsync(5);
        await Expect(Folder("Double 12: 5 charts")).ToHaveAttributeAsync("aria-current", "true");
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAddressWithAKindBeginsAtWhatChanged(Engine engine)
    {
        await OpenMixAsync(engine, "?Show=up");

        Assert.InRange(await Page.EvaluateAsync<double>("Math.round(document.getElementById('what-changed').getBoundingClientRect().top)"), 0, 100);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ReloadedItStaysWhereTheReaderWas(Engine engine)
    {
        await OpenMixAsync(engine);
        await Page.EvaluateAsync("history.replaceState(null, '', location.pathname + '?Show=songs')");

        await Page.ReloadAsync();

        await Expect(Kind("NewSongs")).ToHaveAttributeAsync("aria-current", "true");
        await FramesAsync(5);
        Assert.Equal(0, await Page.EvaluateAsync<double>("scrollY"));
    }
}
