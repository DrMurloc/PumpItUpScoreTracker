using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Web.Services.ToolCode;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class ToolPageTests(StorybookFixture storybook) : SiteTest(storybook)
{
    private ILocator Picture => Page.Locator(".piu-linemap");

    private ILocator Heading => Picture.Locator(".shows h2");

    private ILocator Bar => Page.Locator(".piu-savebar");

    private ILocator AsksToSave => Bar.GetByText("Leave without saving 1 change?");

    private ILocator Description => Page.GetByLabel("Description");

    private ILocator Key => Box("key");

    private ILocator Question => Page.Locator("#leave-the-key:modal");

    private ILocator Link(string name) => Page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = name, Exact = true });

    private Task GoToAsync(string words) => Picture.Locator("a").Filter(new LocatorFilterOptions { HasText = words }).ClickAsync();

    private Task IsAt(string address) => Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/{address}");

    private Task MarkThePictureAsync() => Picture.EvaluateAsync("picture => { picture.isTheSameOne = true; }");

    private Task IsTheSamePicture() => Expect(Picture).ToHaveJSPropertyAsync("isTheSameOne", true);

    private async Task OpenAsync(string address)
    {
        await Page.GotoAsync($"/Lab/{address}");
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await MarkThePictureAsync();
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [Trait("Verifies", "CONSOLE-028")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressedStopChangesTheAddressAndKeepsThePictureAndBackAndForwardDoToo(Engine engine)
    {
        await OpenAsync("LiveTool", engine, before: FromAnotherPageAsync);
        await MarkThePictureAsync();

        await GoToAsync("What ran");
        await Expect(Heading).ToHaveTextAsync("What ran shows");
        await IsAt("LiveTool?ran");
        await Expect(Heading).ToBeFocusedAsync();
        await Expect(Heading).ToBeInViewportAsync();
        await GoToAsync("A new tool");
        await Expect(Heading).ToHaveTextAsync("What new shows");
        await IsAt("LiveTool?new");

        await BackAsync();
        await Expect(Heading).ToHaveTextAsync("What ran shows");
        await BackAsync();
        await Expect(Heading).ToHaveCountAsync(0);
        await IsAt("LiveTool");
        await Page.EvaluateAsync("history.forward()");
        await Expect(Heading).ToHaveTextAsync("What ran shows");
        await IsTheSamePicture();

        await Page.ReloadAsync();
        await Expect(Heading).ToHaveTextAsync("What ran shows");
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await GoToAsync("Keys");
        await Button("Verify it").ClickAsync();
        await Expect(Button("Verify")).ToBeFocusedAsync();
        await Expect(Button("Verify")).ToBeInViewportAsync();
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-012")]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineALinkAndBackEachAskWhileSomethingIsNotSaved(Engine engine)
    {
        await OpenAsync("LiveTool", engine, before: FromAnotherPageAsync);
        await MarkThePictureAsync();
        await GoToAsync("Directory");
        await Expect(Heading).ToHaveTextAsync("What directory shows");
        await IsAt("LiveTool#directory");
        await Description.FillAsync("Something else.");
        await Expect(Bar.Locator(".words").GetByText("1 change")).ToBeVisibleAsync();

        foreach (var leave in new Func<Task>[] { () => GoToAsync("Keys"), () => Link("Community Tools").ClickAsync(), BackAsync })
        {
            await leave();
            await Expect(AsksToSave).ToBeVisibleAsync();
            await Bar.Locator("[data-stay]").ClickAsync();
            await Expect(AsksToSave).ToBeHiddenAsync();
            await IsAt("LiveTool#directory");
            await Expect(Description).ToHaveValueAsync("Something else.");
        }

        await BackAsync();
        await Expect(AsksToSave).ToBeVisibleAsync();
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Heading).ToHaveCountAsync(0);
        await IsAt("LiveTool");

        await GoToAsync("Directory");
        await Expect(Description).ToHaveValueAsync("What to play next");
        await Description.FillAsync("Something else again.");
        await Expect(Bar.Locator(".words").GetByText("1 change")).ToBeVisibleAsync();
        await GoToAsync("Keys");
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Heading).ToHaveTextAsync("What keys shows");
        await IsAt("LiveTool?keys");
        await IsTheSamePicture();
        await BackAsync();
        await Expect(Heading).ToHaveTextAsync("What directory shows");
        await BackAsync();
        await Expect(Heading).ToHaveCountAsync(0);
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-011")]
    [Trait("Verifies", "CONSOLE-016")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutAConnectionThePageShowsWhatItsAddressSaysAndAsksNobody(Engine engine)
    {
        await OpenAsync("LiveTool", engine);
        await LoseTheConnectionAsync();
        await GoToAsync("What ran");
        await Expect(Heading).ToHaveTextAsync("What ran shows");
        await IsAt("LiveTool?ran");
        await Page.UnrouteAllAsync();

        await OpenAsync("LiveTool");
        await LoseTheConnectionAsync();
        await GoToAsync("Directory");
        await Expect(Heading).ToHaveTextAsync("What directory shows");
        await IsAt("LiveTool#directory");
        await Page.UnrouteAllAsync();

        await OpenAsync("LiveTool");
        await GoToAsync("What ran");
        await Expect(Heading).ToHaveTextAsync("What ran shows");
        await LoseTheConnectionAsync();
        await Page.GoBackAsync();
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await Expect(Heading).ToHaveCountAsync(0);
        await Page.UnrouteAllAsync();

        await OpenAsync("LiveTool#directory");
        await Expect(Heading).ToHaveTextAsync("What directory shows");
        await Page.EvaluateAsync("() => { addEventListener('click', e => { window.opensNothing = e.defaultPrevented; e.preventDefault(); }); }");
        await LoseTheConnectionAsync();
        await PressTheLinkAsync();
        Assert.True(await Page.EvaluateAsync<bool>("window.opensNothing"));
        await GetTheConnectionBackAsync();
        await PressTheLinkAsync();
        Assert.False(await Page.EvaluateAsync<bool>("window.opensNothing"));

        Task PressTheLinkAsync() => Page.Locator(".tp-asks a").EvaluateAsync("link => link.click()");
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-020")]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData(Engine.Chrome)]
    public async Task ANewKeyStaysWhileTheMakerLooksAroundAndLeavingTheToolAsks(Engine engine)
    {
        var asked = new List<string>();
        await OpenAsync("LiveTool?keys", engine);
        Page.Dialog += (_, question) =>
        {
            asked.Add(question.Type);
            _ = question.AcceptAsync();
        };
        await MarkThePictureAsync();
        await Button("Create key").ClickAsync();
        await Expect(Key).ToContainTextAsync("key ");
        await Page.WaitForFunctionAsync("() => !dispatchEvent(new Event('beforeunload', { cancelable: true }))");
        var key = await Key.InnerTextAsync();
        await Page.RunAndWaitForDownloadAsync(() => Link("Download the guide").ClickAsync());
        await Expect(Question).ToHaveCountAsync(0);

        await GoToAsync("What ran");
        await Expect(Key).ToHaveCountAsync(0);
        foreach (var goBackToIt in new Func<Task>[] { () => Link("Back to the key").ClickAsync(), () => Page.Keyboard.PressAsync("Escape") })
        {
            await Link("Community Tools").ClickAsync();
            await Expect(Question).ToHaveCountAsync(1);
            await goBackToIt();
            await Expect(Question).ToHaveCountAsync(0);
            await Expect(Key).ToHaveTextAsync(key);
            await IsAt("LiveTool?keys");
        }

        await GoToAsync("What ran");
        await Expect(Key).ToHaveCountAsync(0);
        await LoseTheConnectionAsync();
        await Link("Community Tools").ClickAsync();
        await Expect(Question).ToHaveCountAsync(1);
        await Link("Back to the key").ClickAsync();
        await Expect(Question).ToHaveCountAsync(0);
        await GetTheConnectionBackAsync();
        await GoToAsync("Keys");
        await Expect(Key).ToHaveTextAsync(key);
        await IsTheSamePicture();

        Assert.Empty(asked);
        await Page.ReloadAsync();
        Assert.Equal([DialogType.BeforeUnload], asked);
        await Expect(Key).ToHaveTextAsync("none");
        await Expect(Box("redraws")).ToHaveCountAsync(1);
        await Button("Create key").ClickAsync();
        await Expect(Key).ToContainTextAsync("key ");
        await Page.WaitForFunctionAsync("() => !dispatchEvent(new Event('beforeunload', { cancelable: true }))");
        await Link("Community Tools").ClickAsync();
        await Button("Leave").ClickAsync();
        await IsAt("Rows");
        Assert.Single(asked);
    }

    [Theory]
    [Trait("Verifies", "REVIEW-006")]
    [Trait("Verifies", "REVIEW-009")]
    [Trait("Verifies", "REVIEW-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackFromAToolsPageTheRowItWasLeftFromIsOpen(Engine engine)
    {
        await OpenAsync("LiveReviews", engine);
        var row = Page.Locator("#tool-27 .title");
        await Button("Reject").PressAsync("Enter");
        await Expect(Page.Locator("#why textarea")).ToBeFocusedAsync();

        await Link("Manage tool-27").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Developers/tool-27");
        await Page.GoBackAsync();

        await IsAt("LiveReviews#tool-27");
        await Expect(row).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Page.Locator(".title[aria-expanded=true]")).ToHaveCountAsync(1);
        await Expect(row).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-024")]
    [InlineData(Engine.Chrome)]
    public async Task AServerBuiltFromTheTypeScriptSampleAnswers500WhenASaveFailsAndSavesItAllTheNextTime(Engine engine)
    {
        var sample = CodeSamples.ThatReceives(SampleLanguage.TypeScript, new CodeValues("https://piu.example", "", "Phoenix2", "/hooks/piu")).Replace(")!;", ");", StringComparison.Ordinal);
        await OpenAsync("Rows", engine);

        var happened = await Page.EvaluateAsync<string>("""
            async sample => {
                const happened = [], handled = new Set(), aMoment = () => new Promise(done => setTimeout(done)); let handle, breaksAt = 3;
                const app = { post: (path, json, does) => { handle = does; } }, seen = { has: async id => handled.has(id), add: async id => { handled.add(id); } };
                const upsert = async change => { await aMoment(); if (change === breaksAt) throw new Error('The database is gone'); happened.push(change); };
                const fetchLater = async next => { await aMoment(); happened.push(next); };
                new Function('app', 'express', 'process', 'seen', 'upsert', 'fetchLater', sample)(app, { json: () => null }, { env: { PIU_TOKEN: 'ours' } }, seen, upsert, fetchLater);
                const deliver = () => new Promise(answered => handle({ header: name => name === 'X-PIU-Scores-Token' ? 'ours' : 'd-1', body: { test: false, changes: [1, 2, 3, 4, 5], next: 'the rest' } }, { sendStatus: answered }));
                for (let time = 0; time < 3; time++) { happened.push(`answers ${await deliver()}`); breaksAt = 0; }
                return happened.join(', ');
            }
            """, sample).WaitAsync(LongerThanItEverTakes);

        Assert.Equal("1, 2, answers 500, 1, 2, 3, 4, 5, the rest, answers 200, answers 200", happened);
    }
}
