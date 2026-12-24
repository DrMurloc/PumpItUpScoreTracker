using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class BadgesTests
{
    private static readonly Chart[] Charts = AMadeUpYear.Charts(40, 17)
        .Concat(AMadeUpYear.Charts(40, 17, ChartType.Double)).ToArray();

    private static RecapPlayerBuilder NothingSpecial(int plays)
    {
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, i => Charts[i * 7 % 80])
            .Select(play => play.WithoutADate()).InSessionsOf(100));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    public void EveryBadgeHasABarAndAMeasure()
    {
        Assert.Equal(Enum.GetValues<Badge2026>().ToHashSet(), Badges.All.Keys.ToHashSet());
        Assert.Equal(43, Badges.All.Count);
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-024")]
    [InlineData(50, true)]
    [InlineData(49, null)]
    public void NoneOfTheAboveTakesFiftyPlaysAndNoOtherBadge(int plays, bool? isEarned)
    {
        Assert.Equal(isEarned, Badge2026.NoneOfTheAbove.Measured(NothingSpecial(plays))?.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-024")]
    public void OneOtherBadgeTakesItAndTheHandsDoNot()
    {
        var withHands = Charts.Take(5).Aggregate(NothingSpecial(80), (builder, chart) =>
            builder.Passed(chart, 940_000).Passed(chart, 960_000, MixEnum.Rise)).Build();
        var onlySingles = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(80, i => Charts[i % 40])
            .Select(play => play.WithoutADate()).InSessionsOf(100)).Build();

        Assert.True(Badge2026.LookNoFeet.IsHeldBy(withHands));
        Assert.Equal(new MeasuredBadge(0, true), Badge2026.NoneOfTheAbove.Measured(withHands));
        Assert.True(Badge2026.WhatsTheOtherPadFor.IsHeldBy(onlySingles));
        Assert.Equal(new MeasuredBadge(1, false), Badge2026.NoneOfTheAbove.Measured(onlySingles));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    public void ABadgeEarnedInSeptemberCanBeGoneInDecember()
    {
        var singles = AMadeUpYear.Plays(60, i => Charts[i % 40]).InSessionsOf(20);
        var doubles = AMadeUpYear.Plays(10, i => Charts[40 + i]).InSessionsOf(10, AMadeUpYear.AMondayEvening.AddDays(70));

        Assert.True(Badge2026.WhatsTheOtherPadFor.IsHeldBy(new RecapPlayerBuilder().Played(singles)));
        Assert.False(Badge2026.WhatsTheOtherPadFor.IsHeldBy(new RecapPlayerBuilder().Played(singles).Played(doubles)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    public void ABadgeNobodyHoldsIsCountedToo()
    {
        var holders = Badges.HoldersAmong(new[]
        {
            new Dictionary<Badge2026, MeasuredBadge> { [Badge2026.MainDancer] = new(.3, true) },
            new Dictionary<Badge2026, MeasuredBadge>
            {
                [Badge2026.MainDancer] = new(.2, true), [Badge2026.PlacesToBe] = new(.01, false)
            }
        });

        Assert.Equal(43, holders.Count);
        Assert.Equal((2, 0, 0), (holders[Badge2026.MainDancer], holders[Badge2026.PlacesToBe],
            holders[Badge2026.FeetFirst]));
    }
}
