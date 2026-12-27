using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class RecapGroupsTests
{
    private const string Ours = "Chile";

    private static readonly IReadOnlyCollection<GroupBoard2026> NothingYet = Array.Empty<GroupBoard2026>();

    private static GroupBoards<string> Boards(params (GroupBoard2026 Board, int Place)[] ours)
    {
        return new GroupBoards<string>(18, ours.ToDictionary(own => own.Board, own => (IReadOnlyList<Standing<string>>)
            new[] { new Standing<string>("Korea", 1, 9), new Standing<string>(Ours, own.Place, 5) }));
    }

    private static Somebody[] People(params (PlayerType2026? Type, int Players)[] types)
    {
        return types.SelectMany(type => Enumerable.Range(0, type.Players).Select(_ => new Somebody(Guid.NewGuid(), type.Type)))
            .ToArray();
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void FirstAtOneThingAndSecondAtTwoItIsTheFirstPlaceAlone()
    {
        var best = Boards((GroupBoard2026.Songs, 2), (GroupBoard2026.KPop, 1), (GroupBoard2026.Days, 2))
            .BestAt(Ours, 3, NothingYet);

        Assert.True(best.IsFirst);
        Assert.Equal(new[] { GroupBoard2026.KPop }, best.Boards);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void FirstAtNoneItIsUpToThreeInTheTopThreeTheBestPlacesFirst()
    {
        var best = Boards((GroupBoard2026.BestScores, 3), (GroupBoard2026.Songs, 3), (GroupBoard2026.KPop, 2),
            (GroupBoard2026.Days, 4), (GroupBoard2026.TitleCharts, 3)).BestAt(Ours, 3, NothingYet);

        Assert.False(best.IsFirst);
        Assert.Equal(new[] { GroupBoard2026.KPop, GroupBoard2026.BestScores, GroupBoard2026.Songs }, best.Boards);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void InNoTopThreeNoBoardIsSaidAndTheOneItStandsBestAtIsShown()
    {
        var boards = Boards((GroupBoard2026.Songs, 9), (GroupBoard2026.KPop, 6));

        Assert.Empty(boards.BestAt(Ours, 3, NothingYet).Boards);
        Assert.Equal(new[] { GroupBoard2026.KPop }, boards.WhereItStandsBest(Ours));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-001")]
    public void CoOpsPassedTogetherIsOnTheListOfBoardsAndNeverOnASlide()
    {
        var boards = Boards((GroupBoard2026.CoOpsPassedTogether, 1));

        Assert.Empty(boards.BestAt(Ours, 3, NothingYet).Boards);
        Assert.Empty(boards.WhereItStandsBest(Ours));
        Assert.Equal(1, boards.PlaceOf(Ours, GroupBoard2026.CoOpsPassedTogether)!.Place);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-004")]
    public void WhatTheFlagHasSaidIsLeftOut()
    {
        var best = Boards((GroupBoard2026.KPop, 1), (GroupBoard2026.TitleCharts, 1))
            .BestAt(Ours, 2, new[] { GroupBoard2026.KPop });

        Assert.Equal(new[] { GroupBoard2026.TitleCharts }, best.Boards);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-002")]
    public void AFlagOnNoBoardHasNoPlace()
    {
        var boards = Boards((GroupBoard2026.KPop, 1));

        Assert.True(boards.IsRanked(Ours));
        Assert.False(boards.IsRanked("Peru"));
        Assert.Empty(boards.WhereItStandsBest("Peru"));
    }

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [Trait("Verifies", "Y26FLAG-003")]
    public void ItsPeopleAreWorthASlideFromTenOfAnotherType(int others, bool areThere)
    {
        var flag = new FlagSlide(Ours, People((PlayerType2026.Regular, others), (PlayerType2026.Hipster, 12), (null, 8)), 0);

        Assert.Equal(areThere, flag.MostCommonTypesBeside(PlayerType2026.Hipster).Count > 0);
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-003")]
    public void TheThreeMostCommonTypesAreNamedThePlayersOwnLeftOutAndEqualsByName()
    {
        var flag = new FlagSlide(Ours, People((PlayerType2026.WildCard, 4), (PlayerType2026.Hipster, 9), (null, 20),
            (PlayerType2026.Grinder, 5), (PlayerType2026.Trendsetter, 4), (PlayerType2026.CoolHead, 4)), 0);

        Assert.Equal(new[]
        {
            new PlayersOfAType(PlayerType2026.Grinder, 5), new PlayersOfAType(PlayerType2026.CoolHead, 4),
            new PlayersOfAType(PlayerType2026.Trendsetter, 4)
        }, flag.MostCommonTypesBeside(PlayerType2026.Hipster));
        Assert.Equal(47, flag.Players());
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [Trait("Verifies", "Y26FLAG-003")]
    public void HowManyThePlayerKnowsIsToldFromThree(int known, bool isTold)
    {
        Assert.Equal(isTold, new FlagSlide(Ours, People((PlayerType2026.Regular, 39)), known).KnowsSomeOfThem());
    }

    [Fact]
    [Trait("Verifies", "DECK-014")]
    [Trait("Verifies", "Y26FLAG-005")]
    [Trait("Verifies", "Y26FLAG-015")]
    public void WhomThePlayerKnowsWhoStandsInFrontAndWhichCommunityIsShownGoByWhatTheViewerMayRead()
    {
        var (open, hidden) = (Guid.NewGuid(), Guid.NewGuid());
        Guid Number(int number) => new(number, 0, 0, new byte[8]);
        var (first, partner, fromTheHidden, fromTheOpen, last, fromBoth) = (Number(1), Number(4), Number(5), Number(7), Number(8), Number(9));
        Guid[] everybody = [first, partner, fromTheHidden, fromTheOpen, last, fromBoth];
        static Somebody[] Of(params Guid[] people) => people.Select(person => new Somebody(person, null)).ToArray();
        var deck = new RecapDeck([])
        {
            KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [hidden] = [fromTheHidden, fromBoth], [open] = [fromTheOpen, fromBoth] },
            SongsWith = new Dictionary<Guid, int> { [partner] = 31 },
            Year = new YearSlide(new WhatHappened.TheMarathon([]), new Dictionary<KindOfYear2026, int>(), [fromTheHidden]),
            Type = new TypeSlide(PlayerType2026.Regular, [], new Dictionary<PlayerType2026, int>(), [fromTheHidden, fromBoth]),
            Flag = new FlagSlide(Ours, Of(everybody), 3),
            InTheWorld = new InTheWorld([]) { InFirstToo = everybody },
            Communities = [new CommunitySlide(hidden, Of(fromTheHidden, fromBoth), 3), new CommunitySlide(open, Of(fromTheOpen, fromBoth), 3)]
        };

        var (inside, outside, nobodys) = (deck.ForSomebodyWhoMayRead([open, hidden]), deck.ForSomebodyWhoMayRead([open]), deck.ForSomebodyWhoMayRead([]));

        Assert.Equal([[fromBoth, fromTheHidden, fromTheOpen], [fromTheOpen, fromBoth], []], new[] { inside, outside, nobodys }.Select(seen => seen.Known()));
        Assert.Equal([[fromTheHidden], [], []], new[] { inside, outside, nobodys }.Select(seen => seen.Year!.Known));
        Assert.Equal([[fromBoth, fromTheHidden], [fromBoth], []], new[] { inside, outside, nobodys }.Select(seen => seen.Type!.Known));
        Assert.Equal([3, 2, 0], new[] { inside, outside, nobodys }.Select(seen => seen.Flag!.Known));
        Assert.Equal([
            [fromBoth, fromTheHidden, fromTheOpen, partner, first, last], [fromTheOpen, fromBoth, partner, first, fromTheHidden, last],
            [partner, first, fromTheHidden, fromTheOpen, last, fromBoth]
        ], new[] { inside, outside, nobodys }.Select(seen => seen.InTheWorld!.InFirstToo));
        Assert.All(new[] { inside, outside, nobodys }, seen => Assert.Equal(seen.InTheWorld!.InFirstToo, seen.Flag!.Others.Select(one => one.Id)));
        Assert.Equal([hidden, open, null], new[] { inside, outside, nobodys }.Select(seen => seen.Community?.CommunityId));
    }

    [Fact]
    [Trait("Verifies", "Y26FLAG-005")]
    [Trait("Verifies", "Y26FLAG-010")]
    public void WhereSomeGroupsAreLeftOutTheOthersCloseTheGap()
    {
        var boards = new GroupBoards<string>(4, new Dictionary<GroupBoard2026, IReadOnlyList<Standing<string>>>
        {
            [GroupBoard2026.Songs] = [new("Hidden", 1, 90), new("Open", 2, 80), new("Another", 2, 80), new("Last", 4, 70)],
            [GroupBoard2026.KPop] = [new("Hidden", 1, .3)]
        }).Among(["Open", "Another", "Last"]);

        Assert.Equal([("Open", 1), ("Another", 1), ("Last", 3)], boards.Boards[GroupBoard2026.Songs].Select(standing => (standing.Group, standing.Place)));
        Assert.Equal((3, false), (boards.Groups, boards.IsRanked("Hidden")));
    }

    [Theory]
    [InlineData(true, Achievement2026.TacoCat, Achievement2026.FullHouse, Achievement2026.TheLastStand)]
    [InlineData(false, Achievement2026.TacoCat, Achievement2026.FullHouse)]
    [Trait("Verifies", "Y26FLAG-005")]
    public void WhatACommunityAloneGivesIsForWhoeverMayReadIt(bool mayReadTheHidden, params Achievement2026[] seen)
    {
        var (open, hidden) = (Guid.NewGuid(), Guid.NewGuid());
        var summary = new RecapSummary(false)
        {
            Achievements = new Dictionary<Achievement2026, Achieved>
            {
                [Achievement2026.TacoCat] = new(Guid.NewGuid(), null, null, 987_789),
                [Achievement2026.FullHouse] = new(null, 5, null, null) { InCommunities = [hidden, open] },
                [Achievement2026.TheLastStand] = new(Guid.NewGuid(), 4, null, null) { InCommunities = [hidden] }
            }
        };

        Assert.Equal(seen, summary.ForSomebodyWhoMayRead(mayReadTheHidden ? [open, hidden] : [open]).Achievements.Keys);
    }

    [Theory]
    [InlineData(2, null)]
    [InlineData(3, PlayerType2026.Grinder)]
    [Trait("Verifies", "Y26FLAG-004")]
    public void AnotherTypeOfTheCommunityIsWorthNamingFromThree(int grinders, PlayerType2026? named)
    {
        var community = new CommunitySlide(Guid.NewGuid(),
            People((PlayerType2026.Regular, 8), (PlayerType2026.Grinder, grinders)), 12);

        Assert.Equal(named, community.MostCommonTypeBeside(PlayerType2026.Regular)?.Type);
    }
}
