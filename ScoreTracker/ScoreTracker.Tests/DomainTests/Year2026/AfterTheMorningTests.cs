using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class AfterTheMorningTests
{
    private static readonly Chart[] FiveCharts = Charts(5, 20);

    private static RecapPlayerBuilder OnPhoenix2()
    {
        return new RecapPlayerBuilder().Played(FiveCharts.Select(chart => new RecapPlayBuilder().On(chart).At(AMondayEvening).Build()));
    }

    private static RecapPlayerBuilder OnRise(int score)
    {
        return new RecapPlayerBuilder().Played(FiveCharts.Select(chart => new RecapPlayBuilder().On(chart).At(AMondayEvening).Build()),
            MixEnum.Rise).Passed(FiveCharts, score, MixEnum.Rise);
    }

    [Theory]
    [Trait("Verifies", "DECK-021")]
    [InlineData(null)]
    [InlineData(930_000)]
    [InlineData(990_000)]
    public void ATopScoreOnRiseIsHeldAgainstTheTwoOthersWhateverTheyHadThatMorning(int? thatMorning)
    {
        var player = OnRise(970_000).Build();
        var everybody = new EverybodyBuilder().With(OnRise(950_000), OnRise(960_000));
        if (thatMorning is { } score) everybody.With(OnRise(score).WithId(player.Id));

        var rise = player.DeckAfterTheMorningOf(everybody).Rise!;

        Assert.Equal((5, 2), (rise.TopScores, rise.HardestTopScores[0].Others));
    }

    [Theory]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "Y26-021")]
    [InlineData(null, 2, 3)]
    [InlineData(false, 2, 2)]
    [InlineData(true, null, null)]
    public void WhatSomebodyHasEarnedSinceTheMorningCountsThemAmongItsHolders(bool? hadItThatMorning, int? holders, int? players)
    {
        RecapPlayerBuilder APlayer(bool hasAMillion) => hasAMillion ? OnPhoenix2().Passed(FiveCharts[0], 1_000_000) : OnPhoenix2();
        var player = APlayer(true).Build();
        var everybody = new EverybodyBuilder().With(APlayer(true), APlayer(false));
        if (hadItThatMorning is { } had) everybody = new EverybodyBuilder().With(APlayer(true), APlayer(had).WithId(player.Id));

        var set = player.DeckAfterTheMorningOf(everybody).TheWholeSet!;

        Assert.Equal((holders, players), (set.HoldersWithYou?.OfAchievements[Achievement2026.ACoolMillion], set.HoldersWithYou?.PlayersOnPhoenix2));
    }
}
