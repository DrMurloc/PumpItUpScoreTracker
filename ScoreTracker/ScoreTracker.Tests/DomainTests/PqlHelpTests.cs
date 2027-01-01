using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PqlHelpTests
{
    private static readonly AMixToFilter Phoenix2 = new AMixToFilter()
        .With("Good Night S20", chart => chart.WithBpm(150, 150).WithNoteCount(900).Lasting(110).WithArtist("Yahpp")
                .WithChannel(Channel.Original).WithAddedIn("1.00.0"), ["Twists", "Bracket Twists"], TierListCategory.Hard,
            TierListCategory.Easy, scoringLevel: 20.6, nps: 9.5m, best: AMixToFilter.Pass("AA", 960_000, PhoenixPlate.TalentedGame, 10))
        .With("Good Night S21", chart => chart.WithBpm(150, 150).WithNoteCount(1000).Lasting(110).WithArtist("Yahpp")
                .WithChannel(Channel.Original).WithAddedIn("1.00.0"), ["Brackets"], TierListCategory.Medium,
            scoringLevel: 21.0, nps: 10.5m)
        .With("Good Night - FULL SONG - S22", chart => chart.WithBpm(150, 200).WithNoteCount(1800).Lasting(210)
                .WithSongType(SongType.FullSong).WithArtist("Yahpp").WithChannel(Channel.Original)
                .WithAddedIn("1.03.0"), ["Runs", "Twists"], scoringLevel: 22.4, isToDo: true)
        .With("Love Witch S20", chart => chart.WithBpm(180, 180).WithNoteCount(1100).Lasting(130)
                .WithArtist("BanYa").WithChannel(Channel.KPop).WithAddedIn("1.01.0"), ["Drills"],
            TierListCategory.VeryHard, scoringLevel: 20.0, nps: 11m,
            best: AMixToFilter.Broken("A", 910_000, 40))
        .With("Love Witch D20", chart => chart.WithBpm(180, 180).WithNoteCount(1200).Lasting(130)
                .WithArtist("BanYa").WithChannel(Channel.KPop).WithAddedIn("1.01.0"), ["Twists"],
            TierListCategory.Easy, scoringLevel: 20.9, nps: 11.5m)
        .With("Bee S17", chart => chart.WithBpm(160, 160).WithNoteCount(830).Lasting(88).WithArtist("BanYa")
                .WithSongType(SongType.Remix).WithChannel(Channel.WorldMusic).WithAddedIn("1.00.0"),
            ["Hands", "Drills"], TierListCategory.Medium, scoringLevel: 18.8, nps: 9.8m,
            best: AMixToFilter.Pass("SS", 980_000, PhoenixPlate.MarvelousGame, 7), isFavorite: true)
        .With("Bee D22", chart => chart.WithBpm(160, 160).WithNoteCount(1300).Lasting(88).WithArtist("BanYa").WithStepArtist("EXC")
            .WithSongType(SongType.Remix).WithChannel(Channel.WorldMusic).WithAddedIn("1.00.0"), ["Twists"])
        .With("Destrier D29", chart => chart.WithArtist("Unknown").Lasting(120).WithOriginalMix(MixEnum.Phoenix))
        .With("Conflict S26", chart => chart.WithArtist("Siromaru").Lasting(125).WithOriginalMix(MixEnum.Phoenix))
        .With("Gargoyle CoOp3", chart => chart.WithArtist("SHK").Lasting(100).WithOriginalMix(MixEnum.Phoenix));

    private static readonly AMixToFilter WithALife = new AMixToFilter()
        .With("Bee S17", chart => chart.WithOriginalMix(MixEnum.Prex3), isToDo: true)
        .Was("Bee S17", MixEnum.Prex3, 9, LegacySlot.Crazy).Was("Bee S17", MixEnum.XX, 16, best: AMixToFilter.Pass("A"))
        .Was("Bee S17", MixEnum.Phoenix, 16)
        .With("Love Witch S21", chart => chart.WithOriginalMix(MixEnum.Phoenix), best: AMixToFilter.Pass("AA", 950_000))
        .Was("Love Witch S21", MixEnum.Phoenix, 22)
        .With("Odin S22", chart => chart.WithNoteCount(1200));

    private static PqlHelp WithEveryMix(string textWithACaret, bool isSignedIn = true, AMixToFilter? mix = null)
    {
        return (mix ?? WithALife).HelpAt(textWithACaret, isSignedIn, question => question with { OffersEveryMix = true });
    }

    private static string[] Rows(PqlHelp help)
    {
        return RowsIn(help).Select(offer => offer.Main).ToArray();
    }

    private static PqlHelpOffer[] RowsIn(PqlHelp help)
    {
        return (help.List?.Groups ?? []).SelectMany(group => group.Offers)
            .Where(offer => offer.Kind is not (PqlOfferKind.AllFields or PqlOfferKind.Guide)).ToArray();
    }

    private static PqlHelpOffer Row(PqlHelp help, string main)
    {
        return RowsIn(help).Single(offer => offer.Main == main);
    }

    private static string? Lit(PqlHelp help)
    {
        return RowsIn(help).SingleOrDefault(offer => offer.Id == help.List!.Lit)?.Main;
    }

    [Theory]
    [Trait("Verifies", "PQL-016")]
    [InlineData("level = S20 and pas", "level = S20", 2, "pas")]
    [InlineData("level between S20-", "", 10, "level between S20-")]
    [InlineData("songType in ('Remix'", "songType in ('Remix')", 2, "")]
    [InlineData("level = S20 and mkae = 5 and bpm > 150", "level = S20 and bpm > 150", 1, "mkae = 5")]
    [InlineData("level = S20 not passed", "level = S20 and passed = false", 1, "")]
    [InlineData("(level = S20 or mkae) and passed = false", "level = S20 and passed = false", 1, "mkae")]
    [InlineData("level = S20 and", "level = S20", 2, "")]
    [InlineData("", "", 10, "")]
    public void WhatIsNotFinishedCountsAsIfItWereNotThere(string text, string whole, int charts, string leftOut)
    {
        var help = Phoenix2.Help(text, text.Length);

        Assert.Equal(whole, help.Whole);
        Assert.Equal(charts, help.Count);
        Assert.Equal(leftOut, help.LeftOut);
    }

    [Theory]
    [Trait("Verifies", "PQL-016")]
    [InlineData("songType in ('Remix'", ")")]
    [InlineData("songType in ('Remix", "')")]
    [InlineData("((level = S20", "))")]
    [InlineData("level = S20", "")]
    public void WhatIsStillOpenSaysWhatClosesIt(string text, string ahead)
    {
        Assert.Equal(ahead, Phoenix2.Help(text, text.Length).Ahead);
    }

    [Theory]
    [Trait("Verifies", "PQL-016")]
    [InlineData("bpm > 20|", true)]
    [InlineData("song contains 'lo|", true)]
    [InlineData("song contains lo|", true)]
    [InlineData("level = S2|", true)]
    [InlineData("level = S|", true)]
    [InlineData("level = S20 and scoringLevel = 21|", true)]
    [InlineData("s20-2|", true)]
    [InlineData("level between S20-S2|", true)]
    [InlineData("level between 20-2|", true)]
    [InlineData("level between S2|", true)]
    [InlineData("level between S2-S20|", false)]
    [InlineData("level between S20-S22|", false)]
    [InlineData("level = S20|", false)]
    [InlineData("bpm > 20 |", false)]
    [InlineData("nps = 9.5|", false)]
    [InlineData("song contains 'lo'|", false)]
    [InlineData("songType = 'Remix'|", false)]
    [InlineData("|bpm > 20", false)]
    public void ANumberOrANameAtTheCaretMayStillGoOn(string text, bool mayGoOn)
    {
        Assert.Equal(mayGoOn, Phoenix2.HelpAt(text).MayGoOn);
    }

    [Fact]
    [Trait("Verifies", "PQL-016")]
    public void NothingGoesOnOnceNobodyIsInTheField()
    {
        Assert.False(Phoenix2.Help("bpm > 20").MayGoOn);
    }

    [Fact]
    [Trait("Verifies", "PQL-016")]
    public void EveryLevelIsCountedAsItIsLeftAndAsAnotherLevelWouldBringIt()
    {
        var help = Phoenix2.Help("level = S20 and passed = false");

        var levels = help.Levels.ToDictionary(level => $"{level.Level.Side.GetShortHand()}{level.Level.Number}");
        Assert.Equal(["S17", "S20", "S21", "S22", "S26", "D20", "D22", "D29", "CoOp3"], levels.Keys);
        Assert.Equal((1, 1, true), (levels["S20"].Charts, levels["S20"].WhateverTheLevel, levels["S20"].IsNamed));
        Assert.Equal((0, 1, false), (levels["S21"].Charts, levels["S21"].WhateverTheLevel, levels["S21"].IsNamed));
        Assert.Equal((0, 0, false), (levels["S17"].Charts, levels["S17"].WhateverTheLevel, levels["S17"].IsNamed));
    }

    [Fact]
    [Trait("Verifies", "PQL-016")]
    public void TheAnswerSaysWhatEachPieceIs()
    {
        var pieces = Phoenix2.Help("level = S20 and (bpm >= 180 or D20) or xyzzy").Pieces;

        Assert.Equal("level = S20 and (bpm >= 180 or D20) or xyzzy", string.Concat(pieces.Select(piece => piece.Text)));
        Assert.Equal(
        [
            ("level", PqlInk.Field), ("=", PqlInk.Sign), ("S20", PqlInk.Level), ("and", PqlInk.Joiner),
            ("(", PqlInk.Bracket), ("bpm", PqlInk.Field), (">=", PqlInk.Sign), ("180", PqlInk.Value),
            ("or", PqlInk.Joiner), ("D20", PqlInk.Level), (")", PqlInk.Bracket), ("or", PqlInk.Joiner),
            ("xyzzy", PqlInk.Unknown)
        ], pieces.Where(piece => piece.Ink != PqlInk.Space).Select(piece => (piece.Text, piece.Ink)));
        Assert.Equal([ChartTypeCategory.Single, ChartTypeCategory.Double],
            pieces.Where(piece => piece.Side != null).Select(piece => piece.Side!.Value));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void AnEmptyFilterStartsWithTheTenFieldsAndFiltersThatAreReady()
    {
        var help = Phoenix2.HelpAt("|", how: question => question with { Recent = ["level = S20", "debut = true"] });

        Assert.Equal(["level", "passed", "songType", "grade", "skill", "bpm", "song", "version", "channel", "savedIn"],
            help.List!.Groups[0].Offers.Select(offer => offer.Main));
        Assert.Equal(
        [
            "level between S20-S23 and passed = false 3", "version = '1.03.0' and played = false 1",
            "savedIn = 'To Do' and passed = false 1"
        ], help.List.Groups[1].Offers.Select(offer => $"{offer.Main} {offer.Count}"));
        Assert.Equal(["level = S20", "debut = true"], help.List.Groups[2].Offers.Select(offer => offer.Main));
        Assert.Equal([PqlOfferKind.AllFields, PqlOfferKind.Guide],
            help.List.Groups[3].Offers.Select(offer => offer.Kind));
        Assert.Equal("level between S20-S23", help.Example);
        Assert.Equal("level", Lit(help));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void SomebodyWhoIsNotSignedInSeesNothingAboutThem()
    {
        var help = Phoenix2.HelpAt("|", isSignedIn: false);

        Assert.Equal(
            ["level", "songType", "skill", "bpm", "song", "version", "channel", "passDifficulty", "artist", "duration"],
            help.List!.Groups[0].Offers.Select(offer => offer.Main));
        Assert.Equal(["debut = true"], help.List.Groups[1].Offers.Select(offer => offer.Main));
        Assert.Equal(19, help.AllFields);
        Assert.Null(Phoenix2.HelpAt("passed |", isSignedIn: false).List);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void OverTheMixesTheFirstFieldsAndTheReadyFiltersAskAboutAChartsLifeToo()
    {
        var help = WithEveryMix("|");

        Assert.Equal(["level", "passed", "songType", "grade", "bpm", "version", "onMix", "passedOn", "savedIn"],
            help.List!.Groups[0].Offers.Select(offer => offer.Main).Union(["bpm", "version"]).OrderBy(name =>
                Array.IndexOf(["level", "passed", "songType", "grade", "skill", "bpm", "version", "onMix", "passedOn", "savedIn"], name)));
        Assert.Equal(
        [
            "level between S20-S23 and passed = false 1", "passedOn = 'XX' and passed = false 1", "change = 'Uprated' 1",
            "savedIn = 'To Do' and passed = false 1"
        ], help.List.Groups[1].Offers.Select(offer => $"{offer.Main} {offer.Count}"));

        help = WithEveryMix("|", isSignedIn: false);
        Assert.Equal(["level", "songType", "song", "artist", "onMix", "debutMix"],
            help.List!.Groups[0].Offers.Select(offer => offer.Main));
        Assert.Equal(["level between 15-17 and songType = 'Arcade' 1", "change = 'Uprated' 1", "debutMix < 'Exceed' 1"],
            help.List.Groups[1].Offers.Select(offer => $"{offer.Main} {offer.Count}"));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void WhereAChartHasBeenAndWhatAMixDidToItAreOfferedWithWhatTheyMean()
    {
        (string, int, string?)[] Said(string text) => RowsIn(WithEveryMix(text))
            .Select(row => (row.Main, row.Count!.Value, row.Says?.Pql.FirstOrDefault() ?? row.Says?.Says.ToString())).ToArray();

        Assert.Equal([("'Phoenix 2'", 3, "2026"), ("'Phoenix'", 2, "2023"), ("'XX'", 1, "2019"), ("'Prex 3'", 1, "2003")],
            Said("onMix = |"));
        Assert.Equal(
        [
            ("'Phoenix 2'", 1, "2026"), ("'Phoenix'", 0, "2023"), ("'XX'", 1, "2019"), ("'Prex 3'", 0, "2003"),
            ("none", 1, "Nowhere")
        ], Said("passedOn = |"));
        Assert.Equal([("'Downrated'", 1, "Downrated"), ("'Uprated'", 1, "Uprated"), ("none", 1, "NothingChanged")],
            Said("change = |").OrderBy(row => row.Item1, StringComparer.Ordinal));
        Assert.Equal(["S", "S16", "S17", "S21", "S22", "16", "17", "21", "22", "Crazy"], Rows(WithEveryMix("everLevel = |")));
        Assert.Equal(1, Row(WithEveryMix("everLevel = |"), "S16").Count);
        Assert.Equal(["S", "S17", "S21", "S22", "17", "21", "22"], Rows(WithEveryMix("level = |")));
    }

    [Theory]
    [Trait("Verifies", "PQL-017")]
    [Trait("Verifies", "PQL-018")]
    [InlineData("gone|", "onMix <> 'Phoenix 2'")]
    [InlineData("nowhere|", "passedOn = none")]
    [InlineData("rerated|", "change in ('Uprated', 'Downrated')")]
    [InlineData("came back|", "change = 'Back'")]
    [InlineData("elsewhere|", "passedOn")]
    [InlineData("history|", "everLevel")]
    public void WhatPeopleCallItLeadsToTheWordsAboutALife(string typed, string first)
    {
        Assert.Equal(first, Rows(WithEveryMix(typed))[0]);
        Assert.DoesNotContain(Rows(WithALife.HelpAt(typed)), row => row.StartsWith(first.Split(' ')[0], StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "PQL-027")]
    public void OverSeveralMixesTheLevelsAndTheNumbersAreThoseOfTheMixesTheChartsAreReadOn()
    {
        var older = new AMixToFilter()
            .With("Bee S17").Was("Bee S17", MixEnum.Prex3, 9, LegacySlot.Crazy).Was("Bee S17", MixEnum.XX, 16)
            .With("Hypnosis S15").Was("Hypnosis S15", MixEnum.Prex3, 7, LegacySlot.Crazy)
            .LookingAt(MixEnum.Prex3, MixEnum.XX);

        Assert.Equal(["S", "S16", "16", "Crazy"], Rows(WithEveryMix("level = |", mix: older)));
        Assert.Equal([(new FilterLevel(ChartTypeCategory.Single, 16), 1, true)],
            older.Help("level = S16").Levels.Select(level => (level.Level, level.Charts, level.IsNamed)));
        Assert.Equal([("level = S16", 1), ("level = Crazy7", 1), ("level = Crazy9", 0), ("", 2)],
            new[] { "level = S16", "level = Crazy7", "level = Crazy9", "" }.Select(text => (text, older.Help(text).Count)));
    }

    [Fact]
    [Trait("Verifies", "PQL-011")]
    [Trait("Verifies", "PQL-022")]
    public void WhereNobodyHasToBeSignedInWhatAsksAboutThePlayerIsLeftOutAndSaid()
    {
        PqlHelp Help(string text, int? caret = null) => Phoenix2.Help(text, caret, isSignedIn: false,
            how: question => question with { NeedsThePlayer = false });

        var help = Help("level between S20-S22 and (passed = false or grade >= 'AA')");

        Assert.Null(help.Wrong);
        Assert.True(help.IsWhole);
        Assert.Equal(Help("level between S20-S22").Count, help.Count);
        Assert.Equal((PqlSays.IsAboutYou, "passed grade"), (help.Surprise!.Says.Says, string.Join(' ', help.Surprise.Says.Pql)));
        Assert.Empty(help.Surprise.Mends);
        Assert.Equal(["level between S20-S22"], help.Conditions.Select(condition => condition.Text));
        Assert.Equal((10, PqlSays.IsAboutYou), (Help("passed = false").Count, Help("passed = false").Surprise!.Says.Says));
        Assert.DoesNotContain(RowsIn(Help("", 0)), row => row.Field == "passed");
        Assert.Equal(PqlSays.IsAboutYou, Phoenix2.Help("passed = false", isSignedIn: false).Wrong!.Says.Says);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void AMixLeavesOutWhatItNeverGivesAndWhatNoneOfItsChartsHas()
    {
        var xx = new AMixToFilter(MixEnum.XX).With("Good Night S20", "Bee D17").Help("", 0,
            how: question => question with { Search = "" });

        var names = xx.Fields!.Fields.Select(field => field.Name).ToArray();
        Assert.Contains("grade", names);
        Assert.Contains("passed", names);
        Assert.All(new[] { "plate", "score", "countsIn", "bpm", "passDifficulty", "skill", "channel" },
            name => Assert.DoesNotContain(name, names));
        Assert.Equal(xx.Fields.All, xx.AllFields);
    }

    [Theory]
    [Trait("Verifies", "PQL-017")]
    [InlineData("level = S20 and |", new[] { "level", "passed", "songType", "grade", "skill", "bpm", "song", "version", "channel", "savedIn", "(", "not" })]
    [InlineData("not |", new[] { "level", "passed", "songType", "grade", "skill", "bpm", "song", "version", "channel", "savedIn", "(" })]
    [InlineData("level |", new[] { "=", "<>", "between", ">=", ">", "in", "<=", "<", "notin" })]
    [InlineData("song |", new[] { "=", "<>", "in", "notin", "contains", "notcontains", "like", "notlike" })]
    [InlineData("passed |", new[] { "=", "<>", "= true", "= false" })]
    [InlineData("bpm 18|", new[] { "= 18", ">= 18", "<= 18" })]
    [InlineData("song lo|", new[] { "contains 'lo'", "= 'Love Witch'" })]
    [InlineData("bpm at l|", new[] { ">=" })]
    [InlineData("songType = |", new[] { "'Arcade'", "'Remix'", "'Full Song'" })]
    [InlineData("passDifficulty = |", new[] { "'Underrated'", "'Very Hard'", "'Hard'", "'Medium'", "'Easy'", "'Very Easy'", "'Overrated'", "none" })]
    [InlineData("song = |", new string[0])]
    [InlineData("song = goo|", new[] { "contains 'goo'", "'Good Night'", "'Good Night - FULL SONG -'" })]
    [InlineData("artist = |", new[] { "'BanYa'", "'Yahpp'", "'Siromaru'", "'SHK'" })]
    [InlineData("level = S20 |", new string[0])]
    [InlineData("level = S20 an|", new[] { "and" })]
    [InlineData("level = S20 pas|", new[] { "and passed", "and passDifficulty" })]
    [InlineData("no remix|", new[] { "songType <> 'Remix'" })]
    [InlineData("not pas|", new[] { "passed = false", "passed", "passDifficulty" })]
    [InlineData("no |", new[] { "passed = false", "played = false", "level <> CoOp", "songType <> 'Remix'", "debut = false" })]
    public void AtEveryPlaceTheListHoldsWhatCanStandThere(string text, string[] rows)
    {
        Assert.Equal(rows, Rows(Phoenix2.HelpAt(text)));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void OnAPhoneTheTwoAnswersComeFirstAndWhatIsNextIsAListOfItsOwn()
    {
        Assert.Equal(["= true", "= false", "=", "<>"],
            Rows(Phoenix2.HelpAt("passed |", how: question => question with { IsFinger = true })));
        Assert.Equal(["and", "or", ",", ")"],
            Rows(Phoenix2.HelpAt("(level = S20 |", how: question => question with { IsFinger = true })));
        Assert.Equal(["and", "or", ","],
            Rows(Phoenix2.HelpAt("level = S20 |", how: question => question with { Asked = PqlWish.List })));
        Assert.Equal(["and", "or", ","],
            Rows(Phoenix2.HelpAt("level = S20|", how: question => question with { Asked = PqlWish.WhatComesNext })));
        Assert.Equal("skill in ('Twists', ",
            Row(Phoenix2.HelpAt("skill = 'Twists' |", how: question => question with { IsFinger = true }), ",").Text);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void LevelsStandSideBySideAndThenTheNumbersForBothSides()
    {
        var groups = Phoenix2.HelpAt("level = |").List!.Groups;

        Assert.Equal([PqlSays.Singles, PqlSays.Doubles, PqlSays.CoOps, PqlSays.EitherSide],
            groups.Select(group => group.Title!.Says));
        Assert.Equal(["S", "S17", "S20", "S21", "S22", "S26"], groups[0].Offers.Select(offer => offer.Main));
        Assert.Equal(["CoOp", "CoOp3"], groups[2].Offers.Select(offer => offer.Main));
        Assert.Equal(["17", "20", "21", "22", "26", "29"], groups[3].Offers.Select(offer => offer.Main));
        Assert.Equal(6, groups[0].Offers[0].Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void ARowTakesThePlaceOfTheWordAtTheCaretAndLeavesTheRest()
    {
        var row = Row(Phoenix2.HelpAt("level = S20 and so| and passed = false"), "songType");

        Assert.Equal("level = S20 and songType and passed = false", row.Text);
        Assert.Equal("level = S20 and songType".Length + 1, row.Caret);
        Assert.Equal("level = S21 and passed = false",
            Row(Phoenix2.HelpAt("level = | and passed = false"), "S21").Text);
    }

    private static readonly AMixToFilter Prex3 = new AMixToFilter(MixEnum.Prex3)
        .With("Bee S9", chart => chart.WithSlot(LegacySlot.Crazy), scoringLevel: 9.4)
        .With("Bee S6", chart => chart.WithSlot(LegacySlot.Hard))
        .With("Slam D6", chart => chart.WithArtist("SLAM & Nato").WithStepArtist("FEFEMZ"));

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void OnAMixFromBeforeExceedTheNamesOfItsLevelsStandBehindTheNumbers()
    {
        PqlHelp At(string text) => Prex3.HelpAt(text, how: question => question with { OffersEveryMix = true });
        var groups = At("level = |").List!.Groups;

        Assert.Equal([PqlSays.Singles, PqlSays.Doubles, PqlSays.EitherSide, PqlSays.BeforeExceed],
            groups.Select(group => group.Title!.Says));
        Assert.Equal([("Hard", 1), ("Crazy", 1)], groups[3].Offers.Select(offer => (offer.Main, offer.Count!.Value)));
        Assert.Equal("level = Crazy ", groups[3].Offers[1].Text);
        Assert.DoesNotContain("Crazy", Rows(At("level >= |")));
        Assert.Equal(["level = Crazy9"], Rows(At("crazy 9|")));
        Assert.Equal(["level = Crazy"], Rows(At("cra|")));
        Assert.Equal(["Hard 6", "Crazy 9"], Prex3.Help("", how: question => question with
        {
            Search = "", Opened = "level", OffersEveryMix = true
        }).Fields!.Fields[0].Inside!.Example!.Levels);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix2, MixEnum.Fiesta)]
    [Trait("Verifies", "PQL-027")]
    public void AShortNameStaysEnoughWhereAnOlderMixHasOneLikeIt(params MixEnum[] mixes)
    {
        var bee = new AMixToFilter().WithVersionsOn(MixEnum.Fiesta, "1.03")
            .With("Bee S17", chart => chart.WithAddedIn("1.03.0")).LookingAt(mixes);

        var version = bee.Help("", how: question => question with { Search = "", Opened = "version", OffersEveryMix = true })
            .Fields!.Fields.Single(field => field.Name == "version");

        Assert.Equal("1.03", version.Inside!.IsEnough);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void WhoMadeItAndWhereItCameOutAreOfferedLikeAnyOtherName()
    {
        var mix = new AMixToFilter()
            .With("1949 D28", chart => chart.WithStepArtist("FEFEMZ & EXC").WithArtist("SLAM").WithOriginalMix(MixEnum.Nx2))
            .With("Bee S17", chart => chart.WithStepArtist("EXC").WithArtist("BanYa").WithOriginalMix(MixEnum.Phoenix));
        PqlHelp At(string text) => mix.HelpAt(text, how: question => question with { OffersEveryMix = true });

        Assert.Equal([("'EXC'", 2), ("'FEFEMZ'", 1), ("'FEFEMZ & EXC'", 1)],
            RowsIn(At("stepArtist = |")).Select(row => (row.Main, row.Count!.Value)));
        Assert.Equal(["contains 'max'", "'MAX'"], Rows(At("artist = max|")));
        Assert.Equal([("'Phoenix'", "2023"), ("'NX2'", "2007")],
            RowsIn(At("debutMix = |")).Select(row => (row.Main, row.Says!.Pql[0])));
        Assert.Equal(["stepArtist contains 'fef'"], Rows(At("fef|")));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void WhoeverHasNoToggleIsOfferedNoneOfTheNewWordsAndCanStillReadThem()
    {
        string[] rows = [..Rows(Prex3.HelpAt("level = |")), ..Rows(Prex3.HelpAt("artist = |")),
            ..Rows(Prex3.HelpAt("stepArtist = |")), ..Rows(Prex3.HelpAt("debutMix = |")), ..Rows(Prex3.HelpAt("cra|")),
            ..Rows(Prex3.HelpAt("crazy 9|")), ..Rows(Prex3.HelpAt("fef|")), ..Rows(Prex3.HelpAt("step|")),
            ..Rows(Prex3.HelpAt("artist = nato|")), ..Rows(Prex3.HelpAt("onMix = |")), ..Rows(Prex3.HelpAt("everLevel = |")),
            ..Rows(Prex3.HelpAt("change = |")), ..Rows(Prex3.HelpAt("passedOn = |")), ..Rows(Prex3.HelpAt("uprat|"))];
        var fields = Prex3.Help("", how: question => question with { Search = "" }).Fields!.Fields;

        Assert.Equal(["S", "S6", "S9", "D", "D6", "6", "9", "'Test Artist'", "'SLAM & Nato'", "contains 'nato'", "'SLAM & Nato'"], rows);
        Assert.DoesNotContain(fields, field => field.Name is "stepArtist" or "debutMix" or "scoringLevel" or "passedOn" ||
                                               field.Group == PqlFieldGroup.Mixes);
        Assert.Equal((1, "level = Crazy9"), (Prex3.Help("crazy 9").Count, Prex3.Help("crazy 9").Whole));
        Assert.Equal(1, Prex3.Help("stepArtist = 'FEFEMZ' and artist = 'MAX' and debutMix = 'Prex 3'").Count);
        Assert.Equal(1, WithALife.Help("passedOn = 'XX' and everLevel = Crazy9 and change = 'Uprated' and onMix = 'Prex 3'").Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void RoundNumbersComeWithTheLowestAndTheHighestThereIs()
    {
        var help = Phoenix2.HelpAt("bpm >= |");

        Assert.All(RowsIn(help), row => Assert.Equal(0, int.Parse(row.Main) % 10));
        Assert.Equal(PqlSays.ReachesFromTo, help.List!.Hint!.Says);
        Assert.Equal([150m, 200m], help.List.Hint.Numbers);
        Assert.Equal(["1:28", "3:30"], Phoenix2.HelpAt("duration < |").List!.Hint!.Pql);
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void AListIsTickedAndEitherJoinerClosesIt()
    {
        var help = Phoenix2.HelpAt("songType in ('Remix', |");

        Assert.Equal([("'Arcade'", false), ("'Remix'", true), ("'Full Song'", false)],
            RowsIn(help).Select(row => (row.Main, row.IsTicked!.Value)));
        Assert.Equal("songType in ('Remix', 'Full Song'", Row(help, "'Full Song'").Text);
        Assert.Equal("songType in (", Row(help, "'Remix'").Text);
        Assert.Equal(["songType in ('Remix') and ", "songType in ('Remix') or "],
            help.Next.Select(joiner => joiner.Text));
        Assert.All(RowsIn(Phoenix2.HelpAt("songType = |")), row => Assert.Null(row.IsTicked));
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    public void RisesMarksAreOfferedByTheirOwnNames()
    {
        var rise = new AMixToFilter(MixEnum.Rise).With("Odin HD12", best: AMixToFilter.Pass(plate: PhoenixPlate.UltimateGame))
            .With("Bee S7");

        Assert.Equal(["'PG'", "'FC'", "'NM'", "none"], Rows(rise.HelpAt("plate = |")));
        Assert.Equal(1, Row(rise.HelpAt("plate = |"), "'FC'").Count);
        Assert.Equal("plate in ('FC', 'PG'", Row(rise.HelpAt("plate in ('FC', |"), "'PG'").Text);
        Assert.Equal(["type = 'Single'", "type = 'Half-Double'"],
            new[] { "'Single'", "'Half-Double'" }.Select(type => Row(rise.HelpAt("type = |"), type).Text!.Trim()));
    }

    [Theory]
    [Trait("Verifies", "PQL-017")]
    [InlineData(true)]
    [InlineData(false)]
    public void EveryMixHasAnAnswerForEverybody(bool isSignedIn)
    {
        foreach (var mix in Enum.GetValues<MixEnum>())
        foreach (var facts in new[]
                 {
                     new AMixToFilter(mix), new AMixToFilter(mix).With("Bee S17", "Bee D20", "Odin HD20", "Odin CoOp2")
                 })
        foreach (var text in new[]
                 {
                     "|", "level = |", "level = S20 and |", "version = |", "plate = |", "skill in (|", "20|", "bee|",
                     "song = |", "bpm > |"
                 })
        {
            var help = facts.HelpAt(text, isSignedIn, question => question with { Search = "", Opened = "level" });

            Assert.Equal(help.AllFields, help.Fields!.Fields.Count);
            Assert.All(RowsIn(help).Where(row => row is { Count: not null, Text: not null }),
                row => Assert.Equal(row.Count, facts.Help(row.Text!, isSignedIn: isSignedIn).Count));
        }
    }

    [Fact]
    [Trait("Verifies", "PQL-012")]
    [Trait("Verifies", "PQL-016")]
    public void WhateverIsTypedIsAnsweredWithEveryLetter()
    {
        string[][] parts =
        [
            ["level", "bpm", "song", "skill", "passed"], ["=", ">", "<>", "contains", "in (", "between"],
            ["S20", "20-22", "love", "Twists", "'or", "'and'", "')'", ")", "or", "none"], ["and", "or", "\n", ",", ";", ")"]
        ];
        string[] gaps = [" ", " ", " ", ""];
        var random = new Random(637);
        var wrong = new List<string>();

        for (var i = 0; i < 150; i++)
        {
            var text = string.Concat(Enumerable.Range(0, 9).Select(place =>
            {
                var words = parts[random.Next(8) == 0 ? random.Next(parts.Length) : place % parts.Length];
                return words[random.Next(words.Length)] + gaps[random.Next(gaps.Length)];
            }));
            var typed = Enumerable.Range(1, text.Length).Select(letters => text[..letters]);
            wrong.AddRange(typed.Select(WhatGoesWrongWith).OfType<string>().Take(1));
        }

        Assert.Empty(wrong);
    }

    [Theory]
    [Trait("Verifies", "PQL-017")]
    [InlineData("song > or|")]
    [InlineData("artist < and|")]
    [InlineData("level contains 'x' or|")]
    [InlineData("song> )|")]
    [InlineData("song> a)|")]
    [InlineData("song between love and n|")]
    [InlineData("songType between 'Arcade' and r|")]
    public void BehindASignTheFieldDoesNotTakeNothingIsOffered(string text)
    {
        Assert.Empty(RowsIn(Phoenix2.HelpAt(text)));
    }

    [Fact]
    [Trait("Verifies", "PQL-016")]
    public void AFilterAsLongAsOneMayBeIsStillAnswered()
    {
        var longest = $"song contains '{new string('x', 984)}'";

        var behindIt = Phoenix2.Help(longest, longest.Length, how: asked => asked with { Asked = PqlWish.WhatComesNext });
        var inTheFields = Phoenix2.Help(longest, longest.Length, how: asked => asked with { Search = "", Opened = "passed" });

        Assert.Equal((1000, longest, true), (longest.Length, behindIt.Whole, behindIt.IsWhole));
        Assert.Empty(RowsIn(behindIt));
        Assert.Empty(inTheFields.Fields!.Fields.Single(field => field.Name == "passed").Inside!.Signs.Groups);
    }

    private static string? WhatGoesWrongWith(string text)
    {
        try
        {
            var kept = Phoenix2.Help(text, text.Length, how: asked => asked with { Before = text[..^1] }).Whole;
            var again = Phoenix2.Read(kept);
            return again.IsFine && again.Kept == kept
                ? null
                : $"{text}: {kept} is kept, and read as {again.Kept}";
        }
        catch (Exception thrown)
        {
            return $"{text}: {thrown.Message}";
        }
    }

    [Theory]
    [Trait("Verifies", "PQL-018")]
    [InlineData("s20-22|", new[] { "level between S20-S22" })]
    [InlineData("20|", new[] { "level = 20", "level = S20", "level = D20", "scoringLevel >= 20" })]
    [InlineData("s2|", new[] { "level = S2", "level = S20", "level = S21", "level = S22", "level = S26" })]
    [InlineData("failed|", new[] { "played = true and passed = false" })]
    [InlineData("to do|", new[] { "savedIn = 'To Do'" })]
    [InlineData("good night|", new[] { "song = 'Good Night'", "song contains 'good night'" })]
    [InlineData("remix|", new[] { "songType = 'Remix'" })]
    [InlineData("so|", new[] { "songType", "song", "bpmChanges" })]
    [InlineData("length|", new[] { "duration" })]
    [InlineData("speed|", new[] { "bpm", "slowestBpm", "fastestBpm", "bpmChanges" })]
    [InlineData("twist|", new[] { "skill = 'Twists'", "skill = 'Bracket Twists'" })]
    [InlineData("love|", new[] { "song contains 'love'" })]
    [InlineData("'love'|", new[] { "song contains 'love'" })]
    [InlineData("chanel|", new[] { "channel" })]
    [InlineData("xyzzy|", new string[0])]
    public void AWordBringsUpWhatItCouldMean(string text, string[] rows)
    {
        Assert.Equal(rows, Rows(Phoenix2.HelpAt(text)));
    }

    [Fact]
    [Trait("Verifies", "PQL-018")]
    public void AFieldFoundByAnotherWordShowsTheWord()
    {
        PqlReadersWord[] inSpanish = [new("duration", "Duración", "Cuánto dura la canción")];

        Assert.Equal("Length", Row(Phoenix2.HelpAt("leng|"), "duration").Found!.Word);
        Assert.Equal("speed", Row(Phoenix2.HelpAt("speed|"), "bpm").Found!.Word);
        Assert.Null(Row(Phoenix2.HelpAt("dur|"), "duration").Found);
        Assert.Equal("Duración",
            Row(Phoenix2.HelpAt("duración|", how: question => question with { Fields = inSpanish }), "duration").Found!
                .Word);
        Assert.Equal("Length",
            Row(Phoenix2.HelpAt("length|", how: question => question with { Fields = inSpanish }), "duration").Found!
                .Word);
    }

    [Fact]
    [Trait("Verifies", "PQL-018")]
    public void AtMostTwelveRowsComeUpAndNothingSaysSo()
    {
        Assert.True(Rows(Phoenix2.HelpAt("s|")).Length <= 12);
        var nothing = Phoenix2.HelpAt("level = S20 and xyzzy|").List!;
        Assert.Equal((PqlSays.NothingHere, "xyzzy"), (nothing.Head!.Says, nothing.Head.Pql[0]));
    }

    [Fact]
    [Trait("Verifies", "PQL-019")]
    public void ARowThatFinishesAConditionCarriesTheNumberOfTheWholeFilter()
    {
        var help = Phoenix2.HelpAt("passed = false and skill = |");

        Assert.Equal(3, Row(help, "'Twists'").Count);
        Assert.Equal((0, true), (Row(help, "'Hands'").Count, Row(help, "'Hands'").LeadsNowhere));
        Assert.Equal("'Hands'", Rows(help).SkipLast(1).Last());
        Assert.Equal("'Twists'", Rows(help)[0]);
        Assert.Null(Row(Phoenix2.HelpAt("level |"), ">=").Count);
        Assert.Null(Row(Phoenix2.HelpAt("level between |"), "S20").Count);
        Assert.Equal(3, Row(Phoenix2.HelpAt("songType in ('Remix', |"), "'Full Song'").Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-019")]
    public void RowsKeepTheirPlacesWhileTheListIsOpen()
    {
        var before = RowsIn(Phoenix2.HelpAt("level = S20 and skill in (|")).Select(row => row.Id).SkipLast(1).Reverse()
            .ToArray();

        var after = Phoenix2.HelpAt("level = S20 and skill in ('Drills', |",
            how: question => question with { Open = before });

        Assert.Equal(before, RowsIn(after).Select(row => row.Id).SkipLast(1));
    }

    [Theory]
    [Trait("Verifies", "PQL-019")]
    [InlineData("level |", "=")]
    [InlineData("songType = |", "'Arcade'")]
    [InlineData("level = |", null)]
    [InlineData("level = S20|", null)]
    [InlineData("level = S2|", null)]
    [InlineData("so|", "songType")]
    [InlineData("speed|", "bpm")]
    [InlineData("20|", null)]
    [InlineData("s20-22|", "level between S20-S22")]
    [InlineData("level = S20 and skill = bra|", "'Bracket Twists'")]
    [InlineData("level = S20 and|", null)]
    [InlineData("xyzzy|", null)]
    public void EnterTakesTheFirstRowThatGoesOnFromTheLetters(string text, string? row)
    {
        Assert.Equal(row, Lit(Phoenix2.HelpAt(text)));
        if (!text.Contains("S2") && text.EndsWith(" |", StringComparison.Ordinal))
            Assert.Null(Lit(Phoenix2.HelpAt(text, how: question => question with { IsFinger = true })));
    }

    private static PqlHelp Press(string text, string word)
    {
        var from = text.IndexOf(word, StringComparison.Ordinal);
        return Phoenix2.Help(text, from + word.Length, how: question => question with
        {
            Pressed = new PqlHelpPlace(from, from + word.Length)
        });
    }

    [Theory]
    [Trait("Verifies", "PQL-020")]
    [InlineData("bpm = 160", "bpm", new[] { "noteCount", "nps", "bpm", "slowestBpm", "fastestBpm", "scoringLevel", "score", "recordedDays" })]
    [InlineData("bpm = 160", "=", new[] { "=", "<>", "between", ">=", ">", "in", "<=", "<", "notin" })]
    [InlineData("bpm = 160", "160", new[] { "160", "130", "140", "150", "170", "180", "190", "none" })]
    [InlineData("level = S20 and passed = false", "false", new[] { "true", "false" })]
    [InlineData("level = S20 and passed = false", "and", new[] { "and", "or" })]
    [InlineData("songType in ('Remix', 'Full Song')", "Remix", new[] { "'Arcade'", "'Remix'", "'Full Song'" })]
    [InlineData("(level = S20 or debut = true) and bpm > 1", "(", new[] { "( )", "level = S20 or debut = true" })]
    [InlineData("not passed = true", "not", new[] { "not", "passed = false", "passed = true" })]
    public void APressOnAWordListsWhatCouldStandThere(string text, string word, string[] rows)
    {
        var help = Press(text, word);

        Assert.Equal(rows, Rows(help));
        Assert.All(RowsIn(help), row => Assert.True(Phoenix2.Help(row.Text!).IsWhole, row.Text));
        Assert.All(RowsIn(help), row => Assert.Equal(row.Count, Phoenix2.Help(row.Text!).Count));
    }

    [Fact]
    [Trait("Verifies", "PQL-020")]
    public void ThePiecesOfTheConditionStandBesideItAndTheFilterWithoutIt()
    {
        var list = Press("level = S20 and passed = false", "level").List!;

        Assert.Equal([new PqlHelpPlace(0, 5), new PqlHelpPlace(6, 7), new PqlHelpPlace(8, 11)], list.Parts);
        Assert.Equal(new PqlHelpPlace(0, 5), list.Part);
        Assert.Equal(("passed = false", 8), (list.Without!.Text, list.Without.Count));
        Assert.Equal([new PqlHelpPlace(0, 5), new PqlHelpPlace(6, 13), new PqlHelpPlace(14, 17), new PqlHelpPlace(18, 21)],
            Press("level between S20-S22", "S22").List!.Parts);
    }

    [Fact]
    [Trait("Verifies", "PQL-020")]
    public void AnotherSignKeepsTheValueAndAsksForTheOtherEnd()
    {
        var between = Row(Press("level = S20", "="), "between");

        Assert.Equal(("level between S20-S20", PqlThen.Stays), (between.Text, between.Then));
        Assert.Equal("level = S20", Row(Press("level between S20-S22", "between"), "=").Text);
        Assert.Equal("level <= S22", Row(Press("level between S20-S22", "between"), "<=").Text);
        Assert.Equal("song like '%love%'", Row(Press("song contains 'love'", "contains"), "like").Text);
        Assert.DoesNotContain(">=", Rows(Press("level = S", "=")));
    }

    [Fact]
    [Trait("Verifies", "PQL-020")]
    public void WhatStandsThereNowIsMarkedAndAListTakesAsManyAsOneLikes()
    {
        Assert.True(Row(Press("level = S20", "S20"), "S20").IsTicked);
        Assert.Null(Row(Press("level = S20", "S20"), "S21").IsTicked);
        var list = Press("songType in ('Remix', 'Full Song')", "Full Song");
        Assert.Equal((true, "songType in ('Remix')"),
            (Row(list, "'Full Song'").IsTicked!.Value, Row(list, "'Full Song'").Text));
        Assert.Equal((false, PqlThen.Stays), (Row(list, "'Arcade'").IsTicked!.Value, Row(list, "'Arcade'").Then));
        Assert.Equal("level in (S20, S22)", Row(Press("level in (S20-S22)", "S20"), "S21").Text);
    }

    [Fact]
    [Trait("Verifies", "PQL-023")]
    public void EachConditionCarriesTheFilterWithoutItAndItsNumber()
    {
        var help = Phoenix2.Help("level between S20-S22 and passed = false and (debut = true or bpm = 160)");

        Assert.Equal(
        [
            ("level between S20-S22", "passed = false and (debut = true or bpm = 160)", 5),
            ("passed = false", "level between S20-S22 and (debut = true or bpm = 160)", 4),
            ("(debut = true or bpm = 160)", "level between S20-S22 and passed = false", 3)
        ], help.Conditions.Select(condition => (condition.Text, condition.Without, condition.CountWithout)));
        Assert.All(help.Conditions,
            condition => Assert.Equal(condition.CountWithout, Phoenix2.Help(condition.Without).Count));
        Assert.Equal(["level between S20-S22"], Phoenix2.Help("level between S20-S22 and pas").Conditions
            .Select(condition => condition.Text));
        Assert.Empty(Phoenix2.Help("").Conditions);
    }

    [Theory]
    [Trait("Verifies", "PQL-025")]
    [InlineData("remix", "songType", "Remix")]
    [InlineData("half", "type", "Half-Double")]
    [InlineData("duración", "duration", "Duración")]
    [InlineData("dura la canción", "duration", null)]
    [InlineData("notes", "noteCount", "notes")]
    [InlineData("bpm", "bpm", null)]
    public void AFieldIsFoundByItsNameItsMeaningAnotherWordOrAValue(string words, string field, string? why)
    {
        var found = Phoenix2.Help("", how: question => question with
        {
            Search = words, Fields = [new PqlReadersWord("duration", "Duración", "Cuánto dura la canción")]
        }).Fields!;

        Assert.Equal((field, why), (found.Fields[0].Name, found.Fields[0].Why));
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public void AnOpenFieldShowsWhatItHoldsReadyToBeAdded()
    {
        var mix = Phoenix2.Was("Good Night S21", MixEnum.Phoenix, 20);
        var help = mix.Help("level = S20 or debut = true", how: question => question with
        {
            Search = "", Opened = "bpm", OffersEveryMix = true
        });

        var fields = help.Fields!.Fields;
        Assert.Equal(33, fields.Count);
        Assert.Equal(
            [PqlFieldGroup.Chart, PqlFieldGroup.Mixes, PqlFieldGroup.Song, PqlFieldGroup.HowHard, PqlFieldGroup.You],
            fields.Select(field => field.Group).Distinct());
        Assert.Equal(["onMix", "debutMix", "everLevel", "change", "debut"],
            fields.Where(field => field.Group == PqlFieldGroup.Mixes).Select(field => field.Name));
        var bpm = fields.Single(field => field.Inside != null);
        Assert.Equal(("bpm", 3), (bpm.Name, bpm.Lacking));
        Assert.Equal((7, 10), (bpm.Inside!.Has, bpm.Inside.Of));
        Assert.Equal("Bee", bpm.Inside.Example!.Song);
        Assert.Equal(["S17"], bpm.Inside.Example.Levels);
        Assert.Equal(160m, Assert.IsType<PqlAsks>(bpm.Inside.Example.Means).Values[0].First!.Number);
        Assert.Equal("(level = S20 or debut = true) and bpm >= ",
            bpm.Inside.Signs.Groups[0].Offers.Single(sign => sign.Main == ">=").Text);
        var value = bpm.Inside.Values!.Groups[0].Offers.First(offer => offer.Count > 0);
        Assert.Equal($"(level = S20 or debut = true) and bpm = {value.Main} ", value.Text);
        Assert.Equal(value.Count, Phoenix2.Help(value.Text!).Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public void AFieldOpenedFromLettersTakesTheirPlace()
    {
        var help = Phoenix2.HelpAt("level = S20 and spe|", how: question => question with
        {
            Search = "spe", Opened = "bpm"
        });

        var bpm = help.Fields!.Fields.Single(field => field.Name == "bpm");
        Assert.Equal("level = S20 and bpm = ", bpm.Inside!.Signs.Groups[0].Offers[0].Text);
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public void AFactAboutThePlayerHasOneOfTheirOwnAsItsExample()
    {
        PqlHelpExample? Example(AMixToFilter mix) => mix.Help("", how: question => question with
        {
            Search = "", Opened = "grade"
        }).Fields!.Fields.Single(field => field.Name == "grade").Inside!.Example;

        Assert.Equal("Bee", Example(Phoenix2)!.Song);
        Assert.Null(Example(new AMixToFilter().With("Bee S17")));
        Assert.Equal(8, Phoenix2.Help("", isSignedIn: false, how: question => question with { Search = "" }).Fields!
            .MoreOnceSignedIn);
        Assert.Equal(9, Phoenix2.Help("", isSignedIn: false, how: question => question with
        {
            Search = "", OffersEveryMix = true
        }).Fields!.MoreOnceSignedIn);
    }

    [Fact]
    [Trait("Verifies", "PQL-025")]
    public void AChartsLifeIsItsOwnExample()
    {
        PqlAsked[] Example(string field) => Assert.IsType<PqlAsks>(WithALife.Help("", how: question => question with
        {
            Search = "", Opened = field, OffersEveryMix = true
        }).Fields!.Fields.Single(each => each.Name == field).Inside!.Example!.Means).Values.ToArray();

        Assert.Equal([new PqlAsked(new PqlAskedEnd("Prex 3"), new PqlAskedEnd("Phoenix 2"))], Example("onMix"));
        Assert.Equal(["Crazy9", "S16", "S17"], Example("everLevel").Select(level => level.First!.Text));
        Assert.Equal(["Uprated"], Example("change").Select(change => change.First!.Text));
    }

    [Theory]
    [Trait("Verifies", "PQL-025")]
    [InlineData("level = S20", "songType <> 'Remix'", "level = S20 and songType <> 'Remix'")]
    [InlineData("", "debut = true", "debut = true")]
    [InlineData("level = S20 or debut = true", "passed = false", "(level = S20 or debut = true) and passed = false")]
    [InlineData("level = S20", "debut = true or passed = false", "level = S20 and (debut = true or passed = false)")]
    [InlineData("debut = true and not (level = S20 and passed = true)", "bpm > 1", "debut = true and (not (level = S20 and passed = true)) and bpm > 1")]
    [InlineData("s20-22", "bpm >= ", "level between S20-S22 and bpm >= ")]
    public void AFilterIsAddedWithAndAndAnOrGetsItsBracketsFirst(string filter, string more, string joined)
    {
        Assert.Equal(joined, Phoenix2.Help(filter, how: question => question with { Add = more }).Text);
    }
}
