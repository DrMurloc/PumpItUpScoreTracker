using Microsoft.Playwright;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class SearchTallyTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private const int Phone = 390;
    private const string FourWords = "zzqqxx zzqqxx zzqqxx zzqqxx";

    private readonly string _here = $"{Here}&run={Guid.NewGuid():N}";

    private Task OpenHereAsync(Engine engine = Engine.Chrome, int width = 1280)
    {
        return OpenAsync(_here, engine, width);
    }

    private Task LetTheCountThroughAsync()
    {
        return Page.UnrouteAllAsync();
    }

    private EndedSearch[] Ended()
    {
        return MadeUpSite.EndedSearches.Where(search => search.SentFrom.EndsWith(_here, StringComparison.Ordinal)).ToArray();
    }

    private async Task ExpectEndedAsync(params string[] searches)
    {
        for (var wait = 0; wait < 100 && Ended().Length < searches.Length; wait++) await Task.Delay(100);
        await Task.Delay(200);
        Assert.Equal(searches, Ended().Select(search => search.Sent));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task EveryWayOutOfTheBoxCountsOneSearch()
    {
        await OpenHereAsync();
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

    [Theory]
    [InlineData("zzqqxx", "nothing", "short")]
    [InlineData("gargoil", "nothing", "short")]
    [InlineData("zzqqxx zzqqxx zzqqxx", "nothing", "short")]
    [InlineData(FourWords, "nothing", "question")]
    [InlineData("zzqqxx?", "nothing", "question")]
    [InlineData("ゼゼゼゼ？", "nothing", "question")]
    [InlineData("gargoyle?", "answers", "question")]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchIsSplitByWhatWasFoundAndByHowItWasAsked(string typed, string how, string asked)
    {
        await OpenHereAsync();
        await TypeAsync(typed);

        await Page.Keyboard.PressAsync("Escape");

        await ExpectEndedAsync($"how={how}&asked={asked}&screen=desktop");
    }

    [Theory]
    [InlineData("Songs", "late")]
    [InlineData("Songs", "failed")]
    [InlineData("People", "late")]
    [InlineData("People", "refused")]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchThatWasNeverAnsweredIsNotCounted(string asked, string answer)
    {
        var address = $"**/Search/{asked}/**";
        var left = new TaskCompletionSource();
        Func<IRoute, Task> handle = async route =>
        {
            if (answer == "refused") await route.FulfillAsync(new RouteFulfillOptions { Status = 429 });
            else if (answer == "failed") await route.AbortAsync();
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
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ASearchErasedLetterByLetterCountsAsItStoodAndACorrectedOneAsItEnds()
    {
        await OpenHereAsync();
        await TypeAsync(FourWords);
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
    public async Task APlayerWhoArrivesLateIsAnAnswer()
    {
        People = """[{"name":"TWISTR","tag":"#0212","mark":"rival","picture":"https://piu.test/face.png","to":"/Player/7"}]""";
        await OpenHereAsync();
        await TypeAsync("zzqqxx");

        await Page.Keyboard.PressAsync("Escape");

        await ExpectEndedAsync("how=answers&asked=short&screen=desktop");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ARowInANewTabIsCountedOnceAndWhatIsTypedNextIsANewSearch()
    {
        await OpenHereAsync();
        await TypeAsync("d22");

        await Marked.Locator("[data-part=link]").ClickAsync(new LocatorClickOptions { Button = MouseButton.Middle });
        await ExpectEndedAsync("how=taken&asked=short&screen=desktop");
        await ExpectAddressAsync(_here);
        await TypeAsync("d23");
        await Page.Keyboard.PressAsync("Escape");

        await ExpectEndedAsync("how=taken&asked=short&screen=desktop", "how=answers&asked=short&screen=desktop");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task NothingIsCountedWithoutASearch()
    {
        await OpenHereAsync();
        await Menu.ClickAsync();
        await ExpectOpenAsync();
        await Page.Keyboard.TypeAsync("   ");
        await Page.Keyboard.PressAsync("Escape");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync();
        await Menu.ClickAsync();
        await Rows.First.ClickAsync();

        await Expect(Page).Not.ToHaveURLAsync(new Uri(storybook.Http.BaseAddress!, _here).ToString());
        await ExpectEndedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-027")]
    public async Task OnAPhoneTheSheetIsCountedAsAPhones(Engine engine)
    {
        await OpenHereAsync(engine, Phone);
        await Menu.TapAsync();
        await TypeAsync("how do i pass zzqqxx?");

        await Page.EvaluateAsync("history.back()");
        await ExpectClosedAsync();

        await ExpectEndedAsync("how=nothing&asked=question&screen=phone");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task GoInTheMiddleOfAWordCountsAsARowTaken()
    {
        await OpenHereAsync(width: Phone);
        await Menu.TapAsync();
        var devTools = await Page.Context.NewCDPSessionAsync(Page);
        await devTools.SendAsync("Input.imeSetComposition",
            new Dictionary<string, object> { ["text"] = "d22", ["selectionStart"] = 3, ["selectionEnd"] = 3 });
        await Expect(Marked).ToContainTextAsync("Doubles 22");

        await devTools.SendAsync("Input.dispatchKeyEvent",
            new Dictionary<string, object> { ["type"] = "rawKeyDown", ["key"] = "Enter", ["code"] = "Enter", ["windowsVirtualKeyCode"] = 13 });

        await ExpectAddressAsync("/TierLists/Double/22");
        await ExpectEndedAsync("how=taken&asked=short&screen=phone");
    }

    [Theory]
    [InlineData(Engine.Chrome, 1280, "desktop")]
    [InlineData(Engine.Chrome, Phone, "phone")]
    [InlineData(Engine.Safari, 1280, "desktop")]
    [InlineData(Engine.Safari, Phone, "phone")]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ABrowserThatKnowsNoPopoverCountsEachSearchOnce(Engine engine, int width, string screen)
    {
        await OpenWithoutPopoversAsync(_here, engine, width);
        await Menu.ClickAsync();
        await TypeAsync("gargoyle");
        await Menu.ClickAsync();
        await ExpectClosedAsync();
        await ExpectEndedAsync($"how=answers&asked=short&screen={screen}");

        await Menu.ClickAsync();
        await TypeAsync("d22");
        await LetTheCountThroughAsync();
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
        await ExpectEndedAsync($"how=answers&asked=short&screen={screen}", $"how=taken&asked=short&screen={screen}");
        ForgiveTheLibrary();
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ATabletThatTurnsCarriesTheSearchOver()
    {
        await OpenHereAsync(width: 768);
        await Menu.TapAsync();
        await TypeAsync("gargoyle");
        await Page.SetViewportSizeAsync(1024, 768);
        var box = Page.Locator("[data-panel=bar] [data-panel=box] input");
        await Expect(box).ToHaveValueAsync("gargoyle");
        await Expect(box).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");

        await ExpectEndedAsync("how=answers&asked=short&screen=desktop");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task ABrowserThatSendsNoCountsSearchesAllTheSame()
    {
        await OpenHereAsync();
        await Page.EvaluateAsync("Object.defineProperty(navigator, 'sendBeacon', { value: undefined })");
        await TypeAsync("d22");

        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/TierLists/Double/22");
        await ExpectEndedAsync();
    }
}
