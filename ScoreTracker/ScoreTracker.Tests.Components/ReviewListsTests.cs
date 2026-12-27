using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Web.Components.CommunityTools.Wires.Review;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ReviewListsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    private static ReviewLists Lists(params ToolRecord[] tools) => new(tools, []);

    [Theory]
    [Trait("Verifies", "REVIEW-009")]
    [InlineData(WebhookMode.PiuGameSession, true, true, 2, LineKind.Careful)]
    [InlineData(WebhookMode.PiuGameSession, true, false, 0, LineKind.Careful)]
    [InlineData(WebhookMode.PiuGameSession, false, false, 0, null)]
    [InlineData(WebhookMode.ScorePush, true, true, 1113, LineKind.Shared)]
    [InlineData(WebhookMode.None, true, true, 0, LineKind.Shared)]
    [InlineData(WebhookMode.None, true, false, 14, LineKind.Picked)]
    [InlineData(WebhookMode.None, true, false, 0, null)]
    [InlineData(WebhookMode.None, false, true, 0, null)]
    public void AToolStandsWhereItReads(WebhookMode mode, bool canTakePlayers, bool acceptsEverybody, int players, LineKind? line)
    {
        var tool = ToolsToReview.Tool("Step Stats") with { WebhookMode = mode, CanTakePlayers = canTakePlayers, AcceptsAllToolsShare = acceptsEverybody, ConnectedPlayers = players };

        Assert.Equal(line, new ReviewedTool(tool, null).Line);
        Assert.Null(new ReviewedTool(tool, Now).Line);
        Assert.Null(new ReviewedTool(tool with { Kind = ToolKind.ListingOnly, WebhookMode = WebhookMode.None }, null).Line);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-009")]
    public void EveryToolIsInOneListAndThoseWithMostPlayersComeFirst()
    {
        var lists = Lists(
            ToolsToReview.Tool("Stream Overlay", 23) with { AcceptsAllToolsShare = false },
            ToolsToReview.Tool("Session Mirror", 2) with { WebhookMode = WebhookMode.PiuGameSession },
            ToolsToReview.Tool("warmup-test", 1113),
            ToolsToReview.Tool("Score Cards", 14) with { AcceptsAllToolsShare = false },
            ToolsToReview.Tool("Rival Tally", 1113),
            ToolsToReview.Tool("Step Ledger", 675) with { WebhookMode = WebhookMode.PiuGameSession },
            ToolsToReview.Tool("Step Stats", 1131),
            ToolsToReview.Tool("Pad Finder") with { Kind = ToolKind.ListingOnly });

        Assert.Equal(["Step Ledger", "Session Mirror", "Stream Overlay", "Score Cards"], lists.ReadWhoConnected.Select(each => each.Tool.Name));
        Assert.Equal(["Step Stats", "Rival Tally", "warmup-test"], lists.ReadWhoeverShares.Select(each => each.Tool.Name));
        Assert.Equal(["Pad Finder"], lists.ReadNobody.Select(each => each.Tool.Name));
        Assert.Equal(8, lists.All.Count);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void TheOneRegisteredFirstWaitsInFront()
    {
        var lists = Lists(
            ToolsToReview.Waiting("Session Mirror", 900) with { CreatedAt = Now.AddDays(-20) },
            ToolsToReview.Tool("Step Stats") with { CreatedAt = Now.AddDays(-200) },
            ToolsToReview.Waiting("Pad Finder") with { CreatedAt = Now.AddDays(-80) },
            ToolsToReview.Waiting("Set Planner", 3) with { CreatedAt = Now.AddDays(-141) });

        Assert.Equal(["Set Planner", "Pad Finder", "Session Mirror"], lists.Waiting.Select(each => each.Tool.Name));
    }
}
