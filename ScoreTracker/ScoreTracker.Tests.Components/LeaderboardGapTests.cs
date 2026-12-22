using Bunit;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardGapTests : ComponentTestBase
{
    [Theory]
    [InlineData(1, "1 more")]
    [InlineData(6, "6 more")]
    [InlineData(1650, "1,650 more")]
    public void TheLineSaysHowManyPlayersWereLeftOut(int players, string text)
    {
        var cut = RenderComponent<LeaderboardGap>(p => p.Add(x => x.Players, players));

        Assert.Equal(text, cut.Find(".leaderboard-gap").TextContent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NobodyLeftOutDrawsNothing(int players)
    {
        var cut = RenderComponent<LeaderboardGap>(p => p.Add(x => x.Players, players));

        Assert.Empty(cut.Markup.Trim());
    }
}
