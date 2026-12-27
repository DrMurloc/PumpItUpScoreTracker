using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ScoreFormTests : ComponentTestBase
{
    private readonly List<ScoreEntry> _saved = [];

    public ScoreFormTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-013")]
    public async Task BrokenTakesThePlatesPlaceInTheBoxAndInWhatThePageGets()
    {
        var form = Draw();
        await TypeAsync(form, "945,672");
        await PickAsync(form, "Marvelous Game");
        Assert.Equal("Marvelous Game", Picked(form));

        await PickAsync(form, "Broken");
        Assert.Equal("Broken", Picked(form));
        Assert.Empty(form.FindAll(".pics > :not([hidden])"));
        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(945_672, ScoreResult.Broken)], _saved);
        Assert.Null(_saved[0].Result.Plate);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-013")]
    public async Task MoreThanThereIsIsNotSavedAndTheBoxSaysWhatTheMostIs()
    {
        var form = Draw();
        await TypeAsync(form, "1,000,001");

        await SaveAsync(form);

        Assert.Empty(_saved);
        Assert.Equal("A score is a number from 0 to 1,000,000.", LineOf(form));
        Assert.Equal("true", form.Find(".digits > input").GetAttribute("aria-invalid"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-013")]
    [InlineData("", "Type a score first.")]
    [InlineData("986,12", "1 more digitOnly \u206098,612")]
    public async Task SaveSaysWhatIsMissingUntilTheReaderTypesOn(string typed, string line)
    {
        var form = Draw();
        await TypeAsync(form, typed);

        await SaveAsync(form);
        Assert.Empty(_saved);
        Assert.Equal(line, LineOf(form));

        await TypeAsync(form, "986,120");
        Assert.False(form.Find(".piu-scorefield").HasAttribute("data-refused"));
        await SaveAsync(form);
        Assert.Equal([new ScoreEntry(986_120)], _saved);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-013")]
    public async Task LeftAloneAScoreIsAPassWithoutAPlate()
    {
        var form = Draw();
        await TypeAsync(form, "986,540");
        await SaveAsync(form);
        await PickAsync(form, "Fair Game");
        await PickAsync(form, "");
        await SaveAsync(form);

        Assert.All(_saved, entry => Assert.Equal((986_540, default(ScoreResult)), (entry.Number, entry.Result)));
        Assert.Equal((2, "Plate or Broken"), (_saved.Count, form.Find("option.none").TextContent));
    }

    [Fact]
    public async Task DigitsAJapaneseKeyboardWritesInItsOwnWidthAreANumberToo()
    {
        var form = Draw();
        await TypeAsync(form, "\uff19\uff18\uff16");
        Assert.Equal("Save 986,000", ButtonOf(form));
        await TypeAsync(form, "\uff19\uff18\uff16\uff15\uff14\uff10");

        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(986_540)], _saved);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Broken|Rough Game, over 20 misses|Fair Game, up to 20 misses|Talented Game, up to 10 misses|Marvelous Game, up to 5 misses|Superb Game, no misses|Extreme Game, no bads or misses|Ultimate Game, Greats at worst|Perfect Game, Perfects \u2060only")]
    [InlineData(MixEnum.Rise, "Broken|No Miss, no misses|Full Combo, Greats at worst|Perfect Game, Perfects \u2060only")]
    public void TheBoxHoldsBrokenAndThenThePlatesOfTheMix(MixEnum mix, string rows)
    {
        var form = Draw(mix: mix);

        Assert.Equal(rows.Split('|'), form.FindAll("option:not(.none)").Select(row => row.GetAttribute("data-words") ?? row.TextContent));
    }

    [Fact]
    public async Task AMillionIsAPerfectGameAndNothingLessCanBeOne()
    {
        var form = Draw();
        await PickAsync(form, "Marvelous Game");
        await TypeAsync(form, "1,000,000");
        Assert.Equal(("Perfect Game", 7), (Picked(form), form.FindAll("option[disabled]").Count));
        await SaveAsync(form);

        await TypeAsync(form, "999,999");
        Assert.Equal(("Marvelous Game", "Perfect Game"), (Picked(form), form.Find("option[disabled]").GetAttribute("value")));
        Assert.Single(form.FindAll("option[disabled]"));
        await SaveAsync(form);

        await PickAsync(form, "Broken");
        await TypeAsync(form, "1,000,000");
        Assert.Equal("Broken", Picked(form));
        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(1_000_000), new ScoreEntry(999_999, PhoenixPlate.MarvelousGame), new ScoreEntry(1_000_000, ScoreResult.Broken)], _saved);
        Assert.Equal(PhoenixPlate.PerfectGame, _saved[0].Result.Plate);
    }

    [Fact]
    public async Task APerfectGameBringsItsNumberAndAnotherAnswerTakesItBack()
    {
        var form = Draw();
        await PickAsync(form, "Perfect Game");
        Assert.Equal("1,000,000", TextIn(form));

        await PickAsync(form, "Superb Game");
        Assert.Equal(("", "Superb Game"), (TextIn(form), Picked(form)));

        await TypeAsync(form, "992,458");
        await PickAsync(form, "Broken");
        Assert.Equal("992,458", TextIn(form));
    }

    [Fact]
    public async Task ThreeDigitsAreSavedAsTheNumberTheButtonNames()
    {
        var form = Draw();
        await TypeAsync(form, "986");
        Assert.Equal("Save 986,000", ButtonOf(form));

        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(986_000)], _saved);
        Assert.Equal(("986,000", "Save score"), (TextIn(form), ButtonOf(form)));
    }

    [Theory]
    [InlineData(989_455, false, ScoreKeep.Typed, "984,576", false, "Replace 989,455", "4,879 under your score")]
    [InlineData(989_455, false, ScoreKeep.Typed, "984", false, "Replace 989,455 with 984,000", null)]
    [InlineData(989_455, false, ScoreKeep.Typed, "989,455", false, "Save score", "The same as your score")]
    [InlineData(989_455, false, ScoreKeep.Typed, "992,000", false, "Save score", "3,000 to SSS+ (next grade)")]
    [InlineData(945_672, false, ScoreKeep.Typed, "971,820", true, "Replace 945,672", "This replaces a pass")]
    [InlineData(945_672, true, ScoreKeep.Typed, "871,820", false, "Save score", "28,180 to A+ (next grade)")]
    [InlineData(945_672, true, ScoreKeep.Typed, "871,820", true, "Replace 945,672", "")]
    [InlineData(945_672, true, ScoreKeep.Typed, "946,000", true, "Save score", "")]
    [InlineData(982_276, false, ScoreKeep.Higher, "976,358", false, "Save score", "5,918 under your score, which stays")]
    [InlineData(982_276, false, ScoreKeep.Higher, "976,358", true, "Save score", "5,918 under your score, which stays")]
    [InlineData(982_276, false, ScoreKeep.Higher, "982,276", false, "Save score", "The same as your score")]
    [InlineData(982_276, false, ScoreKeep.Higher, "986,540", false, "Save score", "3,460 to SSS (next grade)")]
    [InlineData(982_276, false, ScoreKeep.Higher, "986,540", true, "Save score", "This replaces a pass")]
    [InlineData(982_276, false, ScoreKeep.Lower, "983,276", false, "Save score", "1,000 over your score, which stays")]
    [InlineData(982_276, false, ScoreKeep.Lower, "976,358", false, "Save score", "5,918 under your score")]
    [InlineData(982_276, false, ScoreKeep.Lower, "976,358", true, "Save score", "This replaces a pass")]
    [InlineData(945_672, true, ScoreKeep.Higher, "986,540", true, "Save score", "")]
    [InlineData(982_276, false, ScoreKeep.Higher, "986,540", true, "Save score", "", true)]
    [InlineData(982_276, false, ScoreKeep.Higher, "976,358", true, "Save score", "5,918 under your score, which stays", true)]
    public async Task TheButtonNamesTheScoreThatGoesAndTheLineTheOneThatStays(int before, bool wasBroken, ScoreKeep keep, string typed, bool isBroken, string button, string? line, bool keepsThePass = false)
    {
        var form = Draw(p => p.Add(f => f.Before, new ScoreEntry(before, wasBroken ? ScoreResult.Broken : default)).Add(f => f.Keep, keep).Add(f => f.KeepsThePass, keepsThePass));
        await TypeAsync(form, typed);
        if (isBroken) await PickAsync(form, "Broken");
        Assert.Equal(button, ButtonOf(form));

        if (line == null) return;
        form.SetParametersAndRender(p => p.Add(f => f.Before, null));
        form.SetParametersAndRender(p => p.Add(f => f.Before, new ScoreEntry(before, wasBroken ? ScoreResult.Broken : default)));
        Assert.Equal(line, LineOf(form));
    }

    [Fact]
    public async Task TheEarlierScorePressedStandsInTheFormWithItsResult()
    {
        var form = Draw(p => p.Add(f => f.Before, new ScoreEntry(954_255, PhoenixPlate.FairGame)));
        Assert.Equal(("Your score 954,255", "Your score 954,255, change it"), (form.Find(".piu-tail").TextContent, form.Find(".piu-tail").GetAttribute("aria-label")));

        await form.Find("button.piu-tail").ClickAsync(new());
        Assert.Equal(("954,255", "Fair Game", "The same as your score"), (TextIn(form), Picked(form), LineOf(form)));
        await PickAsync(form, "Talented Game");
        await SaveAsync(form);
        Assert.Equal([new ScoreEntry(954_255, PhoenixPlate.TalentedGame)], _saved);

        form.SetParametersAndRender(p => p.Add(f => f.Before, new ScoreEntry(871_820, ScoreResult.Broken)));
        Assert.Equal("Broken now at 871,820", form.Find(".piu-tail").TextContent);
        await form.Find("button.piu-tail").ClickAsync(new());
        Assert.Equal(("871,820", "Broken"), (TextIn(form), Picked(form)));

        form.SetParametersAndRender(p => p.Add(f => f.Keep, ScoreKeep.Higher));
        Assert.Empty(form.FindAll("button.piu-tail"));
    }

    [Fact]
    public async Task WhileItSavesNothingIsChangedOrSavedTwiceAndWhatWasTypedStaysWhenItFails()
    {
        var answer = new TaskCompletionSource();
        var form = Draw(saves: answer.Task);
        await TypeAsync(form, "994,289");
        await PickAsync(form, "Marvelous Game");

        var saving = SaveAsync(form);
        await SaveAsync(form);
        Assert.Single(_saved);
        Assert.Equal((true, true, "true"), (form.Find(".digits > input").HasAttribute("readonly"), form.Find("select").HasAttribute("disabled"), form.Find("[type=submit]").GetAttribute("aria-busy")));

        answer.SetResult();
        await saving;
        form.SetParametersAndRender(p => p.Add(f => f.Error, "The board didn’t answer."));
        Assert.Equal(("The board didn’t answer.", "994,289", "Marvelous Game"), (form.Find("[role=alert]").TextContent.Trim(), TextIn(form), Picked(form)));
        Assert.Equal((false, false), (form.Find(".digits > input").HasAttribute("readonly"), form.Find("[type=submit]").HasAttribute("aria-busy")));
    }

    [Fact]
    public async Task ThePageCanSayThatItIsBusyAndWhatTheButtonSays()
    {
        var form = Draw(p => p.Add(f => f.Busy, true).Add(f => f.SaveWords, "Record").Add(f => f.ChildContent, "<p>A row of the page</p>"));
        await TypeAsync(form, "986,540");

        await SaveAsync(form);

        Assert.Empty(_saved);
        Assert.Equal(("Record", "A row of the page"), (ButtonOf(form), form.Find("form").FirstElementChild!.TextContent));
    }

    [Fact]
    public async Task AnotherChartGetsAnEmptyForm()
    {
        var form = Draw();
        await TypeAsync(form, "986,540");
        await PickAsync(form, "Broken");

        form.SetParametersAndRender(p => p.Add(f => f.Chart, SampleCharts.Altale));

        Assert.Equal(("", "", "Save score"), (TextIn(form), Picked(form), ButtonOf(form)));
        await SaveAsync(form);
        Assert.Empty(_saved);
    }

    private IRenderedComponent<ScoreForm> Draw(Action<ComponentParameterCollectionBuilder<ScoreForm>>? more = null, MixEnum mix = MixEnum.Phoenix2, Task? saves = null) => RenderComponent<ScoreForm>(p =>
    {
        p.Add(f => f.Chart, SampleCharts.Odin).Add(f => f.Mix, mix).Add(f => f.OnSave, EventCallback.Factory.Create<ScoreEntry>(this, entry =>
        {
            _saved.Add(entry);
            return saves ?? Task.CompletedTask;
        }));
        more?.Invoke(p);
    });

    private static Task TypeAsync(IRenderedFragment form, string text) => form.Find(".digits > input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task PickAsync(IRenderedFragment form, string row) => form.Find("select").ChangeAsync(new ChangeEventArgs { Value = row });

    private static Task SaveAsync(IRenderedFragment form) => form.Find("form").SubmitAsync();

    private static string? TextIn(IRenderedFragment form) => form.Find(".digits > input").GetAttribute("value");

    private static string? Picked(IRenderedFragment form) => form.Find("option[data-on]").GetAttribute("value");

    private static string LineOf(IRenderedFragment form) => form.Find(".line").TextContent;

    private static string ButtonOf(IRenderedFragment form) => form.Find("[type=submit] > .label").TextContent;
}
