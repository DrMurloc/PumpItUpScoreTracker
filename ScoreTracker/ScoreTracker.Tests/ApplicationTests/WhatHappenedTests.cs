using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using Xunit;
using static ScoreTracker.WeeklyChallenge.Contracts.BoardStoryKind;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class WhatHappenedTests
{
    private const string Peru = "Peru";

    private static readonly DateTimeOffset Began = new(2026, 11, 23, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastWeek = Began.AddSeconds(6);
    private static readonly DateTimeOffset Tuesday = new(2026, 11, 24, 18, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 20, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset AnHourAgo = Now.AddHours(-1);

    private static readonly (Guid Me, Guid Rival, Guid Clubmate, Guid Countryman, Guid Hidden, Guid Stranger, Guid Other) P =
        (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static readonly Chart S21 = On(ChartType.Single, 21);
    private static readonly Chart D20 = On(ChartType.Double, 20);
    private static readonly Chart S18 = On(ChartType.Single, 18);
    private static readonly Chart Daily = On(ChartType.Single, 17);

    private readonly List<WeeklyTournamentEntry> _entries = [];
    private readonly List<WeeklyTournamentEntry> _lastWeeks = [];
    private readonly List<DailyStepEntry> _today = [];
    private readonly Mock<IWeeklyTournamentRepository> _weeks = new();

    private AudienceBuilder _circle = new AudienceBuilder().WithRivals(P.Rival).WithCommunity("Example Crew", P.Clubmate);
    private DateTimeOffset _now = Now;
    private DateTimeOffset _ends = Began.AddDays(7);
    private DateTimeOffset _lastWeekEnded = LastWeek;

    [Theory]
    [Trait("Verifies", "WEEKPAGE-017")]
    [InlineData(965_310, 961_000, true)]
    [InlineData(965_310, null, true)]
    [InlineData(965_310, 963_845, true)]
    [InlineData(965_310, 963_846, false)]
    [InlineData(965_310, 964_000, false)]
    [InlineData(963_846, 961_000, false)]
    [InlineData(963_000, null, false)]
    public async Task SomebodyPassedYouWhenTheyWereBelowYouOrNotThereAndAreAboveYouNow(int score, int? before, bool hasPassed)
    {
        Enter(S21, P.Me, 963_846, Tuesday);
        Enter(S21, P.Rival, score, AnHourAgo, before);

        var week = await WeekAsync();

        var story = week.Boards[0].Story!;
        Assert.Equal(hasPassed, story == new BoardStory(PassedYou, P.Rival, story.Player) { At = AnHourAgo });
        Assert.Equal(hasPassed, week.Latest[0].News[0].Boards[0].Kind == NewsKind.PassedYou);
        Assert.Equal(hasPassed, story.Kind == PassedYou);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task NobodyPassedYouWhoWasThereBeforeYouOrWhoseMomentOrYoursIsNotKnown()
    {
        Enter(S21, P.Rival, 965_310, AnHourAgo);
        Enter(S21, P.Me, 963_846, AnHourAgo.AddMinutes(1), 900_000);
        Enter(D20, P.Rival, 965_310, AnHourAgo);
        Enter(D20, P.Me, 963_846, null);
        Enter(S18, P.Rival, 965_310, null);
        Enter(S18, P.Me, 963_846, Tuesday);

        var week = await WeekAsync();

        Assert.Equal([(CameIn, P.Me, 2), (LeadsBy, P.Rival, 1_464), (CameIn, P.Me, 2)], week.Boards.Select(Said));
        Assert.DoesNotContain(NewsKind.PassedYou, week.Latest.SelectMany(day => day.News).SelectMany(news => news.Boards).Select(board => board.Kind));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task ThatTheyPassedYouComesFirstAlsoWhenTheyTookFirstPlaceAndShareIt()
    {
        Enter(S21, P.Me, 963_846, Tuesday);
        Enter(S21, P.Other, 990_000, Tuesday);
        Enter(S21, P.Rival, 990_000, AnHourAgo);

        Assert.Equal((PassedYou, P.Rival, 0), Said((await WeekAsync()).Boards[0]));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-017")]
    [InlineData(959_718, 4_128, 990_000, 963_846, 950_000)]
    [InlineData(959_718, 4_128, 963_846, 959_718)]
    public async Task TheNextOneBehindYouIsSaidByHowMuchAlsoWhenTwoShareThatPlace(int theirs, int points, params int[] others)
    {
        Enter(S21, P.Me, 963_846, Tuesday);
        foreach (var other in others.Where(score => score != 963_846)) Enter(S21, Guid.NewGuid(), other, Tuesday);
        Enter(S21, P.Rival, theirs, AnHourAgo);

        var story = (await WeekAsync()).Boards[0].Story!;

        Assert.Equal((IsBehindYou, P.Rival, points, AnHourAgo), (story.Kind, story.UserId, story.Number, story.At));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task AFirstPlaceThatIsSharedWithYouIsAboutYouWhoeverCameLaterAndOneWithoutYouIsAboutThem()
    {
        Enter(S21, P.Me, 990_000, Tuesday);
        Enter(S21, P.Other, 990_000, Tuesday);
        Enter(S21, P.Rival, 990_000, AnHourAgo);
        Enter(D20, P.Rival, 990_000, Tuesday);
        Enter(D20, P.Me, 990_000, AnHourAgo);
        Enter(S18, P.Stranger, 990_000, Tuesday);
        Enter(S18, P.Rival, 990_000, AnHourAgo);
        Enter(S18, P.Me, 950_000, Tuesday, 940_000);

        var stories = (await WeekAsync()).Boards.Select(board => board.Story!).ToArray();

        Assert.Equal([(SharesFirstPlace, P.Me, P.Rival, AnHourAgo), (SharesFirstPlace, P.Me, P.Rival, AnHourAgo)], stories.Take(2).Select(WithWhom));
        Assert.Equal((PassedYou, P.Rival), (stories[2].Kind, stories[2].UserId));

        _entries.RemoveAll(entry => entry.UserId == P.Me && entry.ChartId == S18.Id);
        Assert.Equal((SharesFirstPlace, P.Rival, P.Stranger, AnHourAgo), WithWhom((await WeekAsync()).Boards[2].Story!));

        static (BoardStoryKind, Guid, Guid, DateTimeOffset?) WithWhom(BoardStory story) => (story.Kind, story.UserId, story.With!.Id, story.At);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task ElseItSaysWhoLeadsWhoIsTheOnlyOneAndWhereTheyCameIn()
    {
        Enter(S21, P.Rival, 990_000, AnHourAgo, 989_000);
        Enter(S21, P.Me, 985_537, Tuesday);
        Enter(S21, P.Other, 980_000, Tuesday);
        Enter(D20, P.Rival, 950_000, AnHourAgo);
        for (var above = 1; above < 8; above++) Enter(S18, Guid.NewGuid(), 960_000 + above, Tuesday);
        Enter(S18, P.Rival, 950_000, AnHourAgo);

        Assert.Equal([(LeadsBy, P.Rival, 4_463), (IsTheOnlyOne, P.Rival, 0), (CameIn, P.Rival, 8)], (await WeekAsync()).Boards.Select(Said));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task ItIsAboutYouWhenYoursIsTheNewest()
    {
        Enter(S21, P.Me, 990_000, AnHourAgo);
        Enter(S21, P.Rival, 985_537, Tuesday);
        Enter(D20, P.Me, 990_000, AnHourAgo);
        for (var above = 1; above < 8; above++) Enter(S18, Guid.NewGuid(), 960_000 + above, Tuesday);
        Enter(S18, P.Rival, 955_000, AnHourAgo.AddMinutes(-1));
        Enter(S18, P.Me, 956_000, AnHourAgo);

        var week = await WeekAsync();

        Assert.Equal([(LeadsBy, P.Me, 4_463), (IsTheOnlyOne, P.Me, 0), (CameIn, P.Me, 8)], week.Boards.Select(Said));
        Assert.All(week.Boards, board => Assert.Equal(AnHourAgo, board.Story!.At));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task SomebodyYouKnowComesBeforeANewerStrangerButOnlySinceYesterday()
    {
        foreach (var (chart, theirs) in new[] { (S21, new DateTimeOffset(2026, 11, 25, 5, 0, 0, TimeSpan.Zero)), (D20, new DateTimeOffset(2026, 11, 25, 4, 59, 59, TimeSpan.Zero)) })
        {
            Enter(chart, P.Other, 990_000, Tuesday);
            Enter(chart, P.Stranger, 980_000, AnHourAgo);
            Enter(chart, P.Clubmate, 970_000, theirs);
        }

        Assert.Equal([(CameIn, P.Clubmate, 3), (CameIn, P.Stranger, 2)], (await WeekAsync()).Boards.Take(2).Select(Said));
        Assert.Equal([(CameIn, P.Stranger, 2), (CameIn, P.Stranger, 2)], (await WeekAsync(isSignedIn: false)).Boards.Take(2).Select(Said));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task WhereNoMomentIsKnownItIsAboutWhoeverIsFirstWithoutAWhenAndOnTheDailyStepAlways()
    {
        Enter(S21, P.Stranger, 990_000, null);
        Enter(S21, P.Rival, 980_000, null);
        Enter(D20, P.Stranger, 990_000, null);
        Enter(D20, P.Me, 990_000, null);
        Step(P.Rival, 612_048);
        Step(P.Me, 624_910);

        var week = await WeekAsync();

        Assert.Equal([(LeadsBy, P.Stranger, 10_000), (SharesFirstPlace, P.Me, 0)], week.Boards.Take(2).Select(Said));
        Assert.Equal((LeadsBy, P.Rival, 12_862), Said(week.Daily!.Board));
        Assert.All(week.Boards.Take(2).Append(week.Daily.Board), board => Assert.Null(board.Story!.At));
        Assert.Null(week.Boards[2].Story);

        _today[0] = _today[0] with { Score = 640_000 };
        Assert.Equal((LeadsBy, P.Me, 15_090), Said((await WeekAsync()).Daily!.Board));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task InAGroupItIsAboutThatGroupAloneByThePlacesAmongThem()
    {
        Enter(S21, P.Stranger, 990_000, AnHourAgo);
        Enter(S21, P.Clubmate, 980_000, AnHourAgo.AddHours(-3));
        Enter(S21, P.Rival, 980_000, AnHourAgo.AddHours(-2));
        Enter(D20, P.Stranger, 990_000, AnHourAgo);
        Enter(D20, P.Rival, 970_000, Tuesday);
        Enter(S18, P.Stranger, 990_000, AnHourAgo);
        Enter(S18, P.Me, 970_000, Tuesday);

        var week = await WeekAsync();

        var (rivals, crew, known) = (In(week, WeekCrowd.Rivals), In(week, WeekCrowd.Community), In(week, WeekCrowd.Known));
        Assert.Equal([(IsTheOnlyOne, P.Rival, 0), (IsTheOnlyOne, P.Rival, 0), (IsTheOnlyOne, P.Me, 0)], rivals.Select(Said));
        Assert.Equal([(IsTheOnlyOne, P.Clubmate, 0), null, (IsTheOnlyOne, P.Me, 0)], crew.Select(Said));
        Assert.Equal((SharesFirstPlace, P.Rival, P.Clubmate), (known[0].Story!.Kind, known[0].Story!.UserId, known[0].Story!.With!.Id));
        Assert.Equal((CameIn, P.Rival, 2), Said(week.Boards[0]));
        Assert.DoesNotContain(P.Stranger, week.Groups.SelectMany(group => group.Boards).Select(board => board.Story).OfType<BoardStory>().SelectMany(story => new[] { story.UserId, story.With?.Id ?? Guid.Empty }));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-017")]
    [InlineData("2026-11-26T20:30Z", "2026-11-25T05:00Z", "2026-11-25T04:59:59Z")]
    [InlineData("2026-11-26T05:00Z", "2026-11-25T05:00Z", "2026-11-25T04:59:59Z")]
    [InlineData("2026-11-26T04:59:59Z", "2026-11-24T05:00Z", "2026-11-24T04:59:59Z")]
    [InlineData("2026-11-23T05:00Z", "2026-11-22T05:00Z", "2026-11-22T04:59:59Z")]
    [InlineData("2027-01-01T12:00Z", "2026-12-31T05:00Z", "2026-12-31T04:59:59Z")]
    [InlineData("2027-01-01T04:59Z", "2026-12-30T05:00Z", "2026-12-30T04:59:59Z")]
    [InlineData("2026-12-01T12:00Z", "2026-11-30T05:00Z", "2026-11-30T04:59:59Z")]
    public async Task YesterdayBeganAtFiveUtcAlsoRoundTheTurnOfAMonthAndOfAYear(string now, string isNew, string isNot)
    {
        _now = DateTimeOffset.Parse(now);
        _ends = _now.AddDays(1);
        Enter(S21, P.Rival, 990_000, DateTimeOffset.Parse(isNew));
        Enter(S21, P.Other, 980_000, DateTimeOffset.Parse(isNot));

        var week = await WeekAsync();

        Assert.Equal(1, week.Boards[0].SinceYesterday);
        Assert.Equal([true], week.Latest.Where(day => day.News.Count > 0).Select(day => day.IsSinceYesterday));
        Assert.Equal([false], week.Latest.Where(day => day.FromStrangers > 0).Select(day => day.IsSinceYesterday));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-017")]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task WhoIsNewCountsAScoreThatGotBetterAndYoursOnABoardAndNeverOneWithoutAMoment()
    {
        Enter(S21, P.Rival, 990_000, AnHourAgo, 980_000);
        Enter(S21, P.Me, 970_000, AnHourAgo);
        Enter(S21, P.Stranger, 960_000, AnHourAgo);
        Enter(S21, P.Hidden, 955_000, AnHourAgo);
        Enter(S21, P.Other, 950_000, null);
        Enter(S21, P.Clubmate, 940_000, Tuesday);
        Enter(D20, P.Clubmate, 940_000, AnHourAgo);

        var (week, signedOut) = (await WeekAsync(), await WeekAsync(isSignedIn: false));

        Assert.Equal([4, 1, 0], week.Boards.Select(board => board.SinceYesterday));
        Assert.Equal(2, week.SinceYesterday);
        Assert.Equal(5, signedOut.SinceYesterday);
        Assert.Equal([(WeekCrowd.Rivals, 1), (WeekCrowd.Community, 1), (WeekCrowd.Country, 0), (WeekCrowd.Known, 2)], week.Groups.Select(group => (group.Crowd, group.SinceYesterday)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task TheLatestHasThePeopleYouKnowAndYouNewestFirstByTheBoardsDaysAndOnlyCountsTheOthers()
    {
        Enter(S21, P.Rival, 990_000, new DateTimeOffset(2026, 11, 26, 5, 0, 0, TimeSpan.Zero));
        Enter(D20, P.Countryman, 990_000, new DateTimeOffset(2026, 11, 26, 4, 59, 0, TimeSpan.Zero));
        Enter(S18, P.Me, 990_000, Tuesday);
        Enter(S21, P.Clubmate, 980_000, AnHourAgo);
        Enter(S21, P.Hidden, 970_000, AnHourAgo);
        Enter(D20, P.Stranger, 970_000, AnHourAgo);
        Enter(S18, P.Stranger, 970_000, Began);
        Enter(S18, P.Other, 960_000, null);

        var latest = (await WeekAsync()).Latest;

        Assert.Equal([new DateOnly(2026, 11, 26), new DateOnly(2026, 11, 25), new DateOnly(2026, 11, 24), new DateOnly(2026, 11, 23)], latest.Select(day => day.Day));
        Assert.Equal([[P.Clubmate, P.Rival], [P.Countryman], [P.Me], []], latest.Select(day => day.News.Select(news => news.UserId).ToArray()));
        Assert.Equal([2, 0, 0, 1], latest.Select(day => day.FromStrangers));
        Assert.Equal([true, true, false, false], latest.Select(day => day.IsSinceYesterday));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task SignedOutOrKnowingNobodyItHasEverybodyAPrivatePlayerAmongThem()
    {
        _circle = new AudienceBuilder();
        Enter(S21, P.Stranger, 990_000, AnHourAgo);
        Enter(S21, P.Hidden, 980_000, Tuesday);

        foreach (var latest in new[] { (await WeekAsync(isSignedIn: false)).Latest, (await WeekAsync(country: null)).Latest })
        {
            Assert.Equal([P.Stranger, P.Hidden], latest.SelectMany(day => day.News).Select(news => news.UserId));
            Assert.All(latest, day => Assert.Equal(0, day.FromStrangers));
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task WhatOnePlayerBroughtWithinFifteenMinutesIsOneImport()
    {
        Enter(S21, P.Rival, 990_000, AnHourAgo);
        Enter(S21, P.Clubmate, 980_000, AnHourAgo.AddMinutes(-5));
        Enter(D20, P.Rival, 970_000, AnHourAgo.AddMinutes(-15));
        Enter(S18, P.Rival, 960_000, AnHourAgo.AddMinutes(-15).AddSeconds(-1));

        var news = (await WeekAsync()).Latest.Single().News;

        Assert.Equal([(P.Rival, AnHourAgo), (P.Clubmate, AnHourAgo.AddMinutes(-5)), (P.Rival, AnHourAgo.AddMinutes(-15).AddSeconds(-1))], news.Select(each => (each.UserId, each.At)));
        Assert.Equal([[S21, D20], [S21], [S18]], news.Select(each => each.Boards.Select(board => board.Chart).ToArray()));
        Assert.Equal((2, 2), (news[1].Boards[0].Row.Place, news[1].Boards[0].Of));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task FirstOnItAndTookFirstPlaceSpeakOfTheMomentTheEntryCameIn()
    {
        Enter(S21, P.Rival, 950_000, Tuesday);
        Enter(S21, P.Clubmate, 960_000, Tuesday.AddHours(1));
        Enter(S21, P.Other, 970_000, Tuesday.AddHours(2));
        Enter(D20, P.Rival, 980_000, AnHourAgo, 940_000);
        Enter(D20, P.Stranger, 960_000, Tuesday);

        var week = await WeekAsync();

        Assert.Equal([(S21, P.Rival, 3, NewsKind.FirstOnIt), (S21, P.Clubmate, 2, NewsKind.TookFirstPlace), (D20, P.Rival, 1, NewsKind.TookFirstPlace)], Kinds(week).Order(ByScore));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public async Task NeitherIsSaidOfAnEntryThatWasFirstAlreadyOrOnlySharesItOrWhereItIsNotKnown()
    {
        Enter(S21, P.Rival, 990_000, AnHourAgo, 980_000);
        Enter(S21, P.Stranger, 970_000, Tuesday);
        Enter(D20, P.Rival, 990_000, AnHourAgo);
        Enter(D20, P.Stranger, 990_000, Tuesday);
        Enter(S18, P.Rival, 960_000, Tuesday);
        Enter(S18, P.Stranger, 990_000, AnHourAgo, 965_000);

        Assert.Equal([null, null, null], Kinds(await WeekAsync()).Select(each => each.Kind));

        _entries.Clear();
        Enter(S21, P.Rival, 990_000, AnHourAgo, 980_000);
        Enter(D20, P.Rival, 960_000, Tuesday);
        Enter(D20, P.Stranger, 970_000, null);
        Enter(S18, P.Rival, 960_000, Tuesday);
        Enter(S18, P.Stranger, 950_000, null);

        Assert.Equal([(S21, null), (D20, null), (S18, NewsKind.TookFirstPlace)], Kinds(await WeekAsync()).Select(each => (each.Chart, each.Kind)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-009")]
    [Trait("Verifies", "WEEKPAGE-017")]
    public async Task AFinishedWeekSaysWhoWonAndInAGroupWhereItsFirstCameInAmongEverybody()
    {
        Keep(S21, (P.Stranger, 990_000), (P.Rival, 984_007), (P.Me, 970_000));
        Keep(D20, (P.Clubmate, 990_000), (P.Me, 990_000), (P.Rival, 960_000));
        Keep(S18, (P.Rival, 960_000));

        var week = await WeekAsync(isFinished: true);

        Assert.Equal([(LeadsBy, P.Stranger, 5_993), (SharesFirstPlace, P.Me, 0), (IsTheOnlyOne, P.Rival, 0)], week.Boards.Select(Said));
        Assert.Equal(P.Clubmate, week.Boards[1].Story!.With!.Id);
        Assert.Equal([(CameIn, P.Rival, 2), (CameIn, P.Me, 1), (CameIn, P.Rival, 1)], In(week, WeekCrowd.Rivals).Select(Said));
        Assert.Equal([(CameIn, P.Me, 3), (CameIn, P.Me, 1), null], In(week, WeekCrowd.Community).Select(Said));
        Assert.Empty(week.Latest);
        Assert.Null(week.LastWeek);
        Assert.Equal((0, 0), (week.SinceYesterday, week.Boards.Sum(board => board.SinceYesterday)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-019")]
    public async Task OnTheFirstTwoDaysYouFindYourHighestPlaceOfLastWeekAndATieGoesToTheFullerBoard()
    {
        Keep(S21, (P.Stranger, 990_000), (P.Rival, 984_007), (P.Me, 970_000));
        Keep(D20, (P.Clubmate, 990_000), (P.Me, 980_000));
        Keep(S18, (P.Clubmate, 990_000), (P.Me, 980_000), (P.Rival, 970_000));

        foreach (var (now, isThere) in new[] { (LastWeek, true), (Began.AddDays(2).AddSeconds(-1), true), (Began.AddDays(2), false), (Now, false) })
        {
            _now = now;
            Assert.Equal((now, isThere ? new LastWeeksBest(LastWeek, S18, 2, 3) : null), (now, (await WeekAsync()).LastWeek));
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-019")]
    public async Task NobodyElseFindsItAndNothingIsReadForThem()
    {
        _now = LastWeek.AddHours(12);
        Keep(S21, (P.Rival, 984_007));

        Assert.Null((await WeekAsync()).LastWeek);
        _weeks.Invocations.Clear();
        Assert.Null((await WeekAsync(isSignedIn: false)).LastWeek);
        Keep(S21, (P.Me, 970_000));
        _lastWeekEnded = LastWeek.AddDays(-7);
        Assert.Null((await WeekAsync()).LastWeek);
        _ends = Began;
        Assert.Null((await WeekAsync()).LastWeek);

        _weeks.Verify(weeks => weeks.GetPastEntries(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static readonly Comparer<(Chart Chart, Guid, int Place, NewsKind?)> ByScore = Comparer<(Chart Chart, Guid, int Place, NewsKind?)>.Create((one, other) =>
        (one.Chart == S21 ? 0 : 1, -one.Place).CompareTo((other.Chart == S21 ? 0 : 1, -other.Place)));

    private static IEnumerable<(Chart Chart, Guid Player, int Place, NewsKind? Kind)> Kinds(WeekView week)
    {
        return new[] { S21, D20, S18 }.SelectMany(chart => week.Latest.SelectMany(day => day.News).SelectMany(news => news.Boards).Where(board => board.Chart == chart))
            .Select(board => (board.Chart, board.Row.UserId, board.Row.Place, board.Kind));
    }

    private static (BoardStoryKind, Guid, int)? Said(WeekBoard board) => board.Story is { } story ? (story.Kind, story.UserId, story.Number) : null;

    private static IReadOnlyList<WeekBoard> In(WeekView week, WeekCrowd crowd) => week.Groups.Single(group => group.Crowd == crowd).Boards;

    private static Chart On(ChartType type, int level) => new ChartBuilder().WithType(type).WithLevel(level).WithMix(MixEnum.Phoenix2).Build();

    private void Enter(Chart chart, Guid player, int score, DateTimeOffset? at, int? before = null)
    {
        _entries.Add(new WeeklyTournamentEntry(player, chart.Id, score, PhoenixPlate.SuperbGame, false, null, 20, at, before is { } was ? (PhoenixScore)was : null));
    }

    private void Step(Guid player, int score) => _today.Add(new DailyStepEntry(player, Daily.Id, score, PhoenixPlate.RoughGame, false, 20, ChallengeEntrySource.Official));

    private void Keep(Chart chart, params (Guid Player, int Score)[] entries)
    {
        _lastWeeks.AddRange(entries.Select(entry => new WeeklyTournamentEntry(entry.Player, chart.Id, entry.Score, PhoenixPlate.SuperbGame, false, null, 20)));
    }

    private static User PlayerBy(Guid id) => new UserBuilder().WithId(id).WithIsPublic(id != P.Hidden).WithCountry(id == P.Countryman || id == P.Hidden || id == P.Me ? Peru : "Chile");

    private Task<WeekView> WeekAsync(bool isSignedIn = true, bool isFinished = false, string? country = Peru)
    {
        _weeks.Setup(weeks => weeks.GetPastDates(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([_lastWeekEnded]);
        _weeks.Setup(weeks => weeks.GetPastEntries(MixEnum.Phoenix2, _lastWeekEnded, It.IsAny<CancellationToken>())).ReturnsAsync(_lastWeeks.ToArray());
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { S18, D20, S21 }.Select(chart => new WeeklyTournamentChart(chart.Id, _ends)).ToArray());
        _weeks.Setup(weeks => weeks.GetEntriesWithSources(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>())).ReturnsAsync(_entries.Select(entry => (entry, ChallengeEntrySource.Official)).ToArray());
        var users = new Mock<IUserReader>();
        users.Setup(each => each.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(PlayerBy).ToArray());
        users.Setup(each => each.GetPublicUserIdsFrom(Peru, It.IsAny<CancellationToken>())).ReturnsAsync([P.Me, P.Countryman]);
        users.Setup(each => each.GetUsersAndPublicOnesFrom(Peru, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Name _, IReadOnlyCollection<Guid> ids, CancellationToken _) => ids.Union([P.Me, P.Countryman]).Select(PlayerBy).ToArray());
        var steps = new Mock<IDailyStepRepository>();
        steps.Setup(each => each.GetCurrentChart(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(_today.Count == 0 ? null : new DailyStepBoard(Daily.Id, Now, true, Now.AddDays(1)));
        steps.Setup(each => each.GetEntries(MixEnum.Phoenix2, Daily.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_today.ToArray());
        var stats = new Mock<IPlayerStatsReader>();
        stats.Setup(each => each.GetStats(MixEnum.Phoenix2, P.Me, It.IsAny<CancellationToken>())).ReturnsAsync(new PlayerStatsRecordBuilder().WithUserId(P.Me).Build());
        var charts = new Mock<IChartRepository>();
        charts.Setup(each => each.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => new[] { S21, D20, S18, Daily }.Where(chart => ids!.Contains(chart.Id)).ToArray());
        return new GetWeekHandler(_weeks.Object, steps.Object, charts.Object, users.Object, stats.Object, _circle.BuildReader(), Mock.Of<IScoreReader>(), new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())), new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(_now).Object)
            .Handle(new GetWeekQuery(MixEnum.Phoenix2, isSignedIn ? P.Me : null, isFinished ? DateOnly.FromDateTime(LastWeek.UtcDateTime) : null, isSignedIn && country != null ? Name.From(country) : (Name?)null), CancellationToken.None);
    }
}
