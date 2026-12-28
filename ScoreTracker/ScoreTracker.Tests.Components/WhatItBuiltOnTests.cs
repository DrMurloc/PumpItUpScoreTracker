using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class WhatItBuiltOnTests : BuiltOnTestBase
{
    private const ChartType S = ChartType.Single;
    private const ChartType D = ChartType.Double;

    private static Play Again(Chart chart) => new(chart.Id, ScoreEventClassification.Played);

    private Play[] Something() => [Again(Nights.Charts[0])];

    private void SomebodyWhoPlaysBoth() => Nights.Night(At(8, 1), [.. Nights.New(S, 20, 5), .. Nights.New(D, 20, 5)]);

    private static string[] Titles(IEnumerable<string> cards) => cards.Select(card => card.Split(" | ")[0]).ToArray();

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void ASessionThatMovedNothingHasNoCards()
    {
        SomebodyWhoPlaysBoth();
        var known = Nights.Charts[0];
        var night = Nights.Night(At(8, 9), Again(known), Again(known), Again(known));
        Nights.Moved(night, MilestoneKind.SinglesCompetitiveGain, 20.1, 20.4);
        Nights.Moved(night, MilestoneKind.OfficialPumbilityRank, 900, 880, "PUMBILITY");

        Assert.Empty(Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void ARunStoppedOnPurposeIsNoFail()
    {
        var chart = Chart(S, 21, "Altale");
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5), Fail(chart).Told(row => row with { IsStageBroken = true, IsNonLifebarBreak = true }));
        Nights.Night(At(8, 9), New(chart));

        Assert.DoesNotContain(Read().Cards, card => card is BuiltAfterAFail);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void OnlyWhatWasFirstTriedInAnEarlierSessionIsPassedAfterAFailOrStillOpen()
    {
        var (passed, open, begun) = (Chart(S, 21, "Altale"), Chart(S, 22, "Odin"), Chart(S, 23, "Kasou Shinja"));
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5), Fail(open));
        Nights.Night(At(8, 9), Fail(passed), New(passed), Fail(open), Fail(open), Fail(begun), Fail(begun), Fail(begun));

        Assert.Equal([typeof(BuiltFirst), typeof(BuiltStillOpen)], Read().Cards.Select(card => card.GetType()));
        Assert.Equal("Odin | S22, still open | 3 tries since 5 Aug", Cards()[^1]);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    [Trait("Verifies", "BUILTON-007")]
    public void AChartWasPassedOnTheTryThatFirstClearedItAndNotOnTheBestOfTheSameImport()
    {
        var chart = Chart(S, 15, "Altale");
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5), Fail(chart));
        var night = At(8, 6);
        Nights.Night(night, Fail(chart).On(night, night), Again(chart).Scoring(931_000).On(night, At(8, 7)), Again(chart).Scoring(928_000).On(night, At(8, 9)), New(chart).Scoring(964_000).On(night, At(8, 13)));

        Assert.Equal(["LARGE Altale | S15, passed on the 3rd try | 2 days after the first try"], Cards());
        Assert.Equal("Altale S15 passed 2 days after the first try.", Sentence());
        Assert.Equal("Altale S15, try 3", News());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void AWholeLevelReachedBeforeIsNoCardWhenItIsReachedAgain()
    {
        SomebodyWhoPlaysBoth();
        foreach (var (day, from, to) in new[] { (5, 21.4, 22.63), (7, 22.63, 21.29), (9, 21.29, 22.18) }) Nights.Moved(Nights.Night(At(8, day), Something()), MilestoneKind.DoublesCompetitiveGain, from, to);

        Assert.Equal(["LARGE Doubles level Past 22 | Past 22 for the first time on Phoenix 2 | 22.63 +1.23"], Cards(1));
        Assert.Empty(Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-015")]
    public void OnRiseAWholeLevelOfHalfDoublesIsCalledThat()
    {
        Nights = new SkylineNights(MixEnum.Rise);
        Nights.Night(At(8, 1), [.. Nights.New(S, 20, 5), .. Nights.New(ChartType.HalfDouble, 20, 5)]);
        Nights.Moved(Nights.Night(At(8, 5), new Play(Nights.Charts[0].Id, ScoreEventClassification.Played)), MilestoneKind.DoublesCompetitiveGain, 21.4, 22.6);

        Assert.Equal(["LARGE Half-Doubles level Past 22 | Past 22 for the first time on Rise | 22.60 +1.20"], Cards());
        Assert.Equal("The Half-Doubles level is past 22.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    [Trait("Verifies", "BUILTON-011")]
    public void ANewPassOnAGhostChartMovesNothingAndIsNotToldAsPlayedOnceMore()
    {
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5), New(Nights.Ghost(ChartType.HalfDouble, 21, "Conflict")));

        Assert.Empty(Cards());
        Assert.Null(Sentence());
        Assert.Null(News());

        Nights.Night(At(8, 6), Fail(Nights.Ghost(ChartType.HalfDouble, 23, "Conflict")));
        Assert.Equal("A first try on Conflict HD23, to the end.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void ADayThatEndsInAFullStopEndsItsSentenceToo()
    {
        SomebodyWhoPlaysBoth();
        Completed(Nights.Night(At(10, 2), Something()), "[D] ADVANCED LV.9");
        var night = Nights.Night(At(10, 9), Something());
        Doubles(night, 17_410, 17_720);
        Completed(night, "[D] ADVANCED LV.10");

        Assert.Equal("[D] ADVANCED LV.10 Completed | 1 session added to it since 2 oct. Next, EXPERT LV.1: 7%, 280 to go | 7 days after LV.9", In("fr-FR", () => Cards())[0].Replace("LARGE ", ""));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void AFolderThatHoldsNoNewPassOfTheSessionHasNoCard()
    {
        Nights.Night(At(8, 1), [.. Nights.New(S, 26, 2), .. Nights.New(D, 20, 5)]);
        Folders(Nights.Night(At(8, 9), Something()), "S26|100|S|90|");

        Assert.Empty(Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void APumbilityLevelIsACardUnlessItsTitleIs()
    {
        SomebodyWhoPlaysBoth();
        Pumbility(Nights.Night(At(8, 5), Something()), 17_100, 17_210);
        var night = Nights.Night(At(8, 9), Something());
        Pumbility(night, 17_210, 17_390);
        Pumbility(night, 17_390, 17_440.6);

        Assert.Equal(["LARGE DIAMOND LV.3 Level up | PUMBILITY is 17,441, 159 to LV.4 | 4 days after LV.2"], Cards());
        Assert.Equal("DIAMOND LV.3, 4 days after LV.2.", Sentence());

        Completed(night, "[P.B] DIAMOND");
        Assert.DoesNotContain(Read().Cards, card => card is BuiltPumbilityLevel);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-007")]
    public void AFirstOfALevelThatIsOlderThanTheFirstOfTheLevelBelowCountsNoDays()
    {
        Nights.Night(At(9, 1), New(Chart(D, 16, "Known")));
        var night = At(12, 28);
        Nights.Night(night, New(Chart(D, 20, "Never reached")).On(night, At(1, 5)));

        Assert.Equal(["LARGE The first Double 20 New hardest | Never reached"], Cards());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-002")]
    [InlineData(false, 950, "The first Double 21 New hardest")]
    [InlineData(true, 890, "The first Double 21 On Phoenix 2")]
    public void TheFirstOfALevelWeighsLessWhereItWasPassedElsewhere(bool isPassedElsewhere, double weighs, string title)
    {
        SomebodyWhoPlaysBoth();
        var play = New(Chart(D, 21, "Odin"));
        Nights.Night(At(8, 5), isPassedElsewhere ? play.PassedElsewhere() : play);

        Assert.Equal((weighs, $"LARGE {title}"), (Read().Cards[0].Weight, Titles(Cards())[0]));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-002")]
    public void WhereNoCardHasAPastTheHeaviestStandsFirstInTheSizeOfTheOthers()
    {
        SomebodyWhoPlaysBoth();
        var night = Nights.Night(At(8, 9), Something());
        Completed(night, "SCROOGE");
        Folders(night, "S20|40|AAA||AA");

        Assert.Equal(["SCROOGE Completed", "S20 held at AAA"], Titles(Cards()));
        Assert.DoesNotContain(Read().Cards, card => card.HasPast);
    }

    [Theory]
    [Trait("Verifies", "BUILTON-003")]
    [InlineData(3, 3, null)]
    [InlineData(4, 4, null)]
    [InlineData(13, 3, "10 more passed after a fail")]
    public void ThreePassedAfterAFailStandAloneAndTheRestShareOneUnlessItIsOne(int many, int alone, string? rest)
    {
        SomebodyWhoPlaysBoth();
        var charts = Enumerable.Range(0, many).Select(at => Chart(S, 15, $"Song {at}")).ToArray();
        Nights.Night(At(8, 5), charts.Select(Fail).ToArray());
        Nights.Night(At(8, 9), charts.Select(New).ToArray());

        Assert.Equal((alone, rest), (Read().Cards.Count(card => card is BuiltAfterAFail), Titles(Cards()).ElementAtOrDefault(alone)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-003")]
    public void TwoOfTheFirstOnesStandAndNobodyCountsTheOthers()
    {
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5), [.. Nights.New(D, 15), .. Nights.New(D, 16), .. Nights.New(D, 17)]);
        var seconds = new[] { Chart(D, 15, "A"), Chart(D, 16, "B"), Chart(D, 17, "C") };
        Nights.Night(At(8, 9), seconds.Select(New).ToArray());
        foreach (var chart in seconds) Debut(chart, 2);

        Assert.Equal(["LARGE The 2nd Double 17", "The 2nd Double 16"], Titles(Cards()));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-003")]
    public void TitlesThatStandOnNoLadderShareOneCardTheRarestFirst()
    {
        SomebodyWhoPlaysBoth();
        var night = Nights.Night(At(8, 9), Something());
        Completed(night, "SUNNY FOLLOWER", "[CO-OP] LV.6", "[TWIST S] LV.3");
        (Nights.TitleHolders["SUNNY FOLLOWER"], Nights.TitleHolders["[CO-OP] LV.6"], Nights.TitleHolders["[TWIST S] LV.3"]) = (40, 26, 76);

        Assert.Equal(["3 titles Completed | The rarest one is held by 26 players here"], Cards());
        Assert.Equal(["[CO-OP] LV.6", "SUNNY FOLLOWER", "[TWIST S] LV.3"], Assert.IsType<BuiltOtherTitles>(Read().Cards[0]).RarestFirst.Select(title => title.Title.ToString()));
        Assert.Equal("[CO-OP] LV.6 is complete, and 2 more titles.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-003")]
    public void TheCardOfTheScoresNamesTheOneThatGainedTheMostAndAChartPastPhoenixCountsOnce()
    {
        var (little, much) = (Chart(S, 18, "Little"), Chart(S, 17, "Much"));
        Nights.Night(At(8, 1), [New(little).Scoring(950_000), New(much).Scoring(930_000), .. Nights.New(S, 20, 5), .. Nights.New(D, 20, 5)]);
        Nights.Night(At(8, 9), Better(little).Scoring(952_000, 950_000), Again(much).Scoring(955_000), Better(much).Scoring(960_000, 930_000), New(Chart(S, 21, "Hardest")));
        PhoenixBests[much.Id] = 940_000;

        Assert.Equal(["LARGE The first Single 21 New hardest", "1 score past the Phoenix best", "2 better scores"], Titles(Cards()));
        Assert.Equal("The first Single 21 on Phoenix 2, Hardest. Much S17 is 20,000 past the Phoenix best.", Sentence());
        Assert.Equal([30_000, 2_000], Read().Cards.OfType<BuiltBetterScores>().Single().BiggestFirst.Select(play => play.By));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-004")]
    public void ANewPassThatMovedNothingElseShowsItsFoldersWayUp()
    {
        Nights.Night(At(8, 1), [.. Nights.New(S, 20, 20), .. Nights.New(D, 21, 5)]);
        Nights.Night(At(8, 4), [.. Nights.New(S, 20, 8)]);
        Nights.Night(At(8, 9), New(Chart(S, 20, "Nade Nade")));
        Nights.Fill(S, 20, 131);

        Assert.Equal(["LARGE 1 more Single 20 | On top of 28. The first was on 1 Aug | 29 of 131 passed"], Cards());
        Assert.Equal([(0, 20), (20, 28), (28, 29)], Assert.IsType<BuiltFolder>(Read().Cards[0]).Steps.Select(step => (step.Before, step.After)));
        Assert.Equal("The 29th Single 20 on Phoenix 2, Nade Nade.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-004")]
    public void ABetterScoreIsToldFromTheFirstPassToTheBestOfTheSession()
    {
        var chart = Chart(S, 18, "Nade Nade");
        Nights.Night(At(8, 1), [New(chart).Scoring(963_610), .. Nights.New(S, 20, 5)]);
        Nights.Night(At(8, 9), Again(chart).Scoring(964_500), Better(chart).Scoring(971_000, 963_610));

        Assert.Equal(["LARGE Nade Nade | S18, first passed with 963,610, better 2 times since. 4,000 to S+ | +7,390 now 971,000"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void ARungThatWasNeverRecordedCountsFromTheSessionThatReachedIt()
    {
        SomebodyWhoPlaysBoth();
        Doubles(Nights.Night(At(8, 2), Something()), 17_000, 17_150);
        Doubles(Nights.Night(At(8, 5), Something()), 17_150, 17_300);
        var night = Nights.Night(At(8, 9), Something());
        Doubles(night, 17_300, 17_400);
        Completed(night, "[D] ADVANCED LV.9");

        Assert.Equal(["LARGE [D] ADVANCED LV.9 Completed | 3 sessions added to it since 2 Aug. Next, ADVANCED LV.10: 300 to go | 7 days after LV.8"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void WhereNobodySawTheRungBelowBeingReachedNothingIsSaidOfIt()
    {
        SomebodyWhoPlaysBoth();
        var night = Nights.Night(At(8, 9), Something());
        Doubles(night, 17_390, 17_402);
        Completed(night, "[D] ADVANCED LV.9");

        Assert.Equal(["LARGE [D] ADVANCED LV.9 Completed | Next, ADVANCED LV.10: 1%, 298 to go"], Cards());
        Assert.Equal("[D] ADVANCED LV.9 is complete.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void TheLastRungOfALadderHasNothingAhead()
    {
        SomebodyWhoPlaysBoth();
        Completed(Nights.Night(At(8, 2), Something()), "[S] EXPERT LV.10");
        var night = Nights.Night(At(8, 9), Something());
        Singles(night, 18_950, 19_020);
        Completed(night, "SINGLE MASTER");

        Assert.Equal(["LARGE SINGLE MASTER Completed | 1 session added to it since 2 Aug. Singles PUMBILITY is 19,020 | 7 days after LV.10"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    [Trait("Verifies", "BUILTON-006")]
    public void OnPhoenixTheTitlesOfOneLevelAreALadderAndTheirStepsAreInTheirMilestones()
    {
        var phoenix = new SkylineNights(MixEnum.Phoenix);
        phoenix.Night(At(7, 1), [.. phoenix.New(D, 20, 5), .. phoenix.New(S, 20, 5)]);
        var (older, newer) = (phoenix.Night(At(7, 5), phoenix.New(D, 20)), phoenix.Night(At(7, 9), phoenix.New(D, 20)));
        phoenix.Moved(older, MilestoneKind.TitleCompleted, null, null, title: "Advanced Lv. 7");
        phoenix.Moved(older, MilestoneKind.TitleProgress, 0, .1, "22|21000|35000", "Advanced Lv. 8");
        phoenix.Moved(newer, MilestoneKind.TitleProgress, .1, .5, "22|26250|35000", "Advanced Lv. 8");
        phoenix.Moved(newer, MilestoneKind.TitleProgress, .2, .25, "23|10000|40000", "Expert Lv. 1");

        var skyline = phoenix.Skyline;
        var cards = new WhatItBuiltOn(skyline, skyline.Latest!, SessionPlays.Of(skyline, skyline.Latest!, [], PhoenixBests)).Cards.OfType<BuiltTitleInTheMaking>().ToArray();

        Assert.Equal([("Advanced Lv. 8", 19_250d, 26_250d), ("Expert Lv. 1", 8_000, 10_000)], cards.Select(card => (card.Rung.Title.ToString(), card.Move.From!.Value, card.Move.To)));
        Assert.Equal([(5, 9), (9, 9)], cards.Select(card => (card.Steps[0].Session.Evenings[0].FirstDay.Day, card.Steps[^1].Session.Evenings[0].FirstDay.Day)));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void OnPhoenixATitleSaysItsDaysAndCountsNoSessions()
    {
        Nights = new SkylineNights(MixEnum.Phoenix);
        SomebodyWhoPlaysBoth();
        Completed(Nights.Night(At(7, 12), Something()), "Advanced Lv. 7");
        Nights.Moved(Nights.Night(At(7, 15), Something()), MilestoneKind.TitleProgress, 0, .4, "22|24500|35000", "Advanced Lv. 8");
        Nights.Night(At(7, 20), Something());
        Completed(Nights.Night(At(7, 28), Something()), "Advanced Lv. 8");

        Assert.Equal(["LARGE Advanced Lv. 8 Completed | 16 days after Lv. 7"], Cards());
        Assert.Equal("Advanced Lv. 8 is complete, 16 days after Lv. 7.", Sentence());

        Nights.Moved(Nights.History.Sessions[^1].Group.SessionId!.Value, MilestoneKind.TitleProgress, 0, .2, "22|38500|52500", "Advanced Lv. 9");
        Assert.Equal(["LARGE Advanced Lv. 8 Completed | Next, Advanced Lv. 9: 20%, 14,000 to go | 16 days after Lv. 7"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-006")]
    public void OnPhoenixATitleInTheMakingBeginsWhereItsOwnSessionDid()
    {
        Nights = new SkylineNights(MixEnum.Phoenix);
        SomebodyWhoPlaysBoth();
        Completed(Nights.Night(At(7, 28), Something()), "Advanced Lv. 8");
        Nights.Night(At(8, 2), Something());
        Nights.Moved(Nights.Night(At(8, 9), Something()), MilestoneKind.TitleProgress, .14, .2, "22|38500|52500", "Advanced Lv. 9");

        Assert.Equal(["LARGE Advanced Lv. 9 | 14,000 to go | 20% from 14%"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-005")]
    public void ATitleThatIsAloneOnItsLevelStandsWithTheOtherTitles()
    {
        var phoenix = new SkylineNights(MixEnum.Phoenix);
        var night = phoenix.Night(At(7, 1), phoenix.New(D, 20, 5));
        foreach (var title in new[] { "Intermediate Lv. 4", "Intermediate Lv. 5", "Advanced Lv. 1", "Advanced Lv. 2", "SCROOGE" }) phoenix.Moved(night, MilestoneKind.TitleCompleted, null, null, title: title);

        var skyline = phoenix.Skyline;
        var cards = new WhatItBuiltOn(skyline, skyline.Latest!, SessionPlays.Of(skyline, skyline.Latest!, [], PhoenixBests)).Cards;

        Assert.Equal(["Advanced Lv. 1", "Advanced Lv. 2"], Assert.Single(cards.OfType<BuiltTitle>()).InOneGo.Select(rung => rung.Title.ToString()));
        Assert.Equal(3, Assert.Single(cards.OfType<BuiltOtherTitles>()).RarestFirst.Count);
    }

    [Theory]
    [Trait("Verifies", "BUILTON-006")]
    [InlineData(14_820.31, 14_820.74, null)]
    [InlineData(14_820.31, 14_821.4, "LARGE [S] ADVANCED LV.1 | Singles PUMBILITY is 14,821, +1.0. 179 to go | 82.1% from 82.0%")]
    [InlineData(14_820.31, 14_920.31, "LARGE [S] ADVANCED LV.1 | Singles PUMBILITY is 14,920, +100. 80 to go | 92% from 82%")]
    public void ALadderThatMovedByAHairHasNoCard(double from, double to, string? card)
    {
        SomebodyWhoPlaysBoth();
        Singles(Nights.Night(At(8, 5), Something()), 14_700, from);
        Singles(Nights.Night(At(8, 9), Something()), from, to);

        Assert.Equal(card, Cards().SingleOrDefault());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-006")]
    public void ATypeWithoutAStreetHasNoLadderAndNeitherHasPumbility()
    {
        Nights.Night(At(8, 1), [.. Nights.New(D, 20, 137), .. Nights.New(S, 12)]);
        var night = Nights.Night(At(8, 9), Something());
        Singles(night, 200, 540);
        Pumbility(night, 17_010, 17_090);
        Nights.Moved(night, MilestoneKind.SinglesCompetitiveGain, 12.8, 13.4);

        Assert.Empty(Cards());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-007")]
    [InlineData(20, 0, 23, 0, "Same day as the first try", "Altale S15 passed the same day as the first try.")]
    [InlineData(23, 40, 24, 20, "Next day after the first try", "Altale S15 passed the day after the first try.")]
    [InlineData(20, 0, 44, 0, "1 day after the first try", "Altale S15 passed 1 day after the first try.")]
    [InlineData(20, 0, 67, 59, "1 day after the first try", "Altale S15 passed 1 day after the first try.")]
    public void AChartsDaysAreWholeDaysFromPlayToPlay(int tried, int triedMinute, int passed, int passedMinute, string value, string sentence)
    {
        var chart = Chart(S, 15, "Altale");
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5, 0).AddMinutes(tried * 60 + triedMinute), Fail(chart));
        Nights.Night(At(8, 5, 0).AddMinutes(passed * 60 + passedMinute), New(chart));

        Assert.Equal([$"LARGE Altale | S15, passed on the 2nd try | {value}"], Cards());
        Assert.Equal(sentence, Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-007")]
    public void ATitlesDaysGoFromTheLastEveningOfOneSessionToTheLastOfTheOther()
    {
        SomebodyWhoPlaysBoth();
        var chart = Nights.Charts[0];
        var (first, second) = (At(8, 5, 23, 30), At(8, 20));
        var before = Nights.Night(first, Again(chart).On(first, first), Again(chart).On(first, At(8, 7, 23, 30)), Again(chart).On(first, At(8, 8, 1)));
        Completed(before, "[D] ADVANCED LV.8");
        Doubles(before, 17_050, 17_110);
        var night = Nights.Night(second, Again(chart).On(second, second), Again(chart).On(second, At(8, 21, 20)));
        Completed(night, "[D] ADVANCED LV.9");
        Doubles(night, 17_390, 17_402);

        Assert.EndsWith("2 sessions added to it since 7 Aug. Next, ADVANCED LV.10: 1%, 298 to go | 14 days after LV.8", Cards().Single());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-008")]
    public void AFolderIsToldByItsSizeToday()
    {
        Nights.Night(At(8, 1), [.. Nights.New(D, 20, 49), .. Nights.New(D, 21, 9)]);
        Folders(Nights.Night(At(8, 9), Nights.New(D, 20, 8)), "D20|20|AA|0|", "D20|40|AA+|20|");
        Nights.Fill(D, 20, 142);

        Assert.Equal(["LARGE D20 is 40% passed | 8 more on top of 49. The first was on 1 Aug | 57 of 142 passed"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-008")]
    public void AGradesPastBeginsWhereItsFolderReachedItsPart()
    {
        SomebodyWhoPlaysBoth();
        Folders(Nights.Night(At(8, 3), Something()), "S20|20|S||AAA+");
        Folders(Nights.Night(At(8, 5), Something()), "S20|40|AA|20|");
        Folders(Nights.Night(At(8, 7), Something()), "S20|40|AA+||AA");
        Folders(Nights.Night(At(8, 9), Something()), "S20|40|AAA||AA+");

        Assert.Equal(["AA", "AA+", "AAA"], Assert.Single(Assert.IsType<BuiltGrades>(Read().Cards[0]).Folders).Path.Select(step => step.Grade.GetName()));
        Assert.Equal(["S20 held at AAA | AAA or better across 40% of the folder | 5 of 5 passed"], Cards());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-008")]
    public void AWholeFolderHasItsLamp()
    {
        Nights.Night(At(8, 1), Nights.New(D, 20, 9));
        Folders(Nights.Night(At(8, 9), Nights.New(D, 20)), "D20|100|AA|80|");

        Assert.Equal(["LARGE Every Double 20 passed Folder Lamp | 1 more on top of 9. The first was on 1 Aug | 10 of 10 passed"], Cards());
        Assert.Equal("Every Double 20 is passed.", Sentence());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-009")]
    [InlineData(9, "The most of any session so far.")]
    [InlineData(8, "No session so far has more.")]
    [InlineData(7, "The 2nd most of any session so far.")]
    [InlineData(6, null)]
    [InlineData(5, "The 3rd most of any session so far.")]
    [InlineData(1, null)]
    public void TheSentenceBeginsWithHowTheNewPassesCompare(int passes, string? says)
    {
        foreach (var (many, at) in new[] { 8, 6, 2, 2 }.Select((many, at) => (many, at))) Nights.Night(At(8, 1 + at), Nights.New(S, 20, many));
        Nights.Night(At(8, 9), Nights.New(S, 20, passes));

        Assert.Equal(says, Sentence() is var sentence && sentence.Contains("session") ? sentence[..(sentence.IndexOf('.') + 1)] : null);

        Assert.StartsWith("The ", Sentence(3), StringComparison.Ordinal);
        Assert.DoesNotContain("session", Sentence(3), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-009")]
    public void SeveralTitlesAreOneSentenceAndAChartIsNamedOnce()
    {
        var chart = Chart(D, 21, "Odin");
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 5), Fail(chart));
        var night = Nights.Night(At(8, 9), New(chart));
        Completed(night, "[D] INTERMEDIATE LV.1", "[D] INTERMEDIATE LV.2", "SCROOGE");
        Doubles(night, 0, 6_100);

        Assert.Equal(["LARGE The first Double 21 New hardest", "[D] INTERMEDIATE LV.2 Completed", "SCROOGE Completed", "Odin"], Titles(Cards()));
        Assert.Equal("The first Double 21 on Phoenix 2, Odin. [D] INTERMEDIATE LV.2 is complete.", Sentence());

        Completed(night, "[P.B] BRONZE", "[P.B] SILVER");
        Pumbility(night, 0, 12_600);
        Assert.Equal("5 titles, up to [P.B] SILVER. The first Double 21 on Phoenix 2, Odin.", Sentence());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-009")]
    [InlineData(41, 63, "Aragami D26 got 63% in, further than ever. It was 41%.", "Aragami D26, try 2")]
    [InlineData(41, 100, "Aragami D26 got to the end, further than ever. It was 41%.", "Aragami D26, try 2")]
    [InlineData(80, 63, "Try 2 on Aragami D26, 63% in.", "Aragami D26, try 2")]
    [InlineData(100, 100, "Try 2 on Aragami D26, to the end.", "Aragami D26, try 2")]
    [InlineData(80, 0, "Try 2 on Aragami D26.", "Aragami D26, try 2")]
    [InlineData(null, 63, "A first try on Aragami D26, 63% in.", "Aragami D26, first try")]
    [InlineData(null, 100, "A first try on Aragami D26, to the end.", "Aragami D26, first try")]
    [InlineData(null, 0, "A first try on Aragami D26.", "Aragami D26, first try")]
    public void ANightOfBreaksIsToldByHowFarItGot(int? before, int now, string says, string inShort)
    {
        var (aragami, easier) = (Chart(D, 26, "Aragami"), Chart(D, 25, "Easier"));
        SomebodyWhoPlaysBoth();
        if (before is { } far) Nights.Night(At(8, 5), Stopped(aragami, far));
        Nights.Night(At(8, 9), Sums(2, 3_210), Stopped(easier, 90), Stopped(aragami, now));

        Assert.Equal($"{says} 3,210 more arrows on the count.", Sentence());
        Assert.Equal(inShort, News());

        static Play Stopped(Chart chart, int percent) => percent == 100 ? Fail(chart) : Fail(chart).Told(row => row with { IsStageBroken = true, JudgedNotes = percent * 9 });
    }

    [Theory]
    [Trait("Verifies", "BUILTON-009")]
    [InlineData(960_000, true, "BEDLAM S22 once more.")]
    [InlineData(958_796, true, "BEDLAM S22 once more, 1,204 under your best.")]
    [InlineData(958_796, false, "BEDLAM S22 once more, 1,204 under the best.")]
    public void ANightThatOnlyPlayedAgainIsToldByTheHardest(int score, bool isYours, string says)
    {
        var bedlam = Chart(S, 22, "BEDLAM");
        Nights.Night(At(8, 1), [New(bedlam), .. Nights.New(S, 20, 5)]);
        Nights.Night(At(8, 9), Again(Nights.Charts[1]), Again(bedlam).Scoring(score));

        Assert.Equal(says, Sentence(isYours: isYours));
        Assert.Equal("BEDLAM S22 again", News());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-009")]
    public void AFolderBegunInAnotherSessionIsToldByItsHardestPass()
    {
        SomebodyWhoPlaysBoth();
        Nights.Night(At(8, 9), New(Chart(S, 4, "BEDLAM")));

        Assert.Equal(["The first Single 4 | BEDLAM | 1 of 1 passed"], Cards());
        Assert.Equal("The first Single 4 on Phoenix 2, BEDLAM.", Sentence());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-011")]
    public void ASessionsCardSaysItsTwoBiggestThingsAndWhatItAddedToPumbility()
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 21, "Odin");
        Nights.Night(At(8, 5), Fail(chart));
        var night = Nights.Night(At(8, 9), New(chart));
        Assert.Equal("The first Double 21, Odin D21, try 2", News());

        Pumbility(night, 17_010, 17_032.4);
        Assert.Equal("The first Double 21, PUMBILITY +22", News());

        Completed(night, "[P.B] DIAMOND");
        Assert.Equal("[P.B] DIAMOND, The first Double 21", News());
        Assert.Equal("Up to Double 20", News(0));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-011")]
    public void ATitleInTheMakingSaysHowFarItIsAndAQuietChartHowMuchItGained()
    {
        SomebodyWhoPlaysBoth();
        Singles(Nights.Night(At(8, 5), Something()), 14_500, 14_880);
        Assert.Equal("[S] ADVANCED LV.1 88%", News());

        var chart = Nights.Charts[0];
        Nights.Night(At(8, 9), Better(chart).Scoring(969_798, 960_000));
        Assert.Equal("A Song S20 +9,798", News());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-008")]
    public void TheFirstOnesOfAFolderGoAsTheSiteNumberedThemAndNoneIsLost()
    {
        SomebodyWhoPlaysBoth();
        var charts = new[] { "By the clock", "Second", "First", "Second again" }.Select(name => Chart(D, 19, name)).ToArray();
        Nights.Night(At(8, 9), charts.Select(New).ToArray());
        Debut(charts[2], 1);
        Debut(charts[1], 2);
        Debut(charts[3], 2);

        Assert.Equal(["First", "Second", "Second again", "By the clock"], Nights.Skyline.Folders[(ChartTypeCategory.Double, 19)].Passes.Select(pass => pass.Chart.Song.Name.ToString()));
        Assert.Contains("LARGE The 3rd Double 19 | The first was First, in this session | 4 of 4 passed", Cards());
    }
}
