using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class PickTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string TheQuestionHasStoodForASecond = "performance.now = () => 0; Object.defineProperty(Event.prototype, 'timeStamp', { get: () => 1000 });";

    private ILocator Said => Box("plates").Locator(".said > :visible");

    [Theory]
    [Trait("Verifies", "GAMELIB-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePickedOnesNameIsThereAtOnceAndPressedAgainItIsLetGo(Engine engine)
    {
        await OpenAsync("LivePicks", engine);
        await Expect(Said).ToHaveTextAsync(["Fair Game", ", up to 20 misses"]);
        Line.Hold();

        await Plate("Superb Game").ClickAsync();
        await Expect(Said).ToHaveTextAsync(["Superb Game", ", no misses"]);
        await Plate("Superb Game").ClickAsync();
        await Expect(Said).ToHaveCountAsync(0);
        await ExpectPickedAsync("plates");

        Line.LetGo();
        await Expect(Box("plate-holds")).ToHaveTextAsync("none");
        await TicksAsync(2);
        await ExpectPickedAsync("plates");
        await Plate("Superb Game").ClickAsync();
        await Expect(Box("plate-holds")).ToHaveTextAsync("Superb Game");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-017")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheArrowsGoPastOneThatCannotBeAndDownGoesToTheRowBelow(Engine engine, bool phone)
    {
        await OpenAsync("LivePicks", engine, phone);
        await Input("Fair Game").FocusAsync();

        foreach (var (key, plate) in new[]
                 {
                     ("End", "Perfect Game"), ("ArrowRight", "Rough Game"), ("ArrowLeft", "Perfect Game"), ("ArrowLeft", "Ultimate Game"), ("ArrowLeft", "Superb Game"), ("ArrowRight", "Ultimate Game"), ("Home", "Rough Game"),
                     ("ArrowDown", phone ? "Superb Game" : "Fair Game"), ("ArrowUp", "Rough Game")
                 })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(Input(plate)).ToBeFocusedAsync();
            await ExpectPickedAsync("plates", plate);
        }

        await Expect(Box("plate-holds")).ToHaveTextAsync("Rough Game");
        await Page.Keyboard.PressAsync("Space");
        await ExpectPickedAsync("plates");
        await Expect(Input("Rough Game")).ToBeFocusedAsync();
        await Expect(Box("plate-holds")).ToHaveTextAsync("none");
        await Page.Keyboard.PressAsync("Space");
        await Expect(Box("plate-holds")).ToHaveTextAsync("Rough Game");
        await Page.Keyboard.PressAsync("Backspace");
        await Expect(Box("plate-holds")).ToHaveTextAsync("none");
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutAConnectionOnThePageItWorksTheSame(Engine engine)
    {
        await OpenAsync("Picks", engine);

        await Plate("Superb Game").ClickAsync();
        await Expect(Said).ToHaveTextAsync(["Superb Game", ", no misses"]);
        await Plate("Superb Game").ClickAsync();
        await Expect(Said).ToHaveCountAsync(0);
        await ExpectPickedAsync("plates");
    }

    [Theory]
    [Trait("Verifies", "LIB-028")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressInABoxOrALetterInItPicksItsLineAndTheOtherBoxesKeepTheirs(Engine engine)
    {
        await OpenAsync("LivePicks", engine);
        await ExpectPickedAsync("rules", "0");

        await Number("percent").ClickAsync();
        await ExpectPickedAsync("rules", "1");
        await Expect(Number("percent")).ToBeFocusedAsync();
        await Expect(Box("rule-holds")).ToHaveTextAsync("percent, 10 %, 3 places");

        await Page.Keyboard.PressAsync("ControlOrMeta+a");
        await Page.Keyboard.PressAsync("5");
        await Box("rules").GetByText("Nothing glows").ClickAsync();
        await ExpectPickedAsync("rules", "0");
        await Expect(Box("rule-holds")).ToHaveTextAsync("off, 5 %, 3 places");
        await Expect(Number("percent")).ToHaveValueAsync("5");

        await Number("places").FocusAsync();
        await ExpectPickedAsync("rules", "0");
        await Page.Keyboard.PressAsync("ControlOrMeta+a");
        await Page.Keyboard.PressAsync("7");
        await ExpectPickedAsync("rules", "2");
        await Expect(Box("rule-holds")).ToHaveTextAsync("places, 5 %, 7 places");
        await Expect(Number("places")).ToBeFocusedAsync();
        await Expect(Number("percent")).ToHaveValueAsync("5");
    }

    [Theory]
    [Trait("Verifies", "LIB-028")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressBesideTheNumberIsAPressInItsBox(Engine engine)
    {
        await OpenAsync("LivePicks", engine);
        var box = (await Number("places").Locator("..").BoundingBoxAsync())!;

        await Page.Mouse.ClickAsync(box.X + box.Width / 2, box.Y - 3);

        await ExpectPickedAsync("rules", "2");
        await Expect(Number("places")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-028")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowKeysMoveThePick(Engine engine)
    {
        await OpenAsync("LivePicks", engine);
        await Box("rules").Locator("input[type=radio]").First.FocusAsync();

        foreach (var (key, line) in new[] { ("ArrowDown", "1"), ("ArrowDown", "2"), ("ArrowUp", "1") })
        {
            await Page.Keyboard.PressAsync(key);
            await ExpectPickedAsync("rules", line);
        }

        await Expect(Box("rule-holds")).ToHaveTextAsync("percent, 10 %, 3 places");
    }

    [Theory]
    [Trait("Verifies", "LIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARowThatWasDisconnectedOffersToConnectAndHasTheFocus(Engine engine)
    {
        await OpenAsync("LivePicks", engine, before: page => page.AddInitScriptAsync(TheQuestionHasStoodForASecond));
        var google = Page.Locator("[data-way-row=Google]");

        await google.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Disconnect Google" }).ClickAsync();
        await Expect(google).ToContainTextAsync("You still sign in with Discord.");
        await google.Locator("[data-yes]").ClickAsync();

        await Expect(google).ToContainTextAsync("Not connected");
        await Expect(google.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Connect Google" })).ToBeFocusedAsync();
        await Expect(Page.Locator("[data-way-row=Discord]")).ToContainTextAsync("This is your only sign-in method and cannot be disconnected");
    }

    [Theory]
    [Trait("Verifies", "LIB-027")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheWaysToSignInWorkWithoutAScript(Engine engine)
    {
        await OpenAsync("Picks", engine, before: page => page.RouteAsync("**/*.js", route => route.AbortAsync()));

        await Page.RunAndWaitForRequestAsync(() => Box("doors").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = "Sign in with Google" }).ClickAsync(),
            request => request.Url.EndsWith("/Login/Google?returnUrl=%2FLab%2FRows", StringComparison.Ordinal));
    }

    private ILocator Input(string plate) => Box("plates").Locator($"input[value='{plate}']");

    private ILocator Plate(string plate) => Box("plates").Locator($"label:has([value='{plate}'])");

    private ILocator Number(string rule) => Box("rules").GetByRole(AriaRole.Spinbutton, new LocatorGetByRoleOptions { Name = rule, Exact = true });

    private Task ExpectPickedAsync(string set, params string[] value) =>
        Page.WaitForFunctionAsync("([set, ...value]) => JSON.stringify([...document.querySelectorAll(`#${set} input:checked`)].map(box => box.value)) === JSON.stringify(value)", new[] { set }.Concat(value).ToArray());
}
