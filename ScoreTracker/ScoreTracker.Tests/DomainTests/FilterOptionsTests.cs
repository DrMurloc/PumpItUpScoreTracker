using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class FilterOptionsTests
{
    private static readonly AMixToFilter Phoenix2 = new AMixToFilter()
        .With("Good Night S20", chart => chart.WithBpm(150, 150).WithNoteCount(900).Lasting(110).WithArtist("Yahpp").WithStepArtist("EXC")
                .WithChannel(Channel.Original).WithAddedIn("1.00.0").WithOriginalMix(MixEnum.Prime2), ["Twists", "Bracket Twists"], TierListCategory.Hard,
            TierListCategory.Easy, scoringLevel: 20.6, nps: 9.5m, best: AMixToFilter.Pass("AA", 960_000, PhoenixPlate.TalentedGame, 10))
        .With("Good Night S21", chart => chart.WithBpm(150, 150).WithNoteCount(1000).Lasting(110).WithArtist("Yahpp").WithStepArtist("EXC")
                .WithChannel(Channel.Original).WithAddedIn("1.00.0"), ["Brackets"], TierListCategory.Medium, scoringLevel: 21.0, nps: 10.5m)
        .With("Good Night - FULL SONG - S22", chart => chart.WithBpm(150, 200).WithNoteCount(1800).Lasting(210)
                .WithSongType(SongType.FullSong).WithArtist("Yahpp").WithChannel(Channel.Original).WithAddedIn("1.03.0"),
            ["Runs", "Twists"], scoringLevel: 22.4, isToDo: true)
        .With("Love Witch S20", chart => chart.WithBpm(180, 180).WithNoteCount(1100).Lasting(130).WithArtist("BanYa").WithStepArtist("FEFEMZ & EXC")
                .WithChannel(Channel.KPop).WithAddedIn("1.01.0"), ["Drills"], TierListCategory.VeryHard, scoringLevel: 20.0, nps: 11m,
            best: AMixToFilter.Broken("A", 910_000, 40))
        .With("Love Witch D20", chart => chart.WithBpm(180, 180).WithNoteCount(1200).Lasting(130).WithArtist("BanYa")
                .WithChannel(Channel.KPop).WithAddedIn("1.01.0"), ["Twists"], TierListCategory.Easy, scoringLevel: 20.9, nps: 11.5m)
        .With("Bee S17", chart => chart.WithBpm(160, 160).WithNoteCount(830).Lasting(88).WithArtist("BanYa").WithSongType(SongType.Remix)
                .WithChannel(Channel.WorldMusic).WithAddedIn("1.00.0").WithOriginalMix(MixEnum.Prex3), ["Drills"], TierListCategory.Medium,
            scoringLevel: 18.8, nps: 9.8m, best: AMixToFilter.Pass("SS", 980_000, PhoenixPlate.MarvelousGame, 7), isFavorite: true, countsInPumbility: true)
        .Was("Bee S17", MixEnum.Prex3, 9, LegacySlot.Crazy).Was("Bee S17", MixEnum.XX, 16, best: AMixToFilter.Pass("A"))
        .Was("Bee S17", MixEnum.Phoenix, 16)
        .With("Bee D22", chart => chart.WithBpm(160, 160).WithNoteCount(1300).Lasting(88).WithArtist("BanYa").WithStepArtist("EXC")
            .WithSongType(SongType.Remix).WithChannel(Channel.WorldMusic).WithAddedIn("1.02.0").WithOriginalMix(MixEnum.Phoenix), ["Twists"])
        .Was("Bee D22", MixEnum.Phoenix, 23, best: AMixToFilter.Pass("S"))
        .With("Paradoxx S21", chart => chart.WithArtist("SLAM & Nato").Lasting(120).WithOriginalMix(MixEnum.Phoenix).WithAddedIn("1.00.0"))
        .With("Destrier D29", chart => chart.WithArtist("SLAM").Lasting(120).WithOriginalMix(MixEnum.Phoenix).WithAddedIn("1.00.0"))
        .With("Gargoyle CoOp3", chart => chart.WithArtist("SHK").Lasting(100).WithOriginalMix(MixEnum.Phoenix));

    private static readonly AMixToFilter Prex3 = new AMixToFilter(MixEnum.Prex3).WithVersions("1.00.0")
        .With("Bee S9", chart => chart.WithSlot(LegacySlot.Crazy)).With("Ignition S9", chart => chart.WithSlot(LegacySlot.Hard))
        .With("Hate S4", chart => chart.WithSlot(LegacySlot.Normal)).With("Final D7", chart => chart.WithSlot(LegacySlot.Freestyle));

    private static readonly string[] SomeFilters =
    [
        "", "level = S20", "level between S20-S22 and passed = false", "passed <> true and level = S20", "not passed and bpm >= 150", "played = true",
        "skill <> 'Twists' and skill = 'Drills'", "skill = 'Twists' and skill = 'Runs' and level >= 20", "skill in ('Twists', none)", "skill contains 'bra'",
        "songType = 'Remix' or 'Full Song'", "songType notin ('Remix') and songType in ('Arcade', 'Full Song')", "(level = S22 or level = D24) and bpm >= 180",
        "level = S20 or level = D20 and passed = false", "level = S21 and (level = S20 or passed = false)", "not (songType = 'Remix') and nps > 9",
        "bpm >= 150 and bpm <= 170", "bpm <> 180 and bpm between 140-160", "BPM   over 150  AND songtype is remix", "level = S20, D20 and artist = banya",
        "artist = 'SLAM & Nato'", "artist notcontains 'ban' and stepArtist = 'EXC'", "version <= '1.02.0'", "version = '1.01' and debut = true",
        "version between '1.00.0'-'1.01.0' and version <> '1.00.0'", "onMix = 'Phoenix' and onMix <> 'XX' and onMix in ('XX', 'Prex 3')", "onMix > 'XX'",
        "passedOn = 'XX' and passedOn <> none", "passedOn in ('XX', 'Phoenix') and passedOn <> 'NX2'", "debutMix <= 'XX' and debutMix <> 'Prime 2'",
        "change = 'Uprated' and change = 'Back'", "grade >= 'AA' and plate >= 'TG'", "score between 900k-950k", "scoringLevel = none and scoringLevel <> 21",
        "passDifficulty = 'Hard' and passDifficulty >= 'Medium'", "savedIn = 'To Do' and countsIn <> 'PUMBILITY'", "recordedDays <= 30 and recordedDays <> 7",
        "channel in ('K-Pop', 'RiseVol1')", "type = 'Single' and level <> S21", "duration in (1:30, 2:00-2:10) and bpmChanges <> true", "song contains 'bee' and",
        "everLevel = S16 and (songType = 'Remix'", "level = S20 and mkae = 5", "mkae = 5"
    ];

    private static readonly Lazy<(FilterAsOptions Was, FilterKind Kind, FilterChoice Choice, FilterAsOptions Now)[]> EveryPress = new(() =>
        SomeFilters.Select(filter => Phoenix2.Options(filter)).SelectMany(was => was.Choices.SelectMany(choices =>
            choices.All.Select(choice => (was, choices.Kind, choice, Phoenix2.Options(was.Filter, how: asked => asked with { Press = new FilterPress(choices.Kind, choice.Pql), Open = [] }))))).ToArray());

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData("", FilterKind.SongType, "songType = 'Remix'", "songType = 'Remix'")]
    [InlineData("songType = 'Remix'", FilterKind.SongType, "songType = 'Short Cut'", "songType in ('Remix', 'Short Cut')")]
    [InlineData("songType in ('Remix', 'Short Cut') and bpm >= 180", FilterKind.SongType, "songType = 'Remix'", "songType = 'Short Cut' and bpm >= 180")]
    [InlineData("bpm >= 180 and songType = 'Remix'", FilterKind.SongType, "songType = 'Remix'", "bpm >= 180")]
    [InlineData("(level = S22 or level = D24) and bpm >= 180", FilterKind.SongType, "songType = 'Remix'", "(level = S22 or level = D24) and bpm >= 180 and songType = 'Remix'")]
    [InlineData("level = S22 or level = D24", FilterKind.SongType, "songType = 'Remix'", "(level = S22 or level = D24) and songType = 'Remix'")]
    [InlineData("not songType = 'Remix'", FilterKind.Skill, "skill = 'Runs'", "(not songType = 'Remix') and skill = 'Runs'")]
    [InlineData("skill <> 'Twists' and skill = 'Brackets'", FilterKind.Skill, "skill = 'Runs'", "skill <> 'Twists' and skill in ('Brackets', 'Runs')")]
    [InlineData("skill <> 'Twists'", FilterKind.Skill, "skill = 'Runs'", "skill <> 'Twists' and skill = 'Runs'")]
    [InlineData("skill = 'Twists' and skill = 'Brackets'", FilterKind.Skill, "skill = 'Runs'", "skill in ('Twists', 'Runs') and skill = 'Brackets'")]
    [InlineData("skill in ('Twists', none)", FilterKind.Skill, "skill = 'Twists'", "skill = none")]
    [InlineData("LEVEL   = s20 AND songtype in (remix, arcade)", FilterKind.SongType, "songType = 'Full Song'", "LEVEL   = s20 AND songType in ('Remix', 'Arcade', 'Full Song')")]
    [InlineData("level != S20 and  bpm over 180", FilterKind.Channel, "channel = 'K-Pop'", "level != S20 and  bpm over 180 and channel = 'K-Pop'")]
    [InlineData("songType = 'Remix", FilterKind.Channel, "channel = 'K-Pop'", "songType = 'Remix' and channel = 'K-Pop'")]
    [InlineData("level = S20 and pas", FilterKind.Channel, "channel = 'K-Pop'", "level = S20 and channel = 'K-Pop'")]
    [InlineData("mkae = 5", FilterKind.Channel, "channel = 'K-Pop'", "channel = 'K-Pop'")]
    [InlineData("passed = false and level = S20", FilterKind.YourScores, "passed = true", "passed = true and level = S20")]
    [InlineData("not passed and level = S20", FilterKind.YourScores, "passed = false", "level = S20")]
    [InlineData("level = S20 and passed <> false", FilterKind.YourScores, "played = true and passed = false", "level = S20 and played = true and passed = false")]
    [InlineData("played = true and level = S20 and passed = false", FilterKind.YourScores, "played = false", "played = false and level = S20")]
    [InlineData("passed = false and level = S20 and played = true", FilterKind.YourScores, "played = true and passed = false", "level = S20")]
    [InlineData("bpm between 173-181 and level = S20", FilterKind.Bpm, "bpm between 140-160", "bpm between 140-160 and level = S20")]
    [InlineData("bpm >= 150 and level = S20 and bpm <= 170", FilterKind.Bpm, "bpm >= 200", "bpm >= 200 and level = S20")]
    [InlineData("bpm <> 180", FilterKind.Bpm, "bpm >= 200", "bpm <> 180 and bpm >= 200")]
    [InlineData("grade >= 'AA'", FilterKind.Grade, "grade >= 'S'", "grade >= 'S'")]
    [InlineData("grade < 'AA'", FilterKind.Grade, "grade >= 'S'", "grade >= 'S'")]
    [InlineData("bpmChanges <> true", FilterKind.BpmChanges, "bpmChanges = false", "")]
    [InlineData("version <= '1.02.0' and level = S20", FilterKind.Version, "version = '1.03.0'", "version = '1.03.0' and level = S20")]
    [InlineData("version in ('1.03.0', '1.01.0')", FilterKind.UpToVersion, "version <= '1.02.0'", "version <= '1.02.0'")]
    [InlineData("level = S20 and version <= '1.02.0'", FilterKind.UpToVersion, null, "level = S20")]
    [InlineData("level = S20 and version = '1.02.0'", FilterKind.UpToVersion, null, "level = S20 and version = '1.02.0'")]
    [InlineData("", FilterKind.OnMix, "onMix = 'XX'", "onMix = 'XX'")]
    [InlineData("onMix = 'Phoenix' and onMix = 'XX'", FilterKind.OnMix, "onMix = 'XX'", "onMix = 'Phoenix' and onMix <> 'XX'")]
    [InlineData("onMix <> 'XX' and onMix = 'Phoenix'", FilterKind.OnMix, "onMix = 'XX'", "onMix = 'Phoenix'")]
    [InlineData("onMix in ('XX', 'Phoenix')", FilterKind.OnMix, "onMix = 'XX'", "onMix in ('XX', 'Phoenix') and onMix = 'XX'")]
    [InlineData("passedOn = 'XX'", FilterKind.PassedOn, "passedOn <> 'XX'", "passedOn <> 'XX'")]
    [InlineData("passedOn = 'XX'", FilterKind.PassedOn, "passedOn <> 'Phoenix'", "passedOn = 'XX' and passedOn <> 'Phoenix'")]
    [InlineData("passedOn = none", FilterKind.PassedOn, "passedOn = none", "")]
    [InlineData("artist = 'Yahpp'", FilterKind.SongArtist, "artist = 'BanYa'", "artist in ('Yahpp', 'BanYa')")]
    [InlineData("artist = 'SLAM & Nato'", FilterKind.SongArtist, "artist = 'SLAM & Nato'", "")]
    public void APressWritesItselfInPlaceOfWhatItAnswersAndBehindEverythingElse(string filter, FilterKind kind, string? choice, string written)
    {
        Assert.Equal(written, Press(filter, kind, choice).Filter);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public void WhateverIsPressedEveryOtherConditionStaysInItsPlaceAsItWasTyped()
    {
        foreach (var (was, kind, choice, now) in EveryPress.Value)
        {
            var answers = was.Conditions.Where(condition => IsAnswerTo(kind, choice, condition)).ToArray();
            var others = was.Conditions.Except(HoldsOneAnswer(kind) ? answers : answers.Take(1)).Select(AsTyped).ToArray();

            Assert.True(now.IsWhole && others.SequenceEqual(now.Conditions.Select(AsTyped).Where(others.Contains)),
                $"{was.Filter} + {choice.Pql}: {now.Filter}");
        }

        static string AsTyped(PqlHelpCondition condition) => condition.Text.TrimStart('(').TrimEnd(')');
    }

    [Fact]
    [Trait("Verifies", "CHLIST-017")]
    public void TheNumberBesideAChoiceIsWhatTheListHoldsWithIt()
    {
        foreach (var (was, _, choice, now) in EveryPress.Value.Where(press => !press.Choice.IsOn))
            Assert.True(choice.Count == now.Count, $"{was.Filter} + {choice.Pql}: {choice.Count}, and {now.Filter}: {now.Count}");
    }

    [Fact]
    [Trait("Verifies", "CHLIST-015")]
    public void ASecondPressTakesBackWhatTheFirstWrote()
    {
        foreach (var filter in new[] { "", "level = S20", "skill <> 'Twists' and bpm <> 180", "(level = S22 or level = D24) and song contains 'e'" })
        foreach (var choices in Phoenix2.Options(filter).Choices.Where(choices => choices.Kind != FilterKind.OnMix))
        foreach (var choice in choices.All)
        {
            var on = Press(filter, choices.Kind, choice.Pql);

            Assert.True(ChoiceIn(on, choices.Kind, choice.Pql).IsOn, $"{filter} + {choice.Pql}");
            Assert.Equal(filter, Press(on.Filter, choices.Kind, choice.Pql).Filter);
        }
    }

    [Fact]
    [Trait("Verifies", "CHLIST-017")]
    public void ChoicesOfOneKindAddUpKindsNarrowAndOneThatIsOnCountsItsOwn()
    {
        var type = Of(Phoenix2.Options("level between 17-22"), FilterKind.SongType);
        Assert.Equal([("Arcade", 5, false), ("Short Cut", 0, false), ("Full Song", 1, false), ("Remix", 2, false)], type);

        var one = Phoenix2.Options("level between 17-22 and songType = 'Remix'");
        Assert.Equal(2, one.Count);
        Assert.Equal([("Arcade", 7, false), ("Short Cut", 2, false), ("Full Song", 3, false), ("Remix", 2, true)], Of(one, FilterKind.SongType));

        var two = Phoenix2.Options("level between 17-22 and songType in ('Remix', 'Full Song')");
        Assert.Equal(3, two.Count);
        Assert.Equal([("Arcade", 8, false), ("Short Cut", 3, false), ("Full Song", 1, true), ("Remix", 2, true)], Of(two, FilterKind.SongType));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-017")]
    public void WhatIsTypedInThePlainSearchNarrowsEveryNumber()
    {
        var options = Phoenix2.Options("songType = 'Remix' or level = S20", among: chart => chart.StartsWith("Good Night", StringComparison.Ordinal));

        Assert.Equal((1, 1), (options.Count, options.Choices.Single(choices => choices.Kind == FilterKind.Skill).All.Single(choice => choice.Pql == "skill = 'Twists'").Count));
        Assert.Equal((2, 1), LeftOf(options, ChartTypeCategory.Single, 20));
        Assert.Equal((1, 0), LeftOf(options, ChartTypeCategory.Double, 20));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData("level = S20", "Level")]
    [InlineData("type = 'Single'", "Level")]
    [InlineData("level = S20 or level = D20", "Level")]
    [InlineData("level = S20 and level = D20", "PQL,PQL")]
    [InlineData("level = S21 and (level = S20 or passed = false)", "PQL,PQL")]
    [InlineData("songType = 'Remix' and skill <> 'Twists' and passed = false", "SongType,PQL,YourScores")]
    [InlineData("played = true", "PQL")]
    [InlineData("played = true and bpm between 140-160 and passed = false", "YourScores,SpeedAndLength,YourScores")]
    [InlineData("bpm between 173-181 and bpmChanges <> true", "PQL,SpeedAndLength")]
    [InlineData("skill = 'Twists' and skill = 'Runs'", "Skills,PQL")]
    [InlineData("skill in ('Twists', none)", "PQL")]
    [InlineData("artist in ('BanYa', 'SHK') and stepArtist = none", "SongArtist,PQL")]
    [InlineData("score between 900k-950k and grade >= 'S+'", "GradePlateAndLists,PQL")]
    [InlineData("version in ('1.01.0', '1.02.0')", "ThroughTheMixes")]
    [InlineData("version <= '1.01'", "ThroughTheMixes")]
    [InlineData("onMix <> 'XX' and onMix in ('XX', 'Phoenix') and debutMix = 'Phoenix'", "ThroughTheMixes,PQL,ThroughTheMixes")]
    [InlineData("passedOn <> 'NX2' and passedOn <> none", "OtherMixes,OtherMixes")]
    [InlineData("song contains 'bee' and everLevel = S16", "PQL,Level")]
    [InlineData("channel in ('K-Pop', 'Xross')", "PQL")]
    public void WhatNoButtonIsLitForIsSaidInWords(string filter, string saidIn)
    {
        Assert.Equal(saidIn, string.Join(',', Phoenix2.Options(filter).Conditions.Select(condition => condition.SaidIn?.ToString() ?? "PQL")));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData("level = S20 and passed = false", "S20 S21", "level between S20-S21 and passed = false")]
    [InlineData("passed = false or debut = true", "S20", "level = S20 and (passed = false or debut = true)")]
    [InlineData("passed = false and level = S20", "", "passed = false")]
    [InlineData("type = 'Single' and passed = false", "S20 D20", "level = 20 and passed = false")]
    public void AStrokeOnTheMapWritesTheLevelsAndLeavesTheRest(string filter, string levels, string written)
    {
        var lit = levels.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(level => new FilterLevel(level[0] == 'S' ? ChartTypeCategory.Single : ChartTypeCategory.Double, int.Parse(level[1..]))).ToArray();

        Assert.Equal(written, Phoenix2.Options(filter, how: asked => asked with { Levels = lit }).Filter);
    }

    [Fact]
    public void TheMapLightsWhatTheFilterNamesAndCountsWhatTheRestLeaves()
    {
        var options = Phoenix2.Options("level between S20-S21 and passed = false");

        Assert.Equal(["S20", "S21"], Lit(options));
        Assert.Equal((2, 1), LeftOf(options, ChartTypeCategory.Single, 20));
        Assert.Equal((1, 1), LeftOf(options, ChartTypeCategory.Double, 22));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public void BeforeExceedANameNarrowsTheMapAndBothAreLit()
    {
        var nine = Prex3.Options("level = S9");
        Assert.Equal([("Normal", 0, false), ("Hard", 1, false), ("Crazy", 1, false), ("Freestyle", 0, false)], Of(nine, FilterKind.OldLevel));

        var crazy9 = Prex3.Options("level = S9", how: asked => asked with { Press = new FilterPress(FilterKind.OldLevel, "level = Crazy") });
        Assert.Equal(("level = S9 and level = Crazy", 1), (crazy9.Filter, crazy9.Count));
        Assert.Equal(["S9"], Lit(crazy9));
        Assert.Equal((2, 1), LeftOf(crazy9, ChartTypeCategory.Single, 9));
        Assert.Equal([FilterPart.Level, FilterPart.Level], crazy9.Conditions.Select(condition => condition.SaidIn));

        Assert.Equal("level = S9 and level in (Crazy, Hard)", Prex3.Options(crazy9.Filter, how: asked => asked with { Press = new FilterPress(FilterKind.OldLevel, "level = Hard") }).Filter);
        Assert.Equal("level = S4 and level = Crazy", Prex3.Options(crazy9.Filter, how: asked => asked with { Levels = [new FilterLevel(ChartTypeCategory.Single, 4)] }).Filter);
        Assert.Null(Prex3.Options("level = Crazy9").Conditions.Single().SaidIn);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public void SignedOutNothingIsAskedAboutThePlayerAndWhatTheFilterAsksStaysInIt()
    {
        var options = Phoenix2.Options("passed = false and songType = 'Remix'", isSignedIn: false);

        Assert.Equal((2, "songType = 'Remix'"), (options.Count, options.Conditions.Single().Text));
        Assert.DoesNotContain(options.Choices, choices => choices.Part is FilterPart.YourScores or FilterPart.OtherMixes or FilterPart.GradePlateAndLists);
        Assert.Equal("passed = false", Phoenix2.Options(options.Filter, isSignedIn: false, asked => asked with { Press = new FilterPress(FilterKind.SongType, "songType = 'Remix'") }).Filter);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    [Trait("Verifies", "CHANNEL-003")]
    public void AMixOffersWhatItKnows()
    {
        Assert.Equal(["A", "AA", "AAA", "S", "SS", "SSS"], Of(Phoenix2.Options(""), FilterKind.Grade).Select(grade => grade.Words));
        Assert.Equal(["PG", "UG", "EG", "SG", "MG", "TG", "FG", "RG"], Of(Phoenix2.Options(""), FilterKind.Plate).Select(plate => plate.Words));

        var old = Prex3.Options("");

        Assert.Equal(["A", "S", "SS", "SSS"], Of(old, FilterKind.Grade).Select(grade => grade.Words));
        Assert.Empty(Of(old, FilterKind.Channel));
        Assert.Empty(old.Choices.Select(choices => choices.Kind).Intersect([FilterKind.Score, FilterKind.Plate, FilterKind.CountsIn, FilterKind.PassDifficulty,
            FilterKind.ScoreDifficulty, FilterKind.ScoringLevel, FilterKind.NoteCount, FilterKind.Version, FilterKind.UpToVersion]));
        Assert.Contains(FilterKind.Nps, old.Choices.Select(choices => choices.Kind));
    }

    [Fact]
    public void OnlyThePartsThatAreOpenAreCounted()
    {
        var options = Phoenix2.Options("", how: asked => asked with { Open = [FilterPart.SongType, FilterPart.YourScores] });

        Assert.Equal([FilterKind.SongType, FilterKind.YourScores], options.Choices.Select(choices => choices.Kind));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public void AnArtistIsAPersonFoundByAnyCreditThatIsThemAlone()
    {
        Assert.Equal([("BanYa", 4), ("Yahpp", 3), ("MAX", 2), ("Nato", 1), ("SHK", 1)], People("", null));
        Assert.Equal([("MAX", 2)], People("", "slam"));
        Assert.Equal([("Nato", 1)], People("", "nat"));
        Assert.Equal([("SHK", 1), ("MAX", 3)], People("artist = 'SHK'", "slam"));
        Assert.Equal([("SHK", 0)], People("artist = 'SHK' and level = S20", "slam"));
        Assert.Empty(People("", "nobody"));

        IEnumerable<(string, int)> People(string filter, string? typed)
        {
            return Of(Phoenix2.Options(filter, how: asked => asked with { SongArtist = typed }), FilterKind.SongArtist).Select(who => (who.Words, who.Count));
        }
    }

    [Fact]
    [Trait("Verifies", "CHLIST-016")]
    public void TheMixesThePlayerHasPassedSomethingOnStandNewestFirstBehindAny()
    {
        var rows = Phoenix2.Options("").Choices.Single(choices => choices.Kind == FilterKind.PassedOn).All;

        Assert.Equal([("passedOn <> none", 3), ("passedOn = none", 7), ("passedOn = 'Phoenix'", 1), ("passedOn <> 'Phoenix'", 9), ("passedOn = 'XX'", 1), ("passedOn <> 'XX'", 9)],
            rows.Select(row => (row.Pql, row.Count)));
    }

    [Theory]
    [InlineData(196, "MAX")]
    [InlineData(195, null)]
    public void TwoHundredLettersOfATypedNameAreReadAsInThePlainSearch(int spaces, string? found)
    {
        var typed = $"slam{new string(' ', spaces)}nobody";
        var mix = new AMixToFilter().With("Odin S20", chart => chart.WithArtist("SLAM"));

        var named = mix.Options("", how: asked => asked with { SongArtist = typed }).Choices.Single(choices => choices.Kind == FilterKind.SongArtist);

        Assert.Equal(found == null ? [] : [found], named.All.Select(choice => ((PqlAsks)choice.Means).Values[0].First!.Text));
    }

    [Fact]
    public void TheChoicesAreWorkedOutOnceHoweverManyConditionsThereAre()
    {
        var (mix, name) = (new AMixToFilter().With("Slam S20", "Slam S21", "Bee S21", "Bee D22"), string.Concat(Enumerable.Repeat("a ", 100)));
        AnswerTo(1);

        var (one, ninety) = (AnswerTo(1), AnswerTo(90));

        Assert.InRange(ninety, 0, 20 * one);

        long AnswerTo(int conditions)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var said = mix.Options(string.Join(" and ", Enumerable.Repeat("bpm>1", conditions)), how: asked => asked with { SongArtist = name, StepArtist = name }).Conditions.Count;
            Assert.Equal(conditions, said);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }

    [Fact]
    public void APressThatWouldMakeTheFilterTooLongChangesNothing()
    {
        var filter = $"song contains '{new string('a', 980)}'";

        Assert.Equal(filter, Press(filter, FilterKind.SongType, "songType = 'Remix'").Filter);
    }

    private static FilterAsOptions Press(string filter, FilterKind kind, string? choice)
    {
        return Phoenix2.Options(filter, how: asked => asked with { Press = new FilterPress(kind, choice) });
    }

    private static FilterChoice ChoiceIn(FilterAsOptions options, FilterKind kind, string pql)
    {
        return options.Choices.Where(choices => choices.Kind == kind).SelectMany(choices => choices.All).Single(choice => choice.Pql == pql);
    }

    private static IReadOnlyList<(string Words, int Count, bool IsOn)> Of(FilterAsOptions options, FilterKind kind)
    {
        return options.Choices.Where(choices => choices.Kind == kind).SelectMany(choices => choices.All)
            .Select(choice => (((PqlAsks)choice.Means).Values[0].First!.Text, choice.Count, choice.IsOn)).ToArray();
    }

    private static (int All, int Left) LeftOf(FilterAsOptions options, ChartTypeCategory side, int level)
    {
        var folder = options.Folders.Single(folder => folder.Level == new FilterLevel(side, level));
        return (folder.All, folder.Left);
    }

    private static IEnumerable<string> Lit(FilterAsOptions options)
    {
        return options.Folders.Where(folder => folder.IsLit).Select(folder => $"{folder.Level.Side.GetShortHand()}{folder.Level.Number}");
    }

    private static bool HoldsOneAnswer(FilterKind kind)
    {
        return kind is not (FilterKind.Skill or FilterKind.SongArtist or FilterKind.StepArtist or FilterKind.Change or FilterKind.SavedIn or FilterKind.CountsIn
            or FilterKind.Type or FilterKind.SongType or FilterKind.Channel or FilterKind.OnMix or FilterKind.PassedOn);
    }

    private static bool IsAnswerTo(FilterKind kind, FilterChoice choice, PqlHelpCondition condition)
    {
        if (condition.Means is not PqlAsks asks) return false;
        var field = choice.Means is PqlAsks { Field: var asked } ? asked : "passed";
        var isPositive = asks.Sign is not ("<>" or "notin" or "contains" or "notcontains" or "like" or "notlike");
        return kind switch
        {
            FilterKind.YourScores => asks.Field is "passed" or "played",
            FilterKind.Debut or FilterKind.BpmChanges => asks.Field == field,
            FilterKind.OnMix or FilterKind.PassedOn => asks.Field == field && asks.Values.SequenceEqual(((PqlAsks)choice.Means).Values),
            _ => asks.Field == field && isPositive
        };
    }
}
