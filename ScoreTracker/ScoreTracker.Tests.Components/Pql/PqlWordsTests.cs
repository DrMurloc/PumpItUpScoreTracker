using Bunit;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Pql;
using Xunit;

namespace ScoreTracker.Tests.Components.Pql;

public sealed class PqlWordsTests : PqlTestBase
{
    private static readonly string[] None = [];

    public static TheoryData<PqlSays, string[], int[], string> WhatsWrong => new()
    {
        { PqlSays.DidYouMeanThis, None, [], "Did you mean this?" },
        { PqlSays.NoSuchThing, ["mkae"], [], "There’s no mkae here." },
        { PqlSays.DoesNotBelongHere, ["#"], [], "# doesn’t belong here." },
        { PqlSays.PickWhatComesAfter, ["level between S20-"], [], "Pick what comes after level between S20-." },
        { PqlSays.PickWhatGoesBetweenBrackets, None, [], "Pick what goes between the ( )." },
        { PqlSays.NothingBetweenBrackets, None, [], "There’s nothing between these ( )." },
        { PqlSays.NoBracketToClose, None, [], "There’s no ( for this )." },
        { PqlSays.WhatGoesBetween, ["level", "20"], [], "What goes between level and 20?" },
        { PqlSays.BothOrOne, None, [], "Should both fit, or is one enough?" },
        { PqlSays.LeaveOutWhich, None, [], "Leave out which of these?" },
        { PqlSays.WhichSide, None, [], "Singles, Doubles or both?" },
        { PqlSays.NumberOfWhat, ["180"], [], "180 of what?" },
        { PqlSays.FromHereToThere, ["S20", "S22"], [], "From S20 to S22?" },
        { PqlSays.StartsWithAField, None, [], "A filter starts with its first field." },
        { PqlSays.NeedsSomethingInFront, [">=", "level"], [], ">= needs something in front, like level." },
        { PqlSays.IsAboutYou, ["passed"], [], "passed is about you. Sign in to use it." },
        { PqlSays.IsAboutYou, ["passed", "grade"], [], "passed and grade are about you. Sign in to use them." },
        { PqlSays.IsAboutYou, ["passed", "played", "grade"], [], "passed, played and grade are about you. Sign in to use them." },
        { PqlSays.NeedsAnOrder, [">=", "songType"], [], ">= needs an order, and songType has none." },
        { PqlSays.IsForNames, ["contains", "bpm"], [], "contains is for names, not for bpm." },
        { PqlSays.NeedsALevel, ["level", "S20"], [], "level needs a level, like S20." },
        { PqlSays.NeedsANumber, ["bpm", "180"], [], "bpm needs a number, like 180." },
        { PqlSays.IsWrittenLike, ["duration", "2:10"], [], "duration is written like 2:10." },
        { PqlSays.LevelsGo, None, [1, 29], "Levels go from 1 to 29." },
        { PqlSays.CoOpsAreFor, None, [2, 5], "Co-ops are for 2 to 5 players." },
        { PqlSays.EveryChartHasALevel, None, [], "Every chart has a level." },
        { PqlSays.EveryChartHasOne, None, [], "Every chart has one." },
        { PqlSays.WholeSideButNeedsOneLevel, ["D", ">="], [], "D is a whole side. >= needs one level." },
        { PqlSays.WholeSideInASpan, ["D"], [], "D is a whole side. A span goes from one level to another." },
        { PqlSays.OnTwoSides, ["S20", "D22"], [], "S20 and D22 are on two sides." },
        { PqlSays.BelongsTo, ["'Twists'", "skill"], [], "'Twists' belongs to skill." },
        { PqlSays.HasNo, ["songType", "'Remixx'"], [], "songType has no 'Remixx'." },
        { PqlSays.NoneGoesWithIsAndIsNot, None, [], "none goes with = or <>." },
        { PqlSays.TypeAPieceOfTheName, None, [], "Type a piece of the name between the ' '." },
        { PqlSays.TooLong, None, [], "That’s too long. Make it shorter." }
    };

    public static TheoryData<PqlSays, string[], int[], string> WhatSurprises => new()
    {
        { PqlSays.ReadLeftToRight, None, [67, 1520], "Left to right it’s 67. The other way it’s 1,520." },
        { PqlSays.ReadLeftToRightOfThree, None, [67], "Left to right it’s 67. There are two other ways:" },
        { PqlSays.NotCoversAllThatFollows, None, [722], "not covers all that follows. For the first alone it’s 722." },
        { PqlSays.TwoAnswers, ["level"], [], "No chart has two answers for level. Did you mean either?" },
        { PqlSays.EveryChartFits, None, [], "Every chart fits this." },
        { PqlSays.NoChartFits, None, [], "No chart fits this." },
        { PqlSays.NothingFitsAllOfIt, ["level = S20"], [1734], "Nothing fits all of it. Without level = S20 it’s 1,734." },
        { PqlSays.NoSongCalledJust, ["'goodnight'"], [], "No song is called just 'goodnight'." },
        { PqlSays.NoArtistCalledJust, ["'BanY'"], [], "No artist is called just 'BanY'." },
        { PqlSays.NoSuchLevelOnTheMix, ["S28", "S26"], [], "There’s no S28 on Phoenix 2. The last one is S26." },
        { PqlSays.AnotherMixHas, ["'J-Music'"], [], "Phoenix 2 has no 'J-Music'. Another mix has." },
        { PqlSays.AnotherMixHadIt, ["'2.08.0'", "XX"], [], "There was no '2.08.0' on Phoenix 2. XX had it." },
        { PqlSays.NobodyHasItsCharts, ["'Pro 2'"], [], "Nobody has the charts of 'Pro 2' yet." },
        { PqlSays.LevelsHadNames, None, [], "Before Exceed a level had a name, on a scale of its own." },
        { PqlSays.LettersAndNoScores, None, [], "On Phoenix 2 there are letters, and no scores." },
        { PqlSays.NobodyKnows, ["passDifficulty"], [], "Nobody knows passDifficulty on Phoenix 2." },
        { PqlSays.TheseAreOtherTypes, ["Half-Double"], [1], "1 of these is a Half-Double." },
        { PqlSays.TheseAreOtherTypes, ["Half-Double", "Double Performance"], [12], "12 of these are Half-Double or Double Performance." },
        { PqlSays.TheseChangeSpeed, None, [1], "1 of these changes speed on the way." },
        { PqlSays.TheseChangeSpeed, None, [4], "4 of these change speed on the way." },
        { PqlSays.MoreMightFit, ["bpm"], [1], "1 more might fit, but its bpm isn’t known." },
        { PqlSays.MoreMightFit, ["bpm"], [37], "37 more might fit, but their bpm isn’t known." },
        { PqlSays.MoreHaveNoneOfYours, ["grade"], [1], "1 more has no grade of yours." },
        { PqlSays.MoreHaveNoneOfYours, ["grade"], [1734], "1,734 more have no grade of yours." },
        { PqlSays.ThatIsExactly, ["21.0", "21", "21.9"], [29], "That’s 21.0 alone. From 21 to 21.9 it’s 29." },
        { PqlSays.AsksAboutYou, None, [], "This asks about you, whoever sent it." }
    };

    public static TheoryData<PqlSays, string[], int[], string> Headings => new()
    {
        { PqlSays.FilterBy, None, [], "Filter by" },
        { PqlSays.LeaveOut, None, [], "Leave out" },
        { PqlSays.AndNow, None, [], "And now?" },
        { PqlSays.StartWithOneOfThese, None, [], "Start with one of these" },
        { PqlSays.UsedLast, None, [], "You used these last" },
        { PqlSays.NothingHere, ["xyzzy"], [], "There’s no xyzzy here" },
        { PqlSays.TheField, ["songType"], [], "Song type" },
        { PqlSays.ThePiece, ["not"], [], "not" },
        { PqlSays.Singles, None, [], "Single" },
        { PqlSays.Doubles, None, [], "Double" },
        { PqlSays.CoOps, None, [], "Co-op" },
        { PqlSays.EitherSide, None, [], "Either side" },
        { PqlSays.BeforeExceed, None, [], "Before Exceed, a scale of its own" },
        { PqlSays.WhatTheFieldHolds, ["bpm"], [], "Every speed the song reaches" },
        { PqlSays.PressAsManyAsYouLike, None, [], "Press as many as you like" },
        { PqlSays.TypeToMakeThisShorter, None, [], "Type a few letters to make this shorter" },
        { PqlSays.TypeAPieceOfTheSong, None, [], "Type a piece of the song’s name" },
        { PqlSays.TypeAPieceOfTheArtist, None, [], "Type a piece of the artist’s name" },
        { PqlSays.LettersOfAPattern, None, [], "% is any letters, _ is one" },
        { PqlSays.NoArtistHas, ["<b>x"], [], "No artist has “<b>x” in its name" },
        { PqlSays.FromTo, ["S20"], [], "From S20 to …" },
        { PqlSays.From, None, [], "From …" },
        { PqlSays.NotKnownHere, None, [], "Not known here" },
        { PqlSays.ReachesFromTo, None, [100, 9999], "100 to 9,999 on Phoenix 2" },
        { PqlSays.ReachesFromTo, ["0:24", "5:01"], [], "0:24 to 5:01 on Phoenix 2" }
    };

    public static TheoryData<PqlSays, string[], int[], string> WhatRowsSay => new()
    {
        { PqlSays.WhatTheSignMeans, ["bpm", "="], [], "is" },
        { PqlSays.WhatTheSignMeans, ["bpm", "<>"], [], "isn’t" },
        { PqlSays.WhatTheSignMeans, ["bpm", "in"], [], "one of these" },
        { PqlSays.WhatTheSignMeans, ["bpm", "notin"], [], "none of these" },
        { PqlSays.WhatTheSignMeans, ["bpm", "between"], [], "from … to …" },
        { PqlSays.WhatTheSignMeans, ["bpm", ">"], [], "faster" },
        { PqlSays.WhatTheSignMeans, ["noteCount", ">="], [], "this or more" },
        { PqlSays.WhatTheSignMeans, ["version", "<"], [], "earlier" },
        { PqlSays.WhatTheSignMeans, ["passDifficulty", "<="], [], "this or easier" },
        { PqlSays.WhatTheSignMeans, ["debutMix", ">"], [], "newer" },
        { PqlSays.WhatTheSignMeans, ["debutMix", "<="], [], "this or older" },
        { PqlSays.WhatTheSignMeans, ["onMix", ">"], [], "newer" },
        { PqlSays.WhatTheSignMeans, ["passedOn", "<="], [], "this or older" },
        { PqlSays.WhatTheSignMeans, ["everLevel", ">"], [], "harder" },
        { PqlSays.WhatTheSignMeans, ["change", "="], [], "has it" },
        { PqlSays.WhatTheSignMeans, ["skill", "="], [], "has it" },
        { PqlSays.WhatTheSignMeans, ["skill", "<>"], [], "doesn’t have it" },
        { PqlSays.WhatTheSignMeans, ["savedIn", "in"], [], "has one of these" },
        { PqlSays.WhatTheSignMeans, ["savedIn", "notin"], [], "has none of these" },
        { PqlSays.WhatTheSignMeans, ["song", "contains"], [], "has this in it" },
        { PqlSays.WhatTheSignMeans, ["song", "notcontains"], [], "doesn’t have it" },
        { PqlSays.WhatTheSignMeans, ["song", "like"], [], "fits a pattern" },
        { PqlSays.WhatTheSignMeans, ["song", "notlike"], [], "doesn’t fit it" },
        { PqlSays.TheAnswer, ["passed", "true"], [], "Passed: yes" },
        { PqlSays.TheAnswer, ["debut", "false"], [], "New in this mix: no" },
        { PqlSays.AnySingle, None, [], "any Single" },
        { PqlSays.AnyDouble, None, [], "any Double" },
        { PqlSays.AnyCoOp, None, [], "any Co-op" },
        { PqlSays.AnyOfAnOldName, ["Crazy"], [], "Any Crazy" },
        { PqlSays.Known, None, [], "known" },
        { PqlSays.NotKnown, None, [], "not known" },
        { PqlSays.NotKnownYet, None, [], "not known yet" },
        { PqlSays.OnNeitherList, None, [], "on neither list" },
        { PqlSays.DoesNotCount, None, [], "doesn’t count" },
        { PqlSays.Nowhere, None, [], "nowhere" },
        { PqlSays.NothingChanged, None, [], "nothing" },
        { PqlSays.YouHaveNoneYet, None, [], "you have none yet" },
        { PqlSays.EndOfTheScale, ["version"], [], "newest" },
        { PqlSays.StartOfTheScale, ["grade"], [], "worst" },
        { PqlSays.TheYear, ["2007"], [], "2007" },
        { PqlSays.TheBadge, ["Twists"], [], "You turn sideways" },
        { PqlSays.TheChange, ["Uprated"], [], "Its level went up" },
        { PqlSays.TheChange, ["Downrated"], [], "Its level came down" },
        { PqlSays.TheChange, ["Back"], [], "It had been gone" },
        { PqlSays.BothHaveToFit, None, [], "both have to fit" },
        { PqlSays.OneIsEnough, None, [], "one of them is enough" },
        { PqlSays.AllButWhatComesNext, None, [], "all but what comes next" },
        { PqlSays.TheseBelongTogether, None, [], "these belong together" },
        { PqlSays.ThatIsAllOfThem, None, [], "that’s all of them" },
        { PqlSays.OneMoreValue, None, [], "one more value" },
        { PqlSays.SaysTheSame, None, [], "says the same" },
        { PqlSays.Without, ["not"], [], "without not" },
        { PqlSays.ReadyNotPassed, ["S20", "S23"], [], "S20 to S23, not passed" },
        { PqlSays.ReadyNotPlayedYet, ["1.03.0"], [], "New in 1.03.0, not played yet" },
        { PqlSays.ReadyOnTheToDoList, None, [], "On your To Do list, not passed" },
        { PqlSays.ReadyArcade, ["15", "17"], [], "15 to 17, Arcade" },
        { PqlSays.ReadyNewInThisMix, None, [], "New in this mix" },
        { PqlSays.ReadyWithTwists, ["S16", "S18", "Twists"], [], "S16 to S18 with Twists" },
        { PqlSays.ReadyPassedOnXx, None, [], "Passed on XX, not here yet" },
        { PqlSays.ReadyUprated, None, [], "Uprated on this mix" },
        { PqlSays.ReadyFromBeforeExceed, None, [], "From before Exceed" }
    };

    private static PqlHelpLine Line(PqlSays says, string[] pql, int[] numbers)
    {
        return new PqlHelpLine(says) { Pql = pql, Numbers = numbers.Select(number => (decimal)number).ToArray() };
    }

    [Fact]
    public void NoLineIsForgotten()
    {
        var said = new[] { WhatsWrong, WhatSurprises, Headings, WhatRowsSay }.SelectMany(lines => lines)
            .Select(line => (PqlSays)line[0]).ToHashSet();

        Assert.Empty(Enum.GetValues<PqlSays>().Where(says => !said.Contains(says)));
    }

    [Theory]
    [Trait("Verifies", "PQL-021")]
    [MemberData(nameof(WhatsWrong))]
    public void WhatIsWrongIsSaidInOneLine(PqlSays says, string[] pql, int[] numbers, string line)
    {
        var field = Showing(help => help with
        {
            IsWhole = false,
            Wrong = new PqlHelpProblem([new PqlHelpPlace(0, 5)], Line(says, pql, numbers), 0,
            [
                new PqlHelpMend(PqlMendWords.Itself, "level = S21", "level = S21", 187),
                new PqlHelpMend(PqlMendWords.TakeItOut, "", "", null)
            ])
        });

        Assert.Equal(line, Read(field, ".f-wrong > p"));
        Assert.Equal(["level = S21187", "Take it out"], field.FindAll(".f-mend").Select(mend => mend.TextContent));
        Assert.All(field.FindAll(".f-wrong code"), code => Assert.Equal("no", code.GetAttribute("translate")));
    }

    [Theory]
    [Trait("Verifies", "PQL-022")]
    [MemberData(nameof(WhatSurprises))]
    public void WhatMaySurpriseIsSaidInOneLine(PqlSays says, string[] pql, int[] numbers, string line)
    {
        var field = Showing(help => help with
        {
            Surprise = new PqlHelpSurprise(Line(says, pql, numbers),
                [new PqlHelpMend(PqlMendWords.Without, "level = S20", "passed = false", 1734)])
        });

        Assert.Equal(line, Read(field, ".f-note > p"));
        Assert.Equal("Without level = S201,734", field.Find(".f-mend").TextContent);
    }

    [Theory]
    [Trait("Verifies", "PQL-017")]
    [MemberData(nameof(Headings))]
    public void AHeadingAndAHintSayWhatTheListIsAbout(PqlSays says, string[] pql, int[] numbers, string line)
    {
        var rows = new PqlHelpGroup(null, [new PqlHelpOffer("sign:=", PqlOfferKind.Sign, "=")]);
        var list = new PqlHelpOffers(PqlShape.Rows, [rows]);

        Assert.Equal(line, Read(Showing(help => help with
        {
            List = list with { Head = Line(says, pql, numbers) }
        }), ".f-head b"));
        Assert.Equal(line, Read(Showing(help => help with
        {
            List = list with { Hint = Line(says, pql, numbers) }
        }), ".f-head small"));
        Assert.Equal(line, Read(Showing(help => help with
        {
            List = list with { Groups = [rows with { Title = Line(says, pql, numbers) }] }
        }), ".f-title"));
    }

    [Theory]
    [Trait("Verifies", "PQL-017")]
    [MemberData(nameof(WhatRowsSay))]
    public void ARowSaysWhatItMeans(PqlSays says, string[] pql, int[] numbers, string line)
    {
        var field = ShowingRow(new PqlHelpOffer("value:x", PqlOfferKind.Value, "'x'")
        {
            Says = Line(says, pql, numbers)
        });

        Assert.Equal(line, Read(field, ".f-row .f-says"));
    }

    private IRenderedFragment ShowingRow(PqlHelpOffer offer, PqlShape shape = PqlShape.Rows)
    {
        return Showing(help => help with
        {
            List = new PqlHelpOffers(shape, [new PqlHelpGroup(null, [offer])]) { Lit = offer.Id }
        });
    }

    [Fact]
    [Trait("Verifies", "PQL-018")]
    public void AFieldComesWithItsNameWhatItHoldsAndTheWordThatFoundIt()
    {
        var row = ShowingRow(new PqlHelpOffer("field:duration", PqlOfferKind.Field, "duration")
        {
            Field = "duration", Sample = "2:10", Found = new PqlFound("Length", new PqlHelpPlace(0, 3)),
            Text = "duration ", Caret = 9
        }, PqlShape.Fields).Find(".f-row");

        Assert.Equal(("duration", "2:10", "Length", "Song"), (row.QuerySelector(".f-main")!.TextContent,
            row.QuerySelector(".f-sample")!.TextContent, row.QuerySelector(".f-name")!.TextContent,
            row.QuerySelector(".f-of")!.TextContent));
        Assert.Equal("Len", row.QuerySelector(".f-found [data-typed]")!.TextContent);
        Assert.Equal("How long the song runs", row.QuerySelector(".f-says")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void EachKindOfRowStandsAsWhatItIs()
    {
        var ready = ShowingRow(new PqlHelpOffer("ready:x", PqlOfferKind.Ready, "debut = true")
        {
            Says = PqlHelpLine.Of(PqlSays.ReadyNewInThisMix), Count = 324
        }, PqlShape.Fields).Find(".f-row");
        Assert.Equal(("ready", "debut = true"),
            (ready.GetAttribute("data-is"), ready.QuerySelector(".f-main")!.TextContent));

        var recent = ShowingRow(new PqlHelpOffer("recent:x", PqlOfferKind.Ready, "level = S20 and passed = false")
        {
            Means = [Asks("level", "=", new PqlAskedEnd("S20")), Asks("passed", "=", new PqlAskedEnd("false"))]
        }, PqlShape.Fields);
        Assert.Equal("Level: S20 · Passed: no", Read(recent, ".f-says"));

        var level = ShowingRow(new PqlHelpOffer("value:S20", PqlOfferKind.Value, "S20")
        {
            Field = "level", Side = ChartTypeCategory.Single, Count = 144, IsTicked = true,
            Typed = new PqlHelpPlace(0, 2)
        }, PqlShape.Levels).Find(".f-row");
        Assert.Equal(("s", "S2"),
            (level.GetAttribute("data-side"), level.QuerySelector("[data-typed]")!.TextContent));
        Assert.True(level.HasAttribute("data-on"));

        Assert.Equal("All 27 fields…", Read(ShowingRow(new PqlHelpOffer("all", PqlOfferKind.AllFields, "")),
            ".f-row .f-main"));
        Assert.Equal("How to filter", Read(ShowingRow(new PqlHelpOffer("guide", PqlOfferKind.Guide, "")),
            ".f-row .f-main"));
        Assert.Equal("Another number", Read(ShowingRow(new PqlHelpOffer("keys", PqlOfferKind.AnotherNumber, "")),
            ".f-row .f-main"));
        Assert.Equal("Another length", Read(ShowingRow(new PqlHelpOffer("keys", PqlOfferKind.AnotherLength, "")),
            ".f-row .f-main"));
        Assert.Equal("= true", Read(ShowingRow(new PqlHelpOffer("is:true", PqlOfferKind.Answer, "= true")),
            ".f-row .f-main"));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void ASongsNameIsTextAndNeverMarkup()
    {
        var row = ShowingRow(new PqlHelpOffer("value:x", PqlOfferKind.Value, "'<img src=x>'")
        {
            Song = new Song("<img src=x>", SongType.Arcade, new Uri("https://example.invalid/x.png"),
                TimeSpan.FromMinutes(2), "Somebody", null)
        }).Find(".f-row");

        Assert.Equal("'<img src=x>'", row.QuerySelector(".f-main")!.TextContent);
        Assert.Null(row.QuerySelector(".f-main img"));
    }

    private static PqlAsks Asks(string field, string sign, params PqlAskedEnd[] values)
    {
        return new PqlAsks(field, sign, values.Select(value => new PqlAsked(value)).ToArray());
    }

    public static TheoryData<PqlMeaning, string, string> Conditions => new()
    {
        { new PqlAsks("level", "between", [new PqlAsked(new PqlAskedEnd("S20"), new PqlAskedEnd("S22"))]), "Level: S20 to S22", "S20 to S22" },
        { Asks("level", "=", new PqlAskedEnd("D")), "Level: any Double", "any Double" },
        { Asks("level", ">=", new PqlAskedEnd("S20")), "Level: S20 and up", "S20 and up" },
        { Asks("level", "=", new PqlAskedEnd("CoOp3")), "Level: Co-op ×3", "Co-op ×3" },
        { Asks("level", "=", new PqlAskedEnd("Crazy9")), "Level: Crazy 9", "Crazy 9" },
        { Asks("level", "=", new PqlAskedEnd("AnotherHard")), "Level: Any Another Hard", "Any Another Hard" },
        { Asks("debutMix", "=", new PqlAskedEnd("NX2")), "Debut mix: NX2", "Since NX2" },
        { Asks("debutMix", "notin", new PqlAskedEnd("NX2"), new PqlAskedEnd("XX")), "Debut mix: not NX2 or XX", "Didn’t start on NX2 or XX" },
        { Asks("debutMix", "<", new PqlAskedEnd("Exceed")), "Debut mix: older than Exceed", "From before Exceed" },
        { Asks("debutMix", ">", new PqlAskedEnd("XX")), "Debut mix: newer than XX", "From after XX" },
        { Asks("debutMix", ">=", new PqlAskedEnd("Fiesta")), "Debut mix: Fiesta or newer", "From Fiesta or newer" },
        { Asks("debutMix", "<=", new PqlAskedEnd("Prime 2")), "Debut mix: Prime 2 or older", "From Prime 2 or before" },
        { Asks("onMix", "=", new PqlAskedEnd("XX")), "On mix: XX", "Was on XX" },
        { Asks("onMix", "<>", new PqlAskedEnd("Phoenix 2")), "On mix: not Phoenix 2", "Not on Phoenix 2" },
        { Asks("onMix", "<", new PqlAskedEnd("Exceed")), "On mix: older than Exceed", "Was on a mix before Exceed" },
        { Asks("onMix", ">", new PqlAskedEnd("XX")), "On mix: newer than XX", "Was on a mix after XX" },
        { Asks("onMix", ">=", new PqlAskedEnd("XX")), "On mix: XX or newer", "Was on XX or newer" },
        { Asks("onMix", "<=", new PqlAskedEnd("XX")), "On mix: XX or older", "Was on XX or older" },
        { Asks("everLevel", "=", new PqlAskedEnd("S17")), "Ever at level: S17", "Once S17" },
        { Asks("everLevel", "=", new PqlAskedEnd("Crazy9")), "Ever at level: Crazy 9", "Once Crazy 9" },
        { Asks("everLevel", "<>", new PqlAskedEnd("S17")), "Ever at level: not S17", "Never S17" },
        { Asks("change", "=", new PqlAskedEnd("Uprated")), "Change: Uprated", "Uprated" },
        { Asks("change", "<>", new PqlAskedEnd("Back")), "Change: not Back", "Not back again" },
        { Asks("change", "in", new PqlAskedEnd("Uprated"), new PqlAskedEnd("Downrated")), "Change: Uprated or Downrated", "Uprated or downrated" },
        { new PqlAsks("change", "=", [new PqlAsked(null)]), "Change: nothing", "Unchanged" },
        { new PqlAsks("change", "<>", [new PqlAsked(null)]), "Change: not nothing", "Changed" },
        { new PqlAsks("passedOn", "=", [new PqlAsked(null)]), "Passed on: nowhere", "Passed nowhere" },
        { new PqlAsks("passedOn", "<>", [new PqlAsked(null)]), "Passed on: not nowhere", "Passed somewhere" },
        { Asks("passedOn", "in", new PqlAskedEnd("XX"), new PqlAskedEnd("Phoenix")), "Passed on: XX or Phoenix", "Passed on XX or Phoenix" },
        { Asks("passedOn", "notin", new PqlAskedEnd("XX"), new PqlAskedEnd("Phoenix")), "Passed on: not XX or Phoenix", "Not passed on XX or Phoenix" },
        { Asks("stepArtist", "=", new PqlAskedEnd("NIMGO")), "Step artist: NIMGO", "Steps by NIMGO" },
        { Asks("stepArtist", "<>", new PqlAskedEnd("NIMGO")), "Step artist: not NIMGO", "Not stepped by NIMGO" },
        { new PqlAsks("stepArtist", "=", [new PqlAsked(null)]), "Step artist: not known", "Step artist not known" },
        { Asks("passed", "=", new PqlAskedEnd("false")), "Passed: no", "Not passed" },
        { Asks("played", "<>", new PqlAskedEnd("false")), "Played: yes", "Played" },
        { Asks("debut", "=", new PqlAskedEnd("false")), "New in this mix: no", "From older mixes" },
        { Asks("bpmChanges", "=", new PqlAskedEnd("true")), "Speed changes: yes", "Changes speed" },
        { Asks("songType", "=", new PqlAskedEnd("Arcade")), "Song type: Arcade", "Arcade only" },
        { Asks("songType", "notin", new PqlAskedEnd("Remix"), new PqlAskedEnd("Full Song")), "Song type: not Remix or Full Song", "No remixes or full songs" },
        { Asks("channel", "=", new PqlAskedEnd("K-Pop")), "Channel: K-Pop", "Only K-Pop" },
        { Asks("skill", "<>", new PqlAskedEnd("Twists")), "Skill: not Twists", "No Twists" },
        { Asks("skill", "in", new PqlAskedEnd("Twists"), new PqlAskedEnd("Runs"), new PqlAskedEnd("Drills")), "Skill: Twists, Runs or Drills", "With Twists, Runs or Drills" },
        { Asks("grade", ">=", new PqlAskedEnd("AA")), "Your grade: AA or better", "Your grade AA or better" },
        { Asks("passDifficulty", "<", new PqlAskedEnd("Hard")), "Pass difficulty: easier than Hard", "Pass difficulty easier than Hard" },
        { new PqlAsks("bpm", "between", [new PqlAsked(new PqlAskedEnd("180", 180), new PqlAskedEnd("200", 200))]), "BPM: 180 to 200", "BPM 180 to 200" },
        { Asks("score", ">", new PqlAskedEnd("990000", 990000)), "Your score: over 990,000", "Your score over 990,000" },
        { Asks("song", "contains", new PqlAskedEnd("love")), "Song: with “love” in it", "“love”" },
        { Asks("song", "notcontains", new PqlAskedEnd("love")), "Song: without “love”", "not “love”" },
        { Asks("artist", "=", new PqlAskedEnd("BanYa")), "Artist: BanYa", "By “BanYa”" },
        { Asks("song", "like", new PqlAskedEnd("love%")), "Song: like “love%”", "Song like “love%”" },
        { Asks("bpm", "notlike", new PqlAskedEnd("%")), "BPM: not known", "BPM not known" },
        { new PqlAsks("passDifficulty", "=", [new PqlAsked(null)]), "Pass difficulty: not known", "Pass difficulty not known" },
        { new PqlAsks("passDifficulty", "<>", [new PqlAsked(null)]), "Pass difficulty: known", "Pass difficulty known" },
        { new PqlAsks("passDifficulty", "notin", [new PqlAsked(new PqlAskedEnd("Hard")), new PqlAsked(null)]), "Pass difficulty: known, not Hard", "Pass difficulty known, not Hard" },
        { new PqlAsks("passDifficulty", "notin", [new PqlAsked(new PqlAskedEnd("Hard")), new PqlAsked(null), new PqlAsked(new PqlAskedEnd("Very Hard"))]), "Pass difficulty: known, not Hard or Very Hard", "Pass difficulty known, not Hard or Very Hard" },
        { new PqlAsks("grade", "=", [new PqlAsked(null)]), "Your grade: none yet", "Your grade none yet" },
        { Asks("savedIn", "=", new PqlAskedEnd("To Do")), "Saved in: To Do", "On your To Do list" },
        { new PqlJoined([Asks("grade", "<", new PqlAskedEnd("AA")), new PqlAsks("grade", "=", [new PqlAsked(null)])], [false]), "Your grade: worse than AA or Your grade: none yet", "Your grade: worse than AA or Your grade: none yet" },
        { new PqlTurnedRound(new PqlJoined([Asks("level", "=", new PqlAskedEnd("S20")), Asks("passed", "=", new PqlAskedEnd("true"))], [true])), "not (Level: S20, Passed: yes)", "not (Level: S20, Passed: yes)" }
    };

    [Theory]
    [Trait("Verifies", "PQL-023")]
    [MemberData(nameof(Conditions))]
    public void AConditionIsSaidInWordsAndByAShortName(PqlMeaning means, string words, string name)
    {
        var condition = new PqlHelpCondition("", means, "", 0);

        Assert.Equal(words, Read(Showing(help => help with { Conditions = [condition] }), ".f-words > span"));
        Assert.Equal(name, new PqlWords(L, MixEnum.Phoenix2).InShort(condition));
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public void TheListOfAllFieldsSaysWhatEachHoldsAndHowToWriteIt()
    {
        var signs = new PqlHelpOffers(PqlShape.Signs, [new PqlHelpGroup(null, [new PqlHelpOffer("sign:=", PqlOfferKind.Sign, "=")])]);
        PqlHelpField Of(string name, PqlFieldGroup group, string? enough = null, PqlHelpExample? example = null) =>
            new(name, group, "1", 37) { Inside = new PqlHelpInside(4903, 4940, example, ["speed", "tempo"], signs, null) { IsEnough = enough } };
        string[] Tips(IRenderedFragment page) => page.FindAll(".f-tips > p").Select(tip => tip.TextContent).ToArray();

        var bpm = Showing(help => help with
        {
            Fields = new PqlHelpFields(1, 19, [Of("bpm", PqlFieldGroup.Song, "bpm 180-200", new PqlHelpExample("Bee", ["S17"], new PqlAsks("bpm", "in", [new PqlAsked(new PqlAskedEnd("160", 160))])))], 8)
        });

        Assert.Equal("19 fields on Phoenix 2", bpm.Find(".f-on").TextContent);
        Assert.Equal("4,903 of 4,940 charts have one.", bpm.Find(".f-have").TextContent.Trim());
        Assert.Equal("8 more about you, once you’re signed in.", bpm.Find(".f-more").TextContent);
        Assert.Equal(["bpm 180-200 is enough", "For example Bee S17: 160", "Also found as speed, tempo"], Tips(bpm));

        string[] OfTheField(string name, PqlHelpExample? example = null) => Tips(Showing(help => help with
        {
            Fields = new PqlHelpFields(1, 27, [Of(name, PqlFieldGroup.Chart, example: example)], 0)
        }));
        Assert.Equal(
        [
            "s20-22, d21+ or s20 d21 is enough. D alone is every Double",
            "level = S holds Singles and Single Performances.",
            "level = D holds Doubles, Half-Doubles and Double Performances.",
            "type takes one of them out: level = D20 and type <> 'Half-Double'.", "For example Bee: S7, S10",
            "Also found as speed, tempo"
        ], OfTheField("level", new PqlHelpExample("Bee", ["S7", "S10"], null)));
        Assert.Equal("song love finds a piece of it", OfTheField("song")[0]);
        Assert.Equal("Quotes can be left out: songType = remix", OfTheField("songType")[0]);
        Assert.Equal("What you haven’t passed has none", OfTheField("grade")[0]);
        Assert.Equal("What you haven’t played has none", OfTheField("recordedDays")[0]);
        Assert.Equal("For example Bee S17: no", OfTheField("passed", new PqlHelpExample("Bee", ["S17"], Asks("passed", "in", new PqlAskedEnd("false"))))[0]);
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public void WithTheToggleTheFieldsSayWhoHasNoneAndWhereTheyBelong()
    {
        PqlHelpField Of(string name, PqlFieldGroup group) => new(name, group, "1", 37)
        {
            Inside = new PqlHelpInside(4903, 4940, null, [], new PqlHelpOffers(PqlShape.Signs, []), null)
        };
        IRenderedFragment Page(params PqlHelpField[] fields) =>
            Showing(help => help with { Fields = new PqlHelpFields(fields.Length, 29, fields, 0) });

        Assert.DoesNotContain("A few songs name nobody", Page(Of("artist", PqlFieldGroup.Song)).Markup);

        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var page = Page(Of("stepArtist", PqlFieldGroup.Chart), Of("onMix", PqlFieldGroup.Mixes),
            Of("everLevel", PqlFieldGroup.Mixes), Of("change", PqlFieldGroup.Mixes), Of("artist", PqlFieldGroup.Song), Of("scoringLevel", PqlFieldGroup.HowHard), Of("score", PqlFieldGroup.You),
            Of("passedOn", PqlFieldGroup.You));

        Assert.Equal(["Chart", "Mixes", "Song", "How hard", "You"],
            page.FindAll(".f-goto button").Select(group => group.TextContent));
        Assert.Equal(
        [
            "Some charts credit nobody", "onMix <> 'Phoenix 2' is what Phoenix 2 hasn’t got",
            "Names from before Exceed too: everLevel = Crazy9", "Most charts stayed as they were", "A few songs name nobody",
            "From Phoenix on. On older mixes it’s how players voted",
            "What you haven’t passed has none, and mixes before Phoenix give letters alone", "none is nowhere",
            "What you’ve passed nowhere has none"
        ], page.FindAll(".f-tips > p").Select(tip => tip.TextContent));
        Assert.Contains("Who made the song, alone, with others or under another name", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    [Trait("Verifies", "PQL-027")]
    public void SeveralMixesAreNamedTogether()
    {
        var reach = Line(PqlSays.ReachesFromTo, [], [100, 9999]);

        Assert.Equal("100 to 9,999 on these mixes", new PqlWords(L, [MixEnum.XX, MixEnum.Phoenix2]).InWords(reach));
        Assert.Equal("100 to 9,999 on any mix", new PqlWords(L, Enum.GetValues<MixEnum>()).InWords(reach));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void EveryFieldAndEveryBadgeHasItsWords()
    {
        var fields = PqlFieldWords.OfTheReader(L);

        Assert.Equal(33, fields.Count);
        Assert.All(fields, field => Assert.True(field is { Name.Length: > 0, Holds.Length: > 0 } && field.Name != field.Field));
        var twists = new[] { "Twist 90", "Over-90 Twists", "Close Twists", "Far Twists" };
        Assert.All(BadgeLabels.KnownBadges.Select(BadgeLabels.DisplayName).Except(twists),
            badge => Assert.NotNull(PqlBadgeWords.Of(badge, L)));
    }
}
