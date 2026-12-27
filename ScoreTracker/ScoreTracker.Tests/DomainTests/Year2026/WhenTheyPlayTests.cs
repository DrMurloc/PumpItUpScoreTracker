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

public sealed class WhenTheyPlayTests
{
    private static readonly DateTimeOffset Monday = new(2026, 7, 13, 19, 0, 0, TimeSpan.Zero);
    private static readonly Chart Chart = AMadeUpYear.Charts(1, 18)[0];

    private static RecapPlayerBuilder PlayingOn(params int[] days)
    {
        return new RecapPlayerBuilder().Played(days.Select(day =>
            new RecapPlayBuilder().On(Chart).At(Monday.AddDays(day)).Build()));
    }

    private static RecapPlayer SessionsLasting(params int[][] minutes)
    {
        return new RecapPlayerBuilder().Played(minutes.SelectMany((session, day) => session.Select(minute =>
            new RecapPlayBuilder().On(Chart).At(Monday.AddDays(day).AddMinutes(minute)).Build())));
    }

    private static DateOnly[] Dates(params int[] days)
    {
        return days.Select(day => DateOnly.FromDateTime(Monday.UtcDateTime).AddDays(day)).ToArray();
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-010")]
    [InlineData(58, true)]
    [InlineData(57, false)]
    public void DoYouWorkHereIsHalfOfAllDaysFromTheFirstPlayToTheLastImport(int played, bool isEarned)
    {
        var player = PlayingOn(Enumerable.Range(0, played).Select(i => 2 * i).ToArray())
            .Importing(Monday.AddDays(115));

        Assert.Equal(new MeasuredBadge(played / 116.0, isEarned), Badge2026.DoYouWorkHere.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-010")]
    public void AnImportInJanuaryAddsNoDaysOfJanuary()
    {
        var firstDay = new DateTimeOffset(2026, 10, 1, 19, 0, 0, TimeSpan.Zero);
        var player = new RecapPlayerBuilder().Played(Enumerable.Range(0, 46).Select(i =>
                new RecapPlayBuilder().On(Chart).At(firstDay.AddDays(2 * i)).Build()))
            .Importing(new DateTimeOffset(2026, 12, 30, 20, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2027, 1, 20, 20, 0, 0, TimeSpan.Zero));

        Assert.Equal(new MeasuredBadge(46 / 92.0, true), Badge2026.DoYouWorkHere.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-010")]
    public void DaysOnPhoenixCountFromTheFirstPlayOnPhoenix2On()
    {
        RecapPlay OnPhoenix(int day) => new RecapPlayBuilder().On(Chart).At(Monday.AddDays(day));

        var player = PlayingOn(0, 2, 4, 6, 8, 10, 12, 27)
            .Played(new[] { OnPhoenix(-60), OnPhoenix(-1), OnPhoenix(12), OnPhoenix(20), OnPhoenix(31) },
                MixEnum.Phoenix);

        Assert.Equal(new MeasuredBadge(10 / 32.0, false), Badge2026.DoYouWorkHere.Measured(player));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-010")]
    [InlineData(-1, 8, 28)]
    [InlineData(0, 9, 33)]
    public void APlayOnPhoenix2DatedBeforeItOpenedIsOnNoDay(int secondsSinceItOpened, int played, int all)
    {
        var opened = new DateTimeOffset(2026, 7, 9, 0, 0, 0, TimeSpan.Zero);
        var player = PlayingOn(0, 2, 4, 6, 8, 10, 12, 27).Played(new[]
            { new RecapPlayBuilder().On(Chart).At(opened.AddSeconds(secondsSinceItOpened)).Build() });

        var days = OwnDays.Of(player);

        Assert.Equal((played, all), (days.Played.Count, days.All));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-010")]
    public void EachOfTheThreeNeedsItsDaysOverItsTime()
    {
        Assert.Null(Badge2026.DoYouWorkHere.Measured(PlayingOn(0, 1, 2, 3, 4, 5, 27)));
        Assert.Null(Badge2026.DoYouWorkHere.Measured(PlayingOn(Enumerable.Range(0, 27).ToArray())));
        Assert.Null(Badge2026.CantItsThursday.Measured(PlayingOn(0, 7, 14, 21, 28, 35, 42, 49, 56)));
        Assert.Null(Badge2026.CantItsThursday.Measured(PlayingOn(0, 1, 7, 8, 14, 15, 21, 22, 28, 29, 40)));
        Assert.Null(Badge2026.AWildNameAppeared.Measured(PlayingOn(0, 3, 30, 60)));
        Assert.Null(Badge2026.AWildNameAppeared.Measured(PlayingOn(0, 3, 17, 32, 54)));
        Assert.Null(Badge2026.DoYouWorkHere.Measured(new RecapPlayerBuilder().Played(Chart, Monday, false)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-010")]
    [InlineData(5, 28 / 42.0, true)]
    [InlineData(4, 27 / 42.0, false)]
    public void CantItsThursdayIsTwoThirdsOfTheDaysOnTwoSetWeekdays(int saturdayOfTheLastWeek, double share,
        bool isEarned)
    {
        var other = new[] { 0, 1, 2, 4, 6 };
        var days = Enumerable.Range(0, 13).SelectMany(week => new[] { 3, 5, other[week % 5] }.Select(day => 7 * week + day))
            .Concat(new[] { 91, 94, 91 + saturdayOfTheLastWeek }).ToArray();

        Assert.Equal(new MeasuredBadge(share, isEarned), Badge2026.CantItsThursday.Measured(PlayingOn(days)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-011")]
    [InlineData(new[] { 0, 7, 14, 21, 28, 38, 45, 52, 59, 64, 72, 81 }, 0.03931561805615046, true)]
    [InlineData(new[] { 0, 7, 14, 21, 31, 38, 45, 50, 58, 67 }, 0.1702540989706323, false)]
    public void WeekdaysAreSetWhenChanceRarelyDealsTheSameWeeksAsLopsided(int[] days, double chance, bool areSet)
    {
        Assert.Equal(chance, SetWeekdays.ChanceOfBeingAsLopsided(Dates(days)), 12);
        Assert.Equal(areSet, SetWeekdays.Are(Dates(days)));
        Assert.Equal(new MeasuredBadge(SetWeekdays.ShareOfTheTwoMostCommon(Dates(days)), areSet),
            Badge2026.CantItsThursday.Measured(PlayingOn(days)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-011")]
    public void TheSameDaysGiveTheSameAnswerTomorrow()
    {
        var days = Dates(0, 7, 14, 21, 28, 38, 45, 52, 59, 64, 72, 81);

        Assert.Equal(SetWeekdays.ChanceOfBeingAsLopsided(days),
            SetWeekdays.ChanceOfBeingAsLopsided(days.Reverse().ToArray()));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-010")]
    [InlineData(new[] { 0, 3, 17, 25, 33, 40, 47, 55 }, 1, true)]
    [InlineData(new[] { 0, 3, 17, 25, 34, 43, 50, 54, 61 }, 63 / 62.0, false)]
    [InlineData(new[] { 0, 4, 18, 25, 33, 41, 47, 57 }, 56 / 58.0, false)]
    [InlineData(new[] { 0, 3, 16, 25, 34, 42, 49, 58 }, 56 / 59.0, false)]
    [InlineData(new[] { 0, 3, 17, 24, 31, 38, 45, 59 }, 56 / 60.0, false)]
    public void SomebodyAppearsOnceAWeekAtMostAfterShortAndLongWaitsAndOnNoSetWeekday(int[] days, double daysAWeek,
        bool isEarned)
    {
        var measured = Badge2026.AWildNameAppeared.Measured(PlayingOn(days))!.Value;

        Assert.Equal(daysAWeek, measured.Value, 12);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-010")]
    [Trait("Verifies", "Y26BADGE-011")]
    public void DaysThatLeanToFourWeekdaysAreNoSetWeekdays()
    {
        var days = new[] { 6, 7, 17, 26, 28, 41, 42, 59, 68, 70, 80, 89, 91 };

        Assert.Equal(.022704905724179693, SetWeekdays.ChanceOfBeingAsLopsided(Dates(days)), 12);
        Assert.False(SetWeekdays.Are(Dates(days)));
        Assert.True(Badge2026.AWildNameAppeared.IsHeldBy(PlayingOn(days).Importing(Monday.AddDays(97))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-009")]
    public void ASongAfterMidnightCountsForTheDayItEnds()
    {
        var saturday = new DateTimeOffset(2026, 10, 10, 19, 0, 0, TimeSpan.FromHours(-6));
        var plays = Enumerable.Range(0, 8).Select(i => new RecapPlayBuilder().At(saturday.AddHours(i)).Build());

        var clock = new OwnClock(PlayerOnMix.SessionsOf(plays), "United States of America");

        Assert.Equal(new DateOnly(2026, 10, 10), clock.DayOf(saturday.AddHours(5.5)));
        Assert.Equal(new DateOnly(2026, 10, 11), clock.DayOf(saturday.AddHours(24)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-009")]
    [InlineData(null, 11)]
    [InlineData("Atlantis", 11)]
    [InlineData("Canada", 10)]
    [InlineData("Samoa", 11)]
    public void TheClockIsTheOneNearestTheCountryAndAtMostThirteenAndAHalfHoursAheadWithoutOne(string? country, int day)
    {
        var plays = Enumerable.Range(0, 8).Select(i =>
            new RecapPlayBuilder().At(new DateTimeOffset(2026, 10, 11, 1 + i, 0, 0, TimeSpan.Zero)).Build());

        var clock = new OwnClock(PlayerOnMix.SessionsOf(plays), country);

        Assert.Equal(new DateOnly(2026, 10, day), clock.DayOf(new DateTimeOffset(2026, 10, 11, 6, 30, 0, TimeSpan.Zero)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-009")]
    [InlineData(49, 4)]
    [InlineData(48, 5)]
    public void AsMuchAsTwoPercentOfTheirSongsMayBeInTheQuietHours(int evenings, int day)
    {
        var plays = Enumerable.Range(0, evenings).Select(i => Monday.AddDays(i))
            .Append(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero))
            .Select(at => new RecapPlayBuilder().At(at).Build()).ToArray();

        var clock = new OwnClock(PlayerOnMix.SessionsOf(plays), null);

        Assert.Equal(new DateOnly(2026, 10, day), clock.DayOf(new DateTimeOffset(2026, 10, 5, 4, 0, 0, TimeSpan.Zero)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-009")]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Rise)]
    public void WithoutAPlayOnPhoenix2TheClockGoesByPhoenixAndWithoutOneThereByRise(MixEnum mix)
    {
        IEnumerable<RecapPlay> Hourly(int from, int songs) => Enumerable.Range(from, songs)
            .Select(hour => new RecapPlayBuilder().On(Chart).At(new DateTimeOffset(2026, 10, 10, 0, 0, 0, TimeSpan.Zero).AddHours(hour)).Build());
        var player = new RecapPlayerBuilder().Played(Hourly(22, 5), mix);
        if (mix == MixEnum.Phoenix) player.Played(Hourly(11, 11), MixEnum.Rise);

        var clock = OwnDays.ClockOf(player);

        Assert.Equal(new DateOnly(2026, 10, 10), clock.DayOf(new DateTimeOffset(2026, 10, 11, 11, 0, 0, TimeSpan.Zero)));
        Assert.Equal(new DateOnly(2026, 10, 11), clock.DayOf(new DateTimeOffset(2026, 10, 11, 13, 0, 0, TimeSpan.Zero)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-009")]
    [InlineData(null)]
    [InlineData("Mexico")]
    [InlineData("Samoa")]
    public void WithoutADatedPlayADayIsTheDateInUtc(string? country)
    {
        var midnight = new DateTimeOffset(2026, 10, 11, 0, 0, 0, TimeSpan.Zero);
        var player = new RecapPlayerBuilder().Played(Chart, midnight, false);
        if (country != null) player.From(country);

        var clock = OwnDays.ClockOf(player);

        Assert.Equal((new DateOnly(2026, 10, 11), new DateOnly(2026, 10, 10)), (clock.DayOf(midnight), clock.DayOf(midnight.AddSeconds(-1))));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-009")]
    public void ADayIsPlayedWhenASessionBeganOnIt()
    {
        var untilNoon = new[] { 7, 14, 17 }.Select(hour =>
            new RecapPlayBuilder().On(Chart).At(Monday.AddDays(20).AddHours(hour)).Build());
        var player = PlayingOn(Enumerable.Range(0, 20).Select(i => 2 * i).ToArray()).Played(untilNoon)
            .Importing(Monday.AddDays(39));

        Assert.Equal(new MeasuredBadge(20 / 40.0, true), Badge2026.DoYouWorkHere.Measured(player));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-012")]
    [InlineData(new[] { 0, 58 }, 60, true, false)]
    [InlineData(new[] { 0, 59 }, 61, false, false)]
    [InlineData(new[] { 0, 90, 177 }, 179, false, false)]
    [InlineData(new[] { 0, 90, 178 }, 180, false, true)]
    [InlineData(new[] { 0, 75, 225, 300 }, 152, false, false)]
    [InlineData(new[] { 0, 120, 240 }, 242, false, true)]
    public void ASessionLastsFromItsFirstSongToItsLastWithoutTheLongBreaksAndTwoMinutesMore(int[] songs,
        double minutes, bool isShort, bool isLong)
    {
        var player = SessionsLasting(Enumerable.Repeat(songs, 10).ToArray());

        Assert.Equal(new MeasuredBadge(minutes, isShort), Badge2026.JustOneCredit.Measured(player));
        Assert.Equal(new MeasuredBadge(minutes, isLong), Badge2026.SirWereClosing.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-012")]
    public void TheSessionInTheMiddleOfTenIsHalfwayBetweenTwoAndNineAreNotEnough()
    {
        var sessions = new[] { 8, 18, 28, 38, 50, 66, 78, 88, 98, 108 }.Select(last => new[] { 0, last }).ToArray();

        Assert.Equal(new MeasuredBadge(60, true), Badge2026.JustOneCredit.Measured(SessionsLasting(sessions)));
        Assert.Null(Badge2026.JustOneCredit.Measured(SessionsLasting(sessions.Take(9).ToArray())));
        Assert.Null(Badge2026.SirWereClosing.Measured(SessionsLasting(sessions.Take(9).ToArray())));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-014")]
    [InlineData(14, 4, true)]
    [InlineData(15, 3.9, false)]
    public void StretchFirstStartsFourLevelsBelowTheMiddleOfTheSession(int firstOfTheLastSession, double below,
        bool isEarned)
    {
        var measured = Badge2026.StretchFirst.Measured(WarmingUp(10, 5, i => i == 9 ? firstOfTheLastSession : 14))!.Value;

        Assert.Equal(below, measured.Value, 9);
        Assert.Equal(isEarned, measured.IsEarned);
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-014")]
    public void ACoOpCountsAsItsNumberOfPlayers()
    {
        Assert.Equal(new MeasuredBadge(16, true), Badge2026.StretchFirst.Measured(
            WarmingUp(10, 5, _ => 2, ChartType.CoOp)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-014")]
    public void StretchFirstTakesSixSessionsOfFiveSongsAndFiftyPlays()
    {
        Assert.NotNull(Badge2026.StretchFirst.Measured(WarmingUp(6, 9, _ => 14)));
        Assert.Null(Badge2026.StretchFirst.Measured(WarmingUp(5, 11, _ => 14)));
        Assert.Null(Badge2026.StretchFirst.Measured(WarmingUp(7, 7, _ => 14)));
        Assert.Null(Badge2026.StretchFirst.Measured(WarmingUp(20, 4, _ => 14)));
    }

    private static RecapPlayer WarmingUp(int sessions, int songs, Func<int, int> first,
        ChartType type = ChartType.Single)
    {
        var usual = AMadeUpYear.Charts(1, 18)[0];
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(sessions * songs, i => i % songs == 0
            ? AMadeUpYear.Charts(1, first(i / songs), type)[0]
            : usual).InSessionsOf(songs));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-014")]
    [InlineData(3, 15, true)]
    [InlineData(3, 16, false)]
    [InlineData(2, 10, false)]
    public void TheNationalAnthemOpensAFifthOfTheSessionsAndThree(int openings, int sessions, bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(openings / (double)sessions, isEarned),
            Badge2026.TheNationalAnthem.Measured(Opening(sessions, i => i < openings ? "Hyperion" : $"Song {i}")));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-014")]
    public void AllChartsAndCutsOfTheOpeningSongAreThatSong()
    {
        var songs = new[] { "Hyperion", "Hyperion - SHORT CUT -", "HYPERION -  FULL SONG -", "Overblow" };

        Assert.Equal(new MeasuredBadge(12 / 16.0, true),
            Badge2026.TheNationalAnthem.Measured(Opening(16, i => songs[i % 4])));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-014")]
    [Trait("Verifies", "Y26BADGE-013")]
    public void OnlyWholeSessionsOfFourSongsHaveAnOpening()
    {
        Assert.Null(Badge2026.TheNationalAnthem.Measured(Opening(7, _ => "Hyperion")));
        Assert.Null(Badge2026.TheNationalAnthem.Measured(Opening(9, _ => "Hyperion", 3)));
        Assert.Null(Badge2026.TheNationalAnthem.Measured(new RecapPlayerBuilder()
            .Played(Opening(20, _ => "Hyperion").Scores.Mixes[MixEnum.Phoenix2].Plays)));
    }

    private static RecapPlayer Opening(int sessions, Func<int, string> song, int songs = 4)
    {
        var plays = AMadeUpYear.Plays(sessions * songs, i => i % songs == 0
            ? new ChartBuilder().WithSongName(song(i / songs)).WithLevel(12 + i / songs % 9).Build()
            : Chart);
        return new RecapPlayerBuilder().SeenWhole(plays.Select(play => play.Judged()).InSessionsOf(songs));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-013")]
    public void AnImportSeesTheFortyFiveLatestPlaysWithJudgments()
    {
        var player = Sessions(30, 25, 30);

        Assert.Equal(new[] { false, false, true }, WholeSessions.Among(player, new[] { Monday.AddDays(16) }));
        Assert.Equal(new[] { true, false, true },
            WholeSessions.Among(player, new[] { Monday.AddHours(4), Monday.AddDays(16) }));
        Assert.Equal(new[] { true, true, true },
            WholeSessions.Among(player, new[] { Monday.AddDays(1).AddMinutes(50), Monday.AddDays(16) }));
        Assert.Equal(new[] { false, false, false }, WholeSessions.Among(player, Array.Empty<DateTimeOffset>()));
        Assert.Equal(new[] { false, true }, WholeSessions.Among(Sessions(9, 45), new[] { Monday.AddDays(16) }));
        Assert.Equal(new[] { false, false }, WholeSessions.Among(Sessions(9, 46), new[] { Monday.AddDays(16) }));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-013")]
    public void AWholeSessionHasJudgmentsOnFourFifthsOfItsPlays()
    {
        PlayerOnMix OneSession(int judged)
        {
            return new PlayerOnMix(MixEnum.Phoenix2, AMadeUpYear.Plays(5, _ => Chart)
                    .Select((play, i) => i < judged ? play.Judged() : play).InSessionsOf(5, Monday),
                new Dictionary<Guid, PassedChart>());
        }

        Assert.Equal(new[] { true }, WholeSessions.Among(OneSession(4), new[] { Monday.AddHours(1) }));
        Assert.Equal(new[] { false }, WholeSessions.Among(OneSession(3), new[] { Monday.AddHours(1) }));
    }

    private static PlayerOnMix Sessions(params int[] songs)
    {
        return new PlayerOnMix(MixEnum.Phoenix2, songs.SelectMany((count, day) =>
            Enumerable.Range(0, count).Select(i =>
                new RecapPlayBuilder().On(Chart).At(Monday.AddDays(day).AddMinutes(4 * i)).Judged().Build())),
            new Dictionary<Guid, PassedChart>());
    }
}
