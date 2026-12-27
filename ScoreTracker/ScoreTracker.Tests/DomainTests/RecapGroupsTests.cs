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
    public void WhoeverIsKnownFromACommunityOneMayNotReadIsNamedNowhereForItNorStandsInFront()
    {
        var (open, hidden) = (Guid.NewGuid(), Guid.NewGuid());
        Guid Number(int number) => new(number, 0, 0, new byte[8]);
        var (first, fromTheHidden, last, fromBoth) = (Number(1), Number(5), Number(8), Number(9));
        var kinds = new Dictionary<KindOfYear2026, int>();
        var types = new Dictionary<PlayerType2026, int>();
        var deck = new RecapDeck([])
        {
            Known = [fromTheHidden, fromBoth],
            KnownFrom = new Dictionary<Guid, IReadOnlyList<Guid>> { [open] = [fromBoth], [hidden] = [fromBoth, fromTheHidden] },
            Year = new YearSlide(new WhatHappened.TheMarathon([]), kinds, [fromTheHidden]),
            Type = new TypeSlide(PlayerType2026.Regular, [], types, [fromTheHidden, fromBoth]),
            Flag = new FlagSlide(Ours, [new(fromTheHidden, null), new(fromBoth, null), new(last, null), new(first, null)], 2),
            InTheWorld = new InTheWorld([]) { InFirstToo = [fromTheHidden, fromBoth, last, first] },
            Community = new CommunitySlide(hidden, [new(fromTheHidden, PlayerType2026.Grinder), new(fromBoth, null)], 3)
        };

        var seen = deck.ForSomebodyWhoMayRead([open]);

        Assert.Same(deck, deck.ForSomebodyWhoMayRead([hidden, open]));
        Assert.Equal([[fromBoth], [], [fromBoth]], new[] { seen.Known, seen.Year!.Known, seen.Type!.Known });
        Assert.Equal([fromBoth, first, fromTheHidden, last], seen.Flag!.Others.Select(one => one.Id));
        Assert.Equal([fromBoth, first, fromTheHidden, last], seen.InTheWorld!.InFirstToo);
        Assert.Equal([Somebody.Unnamed(PlayerType2026.Grinder), Somebody.Unnamed(null)], seen.Community!.Others);
        Assert.Equal(new[] { fromBoth, first, last, fromTheHidden }.ToHashSet(), seen.EverybodyInIt().ToHashSet());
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
