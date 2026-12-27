using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CommunityBoardTests
{
    private static PlayerStatsRecord Rated(double pumbility, int passes = 50)
    {
        return new PlayerStatsRecordBuilder().WithPumbility(pumbility, pumbility - 100, pumbility - 200)
            .WithPasses(passes).Build();
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-008")]
    public void APlaceAWeekAgoIsTheOneWithoutTheWeeksRise()
    {
        var members = new[] { Rated(18_000), Rated(17_000), Rated(16_100), Rated(15_900), Rated(15_800) };
        var six = members[2].UserId;

        var board = CommunityBoard.Rank(PumbilityPool.Total, members,
            id => id == six ? new PumbilityRise(400, 0, 0) : PumbilityRise.None);

        var row = board.Single(player => player.UserId == six);
        Assert.Equal((3, 5, 400d), (row.Place, row.PlaceAWeekAgo, row.Rose));
        Assert.Equal(new[] { 1, 2, 5, 3, 4 }, board.Select(player => player.PlaceAWeekAgo));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-008")]
    public void WhoeverHadTheSameAWeekAgoHasntMoved()
    {
        var members = new[] { Rated(300), Rated(200) };

        var board = CommunityBoard.Rank(PumbilityPool.Total, members,
            id => new PumbilityRise(members.Single(player => player.UserId == id).SkillRating, 0, 0));

        Assert.All(board, player => Assert.Equal(player.Place, player.PlaceAWeekAgo));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-008")]
    public void SinglesAndDoublesGoByTheirOwnRise()
    {
        var members = new[] { Rated(16_000), Rated(15_900) };
        var rise = new Dictionary<Guid, PumbilityRise> { [members[0].UserId] = new(0, 300, 0), [members[1].UserId] = PumbilityRise.None };

        Assert.Equal(new[] { 1, 2 }, CommunityBoard.Rank(PumbilityPool.Total, members, id => rise[id]).Select(p => p.PlaceAWeekAgo));
        Assert.Equal(new[] { 2, 1 }, CommunityBoard.Rank(PumbilityPool.Singles, members, id => rise[id]).Select(p => p.PlaceAWeekAgo));
        Assert.Equal(new[] { 1, 2 }, CommunityBoard.Rank(PumbilityPool.Doubles, members, id => rise[id]).Select(p => p.PlaceAWeekAgo));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-008")]
    public void OnlyABoardWhoseRiseIsKeptHasAWeekAgo()
    {
        Assert.Equal(new[] { PumbilityPool.Total, PumbilityPool.Singles, PumbilityPool.Doubles },
            CommunityBoard.WithAWeekAgo(MixEnum.Phoenix2));
        Assert.Equal(new[] { PumbilityPool.Total }, CommunityBoard.WithAWeekAgo(MixEnum.Phoenix));
        Assert.Empty(CommunityBoard.WithAWeekAgo(MixEnum.XX));
    }

    [Fact]
    public void WhoeverHasNoScoresYetIsOnNoBoard()
    {
        var (you, newcomer) = (Rated(16_000), Rated(0, passes: 0));

        Assert.Equal((1, 1), (CommunityBoard.PlaceOf(you.UserId, new[] { newcomer, you })!.Place,
            CommunityBoard.PlaceOf(you.UserId, new[] { newcomer, you })!.Of));
        Assert.Null(CommunityBoard.PlaceOf(newcomer.UserId, new[] { newcomer, you }));
    }
}
