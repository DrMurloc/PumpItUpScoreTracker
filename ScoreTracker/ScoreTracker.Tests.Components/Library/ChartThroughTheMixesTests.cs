using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Storybook;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartThroughTheMixesTests : ComponentTestBase
{
    private static readonly ChartItem Slam = SampleTrails.SlamS18.In(Phoenix2);

    private static readonly ChartItem Extravaganza = SampleTrails.ExtravaganzaS11.In(Phoenix2) with { NamesItsMix = true };

    public ChartThroughTheMixesTests()
    {
        this.RenderStatic();
    }

    [Theory]
    [InlineData("Novasonic|Steps by ANDAMIRO|BPM 131.99", "Novasonic", "ANDAMIRO", "131.99")]
    [InlineData("TAG underground overlay|Steps by EXC|BPM 120 to 300", "TAG underground overlay", "EXC", "120 ~ 300")]
    [InlineData("BPM 222.22", "Unknown", null, "222.215")]
    [InlineData("BanYa", "BanYa", null, null)]
    [InlineData("", "Unknown", "Unknown", null)]
    public void WhereACardIsAskedToItSaysWhoMadeTheSongAndTheStepsAndHowFastItIsAndLeavesOutWhatNobodyKnows(string says, string artist, string? steps, string? bpm)
    {
        var item = Made(artist, steps, bpm);

        Assert.Equal(says, string.Join("|", Card(item with { ShowCredits = true }).FindAll(".credits > *").Select(Said)));
        Assert.Empty(Card(item).FindAll(".credits"));
    }

    [Theory]
    [InlineData("136", "BPM 136")]
    [InlineData(null, "BPM unknown")]
    public void InAListSortedByItTheBpmIsLitAndSaysWhenNobodyKnowsIt(string? bpm, string says)
    {
        var speed = Card(Made("Novasonic", null, bpm) with { ShowCredits = true, IsSortedByBpm = true }).Find(".bpm");

        Assert.Equal((says, true), (speed.TextContent, speed.HasAttribute("data-lit")));
        Assert.DoesNotContain("data-lit", Card(Made("Novasonic", null, "136") with { ShowCredits = true }).Find(".bpm").OuterHtml, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-006")]
    public void ACardSaysByItsShortNameWhichMixAChartIsFrom()
    {
        Assert.Equal("From Premiere 2", Card(Slam with { Trail = null, Debut = Premiere2 }).Find(".corner").TextContent);
        Assert.Equal("New", Card(Slam with { Trail = null, Debut = Phoenix2 }).Find(".corner").TextContent);
        Assert.Equal("From Premiere 2", Row(Slam with { Trail = null, Debut = Premiere2 }).Find(".of").TextContent);
        Assert.EndsWith(", From Premiere 2", Tile(Slam with { Trail = null, Debut = Premiere2 }).Find(".piu-hide").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-001")]
    public void CardTileAndRowDrawTheSameLineAndOnACardItLeadsToTheSong()
    {
        var (card, tile, row) = (Card(Slam with { SongHref = "/Songs/slam" }), Tile(Slam), Row(Slam));
        var words = card.Find(".piu-trail > .piu-hide").TextContent;

        Assert.Equal("/Songs/slam", card.Find("a.piu-trail").GetAttribute("href"));
        Assert.StartsWith("Slam: First on Extra as Single 4. ", words);
        Assert.Equal(words, row.Find(".piu-trail > .piu-hide").TextContent);
        Assert.EndsWith(words["Slam: ".Length..^". Open the song".Length], tile.Find(".piu-hide").TextContent);
        Assert.Equal(5, card.FindAll(".piu-trail .lit, .piu-trail .dim").Count);
        Assert.Equal((5, 0), (tile.FindAll(".piu-trail .lit, .piu-trail .dim").Count, tile.FindAll(".piu-trail text").Count));
    }

    [Fact]
    public void WithTheLineItsButtonsAreOnThePictureAndItsNoteIsBesideTheScore()
    {
        var card = RenderComponent<ChartCard>(p => p.Add(c => c.Item, Slam with { Note = "23 mixes" }).Add(c => c.OnToDo, EventCallback.Factory.Create<bool>(this, _ => { })).Add(c => c.Actions, "<button class=\"record\"></button>"));

        Assert.Empty(card.FindAll(".foot"));
        Assert.Equal(["record", "piu-iconbtn piu-todo"], card.FindAll(".cover > .acts > button").Select(button => button.ClassName));
        Assert.Equal("23 mixes", card.Find(".line > .note").TextContent);
    }

    [Fact]
    public void WithItsCreditsACardKeepsItsBadgesAtTheFootBesideItsButtonsAndACardOfADrawHasThemAbove()
    {
        IRenderedComponent<ChartCard> WithButtons(bool credits) => RenderComponent<ChartCard>(p => p.Add(c => c.Item, Slam with { Trail = null, Debut = Extra, ShowCredits = credits, Skills = [new("Runs", SkillKind.StaminaAndRuns)] })
            .Add(c => c.OnToDo, EventCallback.Factory.Create<bool>(this, _ => { })).Add(c => c.Actions, "<button class=\"record\"></button>"));

        Assert.Equal(["start skills", "record", "piu-iconbtn piu-todo"], WithButtons(true).FindAll(".foot > *").Select(part => part.ClassName));
        Assert.Empty(WithButtons(true).FindAll(".more"));
        Assert.Equal(["record", "piu-iconbtn piu-todo"], WithButtons(false).FindAll(".foot > *").Select(part => part.ClassName));
        Assert.Single(WithButtons(false).FindAll(".more > .skills"));
    }

    [Fact]
    public void WithItsCreditsACardsNoteIsBesideTheScoreAndARowSaysItBeforeTheNames()
    {
        var item = Made("Novasonic", "ANDAMIRO", "136") with { ShowCredits = true, Note = "NPS 7.3", Skills = [new("Runs", SkillKind.StaminaAndRuns)] };

        Assert.Equal("NPS 7.3", Card(item).Find(".line > .note").TextContent);
        Assert.Equal(["start skills"], Card(item).FindAll(".foot > *").Select(part => part.ClassName));
        Assert.Equal("NPS 7.3 · Novasonic · ANDAMIRO", Row(item).Find(".who > .note").TextContent);
        Assert.Equal("ANDAMIRO", Row(Made("Unknown", "ANDAMIRO", null) with { ShowCredits = true }).Find(".who > .note").TextContent);
        Assert.Empty(Row(Made("Unknown", null, null) with { ShowCredits = true }).FindAll(".who > .note"));
    }

    [Theory]
    [InlineData("Paradoxx", SongType.Remix, "Paradoxx Remix")]
    [InlineData("Baroque Virus - FULL SONG -", SongType.FullSong, "Baroque Virus Full Song")]
    [InlineData("Remix", SongType.Remix, "Remix Remix")]
    [InlineData("Good Night", SongType.Arcade, "Good Night")]
    public void WhereItSaysWhichMixAChartIsFromItSaysTheCutBehindTheSongsName(string song, SongType cut, string says)
    {
        var made = Made("Novasonic", null, null);
        var item = made with { Debut = Premiere2, Chart = made.Chart with { Song = made.Chart.Song with { Name = song, Type = cut } } };

        Assert.StartsWith($"{says},", Card(item).Find(".name").TextContent, StringComparison.Ordinal);
        Assert.StartsWith($"{says},", Row(item).Find(".name").TextContent, StringComparison.Ordinal);
        Assert.StartsWith($"{says},", Tile(item).Find(".piu-hide").TextContent, StringComparison.Ordinal);
        Assert.StartsWith($"{song},", Card(item with { Debut = null }).Find(".name").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void WhereItSaysWhichMixAChartIsFromAScoreHasItsGradesColorAndABrokenOneNone()
    {
        string? InkOf(ScoreEntry score) => Card(Slam with { Trail = null, Debut = Extra, Score = score }).Find(".piu-score").GetAttribute("style");

        Assert.Equal($"--score:{ThemeScales.GradeColor(PhoenixLetterGrade.SPlus)}", InkOf(new ScoreEntry(978_204)));
        Assert.Null(InkOf(new ScoreEntry(978_204, ScoreResult.Broken)));
    }

    [Fact]
    public void AChartWithoutAScoreHereSaysYourNewestFromAnotherMixAndNamesTheMixItIsReadOn()
    {
        var (card, row) = (Card(Extravaganza), Row(Extravaganza));
        var broken = Card(Slam with { Score = null, Mix = XX, Trail = [new TrailStop(Phoenix, 18) { Best = new ScoreEntry(861_904, ScoreResult.Broken) }, new TrailStop(XX, 18)] });

        Assert.Equal("Not played", card.Find(".line > .none").TextContent);
        Assert.Equal("Exceed 2", card.Find(".elsewhere > small").TextContent);
        Assert.Equal("SS", card.Find(".elsewhere img").GetAttribute("alt"));
        Assert.Equal("Phoenix861,904, Broken", broken.Find(".elsewhere[data-broken]").TextContent);
        Assert.Equal(["Phoenix 2", "Phoenix 2"], new[] { card.Find(".cover > .of"), row.Find(".of") }.Select(name => name.TextContent));
        Assert.Empty(row.FindAll(".none"));
        Assert.Empty(Card(Slam).FindAll(".elsewhere, .of"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    public void OnACardALevelFromBeforeExceedWithoutANameIsALabelWithItsType()
    {
        var item = SampleTrails.SlamS18.In(Premiere);

        Assert.Equal("Single9", Card(item).Find(".cover > .piu-bubble[data-slot=neutral]").TextContent);
        Assert.Equal("Crazy9", Card(SampleTrails.SlamS18.In(Prex3)).Find(".cover > .piu-bubble[data-slot=crazy]").TextContent);
        Assert.NotEmpty(Card(item with { Trail = null }).FindAll(".cover > img.piu-bubble"));
    }

    [Fact]
    public void AListOfRowsHasAColumnForTheLineWithAHeadOverIt()
    {
        IRenderedComponent<ChartList> In(params ChartItem[] items) => RenderComponent<ChartList>(p => p.Add(l => l.Items, items).Add(l => l.Density, UiDensity.Table).Add(l => l.Empty, "No charts").Add(l => l.Sort, new SortBy("Chart", Down: false)));

        Assert.Contains("[trail] 13.25rem [of] 6.5rem [score]", In(Slam, Extravaganza).Find(".piu-chartlist").GetAttribute("style"), StringComparison.Ordinal);
        Assert.Equal("Through the mixes", In(Slam, Extravaganza).Find(".heads > .trail").TextContent);
        Assert.DoesNotContain("[trail]", In(Slam with { Trail = null }).Find(".piu-chartlist").GetAttribute("style"), StringComparison.Ordinal);
    }

    private static string Said(AngleSharp.Dom.IElement part) => part.QuerySelector(".piu-hide")?.TextContent ?? part.TextContent;

    private static ChartItem Made(string artist, string? steps, string? bpm) => new(SampleCharts.Odin with { StepArtist = steps, Song = SampleCharts.Odin.Song with { Artist = artist, Bpm = bpm == null ? (Bpm?)null : (Bpm)bpm } }, Phoenix2);

    private IRenderedComponent<ChartCard> Card(ChartItem item) => RenderComponent<ChartCard>(p => p.Add(c => c.Item, item));

    private IRenderedComponent<ChartTile> Tile(ChartItem item) => RenderComponent<ChartTile>(p => p.Add(c => c.Item, item));

    private IRenderedComponent<ChartRow> Row(ChartItem item) => RenderComponent<ChartRow>(p => p.Add(c => c.Item, item));
}
