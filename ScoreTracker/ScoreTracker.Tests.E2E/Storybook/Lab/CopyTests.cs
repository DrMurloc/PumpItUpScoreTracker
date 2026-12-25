using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class CopyTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Writes = "window.copied = []; Object.defineProperty(navigator, 'clipboard', { value: { writeText: async text => { copied.push(text); } } });";
    private const string Refuses = "Object.defineProperty(navigator, 'clipboard', { value: { writeText: () => Promise.reject(new Error('no')) } }); document.execCommand = () => false;";

    private ILocator Tip => Page.Locator(".piu-tip[data-said]");

    private ILocator ByHand => Page.Locator("[data-byhand]");

    [Theory]
    [Trait("Verifies", "LIB-013")]
    [InlineData("Answers", false, Engine.Chrome)]
    [InlineData("Answers", false, Engine.Safari)]
    [InlineData("LiveAnswers", false, Engine.Chrome)]
    [InlineData("LiveAnswers", true, Engine.Chrome)]
    [InlineData("LiveAnswers", true, Engine.Safari)]
    public async Task ItIsCopiedOnThePressAndTheButtonSaysSoWithoutChangingItsSize(string page, bool isCut, Engine engine)
    {
        await OpenWithItsClockStoppedAsync(page, engine, Writes);
        if (isCut) await CutAsync();
        var was = await Box("copy").BoundingBoxAsync();

        await PressAsync("copy");
        await Expect(Box("copy")).ToHaveTextAsync("Copied", new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
        await Expect(Box("copy").Locator("svg[data-tick]")).ToBeVisibleAsync();
        await Expect(Box("copy").Locator("svg:not([data-tick])")).ToBeHiddenAsync();
        var now = await Box("copy").BoundingBoxAsync();
        Assert.Equal(was!.Width, now!.Width, .1f);
        Assert.Equal(was.Height, now.Height, .1f);
        await Expect(Tip).ToHaveCountAsync(0);

        await PressAsync("copy-long");
        await Expect(Tip).ToHaveTextAsync("It’s on your clipboard now");
        await PressAsync("copy-icon");
        await Expect(Tip.Last).ToHaveTextAsync("Copied");
        Assert.Equal([Answers.Link, Answers.Link, Answers.Link], await Page.EvaluateAsync<string[]>("copied"));
        await Page.Clock.RunForAsync(2_000);
        await Expect(Box("copy")).ToHaveTextAsync("Copy link", new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
        await Expect(Tip).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "LIB-013")]
    [InlineData(Engine.Chrome, "copy")]
    [InlineData(Engine.Safari, "copy")]
    [InlineData(Engine.Chrome, "Copy link")]
    [InlineData(Engine.Safari, "Copy link")]
    [InlineData(Engine.Chrome, "The address")]
    [InlineData(Engine.Safari, "The address")]
    public async Task WhenTheBrowserRefusesTheTextOpensUnderTheButtonAlreadySelected(Engine engine, string what)
    {
        await OpenWithItsClockStoppedAsync("LiveAnswers", engine, Refuses);
        var button = what switch { "copy" => Box("copy"), "The address" => Box("code").GetByRole(AriaRole.Button), _ => Button("Your comment") };
        await PressItAsync();

        var field = ByHand.GetByLabel("Copy it from here");
        await Expect(field).ToBeFocusedAsync();
        Assert.Equal(Answers.Link, await field.EvaluateAsync<string>("field => field.value.slice(field.selectionStart, field.selectionEnd)"));
        Assert.True((await ByHand.BoundingBoxAsync())!.Y >= (await button.BoundingBoxAsync())!.Y);

        await Page.Keyboard.PressAsync("Escape");
        await Expect(ByHand).ToHaveCountAsync(0);
        await Expect(button).ToBeFocusedAsync();
        await PressItAsync();
        await field.EvaluateAsync("field => field.dispatchEvent(new ClipboardEvent('copy', { bubbles: true }))");
        await Page.Clock.RunForAsync(100);
        await Expect(ByHand).ToHaveCountAsync(0);
        await Expect(button).ToHaveAttributeAsync("data-done", "yes");

        async Task PressItAsync()
        {
            await button.ClickAsync();
            if (what == "Copy link") await Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = what }).ClickAsync();
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APhoneOpensItsOwnSheetWithThePageAndWhereThereIsNoneTheLinkIsCopied(Engine engine)
    {
        await OpenWithItsClockStoppedAsync("Answers", engine, $"{Writes} window.shared = []; navigator.share = async what => {{ shared.push(what); if (window.noSheet) throw new Error('no'); }};", phone: true);

        await PressAsync("share");
        await Page.WaitForFunctionAsync("shared.length === 1");
        Assert.Equal(["Odin D23", $"{Line.Address}Charts/phoenix-2/odin/d23"], await Page.EvaluateAsync<string[]>("[shared[0].title, shared[0].url]"));
        Assert.Empty(await Page.EvaluateAsync<string[]>("copied"));

        await Page.EvaluateAsync("window.noSheet = true");
        await PressAsync("share");
        await Expect(Box("share")).ToHaveAttributeAsync("data-done", "yes");
        Assert.Equal([$"{Line.Address}Charts/phoenix-2/odin/d23"], await Page.EvaluateAsync<string[]>("copied"));
    }

    private async Task OpenWithItsClockStoppedAsync(string page, Engine engine, string script, bool phone = false)
    {
        await OpenAsync(page, engine, phone, async each =>
        {
            await each.Clock.InstallAsync();
            await each.AddInitScriptAsync(script);
        });
        await Page.Clock.PauseAtAsync(DateTime.UtcNow.AddSeconds(2));
    }

    private async Task CutAsync()
    {
        Line.Cut();
        await Expect(Page.Locator("html[data-offline]")).ToHaveCountAsync(1);
    }
}
