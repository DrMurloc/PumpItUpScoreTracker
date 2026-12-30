using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Web.Components.Recaps.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapFlagTests : RecapTestBase
{
    private const string Ours = "Chile";

    private static readonly RecapShared Nothing = new(1_146);

    private static RecapShared Boards(params (GroupBoard2026 Board, int Place)[] ours)
    {
        return new RecapShared(1_146) { Flags = new GroupBoards<string>(18, ours.ToDictionary(own => own.Board, own => Standings(own.Place))) };
    }

    private static IReadOnlyList<Standing<string>> Standings(int own)
    {
        var others = new[] { "Korea", "Peru", "Brazil", "Spain", "Mexico", "Canada", "Italy", "France" };
        return others.Take(own - 1).Append(Ours).Concat(others.Skip(own - 1))
            .Select((country, i) => new Standing<string>(country, i + 1, 90 - i)).ToArray();
    }

    private IRenderedComponent<Web.Components.Recaps.Year2026.Deck> DrawFlag(FlagSlide flag, RecapShared shared,
        bool isYours = true, params RecapPerson[] people)
    {
        return Draw(Seen(SeenBy(DeckOf() with { Flag = flag }, isYours, people) with { Shared = shared }));
    }

    private static string[] RowsOf(IElement place, string rows)
    {
        return place.QuerySelectorAll(rows).Select(row => $"{LabelsIn(row).First()} {Words(row.QuerySelector(".nm")!)} {LabelsIn(row).Last()}").ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void FirstAtOneBoardIsNamedAloneWithTheFlagsAroundIt()
    {
        var slide = DrawFlag(new FlagSlide(Ours, Hidden(6, null), 0) { WorldBoards = 12 },
            Boards((GroupBoard2026.KPop, 1), (GroupBoard2026.Songs, 2), (GroupBoard2026.Days, 2))).Find(".flag");

        Assert.Equal(Ours, Words(slide.QuerySelector("h2")!));
        Assert.Equal("1st of 18 flags: K-Pop.", Words(slide.QuerySelector(".claim")!));
        Assert.Equal("12 of the world’s boards carry your name.", Words(slide.QuerySelector(".carry")!));
        Assert.Equal(new[] { "1st" }, slide.QuerySelectorAll(".place").SelectMany(LabelsIn));
        Assert.Equal(new[] { "2 Korea 8,900%", "3 Peru 8,800%" }, RowsOf(slide, ".row"));
        Assert.Empty(slide.QuerySelectorAll("input"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void InTheTopThreeAtSeveralEachBoardIsAChoice()
    {
        var slide = DrawFlag(new FlagSlide(Ours, Hidden(6, null), 0),
            Boards((GroupBoard2026.Songs, 3), (GroupBoard2026.Days, 2), (GroupBoard2026.BestScores, 9))).Find(".flag");

        Assert.Equal("Top three of 18 flags: Days on a pad per player and Songs per player.", Words(slide.QuerySelector(".claim")!));
        Assert.Equal(new[] { "0", "1" }, slide.QuerySelectorAll("input[type=radio]").Select(input => input.GetAttribute("value")));
        Assert.True(slide.QuerySelector("input")!.HasAttribute("checked"));
        Assert.Equal(new[] { "2nd", "3rd" }, slide.QuerySelectorAll(".place").SelectMany(LabelsIn));
        Assert.Equal(new[] { "1 Korea 90", "3 Peru 88" }, RowsOf(slide, ".row.b0"));
        Assert.Equal(new[] { "2 Peru 89", "4 Brazil 87" }, RowsOf(slide, ".row.b1"));
        Assert.Null(slide.QuerySelector(".carry"));
    }

    [Fact]
    public void TheJapaneseNameOfABoardBreaksWhereItIsMarkedAndNowhereElse()
    {
        In("ja-JP");
        var flag = new FlagSlide(Ours, Hidden(6, null), 0);

        var several = DrawFlag(flag, Boards((GroupBoard2026.Days, 2), (GroupBoard2026.Songs, 3)));
        var alone = DrawFlag(flag, Boards((GroupBoard2026.Days, 2)));

        Assert.Equal(2, several.FindAll(".flag .claim label > bdi.kp").Count);
        Assert.Single(alone.FindAll(".flag .claim .on > bdi.kp"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void InNoTopThreeItIsOneOfSoManyOnTheBoardItStandsBestAt()
    {
        var slide = DrawFlag(new FlagSlide(Ours, Hidden(6, null), 0),
            Boards((GroupBoard2026.Songs, 7), (GroupBoard2026.Days, 5))).Find(".flag");

        Assert.Equal("Days on a pad per player", Words(slide.QuerySelector(".claim > .on")!));
        Assert.EndsWith("One of 18 flags with five players or more.", Words(slide.QuerySelector(".claim")!));
        Assert.Equal(new[] { "5th" }, slide.QuerySelectorAll(".place").SelectMany(LabelsIn));
        Assert.Equal(new[] { "4 Spain 87" }, RowsOf(slide, ".row"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-002")]
    public void AFewPlayersAreSaidAndNoPlaceIs()
    {
        var people = PeopleNamed("PLAYERTWO");
        var deck = DrawFlag(new FlagSlide(Ours, [new Somebody(people[0].Id, PlayerType2026.Hipster), .. Hidden(1, null)], 1), Nothing, true, people);

        Assert.Equal("Three players under this flag, and you’re one of them.", Words(deck.Find(".flag .words")));
        Assert.Equal(new[] { "PLAYERTWO", "", "You" }, deck.FindAll(".flag .us li b").Select(Words));
        Assert.Empty(deck.FindAll(".flag .place, .flag .row, .flag .all"));
        Assert.Empty(deck.FindAll("template[data-behind=sh-boards]"));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-002")]
    public void TheFirstOfACountryIsTheOnlyOneHere()
    {
        var slide = DrawFlag(new FlagSlide(Ours, Array.Empty<Somebody>(), 0), Nothing).Find(".flag");

        Assert.Equal("You’re the only one here under this flag. So far.", Words(slide.QuerySelector(".words")!));
    }

    [Theory]
    [InlineData(true, 3, "You know 3 of them.", 3)]
    [InlineData(true, 2, "You’re one of 40.", 0)]
    [InlineData(false, 3, "You’re one of 40.", 0)]
    [Trait("Verifies", "Y26FLAG-003")]
    [Trait("Verifies", "DECK-015")]
    public void OnlyThePlayerReadsHowManyOfItsPeopleTheyKnow(bool isYours, int known, string title, int lit)
    {
        var slide = DrawFlag(new FlagSlide(Ours, Hidden(39, PlayerType2026.Grinder), known), Nothing, isYours).Find(".under");

        Assert.Equal(title, Words(slide.QuerySelector("h2")!));
        Assert.Equal(lit > 0, slide.QuerySelector(".lit") != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-003")]
    public void ItsThreeMostCommonTypesAreCountedAndEveryTypeHasItsRow()
    {
        var slide = DrawFlag(new FlagSlide(Ours,
        [
            .. Hidden(5, PlayerType2026.Grinder), .. Hidden(4, PlayerType2026.WildCard), .. Hidden(4, PlayerType2026.CoolHead),
            .. Hidden(1, PlayerType2026.Loyalist), .. Hidden(9, null)
        ], 0), Nothing).Find(".under");

        Assert.Equal("5 Grinders, 4 Cool Heads, 4 Wild Cards and more.", Words(slide.QuerySelector(".mix")!));
        Assert.Equal(new[] { "5 Grinders", "4 Cool Heads", "4 Wild Cards", "1 Loyalist" }, slide.QuerySelectorAll(".kind small").Select(Words));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-003")]
    [Trait("Verifies", "DECK-014")]
    public void WhoTheViewerMaySeeStandsInFrontAndTheRestAreCounted()
    {
        var people = PeopleNamed("PLAYERTWO", "PLAYERTHREE");
        var hidden = Hidden(12, PlayerType2026.Regular);
        var deck = DrawFlag(new FlagSlide(Ours,
            [new Somebody(people[0].Id, PlayerType2026.Hipster), .. hidden, new Somebody(people[1].Id, null)], 0), Nothing, false, people);

        Assert.Equal(new[] { "PLAYERTWO", "PLAYERTHREE" }.Order(), deck.FindAll(".under .front button[data-sheet^=sh-who] b").Select(Words).Order());
        Assert.Equal("and 12 more", Words(deck.Find(".under .rest .p")));
        Assert.All(hidden, one => Assert.DoesNotContain(one.Id.ToString(), deck.Markup));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void EveryFlagThatIsDrawnHasItsPicturesAndAnyOtherIsAPlainCloth()
    {
        var files = SourceTree.Files().ToHashSet();

        Assert.All(FlagArt.Countries.SelectMany(country => new[] { FlagArt.AddressOf(country), FlagArt.AddressOf(country, true) }),
            flag => Assert.Contains($"ScoreTracker/ScoreTracker/wwwroot{flag}", files));
        Assert.Equal("img", DrawFlag(new FlagSlide(Ours, [], 0), Nothing).Find(".flag .paint").LocalName);
        Assert.Equal("i", DrawFlag(new FlagSlide("Narnia", [], 0), Nothing).Find(".flag .paint").LocalName);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-007")]
    public void EveryBoardIsListedTheBestPlaceFirstWithTheOwnFlagWhereverItStands()
    {
        var deck = DrawFlag(new FlagSlide(Ours, Hidden(6, null), 0), Boards((GroupBoard2026.BestScores, 8),
            (GroupBoard2026.WeeklyCharts, 2), (GroupBoard2026.CoOpsPassedTogether, 1)) with
        {
            CoOpsByPlayers = new Dictionary<int, int> { [2] = 115, [3] = 29 }
        });
        var page = Behind(deck, "sh-boards");

        Assert.Equal("sh-boards#flags", deck.Find(".flag .all").GetAttribute("data-sheet"));

        Assert.Equal("Flags", Words(page.QuerySelector("h2")!));
        Assert.Equal(new[] { "Co-ops passed together", "Weekly Charts", "Best scores on the site" }, page.QuerySelectorAll("label.line").Select(Words));
        Assert.Equal(new[] { "1st", "2nd", "8th" }, page.QuerySelectorAll("label.line").SelectMany(LabelsIn));
        var open = page.QuerySelectorAll(".open").ToArray();
        Assert.Equal(new[] { "", "Weeks made.", "" }, open.Select(board => Words(board.QuerySelector(".how")!)));
        Assert.Equal(new[] { "1 Korea 90", "2 Peru 89", "3 Brazil 88", "4 Spain 87", "5 Mexico 86", "8th Chile 83" }, RowsOf(open[2], ".row"));
        Assert.True(open[2].QuerySelector(".me")!.ClassList.Contains("out"));
        Assert.Equal("90 of 144", $"{LabelsIn(open[0].QuerySelector(".me .val")!).Single()} {Words(open[0].QuerySelector(".me small")!)}");
        Assert.Equal(1, page.QuerySelectorAll("label.line input[checked]").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-007")]
    public void AmongEqualsTheOwnFlagStandsFirstAndASmallShareKeepsItsDecimal()
    {
        var page = Behind(DrawFlag(new FlagSlide(Ours, Hidden(6, null), 0), new RecapShared(1_146)
        {
            Flags = new GroupBoards<string>(18, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<string>>>
            {
                [GroupBoard2026.KPop] = [new("Brazil", 1, .312), new("Canada", 2, .048), new(Ours, 2, .048)]
            }) { EveryGroupIsTopThreeAtSomething = true }
        }), "sh-boards");

        Assert.Equal(new[] { "1 Brazil 31%", "2nd Chile 4.8%", "2 Canada 4.8%" }, RowsOf(page, ".row"));
        Assert.Equal("Every flag with five players or more is top three at something.", Words(page.QuerySelector(".rule")!));
    }
}
