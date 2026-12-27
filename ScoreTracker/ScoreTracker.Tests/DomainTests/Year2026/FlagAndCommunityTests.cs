using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class FlagAndCommunityTests
{
    private static readonly DateOnly August1 = new(2026, 8, 1);
    private static readonly Name Peru = "Peru";

    private readonly Chart _d25 = new ChartBuilder().WithType(ChartType.Double).WithLevel(25).Build();
    private readonly Chart _s18 = new ChartBuilder().WithLevel(18).Build();

    private static DateTimeOffset TheEveningOf(DateOnly day)
    {
        return new DateTimeOffset(day, new TimeOnly(23, 0), TimeSpan.Zero);
    }

    private RecapPlayerBuilder On(params int[] days)
    {
        return On(MixEnum.Phoenix2, days);
    }

    private RecapPlayerBuilder On(MixEnum mix, params int[] days)
    {
        return new RecapPlayerBuilder().Played(days.Select(day => new RecapPlayBuilder().On(_s18).Failed()
            .At(TheEveningOf(August1.AddDays(day - 1))).Build()), mix);
    }

    private static int[] From(int first, int last, params int[] except)
    {
        return Enumerable.Range(first, last - first + 1).Except(except).ToArray();
    }

    private static EverybodyBuilder ACommunityOf(params RecapPlayer[] members)
    {
        return new EverybodyBuilder().With(members[1..]).WithACommunityOf(members);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(3, 0, true)]
    [InlineData(2, 0, false)]
    [InlineData(3, 1, false)]
    public void TheLastStandIsTheOnlyPassOfAChartThreeOthersThereHaveTried(int tried, int passedToo, bool isHeld)
    {
        var player = On(1).Passed(_d25).Build();
        var others = Enumerable.Range(0, tried)
            .Select(_ => On(1).Played(new RecapPlay[] { new RecapPlayBuilder().On(_d25).WithoutADate().Failed() }).Build())
            .Concat(Enumerable.Range(0, passedToo).Select(_ => On(1).Passed(_d25).Build())).ToArray();

        var done = Achievement2026.TheLastStand.DoneBy(player, ACommunityOf(others.Prepend(player).ToArray()));

        Assert.Equal(isHeld ? (_d25.Id, tried) : null, done == null ? ((Guid, int)?)null : (done.Chart!.Id, done.Number!.Value));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void AFlagIsNoCommunityACoOpNoStandAndTheMostWhoTriedItAreTold()
    {
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();
        var player = On(1).From(Peru).Passed(_d25).Passed(_s18).Passed(coOp).Build();
        RecapPlayer Trying(params Chart[] charts)
        {
            return new RecapPlayerBuilder().From(Peru)
                .Played(charts.Select(chart => new RecapPlayBuilder().On(chart).Failed().Build()));
        }

        var three = Enumerable.Range(0, 3).Select(_ => Trying(_d25, _s18, coOp)).ToArray();
        var five = three.Concat(new[] { Trying(_s18, coOp), Trying(coOp) }).ToArray();

        Assert.Null(Achievement2026.TheLastStand.DoneBy(player, three));
        Assert.Equal((_d25.Id, 3), Told(three));
        Assert.Equal((_s18.Id, 4), Told(five));

        (Guid, int?) Told(RecapPlayer[] others)
        {
            var done = Achievement2026.TheLastStand.DoneBy(player, ACommunityOf(others.Prepend(player).ToArray()))!;
            return (done.Chart!.Id, done.Number);
        }
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-002")]
    public void ACommunityThatCatchesUpTakesTheLastStandAway()
    {
        var player = On(1).Passed(_d25).Build();
        var trying = Enumerable.Range(0, 3)
            .Select(_ => On(1).Played(new RecapPlay[] { new RecapPlayBuilder().On(_d25).Failed() })).ToArray();

        Assert.NotNull(Achievement2026.TheLastStand.DoneBy(player,
            ACommunityOf(trying.Select(other => other.Build()).Prepend(player).ToArray())));
        trying[1].Passed(_d25);
        Assert.Null(Achievement2026.TheLastStand.DoneBy(player,
            ACommunityOf(trying.Select(other => other.Build()).Prepend(player).ToArray())));
    }

    private RecapPlayer Starting(double secondsLater, Name? country = null, bool hasADate = true)
    {
        var play = new RecapPlayBuilder().On(_s18).At(TheEveningOf(August1).AddSeconds(secondsLater)).Failed();
        return new RecapPlayerBuilder().From(country ?? Peru)
            .Played(new RecapPlay[] { hasADate ? play : play.WithoutADate() });
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(-1, true, false)]
    [InlineData(0, true, true)]
    [InlineData(.4, true, true)]
    [InlineData(-900, false, false)]
    [InlineData(900, false, true)]
    public void OneSmallStepIsTheFirstDatedPlayUnderTheFlagUnlessSomebodyElseHadScoredBefore(double otherSeconds,
        bool hasADate, bool isHeld)
    {
        var done = Achievement2026.OneSmallStep.DoneBy(Starting(0), Starting(otherSeconds, hasADate: hasADate),
            Starting(-9000, "Chile"));

        Assert.Equal(isHeld ? new Deed { Chart = _s18, Day = August1 } : null, done);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void OnlyAnotherPlayersScoreWithoutADateIsInTheWayAndNobodyStartsBeforePhoenix2Does()
    {
        var typedFirst = new RecapPlayerBuilder().From(Peru).Played(new RecapPlay[]
        {
            new RecapPlayBuilder().On(_s18).At(TheEveningOf(August1).AddDays(-1)).WithoutADate(),
            new RecapPlayBuilder().On(_d25).At(TheEveningOf(August1))
        }).Build();
        var impossible = new RecapPlayerBuilder().From(Peru).Played(new RecapPlay[]
        {
            new RecapPlayBuilder().On(_s18).At(TheEveningOf(new DateOnly(2026, 2, 1))),
            new RecapPlayBuilder().On(_s18).At(TheEveningOf(August1.AddDays(9)))
        }).Build();

        Assert.Equal(_d25.Id, Achievement2026.OneSmallStep.DoneBy(typedFirst, impossible)!.Chart!.Id);
        Assert.Null(Achievement2026.OneSmallStep.DoneBy(impossible, typedFirst));
        Assert.Null(Achievement2026.OneSmallStep.DoneBy(On(1)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(2, true)]
    [InlineData(1, false)]
    public void AFullHouseIsEverybodyUnderAFlagOfTwoOnTheSameDay(int people, bool isHeld)
    {
        var others = Enumerable.Range(1, people - 1).Select(_ => On(MixEnum.Phoenix, 4, 9).Passed(_s18).From(Peru).Build());

        var done = Achievement2026.FullHouse.DoneBy(On(1, 4, 9).From(Peru), others.ToArray());

        Assert.Equal(isHeld ? new Deed { Day = August1.AddDays(3), Number = people } : null, done);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(MixEnum.Phoenix2, 3, true)]
    [InlineData(MixEnum.Phoenix2, 2, false)]
    [InlineData(MixEnum.Phoenix, 3, false)]
    public void ACommunityOfThreeOnTheSameDayIsAFullHouseTooWhenItIsOnPhoenix2(MixEnum mix, int people, bool isHeld)
    {
        var player = On(1, 9).Build();
        var others = Enumerable.Range(1, people - 1).Select(_ => On(mix, 9).Passed(_s18).Build()).ToArray();

        var done = Achievement2026.FullHouse.DoneBy(player, ACommunityOf(others.Prepend(player).ToArray()));

        Assert.Equal(isHeld ? (August1.AddDays(8), people) : (null, null), (done?.Day, done?.Number));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void OneWhoNeverPlayedThatDayEmptiesTheHouseAndSomebodyWhoOnlyPlaysPhoenixDoesNot()
    {
        var player = On(1, 9).From(Peru).Build();

        Assert.Null(Achievement2026.FullHouse.DoneBy(player, On(9).From(Peru), On(8).From(Peru)));
        Assert.Null(Achievement2026.FullHouse.DoneBy(player, On(9).From(Peru), Starting(0, hasADate: false)));
        Assert.Null(Achievement2026.FullHouse.DoneBy(player, ACommunityOf(player, On(9), On(8))));
        Assert.Equal(2, Achievement2026.FullHouse.DoneBy(player, On(9).From(Peru),
            On(MixEnum.Phoenix, 8).From(Peru))!.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void AFlagIsTogetherOnPhoenixTooAndOfTwoFullHousesOnOneDayTheBiggerIsTold()
    {
        var player = On(1).Played(On(MixEnum.Phoenix, 4).Build().Scores.Mixes[MixEnum.Phoenix].Plays, MixEnum.Phoenix)
            .From(Peru).Build();
        var together = On(9).From(Peru).Build();
        var members = new[] { together, On(9).From(Peru), On(9).From("Chile") };

        Assert.Equal(new Deed { Day = August1.AddDays(3), Number = 2 },
            Achievement2026.FullHouse.DoneBy(player, On(4).From(Peru)));
        Assert.Equal(new Deed { Day = August1.AddDays(8), Number = 3 },
            Achievement2026.FullHouse.DoneBy(together, ACommunityOf(members)));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(14, 7, 3, 28, true)]
    [InlineData(13, 7, 3, 28, false)]
    [InlineData(14, 1, 3, 28, false)]
    [InlineData(14, 14, 3, 28, false)]
    [InlineData(14, 7, 2, 28, false)]
    [InlineData(14, 7, 3, 27, false)]
    public void NotOnMyWatchIsADayAloneInsideARunOfFourteenUnderAFlagOfThreeFourWeeksAgo(int run, int alone, int people,
        int daysAgo, bool isHeld)
    {
        var others = new[] { On(From(1, run, alone)).From(Peru).Build(), On(2, 40).From(Peru).Build() }.Take(people - 1);

        var done = Achievement2026.NotOnMyWatch.DoneBy(On(alone).From(Peru),
            new EverybodyBuilder().With(others.ToArray()), TheEveningOf(August1.AddDays(alone - 1 + daysAgo)));

        Assert.Equal(isHeld ? new Deed { Day = August1.AddDays(alone - 1), Number = run } : null, done);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void AFlagsRunIsHeldOnPhoenixTooByAnybodyAndADayInTheLongestOneIsTold()
    {
        var player = On(7, 47, 52).From(Peru).Build();
        var onPhoenix = On(MixEnum.Phoenix, From(1, 14, 7).Concat(From(40, 60, 47, 52)).ToArray()).From(Peru).Build();

        var done = Achievement2026.NotOnMyWatch.DoneBy(player, onPhoenix, On(90).From(Peru), On(91).From(Peru))!;

        Assert.Equal((August1.AddDays(46), 21), (done.Day, done.Number));
        Assert.Null(Achievement2026.NotOnMyWatch.DoneBy(player, onPhoenix, On(MixEnum.Phoenix, 7, 47, 52).From(Peru),
            On(90).From(Peru), On(91).From(Peru)));
        Assert.Null(Achievement2026.NotOnMyWatch.DoneBy(player, onPhoenix, On(90).From("Chile"), On(91).From("Chile")));
        Assert.Null(Achievement2026.NotOnMyWatch.DoneBy(player, onPhoenix, On(90).From(Peru)));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    [Trait("Verifies", "Y26FEAT-001")]
    public void SomebodyWhoOnlyPlaysPhoenixEarnsNothingAndIsNoMemberHere()
    {
        var onPhoenix = On(MixEnum.Phoenix, 7).From(Peru).Build();
        var player = On(7).Build();

        Assert.Null(Achievement2026.NotOnMyWatch.DoneBy(onPhoenix, On(From(1, 14, 7)).From(Peru), On(90).From(Peru),
            On(91).From(Peru)));
        Assert.Null(Achievement2026.FullHouse.DoneBy(onPhoenix, On(7).From(Peru), On(7).From(Peru)));
        Assert.Null(Achievement2026.FullHouse.DoneBy(player, ACommunityOf(player, On(7), onPhoenix)));
        Assert.Equal(3, Achievement2026.FullHouse.DoneBy(player, ACommunityOf(player, On(7), On(7), onPhoenix))!.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void PhoenixCountsForAFlagFromTheFirstOfJuly()
    {
        var june17 = From(-44, -18, -31);
        var player = On(1).Played(On(MixEnum.Phoenix, -31, -20).Build().Scores.Mixes[MixEnum.Phoenix].Plays, MixEnum.Phoenix)
            .From(Peru).Build();

        Assert.Null(Achievement2026.NotOnMyWatch.DoneBy(player, On(MixEnum.Phoenix, june17).From(Peru), On(90).From(Peru),
            On(91).From(Peru)));
        Assert.Equal(new DateOnly(2026, 7, 11), Achievement2026.NotOnMyWatch.DoneBy(player,
            On(MixEnum.Phoenix, From(-44, -10, -20)).From(Peru), On(90).From(Peru), On(91).From(Peru))!.Day);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(30, 9, 3, true)]
    [InlineData(29, 9, 3, false)]
    [InlineData(30, 30, 3, false)]
    [InlineData(30, 9, 2, false)]
    public void JustHoldOnIsADayAloneInsideARunOfThirtyInACommunityOfThree(int run, int alone, int people, bool isHeld)
    {
        var player = On(alone).Build();
        var others = new[] { On(From(1, run, alone)).Build(), On(2).Build() }.Take(people - 1);

        var done = Achievement2026.JustHoldOnToAllFighters.DoneBy(player,
            ACommunityOf(others.Prepend(player).ToArray()), TheEveningOf(August1.AddDays(run)));

        Assert.Equal(isHeld ? (August1.AddDays(alone - 1), run) : (null, null), (done?.Day, done?.Number));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    public void TheLatestDayOfTheLongestRunIsToldAndPhoenixHoldsNoCommunityTogether()
    {
        var player = On(5, 9, 60).Build();
        var holding = On(From(1, 80, 5, 9, 40, 60)).Build();
        var members = new[] { player, holding, On(2).Build() };

        Assert.Equal((August1.AddDays(59), 40), Told(new[] { player, On(From(1, 80, 5, 9, 40, 60)).Build(), On(2).Build() }));
        Assert.Equal((August1.AddDays(59), 80), Told(new[] { player, holding, On(40).Build() }));
        Assert.Null(Achievement2026.JustHoldOnToAllFighters.DoneBy(player, ACommunityOf(player,
            On(MixEnum.Phoenix, From(1, 80, 5, 9, 60)).Passed(_s18).Build(), members[2])));

        (DateOnly?, int?) Told(RecapPlayer[] community)
        {
            var done = Achievement2026.JustHoldOnToAllFighters.DoneBy(player, ACommunityOf(community));
            return (done?.Day, done?.Number);
        }
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [Trait("Verifies", "Y26FLAG-005")]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatCommunitiesAloneGiveSaysWhichOnesDo(bool isAFullHouseUnderTheFlagToo)
    {
        RecapPlayer Trying(params int[] days) => On(days).Played(new RecapPlay[] { new RecapPlayBuilder().On(_d25).WithoutADate().Failed() }).Build();
        var player = On(9).Passed(_d25).From(Peru).Build();
        var (crew, club, elsewhere) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        RecapPlayer[] holding = [Trying(From(1, 40, 9)), Trying(2), Trying(3)];
        RecapPlayer[] together = [Trying(9), Trying(9), Trying(9)];
        var everybody = new EverybodyBuilder().With([.. holding, .. together, On(isAFullHouseUnderTheFlagToo ? 9 : 10).From(Peru)])
            .WithACommunity(crew, [player, .. holding]).WithACommunity(club, [player, .. together]).WithACommunity(elsewhere, [player, holding[0]]);

        var done = AMadeUpYear.AchievementsOf(player, everybody);

        Assert.Equal(new[] { crew, club }.Order(), done[Achievement2026.TheLastStand].InCommunities);
        Assert.Equal([crew], done[Achievement2026.JustHoldOnToAllFighters].InCommunities);
        Assert.Equal(isAFullHouseUnderTheFlagToo ? null : [club], done[Achievement2026.FullHouse].InCommunities);
        Assert.Equal([crew], done[Achievement2026.JustHoldOnToAllFighters].InNumbers().InCommunities);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    [Trait("Verifies", "Y26BADGE-009")]
    public void ADayIsThePlayersOwnSoASongAfterMidnightBelongsToTheEvening()
    {
        var lateSongs = From(1, 20, 9).Select(day => new RecapPlayBuilder().On(_s18)
            .At(TheEveningOf(August1.AddDays(day - 1)).AddHours(day == 8 ? 3 : 0)).Build());

        var done = Achievement2026.NotOnMyWatch.DoneBy(On(9).From(Peru), new RecapPlayerBuilder().Played(lateSongs).From(Peru),
            On(90).From(Peru));

        Assert.Equal((August1.AddDays(8), 20), (done?.Day, done?.Number));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-012")]
    [Trait("Verifies", "DECK-010")]
    public void ASecondAccountCountsForNobodyAndHasTheSameOthersAsTheirFirst()
    {
        var first = On(7).From(Peru).Passed(_d25).Build();
        var second = On(7).AsSecondAccountOf(first.Id).From(Peru).Passed(_d25).Build();
        var others = new[] { On(From(1, 14, 7)).From(Peru), On(2, 7).From("Chile"), On(3).From(Peru) }
            .Select(other => other.Played(new RecapPlay[] { new RecapPlayBuilder().On(_d25).At(TheEveningOf(August1.AddDays(60)))
                .Failed() }).Build()).ToArray();

        foreach (var (player, twin) in new[] { (first, second), (second, first) })
        {
            var everybody = new EverybodyBuilder().With(others).With(twin)
                .WithACommunityOf(others.Append(first).Append(second).ToArray());
            var done = AMadeUpYear.AchievementsOf(player, everybody);

            Assert.Equal(3, done[Achievement2026.TheLastStand].Number);
            Assert.Equal(14, done[Achievement2026.NotOnMyWatch].Number);
        }
    }
}
