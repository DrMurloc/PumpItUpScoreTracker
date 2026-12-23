using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardAddressTests
{
    private const string Rankings = "/Leaderboards/Rankings";

    private static LeaderboardAddress Of(string pathAndQuery)
    {
        return LeaderboardAddress.Of("https://example.com" + pathAndQuery);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?b=comp")]
    [InlineData("?b=hard&t=sng&l=official&find=neon&page=2")]
    [InlineData("?t=sng&who=rivals")]
    [InlineData("?t=dbl&who=country&find=rivalt")]
    [InlineData("?community=Caf%C3%A9%20%26%20Crew&page=3")]
    [Trait("Verifies", "BOARDS-004")]
    [Trait("Verifies", "BOARDS-007")]
    [Trait("Verifies", "BOARDS-008")]
    public void AnAddressReadsBackAsItself(string query)
    {
        Assert.Equal(Rankings + query, Of(Rankings + query).ToString());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-007")]
    public void AnAddressNamesTheBoardTheCrowdTheSearchAndThePage()
    {
        var address = Of(Rankings + "?B=COMP&T=SNG&community=Example Crew&find= Neon &page=2");

        Assert.Equal(("comp", "sng", "Neon", 2), (address.Board, address.Pool, address.Find, address.Page));
        Assert.Equal(new LeaderboardFilter(LeaderboardCrowd.Community, Name.From("Example Crew")), address.Filter);
        Assert.Equal(new LeaderboardFilter(LeaderboardCrowd.Rivals), Of(Rankings + "?who=Rivals").Filter);
        Assert.Equal(new LeaderboardFilter(LeaderboardCrowd.Country), Of(Rankings + "?who=country").Filter);
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, Rankings)]
    [InlineData(LeaderboardKind.SinglesPumbility, Rankings + "?t=sng")]
    [InlineData(LeaderboardKind.DoublesPumbility, Rankings + "?t=dbl")]
    [InlineData(LeaderboardKind.Hardmode, Rankings + "?b=hard")]
    [InlineData(LeaderboardKind.SinglesHardmode, Rankings + "?b=hard&t=sng")]
    [InlineData(LeaderboardKind.DoublesHardmode, Rankings + "?b=hard&t=dbl")]
    [Trait("Verifies", "BOARDS-004")]
    public void EachPoolsBoardHasAnAddressOfItsOwn(LeaderboardKind board, string address)
    {
        Assert.Equal(address, RankingBoards.AddressOf(board));
    }

    [Theory]
    [InlineData("?find=")]
    [InlineData("?find=%20&page=first&who=nobody&community=")]
    [InlineData("?page=1&who=everyone")]
    [Trait("Verifies", "BOARDS-008")]
    public void AnEmptySearchOrNonsenseIsTheWholeBoardFromItsFirstPage(string query)
    {
        Assert.Equal(new LeaderboardAddress(Rankings), Of(Rankings + query));
    }
}
