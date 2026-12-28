using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class QuestionTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string ItsClockStandsStill = "window.passed = 0; performance.now = () => passed; Object.defineProperty(Event.prototype, 'timeStamp', { get: () => passed });";

    private ILocator Question => Page.Locator(".ask:visible");

    private ILocator Yes => Question.Locator("[data-yes]");

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task ADoublePressOnBanAsksAboutThePlayerAndNobodyIsBanned(Engine engine, bool phone)
    {
        await OpenWithItsClockStoppedAsync(engine, phone);
        var ban = (await Ban("Haneul").BoundingBoxAsync())!;
        var (x, y) = (ban.X + ban.Width / 2, ban.Y + ban.Height / 2);

        if (phone)
            for (var tap = 0; tap < 3; tap++) await Page.Touchscreen.TapAsync(x, y);
        else await Page.Mouse.DblClickAsync(x, y);

        await Expect(Question).ToContainTextAsync("Ban Haneul from Bay Area Pump?");
        await Expect(Question.Locator("[data-no]")).ToBeFocusedAsync();
        await HalfASecondPassesAsync();
        await Expect(Box("banned")).ToHaveTextAsync("");
        await Yes.ClickAsync();
        await Expect(Box("banned")).ToHaveTextAsync("Haneul");
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASlowDoublePressLeavesTheQuestionOpenAndNobodyIsBanned(Engine engine)
    {
        await OpenWithItsClockStoppedAsync(engine);
        await Ban("Haneul").ClickAsync();
        await Expect(Yes).ToContainTextAsync("Ban Haneul");

        await Page.EvaluateAsync("window.passed += 450");
        await Yes.ClickAsync();
        await TicksAsync(1);

        await Expect(Question).ToContainTextAsync("Ban Haneul from Bay Area Pump?");
        await Expect(Box("banned")).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome, "Enter")]
    [InlineData(Engine.Chrome, "Space")]
    [InlineData(Engine.Safari, "Enter")]
    [InlineData(Engine.Safari, "Space")]
    public async Task AKeyPressedTwiceOrHeldDownNeverAnswersIt(Engine engine, string key)
    {
        await OpenWithItsClockStoppedAsync(engine);
        await Ban("Luzia").FocusAsync();

        for (var press = 0; press < 25; press++) await Page.Keyboard.DownAsync(key);
        await Page.Keyboard.UpAsync(key);
        await Page.Keyboard.PressAsync(key);
        await Expect(Question).ToContainTextAsync("Ban Luzia from Bay Area Pump?");
        await HalfASecondPassesAsync();

        await Page.Keyboard.PressAsync("Tab");
        await Expect(Yes).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync(key);
        await Expect(Box("banned")).ToHaveTextAsync("Luzia");
        await Expect(Ban("Haneul")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EscapeClosesTheQuestionAndNotTheDialogAroundIt(Engine engine)
    {
        await OpenWithItsClockStoppedAsync(engine);
        await OpenDialogAsync("asks");
        var leave = Box("asks").Locator("[data-ask]");
        await leave.ClickAsync();
        await Expect(Question).ToContainTextAsync("Leave Bay Area Pump?");

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Question).ToHaveCountAsync(0);
        await ExpectOpenAsync("asks");
        await Expect(leave).ToBeFocusedAsync();

        await leave.ClickAsync();
        await Page.Locator("#asks > .head > .piu-iconbtn:last-child").ClickAsync();
        await Expect(Question).ToHaveCountAsync(1);
        await HalfASecondPassesAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Question).ToHaveCountAsync(0);
        await ExpectOpenAsync("asks");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("asks");
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneIsOpenAtATimeAndAPressBesideItOrAnotherRowInItsPlaceClosesIt(Engine engine)
    {
        await OpenWithItsClockStoppedAsync(engine);
        await Ban("Luzia").ClickAsync();
        await HalfASecondPassesAsync();
        await Ban("Mateo").ClickAsync();
        await Expect(Question).ToHaveCountAsync(1);
        await Expect(Question).ToContainTextAsync("Ban Mateo");
        await HalfASecondPassesAsync();
        await Box("words-typed").ClickAsync();
        await Expect(Question).ToHaveCountAsync(0);
        await Expect(Page.Locator("[data-asked], [data-through], [data-asking]")).ToHaveCountAsync(0);

        await Button("Delete it").ClickAsync();
        await Expect(Question).ToContainTextAsync("Delete number 0?");
        await Page.EvaluateAsync("document.querySelector('#turn').click()");
        await HalfASecondPassesAsync();
        await Page.EvaluateAsync("document.querySelector('#turn').click()");
        await Expect(Question).ToHaveCountAsync(0);
        await Expect(Page.Locator("[data-asked], [data-through], [data-asking]")).ToHaveCountAsync(0);
        await Button("Delete it").ClickAsync();
        await Expect(Question).ToContainTextAsync("Delete number 1?");
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMenusRowAsksWhereTheWordsStandAndAFailureIsSaidInItsPlace(Engine engine)
    {
        await OpenWithItsClockStoppedAsync(engine);
        await Button("Your comment").ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Delete" }).ClickAsync();
        await Expect(Page.Locator(".piu-menu:popover-open")).ToHaveCountAsync(0);
        await Expect(Question).ToContainTextAsync("Delete this comment?");
        await Expect(Question.Locator("[data-no]")).ToBeFocusedAsync();
        await HalfASecondPassesAsync();

        await Yes.ClickAsync();
        await Expect(Question.GetByRole(AriaRole.Alert)).ToHaveTextAsync("That didn’t work.");
        await Expect(Yes).ToHaveAccessibleNameAsync("Try again");
        await Expect(Question.Locator("[data-no]")).ToBeEnabledAsync();
        await Question.Locator("[data-no]").ClickAsync();

        await Expect(Question).ToHaveCountAsync(0);
        await Expect(Button("Your comment")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAnswerThatGotLostWithTheLineCanBeGivenAgainAndEscapeStillCloses(Engine engine)
    {
        await OpenWithItsClockStoppedAsync(engine);
        await Ban("Haneul").ClickAsync();
        await HalfASecondPassesAsync();
        Line.Hold();
        await Yes.ClickAsync();
        await Expect(Yes).ToHaveAttributeAsync("aria-busy", "true");
        await LoseTheLineAsync();
        await BringTheLineBackAsync();

        await Expect(Yes).Not.ToHaveAttributeAsync("aria-busy", "true");
        await Expect(Question.Locator("[data-no]")).ToBeEnabledAsync();
        await Expect(Box("banned")).ToHaveTextAsync("");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Question).ToHaveCountAsync(0);
        await OpenDialogAsync("box");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("box");

        await Ban("Haneul").ClickAsync();
        await HalfASecondPassesAsync();
        await Yes.ClickAsync();
        await Expect(Box("banned")).ToHaveTextAsync("Haneul");
    }

    [Theory]
    [Trait("Verifies", "LIB-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAnswerTheServerCarriedOutWhileTheLineWasDownCountsOnceItIsBack(Engine engine)
    {
        var moment = Guid.NewGuid().ToString();
        await OpenWithItsClockStoppedAsync(engine, moment: moment);
        await Ban("Haneul").ClickAsync();
        await HalfASecondPassesAsync();
        await Yes.ClickAsync();
        await Expect(Box("begun")).ToHaveTextAsync("1");

        await LoseTheLineAsync();
        await Moment.Of(moment).LetItComeAsync();
        await BringTheLineBackAsync();

        await Expect(Box("banned")).ToHaveTextAsync("Haneul");
        await Expect(Question).ToHaveCountAsync(0);
        await Expect(Ban("Mateo")).ToBeFocusedAsync();
    }

    private ILocator Ban(string member) => Button($"Ban {member}").First;

    private Task OpenWithItsClockStoppedAsync(Engine engine, bool phone = false, string? moment = null) =>
        OpenAsync(moment == null ? "LiveAnswers" : $"LiveAnswers?moment={moment}", engine, phone, page => page.AddInitScriptAsync(ItsClockStandsStill));

    private Task HalfASecondPassesAsync() => Page.EvaluateAsync("window.passed += 500");
}
