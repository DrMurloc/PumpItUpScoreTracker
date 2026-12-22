using System.Collections.Generic;
using System.Linq;
using ScoreTracker.OfficialMirror.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SeenPlayersTests
{
    private static readonly BoardDimension[] Boards =
    {
        new(7, LeaderboardTypes.Chart, "Kugutsu D26", null, "Double", 26),
        new(8, LeaderboardTypes.Rating, "PUMBILITY", null, null, null)
    };

    private static PlacementRow Row(int playerId) => new(7, playerId, 1, 990_000);
    private static PlacementRow Ranked(int playerId) => new(8, playerId, 1, 15_000);

    [Fact]
    public void OnlyPlayersMissingFromLastWeekNeedChecking()
    {
        var current = new[] { Row(1), Row(2), Row(2), Row(3) };

        var toCheck = SeenPlayers.ToCheck(Boards, current, new[] { Row(1), Row(4) });

        Assert.Equal(new[] { 2, 3 }, toCheck.OrderBy(id => id));
    }

    [Fact]
    public void WithNoPreviousWeekEveryPlayerNeedsChecking()
    {
        var toCheck = SeenPlayers.ToCheck(Boards, new[] { Row(1), Row(2) }, null);

        Assert.Equal(new[] { 1, 2 }, toCheck.OrderBy(id => id));
    }

    [Fact]
    public void TheSeenSetIsLastWeekPlusWhatEarlierWeeksHold()
    {
        var seen = SeenPlayers.Combine(Boards, new[] { Row(1) }, new HashSet<int> { 3 });

        Assert.Equal(new[] { 1, 3 }, seen.OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "OFFICIAL-009")]
    public void APlaceInTheRankingAloneNeitherCountsAsSeenNorNeedsChecking()
    {
        var current = new[] { Row(1), Ranked(1), Ranked(2) };
        var lastWeek = new[] { Ranked(1), Ranked(2) };

        Assert.Equal(new[] { 1 }, SeenPlayers.ToCheck(Boards, current, lastWeek));
        Assert.Empty(SeenPlayers.Combine(Boards, lastWeek, new HashSet<int>()));
    }
}
