using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Sections;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ScoreInPlaceTests : ComponentTestBase
{
    private const string LetGo = "";

    private static readonly ScoreEntry Mine = new(988_643, PhoenixPlate.MarvelousGame);

    private readonly List<ScoreEntry> _saved = [];

    public ScoreInPlaceTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task ATappedPlateIsAPassAndNothingTappedIsBroken(MixEnum mix)
    {
        var form = Draw(mix: mix);
        await TypeAsync(form, "986,540");
        await SaveAsync(form);
        await TapAsync(form, "Superb Game");
        await SaveAsync(form);
        await TapAsync(form, LetGo);
        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(986_540, ScoreResult.Broken), new ScoreEntry(986_540, PhoenixPlate.SuperbGame), new ScoreEntry(986_540, ScoreResult.Broken)], _saved);
        Assert.Equal((8, "No plate means broken."), (form.FindAll(".pick").Count, form.Find(".unsaid").TextContent));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task AMillionIsAPerfectGameByItselfAndNothingElseCanBeTapped()
    {
        var form = Draw();
        await TypeAsync(form, "1,000,000");
        Assert.Equal(("Perfect Game", 7), (Tapped(form), Off(form).Count));

        await TapAsync(form, LetGo);
        Assert.Equal(("Perfect Game", "1,000,000"), (Tapped(form), TextIn(form)));
        await SaveAsync(form);
        Assert.Equal([new ScoreEntry(1_000_000)], _saved);

        await TypeAsync(form, "999,999");
        Assert.Null(Tapped(form));
        Assert.Equal(["Perfect Game"], Off(form));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task WhenThePerfectGameLetsGoOnlyTheReadersOwnTapComesBack()
    {
        var form = Draw();
        await TapAsync(form, "Marvelous Game");
        await TypeAsync(form, "1,000,000");
        await TypeAsync(form, "999,999");
        Assert.Equal("Marvelous Game", Tapped(form));

        await TypeAsync(form, "");
        await TapAsync(form, "Perfect Game");
        Assert.Equal("1,000,000", TextIn(form));
        await TypeAsync(form, "100,000");
        Assert.Null(Tapped(form));
        await TypeAsync(form, "");
        Assert.Null(Tapped(form));
    }

    [Fact]
    public async Task APerfectGameTappedWithoutANumberBringsItAndTakesItAlong()
    {
        var form = Draw();
        await TapAsync(form, "Perfect Game");
        Assert.Equal(("1,000,000", true), (TextIn(form), form.Find("form").HasAttribute("data-by-plate")));

        await TapAsync(form, LetGo);

        Assert.Equal(("", null), (TextIn(form), Tapped(form)));
        await SaveAsync(form);
        Assert.Empty(_saved);
    }

    [Fact]
    public async Task OnRiseAPlainPassIsOneToTapAsWell()
    {
        var form = Draw(mix: MixEnum.Rise);
        Assert.Equal(["Passed, with a miss or more", "No Miss, no misses", "Full Combo, Greats at worst", "Perfect Game, Perfects only"], form.FindAll(".pick > input").Select(pick => pick.GetAttribute("aria-label")));
        Assert.Equal("Nothing tapped means broken.", form.Find(".unsaid").TextContent);
        await TypeAsync(form, "930,000");
        await SaveAsync(form);
        await TapAsync(form, "Passed");
        await SaveAsync(form);
        await TapAsync(form, "Superb Game");
        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(930_000, ScoreResult.Broken), new ScoreEntry(930_000), new ScoreEntry(930_000, PhoenixPlate.SuperbGame)], _saved);
    }

    [Fact]
    public async Task OnXxTheLetterIsTheScoreAndTheNumberMayBeMissing()
    {
        var form = Draw(mix: MixEnum.XX);
        Assert.Equal(["F", "D", "C", "B", "A", "S", "SS", "SSS"], form.FindAll(".pick > input").Select(pick => pick.GetAttribute("value")));
        Assert.Equal("Score, if you like", form.Find(".digits > input").GetAttribute("placeholder"));
        await TypeAsync(form, "12640500");
        await SaveAsync(form);
        Assert.Empty(_saved);

        await TapAsync(form, "S");
        await SaveAsync(form);
        await BreakAsync(form, true);
        await SaveAsync(form);
        await TypeAsync(form, "");
        await SaveAsync(form);
        await TapAsync(form, "SS");
        await SaveAsync(form);
        await TypeAsync(form, "200000001");
        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(XXLetterGrade.S, 12_640_500), new ScoreEntry(XXLetterGrade.S, 12_640_500, true), new ScoreEntry(XXLetterGrade.S, isBroken: true), new ScoreEntry(XXLetterGrade.SS)], _saved);
        Assert.Equal("A score is a number from 0 to 200,000,000.", Redrawn(form));
    }

    [Theory]
    [InlineData("984,576", "Talented Game", "4,067 under your score")]
    [InlineData("988,643", "Talented Game", "The same as your score")]
    [InlineData("991,204", "Talented Game", "9 Greats from SSS+")]
    [InlineData("994,800", "Talented Game", "1 Great from SSS+")]
    [InlineData("998,000", "Talented Game", "5 Greats from a Perfect Game")]
    [InlineData("1,000,000", null, "Every step Perfect")]
    [InlineData("991,204", null, "Replaces a pass")]
    public async Task TheLineUnderTheNumberSaysOneThingAboutIt(string typed, string? plate, string line)
    {
        var form = Draw(p => p.Add(f => f.Before, Mine).Add(f => f.GreatCosts, SampleRecords.AGreatCosts));
        if (plate != null) await TapAsync(form, plate);

        await TypeAsync(form, typed);

        Assert.Equal(line, Redrawn(form));
    }

    [Theory]
    [InlineData(398, 3_980, 10)]
    [InlineData(398, 3_981, 11)]
    [InlineData(398, 1, 1)]
    public async Task AGreatIsCountedWholeAlsoWhenItComesOutEven(double costs, int away, int greats)
    {
        var form = Draw(p => p.Add(f => f.GreatCosts, costs));
        await TapAsync(form, "Talented Game");
        await TypeAsync(form, $"{995_000 - away}");

        Assert.Equal(greats == 1 ? "1 Great from SSS+" : $"{greats} Greats from SSS+", Redrawn(form));
    }

    [Fact]
    public async Task ALetterThatBrokeSaysThatAPassGoesAlsoWithoutANumber()
    {
        var form = Draw(p => p.Add(f => f.Before, new ScoreEntry(XXLetterGrade.A, 12_640_500)), MixEnum.XX);
        await TapAsync(form, "A");
        await BreakAsync(form, true);
        Assert.Equal("Replaces a pass", Redrawn(form));

        await BreakAsync(form, false);
        Assert.Equal("", Redrawn(form));
        await TypeAsync(form, "12640000");
        Assert.Equal("500 under your score", Redrawn(form));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "988,643", "Marvelous Game", "Your score 988,643, change it")]
    [InlineData(MixEnum.Rise, "988,643", "Passed", "Your score 988,643, change it")]
    [InlineData(MixEnum.XX, "12,640,500", "A", null)]
    public async Task YourScorePressedStandsInTheFormAsItWasSaved(MixEnum mix, string number, string tapped, string? name)
    {
        var mine = mix switch { MixEnum.XX => new ScoreEntry(XXLetterGrade.A, 12_640_500), MixEnum.Rise => new ScoreEntry(988_643), _ => Mine };
        var form = Draw(p => p.Add(f => f.Before, mine), mix);
        Assert.Equal((LetGo, null), (TextIn(form), Tapped(form)));
        Assert.Equal(name, form.Find("button.piu-tail").GetAttribute("aria-label"));

        await form.Find("button.piu-tail").ClickAsync(new());

        Assert.Equal((number, tapped), (TextIn(form), Tapped(form)));
        await SaveAsync(form);
        Assert.Equal([mine], _saved);
    }

    [Fact]
    public void AnEarlierLetterIsReadWithItsNumber()
    {
        var tail = Draw(p => p.Add(f => f.Before, new ScoreEntry(XXLetterGrade.A, 12_640_500)), MixEnum.XX).Find("button.piu-tail");

        Assert.Equal(("Your score A 12,640,500, change it", "A"), (tail.TextContent, tail.QuerySelector("img")!.GetAttribute("alt")));
    }

    [Fact]
    public async Task ABrokenOneOrAPassWithoutAPlateComesBackWithNothingTapped()
    {
        var form = Draw(p => p.Add(f => f.Before, new ScoreEntry(948_310, ScoreResult.Broken)));
        Assert.Equal("Broken now at 948,310", form.Find(".piu-tail").TextContent);
        await TapAsync(form, "Fair Game");
        await form.Find("button.piu-tail").ClickAsync(new());
        Assert.Equal(("948,310", null), (TextIn(form), Tapped(form)));

        Assert.Null(Tapped(Draw(p => p.Add(f => f.Starts, new ScoreEntry(970_512)))));
        var withoutANumber = Draw(p => p.Add(f => f.Starts, new ScoreEntry((ScoreResult)PhoenixPlate.FairGame)));
        Assert.Equal((LetGo, "Fair Game"), (TextIn(withoutANumber), Tapped(withoutANumber)));
    }

    [Fact]
    public async Task ItOpensOnTheScoreItIsHandedAndAnotherChartBeginsAgain()
    {
        var form = Draw(p => p.Add(f => f.Starts, Mine));
        Assert.Equal(("988,643", "Marvelous Game"), (TextIn(form), Tapped(form)));
        await SaveAsync(form);

        form.SetParametersAndRender(p => p.Add(f => f.Chart, SampleCharts.Altale).Add(f => f.Starts, null));

        Assert.Equal(("", null), (TextIn(form), Tapped(form)));
        await SaveAsync(form);
        Assert.Equal([Mine], _saved);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 7)]
    [InlineData(MixEnum.Rise, 3)]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task ANumberItOffersCountsForWhatCanBeTappedAndForWhatIsSaved(MixEnum mix, int allButThePerfectGame)
    {
        var form = Draw(mix: mix);
        await TypeAsync(form, "999");
        Assert.Equal(["Perfect Game"], Off(form));
        await TapAsync(form, "Perfect Game");
        Assert.Null(Tapped(form));
        await SaveAsync(form);

        await TypeAsync(form, "1000");
        Assert.Equal(("Perfect Game", allButThePerfectGame), (Tapped(form), Off(form).Count));
        await SaveAsync(form);
        Assert.Equal([new ScoreEntry(999_000, ScoreResult.Broken), new ScoreEntry(1_000_000)], _saved);

        await TypeAsync(form, "");
        Assert.Null(Tapped(form));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-004")]
    public async Task APerfectGameThatWasTappedFirstLetsGoOfThreeDigitsUnderIt()
    {
        var form = Draw();
        await TypeAsync(form, "99");
        await TapAsync(form, "Perfect Game");
        Assert.Equal("Perfect Game", Tapped(form));

        await TypeAsync(form, "999");
        Assert.Null(Tapped(form));
        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(999_000, ScoreResult.Broken)], _saved);
    }

    [Fact]
    public async Task ThreeDigitsSayThatAPassGoesBesideWhatTheyOffer()
    {
        var form = Draw(p => p.Add(f => f.Before, Mine));
        await TypeAsync(form, "986");
        Assert.Equal("986,000?Replaces a passOnly 986", Redrawn(form));

        await TapAsync(form, "Superb Game");
        Assert.Equal("986,000?Only 986", Redrawn(form));
        await TypeAsync(form, "1000");
        Assert.Equal("1,000,000?Only 1,000", Redrawn(form));
    }

    [Fact]
    public async Task ThreeDigitsAreSavedAsThousands()
    {
        var form = Draw();
        await TypeAsync(form, "986");
        await TapAsync(form, "Fair Game");

        await SaveAsync(form);

        Assert.Equal([new ScoreEntry(986_000, PhoenixPlate.FairGame)], _saved);
        Assert.Equal("986,000", TextIn(form));
    }

    [Fact]
    public async Task WhileItSavesItIsNotSavedTwiceAndWhatWasTypedStaysWhenItFails()
    {
        var answer = new TaskCompletionSource();
        var form = Draw(saves: answer.Task);
        await TypeAsync(form, "994,289");
        await TapAsync(form, "Marvelous Game");

        var saving = SaveAsync(form);
        await SaveAsync(form);
        Assert.Single(_saved);
        Assert.Equal(["true", "true"], form.FindAll("form, [data-saves]").Select(part => part.GetAttribute("aria-busy")));

        answer.SetResult();
        await saving;
        form.SetParametersAndRender(p => p.Add(f => f.Error, "That didn’t save."));
        Assert.Equal(("That didn’t save.", "994,289", "Marvelous Game", false), (form.Find("[role=alert]").TextContent.Trim(), TextIn(form), Tapped(form), form.Find("[data-saves]").HasAttribute("aria-busy")));
    }

    [Fact]
    public void SaveStandsWhereThePageWantsIt()
    {
        var page = Render(builder =>
        {
            builder.OpenElement(0, "footer");
            builder.OpenComponent<SectionOutlet>(1);
            builder.AddComponentParameter(2, nameof(SectionOutlet.SectionName), "save");
            builder.CloseComponent();
            builder.CloseElement();
            builder.OpenComponent<ScoreInPlace>(3);
            builder.AddMultipleAttributes(4, new Dictionary<string, object> { ["Chart"] = SampleCharts.Odin, ["Mix"] = MixEnum.Phoenix2, ["SavesIn"] = "save", ["id"] = "record" });
            builder.CloseComponent();
        });

        Assert.Equal("record", page.Find("footer > [type=submit]").GetAttribute("form"));
        Assert.Single(page.FindAll("[type=submit]"));
    }

    private IRenderedComponent<ScoreInPlace> Draw(Action<ComponentParameterCollectionBuilder<ScoreInPlace>>? more = null, MixEnum mix = MixEnum.Phoenix2, Task? saves = null) => RenderComponent<ScoreInPlace>(p =>
    {
        p.Add(f => f.Chart, SampleCharts.Odin).Add(f => f.Mix, mix).Add(f => f.OnSave, EventCallback.Factory.Create<ScoreEntry>(this, entry =>
        {
            _saved.Add(entry);
            return saves ?? Task.CompletedTask;
        }));
        more?.Invoke(p);
    });

    private static Task TypeAsync(IRenderedFragment form, string text) => form.Find(".digits > input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task TapAsync(IRenderedFragment form, string plate) => form.Find(plate == LetGo ? ".set > [data-none]" : $".pick > [value=\"{plate}\"]").ChangeAsync(new ChangeEventArgs { Value = plate });

    private static Task BreakAsync(IRenderedFragment form, bool isBroken) => form.Find(".broke input").ChangeAsync(new ChangeEventArgs { Value = isBroken });

    private static Task SaveAsync(IRenderedFragment form) => form.Find("form").SubmitAsync();

    private static string? TextIn(IRenderedFragment form) => form.Find(".digits > input").GetAttribute("value");

    private static string? Tapped(IRenderedFragment form) => form.FindAll(".pick > [data-on]").SingleOrDefault()?.GetAttribute("value");

    private static IReadOnlyList<string?> Off(IRenderedFragment form) => form.FindAll(".pick > [disabled]").Select(pick => pick.GetAttribute("value")).ToArray();

    private static string Redrawn(IRenderedComponent<ScoreInPlace> form)
    {
        var costs = form.Instance.GreatCosts;
        foreach (var each in new[] { 1, costs }) form.SetParametersAndRender(p => p.Add(f => f.GreatCosts, each));
        return form.Find(".line").TextContent;
    }
}
