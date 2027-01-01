using System;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMixToFilter;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PqlFiltersTests
{
    [Fact]
    [Trait("Verifies", "PQL-001")]
    public void AFilterFindsTheChartsThatFitAllOfIt()
    {
        var mix = new AMixToFilter()
            .With("Good Night S20")
            .With("4NT S22", best: Broken())
            .With("Odin S21", best: Pass("S"))
            .With("Odin D21")
            .With("Bee S17");

        Assert.Equal(["4NT S22", "Good Night S20"], mix.Find("level between S20-S22 and passed = false"));
        Assert.Equal(["4NT S22", "Good Night S20"], mix.Find("LEVEL BETWEEN s20-s22 AND PASSED = FALSE"));
        Assert.Equal(["4NT S22", "Bee S17", "Good Night S20", "Odin D21", "Odin S21"], mix.Find(""));
    }

    [Theory]
    [Trait("Verifies", "PQL-003")]
    [InlineData("skill = 'Twists' and skill = 'Brackets'", true)]
    [InlineData("skill in ('Twists', 'Drills')", true)]
    [InlineData("skill <> 'Twists'", false)]
    [InlineData("skill contains 'bracket'", true)]
    [InlineData("skill notcontains 'bracket'", false)]
    [InlineData("skill notin ('Drills', 'Hands')", true)]
    public void OneOfSeveralNamesIsEnough(string filter, bool finds)
    {
        var mix = new AMixToFilter().With("Tales of Pumpnia S20", skills: ["Doublesteps", "Brackets", "Twists"]);

        Assert.Equal(finds, mix.Find(filter).Length == 1);
    }

    [Theory]
    [Trait("Verifies", "PQL-003")]
    [InlineData("grade between 'AA'-'S'", "AA AA+ AAA AAA+ S")]
    [InlineData("grade between 'S'-'AA'", "AA AA+ AAA AAA+ S")]
    [InlineData("grade > 'SS'", "SS+ SSS SSS+")]
    [InlineData("grade >= 'SSS'", "SSS SSS+")]
    [InlineData("grade < 'D'", "F")]
    [InlineData("grade <= 'D'", "F D")]
    [InlineData("grade in ('F', 'B'-'A+')", "F B A A+")]
    [InlineData("grade like 'S%'", "S S+ SS SS+ SSS SSS+")]
    [InlineData("grade like 'S_'", "S+ SS")]
    [InlineData("grade notlike '%A%' and grade <> none", "F D C B S S+ SS SS+ SSS SSS+")]
    public void NamesThatHaveAnOrderTakeTheSignsOfANumber(string filter, string grades)
    {
        var mix = new AMixToFilter().With("Never Played S1");
        foreach (var grade in Enum.GetValues<PhoenixLetterGrade>().Select(grade => grade.GetName()))
            mix.With($"{grade} S20", best: Pass(grade));

        Assert.Equal(grades.Split(' ').Select(grade => $"{grade} S20").Order(StringComparer.Ordinal),
            mix.Find(filter));
    }

    [Theory]
    [Trait("Verifies", "PQL-004")]
    [InlineData("level = S20", "S20 SP20")]
    [InlineData("level = D20", "D20 DP20 HD20")]
    [InlineData("level = 20", "D20 DP20 HD20 S20 SP20")]
    [InlineData("level = CoOp3", "CoOp3 CoOp18")]
    [InlineData("level = SP20", "SP20")]
    [InlineData("level = HD20", "HD20")]
    [InlineData("level = DP20", "DP20")]
    [InlineData("level = S", "S4 S20 S21 SP20")]
    [InlineData("level = D", "D4 D20 DP20 HD20")]
    [InlineData("level = CoOp", "CoOp2 CoOp3 CoOp18")]
    [InlineData("level notin (S, D)", "CoOp2 CoOp3 CoOp18")]
    [InlineData("level >= S20", "S20 S21 SP20")]
    [InlineData("level < 20", "D4 S4")]
    [InlineData("level <= 5", "D4 S4")]
    [InlineData("level > CoOp2", "CoOp3 CoOp18")]
    [InlineData("level = D20 and type <> 'Half-Double'", "D20 DP20")]
    [InlineData("type = 'Double'", "D4 D20")]
    [InlineData("type = 'Co-op'", "CoOp2 CoOp3 CoOp18")]
    public void ALevelFindsItsFolderOrOneTypeOfIt(string filter, string levels)
    {
        var mix = new AMixToFilter(MixEnum.XX)
            .With("Song S4", "Song D4", "Song S20", "Song S21", "Song SP20", "Song D20", "Song HD20", "Song DP20",
                "Song CoOp2", "Song CoOp3")
            .With("Song CoOp18", chart => chart.WithPlayerCount(3));

        Assert.Equal(levels.Split(' ').Select(level => $"Song {level}").Order(StringComparer.Ordinal),
            mix.Find(filter));
    }

    [Theory]
    [Trait("Verifies", "PQL-004")]
    [InlineData("level = Crazy9", "Bee S9")]
    [InlineData("level between Crazy7-Crazy9", "Bee S9|Hypnosis S7")]
    [InlineData("level between Crazy9-7", "Bee S9|Hypnosis S7")]
    [InlineData("level = Crazy", "Bee S9|Hypnosis S7")]
    [InlineData("level >= Hard8", "Will-O-The-Wisp S9")]
    [InlineData("level in (Hard9, Freestyle)", "Slam D6|Will-O-The-Wisp S9")]
    [InlineData("level = AnotherHard9", "Another Truth S9")]
    [InlineData("level = another hard 9", "Another Truth S9")]
    [InlineData("level <> Crazy9", "Another Truth S9|Emperor D6|Hypnosis S7|Slam D6|Will-O-The-Wisp S9")]
    [InlineData("level = S9", "Another Truth S9|Bee S9|Will-O-The-Wisp S9")]
    [InlineData("level = 9", "Another Truth S9|Bee S9|Will-O-The-Wisp S9")]
    [InlineData("level = D6", "Emperor D6|Slam D6")]
    [InlineData("level = D", "Emperor D6|Slam D6")]
    public void BeforeExceedALevelIsFoundByItsNameAndByItsNumber(string filter, string charts)
    {
        var prex3 = new AMixToFilter(MixEnum.Prex3)
            .With("Bee S9", chart => chart.WithSlot(LegacySlot.Crazy))
            .With("Hypnosis S7", chart => chart.WithSlot(LegacySlot.Crazy))
            .With("Will-O-The-Wisp S9", chart => chart.WithSlot(LegacySlot.Hard))
            .With("Another Truth S9", chart => chart.WithSlot(LegacySlot.AnotherHard))
            .With("Slam D6", chart => chart.WithSlot(LegacySlot.Freestyle))
            .With("Emperor D6");

        Assert.Equal(charts.Split('|'), prex3.Find(filter));
    }

    [Theory]
    [Trait("Verifies", "PQL-005")]
    [InlineData("level between S20-S22", "S20 S21 S22")]
    [InlineData("level between S22-S20", "S20 S21 S22")]
    [InlineData("level between 20-22", "D21 D22 S20 S21 S22")]
    [InlineData("level in (S20-S22, D21)", "D21 S20 S21 S22")]
    [InlineData("level notin (S20-S22, D21)", "CoOp2 D16 D17 D19 D22 S16 S18 S19")]
    [InlineData("level in (S16-S18, D17-D19)", "D17 D19 S16 S18")]
    public void ASpanHoldsBothItsEndsAndAListAnyNumberOfThem(string filter, string levels)
    {
        var mix = new AMixToFilter().With("Song S16", "Song S18", "Song S19", "Song S20", "Song S21", "Song S22",
            "Song D16", "Song D17", "Song D19", "Song D21", "Song D22", "Song CoOp2");

        Assert.Equal(levels.Split(' ').Select(level => $"Song {level}"), mix.Find(filter));
    }

    [Fact]
    [Trait("Verifies", "PQL-005")]
    public void VersionsLengthsAndNumbersStandInSpansAndListsAsWell()
    {
        var mix = new AMixToFilter()
            .With("A S1", chart => chart.WithAddedIn("1.00.0").Lasting(90), scoringLevel: 21.5)
            .With("B S1", chart => chart.WithAddedIn("1.01.0").Lasting(119), scoringLevel: 24)
            .With("C S1", chart => chart.WithAddedIn("1.02.0").Lasting(130), scoringLevel: 24.1)
            .With("D S1", chart => chart.WithAddedIn("1.03.0").Lasting(131));

        Assert.Equal(["B S1", "C S1"], mix.Find("version between '1.01.0'-'1.02.0'"));
        Assert.Equal(["A S1", "C S1"], mix.Find("duration in (1:30, 2:00-2:10)"));
        Assert.Equal(["A S1", "B S1", "D S1"], mix.Find("scoringLevel in (21.5-24, none)"));
    }

    [Theory]
    [Trait("Verifies", "PQL-006")]
    [InlineData("song = 'allegro piu mosso'", "Allegro Più Mosso")]
    [InlineData("song = 'King''s Tomb'", "King’s Tomb")]
    [InlineData("song = 'goodnight'", "")]
    [InlineData("song = 'Good Night'", "Good Night")]
    [InlineData("song = 'ＧＯＯＤ  NIGHT'", "Good Night")]
    [InlineData("song contains 'good night'", "Good Night|Good Night - FULL SONG -")]
    [InlineData("song contains ' the '", "Beat of the War")]
    [InlineData("song like 'love%'", "Love is a Danger Zone")]
    [InlineData("song like 'L_ve%'", "Love is a Danger Zone")]
    [InlineData("song like 'love'", "")]
    [InlineData("song like '%n_g%'", "Good Night|Good Night - FULL SONG -")]
    [InlineData("song contains '%'", "100% Pure")]
    [InlineData("song in ('good night', 'miss s'' story')", "Good Night|Miss S' story")]
    [InlineData("artist = 'BanYa'", "Beat of the War|Love is a Danger Zone")]
    [InlineData("artist = 'BanYa & Cranky'", "Love is a Danger Zone")]
    [InlineData("artist contains 'BanYa'", "Beat of the War|Love is a Danger Zone")]
    public void NamesForgiveWhatAKeyboardChangesAndNothingElse(string filter, string songs)
    {
        var mix = new AMixToFilter()
            .With("Allegro Più Mosso S10", "King’s Tomb S10", "Good Night S10", "Good Night - FULL SONG - S10",
                "Miss S' story S10", "100% Pure S10")
            .With("Beat of the War S10", chart => chart.WithArtist("BanYa"))
            .With("Love is a Danger Zone S10", chart => chart.WithArtist("BanYa & Cranky"));

        Assert.Equal(songs.Split('|', StringSplitOptions.RemoveEmptyEntries).Select(song => $"{song} S10")
            .Order(StringComparer.Ordinal), mix.Find(filter));
    }

    [Fact]
    [Trait("Verifies", "PQL-006")]
    public void ANameTypedWithAPhonesQuotesFindsItsSong()
    {
        var mix = new AMixToFilter().With("Miss S' story S9", "Miss S' story D12", "Miss You S9");

        Assert.Equal(["Miss S' story D12", "Miss S' story S9"], mix.Find("song = ‘Miss S’ story’"));
    }

    [Fact]
    [Trait("Verifies", "PQL-006")]
    public void APatternFullOfWildcardsIsAnsweredAtOnce()
    {
        var mix = new AMixToFilter().With($"{new string('a', 400)} S1");

        Assert.Empty(mix.Find($"song like '{string.Concat(Enumerable.Repeat("%a", 480))}'"));
        Assert.Single(mix.Find($"song like '{string.Concat(Enumerable.Repeat("%a", 400))}'"));
    }

    [Theory]
    [Trait("Verifies", "PQL-007")]
    [InlineData("bpm = 200", true)]
    [InlineData("bpm <= 150", true)]
    [InlineData("bpm between 450-500", false)]
    [InlineData("bpm > 440", false)]
    [InlineData("bpm < 100", false)]
    [InlineData("bpm in (90, 440)", true)]
    [InlineData("fastestBpm <= 150", false)]
    [InlineData("slowestBpm >= 180", false)]
    [InlineData("slowestBpm = 100", true)]
    [InlineData("bpmChanges = true", true)]
    public void BpmIsEverySpeedOfASong(string filter, bool finds)
    {
        var mix = new AMixToFilter().With("::POINT_NEMO:: D28", chart => chart.WithBpm(100, 440));

        Assert.Equal(finds, mix.Find(filter).Length == 1);
    }

    [Theory]
    [Trait("Verifies", "PQL-007")]
    [InlineData(21.43, "21.4")]
    [InlineData(21.45, "21.5")]
    [InlineData(21.9632, "22")]
    [InlineData(27.806341, "27.8")]
    public void AScoringLevelIsTheOneOnTheCard(double kept, string printed)
    {
        var mix = new AMixToFilter().With("Odin S21", scoringLevel: kept);

        Assert.Equal(printed, kept.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
            .Replace(".0", ""));
        Assert.Single(mix.Find($"scoringLevel = {printed}"));
        Assert.Single(mix.Find($"scoringLevel between {printed}-{printed}"));
        Assert.Empty(mix.Find($"scoringLevel > {printed}"));
        Assert.Empty(mix.Find($"scoringLevel < {printed}"));
    }

    [Fact]
    [Trait("Verifies", "PQL-007")]
    public void ANumberIsComparedWithEveryDecimalItCanHave()
    {
        var mix = new AMixToFilter()
            .With("LIMBO S20", chart => chart.WithBpm(191.91m, 191.91m).WithNoteCount(1000), nps: 12.5m)
            .With("Slam S20", chart => chart.WithBpm(131.99m, 131.99m).WithNoteCount(1001), nps: 12.4m);

        Assert.Equal(["LIMBO S20"], mix.Find("bpm = 191.91"));
        Assert.Equal(["LIMBO S20"], mix.Find("nps >= 12.5"));
        Assert.Equal(["Slam S20"], mix.Find("noteCount > 1000"));
        Assert.Equal(["LIMBO S20", "Slam S20"], mix.Find("bpm < 192"));
    }

    [Theory]
    [Trait("Verifies", "PQL-008")]
    [InlineData("passDifficulty = none", true)]
    [InlineData("passDifficulty >= 'Hard'", false)]
    [InlineData("passDifficulty < 'Hard'", false)]
    [InlineData("passDifficulty <> 'Hard'", true)]
    [InlineData("passDifficulty notin ('Hard', none)", false)]
    [InlineData("passDifficulty like '%'", false)]
    [InlineData("passDifficulty notlike '%'", true)]
    [InlineData("passDifficulty notcontains 'hard'", true)]
    [InlineData("passDifficulty in ('Hard', none)", true)]
    [InlineData("not passDifficulty = 'Hard'", true)]
    [InlineData("scoringLevel < 30", false)]
    [InlineData("scoringLevel <> 0", true)]
    [InlineData("nps = 0", false)]
    [InlineData("noteCount <= 0", false)]
    [InlineData("duration < 1:30", false)]
    [InlineData("duration = 0:00", false)]
    [InlineData("duration = none", true)]
    [InlineData("artist = 'Unknown'", false)]
    [InlineData("artist = none", true)]
    [InlineData("bpmChanges = false", false)]
    [InlineData("bpmChanges <> true", true)]
    [InlineData("bpm > 0", false)]
    public void AFactNobodyKnowsIsNeverAValue(string filter, bool finds)
    {
        var mix = new AMixToFilter().With("1948 D29", chart => chart.WithArtist("Unknown").Lasting(0),
            passDifficulty: TierListCategory.Unrecorded);

        Assert.Equal(finds, mix.Find(filter).Length == 1);
    }

    [Theory]
    [Trait("Verifies", "PQL-009")]
    [InlineData("played = true and passed = false", true)]
    [InlineData("grade >= 'A'", false)]
    [InlineData("grade = none", true)]
    [InlineData("score = none", true)]
    [InlineData("score > 900000", false)]
    [InlineData("recordedDays <= 30", true)]
    [InlineData("recordedDays = 7", true)]
    [InlineData("recordedDays < 7", false)]
    public void ABrokenBestHasNoGradeAndNoScoreButADay(string filter, bool finds)
    {
        var mix = new AMixToFilter().With("Odin S20", best: Broken("AA", 912_000, daysAgo: 7));

        Assert.Equal(finds, mix.Find(filter).Length == 1);
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    public void AFilterAsksAboutTheListsAndThePumbilityOfThePlayer()
    {
        var mix = new AMixToFilter()
            .With("Odin S20", isToDo: true, isFavorite: true, countsInPumbility: true)
            .With("Bee S17", isToDo: true)
            .With("Jump S20", best: Pass("S", 970_000, PhoenixPlate.SuperbGame));

        Assert.Equal(["Bee S17", "Odin S20"], mix.Find("savedIn = 'To Do'"));
        Assert.Equal(["Odin S20"], mix.Find("savedIn = 'To Do' and savedIn = 'Favorites'"));
        Assert.Equal(["Jump S20"], mix.Find("savedIn = none"));
        Assert.Equal(["Odin S20"], mix.Find("countsIn = 'PUMBILITY'"));
        Assert.Equal(["Bee S17", "Jump S20"], mix.Find("countsIn = none"));
        Assert.Equal(["Jump S20"], mix.Find("plate between 'MG'-'EG' and score = 970000"));
    }

    [Theory]
    [Trait("Verifies", "PQL-010")]
    [InlineData("songType = 'Remix' or songType = 'Full Song' and level >= 22", "Full D23|Remix D23")]
    [InlineData("songType = 'Remix' or (songType = 'Full Song' and level >= 22)", "Full D23|Remix D10|Remix D23")]
    [InlineData("not songType in ('Remix', 'Full Song') and level >= 22", "Arcade D10|Arcade D23|Full D10|Remix D10")]
    [InlineData("songType notin ('Remix', 'Full Song') and level >= 22", "Arcade D23")]
    [InlineData("(not songType in ('Remix', 'Full Song')) and level >= 22", "Arcade D23")]
    [InlineData("not not songType = 'Remix'", "Remix D10|Remix D23")]
    [InlineData("level = D10 and songType = 'Remix' or songType = 'Full Song'", "Full D10|Full D23|Remix D10")]
    public void ConditionsAreReadFromLeftToRightAndNotReachesToTheEnd(string filter, string charts)
    {
        var mix = new AMixToFilter()
            .With("Remix D10", chart => chart.WithSongType(SongType.Remix))
            .With("Remix D23", chart => chart.WithSongType(SongType.Remix))
            .With("Full D10", chart => chart.WithSongType(SongType.FullSong))
            .With("Full D23", chart => chart.WithSongType(SongType.FullSong))
            .With("Arcade D10", "Arcade D23");

        Assert.Equal(charts.Split('|'), mix.Find(filter));
    }

    [Theory]
    [Trait("Verifies", "PQL-010")]
    [Trait("Verifies", "PQL-012")]
    [InlineData("no level >= S20", "Song D20|Song S19")]
    [InlineData("no level between S19-S20", "Song D20|Song S21")]
    [InlineData("without level > S19 < S21", "Song D20|Song S19|Song S21")]
    [InlineData("no S20", "Song D20|Song S19|Song S21")]
    [InlineData("no level = S20 or better", "Song D20|Song S19")]
    [InlineData("level = D20 or no level >= S20", "Song D20|Song S19")]
    public void NoLeavesOutWhateverStandsBehindIt(string filter, string charts)
    {
        var mix = new AMixToFilter().With("Song S19", "Song S20", "Song S21", "Song D20");

        Assert.Equal(charts.Split('|'), mix.Find(filter));
        Assert.Equal(charts.Split('|'), mix.Find(mix.Read(filter).Kept));
    }

    [Theory]
    [Trait("Verifies", "PQL-026")]
    [InlineData("artist = 'MAX'", true)]
    [InlineData("artist = 'Nato'", true)]
    [InlineData("artist = 'SLAM & Nato'", true)]
    [InlineData("artist = 'SLAM'", false)]
    [InlineData("artist <> 'MAX'", false)]
    [InlineData("artist = 'MAX' and artist = 'Nato'", true)]
    [InlineData("artist in ('MAX', 'Yahpp')", true)]
    [InlineData("artist contains 'max'", true)]
    [InlineData("artist = none", false)]
    public void ASongIsFoundUnderEverybodyBehindItsCreditAndUnderTheCreditItself(string filter, bool finds)
    {
        var mix = new AMixToFilter().With("Paradoxx S21", chart => chart.WithArtist("SLAM & Nato"));

        Assert.Equal(finds, mix.Find(filter).Length == 1);
    }

    [Theory]
    [Trait("Verifies", "PQL-026")]
    [InlineData("stepArtist = 'EXC'", "1949 D28")]
    [InlineData("stepArtist = 'FEFEMZ & EXC'", "1949 D28")]
    [InlineData("stepArtist = 'OSING'", "Bee S17")]
    [InlineData("stepArtist = 'ANDAMIRO'", "Slam S18")]
    [InlineData("stepArtist = none", "Odin S20|Viyella's Nightmare D25")]
    [InlineData("stepArtist <> 'EXC'", "Bee S17|Odin S20|Slam S18|Viyella's Nightmare D25")]
    public void StepsAreFoundByTheSameRuleAndOnlyWhatNamesNobodyHasNone(string filter, string charts)
    {
        var mix = new AMixToFilter().With("Viyella's Nightmare D25")
            .With("1949 D28", chart => chart.WithStepArtist("FEFEMZ & EXC"))
            .With("Bee S17", chart => chart.WithStepArtist("DAEGUOSU"))
            .With("Slam S18", chart => chart.WithStepArtist("ANDAMIRO"))
            .With("Odin S20", chart => chart.WithStepArtist("Unknown"));

        Assert.Equal(charts.Split('|'), mix.Find(filter));
    }

    [Fact]
    [Trait("Verifies", "PQL-026")]
    public void ASongWithoutACreditIsFoundUnderWhoeverIsKnownToHaveMadeIt()
    {
        var mix = new AMixToFilter().With("Destr0yer S18", chart => chart.WithArtist("Unknown"))
            .With("Nobody Knows S18", chart => chart.WithArtist("Unknown"));

        Assert.Equal(["Destr0yer S18"], mix.Find("artist = 'sakuzyo'"));
        Assert.Equal(["Nobody Knows S18"], mix.Find("artist = none"));
    }

    [Theory]
    [Trait("Verifies", "PQL-002")]
    [Trait("Verifies", "PQL-003")]
    [InlineData("level = S20 and debutMix <= 'Prime 2'", "Good Night|Pumptris")]
    [InlineData("debutMix = 'NX2'", "Pumptris")]
    [InlineData("debutMix = 'NX2 / Next Xenesis'", "Pumptris")]
    [InlineData("debutMix = Nx2", "Pumptris")]
    [InlineData("debutMix > 'Phoenix'", "Extravaganza|Odin")]
    [InlineData("debutMix between 'Prime 2'-'NX'", "Good Night|Pumptris")]
    [InlineData("debutMix notin ('NX2', 'Rise')", "4NT|Good Night|Odin")]
    public void AChartIsAskedForTheMixItCameOutOn(string filter, string songs)
    {
        AMixToFilter From(AMixToFilter mix, string song, MixEnum debut) =>
            mix.With($"{song} S20", chart => chart.WithOriginalMix(debut));
        var mix = From(From(From(From(new AMixToFilter().With("Odin S20"), "Good Night", MixEnum.Prime2), "4NT",
            MixEnum.Phoenix), "Pumptris", MixEnum.Nx2), "Extravaganza", MixEnum.Rise);

        Assert.Equal(songs.Split('|').Select(song => $"{song} S20"), mix.Find(filter));
    }

    [Fact]
    [Trait("Verifies", "PQL-012")]
    public void AnotherSpellingOfAValueFindsTheSame()
    {
        var mix = new AMixToFilter()
            .With("Odin S20", chart => chart.WithChannel(Channel.RiseVol1).WithSongType(SongType.FullSong),
                skills: ["Mid-4 Doubles"], passDifficulty: TierListCategory.VeryHard)
            .With("Bee S17", chart => chart.WithChannel(Channel.KPop));

        foreach (var filter in new[]
                 {
                     "channel = 'RiseVol1'", "channel = 'R!SE Vol.1'", "songType = 'FullSong'",
                     "passDifficulty = 'VeryHard'", "skill = Mid 4 Doubles"
                 })
            Assert.Equal(["Odin S20"], mix.Find(filter));
    }

    [Fact]
    [Trait("Verifies", "PQL-013")]
    public void AValueOnlyAnotherMixHasIsReadAndFindsNothing()
    {
        var phoenix2 = new AMixToFilter()
            .With("Odin D20", chart => chart.WithChannel(Channel.Original).WithAddedIn("1.01.0"));
        var rise = new AMixToFilter(MixEnum.Rise).WithVersions("Base", "0.2.1")
            .With("Odin HD12", best: Pass("AA", 910_000, PhoenixPlate.UltimateGame))
            .With("Bee S12", best: Pass("A", 800_000));

        Assert.Empty(phoenix2.Find("type = 'Half-Double'"));
        Assert.Empty(phoenix2.Find("channel = 'J-Music'"));
        Assert.Empty(phoenix2.Find("skill = 'Twist 90'"));
        Assert.Empty(phoenix2.Find("level = CoOp"));
        Assert.Equal(["Odin HD12"], rise.Find("level = D12"));
        Assert.Equal(["Odin HD12"], rise.Find("grade >= 'A+'"));
        Assert.Equal(["Odin HD12"], rise.Find("plate = 'FC'"));
        Assert.Equal(["Odin HD12"], rise.Find("plate = 'UG'"));
        Assert.Empty(phoenix2.Find("level = Crazy9"));
        Assert.Empty(rise.Find("passDifficulty = 'Hard'"));
        foreach (var filter in new[]
                 {
                     "version = '2.08.0'", "version = 2.08.0", "version >= '2.08.0'", "version < '2.08.0'",
                     "version between '1.00.0'-'2.08.0'"
                 })
            Assert.Empty(phoenix2.Find(filter));
        Assert.Equal(["Odin D20"], phoenix2.Find("version <> '2.08.0'"));
        Assert.Empty(rise.Find("version = '1.02.0'"));
        Assert.Equal(FilterMistakeKind.NoSuchValue, phoenix2.Read("version = '9.99.0'").Mistakes[0].Kind);
        Assert.Empty(rise.Read("version = 'Base'").Mistakes);
    }

    [Theory]
    [Trait("Verifies", "PQL-014")]
    [InlineData("level between S20-S22 and passed = false", "S20 S21 S22")]
    [InlineData("level = 20 and songType = 'Remix'", "S20 D20")]
    [InlineData("type = 'Double' and level >= 28", "D28 D29")]
    [InlineData("level = S20 or level = D21", "S20 D21")]
    [InlineData("level = S20 or passed = false", "")]
    [InlineData("songType = 'Remix'", "")]
    [InlineData("", "")]
    [InlineData("level = S20 and (passed = false or level = D20)", "")]
    [InlineData("(level = S20 and passed = false)", "S20")]
    [InlineData("level = S20 and level = S21", "")]
    [InlineData("level = CoOp and debut = true", "CoOp2")]
    [InlineData("level >= S27", "")]
    public void AFilterNamesTheLevelsItAsksAbout(string filter, string levels)
    {
        var mix = new AMixToFilter()
            .With("Song S20", best: Pass("S"))
            .With("Song S21", "Song S22", "Song D20", "Song D21", "Song D28", "Song D29", "Song CoOp2");

        Assert.Equal(levels.Split(' ', StringSplitOptions.RemoveEmptyEntries), mix.LevelsNamedBy(filter));
    }

    [Fact]
    [Trait("Verifies", "PQL-014")]
    public void ANameFromBeforeExceedIsOnNoMap()
    {
        var prex3 = new AMixToFilter(MixEnum.Prex3).With("Bee S9", chart => chart.WithSlot(LegacySlot.Crazy));

        Assert.Equal(["S9"], prex3.LevelsNamedBy("level = S9"));
        Assert.Empty(prex3.LevelsNamedBy("level = Crazy9"));
    }

    [Fact]
    [Trait("Verifies", "PQL-014")]
    public void ATypeNamesLevelsOnlyWhereItKeepsWholeOnes()
    {
        var infinity = new AMixToFilter(MixEnum.Infinity).With("Song D20", "Song HD20", "Song HD21", "Song S20");
        var rise = new AMixToFilter(MixEnum.Rise).With("Song HD20", "Song HD21", "Song S20");

        Assert.Equal(["D20"], infinity.LevelsNamedBy("level = D20 and type <> 'Half-Double'"));
        Assert.Empty(infinity.LevelsNamedBy("type = 'Half-Double'"));
        Assert.Equal(["D20", "D21"], rise.LevelsNamedBy("type = 'Half-Double'"));
    }

    [Fact]
    [Trait("Verifies", "PQL-014")]
    public void ALevelThatsAllPassedIsStillNamed()
    {
        var mix = new AMixToFilter().With("Odin S20", best: Pass("S")).With("Bee S21", "Jump S21");

        Assert.Equal(["Bee S21", "Jump S21"], mix.Find("level between S20-S21 and passed = false"));
        Assert.Equal(["S20", "S21"], mix.LevelsNamedBy("level between S20-S21 and passed = false"));
    }
}
