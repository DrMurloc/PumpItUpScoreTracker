using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class CommunityMapTests(StorybookFixture storybook) : SiteTest(storybook)
{
    private const int BetweenTwoSessions = 4_200;
    private const string IsStill = "() => { const map = document.querySelector('.piu-lightmap'); return map?.dataset.laid !== undefined && !map.hasAttribute('data-flies'); }";
    private const string MayHoldWhatComesNext = "const soon = window.setTimeout, held = window.held = []; window.setTimeout = (does, ms, ...given) => window.isHeld && !ms ? held.push(() => does(...given)) : soon(does, ms, ...given);";

    private ILocator Lede => Page.Locator("[data-cm-lede]");

    private ILocator Covers => Page.Locator("[data-cm-covers]");

    private ILocator Card => Page.Locator("[data-cm-card]:not([hidden])");

    private ILocator Tick => Page.Locator("[data-cm-tick]");

    private ILocator Who => Tick.Locator("[data-cm-name] .name");

    private ILocator Did => Tick.Locator("[data-cm-did]");

    private ILocator Level => Page.Locator(".piu-lightmap > .places:not([hidden])");

    private ILocator Of(string key) => Page.Locator($".piu-lightmap [data-of=\"{key}\"]:visible");

    private ILocator Community(string name) => Page.Locator(".piu-lightmap .row button", new PageLocatorOptions { HasText = name });

    private ILocator Stat(string stat) => Page.Locator($".piu-statpicks [data-of={stat}]");

    private Task IsAt(string address) => Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/{address}");

    private Task PickADayAsync(int ago) => Page.Locator(".piu-daybars .bars > i").Nth(27 - ago).ClickAsync(new LocatorClickOptions { Force = true });

    private async Task OpenAsync(Engine engine, string address = "LiveCrewMap", bool isCalm = true, Func<IPage, Task>? before = null)
    {
        await OpenAsync(address, engine, before: async page =>
        {
            if (isCalm) await page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
            if (before != null) await before(page);
        });
        await Page.WaitForFunctionAsync(IsStill);
    }

    [Theory]
    [Trait("Verifies", "CMAP-005")]
    [Trait("Verifies", "CMAP-006")]
    [Trait("Verifies", "CMAP-007")]
    [Trait("Verifies", "CMAP-013")]
    [Trait("Verifies", "CMAP-014")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutAConnectionTheStatsTheDaysAndComingCloserGoOnAndAFoldedPhoneKeepsThem(Engine engine)
    {
        await OpenAsync(engine);
        await LoseTheConnectionAsync();
        await Expect(Lede).ToHaveTextAsync("0 played today, 5 in 7 days, in 3 countries.");

        await Stat("Passes").ClickAsync();
        await Expect(Lede).ToHaveTextAsync("+31 passes in 7 days, by 5 players.");
        await Expect(Of("Europe").Locator("b")).ToHaveTextAsync("+27");
        await Of(Places.UnitedStates).ClickAsync();
        await Expect(Lede).ToHaveTextAsync("+1 pass in 7 days, by 1 player.");
        await Expect(Of("Oregon").Locator("b")).ToHaveTextAsync("+1");
        await Page.Locator(".piu-lightmap > .back").ClickAsync();

        await PickADayAsync(13);
        await Expect(Lede).ToHaveTextAsync("+9 passes on Wednesday 9 December, by 1 player.");
        await Stat("Played").ClickAsync();
        await Expect(Of("Europe").Locator("b")).ToHaveTextAsync("1");
        await Community(SampleCrews.Crew).ClickAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync(SampleCrews.Crew);
        await Expect(Card.Locator("[data-cm-line]")).ToHaveTextAsync("1 played on Wednesday 9 December.");
        await Expect(Card.Locator("[data-cm-homes] button")).ToHaveCountAsync(3);

        await PressAsync("open-make");
        await Box("name").FillAsync("Another Crew");
        await Page.SetViewportSizeAsync(390, 844);
        await Page.WaitForFunctionAsync("() => { const map = document.querySelector('.piu-lightmap'); return map.querySelector('canvas').style.width === `${map.clientWidth}px`; }");
        await ExpectOpenAsync("make");
        await Expect(Box("name")).ToHaveValueAsync("Another Crew");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Lede).ToContainTextAsync("Wednesday 9 December");
        await Expect(Card.Locator("h2")).ToHaveTextAsync(SampleCrews.Crew);

        await Button("Back to now").ClickAsync();
        await Expect(Card.Locator("[data-cm-line]")).ToContainTextAsync("4 played in the last 7 days.");
        await Community(SampleCrews.WithSomebodyWhoMoved).ClickAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync(SampleCrews.WithSomebodyWhoMoved);
        await Expect(Card.Locator("[data-cm-homes] button")).ToHaveCountAsync(2);
        await Community(SampleCrews.Crew).ClickAsync();
        await Expect(Card.Locator("[data-cm-homes] button")).ToHaveCountAsync(3);
        await Card.Locator("[data-cm-homes] button").First.ClickAsync();
        await Expect(Level).ToHaveAttributeAsync("data-level", "Europe");
    }

    [Theory]
    [Trait("Verifies", "CMAP-003")]
    [Trait("Verifies", "CMAP-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ComingCloserTurnsThePageAndItsAddressToThePlaceAndEscapeLeadsOutAgain(Engine engine)
    {
        await OpenAsync(engine);
        await Expect(Covers).ToHaveTextAsync("Last 7 days");

        await Of("Europe").ClickAsync();
        await IsAt("LiveCrewMap?place=Europe");
        await Expect(Lede).ToHaveTextAsync("0 played today, 3 in 7 days, in 2 countries.");
        await Expect(Covers).ToHaveTextAsync("Europe, last 7 days");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Europe");
        await Expect(Card.Locator("[data-cm-shut]")).ToBeHiddenAsync();
        await Page.Locator("[data-cm-rank]:visible").ClickAsync();
        await IsAt("Rows?Europe");
        await Page.GoBackAsync();
        await UntilItStandsAsync();
        await Page.WaitForFunctionAsync(IsStill);
        await Expect(Level).ToHaveAttributeAsync("data-level", "Europe");
        await Expect(Covers).ToHaveTextAsync("Europe, last 7 days");

        await Of("France").ClickAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync("France");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Europe");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Card).ToHaveCountAsync(0);
        await IsAt("LiveCrewMap");
    }

    [Theory]
    [Trait("Verifies", "CMAP-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task HoweverLateAWindowSettlesTheAddressIsThatOfThePlace(Engine engine)
    {
        await OpenAsync(engine, before: page => page.AddInitScriptAsync(MayHoldWhatComesNext));
        await Of("Europe").ClickAsync();
        await IsAt("LiveCrewMap?place=Europe");
        foreach (var close in new Func<Task>[] { () => Page.Keyboard.PressAsync("Escape"), () => Page.EvaluateAsync("history.back()") })
        {
            await OpenDialogAsync("make");
            await ExpectStepAsync();
            await close();
            await ExpectClosedAsync("make");
            await FramesAsync(5);
            await IsAt("LiveCrewMap?place=Europe");
        }

        await OpenDialogAsync("home");
        await ExpectStepAsync();
        await Page.EvaluateAsync("() => { window.isHeld = true; }");
        await PressAsync("not-now");
        await ExpectClosedAsync("home");
        await Expect(Of("Oregon")).ToHaveAttributeAsync("aria-pressed", "true");
        await Page.EvaluateAsync("() => { window.isHeld = false; for (const does of window.held) does(); }");
        await FramesAsync(5);
        await IsAt("LiveCrewMap?place=United+States+of+America");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Oregon");
    }

    [Theory]
    [Trait("Verifies", "CMAP-011")]
    [InlineData(Engine.Chrome)]
    public async Task TheLatestSessionsGoByAndStopForAMouseTheFocusAndWhoeverStopsThem(Engine engine)
    {
        await OpenAsync(engine, isCalm: false, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();
        await GoesByAsync(true);

        await Tick.HoverAsync();
        await GoesByAsync(false);
        await Page.Mouse.MoveAsync(2, 2);
        await Tick.GetByLabel("The one before").FocusAsync();
        await GoesByAsync(false);
        await Tick.GetByLabel("Stop").PressAsync("Enter");
        await Expect(Tick.GetByLabel("Go on by itself")).ToBeFocusedAsync();
        await Page.EvaluateAsync("document.activeElement.blur()");
        await GoesByAsync(false);
        await Tick.GetByLabel("Go on by itself").PressAsync("Enter");
        await Page.EvaluateAsync("document.activeElement.blur()");
        await GoesByAsync(true);

        await Page.EmulateMediaAsync(new PageEmulateMediaOptions { ReducedMotion = ReducedMotion.Reduce });
        await GoesByAsync(false);

        async Task GoesByAsync(bool isGoing)
        {
            var was = await Who.TextContentAsync();
            await Page.Clock.RunForAsync(BetweenTwoSessions);
            Assert.Equal(isGoing, was != await Who.TextContentAsync());
        }
    }

    [Theory]
    [Trait("Verifies", "CMAP-011")]
    [InlineData(Engine.Chrome)]
    public async Task ASessionTellsItsBiggestThingOrItsCountsAndTheNamesOfStrangersAreOnlyWords(Engine engine)
    {
        await OpenAsync(engine);
        await Expect(Who).ToHaveTextAsync("PlayerOne");
        await Expect(Did).ToContainTextAsync($"#3 PUMBILITY · {SampleCrews.Song.Song.Name}");
        await Expect(Tick.Locator(".when")).ToHaveTextAsync("1d ago, Spain");
        await Stat("Titles").ClickAsync();
        await Expect(Did).ToHaveTextAsync(SampleCrews.Title);
        await Expect(Page.Locator(".piu-lightmap > .face .piu-face")).ToHaveCountAsync(1);
        await Stat("Titles").ClickAsync();

        var before = Tick.GetByLabel("The one before");
        await before.ClickAsync();
        await Expect(Who).ToHaveTextAsync("PlayerTwo");
        await Expect(Did).ToHaveTextAsync("4 new passes");
        for (var i = 0; i < 2; i++) await before.ClickAsync();
        await Expect(Who).ToHaveTextAsync(SampleCrews.Stranger);
        await before.ClickAsync();
        await Expect(Who).ToHaveTextAsync("PlayerMoved");
        await Expect(Tick.Locator("[data-cm-from]")).ToBeHiddenAsync();
        await before.ClickAsync();

        await Tick.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Spain" }).ClickAsync();
        await Expect(Level).ToHaveAttributeAsync("data-level", "Europe");
        await Expect(Card.Locator("h2 a")).ToBeFocusedAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Spain");
        await Expect(Tick).ToBeHiddenAsync();
        await Community(SampleCrews.Stranger).ClickAsync();
        await Expect(Card.Locator("[data-cm-line]")).ToContainTextAsync($"Lit by {SampleCrews.Stranger}, 1d ago");
        await Expect(Page.Locator("img[src=x]")).ToHaveCountAsync(0);
        Assert.True(await Page.EvaluateAsync<bool>("window.strangers === undefined"));
    }

    [Theory]
    [Trait("Verifies", "CMAP-008")]
    [Trait("Verifies", "CMAP-015")]
    [InlineData(Engine.Chrome)]
    public async Task NewNumbersSendTheLightToTheirPlaceAndThePageBackToNow(Engine engine)
    {
        await OpenAsync(engine, "LiveCrewMap?set");
        await IsAt("LiveCrewMap");
        await PickADayAsync(3);
        await Expect(Covers).Not.ToHaveTextAsync("Last 7 days");

        await PressAsync("peru");

        await Expect(Level).ToHaveAttributeAsync("data-level", "Latin America");
        await Expect(Of("Peru")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Peru");
        await Expect(Covers).ToHaveTextAsync("Latin America, last 7 days");
        await IsAt("LiveCrewMap?place=Latin+America");
    }

    [Theory]
    [Trait("Verifies", "CMAP-017")]
    [InlineData(Engine.Chrome)]
    public async Task APickedHomeHasTheReadersLightOnInItNow(Engine engine)
    {
        await OpenAsync(engine, isCalm: false);
        await PickADayAsync(3);
        await Expect(Covers).Not.ToHaveTextAsync("Last 7 days");

        await PressAsync("lives-in-oregon");

        await Expect(Level).ToHaveAttributeAsync("data-level", Places.UnitedStates);
        await Expect(Of("Oregon")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Card.Locator("h2")).ToHaveTextAsync("Oregon");
        await Expect(Covers).ToHaveTextAsync("United States, last 7 days");
        await IsAt("LiveCrewMap?place=United+States+of+America");
    }

    [Theory]
    [Trait("Verifies", "CMAP-012")]
    [Trait("Verifies", "CMAP-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APlaceFoundInTheListIsShownAndTheFocusStaysWithWhatIsAsked(Engine engine)
    {
        await OpenAsync(engine);
        await Button("Find Oregon").ClickAsync();
        await Expect(Level).ToHaveAttributeAsync("data-level", Places.UnitedStates);
        await Expect(Level).ToBeInViewportAsync();
        await Expect(Of("Oregon")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Card).ToContainTextAsync("Lit by PlayerThree, 1d ago, 1 session in 7 days.");
        await Card.Locator("[data-cm-shut]").ClickAsync();
        await Expect(Of("Oregon")).ToBeFocusedAsync();
        await Expect(Card.Locator("h2")).ToHaveTextAsync("United States");

        await OpenDialogAsync("home");
        await Box("country").PressAsync("Enter");
        await Expect(Box("state")).ToBeFocusedAsync();
    }
}
