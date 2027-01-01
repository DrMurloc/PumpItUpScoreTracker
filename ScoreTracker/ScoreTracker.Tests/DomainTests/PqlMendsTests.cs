using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PqlMendsTests
{
    private static readonly AMixToFilter Phoenix2 = new AMixToFilter()
        .With("Good Night S20", chart => chart.WithBpm(150, 150).WithNoteCount(900).Lasting(120).WithArtist("Yahpp")
                .WithChannel(Channel.Original), ["Twists", "Brackets"], TierListCategory.Hard, scoringLevel: 21.0,
            nps: 12.5m, best: AMixToFilter.Pass("AA", 960_000, daysAgo: 10))
        .With("Good Night S21", chart => chart.WithBpm(150, 150).WithNoteCount(1000).Lasting(120).WithArtist("Yahpp")
            .WithChannel(Channel.Original), ["Brackets"], TierListCategory.Medium, scoringLevel: 21.4)
        .With("Good Night - FULL SONG - S22", chart => chart.WithBpm(150, 200).Lasting(210)
            .WithSongType(SongType.FullSong).WithArtist("Yahpp"), ["Runs"], scoringLevel: 22.4)
        .With("Love Witch D20", chart => chart.WithBpm(180, 180).WithNoteCount(1200).Lasting(130).WithArtist("BanYa")
            .WithChannel(Channel.KPop), ["Twists"], TierListCategory.Easy, scoringLevel: 20.9)
        .With("Bee S17", chart => chart.WithBpm(160, 160).WithNoteCount(830).Lasting(88).WithArtist("BanYa")
                .WithSongType(SongType.Remix).WithChannel(Channel.WorldMusic), ["Drills"], TierListCategory.Medium,
            best: AMixToFilter.Broken("A", 910_000, 40))
        .With("Bee D22", chart => chart.WithBpm(160, 160).Lasting(88).WithArtist("BanYa")
            .WithSongType(SongType.Remix).WithChannel(Channel.WorldMusic))
        .With("Conflict S26", chart => chart.Lasting(125))
        .With("Gargoyle CoOp3", chart => chart.Lasting(100));

    private static string[] Mends(PqlHelpProblem problem)
    {
        return problem.Mends.Select(mend => mend.Words == PqlMendWords.TakeItOut ? "take it out" : mend.Pql).ToArray();
    }

    [Theory]
    [Trait("Verifies", "PQL-021")]
    [InlineData("songType = 'Remixx'", PqlSays.HasNo, new[] { "songType", "'Remixx'" }, new[] { "'Remix'" })]
    [InlineData("channel = 'Twists'", PqlSays.BelongsTo, new[] { "'Twists'", "skill" }, new[] { "skill = 'Twists'" })]
    [InlineData("chanel = 'K-Pop'", PqlSays.NoSuchThing, new[] { "chanel" }, new[] { "channel" })]
    [InlineData("xyzzy", PqlSays.NoSuchThing, new[] { "xyzzy" }, new[] { "take it out" })]
    [InlineData("20", PqlSays.WhichSide, new string[0], new[] { "level = 20", "level = S20", "level = D20" })]
    [InlineData("180", PqlSays.NumberOfWhat, new[] { "180" }, new[] { "bpm >= 180", "bpm <= 180", "noteCount >= 180" })]
    [InlineData("level 20", PqlSays.WhatGoesBetween, new[] { "level", "20" }, new[] { "level = 20", "level >= 20", "level <= 20" })]
    [InlineData("level = S20 passed = true", PqlSays.BothOrOne, new string[0], new[] { "and passed = true", "or passed = true" })]
    [InlineData("songType >= 'Remix'", PqlSays.NeedsAnOrder, new[] { ">=", "songType" }, new[] { "songType = 'Remix'", "songType <> 'Remix'" })]
    [InlineData("level between S20-D22", PqlSays.OnTwoSides, new[] { "S20", "D22" }, new[] { "level in (S20-S22, D20-D22)", "level between S20-S22", "level between D20-D22" })]
    [InlineData("level = S30", PqlSays.LevelsGo, new string[0], new[] { "S26" })]
    [InlineData("level = CoOp6", PqlSays.CoOpsAreFor, new string[0], new[] { "CoOp5" })]
    [InlineData("bpm = 180,200", PqlSays.DidYouMeanThis, new string[0], new[] { "bpm in (180, 200)" })]
    [InlineData("nps = 12,5", PqlSays.DidYouMeanThis, new string[0], new[] { "12.5", "nps in (12, 5)" })]
    [InlineData("level between S20-", PqlSays.PickWhatComesAfter, new[] { "level between S20-" }, new[] { "level >= S20", "level <= S20" })]
    [InlineData("level =", PqlSays.PickWhatComesAfter, new[] { "level =" }, new[] { "take it out" })]
    [InlineData("passed", PqlSays.DidYouMeanThis, new string[0], new[] { "passed = true", "passed = false" })]
    [InlineData("passed = none", PqlSays.DidYouMeanThis, new string[0], new[] { "true", "false" })]
    [InlineData("type = 'D'", PqlSays.DidYouMeanThis, new string[0], new[] { "level = D", "'Double'" })]
    [InlineData("level >= D", PqlSays.WholeSideButNeedsOneLevel, new[] { "D", ">=" }, new[] { "level = D" })]
    [InlineData("level between S-S22", PqlSays.WholeSideInASpan, new[] { "S" }, new[] { "level <= S22" })]
    [InlineData("level = none", PqlSays.EveryChartHasALevel, new string[0], new[] { "take it out" })]
    [InlineData("level = practice", PqlSays.NeedsALevel, new[] { "level", "S20" }, new[] { "S20" })]
    [InlineData("debutMix = none", PqlSays.EveryChartHasOne, new string[0], new[] { "take it out" })]
    [InlineData("level = 20.5", PqlSays.DidYouMeanThis, new string[0], new[] { "scoringLevel >= 20.5", "20" })]
    [InlineData("level = red", PqlSays.NeedsALevel, new[] { "level", "S20" }, new[] { "S20" })]
    [InlineData("bpm = fast", PqlSays.NeedsANumber, new[] { "bpm", "180" }, new[] { "180" })]
    [InlineData("bpm contains 'a'", PqlSays.IsForNames, new[] { "contains", "bpm" }, new[] { "take it out" })]
    [InlineData("passDifficulty > none", PqlSays.NoneGoesWithIsAndIsNot, new string[0], new[] { "passDifficulty = none", "passDifficulty <> none" })]
    [InlineData("duration = 2:1", PqlSays.IsWrittenLike, new[] { "duration", "2:10" }, new[] { "2:01", "2:10" })]
    [InlineData("song = ''", PqlSays.TypeAPieceOfTheName, new string[0], new[] { "take it out" })]
    [InlineData("songType in ()", PqlSays.NothingBetweenBrackets, new string[0], new[] { "take it out" })]
    [InlineData("songType in (", PqlSays.PickWhatGoesBetweenBrackets, new string[0], new[] { "take it out" })]
    [InlineData("level = S20)", PqlSays.NoBracketToClose, new string[0], new[] { "take it out" })]
    [InlineData("level < S20-S22", PqlSays.FromHereToThere, new[] { "S20", "S22" }, new[] { "level between S20-S22" })]
    [InlineData(">= S20", PqlSays.NeedsSomethingInFront, new[] { ">=", "level" }, new[] { "level >= S20" })]
    [InlineData("select level = S20", PqlSays.StartsWithAField, new string[0], new[] { "take it out" })]
    [InlineData("order by", PqlSays.DoesNotBelongHere, new[] { "order" }, new[] { "take it out" })]
    [InlineData("level = S20 # mine", PqlSays.DoesNotBelongHere, new[] { "#" }, new[] { "take it out" })]
    [InlineData("no remixes", PqlSays.DidYouMeanThis, new string[0], new[] { "songType <> 'Remix'" })]
    [InlineData("no hard", PqlSays.LeaveOutWhich, new string[0], new[] { "passDifficulty <> 'Hard'", "scoreDifficulty <> 'Hard'" })]
    [InlineData("Remix", PqlSays.BelongsTo, new[] { "Remix", "songType" }, new[] { "songType = 'Remix'" })]
    [InlineData("AA or better", PqlSays.BelongsTo, new[] { "AA", "grade" }, new[] { "grade >= 'AA'" })]
    [InlineData("remix twists", PqlSays.NoSuchThing, new[] { "remix twists" }, new[] { "songType = 'Remix' and skill = 'Twists'" })]
    public void WhatIsWrongIsSaidInOneLineWithWhatWouldMendIt(string text, PqlSays says, string[] about, string[] mends)
    {
        var mix = text == "no hard"
            ? new AMixToFilter().With("Bee S17", passDifficulty: TierListCategory.Hard,
                scoreDifficulty: TierListCategory.Hard)
            : Phoenix2;

        var help = mix.Help(text);

        Assert.Equal(says, help.Wrong!.Says.Says);
        Assert.Equal(about, help.Wrong.Says.Pql);
        Assert.Equal(mends, Mends(help.Wrong));
        Assert.All(help.Wrong.Mends, mend => Assert.Equal(mix.Help(mend.Text).Count, mend.Count));
        Assert.False(help.IsWhole);
    }

    [Fact]
    [Trait("Verifies", "PQL-021")]
    public void ATextThatIsTooLongSaysSo()
    {
        var help = Phoenix2.Help(new string('x', 4000), 4000);

        Assert.Equal(PqlSays.TooLong, help.Wrong!.Says.Says);
        Assert.Null(help.List);
        Assert.Equal(4000, help.Pieces.Sum(piece => piece.Text.Length));
    }

    [Fact]
    [Trait("Verifies", "PQL-021")]
    public void AFactAboutThePlayerNeedsOne()
    {
        var help = Phoenix2.Help("level = S20 and passed = false", isSignedIn: false);

        Assert.Equal((PqlSays.IsAboutYou, "passed"), (help.Wrong!.Says.Says, help.Wrong.Says.Pql[0]));
        Assert.Equal(["level = S20"], help.Wrong.Mends.Select(mend => mend.Text));
    }

    [Fact]
    [Trait("Verifies", "PQL-021")]
    public void TheFirstOfSeveralIsSaidAndHowManyMoreThereAre()
    {
        var wrong = Phoenix2.Help("level = S20 and mkae = 5 and foo = 3").Wrong!;

        Assert.Equal((PqlSays.NoSuchThing, "mkae", 1), (wrong.Says.Says, wrong.Says.Pql[0], wrong.More));
        Assert.Equal([new PqlHelpPlace(16, 20), new PqlHelpPlace(29, 32)], wrong.At);
        Assert.Equal(["level = S20 and foo = 3"], wrong.Mends.Select(mend => mend.Text));
        Assert.Null(wrong.Mends[0].Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-021")]
    public void TheConditionTheCaretIsInIsNotWrongYet()
    {
        Assert.Null(Phoenix2.HelpAt("level = S20 and mkae = 5|").Wrong);
        Assert.NotNull(Phoenix2.HelpAt("level = S20 and mkae = 5 and bpm > 180|").Wrong);
        Assert.NotNull(Phoenix2.HelpAt("level = S20 and mkae = 5|",
            how: question => question with { Asked = PqlWish.Charts }).Wrong);
        Assert.NotNull(Phoenix2.Help("level = S20 and mkae = 5").Wrong);
    }

    public static TheoryData<string, PqlSays, string[], int[], string?> Surprises => new()
    {
        { "songType = 'Remix' or songType = 'Full Song' and level >= 22", PqlSays.ReadLeftToRight, [], [2, 3], "songType = 'Remix' or (songType = 'Full Song' and level >= 22)" },
        { "not songType = 'Remix' and level >= 22", PqlSays.NotCoversAllThatFollows, [], [2], "songType <> 'Remix' and level >= 22" },
        { "level = S20 and level = S21", PqlSays.TwoAnswers, ["level"], [], "level between S20-S21" },
        { " or level = S20 and passed = true and level = S21 ", PqlSays.TwoAnswers, ["level"], [], "or level between S20-S21 and passed = true" },
        { "level <> S20 or level <> S21", PqlSays.EveryChartFits, [], [], "level notin (S20-S21)" },
        { "type <> 'Half-Double'", PqlSays.EveryChartFits, [], [], null },
        { "channel = 'J-Music'", PqlSays.AnotherMixHas, ["'J-Music'"], [], null },
        { "level = HD20", PqlSays.AnotherMixHas, ["HD20"], [], null },
        { "version = '2.08.0' and level = S20", PqlSays.AnotherMixHas, ["'2.08.0'"], [], null },
        { "level = S20 and passed = false", PqlSays.NothingFitsAllOfIt, ["passed = false"], [1], "level = S20" },
        { "bpm > 900", PqlSays.NoChartFits, [], [], null },
        { "skill = 'Twist 90'", PqlSays.NoChartFits, [], [], null },
        { "song = 'goodnight'", PqlSays.NoSongCalledJust, ["'goodnight'"], [], "song = 'Good Night'" },
        { "artist = 'BanY'", PqlSays.NoArtistCalledJust, ["'BanY'"], [], "artist contains 'BanY'" },
        { "level = S28", PqlSays.NoSuchLevelOnTheMix, ["S28", "S26"], [], "level = S26" },
        { "level = D3", PqlSays.NoChartFits, [], [], null },
        { "bpm = 180", PqlSays.MoreMightFit, ["bpm"], [2], "bpm in (180, none)" },
        { "grade < 'S'", PqlSays.MoreHaveNoneOfYours, ["grade"], [7], "(grade < 'S' or grade = none)" },
        { "level = S22 and bpm <= 150", PqlSays.TheseChangeSpeed, [], [1], "level = S22 and fastestBpm <= 150" },
        { "level between S20-S22 and scoringLevel = 21", PqlSays.ThatIsExactly, ["21.0", "21", "21.9"], [2], "level between S20-S22 and scoringLevel between 21-21.9" }
    };

    [Theory]
    [Trait("Verifies", "PQL-022")]
    [MemberData(nameof(Surprises))]
    public void AFilterThatMayNotMeanWhatSomebodyThinksSaysSo(string text, PqlSays says, string[] about,
        int[] numbers, string? other)
    {
        var help = Phoenix2.Help(text);

        Assert.Null(help.Wrong);
        Assert.Equal(says, help.Surprise!.Says.Says);
        Assert.Equal(about, help.Surprise.Says.Pql);
        Assert.Equal(numbers, help.Surprise.Says.Numbers.Select(number => (int)number));
        Assert.Equal(other, help.Surprise.Mends.FirstOrDefault()?.Text);
        Assert.All(help.Surprise.Mends, mend => Assert.Equal(Phoenix2.Help(mend.Text).Count, mend.Count));
    }

    [Theory]
    [Trait("Verifies", "PQL-022")]
    [InlineData("level = S20")]
    [InlineData("grade >= 'AA'")]
    [InlineData("scoringLevel = none")]
    [InlineData("savedIn = 'To Do' or level = S20")]
    [InlineData("")]
    public void WhatIsClearNeedsNoWord(string text)
    {
        Assert.Null(Phoenix2.Help(text).Surprise);
    }

    [Fact]
    [Trait("Verifies", "PQL-022")]
    public void AFilterFromALinkSaysThatItAsksAboutTheReader()
    {
        PqlHelpSurprise? Surprise(string text) =>
            Phoenix2.Help(text, how: question => question with { CameByLink = true }).Surprise;

        Assert.Equal(PqlSays.AsksAboutYou, Surprise("passed = false")!.Says.Says);
        Assert.Null(Surprise("level = S20"));
        Assert.Equal(PqlSays.NothingFitsAllOfIt, Surprise("level = S20 and passed = false")!.Says.Says);
    }

    public static TheoryData<MixEnum[], string, PqlSays, string[], string[]> OverTheMixes => new()
    {
        { [MixEnum.Phoenix2], "version = '2.08.0'", PqlSays.AnotherMixHadIt, ["'2.08.0'", "Phoenix"], [] },
        { [MixEnum.Phoenix2, MixEnum.XX], "version = '1.02.0'", PqlSays.NoChartFits, [], [] },
        { [MixEnum.Phoenix2], "onMix = 'Pro 2'", PqlSays.NobodyHasItsCharts, ["'Pro 2'"], [] },
        { [MixEnum.XX], "score >= 990000", PqlSays.LettersAndNoScores, [], ["grade >= 'S'"] },
        { [MixEnum.XX, MixEnum.Prex3], "passDifficulty = 'Hard'", PqlSays.NobodyKnows, ["passDifficulty"], [] },
        { [MixEnum.Prex3, MixEnum.Prex2], "level = S9", PqlSays.LevelsHadNames, [], ["level = Normal", "level = Hard", "level = Crazy"] },
        { [MixEnum.Phoenix2, MixEnum.XX], "onMix = 'XX' and onMix = 'Prex 3'", PqlSays.EveryChartFits, [], [] }
    };

    [Theory]
    [Trait("Verifies", "PQL-022")]
    [Trait("Verifies", "PQL-027")]
    [MemberData(nameof(OverTheMixes))]
    public void WhyNothingIsFoundIsSaidOfTheMixesLookedAt(MixEnum[] mixes, string text, PqlSays says, string[] about,
        string[] others)
    {
        var bee = new AMixToFilter().With("Bee S17", chart => chart.WithAddedIn("1.00.0")).Was("Bee S17", MixEnum.Prex2, 8, LegacySlot.Crazy)
            .Was("Bee S17", MixEnum.Prex3, 9, LegacySlot.Crazy).Was("Bee S17", MixEnum.XX, 16).LookingAt(mixes);

        var surprise = bee.Help(text, how: question => question with { OffersEveryMix = true }).Surprise!;

        Assert.Equal((says, string.Join(' ', about)), (surprise.Says.Says, string.Join(' ', surprise.Says.Pql)));
        Assert.Equal(others, surprise.Mends.Select(mend => mend.Text));
    }

    [Fact]
    [Trait("Verifies", "PQL-022")]
    [Trait("Verifies", "PQL-027")]
    public void AnUpdateOneOfTheMixesHasUnderALongerNameIsNotCalledAnotherMixs()
    {
        var bee = new AMixToFilter().WithVersionsOn(MixEnum.Fiesta, "2.07")
            .With("Bee S17", chart => chart.WithAddedIn("1.00.0")).Was("Bee S17", MixEnum.XX, 16);
        PqlSays Says(params MixEnum[] mixes) => bee.LookingAt(mixes).Help("version = '2.07'",
            how: question => question with { OffersEveryMix = true }).Surprise!.Says.Says;

        Assert.Equal(PqlSays.AnotherMixHadIt, Says(MixEnum.Phoenix2));
        Assert.Equal(PqlSays.NoChartFits, Says(MixEnum.Phoenix2, MixEnum.XX));
    }

    [Fact]
    [Trait("Verifies", "PQL-022")]
    public void WhereNothingFitsTheFirstEightConditionsAreTried()
    {
        var others = string.Join(" and ", Enumerable.Range(1, 8).Select(count => $"noteCount <> {count}"));

        Assert.Equal(PqlSays.NothingFitsAllOfIt, Phoenix2.Help($"bpm > 9000 and level = S20 and {others}").Surprise!.Says.Says);
        Assert.Equal(PqlSays.NoChartFits, Phoenix2.Help($"{others} and level = S20 and bpm > 9000").Surprise!.Says.Says);
    }

    [Fact]
    [Trait("Verifies", "PQL-022")]
    public void OtherTypesAreNamedOnlyWhereTheSideHasItsOwn()
    {
        var older = new AMixToFilter(MixEnum.Fiesta).With("Odin D20", "Odin HD20", "Bee DP20", "Bee S20");

        var surprise = older.Help("level = D20").Surprise!;

        Assert.Equal(PqlSays.TheseAreOtherTypes, surprise.Says.Says);
        Assert.Equal(2m, surprise.Says.Numbers[0]);
        Assert.Equal(["Double Performance", "Half-Double"], surprise.Says.Pql.Order());
        Assert.Equal(1, surprise.Mends[0].Count);
        Assert.Null(older.Help("level = D20 and type <> 'Half-Double'").Surprise);
        Assert.Null(new AMixToFilter(MixEnum.Rise).With("Odin HD20", "Odin S20").Help("level = D20").Surprise);
    }

    [Theory]
    [Trait("Verifies", "PQL-024")]
    [InlineData("s20-22 ", "level between S20-S22 ")]
    [InlineData("not passed ", "passed = false ")]
    [InlineData("level != S20 ", "level <> S20 ")]
    [InlineData("level = S20, ", "level in (S20, ")]
    [InlineData("level = S20, D21) ", "level in (S20, D21) ")]
    [InlineData("songType = remix ", "songType = 'Remix' ")]
    [InlineData("songType = full ", "songType = full ")]
    [InlineData("song = good night ", "song = good night ")]
    [InlineData("song = good night and ", "song = 'Good Night' and ")]
    [InlineData("not passed = true", "not passed = true")]
    [InlineData("level = S20. ", "level = S20 ")]
    [InlineData("20 ", "20 ")]
    [InlineData("level = S20 and with todo ", "level = S20 and with todo ")]
    public void WhatCanOnlyMeanOneThingIsWrittenAsItIsKept(string keys, string written)
    {
        var (text, caret) = ("", 0);
        foreach (var key in keys)
        {
            var after = text[..caret] + key + text[caret..];
            var help = Phoenix2.Help(after, caret + 1, how: question => question with { Before = text });
            (text, caret) = (help.Text, help.WrittenCaret ?? caret + 1);
        }

        Assert.Equal(written, text);
        Assert.Equal(text.Length, caret);
    }

    [Theory]
    [Trait("Verifies", "PQL-024")]
    [InlineData("|level = S20", "(|level = S20", "(|)level = S20")]
    [InlineData("song contains |and passed = false", "song contains '|and passed = false", "song contains '|'and passed = false")]
    [InlineData("s20-22| and mkae", "s20-22 | and mkae", "level between S20-S22 | and mkae")]
    [InlineData("(|)", "|)", "|")]
    [InlineData("level = S20|", "level = S20 |", null)]
    public void WhatStandsBehindTheCaretStaysAsItIs(string before, string after, string? written)
    {
        var help = Phoenix2.HelpAt(after, how: question => question with { Before = before.Replace("|", "") });

        Assert.Equal(written, help.WrittenCaret is { } caret ? help.Text.Insert(caret, "|") : null);
    }

    [Fact]
    [Trait("Verifies", "PQL-024")]
    public void ASpaceInPlaceOfEverythingLeavesASpace()
    {
        var help = Phoenix2.Help(" ", 1, how: question => question with { Before = "bpm = 180," });

        Assert.Equal((" ", null), (help.Text, help.WrittenCaret));
    }

    [Theory]
    [Trait("Verifies", "PQL-024")]
    [InlineData("level = S20 and", "level = S20|", true)]
    [InlineData("songType in ('Remix", "songType in ('Remix')|", true)]
    [InlineData("level = S20 or level = D20 and passed = false", "(level = S20 or level = D20) and passed = false|", true)]
    [InlineData("", "|", true)]
    [InlineData("level between S20-", "level between S20-|", false)]
    [InlineData("level", "level |", false)]
    [InlineData("level = S20 and mkae = 5", "level = S20 and mkae| = 5", false)]
    public void EnterWritesTheFilterAsItIsKeptOrGoesWhereItHasToGoOn(string text, string written, bool runs)
    {
        var help = Phoenix2.Help(text, text.Length, how: question => question with { Asked = PqlWish.Charts });

        Assert.Equal(written, help.Text.Insert(help.WrittenCaret!.Value, "|"));
        Assert.Equal(runs, help.IsWhole);
        Assert.Equal(runs, help.List == null);
    }

    private static readonly AMixToFilter WholeMix = Enumerable.Range(1, 26)
        .Aggregate(new AMixToFilter(), (mix, level) => mix.With($"Song S{level}"))
        .With(Enumerable.Range(4, 26).Select(level => $"Song D{level}").ToArray())
        .With("Song CoOp2", "Song CoOp3", "Song CoOp4", "Song CoOp5");

    [Theory]
    [Trait("Verifies", "PQL-024")]
    [InlineData("", "S20", "level = S20")]
    [InlineData("", "S20-S22", "level between S20-S22")]
    [InlineData("", "S20-S22 D21", "level in (S20-S22, D21)")]
    [InlineData("", "S20-S26", "level >= S20")]
    [InlineData("", "S20-S22 D20-D22", "level between 20-22")]
    [InlineData("", "S1-S5 D4-D5", "level <= 5")]
    [InlineData("", "S1-S26", "level = S")]
    [InlineData("", "S1-S26 D4-D29", "level <> CoOp")]
    [InlineData("", "S1-S26 D4-D29 CoOp2-CoOp5", "")]
    [InlineData("", "S1-S19 S21-S26 D4-D29 CoOp2-CoOp5", "level <> S20")]
    [InlineData("level = S20", "", "")]
    [InlineData("level = S20 and passed = false", "S21-S22", "level between S21-S22 and passed = false")]
    [InlineData("level = S20 and passed = false", "", "passed = false")]
    [InlineData("passed = false or debut = true", "S20", "level = S20 and (passed = false or debut = true)")]
    [InlineData(" passed = false and level >= S20 and level <= S22", "D20", "passed = false and level = D20")]
    [InlineData("type = 'Single' and passed = false", "D20", "level = D20 and passed = false")]
    [InlineData("level = S20 and mka", "S21", "level = S21")]
    [InlineData("level = S20 or passed = false", "S21", "level = S21 and (level = S20 or passed = false)")]
    [InlineData("level = S21 and (level = S20 or passed = false)", "S22", "level = S22 and (level = S20 or passed = false)")]
    [InlineData("level = S21 and (level = S20 or passed = false)", "", "(level = S20 or passed = false)")]
    public void LevelsFromTheMapAreWrittenTheShortestWay(string text, string picked, string written)
    {
        var help = WholeMix.Help(text, how: question => question with { Levels = Levels(picked) });

        Assert.Equal(written, help.Text);
        if (picked.Length > 0 && help.Conditions.Count == 1)
            Assert.Equal(Levels(picked).Count, help.Count);
    }

    private static IReadOnlyList<FilterLevel> Levels(string picked)
    {
        return picked.Split(' ', StringSplitOptions.RemoveEmptyEntries).SelectMany(run =>
        {
            var ends = run.Split('-');
            var letters = ends[0].TrimEnd("0123456789".ToCharArray());
            var side = letters switch
            {
                "S" => ChartTypeCategory.Single,
                "D" => ChartTypeCategory.Double,
                _ => ChartTypeCategory.CoOp
            };
            var (from, to) = (int.Parse(ends[0][letters.Length..]), int.Parse(ends[^1][letters.Length..]));
            return Enumerable.Range(from, to - from + 1).Select(number => new FilterLevel(side, number));
        }).ToArray();
    }
}
