using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ReconnectTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WatchesTheCard = """
        window.showed = false; setInterval(() => { const card = document.querySelector('.piu-reconnect'); if (card?.matches(':popover-open') && getComputedStyle(card).visibility === 'visible') showed = true; }, 20);
        """;

    private const int JustUnderTwoSeconds = 1_900;

    private ILocator Card => Page.Locator(".piu-reconnect:popover-open");

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AShortDropLeavesNoTraceOnAPageWhereNobodyPressesAnything(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: async page =>
        {
            await page.Clock.InstallAsync();
            await page.AddInitScriptAsync(WatchesTheCard);
        });
        await StopTheClockAsync();

        Line.Cut();
        await Expect(Offline).ToHaveCountAsync(1, Patiently);
        await Page.Clock.RunForAsync(600);
        await Expect(Box("save")).ToHaveAttributeAsync("aria-disabled", "true");
        Line.Restore();
        for (var turned = 600; turned < JustUnderTwoSeconds && await Offline.CountAsync() > 0; turned += 100)
        {
            await Page.Clock.RunForAsync(100);
            await Task.Delay(100);
        }

        await Expect(Offline).ToHaveCountAsync(0, Patiently);

        await Expect(Box("save")).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await Expect(Box("save")).ToHaveTextAsync("Save");
        Assert.False(await Page.EvaluateAsync<bool>("showed"));
        await Expect(Card).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressDuringTheDropBringsTheCardAtOnceAndIsNeverSentLater(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine);
        await Page.EvaluateAsync("""
            () => addEventListener('components-reconnect-state-changed', () => setTimeout(() => {
              const card = document.querySelector('.piu-reconnect'), shows = () => card.matches(':popover-open') && getComputedStyle(card).visibility === 'visible', before = shows();
              document.querySelector('#save').click(); window.showed = `${before}, then ${shows()}`;
            }, 50), { capture: true, once: true })
            """);

        Line.Cut();
        await Expect(Card).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.Equal("false, then true", await Page.EvaluateAsync<string>("showed"));
        await Expect(Card.Locator("b:visible")).ToHaveTextAsync("Reconnecting…");
        await Expect(Box("save").Locator(".label:visible")).ToHaveTextAsync("Waiting for the connection");

        Line.Restore();
        await Expect(Card.Locator("b:visible")).ToHaveTextAsync("Connected again", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await Expect(Card).ToHaveCountAsync(0);
        await Expect(Box("saved")).ToHaveTextAsync("0");
        await PressAsync("save");
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsTypedMeanwhileStaysAndTheServerHearsOfItOnceTheLineIsBack(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine);
        await Box("words-typed").FillAsync("The last run");
        await Expect(Box("typed")).ToHaveTextAsync("The last run");

        Line.Cut();
        await Expect(Offline).ToHaveCountAsync(1, Patiently);
        await Box("words-typed").PressSequentiallyAsync(" is all drills");
        await Expect(Box("words-typed")).ToHaveValueAsync("The last run is all drills");
        await Expect(Card).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Line.Restore();

        await Expect(Box("typed")).ToHaveTextAsync("The last run is all drills", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await Expect(Box("words-typed")).ToHaveValueAsync("The last run is all drills");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatTheBrowserDoesAloneGoesOnAndAScoreWhoseBoxIsNotThereYetGoesQuiet(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine);
        var score = Box("own");
        Line.Cut();
        await Expect(Offline).ToHaveCountAsync(1, Patiently);

        await Expect(score).ToHaveAttributeAsync("aria-disabled", "true");
        await score.ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Card).ToHaveCountAsync(1);
        await Card.GetByLabel("Hide").ClickAsync();
        await Expect(Card).ToHaveCountAsync(0);
        await Button("Your comment").ClickAsync();
        await Expect(Page.Locator(".piu-menu:popover-open")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Escape");
        await OpenDialogAsync("words");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("words");

        Line.Restore();
        await Expect(Offline).ToHaveCountAsync(0, Patiently);
        await Expect(score).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await score.ClickAsync();
        await Expect(Page.Locator(".piu-pop:popover-open")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator(".piu-pop:popover-open")).ToHaveCountAsync(0);

        Line.Cut();
        await Expect(Box("save")).ToHaveAttributeAsync("aria-disabled", "true", new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });
        await Expect(score).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await score.ClickAsync();
        await Expect(Page.Locator(".piu-pop:popover-open")).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    public async Task OverADialogItsButtonsWorkAndWhatWasWrittenStays(Engine engine, bool phone)
    {
        await OpenAsync("LiveAnswers", engine, phone);
        await OpenDialogAsync("words");
        await Box("comment").FillAsync("Save your legs for it.");
        Line.Cut();
        await Expect(Offline).ToHaveCountAsync(1, Patiently);

        await Box("post").ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Page.Locator("#words > .piu-reconnect:popover-open")).ToBeVisibleAsync();
        await Card.GetByLabel("Hide").ClickAsync();
        await Expect(Card).ToHaveCountAsync(0);
        await ExpectOpenAsync("words");
        await Box("post").ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Card).ToHaveCountAsync(1);

        Line.Restore();
        await Expect(Card.Locator("b:visible")).ToHaveTextAsync("Connected again", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await Expect(Box("comment")).ToHaveValueAsync("Save your legs for it.");
        await Expect(Box("saved")).ToHaveTextAsync("0");
        await PressAsync("post");
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheCardOutlivesADialogThatThePageTakesAway(Engine engine, bool whileTheLineIsDown)
    {
        var moment = Guid.NewGuid().ToString();
        await OpenAsync($"LiveAnswers?moment={moment}", engine);
        await PressAsync("edit");
        await ExpectOpenAsync("edits");
        await LoseTheLineInAsync(whileTheLineIsDown ? moment : null);
        await BringTheLineBackAsync();
        if (!whileTheLineIsDown)
        {
            await PressAsync("save-edits");
            await Moment.Of(moment).LetItComeAsync();
        }

        await Expect(Box("edits")).ToHaveCountAsync(0);
        await Expect(Page.Locator("[data-waits]")).ToHaveCountAsync(0);

        await LoseTheLineAsync();
        await Box("save").ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Card).ToBeVisibleAsync();
        await BringTheLineBackAsync();
        await PressAsync("save");
        await Expect(Box("saved")).ToHaveTextAsync("1");
        return;

        async Task LoseTheLineInAsync(string? saving)
        {
            if (saving != null)
            {
                await PressAsync("save-edits");
                await Expect(Box("begun")).ToHaveTextAsync("1");
            }

            await LoseTheLineAsync();
            if (saving == null) return;
            await Box("undo-editing").ClickAsync(new LocatorClickOptions { Force = true });
            await Expect(Page.Locator("#edits > .piu-reconnect:popover-open")).ToBeVisibleAsync();
            await Moment.Of(saving).LetItComeAsync();
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AQuietRowOfAMenuBringsTheCardAtOnceAsAnyOtherPressDoes(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();
        await LoseTheLineAsync();
        await Page.Clock.RunForAsync(600);
        await Button("Your comment").ClickAsync();
        var pin = Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Pin" });
        await Expect(pin).ToBeDisabledAsync();
        await Expect(Card).ToBeHiddenAsync();

        await pin.ClickAsync(new LocatorClickOptions { Force = true });

        await Expect(Card).ToBeVisibleAsync();
        await Expect(Card.Locator("b:visible")).ToHaveTextAsync("Reconnecting…");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenThePageBreaksItSaysSoAndWhatWasTypedCanBeTakenAlongButNoPassword(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.AddInitScriptAsync("window.copied = []; Object.defineProperty(navigator, 'clipboard', { value: { writeText: async text => { copied.push(text); } } });"));
        await Box("token").GetByLabel("Show").ClickAsync();
        await Box("token").GetByRole(AriaRole.Textbox).FillAsync("not for the clipboard");
        await Box("password").EvaluateAsync("box => { box.type = 'text'; }");
        await Box("password").FillAsync("stepmania");
        await Box("words-typed").FillAsync("The twist at 1:10");

        await PressAsync("break");
        await Expect(Card.Locator("b:visible")).ToHaveTextAsync("Something broke on this page");
        await Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Copy what you typed" }).ClickAsync();
        Assert.Equal(["The twist at 1:10"], await Page.EvaluateAsync<string[]>("copied"));
        await Card.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Reload the page" }).ClickAsync();

        await Expect(Card).ToHaveCountAsync(0);
        await Expect(Box("ticks")).Not.ToHaveTextAsync("0");
        await PressAsync("save");
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Theory]
    [InlineData("paused", "Session paused.", "Resume")]
    [InlineData("rejected", "Your session ended.", "Reload the page")]
    [InlineData("resume-failed", "Your session ended.", "Reload the page")]
    public async Task EachWayASessionEndsHasItsWordsAndItsWayOn(string state, string says, string wayOn)
    {
        await OpenAsync("LiveAnswers", Engine.Chrome);

        await Page.EvaluateAsync("state => document.querySelector('#components-reconnect-modal').dispatchEvent(new CustomEvent('components-reconnect-state-changed', { detail: { state } }))", state);

        await Expect(Card.Locator("b:visible")).ToHaveTextAsync(says);
        await Expect(Card.Locator(".piu-btn:visible")).ToHaveTextAsync([wayOn]);
        await Expect(Box("save")).ToHaveAttributeAsync("aria-disabled", "true");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AfterItsLastTryItStopsUntilSomebodyAsksItToTryAgain(Engine engine)
    {
        await OpenAsync("LiveAnswers?tries=2", engine);
        Line.Cut();
        await Expect(Card.Locator("b:visible")).ToHaveTextAsync("Couldn’t reconnect.", new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await Page.Locator("#token input").FillAsync("typed meanwhile");

        await Card.GetByText("Try again").ClickAsync();
        await Expect(Page.Locator(".piu-reconnect[data-state=failed]")).ToHaveCountAsync(1, Patiently);
        Line.Restore();
        await Card.GetByText("Try again").ClickAsync();

        await Expect(Offline).ToHaveCountAsync(0, Patiently);
        await Expect(Box("letters")).ToHaveTextAsync("15");
        await PressAsync("save");
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public async Task APageWithAnotherCardIsLeftAlone()
    {
        await OpenAsync("Live", Engine.Chrome);

        Line.Cut();
        await Expect(Page.Locator("#components-reconnect-modal.components-reconnect-show, #components-reconnect-modal.components-reconnect-retrying")).ToHaveCountAsync(1, Patiently);

        await Expect(Offline).ToHaveCountAsync(0);
        await Expect(Page.Locator("[data-waits], .piu-toasts, .piu-reconnect")).ToHaveCountAsync(0);
    }
}
