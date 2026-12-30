using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class RandomizerTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Here = "Lab/LiveRandomizer";
    private const string TheTimeStandsStill = "window.passed = 1000; performance.now = () => passed; Object.defineProperty(Event.prototype, 'timeStamp', { get: () => passed });";

    private ILocator Cards => Page.Locator(".rz-line > [data-card]");

    private ILocator Match => Page.Locator(".rz-match");

    private ILocator Field => Page.Locator(".rz-match .rz-field > li");

    private ILocator OpenMenu => Page.Locator(".piu-menu:popover-open");

    private ILocator Windows => Page.Locator("dialog[open]");

    private ILocator DotsOf(int card) => Cards.Nth(card).Locator(".dots button");

    private Task ExpectAddressAsync(string rest = "") => Expect(Page).ToHaveURLAsync($"{Line.Address}{Here}{rest}");

    private async Task InTheMenuAsync(string words)
    {
        await Page.Locator(".rz-head [popovertarget]").ClickAsync();
        await OpenMenu.GetByText(words).ClickAsync();
    }

    private Task UntilTheMatchIsUpAsync() => Expect(Match.Locator("h1")).ToBeFocusedAsync();

    private async Task OnTheCardAsync(int card, string act)
    {
        await DotsOf(card).FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Page.Locator($".piu-pop:popover-open .rz-change .act:has-text('{act}')").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
    }

    private Task<string[]> SongsAsync() => Page.EvaluateAsync<string[]>("[...document.querySelectorAll('.rz-line > [data-card]')].map(card => card.dataset.card)");

    [Theory]
    [Trait("Verifies", "RAND-029")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithTheKeysAloneTheFocusGoesOnAtTheSamePlaceWhateverHappensToItsCard(Engine engine)
    {
        await OpenAsync("LiveRandomizer", engine, before: page => page.AddInitScriptAsync(PressesFarApart.Script));
        var before = await SongsAsync();

        await OnTheCardAsync(1, "Swap");
        await Expect(Page.Locator($"[data-card='{before[1]}']")).ToHaveCountAsync(0);
        await Expect(DotsOf(1)).ToBeFocusedAsync();

        await OnTheCardAsync(1, "Take out");
        await Expect(Cards).ToHaveCountAsync(Randomizers.Dealt - 1);
        await Expect(DotsOf(1)).ToBeFocusedAsync();

        await OnTheCardAsync(1, "Earlier");
        await Expect(Cards.First).ToHaveAttributeAsync("data-card", before[2]);
        await Expect(DotsOf(0)).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "RAND-016")]
    [Trait("Verifies", "RAND-029")]
    [InlineData(Engine.Chrome)]
    public async Task TheRoomDecidesWhereTheControlsStandAndWhatIsOpenStaysOpen(Engine engine)
    {
        await OpenAsync("LiveRandomizer", engine, true, page => page.AddInitScriptAsync(PressesFarApart.Script));
        await PressAsync("levels");
        await Expect(Page.Locator(".rz[data-form=whole]")).ToHaveCountAsync(1);
        await Page.Locator(".rz-head [popovertarget]").ClickAsync();

        foreach (var (width, height, stands) in new[] { (411, 860, "dock"), (750, 740, "dock"), (984, 970, "dock"), (844, 390, "side"), (390, 844, "dock") })
        {
            await Page.SetViewportSizeAsync(width, height);
            await Expect(Page.Locator($"html[data-rz={stands}]")).ToHaveCountAsync(1);
            await Expect(OpenMenu).ToHaveCountAsync(1);
            await Expect(Page.Locator(".rz[data-form=whole]")).ToHaveCountAsync(1);
            Assert.True(await Page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
            var (cards, controls) = ((await Page.Locator(".rz-line").BoundingBoxAsync())!, (await Page.Locator(".rz-go").BoundingBoxAsync())!);
            Assert.Equal(stands == "side", cards.X + cards.Width <= controls.X || controls.X + controls.Width <= cards.X);
            await Expect(Page.Locator(".rz-draw button")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        }

        await Expect(Box("stands")).ToHaveTextAsync("in a hand");
    }

    [Theory]
    [Trait("Verifies", "RAND-016")]
    [InlineData(Engine.Chrome)]
    public async Task AWindowOfAComputerIsADeskUntilItIsNarrow(Engine engine)
    {
        await OpenAsync("LiveRandomizer", engine);
        await Expect(Page.Locator("html[data-rz=desk]")).ToHaveCountAsync(1);
        await Expect(Box("stands")).ToHaveTextAsync("at a desk");

        await Page.SetViewportSizeAsync(700, 800);
        await Expect(Page.Locator("html[data-rz=dock]")).ToHaveCountAsync(1);
        await Expect(Box("stands")).ToHaveTextAsync("in a hand");
    }

    [Theory]
    [Trait("Verifies", "RAND-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMatchIsOneStepThatBackAndItsOwnWayOutTakeAlsoAfterAReload(Engine engine)
    {
        await OpenAsync("LiveRandomizer", engine, before: async page =>
        {
            await page.AddInitScriptAsync(PressesFarApart.Script);
            await FromAnotherPageAsync(page);
        });
        await InTheMenuAsync("Start a match");
        await Expect(Match).ToHaveCountAsync(1);
        await ExpectAddressAsync("?on=match");
        await UntilTheMatchIsUpAsync();

        await Page.GoBackAsync();
        await Expect(Match).ToHaveCountAsync(0);
        await Expect(Cards).ToHaveCountAsync(Randomizers.Dealt);
        await UntilThePageHasHeardAsync();
        await ExpectAddressAsync();
        await Page.GoForwardAsync();
        await Expect(Match).ToHaveCountAsync(1);
        await UntilThePageHasHeardAsync();

        await Page.ReloadAsync();
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await UntilTheMatchIsUpAsync();
        await Button("Back to the draw").ClickAsync();
        await Expect(Match).ToHaveCountAsync(0);
        await ExpectAddressAsync();
        await UntilThePageHasHeardAsync();
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "RAND-029")]
    [InlineData(Engine.Chrome)]
    public async Task ASecondQuickPressMarksNothingInTheMatchThatHasJustComeUp(Engine engine)
    {
        await OpenAsync("LiveRandomizer", engine, true, page => page.AddInitScriptAsync(TheTimeStandsStill));
        await Page.Locator(".rz-head [popovertarget]").TapAsync();
        await PassAsync(1_000);
        await OpenMenu.GetByText("Start a match").TapAsync();
        await UntilTheMatchIsUpAsync();

        await Page.EvaluateAsync("() => document.querySelectorAll('.rz-match .rz-field button')[8].scrollIntoView({ block: 'center', behavior: 'instant' })");
        var card = (await Field.Nth(8).BoundingBoxAsync())!;
        await Page.Touchscreen.TapAsync(card.X + card.Width / 2, card.Y + card.Height / 2);
        await RedrawAsync();
        await Expect(Page.Locator(".rz-match [data-fate]")).ToHaveCountAsync(0);

        await PassAsync(1_000);
        await Page.Touchscreen.TapAsync(card.X + card.Width / 2, card.Y + card.Height / 2);
        await Expect(Field.Nth(8)).ToHaveAttributeAsync("data-fate", "protected");

        Task PassAsync(int milliseconds) => Page.EvaluateAsync("passes => { window.passed += passes; }", milliseconds);
    }

    [Theory]
    [Trait("Verifies", "RAND-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheCardsOfAMatchFillTheLineWhateverTheRoomAndItsMarksStay(Engine engine)
    {
        await OpenAsync("LiveRandomizer", engine, true, page => page.AddInitScriptAsync(PressesFarApart.Script));
        await InTheMenuAsync("Start a match");
        await Field.First.Locator("button").First.ClickAsync();
        await Expect(Field.First).ToHaveAttributeAsync("data-fate", "protected");

        foreach (var (width, height, across) in new[] { (411, 860, "3"), (750, 740, "4"), (984, 970, "5"), (411, 860, "3") })
        {
            await Page.SetViewportSizeAsync(width, height);
            await Page.WaitForFunctionAsync("across => getComputedStyle(document.querySelector('.rz-match .rz-play')).getPropertyValue('--across').trim() === across", across);
            await Expect(Field.First).ToHaveAttributeAsync("data-fate", "protected");
            await Expect(Page.Locator(".rz-modes")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        }
    }

    [Theory]
    [Trait("Verifies", "SPECTATE-004")]
    [InlineData(Engine.Chrome)]
    public async Task ABigScreenShowsEveryCardAtOnce(Engine engine)
    {
        await OpenAsync("LiveWatchedDraw", engine);
        await Page.SetViewportSizeAsync(1920, 1080);

        await Page.WaitForFunctionAsync("dealt => { const cards = [...document.querySelectorAll('.rz-field > li')].map(card => card.getBoundingClientRect()); return cards.length === dealt && cards.every(card => card.top >= 0 && card.bottom <= innerHeight && card.right <= innerWidth); }", Randomizers.Dealt);
    }

    [Theory]
    [Trait("Verifies", "RAND-028")]
    [InlineData(Engine.Chrome, "a window")]
    [InlineData(Engine.Chrome, "a second window")]
    [InlineData(Engine.Chrome, "Back in a second window")]
    [InlineData(Engine.Chrome, "a match")]
    public async Task OnceAFriendsDrawWasChangedOneBackLeadsOffThePage(Engine engine, string where)
    {
        await OpenAsync("LiveRandomizer#b=a-friends", engine, before: async page =>
        {
            await page.AddInitScriptAsync(PressesFarApart.Script);
            await page.AddInitScriptAsync("window.heard = 0; addEventListener('openchanged', () => { heard++; }, true);");
            await FromAnotherPageAsync(page);
        });
        var turns = 0;

        if (where == "a match")
        {
            await InTheMenuAsync("Start a match");
            await ExpectAddressAsync("?on=match");
            await UntilTheMatchIsUpAsync();
            await Button("Back to the draw").ClickAsync();
            await Expect(Match).ToHaveCountAsync(0);
        }
        else
        {
            await OpenTheWindowAsync();
            await Button("Easiest first").ClickAsync();
            await ExpectAddressAsync();
            await CloseItAsync(() => Page.Keyboard.PressAsync("Escape"));
        }

        if (where.EndsWith("a second window", StringComparison.Ordinal))
        {
            await OpenTheWindowAsync();
            await CloseItAsync(where.StartsWith("Back", StringComparison.Ordinal) ? BackAsync : () => Page.Keyboard.PressAsync("Escape"));
        }

        await ExpectAddressAsync();
        await UntilThePageHasHeardAsync();
        await ExpectOneBackToLeaveAsync();

        async Task OpenTheWindowAsync()
        {
            await InTheMenuAsync("How cards are dealt");
            await UntilThePageCountsOnItAsync();
        }

        async Task CloseItAsync(Func<Task> how)
        {
            await how();
            await UntilThePageCountsOnItAsync();
            await Expect(Windows).ToHaveCountAsync(0);
        }

        Task UntilThePageCountsOnItAsync() => Page.WaitForFunctionAsync("turns => window.heard === turns", ++turns);
    }
}
