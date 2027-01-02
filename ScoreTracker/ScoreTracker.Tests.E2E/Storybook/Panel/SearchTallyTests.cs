using Microsoft.Playwright;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class SearchTallyTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private const int Phone = 390;
    private const string FourWords = "zzqqxx zzqqxx zzqqxx zzqqxx";

    private Task OpenHereAsync(Engine engine = Engine.Chrome, int width = 1280)
    {
        return OpenAsync(HereAlone, engine, width);
    }

    private async Task TypeWhatNothingIsCalledAsync(string text)
    {
        await TypeAsync(text);
        await Expect(Panel.Locator("[data-panel=nothing]")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ARowThatLeavesThePageIsCountedAndNothingElseIsSent(Engine engine)
    {
        await OpenHereAsync(engine);
        await TypeAsync("d22");
        await LetTheCountThroughAsync();

        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
        await ExpectEndedAsync("how=taken&asked=short&screen=desktop");
        var sent = Assert.Single(Ended());
        Assert.True(FormOrigin.IsThisSite(sent.Origin, new Uri(sent.SentFrom).Authority));

        await Page.GotoAsync(HereAlone);
        await Page.EvaluateAsync("Object.defineProperty(navigator, 'sendBeacon', { value: undefined })");
        await TypeAsync("d23");
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync("/TierLists/Double/23");
        await ExpectEndedAsync("how=taken&asked=short&screen=desktop");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task EveryWayOutOfTheBoxCountsOneSearch()
    {
        await OpenHereAsync();
        await Menu.ClickAsync();
        await ExpectOpenAsync();
        await Page.Keyboard.TypeAsync("   ");
        await Page.Keyboard.PressAsync("Escape");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();
        await ExpectEndedAsync();

        var waysOut = new Func<Task>[]
        {
            () => Page.Keyboard.PressAsync("Escape"), () => Page.Locator("[data-panel=bar] [data-panel=empty]").ClickAsync(),
            () => Page.Mouse.ClickAsync(8, 700), () => Menu.ClickAsync(), () => Box.FillAsync(""), LeaveAsync
        };

        foreach (var goOut in waysOut)
        {
            await TypeAsync("gargoyle");
            await goOut();
        }

        await ExpectEndedAsync(Enumerable.Repeat("how=answers&asked=short&screen=desktop", waysOut.Length).ToArray());

        async Task LeaveAsync()
        {
            await LetTheCountThroughAsync();
            await Page.GotoAsync("about:blank");
        }
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchIsSplitByWhatWasFoundAndByHowItWasAsked()
    {
        var ended = new List<string>();
        await OpenHereAsync();
        foreach (var (typed, how, asked) in new[]
                 {
                     ("zzqqxx", "nothing", "short"), ("gargoil", "nothing", "short"), ("zzqqxx zzqqxx zzqqxx", "nothing", "short"), (FourWords, "nothing", "question"),
                     ("zzqqxx?", "nothing", "question"), ("ゼゼゼゼ？", "nothing", "question"), ("gargoyle?", "answers", "question")
                 })
        {
            await (how == "nothing" ? TypeWhatNothingIsCalledAsync(typed) : TypeAsync(typed));
            await Page.Keyboard.PressAsync("Escape");
            ended.Add($"how={how}&asked={asked}&screen=desktop");
            await ExpectEndedAsync([.. ended]);
        }
    }

    [Theory]
    [Trait("Verifies", "SEARCH-027")]
    [InlineData("Songs", "late")]
    [InlineData("People", "refused")]
    public async Task ASearchThatWasNeverAnsweredIsNotCounted(string asked, string answer)
    {
        var address = $"**/Search/{asked}/**";
        var left = new TaskCompletionSource();
        Func<IRoute, Task> handle = async route =>
        {
            if (answer == "refused") await route.FulfillAsync(new RouteFulfillOptions { Status = 429 });
            else
            {
                await left.Task;
                await route.ContinueAsync();
            }
        };
        await OpenHereAsync();
        await Page.RouteAsync(address, handle);
        var waits = Panel.Locator(asked == "People" ? "[data-panel=found] [role=group] .sh-wait" : "[data-panel=found] > .sh-wait");

        await Page.RunAndWaitForRequestAsync(async () =>
        {
            await Box.ClickAsync();
            await Box.FillAsync(FourWords);
        }, address);
        await Expect(waits).ToHaveCountAsync(answer == "late" ? 1 : 0);
        if (answer == "refused") await Expect(Panel.GetByText("Players need a connection. Everything else here works without one.")).ToBeVisibleAsync();
        await Expect(Panel.Locator("[data-panel=nothing]")).ToBeHiddenAsync();
        await Expect(Rows).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Escape");
        left.SetResult();
        await Page.UnrouteAsync(address, handle);
        await TypeAsync("gargoyle");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectEndedAsync("how=answers&asked=short&screen=desktop");
        if (asked != "People") return;

        People = """[{"name":"TWISTR","tag":"#0212","mark":"rival","picture":"https://piu.test/face.png","to":"/Player/7"}]""";
        await AnswerForPeopleAsync();
        await TypeAsync("zzqqxx");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectEndedAsync("how=answers&asked=short&screen=desktop", "how=answers&asked=short&screen=desktop");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchErasedLetterByLetterCountsAsItStoodAndACorrectedOneAsItEnds()
    {
        await OpenHereAsync();
        await TypeWhatNothingIsCalledAsync(FourWords);
        await Box.PressAsync("End");
        for (var letter = 0; letter < FourWords.Length; letter++) await Page.Keyboard.PressAsync("Backspace");
        await Expect(Box).ToHaveValueAsync("");
        await ExpectEndedAsync("how=nothing&asked=question&screen=desktop");

        await TypeAsync("gargoylezzq");
        await Box.PressAsync("End");
        for (var letter = 0; letter < 3; letter++) await Page.Keyboard.PressAsync("Backspace");
        await Page.Keyboard.PressAsync("Escape");

        await ExpectEndedAsync("how=nothing&asked=question&screen=desktop", "how=answers&asked=short&screen=desktop");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ARowInANewTabIsCountedOnceAndWhatIsTypedNextIsANewSearch()
    {
        await OpenHereAsync();
        await TypeAsync("d22");

        await Marked.Locator("[data-part=link]").ClickAsync(new LocatorClickOptions { Button = MouseButton.Middle });
        await ExpectEndedAsync("how=taken&asked=short&screen=desktop");
        await ExpectAddressAsync(HereAlone);
        await TypeAsync("d23");
        await Page.Keyboard.PressAsync("Escape");

        await ExpectEndedAsync("how=taken&asked=short&screen=desktop", "how=answers&asked=short&screen=desktop");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "SEARCH-027")]
    public async Task OnAPhoneTheSheetIsCountedAsAPhonesUnlessItIsTurnedFirst(Engine engine)
    {
        await OpenHereAsync(engine, Phone);
        await Menu.TapAsync();
        await TypeWhatNothingIsCalledAsync("how do i pass zzqqxx?");

        await Page.EvaluateAsync("history.back()");
        await ExpectClosedAsync();

        await ExpectEndedAsync("how=nothing&asked=question&screen=phone");

        await Menu.TapAsync();
        await TypeAsync("gargoyle");
        await Page.SetViewportSizeAsync(1024, 768);
        var box = Page.Locator("[data-panel=bar] [data-panel=box] input");
        await Expect(box).ToHaveValueAsync("gargoyle");
        await Expect(box).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await ExpectEndedAsync("how=nothing&asked=question&screen=phone", "how=answers&asked=short&screen=desktop");
    }
}
