using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PqlReaderTests
{
    private static readonly AMixToFilter Phoenix2 = new AMixToFilter()
        .With("Good Night S20", "Good Night - FULL SONG - D20", "Odin D23", "Bee S17", "Jump D26", "Conflict S26",
            "Dizzy Dance, Street Light S18", "YOU AND I D18", "Miss S' story S9", "King’s Tomb D21", "1950 S20",
            "Phalanx \"RS2018 edit\" S16", "Destrier D29", "Love is a Danger Zone CoOp2", "Gargoyle CoOp3")
        .With("Witch Doctor #1 D20", chart => chart.WithArtist("Yahpp"))
        .With("Turkey March S12", chart => chart.WithArtist("BanYa"));

    [Theory]
    [Trait("Verifies", "PQL-012")]
    [InlineData("S20", "level = S20")]
    [InlineData("s20-22", "level between S20-S22")]
    [InlineData("d21+", "level >= D21")]
    [InlineData("20 <= level <= 22", "level between 20-22")]
    [InlineData("s20 d21", "level in (S20, D21)")]
    [InlineData("level = S20, D21", "level in (S20, D21)")]
    [InlineData("level = single 20", "level = S20")]
    [InlineData("level = C3", "level = CoOp3")]
    [InlineData("level = CoOp ×3", "level = CoOp3")]
    [InlineData("level != S20", "level <> S20")]
    [InlineData("level is not S20", "level <> S20")]
    [InlineData("songType not in ('Remix')", "songType notin ('Remix')")]
    [InlineData("bpm at least 180", "bpm >= 180")]
    [InlineData("bpm over 180", "bpm > 180")]
    [InlineData("bpm up to 150", "bpm <= 150")]
    [InlineData("bpm ≥ 180", "bpm >= 180")]
    [InlineData("songType = full song", "songType = 'Full Song'")]
    [InlineData("songType = \"Full Song\"", "songType = 'Full Song'")]
    [InlineData("songType = FullSong", "songType = 'Full Song'")]
    [InlineData("song = Miss S' story", "song = 'Miss S'' story'")]
    [InlineData("song love", "song contains 'love'")]
    [InlineData("song type = 'Remix'", "songType = 'Remix'")]
    [InlineData("Added in = 1.02", "version = '1.02.0'")]
    [InlineData("songType = 'Remix' or 'Full Song'", "songType in ('Remix', 'Full Song')")]
    [InlineData("not passed", "passed = false")]
    [InlineData("debut = yes", "debut = true")]
    [InlineData("score >= 990k", "score >= 990000")]
    [InlineData("duration > 2 minutes", "duration > 2:00")]
    [InlineData("level = S20 and", "level = S20")]
    [InlineData("(level = S20", "(level = S20)")]
    [InlineData("songType = 'Remix", "songType = 'Remix'")]
    [InlineData("level = S20 or level = D20 and passed = false", "(level = S20 or level = D20) and passed = false")]
    [InlineData("level in (Crazy 9, 'Hard 8')", "level in (Crazy9, Hard8)")]
    [InlineData("step artist = nimgo", "stepArtist = 'nimgo'")]
    [InlineData("song artist is BanYa", "artist = 'BanYa'")]
    [InlineData("debut mix = nx2", "debutMix = 'NX2'")]
    public void AnotherWayToWriteItIsKeptInOne(string written, string kept)
    {
        Assert.Equal(kept, Kept(written));
        Assert.Equal(kept, Kept(kept));
    }

    [Theory]
    [Trait("Verifies", "PQL-012")]
    [InlineData("LEVEL = s20 AND Passed = FALSE")]
    [InlineData("level=S20")]
    [InlineData("channel = 'RiseVol1'")]
    [InlineData("songType = 'remixes'")]
    [InlineData("level = 's20'")]
    [InlineData("song = 'King''s Tomb'")]
    [InlineData("not level = S20")]
    [InlineData("(level = S20 or passed = false) and level >= 20")]
    [InlineData("level = S20\nand passed = false")]
    public void WhatNeedsNoChangeStaysAsItWasTyped(string written)
    {
        Assert.Equal(written, Kept(written));
    }

    [Theory]
    [Trait("Verifies", "PQL-012")]
    [InlineData("level = S20 && passed = true", "level = S20 and passed = true")]
    [InlineData("level = S20 &&passed = true", "level = S20 and passed = true")]
    [InlineData("level = S20.and passed = true", "level = S20 and passed = true")]
    [InlineData("level = S17 or or or level = D20", "level = S17 or level = D20")]
    [InlineData("level = S20 and not and songType = 'Remix'", "level = S20 and songType = 'Remix'")]
    [InlineData("(level = S20 or)", "(level = S20)")]
    [InlineData("debut 0or D24", "debut = false or level = D24")]
    [InlineData("nps in (12, |5)", "nps in (12, 5)")]
    [InlineData("bpm in (|180|200)", "bpm in (180, 200)")]
    [InlineData("level in (S20, 2’5", "level in (S20, 2, 5)")]
    [InlineData("D in (S20, S25", "level in (S20, S25)")]
    [InlineData("without level in (S3", "level notin (S3)")]
    [InlineData("bpm = '180", "bpm = 180")]
    [InlineData("duration < 1000 minutes", "duration < 999:59")]
    [InlineData("no passed like '%'", "passed notlike '%'")]
    [InlineData("level >= 20 <= S22", "level between S20-S22")]
    [InlineData("level between 2-CoOp3", "level between CoOp2-CoOp3")]
    [InlineData("level > S20 <= S22", "(level > S20 and level <= S22)")]
    [InlineData("level >= S20 <= D21", "(level >= S20 and level <= D21)")]
    [InlineData("level in (S22+, D25+)", "level in (S22-S26, D25-D29)")]
    [InlineData("song isolated", "song contains 'isolated'")]
    [InlineData("song nothing", "song contains 'nothing'")]
    [InlineData("song = Bee, YOU AND I and level = D18", "song in ('Bee', 'YOU AND I') and level = D18")]
    [InlineData("song contains 'bee' or 'love'", "song contains 'bee' or song contains 'love'")]
    [InlineData("skill = 'Runs' and 'Twists'", "skill = 'Runs' and skill = 'Twists'")]
    [InlineData("song contains love\nwitch", "song contains 'love witch'")]
    [InlineData("song contains good \n\t night and debut = true", "song contains 'good night' and debut = true")]
    [InlineData("level = S22,and passed = false", "level = S22 and passed = false")]
    [InlineData("level = S22;and passed = false", "level = S22 and passed = false")]
    [InlineData("level = S22, and passed = false", "level = S22 and passed = false")]
    public void WhatsKeptCanBeReadAgain(string written, string kept)
    {
        Assert.Equal(kept, Kept(written));
        Assert.Equal(kept, Kept(kept));
    }

    [Theory]
    [Trait("Verifies", "PQL-010")]
    [Trait("Verifies", "PQL-012")]
    [InlineData("songType = 'Remix' or songType = 'Full Song' and level >= 22",
        "(songType = 'Remix' or songType = 'Full Song') and level >= 22")]
    [InlineData("level = S20 and passed = false or level = D20 and debut = true",
        "((level = S20 and passed = false) or level = D20) and debut = true")]
    [InlineData("not songType in ('Remix', 'Full Song') and level >= 22",
        "not (songType in ('Remix', 'Full Song') and level >= 22)")]
    [InlineData("level = S20 and not passed = true and debut = true",
        "level = S20 and not (passed = true and debut = true)")]
    public void BracketsShowHowItsRead(string written, string kept)
    {
        Assert.Equal(kept, Kept(written));
    }

    [Theory]
    [Trait("Verifies", "PQL-011")]
    [InlineData("level =", FilterMistakeKind.StillToCome, 0, 7)]
    [InlineData("level between S20-", FilterMistakeKind.StillToCome, 14, 18)]
    [InlineData("songType in ()", FilterMistakeKind.EmptyBrackets, 12, 14)]
    [InlineData("level in ( and passed = true", FilterMistakeKind.StillToCome, 0, 10)]
    [InlineData("(and)", FilterMistakeKind.StillToCome, 1, 4)]
    [InlineData("mkae = 5", FilterMistakeKind.NoSuchField, 0, 4)]
    [InlineData("Remix", FilterMistakeKind.NoFieldBeforeIt, 0, 5)]
    [InlineData("180", FilterMistakeKind.NoFieldBeforeIt, 0, 3)]
    [InlineData("songType = 'Remixx'", FilterMistakeKind.NoSuchValue, 11, 19)]
    [InlineData("version = '1.04.0'", FilterMistakeKind.NoSuchValue, 10, 18)]
    [InlineData("level = S30", FilterMistakeKind.LevelOutOfRange, 8, 11)]
    [InlineData("level = CoOp6", FilterMistakeKind.LevelOutOfRange, 8, 13)]
    [InlineData("20", FilterMistakeKind.WhichSide, 0, 2)]
    [InlineData("level 20", FilterMistakeKind.WhichSign, 0, 8)]
    [InlineData("bpm = 180,200", FilterMistakeKind.OneNumberOrTwo, 6, 13)]
    [InlineData("level = S20 passed = true", FilterMistakeKind.AndOrOr, 12, 25)]
    [InlineData("level = S20 and or passed = true", FilterMistakeKind.AndOrOr, 12, 18)]
    [InlineData("songType >= 'Remix'", FilterMistakeKind.SignDoesNotFit, 9, 11)]
    [InlineData("bpm contains '18'", FilterMistakeKind.SignDoesNotFit, 4, 12)]
    [InlineData("bpm contains 'or", FilterMistakeKind.SignDoesNotFit, 4, 12)]
    [InlineData("level contains 'and'", FilterMistakeKind.SignDoesNotFit, 6, 14)]
    [InlineData("bpm contains ')'", FilterMistakeKind.SignDoesNotFit, 4, 12)]
    [InlineData("passed > ' and level = S20", FilterMistakeKind.SignDoesNotFit, 7, 8)]
    [InlineData("level >= S", FilterMistakeKind.WholeSide, 0, 10)]
    [InlineData("type = 'D'", FilterMistakeKind.WholeSide, 7, 10)]
    [InlineData("level between S20-D22", FilterMistakeKind.TwoSides, 14, 21)]
    [InlineData("level between 20-CoOp3", FilterMistakeKind.TwoSides, 14, 22)]
    [InlineData("passed = none", FilterMistakeKind.TrueOrFalse, 9, 13)]
    [InlineData("level = none", FilterMistakeKind.EveryChartHasOne, 8, 12)]
    [InlineData("debutMix = none", FilterMistakeKind.EveryChartHasOne, 11, 15)]
    [InlineData("debutMix = 'Exceed 3'", FilterMistakeKind.NoSuchValue, 11, 21)]
    [InlineData("crazy 9", FilterMistakeKind.NoFieldBeforeIt, 0, 7)]
    [InlineData("level = easy", FilterMistakeKind.NotALevel, 8, 12)]
    [InlineData("level = Nightmare9", FilterMistakeKind.NotALevel, 8, 18)]
    [InlineData("passDifficulty > none", FilterMistakeKind.NoneHasNoOrder, 0, 21)]
    [InlineData("nps = 12.55", FilterMistakeKind.TooManyDecimals, 6, 11)]
    [InlineData("noteCount = 800.5", FilterMistakeKind.TooManyDecimals, 12, 17)]
    [InlineData("bpm = 180.123", FilterMistakeKind.TooManyDecimals, 6, 13)]
    [InlineData("bpm = fast", FilterMistakeKind.NotANumber, 6, 10)]
    [InlineData("duration >= 2", FilterMistakeKind.NotALength, 12, 13)]
    [InlineData("level = S20)", FilterMistakeKind.NothingToClose, 11, 12)]
    [InlineData("level = S20 order by bpm", FilterMistakeKind.CannotBeUsedYet, 12, 24)]
    public void WhatCantBeReadIsRefusedWhereItGoesWrong(string written, FilterMistakeKind kind, int from, int to)
    {
        var read = Phoenix2.Read(written);

        Assert.Equal(new FilterMistake(kind, from, to), read.Mistakes[0]);
    }

    [Fact]
    [Trait("Verifies", "PQL-011")]
    public void TheFirstMistakeInTheTextComesFirst()
    {
        var mistakes = Phoenix2.Read("level = S20 and mkae = 5 and bpm = fast").Mistakes;

        Assert.Equal([FilterMistakeKind.NoSuchField, FilterMistakeKind.NotANumber], mistakes.Select(m => m.Kind));
        Assert.Equal([16, 35], mistakes.Select(m => m.From));
    }

    [Fact]
    [Trait("Verifies", "PQL-011")]
    public void ALongFilterIsReadUpToItsLimits()
    {
        var hundred = string.Join(" or ", Enumerable.Repeat("bpm=1", 100));
        var tenBrackets = $"{new string('(', 10)}level = S20{new string(')', 10)}";

        Assert.Empty(Phoenix2.Read(hundred).Mistakes);
        Assert.Empty(Phoenix2.Read(tenBrackets).Mistakes);
        Assert.Empty(Phoenix2.Read($"song = '{new string('a', 991)}'").Mistakes);
    }

    [Fact]
    [Trait("Verifies", "PQL-011")]
    public void TooLongAFilterIsRefusedAsAWhole()
    {
        AssertTooLong($"song = '{new string('a', 992)}'");
        AssertTooLong(string.Join(" or ", Enumerable.Repeat("bpm=1", 101)));
        AssertTooLong($"{new string('(', 11)}level = S20{new string(')', 11)}");
        AssertTooLong(string.Join(" and ", Enumerable.Repeat("passed = true or debut = true", 7)));
    }

    [Theory]
    [Trait("Verifies", "PQL-011")]
    [InlineData("(")]
    [InlineData("not ")]
    [InlineData("with ")]
    [InlineData("and ")]
    [InlineData("@")]
    [InlineData("not (")]
    [InlineData("level in (")]
    public void TheDeepestTextIsAnsweredOnASmallStack(string again)
    {
        var text = string.Concat(Enumerable.Repeat(again, PqlReader.MostLetters / again.Length));
        PqlReading? read = null;
        var thread = new Thread(() => read = Phoenix2.Read(text), 256 * 1024);

        thread.Start();
        thread.Join();

        Assert.NotNull(read);
    }

    [Fact]
    [Trait("Verifies", "PQL-012")]
    public void OnlyAMixFromBeforeExceedReadsALevelsNameWithoutItsField()
    {
        var prex3 = new AMixToFilter(MixEnum.Prex3).With("Bee S9", chart => chart.WithSlot(LegacySlot.Crazy));

        Assert.Equal("level = Crazy9", prex3.Read("crazy 9").Kept);
        Assert.Equal("level between Hard6-Hard8", prex3.Read("hard 6-8").Kept);
        Assert.Equal(FilterMistakeKind.NoFieldBeforeIt, prex3.Read("easy 9").Mistakes[0].Kind);
        Assert.Equal(FilterMistakeKind.NoFieldBeforeIt, Phoenix2.Read("hard 20").Mistakes[0].Kind);
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-011")]
    public void AFilterAboutThePlayerIsRefusedWithNobodySignedIn()
    {
        Assert.Equal(new FilterMistake(FilterMistakeKind.AsksAboutAPlayer, 16, 30),
            Phoenix2.Read("level = S20 and passed = false", isSignedIn: false).Mistakes[0]);
        foreach (var filter in new[]
                 {
                     "passed = false", "played = true", "grade >= 'AA'", "score > 900000 < 990000", "plate = 'PG'",
                     "savedIn = 'To Do'", "countsIn = 'PUMBILITY'", "recordedDays <= 30", "not passed", "no grade = 'S'"
                 })
        {
            Assert.Empty(Phoenix2.Read(filter).Mistakes);
            Assert.Equal(FilterMistakeKind.AsksAboutAPlayer, Phoenix2.Read(filter, false).Mistakes[0].Kind);
        }

        Assert.Empty(Phoenix2.Read("level = S20 and debut = true", isSignedIn: false).Mistakes);
    }

    [Theory]
    [Trait("Verifies", "PQL-006")]
    [InlineData("song = ‘Miss S’ story’")]
    [InlineData("song = 'Miss S' story'")]
    [InlineData("song = \"Miss S' story\"")]
    [InlineData("song = ＇Miss S' story＇")]
    public void AnApostropheIsReadWithoutBeingWrittenTwice(string written)
    {
        Assert.Equal("song = 'Miss S'' story'", Kept(written));
    }

    [Theory]
    [Trait("Verifies", "PQL-001")]
    [InlineData("tr-TR")]
    [InlineData("fr-FR")]
    public void AFilterReadsTheSameInEveryLanguage(string culture)
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            Assert.Equal("LEVEL IN (S20, D21) AND SCORINGLEVEL >= 21.5 AND SKILL = 'Drills'",
                Kept("LEVEL IN (S20 D21) AND SCORINGLEVEL AT LEAST 21.5 AND SKILL = DRILLS"));
            Assert.Equal("bpm between 90.5-1234.5", Kept("bpm = 1.2345k-90.5"));
            Assert.Equal("songType = 'Remix' AND level = D20", Kept("SONG TYPE IS REMIX AND DOUBLE 20"));
            Assert.Equal(["Phalanx \"RS2018 edit\" S16"], Phoenix2.Find("song contains 'EDIT' and scoringLevel <> 21.5"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Theory]
    [Trait("Verifies", "PQL-013")]
    [InlineData("1.02.0", "1.02.0")]
    [InlineData("1.02", "1.02.0")]
    [InlineData("v1.02.0", "1.02.0")]
    [InlineData("v1.02", "1.02.0")]
    [InlineData("1.03.0", "1.03.0")]
    [InlineData("v1.03.0", "v1.03.0")]
    [InlineData("1.03", "1.03.0")]
    [InlineData("v1.03", "v1.03.0")]
    [InlineData("release", "Release")]
    [InlineData("0.4", null)]
    [InlineData("2.08.0", null)]
    [InlineData("1.020", null)]
    public void AVersionsOwnNameComesBeforeAnyOtherSpelling(string said, string? version)
    {
        var words = new PqlValues(["Release", "0.4.1", "0.4.2", "1.02.0", "v1.03.0", "1.03.0"], areVersions: true);

        Assert.Equal(version, words.Find(said));
    }

    private static void AssertTooLong(string filter)
    {
        Assert.Equal([new FilterMistake(FilterMistakeKind.TooLong, 0, filter.Length)],
            Phoenix2.Read(filter).Mistakes);
    }

    private static string Kept(string written)
    {
        var read = Phoenix2.Read(written);
        Assert.Empty(read.Mistakes);
        return read.Kept;
    }
}
