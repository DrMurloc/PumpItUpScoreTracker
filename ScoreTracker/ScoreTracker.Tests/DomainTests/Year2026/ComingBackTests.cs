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

public sealed class ComingBackTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;

    private readonly Chart _papasito = new ChartBuilder().WithSongName("Papasito (feat. KuTiNA)").WithType(ChartType.Double)
        .WithLevel(16).Build();
    private readonly Chart _skybound = new ChartBuilder().WithSongName("Skybound").WithType(ChartType.Double)
        .WithLevel(22).Build();

    private static RecapPlayBuilder On(Chart chart)
    {
        return new RecapPlayBuilder().On(chart).Judged();
    }

    private static IEnumerable<RecapPlay> FailsThenAPass(Chart chart, int fails, DateTimeOffset? from = null)
    {
        return Enumerable.Range(0, fails).Select(_ => On(chart).Failed()).Append(On(chart))
            .InSessionsOf(100, from ?? Evening);
    }

    private static RecapPlay[] Fails(Chart chart, int count, DateTimeOffset at)
    {
        return Enumerable.Range(0, count).Select(_ => On(chart).Failed()).InSessionsOf(100, at);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-003")]
    [InlineData(0, null, null)]
    [InlineData(1, 1, null)]
    [InlineData(9, 9, null)]
    [InlineData(10, 10, 10)]
    public void OneFailBeforeTheFirstPassStaysDownAndTenMakeItRoundEleven(int fails, int? stayDown, int? roundEleven)
    {
        var player = new RecapPlayerBuilder().Played(FailsThenAPass(_skybound, fails)).Build();

        Assert.Equal(stayDown, Achievement2026.AndStayDown.DoneBy(player)?.Number);
        Assert.Equal(roundEleven, Achievement2026.RoundEleven.DoneBy(player)?.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    [Trait("Verifies", "Y26FEAT-001")]
    public void StopsAreNoFailsAndWalkOffsAre()
    {
        var player = new RecapPlayerBuilder().Played(Enumerable.Range(0, 12).Select(_ => On(_skybound).Stopped())
            .Append(On(_skybound).WalkedOff()).Append(On(_skybound)).InSessionsOf(100)).Build();

        Assert.Equal(1, Achievement2026.AndStayDown.DoneBy(player)!.Number);
        Assert.Null(Achievement2026.RoundEleven.DoneBy(player));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void FailsAfterTheFirstPassSayNothingAndPlaysWithoutADateCount()
    {
        var player = new RecapPlayerBuilder()
            .Played(new[] { On(_papasito), On(_papasito).Failed(), On(_papasito).Failed(), On(_papasito) }.InSessionsOf(9))
            .Played(new[] { On(_skybound).WithoutADate().Failed(), On(_skybound).WithoutADate() }.InSessionsOf(9)).Build();

        var done = Achievement2026.AndStayDown.DoneBy(player)!;

        Assert.Equal((_skybound.Id, 1, null), (done.Chart!.Id, done.Number, done.Day));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void TheMostFailsAreToldWhateverTheLevel()
    {
        var player = new RecapPlayerBuilder().Played(FailsThenAPass(_skybound, 3))
            .Played(FailsThenAPass(_papasito, 9, Evening.AddDays(2)));

        Assert.Equal(new Achieved(_papasito.Id, 9, null, null), Achievement2026.AndStayDown.DoneBy(player)!.InNumbers());
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-001")]
    public void OfTwoAlikeTheHigherLevelIsToldAndThenTheEarlierOne()
    {
        var alsoA22 = new ChartBuilder().WithSongName("Conflict").WithLevel(22).Build();
        var august = new DateTimeOffset(2026, 8, 9, 19, 0, 0, TimeSpan.Zero);
        var player = new RecapPlayerBuilder().Played(FailsThenAPass(_papasito, 9, august))
            .Played(FailsThenAPass(alsoA22, 9, august.AddDays(90))).Played(FailsThenAPass(_skybound, 9, august.AddDays(60)));

        var done = Achievement2026.AndStayDown.DoneBy(player)!;

        Assert.Equal((_skybound.Id, new DateOnly(2026, 10, 8), 9), (done.Chart!.Id, done.Day, done.Number));
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-003")]
    [InlineData(29.96, 29)]
    [InlineData(29.94, null)]
    [InlineData(31.5, 31)]
    public void IllBeBackIsAMonthFromTheFirstFailToTheFirstPassToATenthOfADay(double days, int? told)
    {
        var player = new RecapPlayerBuilder().Played(new RecapPlay[]
        {
            On(_skybound).At(Evening).Failed(), On(_skybound).At(Evening.AddDays(20)).Failed(),
            On(_skybound).At(Evening.AddDays(days))
        });

        Assert.Equal(told, Achievement2026.IllBeBack.DoneBy(player)?.Number);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-003")]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public void IllBeBackTakesADatedFailAndAPassWithJudgments(bool isTheFailDated, bool isThePassJudged, bool isHeld)
    {
        var fail = On(_skybound).At(Evening).Failed();
        var pass = new RecapPlayBuilder().On(_skybound).At(Evening.AddDays(50));
        var player = new RecapPlayerBuilder().Played(new RecapPlay[]
        {
            isTheFailDated ? fail : fail.WithoutADate(), isThePassJudged ? pass.Judged() : pass
        });

        Assert.Equal(isHeld, Achievement2026.IllBeBack.DoneBy(player) != null);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void OfTwoWaitsTheLongerIsTold()
    {
        var player = new RecapPlayerBuilder()
            .Played(Fails(_skybound, 1, Evening)).Played(Fails(_papasito, 1, Evening.AddDays(-9)))
            .Played(new[] { On(_skybound), On(_papasito) }.InSessionsOf(2, Evening.AddDays(40)));

        Assert.Equal(_papasito.Id, Achievement2026.IllBeBack.DoneBy(player)!.Chart!.Id);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void PassingWithTheLastSongWhatWonThatNightIsTimeToGoHome()
    {
        var player = new RecapPlayerBuilder().Played(Fails(_skybound, 4, Evening.AddDays(-1)))
            .Played(new[] { On(_skybound).Failed(), On(_papasito), On(_skybound).WalkedOff(), On(_skybound) }.InSessionsOf(9));

        var done = Achievement2026.OkayNowICanGoHome.DoneBy(player)!;

        Assert.Equal((_skybound.Id, new DateOnly(2026, 9, 21), 2), (done.Chart!.Id, done.Day, done.Number));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void ItHasToBeTheLastSongTheFirstPassWithJudgmentsAndAFailOfTheSameNight()
    {
        RecapPlayer Night(params RecapPlayBuilder[] songs)
        {
            return new RecapPlayerBuilder().Played(songs.InSessionsOf(9));
        }

        Assert.NotNull(Achievement2026.OkayNowICanGoHome.DoneBy(Night(On(_skybound).Failed(), On(_skybound))));
        Assert.Null(Achievement2026.OkayNowICanGoHome.DoneBy(
            Night(On(_skybound).Failed(), On(_skybound), On(_papasito))));
        Assert.Null(Achievement2026.OkayNowICanGoHome.DoneBy(
            Night(On(_skybound), On(_skybound).Failed(), On(_skybound))));
        Assert.Null(Achievement2026.OkayNowICanGoHome.DoneBy(Night(On(_skybound).Stopped(), On(_skybound))));
        Assert.Null(Achievement2026.OkayNowICanGoHome.DoneBy(
            Night(On(_skybound).Failed(), new RecapPlayBuilder().On(_skybound))));
        Assert.Null(Achievement2026.OkayNowICanGoHome.DoneBy(new RecapPlayerBuilder()
            .Played(Fails(_skybound, 3, Evening)).Played(FailsThenAPass(_skybound, 0, Evening.AddDays(1)))));
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void OfTwoNightsAlikeTheEarlierIsToldWhateverTheLevel()
    {
        var player = new RecapPlayerBuilder().Played(FailsThenAPass(_papasito, 2))
            .Played(FailsThenAPass(_skybound, 2, Evening.AddDays(3)))
            .Played(FailsThenAPass(new ChartBuilder().WithLevel(9).Build(), 1, Evening.AddDays(-3)));

        Assert.Equal(_papasito.Id, Achievement2026.OkayNowICanGoHome.DoneBy(player)!.Chart!.Id);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-003")]
    [InlineData(4, null)]
    [InlineData(5, 5)]
    public void TheLongWayToAMillionIsAPerfectGameOnTheFifthPlayOrLaterWhateverTheOthersWere(int tries, int? told)
    {
        var before = new[] { On(_skybound).Stopped(), On(_skybound).WalkedOff(), On(_skybound).WithoutADate(), On(_skybound) };
        var player = new RecapPlayerBuilder().Played(before.Take(tries - 1)
            .Append(On(_skybound).Scoring(1_000_000)).Append(On(_skybound).Scoring(1_000_000)).InSessionsOf(100));

        Assert.Equal(told, Achievement2026.TheLongWayToAMillion.DoneBy(player)?.Number);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-003")]
    public void TheLongestWayIsToldAndThenTheEarlierOneWhateverTheLevel()
    {
        IEnumerable<RecapPlay> Tries(Chart chart, int count, int day)
        {
            return Enumerable.Range(1, count - 1).Select(_ => On(chart)).Append(On(chart).Scoring(1_000_000))
                .InSessionsOf(100, Evening.AddDays(day));
        }

        var player = new RecapPlayerBuilder().Played(Tries(new ChartBuilder().WithLevel(24).Build(), 5, 1))
            .Played(Tries(_skybound, 6, 5)).Played(Tries(_papasito, 6, 3));

        Assert.Equal(new Achieved(_papasito.Id, 6, null, null),
            Achievement2026.TheLongWayToAMillion.DoneBy(player)!.InNumbers());
    }
}
