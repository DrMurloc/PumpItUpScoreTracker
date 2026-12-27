using System;
using System.Linq;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class BestPassesOfOthersTests
{
    private static readonly Chart Chart = new ChartBuilder().Build();
    private static readonly Chart NobodyElsePassed = new ChartBuilder().Build();
    private static readonly PlayerOnMix Player = new RecapPlayerBuilder().Passed(Chart).Passed(NobodyElsePassed).Build()
        .Scores.Mixes[MixEnum.Phoenix2];

    private readonly BestPassesOfOthers _others = new(Player,
        new[] { 880_000, 900_000, 950_000 }.Select(score => new BestPass(Chart.Id, score)).Append(new BestPass(Guid.NewGuid(), 1_000_000)));

    [Fact]
    [Trait("Verifies", "DECK-012")]
    public void WhoeverHasLessIsBelowAndWhoeverHasTheSameIsNot()
    {
        Assert.Equal((2, 1, 0), (_others.PeopleBelow(Chart.Id, 940_000), _others.PeopleBelow(Chart.Id, 900_000),
            _others.PeopleBelow(NobodyElsePassed.Id, 900_000)));
        Assert.Equal((3, 0), (_others.People(Chart.Id), _others.People(NobodyElsePassed.Id)));
    }

    [Theory]
    [InlineData(950_000, true)]
    [InlineData(949_999, false)]
    public void NothingIsAboveAScoreWhenNobodyElseHasMore(int score, bool isTheTop)
    {
        Assert.Equal(isTheTop, _others.HasNothingAbove(Chart.Id, score));
        Assert.True(_others.HasNothingAbove(NobodyElsePassed.Id, score));
    }
}
