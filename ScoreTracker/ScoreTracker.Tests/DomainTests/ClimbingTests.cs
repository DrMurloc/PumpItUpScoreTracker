using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ClimbingTests
{
    private readonly Dictionary<string, User> _players = new();

    private User Player(string name)
    {
        if (!_players.TryGetValue(name, out var player))
            _players[name] = player = new UserBuilder().WithName(name).Build();
        return player;
    }

    private RankedBoard Board(LeaderboardKind board, int players, params (string Name, int Place, int Gained)[] moved)
    {
        return new RankedBoard(board, Enumerable.Range(1, players).Select(place =>
        {
            var (name, _, gained) = moved.SingleOrDefault(m => m.Place == place);
            return new LeaderboardRow(place, Player(name ?? $"{board} {place:000}"), PlayerVisibility.PublicOnly,
                10_000 - place, new PlayerFigures(), place + gained);
        }).ToArray());
    }

    private static (string, LeaderboardKind, int, int)[] Climbs(params RankedBoard[] boards)
    {
        return Climbing.SinceMonday(boards)
            .Select(c => (c.Row.Player.Name.ToString(), c.Board, c.Row.Place, c.PlacesGained)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void ASmallBoardAndABigOneAreListedByPlacesGained()
    {
        Assert.Equal(new[]
            {
                ("PlayerTwentySix", LeaderboardKind.Pumbility, 40, 5), ("PlayerTwentyFive", LeaderboardKind.Hardmode, 12, 3)
            },
            Climbs(Board(LeaderboardKind.Hardmode, 30, ("PlayerTwentyFive", 12, 3)),
                Board(LeaderboardKind.Pumbility, 100, ("PlayerTwentySix", 40, 5))));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void TheOnesListedGainedTheMostForTheSizeOfTheirBoardNotTheMostPlaces()
    {
        var climbs = Climbs(
            Board(LeaderboardKind.Pumbility, 850, ("Big1", 200, 80), ("Big2", 300, 60)),
            Board(LeaderboardKind.Completion, 30, ("Small1", 5, 3), ("Small2", 20, 4)),
            Board(LeaderboardKind.Hardmode, 30, ("Small3", 5, 3), ("Small4", 20, 4)),
            Board(LeaderboardKind.CoOp, 30, ("Small5", 5, 3), ("Small6", 20, 4)));

        Assert.Equal(new[] { "Small2", "Small4", "Small6", "Small1", "Small3", "Small5" }, climbs.Select(c => c.Item1));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void APlayerWhoClimbedOnThreeBoardsIsNamedOnceForTheSteepest()
    {
        var climbs = Climbs(
            Board(LeaderboardKind.Pumbility, 100, ("PlayerThree", 50, 9), ("PlayerOne", 20, 2)),
            Board(LeaderboardKind.Completion, 20, ("PlayerThree", 10, 4)),
            Board(LeaderboardKind.WeeklyCharts, 50, ("PlayerThree", 30, 5), ("PlayerTwo", 7, 1)));

        Assert.Equal(new[]
        {
            ("PlayerThree", LeaderboardKind.Completion, 10, 4), ("PlayerOne", LeaderboardKind.Pumbility, 20, 2),
            ("PlayerTwo", LeaderboardKind.WeeklyCharts, 7, 1)
        }, climbs);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void TheThirdClimberOfABoardIsLeftOutUnlessTheyClimbedOnAnother()
    {
        var hardmode = Board(LeaderboardKind.Hardmode, 40, ("PlayerOne", 3, 8), ("PlayerTwo", 9, 6), ("PlayerThree", 20, 4));

        Assert.Equal(new[] { "PlayerOne", "PlayerTwo" }, Climbs(hardmode).Select(c => c.Item1));
        Assert.Equal(new[]
        {
            ("PlayerOne", LeaderboardKind.Hardmode, 3, 8), ("PlayerTwo", LeaderboardKind.Hardmode, 9, 6),
            ("PlayerThree", LeaderboardKind.DailyStep, 80, 1)
        }, Climbs(hardmode, Board(LeaderboardKind.DailyStep, 200, ("PlayerThree", 80, 1))));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void ATieGoesToTheHigherPlaceAndEqualGainsListTheSteeperFirst()
    {
        Assert.Equal(new[] { "Steeper", "Higher", "Lower" }, Climbs(
            Board(LeaderboardKind.Pumbility, 100, ("Lower", 60, 5)),
            Board(LeaderboardKind.Completion, 100, ("Higher", 30, 5)),
            Board(LeaderboardKind.Hardmode, 50, ("Steeper", 40, 5))).Select(c => c.Item1));
        Assert.Equal(new[] { "First", "Second" },
            Climbs(Board(LeaderboardKind.Pumbility, 100, ("First", 30, 5), ("Second", 45, 5), ("Third", 60, 5))).Select(c => c.Item1));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void SixAtMostAreListed()
    {
        var boards = new[] { LeaderboardKind.Pumbility, LeaderboardKind.Completion, LeaderboardKind.WeeklyCharts, LeaderboardKind.DailyStep }
            .Select((board, i) => Board(board, 100, ($"First{i}", 10, 9 - i), ($"Second{i}", 50, 5 - i))).ToArray();

        Assert.Equal(new[] { "First0", "First1", "First2", "First3", "Second0", "Second1" }, Climbs(boards).Select(c => c.Item1));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void WhoeverFellStayedOrIsNewHasNotClimbed()
    {
        var board = Board(LeaderboardKind.Pumbility, 30, ("PlayerOne", 9, -4), ("PlayerTwo", 10, 0));
        var withSomebodyNew = board with
        {
            Rows = board.Rows.Prepend(board.Rows[0] with { Player = Player("PlayerNew"), PlaceOnMonday = null }).ToArray()
        };

        Assert.Empty(Climbs(withSomebodyNew));
        Assert.Empty(Climbs());
    }
}
