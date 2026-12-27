using System;
using System.Linq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ToolTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Uri Hook = new("https://pumbility.app/hooks/piuscores");

    private static Tool NewTool()
    {
        return Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From("Pumbility Planner"), Now);
    }

    private static Tool ListedTool()
    {
        var tool = SourcedTool();
        tool.Describe(Name.From("Pumbility Planner"), "Plans what to push next.", null, Repository);
        tool.RequestListing(makerHasDiscord: true);
        tool.Approve(Now);
        return tool;
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    [Trait("Verifies", "REVIEW-002")]
    [Trait("Verifies", "SHARE-005")]
    public void ANewToolStartsPrivateAndFullyFunctional()
    {
        var tool = NewTool();

        Assert.Equal(ToolVisibility.Private, tool.Visibility);
        Assert.Equal(WebhookMode.None, tool.WebhookMode);
        Assert.True(tool.AcceptsAllToolsShare);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void ListingWithoutADescriptionIsRefused()
    {
        var tool = NewTool();

        Assert.Throws<ToolListingException>(() => tool.RequestListing(makerHasDiscord: true));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public void ApprovalMovesAToolIntoTheDirectoryAndClearsAnyPriorRejection()
    {
        var tool = SourcedTool();
        tool.Describe(Name.From("Planner"), "Plans things.", null, Repository);
        tool.RequestListing(makerHasDiscord: true);
        tool.Reject("Needs a link.");
        tool.RequestListing(makerHasDiscord: true);
        tool.Approve(Now);

        Assert.Equal(ToolVisibility.Public, tool.Visibility);
        Assert.Equal(Now, tool.ApprovedAt);
        Assert.Null(tool.RejectionReason);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-006")]
    public void RejectionNeedsAReasonTheMakerCanActOn()
    {
        var tool = SourcedTool();
        tool.Describe(Name.From("Planner"), "Plans things.", null, Repository);
        tool.RequestListing(makerHasDiscord: true);

        Assert.Throws<ToolListingException>(() => tool.Reject("  "));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    [Trait("Verifies", "REVIEW-006")]
    public void OnlyAToolAwaitingReviewCanBeApprovedOrRejected()
    {
        Assert.Throws<ToolListingException>(() => NewTool().Approve(Now));
        Assert.Throws<ToolListingException>(() => NewTool().Reject("no"));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-007")]
    public void RenamingAListedToolSendsItBackForReview()
    {
        var tool = ListedTool();

        tool.Describe(Name.From("Something Else"), "Plans what to push next.", null, null);

        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
        Assert.Null(tool.ApprovedAt);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-007")]
    public void RewritingTheDescriptionAlsoSendsItBackForReview()
    {
        var tool = ListedTool();

        tool.Describe(Name.From("Pumbility Planner"), "Actually it does something else now.", null, null);

        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-007")]
    public void SavingAListedToolWithoutChangingWhatPlayersSeeKeepsItListed()
    {
        var tool = ListedTool();

        tool.Describe(Name.From("Pumbility Planner"), "Plans what to push next.", null, Repository);

        Assert.Equal(ToolVisibility.Public, tool.Visibility);
    }

    [Theory]
    [InlineData(WebhookMode.PlayerPing)]
    [InlineData(WebhookMode.ScorePush)]
    [InlineData(WebhookMode.None)]
    public void MovingWithinTheReadTierIsFreeEvenWithPlayersConnected(WebhookMode mode)
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);

        tool.SetWebhook(mode, Hook, 1204, hasOutboundHeader: true);

        Assert.Equal(mode, tool.WebhookMode);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-003")]
    [Trait("Verifies", "PGSESS-006")]
    public void EnteringSessionModeWithPlayersConnectedIsRefused()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);

        var error = Assert.Throws<PlayersAreConnectedException>(() =>
            tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 1204, hasOutboundHeader: true));

        Assert.Contains("1204", error.Message);
        Assert.Equal(WebhookMode.ScorePush, tool.WebhookMode);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-003")]
    [Trait("Verifies", "PGSESS-006")]
    public void EnteringSessionModeWithNobodyConnectedIsAllowed()
    {
        var tool = NewTool();

        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);

        Assert.Equal(WebhookMode.PiuGameSession, tool.WebhookMode);
        Assert.True(tool.RequiresExplicitShare);
    }

    [Fact]
    [Trait("Verifies", "PGSESS-006")]
    public void StayingInSessionModeIsNotGatedOnPlayerCount()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);

        tool.SetWebhook(WebhookMode.PiuGameSession, new Uri("https://elsewhere.example/hook"), 1204, hasOutboundHeader: true);

        Assert.Equal("https://elsewhere.example/hook", tool.WebhookUrl!.ToString());
    }

    [Fact]
    [Trait("Verifies", "PGSESS-006")]
    public void LeavingSessionModeIsAlwaysAllowed()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);

        tool.SetWebhook(WebhookMode.ScorePush, Hook, 1204, hasOutboundHeader: true);

        Assert.Equal(WebhookMode.ScorePush, tool.WebhookMode);
        Assert.False(tool.RequiresExplicitShare);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-002")]
    public void ADeliveryModeNeedsSomewhereToDeliver()
    {
        Assert.Throws<ToolWebhookModeException>(() => NewTool().SetWebhook(WebhookMode.ScorePush, null, 0, hasOutboundHeader: true));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-002")]
    public void TurningDeliveryOffClearsTheUrl()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);

        tool.SetWebhook(WebhookMode.None, Hook, 0, hasOutboundHeader: true);

        Assert.Null(tool.WebhookUrl);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-014")]
    public void MixSubscriptionsReplaceRatherThanAccumulate()
    {
        var tool = NewTool();
        tool.SetMixes(new[] { MixEnum.Phoenix, MixEnum.Phoenix2 });

        tool.SetMixes(new[] { MixEnum.FiestaEx });

        Assert.Equal(new[] { MixEnum.FiestaEx }, tool.Mixes.ToArray());
    }

    [Fact]
    [Trait("Verifies", "HOOKS-013")]
    [Trait("Verifies", "PGSESS-001")]
    public void AConfiguredButUnverifiedUrlDeliversNothing()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);

        Assert.False(tool.CanDeliver);

        tool.MarkWebhookVerified(Now);

        Assert.True(tool.CanDeliver);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    [Trait("Verifies", "HOOKS-013")]
    [Trait("Verifies", "PGSESS-001")]
    public void ChangingTheUrlClearsVerification()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        tool.MarkWebhookVerified(Now);

        tool.SetWebhook(WebhookMode.ScorePush, new Uri("https://elsewhere.example/hook"), 0,
            hasOutboundHeader: true);

        Assert.Null(tool.WebhookUrlVerifiedAt);
        Assert.False(tool.CanDeliver);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    public void ChangingModeWithTheSameUrlKeepsVerification()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        tool.MarkWebhookVerified(Now);

        tool.SetWebhook(WebhookMode.PlayerPing, Hook, 0, hasOutboundHeader: true);

        Assert.Equal(Now, tool.WebhookUrlVerifiedAt);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-013")]
    public void TurningDeliveryOffClearsVerification()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.ScorePush, Hook, 0, hasOutboundHeader: true);
        tool.MarkWebhookVerified(Now);

        tool.SetWebhook(WebhookMode.None, Hook, 0, hasOutboundHeader: true);

        Assert.Null(tool.WebhookUrlVerifiedAt);
        Assert.False(tool.CanDeliver);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-003")]
    [Trait("Verifies", "PGSESS-006")]
    public void SessionModeNeedsAnOutboundHeader()
    {
        var tool = NewTool();

        Assert.Throws<ToolWebhookModeException>(() =>
            tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: false));

        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);
        Assert.Equal(WebhookMode.PiuGameSession, tool.WebhookMode);
    }

    [Theory]
    [InlineData(WebhookMode.ScorePush)]
    [InlineData(WebhookMode.PlayerPing)]
    public void TheReadModesDoNotNeedAnOutboundHeader(WebhookMode mode)
    {
        var tool = NewTool();

        tool.SetWebhook(mode, Hook, 0, hasOutboundHeader: false);

        Assert.Equal(mode, tool.WebhookMode);
    }

    [Fact]
    public void ThereIsNothingToVerifyWithoutAUrl()
    {
        Assert.Throws<ToolWebhookModeException>(() => NewTool().MarkWebhookVerified(Now));
    }

    [Fact]
    [Trait("Verifies", "PGSESS-006")]
    public void AToolAlreadyInSessionModeCanStillBeEditedWithoutAHeader()
    {
        var tool = NewTool();
        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: true);

        tool.SetWebhook(WebhookMode.PiuGameSession, Hook, 0, hasOutboundHeader: false);

        Assert.Equal(WebhookMode.PiuGameSession, tool.WebhookMode);
    }

    private static readonly Uri Repository = new("https://github.com/errlena/pumbility-planner");

    private static Tool SourcedTool()
    {
        return Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From("Pumbility Planner"), Now,
            Repository, agreedToRulesAt: Now);
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    public void ANewToolCannotTakePlayersUntilItsMakerLinksDiscord()
    {
        var tool = NewTool();

        Assert.False(tool.CanTakePlayers(makerHasDiscord: false));
        Assert.True(tool.CanTakePlayers(makerHasDiscord: true));
    }

    [Fact]
    public void ALinkedMakersToolTakesPlayersWithNoSourcePublished()
    {
        var tool = NewTool();

        Assert.Null(tool.RepositoryUrl);
        Assert.True(tool.CanTakePlayers(makerHasDiscord: true));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-007")]
    public void ChangingTheRepositoryOfAListedToolReturnsItToReview()
    {
        var tool = ListedTool();

        tool.Describe(tool.Name, tool.Description, tool.Url,
            new Uri("https://github.com/someone-else/a-different-thing"));

        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
        Assert.Null(tool.ApprovedAt);
    }

    [Theory]
    [InlineData("https://github.com/errlena/planner", "errlena")]
    [InlineData("https://gitlab.com/errlena/planner", "errlena")]
    [InlineData("https://codeberg.org/errlena/planner/", "errlena")]
    [InlineData("https://git.example.test/errlena", "errlena")]
    [Trait("Verifies", "REVIEW-004")]
    public void TheRepositoryOwnerIsTheFirstPathSegment(string url, string expected)
    {
        var tool = Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From("Planner"), Now,
            new Uri(url), agreedToRulesAt: Now);

        Assert.Equal(expected, tool.RepositoryOwner);
    }

    [Fact]
    public void ARepositoryHostWithNoPathHasNoOwner()
    {
        var tool = Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From("Planner"), Now,
            new Uri("https://git.example.test/"), agreedToRulesAt: Now);

        Assert.Null(tool.RepositoryOwner);
    }

    [Fact]
    [Trait("Verifies", "SHARE-003")]
    public void TheGrandfatheredToolTakesPlayersWithoutALinkedDiscord()
    {
        var tool = Tool.Create(GrandfatheredTools.PiuTracker, Guid.NewGuid(),
            Name.From("PIU Tracker"), Now);

        Assert.True(tool.CanTakePlayers(makerHasDiscord: false));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void AListingOnlyToolCannotBeListedWithoutALink()
    {
        var tool = Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From("Pumpout"), Now,
            Repository, agreedToRulesAt: Now, kind: ToolKind.ListingOnly);
        tool.Describe(Name.From("Pumpout"), "A chart database.", null, Repository);

        Assert.Throws<ToolListingException>(() => tool.RequestListing(makerHasDiscord: true));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void AListingOnlyToolWithALinkCanBeListed()
    {
        var tool = Tool.Create(Guid.NewGuid(), Guid.NewGuid(), Name.From("Pumpout"), Now,
            Repository, agreedToRulesAt: Now, kind: ToolKind.ListingOnly);
        tool.Describe(Name.From("Pumpout"), "A chart database.",
            new Uri("https://pumpout.example"), Repository);

        tool.RequestListing(makerHasDiscord: true);

        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void AnIntegratedToolNeedsNoLinkToBeListed()
    {
        var tool = SourcedTool();
        tool.Describe(Name.From("Planner"), "Plans what to push next.", null, Repository);

        tool.RequestListing(makerHasDiscord: true);

        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-005")]
    public void AToolDefaultsToReadingScores()
    {
        Assert.Equal(ToolKind.Integrated, NewTool().Kind);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void AListedToolStillNeedsADescription()
    {
        var tool = SourcedTool();

        Assert.Throws<ToolListingException>(() => tool.RequestListing(makerHasDiscord: true));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void ListingNeedsASourceLink()
    {
        var tool = NewTool();
        tool.Describe(Name.From("Planner"), "Plans what to push next.", null, null);

        Assert.Throws<ToolListingException>(() => tool.RequestListing(makerHasDiscord: true));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void ListingNeedsTheMakersDiscordLinked()
    {
        var tool = NewTool();
        tool.Describe(Name.From("Planner"), "Plans what to push next.", null, Repository);

        Assert.Throws<ToolDiscordRequiredException>(() => tool.RequestListing(makerHasDiscord: false));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-003")]
    public void AnUncheckedSourceLinkIsEnoughToAskToBeListed()
    {
        var tool = NewTool();
        tool.Describe(Name.From("Planner"), "Plans what to push next.", null, Repository);

        tool.RequestListing(makerHasDiscord: true);

        Assert.Equal(ToolVisibility.PendingApproval, tool.Visibility);
    }
}
