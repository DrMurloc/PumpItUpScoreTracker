using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class PlayerSkylineTests
{
    private readonly SkylineNights _nights = new();

    private static string[] TowersOf(PlayerSkyline skyline) => skyline.Streets.Select(street => $"{street.Category}: {string.Join(' ', street.Towers.Select(Told))}").ToArray();

    private static string Told(Tower tower) => $"{(tower.Alone != null ? "" : tower.AreTheLowOnes ? "to " : "all ")}{tower.Category.GetShortHand()}{tower.Folders[^1].Level}={tower.Passes.Count()}";

    private static SkylineNumber? Number(PlayerSkyline skyline, NumberKind kind, int? at = null) =>
        skyline.NumbersAfter(at is { } older ? skyline.Sessions[older] : skyline.Latest!).SingleOrDefault(number => number.Kind == kind);

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void ATypeNeverPlayedHasNothing()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 15, 12), .. _nights.New(ChartType.Single, 16, 3)]);

        Assert.Equal(["Single: S15=12 S16=3"], TowersOf(_nights.Skyline));
    }

    [Theory]
    [Trait("Verifies", "SESSION-028")]
    [InlineData(9, "Single: S15=1", "Double: D20=9")]
    [InlineData(10, "Double: S15=1 D20=10")]
    public void ATypeHasAStreetFromATenthOfThePassesOn(int doubles, params string[] streets)
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 15), .. _nights.New(ChartType.Double, 20, doubles)]);

        Assert.Equal(streets, TowersOf(_nights.Skyline));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void AFewOfATypeShareOneTowerBesideTheOtherStreet()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 14), .. _nights.New(ChartType.Single, 16), .. _nights.New(ChartType.Double, 18, 40)]);
        Assert.Equal(["Double: all S16=2 D18=40"], TowersOf(_nights.Skyline));

        var singles = new SkylineNights();
        singles.Night(At(8, 23), [.. singles.New(ChartType.Double, 14), .. singles.New(ChartType.Double, 16), .. singles.New(ChartType.Single, 18, 40), .. singles.New(ChartType.CoOp, 2)]);
        Assert.Equal(["Single: S18=40 all D16=2 CoOp2=1"], TowersOf(singles.Skyline));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void TheHardestThirteenLevelsStandAloneAndTheOnesBelowShareATower()
    {
        _nights.Night(At(8, 23), Enumerable.Range(5, 20).SelectMany(level => _nights.New(ChartType.Single, level)).ToArray());

        Assert.Equal([$"Single: to S11=7 {string.Join(' ', Enumerable.Range(12, 13).Select(level => $"S{level}=1"))}"], TowersOf(_nights.Skyline));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void OneLowLevelIsATowerLikeAnyOther()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 4), .. _nights.New(ChartType.Single, 20)]);

        Assert.Equal(["Single: S4=1 S20=1"], TowersOf(_nights.Skyline));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void ALevelTriedAndNeverPassedStandsNoMoreThanTwoFromTheHardestPass()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Double, 20), .. new[] { 17, 18, 21, 22, 23 }.SelectMany(level => _nights.Broken(ChartType.Double, level))]);

        Assert.Equal(["Double: D18=0 D20=1 D21=0 D22=0"], TowersOf(_nights.Skyline));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void EveryCoOpSharesOneTowerAtTheEndOfTheLastStreet()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.CoOp, 2, 3), .. _nights.New(ChartType.CoOp, 4), .. _nights.New(ChartType.Single, 15), .. _nights.New(ChartType.Double, 15)]);
        Assert.Equal(["Single: S15=1", "Double: D15=1 all CoOp4=4"], TowersOf(_nights.Skyline));

        var alone = new SkylineNights();
        alone.Night(At(8, 23), alone.New(ChartType.CoOp, 2));
        Assert.Equal(["CoOp: CoOp2=1"], TowersOf(alone.Skyline));
    }

    [Fact]
    [Trait("Verifies", "SESSION-028")]
    public void AnOldMixPutsItsPerformanceChartsAndHalfDoublesIntoTheFolderOfTheirLevel()
    {
        var old = new SkylineNights(MixEnum.Prime2);
        old.BeforeSessions(At(3, 2), [.. old.New(ChartType.Single, 15), .. old.New(ChartType.SinglePerformance, 15), .. old.New(ChartType.Double, 18), .. old.New(ChartType.HalfDouble, 18)]);

        Assert.Equal(["Single: S15=2", "Double: D18=2"], TowersOf(old.Skyline));
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void AChartTheMixDoesNotCountHasNoLight()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 15), new Play(Guid.NewGuid(), ScoreTracker.ScoreLedger.Contracts.ScoreEventClassification.NewPass)]);

        Assert.Equal(["Single: S15=1"], TowersOf(_nights.Skyline));
        Assert.Equal(1, _nights.Skyline.Latest!.PassedSoFar);
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public void AGhostChartHasNoLightNoFolderAndNoPlaceInTheNightsPicture()
    {
        _nights.Night(At(8, 23), [.. _nights.New(ChartType.Single, 15), New(_nights.Ghost(ChartType.Single, 15)), New(_nights.Ghost(ChartType.HalfDouble, 21))]);

        var skyline = _nights.Skyline;

        Assert.Equal(["Single: S15=1"], TowersOf(skyline));
        Assert.Equal((1, 1), (skyline.SizeOf(Assert.Single(skyline.Folders.Values)), skyline.Latest!.PassedSoFar));
        Assert.Equal(1, Assert.Single(skyline.NightOf(skyline.Latest!)).New);
        Assert.Equal(3, skyline.Latest!.New);
    }

    [Fact]
    [Trait("Verifies", "SESSION-029")]
    public void ALightKnowsItsSessionItsTurnAndTheLaterSessionsThatMadeItBetter()
    {
        var (first, second, third) = (_nights.Chart(ChartType.Single, 15), _nights.Chart(ChartType.Double, 18), _nights.Chart(ChartType.Single, 15));
        _nights.BeforeSessions(At(7, 1), New(first));
        _nights.Night(At(8, 23), New(second), New(third), Better(third));
        _nights.Night(At(8, 25), Better(first), Better(second), Better(second));

        var skyline = _nights.Skyline;

        var lights = skyline.Streets.SelectMany(street => street.Towers).SelectMany(tower => tower.Passes).ToDictionary(pass => pass.Chart, pass => $"{pass.Session}.{pass.Turn} {string.Join(',', pass.Better)}");
        Assert.Equal(["0.0 2", "1.0 2", "1.1 "], new[] { first, second, third }.Select(chart => lights[chart]));
        Assert.Equal([1, 3, 3], skyline.Sessions.Select(session => session.PassedSoFar));
        Assert.Equal([null, 1, 2], skyline.Sessions.Select(session => session.Number));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void PumbilityIsWhatTheSessionLeftWithItsLevelAndEverySessionSinceTheGemBegan()
    {
        var sessions = Enumerable.Range(1, 5).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.PumbilityGain, 0, 16_900);
        _nights.Moved(sessions[1], MilestoneKind.PumbilityGain, 16_900, 17_010);
        _nights.Moved(sessions[3], MilestoneKind.PumbilityGain, 17_717.11, 17_730);
        _nights.Moved(sessions[3], MilestoneKind.PumbilityGain, 17_730, 17_739.63);

        var number = Number(_nights.Skyline, NumberKind.Pumbility, 3)!;
        Assert.Equal(17_739.63, number.Value);
        Assert.Equal(22.52, number.By, 6);
        Assert.Equal(4, number.Level!.Value.Level);
        Assert.Equal([(16_900, 17_010), (17_010, 17_010), (17_717.11, 17_739.63)], number.Steps.Select(step => (step.Before, step.After)));
        Assert.InRange(number.Low, 16_000, 17_000);

        Assert.Equal((17_739.63, 0), (Number(_nights.Skyline, NumberKind.Pumbility)!.Value, Number(_nights.Skyline, NumberKind.Pumbility)!.By));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void TheFirstNightOfAGemShowsTheWholeWayUpAndTheFirstOfAllHasNoGain()
    {
        var (first, second) = (_nights.Night(At(11, 1), _nights.New(ChartType.Double, 20)), _nights.Night(At(11, 2), _nights.New(ChartType.Double, 20)));
        _nights.Moved(first, MilestoneKind.PumbilityGain, 0, 9_000);
        _nights.Moved(second, MilestoneKind.PumbilityGain, 9_000, 17_100);

        Assert.Equal(0, Number(_nights.Skyline, NumberKind.Pumbility, 0)!.By);
        var number = Number(_nights.Skyline, NumberKind.Pumbility)!;
        Assert.Equal((0, 2), (number.Low, number.Steps.Count));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void TheWorldPlaceIsTheCombinedBoardsElseTheDoublesElseTheSingles()
    {
        var sessions = Enumerable.Range(1, 4).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.OfficialPumbilityRank, null, 950, OfficialPumbilityBoardNames.Singles);
        _nights.Moved(sessions[1], MilestoneKind.OfficialPumbilityRank, null, 714, OfficialPumbilityBoardNames.Doubles);
        _nights.Moved(sessions[2], MilestoneKind.OfficialPumbilityRank, 714, 693, OfficialPumbilityBoardNames.Doubles);
        _nights.Moved(sessions[3], MilestoneKind.OfficialPumbilityRank, null, 390, OfficialPumbilityBoardNames.Combined);

        var places = Enumerable.Range(0, 4).Select(at => Number(_nights.Skyline, NumberKind.World, at)!).ToArray();

        Assert.Equal([(OfficialPumbilityBoardNames.Singles, 950, 0, null), (OfficialPumbilityBoardNames.Doubles, 714, 0, null), (OfficialPumbilityBoardNames.Doubles, 693, 21, 714.0), (OfficialPumbilityBoardNames.Combined, 390, 0, null)],
            places.Select(place => (place.Board, place.Value, place.By, place.From)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void ALevelSaysSinceWhenItHasBeenAboveItsWholeNumber()
    {
        var sessions = Enumerable.Range(1, 5).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Single, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.SinglesCompetitiveGain, 1, 20.4);
        _nights.Moved(sessions[1], MilestoneKind.SinglesCompetitiveGain, 20.4, 20.98);
        _nights.Moved(sessions[2], MilestoneKind.SinglesCompetitiveGain, 20.98, 21.02);
        _nights.Moved(sessions[4], MilestoneKind.SinglesCompetitiveGain, 21.02, 21.0231);

        var levels = Enumerable.Range(0, 5).Select(at => Number(_nights.Skyline, NumberKind.SinglesLevel, at)!).ToArray();

        Assert.Equal([(20, false, null), (20, false, 0), (21, true, null), (21, false, 2), (21, false, 2)], levels.Select(level => (level.Whole, level.IsNewWhole, level.Since?.At)));
        Assert.Equal([0, .58, .04, 0, 0], levels.Select(level => Math.Round(level.By, 2)));
        Assert.Equal(5, levels[^1].Steps.Count);
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void ALevelThatFellAndCameBackAboveItsWholeNumberIsNotNew()
    {
        var sessions = Enumerable.Range(1, 4).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.DoublesCompetitiveGain, 1, 21.4);
        _nights.Moved(sessions[1], MilestoneKind.DoublesCompetitiveGain, 21.4, 22.63);
        _nights.Moved(sessions[2], MilestoneKind.DoublesCompetitiveGain, 22.63, 21.29);
        _nights.Moved(sessions[3], MilestoneKind.DoublesCompetitiveGain, 21.29, 22.18);

        Assert.Equal([false, true, false, false], Enumerable.Range(0, 4).Select(at => Number(_nights.Skyline, NumberKind.DoublesLevel, at)!.IsNewWhole));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void ATypeWithoutAStreetOfItsOwnHasNoLevel()
    {
        var night = _nights.Night(At(11, 1), [.. _nights.New(ChartType.Single, 15), .. _nights.New(ChartType.Double, 20, 20)]);
        _nights.Moved(night, MilestoneKind.SinglesCompetitiveGain, 1, 12.5);
        _nights.Moved(night, MilestoneKind.DoublesCompetitiveGain, 1, 19.5);

        Assert.Equal([NumberKind.DoublesLevel], _nights.Skyline.NumbersAfter(_nights.Skyline.Latest!).Select(number => number.Kind));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void WhatNoSessionEverMovedIsKnownForTheLatestAloneAndWhatOneMovedForTheOneBeforeIt()
    {
        var sessions = Enumerable.Range(1, 3).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Single, 20))).ToArray();
        _nights.Moved(sessions[2], MilestoneKind.PumbilityGain, 17_050, 17_060);
        _nights.Today = Stats(17_060, 21.5);

        var skyline = _nights.Skyline;

        Assert.Equal([null, 17_050, 17_060], Enumerable.Range(0, 3).Select(at => Number(skyline, NumberKind.Pumbility, at)?.Value));
        Assert.Equal([null, null, 21.5], Enumerable.Range(0, 3).Select(at => Number(skyline, NumberKind.SinglesLevel, at)?.Value));
        Assert.Null(Number(skyline, NumberKind.SinglesLevel)!.Since);
        Assert.Null(Number(skyline, NumberKind.DoublesLevel));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void TheNewestSessionHasWhatThePlayerHasTodayAndAnOlderOneWhatItLeft()
    {
        var sessions = Enumerable.Range(1, 3).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.PumbilityGain, 16_900, 17_010);
        _nights.Moved(sessions[1], MilestoneKind.DoublesCompetitiveGain, 7.15, 7.88);
        _nights.Moved(sessions[1], MilestoneKind.OfficialPumbilityRank, 919, 916, OfficialPumbilityBoardNames.Combined);
        _nights.Moved(sessions[1], MilestoneKind.OfficialPumbilityRank, 639, 632, OfficialPumbilityBoardNames.Doubles);
        _nights.Today = Stats(17_004, doubles: 7.59, placeOnDoubles: 726);

        Assert.Equal([(NumberKind.Pumbility, 17_004, null), (NumberKind.World, 726, OfficialPumbilityBoardNames.Doubles), (NumberKind.DoublesLevel, 7.59, null)], Told(2));
        Assert.Equal([(NumberKind.Pumbility, 17_010, null), (NumberKind.World, 916, OfficialPumbilityBoardNames.Combined), (NumberKind.DoublesLevel, 7.88, null)], Told(1));
        Assert.All(_nights.Skyline.NumbersAfter(_nights.Skyline.Latest!), number => Assert.Equal(0, number.By));

        _nights.Today = Stats(17_004, doubles: 7.59);
        Assert.Equal([NumberKind.Pumbility, NumberKind.DoublesLevel], Told(2).Select(number => number.Kind));

        (NumberKind Kind, double Value, string? Board)[] Told(int at) => _nights.Skyline.NumbersAfter(_nights.Skyline.Sessions[at]).Select(number => (number.Kind, number.Value, number.Board)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void WhatTheNewestSessionMovedIsCountedFromWhereItBegan()
    {
        var night = _nights.Night(At(11, 1), _nights.New(ChartType.Single, 20));
        _nights.Moved(night, MilestoneKind.PumbilityGain, 17_717, 17_740);
        _nights.Moved(night, MilestoneKind.SinglesCompetitiveGain, 20.9, 21.04);
        _nights.Moved(night, MilestoneKind.OfficialPumbilityRank, 714, 693, OfficialPumbilityBoardNames.Combined);
        _nights.Today = Stats(17_740, 20.98, place: 696);

        Assert.Equal([(17_740, 23), (696, 18), (20.98, .08)], _nights.Skyline.NumbersAfter(_nights.Skyline.Latest!).Select(number => (number.Value, Math.Round(number.By, 2))));
        Assert.False(Number(_nights.Skyline, NumberKind.SinglesLevel)!.IsNewWhole);
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void APlaceNamesItsBoardsDayOnTheNewestSessionAndOnOneThatMovedIt()
    {
        var (october, november, today) = (At(10, 25), At(11, 15), At(11, 22));
        var charts = Enumerable.Range(0, 4).Select(_ => _nights.Chart(ChartType.Double, 20)).ToArray();
        for (var at = 0; at < 4; at++)
        {
            var session = _nights.Night(At(11, 1 + at), New(charts[at]));
            if (at is 0 or 1) _nights.Earned(charts[at], HighlightFlags.OfficialBoardPlacement, new HighlightDetail(OfficialAsOf: at == 0 ? october : november));
            if (at == 0) _nights.Moved(session, MilestoneKind.OfficialPumbilityRank, 721, 710, OfficialPumbilityBoardNames.Doubles);
        }

        _nights.Today = Stats(placeOnDoubles: 714, boardOf: today);
        var skyline = _nights.Skyline;

        Assert.Equal([(710, october), (710, null), (710, null), (714, today)], skyline.Sessions.Select(session => (skyline.NumbersAfter(session).Single(number => number.Kind == NumberKind.World) is var place ? (place.Value, place.BoardOf) : default)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void ALevelThatFellBelowItsWholeNumberIsPastItSinceItCameBack()
    {
        var sessions = Enumerable.Range(1, 5).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.DoublesCompetitiveGain, 21.4, 22.63);
        _nights.Moved(sessions[1], MilestoneKind.DoublesCompetitiveGain, 21.29, 21.6);
        _nights.Moved(sessions[2], MilestoneKind.DoublesCompetitiveGain, 21.6, 22.18);
        _nights.Moved(sessions[4], MilestoneKind.DoublesCompetitiveGain, 22.18, 22.2);

        Assert.Equal([(true, null), (false, null), (false, null), (false, 2), (false, 2)], Enumerable.Range(0, 5).Select(at => Number(_nights.Skyline, NumberKind.DoublesLevel, at)!).Select(level => (level.IsNewWhole, level.Since?.At)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void ALevelWhoseFallNoSessionRecordedIsPastItsWholeNumberSinceItCameBack()
    {
        var sessions = Enumerable.Range(1, 6).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.DoublesCompetitiveGain, 21.4, 22.63);
        _nights.Moved(sessions[3], MilestoneKind.DoublesCompetitiveGain, 21.29, 22.18);

        Assert.Equal([(true, null), (false, 0), (false, 0), (false, null), (false, 3), (false, 3)], Enumerable.Range(0, 6).Select(at => Number(_nights.Skyline, NumberKind.DoublesLevel, at)!).Select(level => (level.IsNewWhole, level.Since?.At)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void ALevelNoSessionWasSeenToCrossSaysNothingOfSinceWhen()
    {
        var sessions = Enumerable.Range(1, 3).Select(day => _nights.Night(At(11, day), _nights.New(ChartType.Double, 20))).ToArray();
        _nights.Moved(sessions[0], MilestoneKind.DoublesCompetitiveGain, 21.4, 21.8);
        _nights.Moved(sessions[1], MilestoneKind.DoublesCompetitiveGain, 22.1, 22.3);

        Assert.Equal([(false, null), (false, null), (false, null)], Enumerable.Range(0, 3).Select(at => Number(_nights.Skyline, NumberKind.DoublesLevel, at)!).Select(level => (level.IsNewWhole, level.Since?.At)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void AMixWithoutTheLaddersOfPhoenix2HasPumbilityWithoutALevel()
    {
        var phoenix = new SkylineNights(MixEnum.Phoenix);
        phoenix.Moved(phoenix.Night(At(11, 1), phoenix.New(ChartType.Single, 20)), MilestoneKind.PumbilityGain, 36_582, 36_600);

        var number = Number(phoenix.Skyline, NumberKind.Pumbility)!;

        Assert.Equal((36_600, 18, (Phoenix2PumbilityLevel?)null), (number.Value, number.By, number.Level));
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void WhatAnUndoneSessionMovedCountsForNone()
    {
        _nights.Night(At(11, 1), _nights.New(ChartType.Single, 20));
        _nights.Moved(Guid.NewGuid(), MilestoneKind.PumbilityGain, 17_000, 18_000);

        Assert.Empty(_nights.Skyline.NumbersAfter(_nights.Skyline.Latest!));
    }
}
