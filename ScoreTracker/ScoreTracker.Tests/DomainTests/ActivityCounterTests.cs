using System;
using System.Linq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Domain;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ActivityCounterTests
{
    private readonly SomeActivity _some = new();

    private DateTimeOffset Now => _some.Now;

    private CountedPlayersRecord Counted(CommunityOnRecord community)
    {
        return _some.Drawn().Communities[community.Id];
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-001")]
    public void SomebodyPlayedOnTheDayTheirSessionWasRecorded()
    {
        var player = _some.Player("PlayerOne");
        var crew = _some.Community("Example Crew", player);
        _some.Now = new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);
        _some.Played(player, new DateTimeOffset(2026, 12, 22, 21, 0, 0, TimeSpan.Zero), passes: 12);

        var activity = Counted(crew).Activity;

        Assert.Equal(0, activity.Days[0][ActivityStat.Played].Sum);
        Assert.Equal(1, activity.Days[1][ActivityStat.Played].Sum);
        Assert.Equal(1, activity.LastSevenDays[ActivityStat.Played].Sum);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-002")]
    public void ADayIsOneInUtcAndTwentyEightAreOffered()
    {
        var player = _some.Player("PlayerOne");
        var crew = _some.Community("Example Crew", player);
        _some.Now = new DateTimeOffset(2026, 12, 23, 8, 30, 0, TimeSpan.FromHours(9));
        _some.Played(player, new DateTimeOffset(2026, 12, 22, 0, 5, 0, TimeSpan.Zero));

        var activity = Counted(crew).Activity;

        Assert.Equal(new DateOnly(2026, 12, 22), _some.Drawn().Today);
        Assert.Equal(1, activity.Days[0][ActivityStat.Played].Sum);
        Assert.Equal(28, activity.Days.Count);
    }

    [Theory]
    [InlineData(167.9, 1)]
    [InlineData(168, 0)]
    [Trait("Verifies", "ACTIVITY-002")]
    public void TheLastSevenDaysAreTheLast168Hours(double hoursAgo, int played)
    {
        var player = _some.Player("PlayerOne");
        var crew = _some.Community("Example Crew", player);
        _some.Played(player, Now.AddHours(-hoursAgo), passes: 3);

        var week = Counted(crew).Activity.LastSevenDays;

        Assert.Equal(played, week[ActivityStat.Played].Sum);
        Assert.Equal(played * 3, week[ActivityStat.Passes].Sum);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-003")]
    public void EachStatIsSummedOverThePlayersCounted()
    {
        var (one, two) = (_some.Player("PlayerOne"), _some.Player("PlayerTwo"));
        var crew = _some.Community("Example Crew", one, two);
        _some.Played(one, Now.AddHours(-2), passes: 12, titles: 3, pumbility: 41.25, levels: 1);
        _some.Played(one, Now.AddDays(-2), passes: 5, titles: 1, pumbility: 8.5);
        _some.Played(two, Now.AddDays(-3), passes: 30, pumbility: 0.25);

        var week = Counted(crew).Activity.LastSevenDays;

        Assert.Equal(new ActivityCount(2, 1, 1), week[ActivityStat.Played]);
        Assert.Equal(new ActivityCount(4, 1, 0), week[ActivityStat.Titles]);
        Assert.Equal(new ActivityCount(50, 1, 1), week[ActivityStat.Pumbility]);
        Assert.Equal(new ActivityCount(47, 1, 1), week[ActivityStat.Passes]);
        Assert.Equal(new ActivityCount(0, 0, 0), week[ActivityStat.Folders]);
        Assert.Equal(new ActivityCount(1, 1, 0), week[ActivityStat.Levels]);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-003")]
    public void ADaysLightsAreThatDaysAndTheWeekBeforeItsAreLit()
    {
        var players = Enumerable.Range(0, 4).Select(at => _some.Player($"Player{at}")).ToArray();
        var crew = _some.Community("Example Crew", players);
        _some.Played(players[0], Now.AddDays(-14), titles: 2);
        _some.Played(players[1], Now.AddDays(-20));
        _some.Played(players[2], Now.AddDays(-21));
        _some.Played(players[3], Now.AddDays(-13));

        var day = Counted(crew).Activity.Days[14];

        Assert.Equal(new ActivityCount(1, 1, 1), day[ActivityStat.Played]);
        Assert.Equal(new ActivityCount(2, 1, 0), day[ActivityStat.Titles]);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-003")]
    public void TheOldestDayKnowsTheWeekBeforeIt()
    {
        var player = _some.Player("PlayerOne");
        var crew = _some.Community("Example Crew", player);
        _some.Played(player, Now.AddDays(-33));

        Assert.Equal(new ActivityCount(0, 0, 1), Counted(crew).Activity.Days[27][ActivityStat.Played]);
        Assert.True(ActivityCounter.ReadsSince(Now) <= Now.AddDays(-33));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-004")]
    public void AFirstSessionIsPlayedAndAddsToNoStat()
    {
        var player = _some.Player("PlayerTwo");
        var crew = _some.Community("Example Crew", player);
        _some.Played(player, Now.AddDays(-1), passes: 900, upscores: 4, titles: 40, pumbility: 15_721, folders: 3,
            levels: 14, first: true);

        var activity = Counted(crew).Activity;

        Assert.Equal(1, activity.LastSevenDays[ActivityStat.Played].Sum);
        Assert.All(Enum.GetValues<ActivityStat>().Where(stat => stat != ActivityStat.Played), stat =>
        {
            Assert.Equal(new ActivityCount(0, 0, 0), activity.LastSevenDays[stat]);
            Assert.Equal(new ActivityCount(0, 0, 0), activity.Days[1][stat]);
        });
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-005")]
    public void APlaceCountsWhoLivesThereAndNoGuest()
    {
        var hidden = _some.Player("PlayerThree", "Peru", isPublic: false);
        var guest = _some.Player("PlayerFour", "Chile");
        var peru = _some.Place("Peru", hidden, guest);
        _some.Played(hidden, Now.AddDays(-1), passes: 7);
        _some.Played(guest, Now.AddDays(-1), passes: 100);

        var counted = Counted(peru);

        Assert.Equal(1, counted.Players);
        Assert.Equal(1, counted.Activity.LastSevenDays[ActivityStat.Played].Sum);
        Assert.Equal(7, counted.Activity.LastSevenDays[ActivityStat.Passes].Sum);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-005")]
    public void ABigRegionIsTheSumOfItsCountriesAndWorldOfThemAllEachOnce()
    {
        var peruvian = _some.Player("PlayerOne", "Peru", isPublic: false);
        var chilean = _some.Player("PlayerTwo", "Chile");
        var oregonian = _some.Player("PlayerThree", state: "OR");
        var stateless = _some.Player("PlayerFour", SomeActivity.UnitedStates);
        var nowhere = _some.Player("PlayerFive");
        _some.Place("Peru", peruvian, chilean);
        _some.Place("Chile", chilean);
        _some.Place(SomeActivity.UnitedStates, oregonian, stateless);
        var oregon = _some.Place("Oregon", oregonian);
        var latinAmerica = _some.Place(Places.NameUntilLive(Places.LatinAmerica), chilean, oregonian);
        var world = _some.Community("World", chilean, oregonian, stateless, nowhere);
        foreach (var player in new[] { peruvian, chilean, oregonian, stateless, nowhere })
            _some.Played(player, Now.AddDays(-1), passes: 10);

        var picture = _some.Drawn();

        Assert.Equal(2, picture.Communities[latinAmerica.Id].Players);
        Assert.Equal(20, picture.Communities[latinAmerica.Id].Activity.LastSevenDays[ActivityStat.Passes].Sum);
        Assert.Equal(new ActivityCount(4, 0, 4), picture.Communities[world.Id].Activity.LastSevenDays[ActivityStat.Played]);
        Assert.Equal(1, picture.Communities[oregon.Id].Players);
        Assert.Equal(1, picture.NotSet.Players);
        Assert.Equal(10, picture.NotSet.Activity.LastSevenDays[ActivityStat.Passes].Sum);
    }
}
