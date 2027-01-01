using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class FilterDrawerTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Field => Page.Locator(".fd-pql .piu-filterfield");

    private ILocator Text => Field.Locator("textarea").First;

    private ILocator Options => Page.Locator(".fd-options");

    private ILocator Show => Page.Locator("#filters > .foot > [data-kind=primary]");

    private Task OpenItAsync(Engine engine, string query = "", bool phone = false, int? width = null, int? height = null) => OpenAsync($"LiveFilterDrawer{query}", engine, phone, async page =>
    {
        await FromAnotherPageAsync(page);
        if (width is { } wide && height is { } high) await page.SetViewportSizeAsync(wide, high);
    });

    private async Task InTheDrawerAsync(bool phone = false)
    {
        await (phone ? Box("open").TapAsync() : Box("open").ClickAsync());
        await ExpectOpenAsync("filters");
        await Expect(Options).ToBeVisibleAsync();
        await StillAsync(Box("filters"));
    }

    private ILocator Chip(string words) => Options.Locator(".piu-chip").Filter(new LocatorFilterOptions { HasText = words }).First;

    private Task ExpectFilterAsync(string filter) => Expect(Box("filter")).ToHaveTextAsync(filter);

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [Trait("Verifies", "CHOOSE-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task UnderAThumbTheFieldLiesOverTheDrawerAboveTheKeyboardAndBackLeavesOneAfterTheOther(Engine engine)
    {
        const int keyboard = 336, width = 390, height = 844;
        await OpenItAsync(engine, "?Filter=level%20%3D%20S21", phone: true, width, height);
        await InTheDrawerAsync(phone: true);
        await Page.Locator("#filters .piu-seg label").Filter(new LocatorFilterOptions { HasText = "PQL" }).TapAsync();
        await Expect(Field).Not.ToHaveAttributeAsync("data-laid", "");

        await Text.TapAsync();
        await Expect(Field).ToHaveAttributeAsync("data-laid", "");
        await StillAsync(Field.Locator(".frame"));
        await Page.EvaluateAsync("keyboard => { const high = innerHeight - keyboard; Object.defineProperty(visualViewport, 'height', { get: () => high }); visualViewport.dispatchEvent(new Event('resize')); }", keyboard);
        await StillAsync(Field.Locator(".frame"));
        var (top, bar) = ((await Field.Locator(".f-field").BoundingBoxAsync())!, (await Field.Locator(".f-bar").BoundingBoxAsync())!);
        Assert.Equal((0f, 0f, (float)width), (top.X, top.Y, top.Width));
        Assert.InRange(bar.Y + bar.Height, height - keyboard - 1, height - keyboard + 1);

        await Page.Keyboard.TypeAsync(" and passed = false");
        await ExpectFilterAsync("level = S21 and passed = false");
        await BackAsync();
        await Expect(Field).Not.ToHaveAttributeAsync("data-laid", "");
        await ExpectOpenAsync("filters");
        await BackAsync();
        await ExpectClosedAsync("filters");
        await ExpectFilterAsync("level = S21 and passed = false");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsPressedIsHeardAtOnceAndEverythingDoneInTheDrawerIsOneStepBack(Engine engine)
    {
        await OpenItAsync(engine, "?Filter=(level%20%3D%20S21%20or%20level%20%3D%20D22)%20and%20bpm%20%3C%3E%20180");
        await InTheDrawerAsync();

        await Chip("Remix").ClickAsync();
        await Chip("Not passed").ClickAsync();
        await Chip("K-Pop").ClickAsync();

        await ExpectFilterAsync("(level = S21 or level = D22) and bpm <> 180 and songType = 'Remix' and passed = false and channel = 'K-Pop'");
        await Expect(Show).ToHaveTextAsync($"Show {await Box("count").InnerTextAsync()} charts");
        await Chip("Remix").ClickAsync();
        await ExpectFilterAsync("(level = S21 or level = D22) and bpm <> 180 and passed = false and channel = 'K-Pop'");
        await BackAsync();
        await ExpectClosedAsync("filters");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsPressedStaysUnderTheFingerWhileTheAnswerChangesWhatStandsAboveIt(Engine engine)
    {
        await OpenItAsync(engine, "?Filter=songType%20%3D%20%27Remix%27");
        await InTheDrawerAsync();
        var chip = Chip("K-Pop");
        await chip.ScrollIntoViewIfNeededAsync();
        var (stood, above) = ((await chip.BoundingBoxAsync())!.Y, await HeightAboveAsync());

        await chip.ClickAsync();
        await ExpectFilterAsync("songType = 'Remix' and channel = 'K-Pop'");
        await Expect(Show).ToHaveTextAsync($"Show {await Box("count").InnerTextAsync()} charts");
        await chip.ClickAsync();
        await ExpectFilterAsync("songType = 'Remix'");
        await chip.ClickAsync();
        await ExpectFilterAsync("songType = 'Remix' and channel = 'K-Pop'");
        await Expect(Show).ToHaveTextAsync($"Show {await Box("count").InnerTextAsync()} charts");

        Assert.NotEqual(above, await HeightAboveAsync());
        Assert.InRange((await chip.BoundingBoxAsync())!.Y, stood - 1, stood + 1);

        Task<double> HeightAboveAsync() => Page.EvaluateAsync<double>("document.querySelector('.fd-part[data-field=Channel]').getBoundingClientRect().top - document.querySelector('.fd-options').getBoundingClientRect().top");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APieceOfWhatIsOnOpensTheDrawerAtItsOwnPartEvenTheFirstTime(Engine engine)
    {
        await OpenItAsync(engine, "?Filter=level%20%3D%20S21%20and%20bpm%20between%20140-160");

        await Page.Locator(".fd-said .piece").Filter(new LocatorFilterOptions { HasText = "BPM" }).Locator("button").First.ClickAsync();

        await ExpectOpenAsync("filters");
        await Expect(Chip("140 to 160").Locator("input")).ToBeCheckedAsync();
        await Expect(Chip("140 to 160")).ToBeInViewportAsync();
    }

    [Fact]
    public async Task OnADeskTheFieldCanBeWrittenInAtOnce()
    {
        await OpenItAsync(Engine.Chrome, "?Filter=level%20%3D%20S21");
        await InTheDrawerAsync();

        await Page.Locator("#filters .piu-seg label").Filter(new LocatorFilterOptions { HasText = "PQL" }).ClickAsync();
        await Expect(Text).ToBeFocusedAsync();
        await Page.Keyboard.TypeAsync(" and bpm >= 200");

        await ExpectFilterAsync("level = S21 and bpm >= 200");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheListOfAllFieldsAndTheGuideAreOnePressFromTheField(bool phone)
    {
        await OpenItAsync(Engine.Chrome, phone: phone);
        await InTheDrawerAsync(phone);
        var pql = Page.Locator("#filters .piu-seg label").Filter(new LocatorFilterOptions { HasText = "PQL" });
        await (phone ? pql.TapAsync() : pql.ClickAsync());
        await Expect(Field).ToHaveAttributeAsync("data-inked", "");

        var fields = Page.Locator(".fd-pql [data-fields-of]");
        await (phone ? fields.TapAsync() : fields.ClickAsync());
        await Expect(Field.Locator(".f-fields")).ToBeVisibleAsync();
        await BackAsync();
        await Expect(Field.Locator(".f-fields:not([data-shut])")).ToHaveCountAsync(0);
        await ExpectOpenAsync("filters");

        if (phone) await BackAsync();
        var guide = Page.Locator(".fd-pql").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "How to filter" });
        await (phone ? guide.TapAsync() : guide.ClickAsync());
        await Expect(Page.Locator("dialog:modal").Filter(new LocatorFilterOptions { HasText = "How to filter" }).Last).ToBeVisibleAsync();
        await Expect(Page.Locator("dialog:modal")).ToHaveCountAsync(2);
    }

    [Theory]
    [InlineData(Engine.Chrome, 1280, 800)]
    [InlineData(Engine.Chrome, 390, 844)]
    [InlineData(Engine.Chrome, 844, 340)]
    [InlineData(Engine.Chrome, 750, 740)]
    [InlineData(Engine.Safari, 390, 844)]
    [InlineData(Engine.Safari, 844, 340)]
    public async Task EveryPartFitsTheDrawerAndTheFootStaysInView(Engine engine, int width, int height)
    {
        await OpenItAsync(engine, phone: width < 960, width: width, height: height);
        await InTheDrawerAsync(phone: width < 960);
        foreach (var fold in await Options.Locator(".fd-fold").AllAsync())
        {
            await fold.Locator("summary").ClickAsync();
            await Expect(fold.Locator("[aria-busy]")).ToHaveCountAsync(0);
        }

        var wide = await Page.EvaluateAsync<string[]>("""
            () => { const body = document.querySelector('#filters > .body'), end = body.getBoundingClientRect().right; return body.scrollWidth > body.clientWidth + 1 ? [...body.querySelectorAll('*')].filter(each => each.getBoundingClientRect().right > end + 1).map(each => each.className || each.tagName) : []; }
            """);
        Assert.Empty(wide);
        await Expect(Show).ToBeInViewportAsync();
    }
}
