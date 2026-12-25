using System;
using System.Linq;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class BestPassesTests
{
    private static readonly Chart Chart = new ChartBuilder().Build();
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid Newcomer = Guid.NewGuid();

    private static BestPasses With(int? own, params int[] others)
    {
        return new BestPasses(others.Select(score => (Guid.NewGuid(), Score: (int?)score)).Append((PlayerOne, Score: own))
            .Select(player => (player.Item1, new RecapPlayerBuilder().Passed(Chart, player.Score).Build().Scores.Mixes[MixEnum.Phoenix2])));
    }

    [Fact]
    [Trait("Verifies", "DECK-012")]
    public void OnlyOtherPeopleAreBelowASomebodysScore()
    {
        var scores = With(900_000, 880_000, 900_000, 950_000);

        Assert.Equal(2, scores.PeopleBelow(Chart.Id, 940_000, PlayerOne));
        Assert.Equal(3, scores.PeopleBelow(Chart.Id, 940_000, Newcomer));
        Assert.Equal(1, scores.PeopleBelow(Chart.Id, 900_000, PlayerOne));
        Assert.Equal(0, scores.PeopleBelow(Guid.NewGuid(), 900_000, PlayerOne));
    }

    [Fact]
    public void HowManyOthersHaveAScoreThereDoesNotDependOnWhetherTheyHadOneThemself()
    {
        Assert.Equal(3, With(900_000, 880_000, 900_000, 950_000).People(Chart.Id, PlayerOne));
        Assert.Equal(3, With(null, 880_000, 900_000, 950_000).People(Chart.Id, PlayerOne));
        Assert.Equal(0, With(900_000, 880_000).People(Guid.NewGuid(), PlayerOne));
    }

    [Theory]
    [InlineData(950_000, true)]
    [InlineData(949_999, false)]
    public void NothingIsAboveAScoreWhenNobodyElseHasMoreEvenIfTheyOnceHad(int score, bool isTheTop)
    {
        Assert.Equal(isTheTop, With(990_000, 880_000, 950_000).HasNothingAbove(Chart.Id, score, PlayerOne));
        Assert.False(With(990_000, 880_000, 950_000).HasNothingAbove(Chart.Id, score, Newcomer));
        Assert.True(With(990_000).HasNothingAbove(Guid.NewGuid(), score, Newcomer));
    }
}
