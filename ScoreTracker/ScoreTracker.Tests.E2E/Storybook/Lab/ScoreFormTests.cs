using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ScoreFormTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const float TwelveASecond = 1000f / 12;

    private const string WhatAFieldShows = """
        () => { window.shown = field => {
          const grade = [...field.querySelectorAll('.grade > [data-of]')].filter(each => !each.hidden).map(each => each.dataset.of), sign = field.querySelector('.line > .piu-icon');
          return [field.querySelector('label').textContent, field.querySelector('.rest').textContent, grade.join(), [...field.querySelector('.line').children].map(each => `${each.localName} ${each.textContent}`).join('|'),
            ...['data-guess', 'data-offer', 'data-error'].map(name => field.getAttribute(name)), sign.hasAttribute('hidden'), field.querySelector('input').getAttribute('aria-invalid')].join(' / ');
        }; }
        """;

    private ILocator In(string part) => Page.Locator($"#{part} .digits > input");

    private ILocator Says(string part) => Page.Locator($"#{part} .line");

    private ILocator Grade(string part) => Page.Locator($"#{part} .grade > :not([hidden])");

    private ILocator Result => Page.Locator("#form select");

    private ILocator Save => Page.Locator("#form [type=submit]");

    [Theory]
    [InlineData("en-US", Engine.Chrome)]
    [InlineData("en-US", Engine.Safari)]
    [InlineData("fr-FR", Engine.Chrome)]
    [InlineData("fr-FR", Engine.Safari)]
    [InlineData("es-ES", Engine.Chrome)]
    public async Task TheScriptSaysTheSameAsTheServerDrewInTheReadersNumbers(string language, Engine engine)
    {
        var address = $"StillScores?language={language}";
        await OpenAsync(address, engine);
        var html = await (await Page.APIRequest.GetAsync($"{Line.Address}Lab/{address}")).TextAsync();
        await Page.EvaluateAsync(WhatAFieldShows);

        var drawn = await Page.EvaluateAsync<string[]>("html => [...new DOMParser().parseFromString(html, 'text/html').querySelectorAll('.piu-scorefield')].map(shown)", html);
        var painted = await Page.EvaluateAsync<string[]>("() => [...document.querySelectorAll('.piu-scorefield')].map(shown)");

        Assert.True(drawn.Length > 80, $"Only {drawn.Length} were drawn.");
        Assert.Equal(drawn, painted);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheGradeAndWhatTheNextOneTakesFollowEachDigitBeforeTheServerHearsOfAny(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        Line.Hold();
        await In("free").ClickAsync();

        foreach (var (key, text, grade, line) in new[]
                 {
                     ("9", "9", null, ""), ("8", "98", null, ""), ("6", "986", "SS+", "986,000\u2060?Only \u2060986"), ("5", "986,5", "SS+", ""), ("4", "986,54", "SS+", ""), ("0", "986,540", "SS+", "3,460 to SSS"),
                     ("1", "9,865,401", null, "A score is a number from 0 to 1,000,000."), ("Backspace", "986,540", "SS+", "3,460 to SSS")
                 })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(In("free")).ToHaveValueAsync(text);
            await Expect(Says("free")).ToHaveTextAsync(line);
            await Expect(Grade("free")).ToHaveCountAsync(grade == null ? 0 : 1);
            if (grade != null) await Expect(Grade("free")).ToHaveAttributeAsync("data-of", grade);
        }

        await Expect(Box("number")).ToHaveTextAsync("[]");
        Line.LetGo();
        await Expect(Box("number")).ToHaveTextAsync("[986540]");
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsTypedOnASlowLineIsAllThereThroughEveryRedraw(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
        await In("free").ClickAsync();
        await Page.Keyboard.TypeAsync("986540", new KeyboardTypeOptions { Delay = TwelveASecond });
        await Expect(Box("number")).ToHaveTextAsync("[986540]");
        await TicksAsync(3);
        await Expect(In("free")).ToHaveValueAsync("986,540");
        await Expect(Says("free")).ToHaveTextAsync("3,460 to SSS");

        await In("form").ClickAsync();
        await Page.Keyboard.TypeAsync("980", new KeyboardTypeOptions { Delay = TwelveASecond });
        await Expect(Save).ToHaveTextAsync("Replace 982,276 with 980,000");
        await Result.SelectOptionAsync("Broken");
        await Expect(Page.Locator("#form .piu-scorefield")).ToHaveAttributeAsync("data-broken", "");
        await TicksAsync(3);
        await Expect(In("form")).ToHaveValueAsync("980");
        await Expect(Says("form")).ToHaveTextAsync("980,000\u2060?Only \u2060980");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ADigitGoesWhereTheCursorIsAndDeletingACommaTakesTheDigitBesideIt(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await In("free").ClickAsync();
        await Page.Keyboard.TypeAsync("986540");
        for (var i = 0; i < 3; i++) await Page.Keyboard.PressAsync("ArrowLeft");

        await Page.Keyboard.PressAsync("Backspace");
        await Expect(In("free")).ToHaveValueAsync("985,40");
        await Page.Keyboard.TypeAsync("7");
        await Expect(In("free")).ToHaveValueAsync("987,540");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.PressAsync("Delete");
        await Expect(In("free")).ToHaveValueAsync("985,40");
        await Page.Keyboard.TypeAsync("6");
        await Expect(In("free")).ToHaveValueAsync("986,540");
        await Expect(Box("number")).ToHaveTextAsync("[986540]");
    }

    [Fact]
    public async Task DigitsAJapaneseKeyboardWritesInItsOwnWidthStayWhileTheyAreTypedAndAreTheNumberAfterwards()
    {
        await OpenAsync("LiveScores", Engine.Chrome);
        await In("free").ClickAsync();
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);

        foreach (var (typed, line) in new[] { ("\uff19", ""), ("\uff19\uff18", ""), ("\uff19\uff18\uff16", "986,000\u2060?Only \u2060986"), ("\uff19\uff18\uff16\uff15\uff14\uff10", "3,460 to SSS") })
        {
            await keyboard.SendAsync("Input.imeSetComposition", new Dictionary<string, object> { ["text"] = typed, ["selectionStart"] = typed.Length, ["selectionEnd"] = typed.Length });
            await Expect(In("free")).ToHaveValueAsync(typed);
            await Expect(Says("free")).ToHaveTextAsync(line);
        }

        await Expect(Box("number")).ToHaveTextAsync("[986540]");
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "\uff19\uff18\uff16\uff15\uff14\uff10" });
        await Expect(In("free")).ToHaveValueAsync("986,540");
        await Expect(Says("free")).ToHaveTextAsync("3,460 to SSS");
        await TicksAsync(2);
        await Expect(In("free")).ToHaveValueAsync("986,540");
        await Expect(Box("number")).ToHaveTextAsync("[986540]");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APastedNumberInAnyWidthIsTheNumber(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await In("free").ClickAsync();

        await Page.Keyboard.InsertTextAsync("\uff19\uff18\uff16\uff0c\uff15\uff14\uff10");

        await Expect(In("free")).ToHaveValueAsync("986,540");
        await Expect(Says("free")).ToHaveTextAsync("3,460 to SSS");
        await Expect(Box("number")).ToHaveTextAsync("[986540]");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeDigitsBecomeThousandsOrStayWhatTheyAreAsTheReaderPresses(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await In("free").ClickAsync();
        await Page.Keyboard.TypeAsync("986");
        await TicksAsync(2);
        await Expect(Box("number")).ToHaveTextAsync("[]");

        await Says("free").GetByText("986,000").ClickAsync();
        await Expect(In("free")).ToHaveValueAsync("986,000");
        await Expect(In("free")).ToBeFocusedAsync();
        await Expect(Box("number")).ToHaveTextAsync("[986000]");

        await In("free").FillAsync("986");
        await Expect(Box("number")).ToHaveTextAsync("[]");
        await Says("free").GetByText("Only").ClickAsync();
        await Expect(Box("number")).ToHaveTextAsync("[986]");
        await Expect(Says("free")).ToHaveTextAsync("499,014 to D");
        await Expect(In("free")).ToBeFocusedAsync();
        await TicksAsync(2);
        await Expect(In("free")).ToHaveValueAsync("986");
        await Expect(Says("free")).ToHaveTextAsync("499,014 to D");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EnterSavesOnceHoweverLongItIsHeldAndShiftAndEnterSaveItAsBroken(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await Result.SelectOptionAsync("Talented Game");
        await In("form").ClickAsync();
        await Page.Keyboard.TypeAsync("986540");
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.UpAsync("Enter");
        await Expect(Box("saved")).ToHaveTextAsync("986,540 Talented Game.");
        await Expect(Save).Not.ToHaveAttributeAsync("aria-busy", "true");

        await In("form").FillAsync("991000");
        await Page.Keyboard.PressAsync("Shift+Enter");
        await Expect(Box("saved")).ToHaveTextAsync("986,540 Talented Game. 991,000 Broken.");
        await Expect(Result).ToHaveValueAsync("Broken");
        await TicksAsync(2);
        await Expect(Box("saved")).ToHaveTextAsync("986,540 Talented Game. 991,000 Broken.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASaveThatIsRefusedBringsTheReaderToTheBoxAndSaysWhatIsMissing(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await Save.ClickAsync();
        await Expect(In("form")).ToBeFocusedAsync();
        await Expect(Says("form")).ToHaveTextAsync("Type a score first.");
        await Expect(In("form")).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(Page.Locator("#form .piu-scorefield > [role=status]")).ToHaveTextAsync("Type a score first.");

        await Page.Keyboard.TypeAsync("98612");
        await Expect(Says("form")).ToHaveTextAsync("");
        await Expect(In("form")).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Says("form")).ToHaveTextAsync("1 more digitOnly \u206098,612");
        await Page.Keyboard.TypeAsync("0");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("saved")).ToHaveTextAsync("986,120 passed.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatThePageFindsWrongIsSaidOnLeavingAndGoesOnceItIsRight(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await In("judged").ClickAsync();
        await Page.Keyboard.TypeAsync("871820");
        await Expect(Box("judgement")).ToHaveTextAsync("[871820]");
        await TicksAsync(2);
        await Expect(Says("judged")).ToHaveTextAsync("28,180 to A+");

        await In("free").ClickAsync();
        await Expect(Says("judged")).ToHaveTextAsync(Scores.TooLow);
        await In("judged").FillAsync("971820");
        await Expect(Box("judgement")).ToHaveTextAsync("[971820]");
        await Expect(Says("judged")).ToHaveTextAsync("3,180 to S+");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenItCouldNotBeSavedTheFormSaysSoAndKeepsWhatWasTyped(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await PressAsync("fail");
        await In("form").FillAsync("1000000");
        await Expect(Result).ToHaveValueAsync("Perfect Game");
        await Save.ClickAsync();
        await Expect(Page.Locator("#form").GetByRole(AriaRole.Alert)).ToHaveTextAsync(Scores.Failed);
        await Expect(In("form")).ToHaveValueAsync("1,000,000");
        await Expect(Result).ToHaveValueAsync("Perfect Game");

        await Save.ClickAsync();
        await Expect(Box("saved")).ToHaveTextAsync("1,000,000 Perfect Game.");
        await Expect(Page.Locator("#form").GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheEarlierScorePressedIsInTheFormWithTheCursorBehindIt(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await Page.Locator("#form [data-refill]").ClickAsync();
        await Expect(In("form")).ToHaveValueAsync("982,276");
        await Expect(Result).ToHaveValueAsync("Talented Game");
        await Expect(Says("form")).ToHaveTextAsync("The same as your score");
        await Expect(In("form")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("End");
        await Page.Keyboard.PressAsync("Backspace");
        await Page.Keyboard.TypeAsync("5");
        await Expect(Save).ToHaveTextAsync("Replace 982,276");
        await Expect(Page.Locator("#contest [data-refill]")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithTheLineDownOneCanStillTypeAndNothingIsSavedUntilTheReaderPressesAgain(Engine engine)
    {
        await OpenAsync("LiveScores", engine);
        await In("form").ClickAsync();
        await Page.Keyboard.TypeAsync("986");
        await Expect(Save).ToHaveTextAsync("Save 986,000");
        await LoseTheLineAsync();
        await Expect(Save).ToContainTextAsync("Waiting for the connection");

        await Page.Keyboard.TypeAsync("540");
        await Expect(Says("form")).ToHaveTextAsync("3,460 to SSS");
        await Page.Keyboard.PressAsync("Enter");

        await BringTheLineBackAsync();
        await Expect(Save).ToHaveTextAsync("Save score");
        await TicksAsync(3);
        await Expect(In("form")).ToHaveValueAsync("986,540");
        await Expect(Box("saved")).ToHaveTextAsync("");
        await Save.ClickAsync();
        await Expect(Box("saved")).ToHaveTextAsync("986,540 passed.");
    }

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
