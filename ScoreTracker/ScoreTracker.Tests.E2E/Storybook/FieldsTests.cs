using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook;

[Collection("Storybook")]
public sealed class FieldsTests(StorybookFixture storybook, EveryPage pages) : IClassFixture<EveryPage>
{
    private const string Up = ".live:not([inert])";

    public static TheoryData<string, string, int, Engine> WhatOpens()
    {
        var all = new TheoryData<string, string, int, Engine>();
        foreach (var (page, button) in new[]
                 {
                     ("Dialog", "[commandfor=rename][command=show-modal]"), ("Dialog", "[commandfor=mute][command=show-modal]"),
                     ("TextField", $"{Up} .piu-login input[type=checkbox]")
                 })
        foreach (var width in new[] { 1280, 390 })
        foreach (var engine in Enum.GetValues<Engine>())
            all.Add(page, button, width, engine);
        return all;
    }

    [Theory]
    [Trait("Verifies", "LIB-003")]
    [MemberData(nameof(WhatOpens))]
    public async Task NothingIsWrongWithADialogThatHasABoxInItOrAsksAboutOne(string page, string button, int width, Engine engine)
    {
        var wrong = await pages.LookAtAsync(new Opening(page, width, engine), async window =>
        {
            await window.Locator(button).ClickAsync();
            await window.WaitForFunctionAsync("document.querySelector(':modal')");
        });

        Assert.True(wrong.Count == 0, string.Join('\n', wrong));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheLoginsBoxesStandSideBySideFromAbout340PixelsAndUnderEachOtherBelow(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/TextField", engine: engine);
        var login = page.Locator($"{Up} .piu-login").First;

        foreach (var (width, isSideBySide) in new[] { (340, true), (330, false), (600, true), (240, false) })
        {
            await login.EvaluateAsync("(login, width) => { login.style.width = `${width}px`; }", width);
            var (name, password) = ((await login.Locator("input[name=username]").BoundingBoxAsync())!, (await login.Locator("input[name=password]").BoundingBoxAsync())!);
            Assert.True(isSideBySide == Math.Abs(name.Y - password.Y) < 1, $"{width} pixels in {engine}'s engine: {name.Y} and {password.Y}");
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnlyIUnderstandFillsTheTickAndAChangeTakesTheAnswerAway(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/TextField", engine: engine);
        var login = page.Locator($"{Up} .piu-panel").Filter(new LocatorFilterOptions { HasText = "Import scores" });
        var tick = login.Locator("input[type=checkbox]");
        await login.Locator("input[name=password]").FillAsync("stepmania");

        await tick.ClickAsync();
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Cancel" }).ClickAsync();
        await Expect(page.Locator(":modal")).ToHaveCountAsync(0);
        await Expect(tick).Not.ToBeCheckedAsync();
        await Expect(login.Locator("input[name=password]")).ToHaveValueAsync("stepmania");

        await tick.ClickAsync();
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "I understand — remember it" }).ClickAsync();
        await Expect(tick).ToBeCheckedAsync();

        await login.Locator("input[name=password]").PressAsync("Enter");
        await Expect(login.Locator(".piu-login > .error")).ToBeVisibleAsync();
        await Expect(login.Locator("input[name=password]")).ToHaveValueAsync("");
        await Expect(login.Locator("input[name=username]")).ToHaveValueAsync("TWISTR");
        await login.Locator("input[name=username]").PressSequentiallyAsync("2");
        await Expect(login.Locator(".piu-login > .error")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AfterSaveTheCursorIsInTheFirstWrongBoxAndWhatIsWrongGoesOnceItIsRight(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Field", engine: engine);
        var form = page.Locator($"{Up} [data-form]");
        var (name, link, save) = (form.GetByLabel("Name"), form.GetByLabel("Tool’s URL"), form.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Save" }));

        await save.ClickAsync();
        await Expect(name).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync("Set Planner");
        await Expect(form.Locator(".error")).ToHaveTextAsync(["Start it with https://."]);

        await save.ClickAsync();
        await Expect(link).ToBeFocusedAsync();
        await link.FillAsync("https://example.piutool.com");
        await Expect(form.Locator(".error")).ToHaveCountAsync(0);

        await name.FillAsync("");
        await save.ClickAsync();
        await Expect(form.Locator(".error")).ToHaveTextAsync(["Give the tool a name."]);
        await Expect(name).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TypeItShowsWhatABoxThatIsWrittenBackLoses(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/TextField", engine: engine);
        var type = page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Type it" });

        await type.ClickAsync();
        await Expect(type).ToBeDisabledAsync();
        await Expect(type).ToBeEnabledAsync();

        await Expect(page.Locator("[data-typed=''] input")).ToHaveValueAsync("theendoftheworld");
        await Expect(page.Locator("[data-typed=''] output")).ToHaveTextAsync("16 of 16 letters");
        await Expect(page.Locator("[data-typed=late] output")).Not.ToHaveTextAsync("16 of 16 letters");
    }
}
