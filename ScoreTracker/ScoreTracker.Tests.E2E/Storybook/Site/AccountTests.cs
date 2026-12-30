using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class AccountTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string SheetId = "account-setting";

    private ILocator Sheet => Box(SheetId);

    private ILocator Pane => Page.Locator(".ac-pane");

    private ILocator Heading => Sheet.Locator("> .head h2");

    private ILocator OpenRow => Page.Locator(".ac-list [data-open]");

    private ILocator Username => Pane.GetByLabel("Username");

    private ILocator Row(string name) => Page.Locator($"[data-row={name}] .title");

    private ILocator InPane(string name) => Pane.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private Task FoldAsync() => Page.SetViewportSizeAsync(411, 800);

    private Task UnfoldAsync() => Page.SetViewportSizeAsync(750, 740);

    private Task IsAt(string address) => Expect(Page).ToHaveURLAsync($"{Line.Address}{address}");

    [Theory]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnANarrowPageASettingIsASheetWithItsAddressAndBackLeadsToWhatOpenedIt(Engine engine)
    {
        await OpenAsync("LiveAccount", engine, phone: true, before: FromAnotherPageAsync);
        await Row("theme").ClickAsync();
        await ExpectOpenAsync(SheetId);
        await IsAt("Account?open=theme");
        await BackAsync();
        await ExpectClosedAsync(SheetId);
        await IsAt("Account");
        await Expect(Row("theme")).ToBeFocusedAsync();
        await Expect(OpenRow).ToHaveCountAsync(0);

        await Button("Change your name").ClickAsync();
        await ExpectOpenAsync(SheetId);
        await Username.FillAsync("StepQueen");
        await BackAsync();
        await ExpectClosedAsync(SheetId);
        await Expect(Button("Change your name")).ToBeFocusedAsync();
        await Expect(Page.Locator("[data-row=name] .note")).ToHaveTextAsync("StepQueen");

        await PressAsTheSheetClosesAsync("signin", then: "data");
        await ExpectOpenAsync(SheetId);
        await InPane("Undo an import").ClickAsync();
        await Expect(Heading).ToHaveTextAsync("Undo an import");
        await IsAt("Account?open=undo");
        await Sheet.Locator("> .head").GetByLabel("Close").ClickAsync();
        await ExpectClosedAsync(SheetId);
        await Expect(Row("data")).ToBeFocusedAsync();
        await ExpectOneBackToLeaveAsync();

        await Page.GotoAsync("/Lab/LiveAccount?open=data");
        await ExpectOpenAsync(SheetId);
        await IsAt("Account?open=data");
        await BackAsync();
        await ExpectClosedAsync(SheetId);
        await IsAt("Account");
        await ExpectOneBackToLeaveAsync();
    }

    private async Task PressAsTheSheetClosesAsync(string row, string then)
    {
        await Row(row).ClickAsync();
        await ExpectOpenAsync(SheetId);
        await Page.EvaluateAsync("""
            row => {
              const sheet = document.getElementById('account-setting');
              sheet.addEventListener('close', () => setTimeout(() => document.querySelector(`[data-row=${row}] .title`).click(), 50), { once: true });
              sheet.querySelector('.head [aria-label=Close]').click();
            }
            """, then);
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-021")]
    [Trait("Verifies", "SIGNMETH-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APageThatChangesItsWidthKeepsWhatIsOpenAndFoldsAwayWhatNobodyAskedFor(Engine engine)
    {
        await OpenAsync("LiveAccount", engine);
        await FoldAsync();
        await Expect(OpenRow).ToHaveCountAsync(0);
        await Expect(Sheet).ToBeHiddenAsync();
        await UnfoldAsync();
        await Expect(OpenRow).ToHaveAttributeAsync("data-row", "name");
        await Expect(Sheet).ToBeVisibleAsync();

        await FoldAsync();
        await Expect(OpenRow).ToHaveCountAsync(0);
        await Row("signin").ClickAsync();
        await ExpectOpenAsync(SheetId);
        await Pane.EvaluateAsync("pane => { pane.isTheSameOne = true; }");
        await UnfoldAsync();
        await ExpectClosedAsync(SheetId);
        await Expect(Sheet).ToBeVisibleAsync();
        await Expect(OpenRow).ToHaveAttributeAsync("data-row", "signin");
        await IsAt("Account?open=signin");
        await FoldAsync();
        await ExpectOpenAsync(SheetId);

        await InPane("Connect").ClickAsync();
        await Box("in-the-box").FillAsync("nightjar");
        await UnfoldAsync();
        await FramesAsync(5);
        await ExpectOpenAsync("account-box");
        await Expect(Box("in-the-box")).ToHaveValueAsync("nightjar");
        await Box("in-the-box").ClickAsync();
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("account-box");
        await ExpectClosedAsync(SheetId);
        await Expect(Heading).ToBeInViewportAsync();
        await IsAt("Account?open=signin");
        await FoldAsync();
        await ExpectOpenAsync(SheetId);
        Assert.True(await Pane.EvaluateAsync<bool>("pane => pane.isTheSameOne === true"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-008")]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenWhatWasPressedGoesAwayTheFocusGoesOnToWhatComesNext(Engine engine)
    {
        await OpenAsync("LiveAccount?open=signin", engine, before: page => page.AddInitScriptAsync(PressesFarApart.Script));
        await InPane("Go public").PressAsync("Enter");
        await Expect(Row("visibility")).ToBeFocusedAsync();
        await FoldAsync();
        await ExpectOpenAsync(SheetId);
        await Pane.GetByText("Private").ClickAsync();
        await Expect(InPane("Make Private")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        await InPane("Make Private").PressAsync("Enter");
        await Expect(Pane.Locator(".ac-cards input:checked")).ToBeFocusedAsync();
        await CloseAsync();

        await Button("Change your name").ClickAsync();
        await InPane("Change avatar").PressAsync("Enter");
        await Expect(Pane.Locator(".ac-picker h3")).ToBeFocusedAsync();
        await Pane.Locator(".pick input").Nth(2).PressAsync("Space");
        await Expect(InPane("Use this avatar")).ToBeEnabledAsync();
        await InPane("Use this avatar").PressAsync("Enter");
        await Expect(InPane("Change avatar")).ToBeFocusedAsync();
        await InPane("Back to Auto").PressAsync("Enter");
        await Expect(InPane("Change avatar")).ToBeFocusedAsync();
        await CloseAsync();

        await Row("data").ClickAsync();
        await GoAsync("Undo an import");
        await InPane("Show 2 more").PressAsync("Enter");
        await Expect(InPane("Import 4")).ToBeFocusedAsync();
        await InPane("Import 5").PressAsync("Enter");
        await Expect(Pane.Locator(".ac-ask h3")).ToBeFocusedAsync();
        await Expect(Sheet.Locator("> .body")).ToHaveJSPropertyAsync("scrollTop", 0);
        await InPane("Undo this import").PressAsync("Enter");
        await Expect(Heading).ToBeFocusedAsync();
        await GoBackAsync();
        await GoAsync("Delete scores");
        await InPane("Remove it").PressAsync("Enter");
        await Expect(Pane.Locator(".ac-arm input")).ToBeFocusedAsync();
        await GoBackAsync();
        await GoAsync("Delete your account");
        await InPane("Hand over 1").PressAsync("Enter");
        await Expect(InPane("Hand over 2")).ToBeFocusedAsync();
        await InPane("Hand over 2").PressAsync("Enter");
        await Expect(Heading).ToBeFocusedAsync();
        await GoBackAsync();
        await GoAsync("Merge two accounts");
        await InPane("Go on").PressAsync("Enter");
        await Expect(Pane.Locator("h3")).ToHaveTextAsync("Step 2");
        await Expect(Pane.Locator("h3")).ToBeFocusedAsync();
        await InPane("Go on").PressAsync("Enter");
        await Expect(Heading).ToBeFocusedAsync();

        async Task GoAsync(string setting)
        {
            await InPane(setting).PressAsync("Enter");
            await Expect(Heading).ToHaveTextAsync(setting);
            await Expect(Heading).ToBeFocusedAsync();
        }

        async Task GoBackAsync()
        {
            await Sheet.GetByLabel("Back").PressAsync("Enter");
            await Expect(Heading).ToHaveTextAsync("Your data");
            await Expect(Heading).ToBeFocusedAsync();
        }
    }

    private async Task CloseAsync()
    {
        await Sheet.Locator("> .head").GetByLabel("Close").ClickAsync();
        await ExpectClosedAsync(SheetId);
    }

    [Theory]
    [Trait("Verifies", "AVATAR-008")]
    [InlineData(Engine.Chrome)]
    public async Task ThePickerAndItsSearchLieOpenBelowTheWindow(Engine engine)
    {
        await OpenAsync("LiveAccount?open=name", engine, phone: true);
        await ExpectOpenAsync(SheetId);
        await InPane("Change avatar").ClickAsync();
        await LiesOpenAsync(Pane.Locator(".ac-picker h3"));
        await Pane.Locator(".pick").Last.ScrollIntoViewIfNeededAsync();
        var search = Pane.GetByRole(AriaRole.Searchbox);
        await search.FocusAsync();
        await LiesOpenAsync(search);
        await InPane("Cancel").ClickAsync();
        await Expect(Pane.Locator(".ac-window")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
    }

    private async Task LiesOpenAsync(ILocator part) => await Page.WaitForFunctionAsync("""
        part => {
          const { left, top, width, height } = part.getBoundingClientRect();
          return part.contains(document.elementFromPoint(left + width / 2, top + height / 2));
        }
        """, await part.ElementHandleAsync());

    [Theory]
    [Trait("Verifies", "ACCOUNT-023")]
    [Trait("Verifies", "ACCOUNT-024")]
    [Trait("Verifies", "THEME-003")]
    [InlineData(Engine.Chrome)]
    public async Task WhatIsSavedIsWornAtOnceByThePageAndTheAppBarAndUndoTakesItOffAgain(Engine engine)
    {
        await OpenAsync("LiveAccount", engine);
        await Page.EvaluateAsync("document.body.className = 'shell theme-phoenix2'");
        await Username.FillAsync("StepQueen");
        await Expect(Page.Locator("[data-panel=face]")).ToHaveAttributeAsync("aria-label", "NIGHTJAR");
        await Username.PressAsync("Tab");
        await IsNamedAsync("StepQueen");
        await InPane("Change avatar").ClickAsync();
        await Pane.Locator(".pick").Nth(6).ClickAsync();
        await Expect(Pane.Locator(".ac-chosen h3")).ToHaveTextAsync("Avatar 007");
        await WearsAsync("001");
        await InPane("Use this avatar").ClickAsync();
        await WearsAsync("007");
        await Pane.Locator("[data-undo]").ClickAsync();
        await WearsAsync("001");
        await IsNamedAsync("NIGHTJAR");

        await Row("theme").ClickAsync();
        await Pane.GetByText("XX").ClickAsync();
        await IsDressedAsync("xx");
        await Pane.GetByText("Rise").ClickAsync();
        await IsDressedAsync("rise");
        await Pane.Locator("[data-undo]").ClickAsync();
        await IsDressedAsync("phoenix2");
        await Expect(Pane.Locator("input:checked")).ToBeFocusedAsync();

        async Task IsNamedAsync(string name)
        {
            foreach (var part in new[] { "face", "own" }) await Expect(Page.Locator($"[data-panel={part}]")).ToHaveAttributeAsync("aria-label", name);
            await Expect(Page.Locator("[data-own]")).ToHaveTextAsync($"{name}Your page");
        }

        async Task WearsAsync(string picture)
        {
            foreach (var part in new[] { "face", "own" }) await Expect(Page.Locator($"[data-panel={part}] .piu-face img")).ToHaveAttributeAsync("src", $"https://piuimages.arroweclip.se/avatars/{picture}.png");
        }

        async Task IsDressedAsync(string mix)
        {
            await Expect(Page.Locator("body")).ToHaveClassAsync($"shell theme-{mix}");
            await Expect(Page.Locator("body")).ToHaveAttributeAsync("data-mix", mix);
            await Expect(Page.Locator(".sh-bar")).ToHaveAttributeAsync("data-mix", mix);
        }
    }

    [Theory]
    [Trait("Verifies", "BEST-012")]
    [InlineData(Engine.Chrome)]
    public async Task TheSecondPressOfADoubleClickTakesNothingFromWhatHasComeInBetween(Engine engine)
    {
        await OpenAsync("LiveAccount?open=delete", engine);

        await PressAsync(".ac-lede", 1000, 600);
        await PressAsync("[data-for-good]", 1399, 610);
        await RedrawAsync();
        await Expect(Pane.Locator(".ac-lede")).ToHaveTextAsync("One is broken");

        await PressAsync(".ac-lede", 5000, 600);
        await PressAsync("[data-for-good]", 5010, 900);
        await Expect(Pane.Locator(".ac-lede")).ToHaveTextAsync("None is broken");

        Task PressAsync(string what, int at, int x) => Page.EvaluateAsync("""
            ([what, at, x]) => {
              const press = Object.defineProperty(new MouseEvent('click', { bubbles: true, cancelable: true, detail: 1, clientX: x, clientY: 300 }), 'timeStamp', { value: at });
              document.querySelector(`.ac-pane ${what}`).dispatchEvent(press);
            }
            """, new object[] { what, at, x });
    }

    [Theory]
    [Trait("Verifies", "PAGE-006")]
    [InlineData(Engine.Chrome)]
    public async Task ALostLineIsSaidOnTopOfTheOpenSheetAndItsButtonCanBePressed(Engine engine)
    {
        const string asItWas = "body > #components-reconnect-modal:not([popover]) + script";
        await OpenAsync("LiveAccount?open=signin", engine, phone: true);
        var card = Box("components-reconnect-modal");
        await ExpectOpenAsync(SheetId);
        await Expect(Page.Locator(asItWas)).ToHaveCountAsync(1);

        Line.Cut();
        await Expect(Page.Locator($"#{SheetId}:modal > #components-reconnect-modal")).ToContainTextAsync("Reconnecting…");
        await card.GetByText("Reconnecting…").ClickAsync();
        await CloseAsync();
        await Expect(Page.Locator(asItWas)).ToHaveCountAsync(1);
        await Expect(card).ToBeVisibleAsync();
        await BringTheLineBackAsync();
        await Expect(card).ToBeHiddenAsync();

        await Row("signin").ClickAsync();
        await InPane("Connect").ClickAsync();
        await ExpectOpenAsync("account-box");
        await Page.EvaluateAsync("() => { Blazor.reconnect = async () => { document.title = 'pressed'; return true; }; document.getElementById('components-reconnect-modal').className = 'components-reconnect-failed'; }");
        await Expect(Page.Locator("#account-box:modal > #components-reconnect-modal")).ToBeVisibleAsync();
        await card.GetByText("Try again").ClickAsync();
        await Expect(Page).ToHaveTitleAsync("pressed");
        await Page.EvaluateAsync("() => { document.getElementById('components-reconnect-modal').className = ''; }");
        await Expect(Page.Locator(asItWas)).ToHaveCountAsync(1);
    }
}
