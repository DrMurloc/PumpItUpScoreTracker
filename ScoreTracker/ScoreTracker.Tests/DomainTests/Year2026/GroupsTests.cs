using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class GroupsTests
{
    private static readonly Guid ExampleCrew = Guid.NewGuid();
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;
    private static readonly Chart[] Songs = AMadeUpYear.Charts(400, 17);
    private static readonly Chart Slam = new ChartBuilder().WithSongName("Slam").WithLevel(18).Build();

    private static RecapPlayerBuilder From(string flag, int plays = 1, int from = 0)
    {
        return new RecapPlayerBuilder().From(flag).Played(AMadeUpYear.Plays(plays, i => Songs[(from + i) % Songs.Length]).InSessionsOf(400));
    }

    private static RecapPlayer[] Five(string flag, int plays = 1, int from = 0)
    {
        return Enumerable.Range(0, 5).Select(_ => From(flag, plays, from).Build()).ToArray();
    }

    private static GroupBoards<string> FlagsOf(params RecapPlayer[] players)
    {
        return new EverybodyBuilder().With(players).WorkedOut().Shared.Flags;
    }

    private static double? FigureOf(GroupBoards<string> flags, GroupBoard2026 board, string flag = "Peru")
    {
        return flags.PlaceOf(flag, board)?.Figure;
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-010")]
    public void AGroupIsRankedWithFivePlayersWhoHaveADatedPlayOnPhoenix2()
    {
        var watchers = Enumerable.Range(0, 40).Select(_ => new RecapPlayerBuilder().From("Peru").Passed(Slam)
            .Played(Slam, Evening, false).Played(Slam, Evening, mix: MixEnum.Phoenix).Build()).ToArray();
        var four = Five("Peru").Take(4).ToArray();
        (RecapShared Shared, IReadOnlyDictionary<Guid, Recap> Recaps) With(params RecapPlayer[] fifth) => new EverybodyBuilder()
            .With([.. watchers, .. four, .. fifth]).WithACommunity(ExampleCrew, [.. watchers, .. four, .. fifth]).WorkedOut();

        Assert.Equal((0, 0), (With().Shared.Flags.Groups, With().Shared.Communities.Groups));
        Assert.False(With(From("Peru").AsSecondAccountOf(four[0].Id)).Shared.Flags.IsRanked("Peru"));
        Assert.True(With(From("Peru")).Shared.Flags.IsRanked("Peru"));
        Assert.True(With(From("Peru")).Shared.Communities.IsRanked(ExampleCrew));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-010")]
    public void EqualFiguresShareTheBetterPlace()
    {
        var flags = FlagsOf([.. Five("Peru", 3), .. Five("Korea", 3), .. Five("Spain", 2)]);

        Assert.Equal([1, 1, 3], new[] { "Peru", "Korea", "Spain" }.Select(flag => flags.PlaceOf(flag, GroupBoard2026.Songs)!.Place));
        Assert.Equal(3, flags.Groups);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public void ABestScoreCountsHoweverItWasRecordedAndAFirstPassTakesADateFromAnOfficialImport()
    {
        var uploaded = new RecapPlayerBuilder().From("Peru").Passed(Slam, 990_000)
            .Played([new RecapPlayBuilder().On(Slam).At(Evening.AddDays(-20)).SentByATool()]).Build();
        var first = new RecapPlayerBuilder().From("Korea").Played(Slam, Evening.AddDays(-9)).Passed(Slam, 950_000).Build();
        var tied = new RecapPlayerBuilder().From("Spain").Played(Slam, Evening.AddDays(9)).Passed(Slam, 990_000).Build();

        var flags = FlagsOf([.. Five("Peru"), .. Five("Korea", from: 1), .. Five("Spain", from: 2), uploaded, first, tied]);

        Assert.Equal([1, 0, 1], new[] { "Peru", "Korea", "Spain" }.Select(flag => FigureOf(flags, GroupBoard2026.BestScores, flag)!.Value));
        Assert.Equal([1, 2, 1], new[] { "Peru", "Korea", "Spain" }.Select(flag => FigureOf(flags, GroupBoard2026.FirstPasses, flag)!.Value));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public void AWorldBoardAndACoOpCountOnceForAGroup()
    {
        var (one, other) = (Guid.NewGuid(), Guid.NewGuid());
        var coOps = AMadeUpYear.Charts(3, 2, ChartType.CoOp);

        var flags = FlagsOf([.. Five("Peru"), From("Peru").OnWorldBoards(one, other).Passed(coOps.Take(2)),
            From("Peru").OnWorldBoards(other).Passed(coOps.Skip(1))]);

        Assert.Equal(2, FigureOf(flags, GroupBoard2026.WorldBoards));
        Assert.Equal(3, FigureOf(flags, GroupBoard2026.CoOpsPassedTogether));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public void ARunOfDaysIsAnybodysAndForAFlagPhoenixSinceJulyCountsToo()
    {
        RecapPlayer PlayingOn(int day, MixEnum mix = MixEnum.Phoenix2) => new RecapPlayerBuilder().From("Peru")
            .Played(Slam, Evening.AddDays(day), mix: mix).Build();
        RecapPlayer[] players = [PlayingOn(0), PlayingOn(1), PlayingOn(1), PlayingOn(2), PlayingOn(9), PlayingOn(10),
            PlayingOn(3, MixEnum.Phoenix)];
        var tooEarly = new RecapPlayerBuilder().From("Korea").Played(Slam, new DateTimeOffset(2026, 6, 30, 12, 0, 0, TimeSpan.Zero),
            mix: MixEnum.Phoenix).Played(Slam, new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero), mix: MixEnum.Phoenix);

        var shared = new EverybodyBuilder().With([.. players, .. Five("Korea"), tooEarly]).WithACommunity(ExampleCrew, players)
            .WorkedOut().Shared;

        Assert.Equal(4, FigureOf(shared.Flags, GroupBoard2026.DaysInARow));
        Assert.Equal(1, FigureOf(shared.Flags, GroupBoard2026.DaysInARow, "Korea"));
        Assert.Equal(3, shared.Communities.PlaceOf(ExampleCrew, GroupBoard2026.DaysInARow)!.Figure);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public void PerPlayerIsThePlayerInTheMiddleOrHalfwayBetweenTwo()
    {
        RecapPlayer With(int perfectGames, int songs, int days) => new RecapPlayerBuilder().From("Peru")
            .Played(Enumerable.Range(0, songs).Select(i => new RecapPlayBuilder().On(Songs[i]).At(Evening.AddDays(i % days).AddMinutes(i)).Build()))
            .Passed(Songs.Take(perfectGames), 1_000_000).Build();

        var five = new[] { With(0, 1, 1), With(1, 2, 1), With(7, 9, 3), With(9, 40, 7), With(12, 60, 8) };
        Assert.Equal([7, 9, 3], FiguresOf(FlagsOf(five)));
        Assert.Equal([4, 5.5, 2], FiguresOf(FlagsOf([.. five, With(0, 1, 1)])));

        static double[] FiguresOf(GroupBoards<string> flags) => new[]
        {
            GroupBoard2026.PerfectGames, GroupBoard2026.Songs, GroupBoard2026.Days
        }.Select(board => FigureOf(flags, board)!.Value).ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public void PassesAtTwentyFourAndUpAreEverybodysAddedUpEvenWhenMostHaveNone()
    {
        var hard = AMadeUpYear.Charts(2, 24);
        var tooEasy = AMadeUpYear.Charts(3, 23);
        var withoutADatedPlay = new RecapPlayerBuilder().From("Peru").Passed(hard).Build();

        var flags = FlagsOf([.. Five("Peru"), From("Peru").Passed(hard).Passed(tooEasy), From("Peru").Passed(hard[0]), withoutADatedPlay]);

        Assert.Equal(3, FigureOf(flags, GroupBoard2026.HardPasses));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    [Trait("Verifies", "Y26FLAG-012")]
    public void TheOtherBoardsAreAnAverageOfTheFiveOrMoreItCanBeMeasuredFor()
    {
        var coOp = AMadeUpYear.Charts(1, 2, ChartType.CoOp)[0];
        RecapPlayer Playing(int plays, int coOps) => new RecapPlayerBuilder().From("Peru")
            .Played(AMadeUpYear.Plays(plays, i => i < coOps ? coOp : Songs[i]).InSessionsOf(20)).Build();
        var four = new[] { Playing(50, 5), Playing(50, 10), Playing(50, 0), Playing(100, 30) };

        var tooFew = FlagsOf([.. four, .. Enumerable.Range(0, 5).Select(_ => Playing(49, 49))]);
        var enough = FlagsOf([.. four, .. Enumerable.Range(0, 5).Select(_ => Playing(49, 49)), Playing(50, 0)]);

        Assert.True(tooFew.IsRanked("Peru"));
        Assert.Null(FigureOf(tooFew, GroupBoard2026.CoOps));
        Assert.Equal(.12, FigureOf(enough, GroupBoard2026.CoOps)!.Value, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-011")]
    public void OldScoresBeatenIsTheShareOfRematchesWonForPlayersWithTwenty()
    {
        RecapPlayer Winning(int won, int rematches) => From("Peru").Passed(Songs.Take(rematches), 940_000, MixEnum.Phoenix)
            .Passed(Songs.Take(won), 950_000).Passed(Songs.Skip(won).Take(rematches - won), 930_000)
            .Passed(Songs.Skip(100).Take(9), 900_000).Passed(Songs.Skip(100).Take(9), 900_000, MixEnum.Phoenix).Build();

        var flags = FlagsOf([.. Enumerable.Range(0, 5).Select(i => Winning(4 * i, 20)), Winning(19, 19)]);

        Assert.Equal((0 + .2 + .4 + .6 + .8) / 5, FigureOf(flags, GroupBoard2026.OldScoresBeaten)!.Value, 9);
        Assert.Null(FigureOf(FlagsOf([.. Enumerable.Range(0, 4).Select(i => Winning(4 * i, 20)), Winning(19, 19)]), GroupBoard2026.OldScoresBeaten));
    }

    [Theory]
    [Trait("Verifies", "Y26FLAG-011")]
    [InlineData(GroupBoard2026.WeeklyCharts, .5)]
    [InlineData(GroupBoard2026.TitleCharts, .1)]
    [InlineData(GroupBoard2026.KPop, .2)]
    [InlineData(GroupBoard2026.FullSongsAndRemixes, .3)]
    [InlineData(GroupBoard2026.SongsFromBeforeFiesta, .4)]
    [InlineData(GroupBoard2026.NewCharts, 1)]
    public void AShareBoardAveragesWhatItsBadgeMeasures(GroupBoard2026 board, double figure)
    {
        var title = new ChartBuilder().WithSongName("Slam").WithLevel(18).Build();
        var kPop = AMadeUpYear.Charts(10, 9, song: "Nxde").Select(chart => chart with { Song = chart.Song with { Channel = Channel.KPop } }).ToArray();
        var full = AMadeUpYear.Charts(15, 9, song: "Full").Select(chart => chart with { Song = chart.Song with { Type = SongType.FullSong } }).ToArray();
        var old = AMadeUpYear.Charts(20, 9, song: "Old").Select(chart => chart with { OriginalMix = MixEnum.Extra }).ToArray();
        Chart[] charts = [.. AMadeUpYear.Charts(5, 18).Select(chart => chart with { Song = title.Song }), .. kPop, .. full, .. old];
        var players = Enumerable.Range(0, 5).Select(_ => new RecapPlayerBuilder().From("Peru")
            .SeenWhole(AMadeUpYear.Plays(50, i => charts[i]).Select(play => play.Judged()).InSessionsOf(25, daysApart: 7)).Build()).ToArray();

        var shared = new EverybodyBuilder().With(players).WithAWeeklyChart(new DateOnly(2026, 9, 21), charts[0])
            .WithAWeeklyChart(new DateOnly(2026, 9, 28), Songs[0]).WorkedOut().Shared;

        Assert.Equal(figure, FigureOf(shared.Flags, board)!.Value, 9);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-013")]
    public void FirstPlacesAreNamedInTheOrderOfTheBoardsAndTheCoOpsPassedTogetherNever()
    {
        var firstAt = new HashSet<GroupBoard2026>
        {
            GroupBoard2026.PlayedTogether, GroupBoard2026.KPop, GroupBoard2026.Songs, GroupBoard2026.FirstPasses, GroupBoard2026.CoOpsPassedTogether
        };
        var boards = new GroupBoards<string>(9, Enum.GetValues<GroupBoard2026>().ToDictionary(board => board,
            board => (IReadOnlyList<Standing<string>>)[new Standing<string>("Peru", firstAt.Contains(board) ? 1 : 2, 1)]));

        Assert.Equal([GroupBoard2026.FirstPasses, GroupBoard2026.Songs, GroupBoard2026.KPop], boards.BestAt("Peru", 3, []).Boards);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-014")]
    public void EveryFlagIsTopThreeAtSomethingOnlyWhileThatIsSoAndHavingNoneOfSomethingIsNoPlace()
    {
        RecapPlayer[] Flag(string flag, int times) => Enumerable.Range(0, 5).Select(player => new RecapPlayerBuilder().From(flag)
            .Played(Enumerable.Range(0, 60 * times).Select(i => new RecapPlayBuilder().On(Songs[i % (30 * times)])
                .At(Evening.AddDays(i % (3 * times)).AddMinutes(3 * i).AddSeconds(player)).Build()))
            .OnWorldBoards(Enumerable.Range(0, times).Select(_ => Guid.NewGuid()).ToArray())
            .Passed(Songs.Take(times), 1_000_000).Build()).ToArray();
        RecapPlayer[] three = [.. Flag("Peru", 4), .. Flag("Korea", 4), .. Flag("Spain", 4)];
        RecapPlayer[] fourth = [.. Enumerable.Range(0, 6).Select(_ => new RecapPlayerBuilder().From("Chile")
            .Played(Slam, Evening, isBroken: true).Build())];

        Assert.True(FlagsOf(three).EveryGroupIsTopThreeAtSomething);
        var all = FlagsOf([.. three, .. fourth]);
        Assert.Equal((1, 0), (all.PlaceOf("Chile", GroupBoard2026.HardPasses)!.Place, all.PlaceOf("Chile", GroupBoard2026.HardPasses)!.Figure));
        Assert.Empty(all.BestAt("Chile", 3, []).Boards);
        Assert.False(all.EveryGroupIsTopThreeAtSomething);
        Assert.False(FlagsOf().EveryGroupIsTopThreeAtSomething);
    }

    private static RecapPlayerBuilder Finishing(int from, int songs)
    {
        return new RecapPlayerBuilder().Played(Enumerable.Range(from, songs).Select(i => new RecapPlayBuilder().On(Songs[i])
            .At(Evening.AddMinutes(3 * i)).Build()));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-015")]
    public void TheCommunityOfThePeopleTheyDanceWithIsShown()
    {
        var player = Finishing(0, 31).Build();
        var crowd = Enumerable.Range(0, 9).Select(_ => From("Peru", from: 300).Build()).ToArray();
        var crew = new[] { Finishing(0, 20).Build(), Finishing(20, 11).Build() };
        CommunitySlide Shown(params RecapPlayer[] dancing) => new EverybodyBuilder().With([player, .. crowd, .. dancing])
            .WithACommunityOf([player, .. crowd]).WithACommunity(ExampleCrew, [player, .. dancing]).WorkedOut().Recaps[player.Id].Deck.Community!;

        Assert.Equal((ExampleCrew, 3), (Shown(crew).CommunityId, Shown(crew).Players));
        Assert.Equal(crew.Select(one => one.Id).Order(), Shown(crew).Others.Select(one => one.Id));
        Assert.Equal(10, Shown(From("Peru", from: 350)).Players);
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "Y26FLAG-005")]
    [Trait("Verifies", "Y26FLAG-010")]
    [Trait("Verifies", "Y26FLAG-015")]
    public void WhoeverMayNotReadACommunityGetsEveryRecapAsIfItWereNotThere()
    {
        var secret = Guid.NewGuid();
        RecapPlayer Dancing(int songs, bool triesSlam) => Finishing(0, songs).From("Peru").Passed(Songs.Take(songs)).InFirst(Songs[0], 9, Evening)
            .Played(triesSlam ? [new RecapPlayBuilder().On(Slam).At(Evening.AddHours(4)).Failed()] : []).Build();
        var player = Finishing(0, 31).From("Peru").Played(Slam, Evening.AddHours(5)).Passed(Slam).Passed(Songs[0])
            .InFirst(Songs[0], 9, Evening).OnWorldBoards(Songs[0].Id).Build();
        RecapPlayer[] inSecret = [player, .. Enumerable.Range(20, 5).Select(songs => Dancing(songs, true))];
        RecapPlayer[] inCrew = [player, inSecret[1], .. Enumerable.Range(1, 4).Select(songs => Dancing(songs, false))];
        RecapPlayer[] everybody = [.. inSecret.Union(inCrew), Dancing(12, true), From("Peru", 9, 200).Build()];
        (RecapShared Shared, IReadOnlyDictionary<Guid, Recap> Recaps) WithCommunities(params (Guid Id, RecapPlayer[] Members)[] communities) => communities
            .Aggregate(new EverybodyBuilder().With(everybody), (all, community) => all.WithACommunity(community.Id, community.Members)).WorkedOut();
        var (there, notThere) = (WithCommunities((ExampleCrew, inCrew), (secret, inSecret)), WithCommunities((ExampleCrew, inCrew)));

        Assert.All(everybody, one => Assert.Equal(SeenBy(notThere, one, ExampleCrew), SeenBy(there, one, ExampleCrew)));
        Assert.All(inSecret, one => Assert.NotEqual(SeenBy(notThere, one, ExampleCrew, secret), SeenBy(there, one, ExampleCrew, secret)));
        var seen = there.Recaps[player.Id].Deck.ForSomebodyWhoMayRead([ExampleCrew, secret]);
        Assert.Equal((secret, true, true), (seen.Community!.CommunityId, seen.Flag!.Known > 5, seen.InTheWorld!.InFirstToo.Count > 5));
        Assert.Equal([secret], there.Recaps[player.Id].Summary.Achievements[Achievement2026.TheLastStand].InCommunities);

        static string SeenBy((RecapShared Shared, IReadOnlyDictionary<Guid, Recap> Recaps) all, RecapPlayer player, params Guid[] readable)
        {
            var (_, summary, deck) = all.Recaps[player.Id];
            return string.Join('\n', RecapJson.Write(deck.ForSomebodyWhoMayRead(readable)), RecapJson.Write(all.Shared.Communities.Among(readable)),
                string.Join(',', summary.ForSomebodyWhoMayRead(readable).Achievements.Keys.Order()));
        }
    }

    [Theory]
    [Trait("Verifies", "Y26FLAG-016")]
    [InlineData(5, 3, 60, true)]
    [InlineData(5, 3, 61, false)]
    [InlineData(5, 2, 60, false)]
    [InlineData(4, 3, 60, false)]
    public void NobodyThereDoesItMoreThanThem(int players, int ofTheirType, int coOpsOfTheOther, bool nobody)
    {
        var coOps = AMadeUpYear.Charts(1, 2, ChartType.CoOp);
        var charts = Enumerable.Range(0, 100).Select(i => AMadeUpYear.Charts(1, 15 + i % 4, i % 8 < 4 ? ChartType.Single : ChartType.Double,
            $"Song {i}")[0]).ToArray();
        var arrived = 0;
        RecapPlayer PlayingCoOps(int count) => new RecapPlayerBuilder().Played(AMadeUpYear.Plays(100, i => i % 5 < 3 && i / 5 * 3 + i % 5 < count
            || i >= 100 - Math.Max(0, count - 60) ? coOps[0] : charts[i]).InSessionsOf(20, Evening.AddSeconds(3 * arrived++))).Build();
        var player = PlayingCoOps(60);
        RecapPlayer[] crew = [player, .. Enumerable.Range(0, ofTheirType - 1).Select(i => PlayingCoOps(i == 0 ? coOpsOfTheOther : 55)),
            .. Enumerable.Range(0, players - ofTheirType).Select(_ => PlayingCoOps(0))];
        var bystanders = Enumerable.Range(0, 60).Select(_ => PlayingCoOps(0)).ToArray();

        var (_, recaps) = new EverybodyBuilder().With([.. crew, .. bystanders]).WithACommunity(ExampleCrew, crew).WorkedOut();

        Assert.Equal((PlayerType2026.PartyPlayer, Badge2026.WhosGotPlayer2),
            (recaps[player.Id].Summary.Type, recaps[player.Id].Summary.BehindTheType));
        Assert.Equal(nobody, recaps[player.Id].Deck.Community!.NobodyDoesItMore);
    }
}
