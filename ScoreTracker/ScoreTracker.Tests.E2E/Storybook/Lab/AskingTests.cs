using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class AskingTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Field => Box("line").Locator("input");

    private ILocator Cross => Box("line").Locator("[data-clear]");

    private ILocator Glass => Box("line").Locator(".piu-box > .piu-icon");

    private ILocator Typed => Box("typed");

    [Theory]
    [Trait("Verifies", "MIXKIT-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheNumberFollowsWhatIsTypedAndTheCrossAndEscapeEmptyTheFieldWithTheCaretStillInIt(Engine engine)
    {
        await OpenAsync("LiveAsking", engine);
        await Expect(Glass).ToBeVisibleAsync();
        await Expect(Cross).ToBeHiddenAsync();
        var glass = (await Glass.BoundingBoxAsync())!;
        var field = (await Field.BoundingBoxAsync())!;
        Assert.True(glass.X >= field.X + field.Width - 1, "the search icon isn't at the right of what's typed");

        await Field.ClickAsync();
        await TypeWhileItIsDrawnAgainAsync("odin");
        await Expect(Box("line").Locator(".count:visible")).ToContainTextAsync("1 song on NX to Fiesta 2 with");
        await Expect(Box("line").GetByRole(AriaRole.Status)).ToHaveTextAsync("1 song");
        await Expect(Field).ToHaveValueAsync("odin");
        await Expect(Glass).ToBeHiddenAsync();
        await Expect(Cross).ToBeVisibleAsync();

        await Cross.ClickAsync();
        await Expect(Field).ToHaveValueAsync("");
        await Expect(Field).ToBeFocusedAsync();
        await Expect(Cross).ToBeHiddenAsync();
        await Expect(Typed).ToContainTextAsync("odin | nothing");

        await Page.Keyboard.TypeAsync("see");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Field).ToHaveValueAsync("");
        await Expect(Field).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-011")]
    public async Task ItAsksSoonAfterTheLastLetterAndEnterLeavesTheField()
    {
        await OpenAsync("LiveAsking", Engine.Chrome);
        await StopTheClockAsync();

        await Field.PressSequentiallyAsync("odim");
        await UntilThePageHasHeardAsync();
        await Expect(Typed).ToHaveTextAsync("");
        await Page.Clock.RunForAsync(90);
        await Expect(Typed).ToHaveTextAsync("odim");
        await Box("line").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Odin" }).ClickAsync();
        await Expect(Field).ToHaveValueAsync("Odin");

        await Field.FocusAsync();
        await Page.Keyboard.PressAsync("End");
        await Page.Keyboard.TypeAsync(" x");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Field).Not.ToBeFocusedAsync();
        await Expect(Typed).ToHaveTextAsync("odim | Odin | Odin x");
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-011")]
    public async Task OnAPhoneALongNameOfAMixMakesRoomForTheField()
    {
        await OpenAsync("LiveAsking", Engine.Chrome, phone: true);

        await Expect(Box("line").Locator(".count:visible")).ToHaveTextAsync($"{SongsThereAre} songs with");
        Assert.True((await Field.BoundingBoxAsync())!.Width > 100);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-010")]
    public async Task AQuickFilterIsOnAtThePressAndOneThatWouldLeaveNothingTakesNone()
    {
        await OpenAsync("LiveAsking", Engine.Chrome);
        var (passed, nothing) = (Box("quick").GetByLabel("1,700 Passed"), Box("quick").GetByLabel("0 Nothing"));
        await Expect(nothing).ToBeDisabledAsync();
        Line.Hold();

        await passed.ClickAsync();
        await Expect(passed).ToBeCheckedAsync();
        await Expect(Box("on")).ToHaveTextAsync("none");
        Line.LetGo();
        await Expect(Box("on")).ToHaveTextAsync("Passed");

        await Box("quick").GetByLabel("3,300 Not passed").ClickAsync();
        await Expect(Box("on")).ToHaveTextAsync("Not passed");
        await Expect(passed).Not.ToBeCheckedAsync();
        await Page.Keyboard.PressAsync("Space");
        await Expect(Box("on")).ToHaveTextAsync("none");
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task FiveShareOneRowOnAPhoneInEveryLanguageWithEveryWordInSight(Engine engine)
    {
        await OpenAsync("QuickInNineLanguages", engine, phone: true);

        Assert.Empty(await WrongInTheRowsAsync());
    }

    [Theory]
    [Trait("Verifies", "MIXKIT-010")]
    [InlineData(669)]
    [InlineData(629)]
    public async Task BesideADesksSearchTheWordsStandBehindTheNumber(int row)
    {
        await OpenAsync("QuickInNineLanguages", Engine.Chrome);
        await Page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = $".piu-quicks{{width:{row}px}}" });

        Assert.Empty(await WrongInTheRowsAsync());
        Assert.True(await Page.EvaluateAsync<bool>("() => [...document.querySelectorAll('.piu-quick')].every(tile => tile.querySelector('b').getBoundingClientRect().right <= tile.querySelector('.says').getBoundingClientRect().left)"));
    }

    private async Task<string[]> WrongInTheRowsAsync()
    {
        await Expect(Page.Locator("[lang] .piu-quicks")).ToHaveCountAsync(9);
        return await Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('[lang] .piu-quicks')].flatMap(row => {
              const language = row.closest('[lang]').lang, tiles = [...row.querySelectorAll('.piu-quick')], tops = new Set(tiles.map(tile => tile.getBoundingClientRect().top)), found = [];
              if (tiles.length !== 5 || tops.size !== 1) found.push(`${language}: not one row`); if (tiles.at(-1).getBoundingClientRect().right > innerWidth - 8) found.push(`${language}: out of the window`);
              for (const tile of tiles) for (const part of tile.querySelectorAll('b, .says')) {
                const words = document.createRange(), room = tile.getBoundingClientRect(); words.selectNodeContents(part); const lines = [...words.getClientRects()];
                if (lines.some(({ left, right, top, bottom }) => left < room.left || right > room.right || top < room.top || bottom > room.bottom)) found.push(`${language}: “${part.textContent}” is cut`); if (new Set(lines.map(line => line.top)).size > 2) found.push(`${language}: “${part.textContent}” has more than two lines`);
              }
              return found;
            })
            """);
    }

    private static int SongsThereAre => ScoreTracker.Storybook.SampleSongs.All.Count;
}
