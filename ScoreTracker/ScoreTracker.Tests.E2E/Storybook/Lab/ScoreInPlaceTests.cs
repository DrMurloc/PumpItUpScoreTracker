using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ScoreInPlaceTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string AsBroken = "Save as broken";
    private const string AsAScore = "Save score";
    private const string RightOfItsText = "word => { const text = document.createRange(); text.selectNodeContents(word); return text.getBoundingClientRect().right; }";

    private ILocator Number => Page.Locator("#plates .digits > input");

    private ILocator Save(string form) => Page.Locator($"#{form} [data-saves]");

    private ILocator Pick(string form, string name) => Page.Locator($"#{form} .pick > [value='{name}']");

    [Theory]
    [InlineData("ko-KR", Engine.Chrome)]
    [InlineData("ko-KR", Engine.Safari)]
    public async Task TheWordUnderTheGradeLeavesTheNumberFree(string language, Engine engine)
    {
        await OpenAsync($"LiveRecords?language={language}&connects", engine, phone: true);
        await Number.FillAsync("964500");
        var word = Page.Locator("#plates .got > .no");
        await Expect(word).ToBeVisibleAsync();

        Assert.InRange((await Number.BoundingBoxAsync())!.X - await word.EvaluateAsync<float>(RightOfItsText), 1, 60);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task SaveSaysWhatItWillSaveBeforeTheServerHearsOfAnything(Engine engine)
    {
        await OpenAsync("LiveRecords", engine);
        await ExpectSaveAsync("plates", AsAScore, isOff: true);
        Line.Hold();
        await Number.ClickAsync();

        await Page.Keyboard.TypeAsync("986");
        await ExpectSaveAsync("plates", AsBroken);
        await Page.Keyboard.TypeAsync("5");
        await ExpectSaveAsync("plates", AsAScore, isOff: true);
        await Page.Keyboard.TypeAsync("40");
        await ExpectSaveAsync("plates", AsBroken);
        await Expect(Page.Locator("#plates .line")).ToHaveTextAsync("Replaces a pass");
        await Pick("plates", "Superb Game").ClickAsync();
        await ExpectSaveAsync("plates", AsAScore);
        await Expect(Page.Locator("#plates .line")).ToHaveTextAsync("2,103 under your score");
        await Pick("plates", "Superb Game").ClickAsync();
        await ExpectSaveAsync("plates", AsBroken);
        Line.LetGo();
        await RedrawAsync();
        await ExpectSaveAsync("plates", AsBroken);
        await Save("plates").ClickAsync();

        await Expect(Box("saved")).ToHaveTextAsync("986,540, Broken.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task AFullScoreIsNeverSavedAsBrokenAndOneUnderItIsNeverAPerfectGame(Engine engine)
    {
        await OpenAsync("LiveRecords", engine);
        await Number.FillAsync("1000000");
        await ExpectSaveAsync("plates", AsAScore);
        await Expect(Pick("plates", "Perfect Game")).ToBeCheckedAsync();
        await Expect(Pick("plates", "Superb Game")).ToBeDisabledAsync();
        Line.Hold();

        await Pick("plates", "Perfect Game").ClickAsync();
        await Expect(Pick("plates", "Perfect Game")).ToBeCheckedAsync();
        await Number.FillAsync("999999");
        await ExpectSaveAsync("plates", AsBroken);

        Line.LetGo();
        await Expect(Pick("plates", "Perfect Game")).Not.ToBeCheckedAsync();
        await ExpectSaveAsync("plates", AsBroken);
    }

    [Theory]
    [InlineData("999", null, AsBroken, "999,000?Replaces a passOnly 999", "999,000, Broken.")]
    [InlineData("999", "Perfect Game", AsBroken, "999,000?Replaces a passOnly 999", "999,000, Broken.")]
    [InlineData("986", "Superb Game", AsAScore, "986,000?Only 986", "986,000, Superb Game.")]
    [InlineData("1000", null, AsAScore, "1,000,000?Only 1,000", "1,000,000, Perfect Game.")]
    [InlineData("1000", "Superb Game", AsAScore, "1,000,000?Only 1,000", "1,000,000, Perfect Game.")]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task AnOfferedNumberIsSavedAsSaveSaid(string typed, string? tapped, string words, string line, string saved)
    {
        await OpenAsync("LiveRecords", Engine.Chrome);
        Line.Hold();
        await Number.FillAsync(typed);
        if (tapped != null) await Pick("plates", tapped).ClickAsync();
        await ExpectSaveAsync("plates", words);
        await Expect(Page.Locator("#plates .line")).ToHaveTextAsync(line);

        Line.LetGo();
        await RedrawAsync();
        await ExpectSaveAsync("plates", words);
        await Expect(Page.Locator("#plates .line")).ToHaveTextAsync(line);
        await Save("plates").ClickAsync();

        await Expect(Box("saved")).ToHaveTextAsync(saved);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ThePlateAFullScoreTookThePlaceOfCountsAgainAsSoonAsTheNumberChanges(Engine engine)
    {
        await OpenAsync("LiveRecords", engine);
        await Pick("plates", "Superb Game").ClickAsync();
        await Number.FillAsync("1000000");
        await Expect(Pick("plates", "Perfect Game")).ToBeCheckedAsync();
        Line.Hold();

        await Number.FillAsync("986540");
        await ExpectSaveAsync("plates", AsAScore);

        Line.LetGo();
        await Expect(Pick("plates", "Superb Game")).ToBeCheckedAsync();
        await Save("plates").ClickAsync();
        await Expect(Box("saved")).ToHaveTextAsync("986,540, Superb Game.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ALetterSaysThatItBrokeAndTakesItBackWithoutLettingGo(Engine engine)
    {
        await OpenAsync("LiveRecords", engine);
        await ExpectSaveAsync("letters", AsAScore, isOff: true);
        Line.Hold();

        await Pick("letters", "A").ClickAsync();
        await ExpectSaveAsync("letters", AsAScore);
        await Pick("letters", "A").ClickAsync();
        await ExpectSaveAsync("letters", AsBroken);
        await Expect(Pick("letters", "A")).ToBeCheckedAsync();
        await Page.Keyboard.PressAsync("Space");
        await ExpectSaveAsync("letters", AsAScore);
        await Page.Keyboard.PressAsync("Space");
        await ExpectSaveAsync("letters", AsBroken);
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Pick("letters", "S")).ToBeCheckedAsync();
        await ExpectSaveAsync("letters", AsAScore);
        await Pick("letters", "S").ClickAsync();
        Line.LetGo();
        await RedrawAsync();
        await ExpectSaveAsync("letters", AsBroken);
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Box("saved")).ToHaveTextAsync("No number, Broken, S.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATapLeavesTheCursorInTheNumberAndAfterASaveTheCardHasTheFocus(Engine engine)
    {
        await OpenAsync("LiveRecords", engine);
        await Expect(Number).ToBeFocusedAsync();
        await Save("plates").ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Number).ToBeFocusedAsync();
        await Page.Keyboard.TypeAsync("991204");
        await Pick("plates", "Superb Game").ClickAsync();
        await Expect(Number).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Enter");

        await Expect(Box("card")).ToBeFocusedAsync();
        await Expect(Box("card").Locator(".now .n")).ToHaveTextAsync("991,204");
        await Expect(Box("saved")).ToHaveTextAsync("991,204, Superb Game.");
    }

    [Theory]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task WhatIsTypedTakesThePlaceOfTheNumberItOpenedOn(Engine engine, bool isPressedFirst)
    {
        await OpenAsync("LiveSavesInADialog", engine);
        await OpenDialogAsync("chart");
        var number = Page.Locator("#form .digits > input");
        await Expect(number).ToBeFocusedAsync();
        if (isPressedFirst) await number.ClickAsync();

        await Page.Keyboard.TypeAsync("991204");
        await Expect(number).ToHaveValueAsync("991,204");

        await number.ClickAsync();
        await Page.Keyboard.PressAsync("End");
        await Page.Keyboard.PressAsync("Backspace");
        await Expect(number).ToHaveValueAsync("991,20");
    }

    private async Task ExpectSaveAsync(string form, string words, bool isOff = false)
    {
        await Expect(Save(form)).ToHaveAccessibleNameAsync(words);
        if (isOff) await Expect(Save(form)).ToHaveAttributeAsync("aria-disabled", "true");
        else await Expect(Save(form)).Not.ToHaveAttributeAsync("aria-disabled", "true");
    }
}
