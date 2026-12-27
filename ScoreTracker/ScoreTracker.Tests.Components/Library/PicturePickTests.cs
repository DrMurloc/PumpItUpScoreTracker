using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PicturePickTests : ComponentTestBase
{
    private const string PerfectGame = "Perfect Game";

    private readonly List<string?> _heard = [];

    public PicturePickTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-017")]
    public void TheNameOfThePickedOneStandsBesideTheLabelWithWhatItTakes()
    {
        var plates = Plates("Marvelous Game");

        Assert.Equal("Marvelous Game, up to 5 misses", Said(plates));
        Assert.Equal(["Marvelous Game, up to 5 misses"], plates.FindAll("input[data-on]").Select(input => input.GetAttribute("aria-label")));
        Assert.Equal("", Said(Plates(null)));
    }

    [Fact]
    public void APlateSaysWhatItTakes()
    {
        Assert.Equal([
            "Rough Game, over 20 misses", "Fair Game, up to 20 misses", "Talented Game, up to 10 misses", "Marvelous Game, up to 5 misses", "Superb Game, no misses", "Extreme Game, no bads or misses",
            "Ultimate Game, Greats at worst", "Perfect Game, Perfects only"
        ], NamesIn(Plates(null)));
    }

    [Theory]
    [InlineData(ArtKind.Grade, MixEnum.XX, "F D C B A S SS SSS")]
    [InlineData(ArtKind.Grade, MixEnum.Phoenix2, "F D C B A A+ AA AA+ AAA AAA+ S S+ SS SS+ SSS SSS+")]
    [InlineData(ArtKind.Grade, MixEnum.Rise, "F D C B A AA S SS SSS")]
    public void EachMixHasItsOwnGradesLowestToBest(ArtKind art, MixEnum mix, string names)
    {
        Assert.Equal(names.Split(' '), NamesIn(Draw(p => p.Add(a => a.Art, art).Add(a => a.Mix, mix))));
    }

    [Fact]
    public async Task APlateIsToldByTheSameNameInEveryMixAlsoWhereItIsPrintedDifferently()
    {
        var awards = Draw(p => p.Add(a => a.Art, ArtKind.Plate).Add(a => a.Mix, MixEnum.Rise).Add(a => a.Value, "Superb Game"));
        Assert.Equal("No Miss, no misses", Said(awards));

        await awards.FindAll(".pick > input")[1].ChangeAsync(new ChangeEventArgs { Value = "Ultimate Game" });

        Assert.Equal([PhoenixPlate.UltimateGame], _heard.Select(PhoenixPlateHelperMethods.TryParse));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-017")]
    public void AMixWithoutPlatesShowsNoSetOfPlates()
    {
        Assert.Equal("", Draw(p => p.Add(a => a.Art, ArtKind.Plate).Add(a => a.Mix, MixEnum.XX)).Markup.Trim());
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-017")]
    public void OneThatCanNoLongerBeTheAnswerIsLetGoAndGrey()
    {
        var score = 1_000_000;
        var plates = Plates(PerfectGame, p => p.Add(a => a.IsOff, plate => plate == PerfectGame != (score == 1_000_000)));
        Assert.Equal((PerfectGame, 0), (Picked(plates), _heard.Count));

        score = 990_000;
        plates.SetParametersAndRender(p => p.Add(a => a.Value, PerfectGame));

        Assert.Equal((null, ""), (Picked(plates), Said(plates)));
        Assert.Equal([null], _heard);
        Assert.Equal([PerfectGame], plates.FindAll(".pick > input[disabled]").Select(input => input.GetAttribute("value")));

        plates.SetParametersAndRender(p => p.Add(a => a.Value, PerfectGame));
        Assert.Single(_heard);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-017")]
    public async Task LettingGoTellsThePageThatNoneIsPicked()
    {
        var plates = Plates("Marvelous Game");

        await plates.Find("input[data-none]").ChangeAsync(new ChangeEventArgs { Value = "" });

        Assert.Equal([null], _heard);
    }

    [Fact]
    public void ASetOfYourOwnHasTheNamesUnderItsPicturesAndItsMarksOnThem()
    {
        var avatars = Draw(p => p.Add(a => a.Items, [new("a", "Arca") { Picture = "/arca.png", Mark = "Now" }, new("b", "Azura") { Picture = "/azura.png", Second = "/azura-2.png" }]).Add(a => a.Value, "a"));

        Assert.Equal(["Arca, Now", "Azura, 2"], NamesIn(avatars));
        Assert.Equal(["Arca", "Azura"], avatars.FindAll(".pick > .name").Select(name => name.TextContent));
        Assert.Equal(["/arca.png", "/azura.png"], avatars.FindAll(".pick > img").Select(picture => picture.GetAttribute("src")));
        Assert.Equal(["Now", "2"], avatars.FindAll(".pick > .mark").Select(mark => mark.TextContent));
        Assert.False(avatars.Find(".set").HasAttribute("tabindex"));
    }

    [Fact]
    public void ALongSetScrollsAndTheKeyboardGetsIntoIt()
    {
        var many = Draw(p => p.Add(a => a.Items, Enumerable.Range(1, 13).Select(at => new PictureChoice($"{at}", $"Avatar {at}") { Picture = "/a.png" }).ToArray()));

        Assert.True(many.Find(".piu-picks").HasAttribute("data-scrolls"));
        Assert.Equal(("0", "Every picture"), (many.Find(".set").GetAttribute("tabindex"), many.Find(".set").GetAttribute("aria-label")));
    }

    [Fact]
    public void AGroupStandsUnderItsNameAndTheRestUnderALine()
    {
        var sets = Draw(p => p.Add(a => a.Items, [new("a", "Classic") { Group = "Peer standing", Drawn = Html("<i>#1</i>") }, new("b", "Podium") { Group = "Peer standing", Drawn = Html("<i>#1</i>") }, new("c", "No color") { Drawn = Html("<i>#1</i>") }]));

        Assert.Equal(["P Peer standing", "LABEL #1Classic", "LABEL #1Podium", "HR ", "LABEL #1No color"], sets.FindAll(".set > :not(input)").Select(each => $"{each.TagName} {each.TextContent}"));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void WhyItIsOffStandsBesideTheLabelAndDescribesTheSet()
    {
        var plates = Plates(null, p => p.Add(a => a.Disabled, true).Add(a => a.Why, "Type a score first"));

        Assert.Equal("Type a score first", Said(plates));
        Assert.Equal("Type a score first", plates.Find($"#{plates.Find("[role=radiogroup]").GetAttribute("aria-describedby")}").TextContent.Trim());
        Assert.Equal(8, plates.FindAll(".pick > input[disabled]").Count);
    }

    [Fact]
    public void ASetOfPlatesWithoutItsMixSaysWhatIsMissing()
    {
        Assert.Contains("needs its mix", Assert.Throws<InvalidOperationException>(() => Draw(p => p.Add(a => a.Art, ArtKind.Plate))).Message);
        Assert.Contains("plates, grades or Items", Assert.Throws<InvalidOperationException>(() => Draw()).Message);
    }

    private static RenderFragment Html(string html) => builder => builder.AddMarkupContent(0, html);

    private static string Said(IRenderedFragment set) => string.Concat(set.FindAll(".said, .said > :not([hidden])").Select(part => part.Children.Length == 0 ? part.TextContent : "")).Trim();

    private static string? Picked(IRenderedFragment set) => set.FindAll("input[data-on]").Select(input => input.GetAttribute("value")).SingleOrDefault();

    private static IEnumerable<string?> NamesIn(IRenderedFragment set) => set.FindAll(".pick > input").Select(input => input.GetAttribute("aria-label"));

    private IRenderedComponent<PicturePick> Plates(string? value, Action<ComponentParameterCollectionBuilder<PicturePick>>? more = null) => Draw(p =>
    {
        p.Add(a => a.Art, ArtKind.Plate).Add(a => a.Mix, MixEnum.Phoenix2).Add(a => a.Value, value);
        more?.Invoke(p);
    });

    private IRenderedComponent<PicturePick> Draw(Action<ComponentParameterCollectionBuilder<PicturePick>>? settings = null) => RenderComponent<PicturePick>(p =>
    {
        p.Add(a => a.Label, "Plate").Add(a => a.ValueChanged, EventCallback.Factory.Create<string?>(this, _heard.Add));
        settings?.Invoke(p);
    });
}
