using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class BracketTests(StorybookFixture storybook) : SiteTest(storybook)
{
    private const string Third = "/Match/00000003-0000-0000-0000-000000000000";
    private const string MarksIt = "?on=match";

    private ILocator Large => Page.Locator(".rz-one[data-large]");

    private ILocator Marking => Page.Locator("#marking");

    private ILocator Setting => Page.Locator("#setting");

    private ILocator NewMatch => Page.Locator("#rz-new:modal");

    private ILocator OpenerOf(int match) => Page.Locator(".rz-one .rz-open").Filter(new LocatorFilterOptions { HasText = $"Pools #{match}" });

    private Task ExpectAddressAsync(string rest = "") => Page.WaitForFunctionAsync("rest => location.pathname + location.search === `/Lab/LiveBracket${rest}`", rest);

    private Task OpenBracketAsync(Engine engine, bool phone = false) => OpenAsync("LiveBracket", engine, phone, async page =>
    {
        await page.AddInitScriptAsync(PressesFarApart.Script);
        await page.AddInitScriptAsync("window.shell = { setDockState: (...given) => { window.docked = given.join(); } };");
        await FromAnotherPageAsync(page);
    });

    private async Task ExpectAllTheMatchesAsync()
    {
        await Expect(Page.Locator(".rz-one:visible")).ToHaveCountAsync(Brackets.Matches);
        await Expect(Large).ToHaveCountAsync(0);
        await UntilThePageHasHeardAsync();
        await ExpectAddressAsync();
    }

    [Theory]
    [Trait("Verifies", "TDRAW-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachStepHasItsAddressAndBackTakesOne(Engine engine)
    {
        await OpenBracketAsync(engine);
        await OpenerOf(3).ClickAsync();
        await Expect(Large.Locator(".rz-name")).ToHaveTextAsync("Pools #3");
        await ExpectAddressAsync(Third);
        await Button("Protect and veto").ClickAsync();
        await Expect(Marking).ToBeVisibleAsync();
        await ExpectAddressAsync($"{Third}{MarksIt}");

        await Page.ReloadAsync();
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await Button("All the matches").ClickAsync();
        await Expect(Large).ToBeVisibleAsync();
        await ExpectAddressAsync(Third);

        await Button("Edit this match").ClickAsync();
        await ExpectOpenAsync("rz-edit");
        await ExpectStepAsync();
        await Page.GoBackAsync();
        await ExpectClosedAsync("rz-edit");
        await Expect(Large).ToHaveCountAsync(1);
        await ExpectAddressAsync(Third);

        await Page.GoBackAsync();
        await ExpectAllTheMatchesAsync();
        await Page.GoForwardAsync();
        await Expect(Large).ToHaveCountAsync(1);
        await UntilThePageHasHeardAsync();
        await Page.Keyboard.PressAsync("Escape");
        await ExpectAllTheMatchesAsync();
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "TDRAW-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhoeverGoesBackToAllTheMatchesFindsThemWhereTheyWere(Engine engine)
    {
        await OpenBracketAsync(engine, true);
        await Page.EvaluateAsync("() => { document.addEventListener('click', () => { window.stoodAt ??= scrollY; }, true); scrollTo(0, 300); }");
        await OpenerOf(4).ClickAsync();
        await Expect(Large).ToHaveCountAsync(1);
        Assert.InRange(await Page.EvaluateAsync<double>("window.stoodAt"), 100, 2_000);
        await Page.WaitForFunctionAsync("scrollY === 0");
        var before = await Page.EvaluateAsync<double>("history.length");

        await Button("Protect and veto").ClickAsync();
        await Expect(Marking).ToBeVisibleAsync();
        await Button("All the matches").ClickAsync();
        await Expect(Large.Locator(".rz-open")).ToBeVisibleAsync();
        await Large.Locator(".rz-open").ClickAsync();
        await ExpectAllTheMatchesAsync();
        await Page.WaitForFunctionAsync("Math.abs(scrollY - stoodAt) < 1");
        Assert.InRange(await Page.EvaluateAsync<double>("history.length"), before, before + 1);
    }

    [Theory]
    [Trait("Verifies", "TDRAW-031")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AWindowLeadsToAStepAndIsThereAgainAfterItAndBackLeadsOutOfBoth(Engine engine)
    {
        await OpenBracketAsync(engine);
        await Button("New match").ClickAsync();
        await Expect(NewMatch.Locator("input")).ToBeFocusedAsync();
        await Page.Keyboard.TypeAsync("Pool A");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(NewMatch).ToBeVisibleAsync();
        await Expect(NewMatch.Locator(".piu-listrow button")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Setting).ToBeVisibleAsync();
        await ExpectAddressAsync("?preset=Pools");

        await Button("Rename").ClickAsync();
        await ExpectAddressAsync("?preset=Pool%20stage");
        await Page.GoBackAsync();
        await ExpectAllTheMatchesAsync();
        await Page.GoForwardAsync();
        await Expect(Setting).ToBeVisibleAsync();
        await UntilThePageHasHeardAsync();
        await ExpectAddressAsync("?preset=Pool%20stage");

        await Button("Save").ClickAsync();
        await Expect(NewMatch).ToBeVisibleAsync();
        await Expect(NewMatch.Locator("input")).ToHaveValueAsync("Pool A");
        await ExpectStepAsync();
        await ExpectAddressAsync();
        await Page.GoBackAsync();
        await Expect(NewMatch).ToHaveCountAsync(0);
        await ExpectAllTheMatchesAsync();
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "TDRAW-027")]
    [InlineData(Engine.Chrome)]
    public async Task OnceTheConnectionIsBackThePageLooksHowThingsStandButNeverUnderAFinger(Engine engine)
    {
        await OpenBracketAsync(engine, true);
        await OpenerOf(3).ClickAsync();
        await Button("It ends elsewhere").ClickAsync();
        await Button("Protect and veto").ClickAsync();
        await ExpectAddressAsync($"{Third}{MarksIt}");
        await UntilThePageHasHeardAsync();

        await LoseTheConnectionAsync();
        await TouchAsync("touchstart", 1);
        await GetTheConnectionBackAsync();
        await RedrawAsync();
        await Expect(Box("looks")).ToHaveTextAsync("0");
        await Expect(Marking).ToBeVisibleAsync();

        await TouchAsync("touchend", 0);
        await Expect(Box("looks")).ToHaveTextAsync("1");
        await Expect(Marking).ToHaveCountAsync(0);
        await Expect(Large).ToBeVisibleAsync();
        await ExpectAddressAsync(Third);
        await Page.WaitForFunctionAsync("window.docked === 'false,false'");

        Task TouchAsync(string type, int fingers) => Page.EvaluateAsync("""
            ([type, fingers]) => document.dispatchEvent(new TouchEvent(type, { bubbles: true, touches: Array.from({ length: +fingers }, (_, i) => new Touch({ identifier: i, target: document.body })) }))
            """, new[] { type, $"{fingers}" });
    }

    [Theory]
    [Trait("Verifies", "TOURN-005")]
    [InlineData(Engine.Chrome, "async text => { window.written = text; }", "copied", "https://made-up/invite")]
    [InlineData(Engine.Chrome, "() => Promise.reject(new Error('no'))", "refused", null)]
    public async Task ThePageHearsWhetherTheBrowserCopiedTheInvite(Engine engine, string clipboard, string hears, string? copied)
    {
        await OpenBracketAsync(engine);
        await Page.EvaluateAsync($"() => Object.defineProperty(navigator, 'clipboard', {{ value: {{ writeText: {clipboard} }} }})");
        await Button("Copy the invite").ClickAsync();
        await Expect(Box("copied")).ToHaveTextAsync(hears);
        Assert.Equal(copied, await Page.EvaluateAsync<string?>("window.written ?? null"));
    }
}
