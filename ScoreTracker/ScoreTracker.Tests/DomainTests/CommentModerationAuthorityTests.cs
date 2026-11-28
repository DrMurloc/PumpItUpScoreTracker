using System;
using System.Linq;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class CommentModerationAuthorityTests
{
    private const CommunityPermission Kit = CommunityPermission.ModerateComments;
    private const CommunityPermission NoKit = CommunityPermission.ManageUsers;

    [Theory]
    [InlineData(CommunityRole.Admin, true)]
    [InlineData(CommunityRole.Member, true)]
    [InlineData(CommunityRole.Banned, true)]
    [InlineData(null, true)]
    [InlineData(CommunityRole.Creator, false)]
    [Trait("Verifies", "CMOD-004")]
    public void TheCreatorModeratesEveryoneBelowThemselves(CommunityRole? authorRole, bool expected)
    {
        Assert.Equal(expected, CommentModerationAuthority.MayRemove(false, CommunityRole.Creator,
            CommunityPermission.None, authorRole));
    }

    [Theory]
    [InlineData(CommunityRole.Member, true)]
    [InlineData(CommunityRole.Banned, true)]
    [InlineData(null, true)]
    [InlineData(CommunityRole.Admin, false)]
    [InlineData(CommunityRole.Creator, false)]
    [Trait("Verifies", "CMOD-004")]
    public void AnAdminWithTheFlagModeratesMembersOnly(CommunityRole? authorRole, bool expected)
    {
        Assert.Equal(expected, CommentModerationAuthority.MayRemove(false, CommunityRole.Admin, Kit,
            authorRole));
    }

    [Fact]
    [Trait("Verifies", "CMOD-004")]
    public void AnAdminWithoutTheFlagModeratesNobody()
    {
        Assert.False(CommentModerationAuthority.MayRemove(false, CommunityRole.Admin, NoKit,
            CommunityRole.Member));
    }

    [Theory]
    [InlineData(CommunityRole.Member)]
    [InlineData(CommunityRole.Banned)]
    [InlineData(null)]
    [Trait("Verifies", "CMOD-004")]
    public void MembersAndOutsidersModerateNobodyWhateverFlagsTheyCarry(CommunityRole? actorRole)
    {
        Assert.False(CommentModerationAuthority.MayRemove(false, actorRole, CommunityPermission.All,
            CommunityRole.Member));
    }

    [Theory]
    [InlineData(CommunityRole.Creator)]
    [InlineData(CommunityRole.Admin)]
    [InlineData(CommunityRole.Member)]
    [InlineData(null)]
    [Trait("Verifies", "CMOD-004")]
    public void TheSiteAdminRemovesEverything(CommunityRole? authorRole)
    {
        Assert.True(CommentModerationAuthority.MayRemove(true, null, CommunityPermission.None,
            authorRole));
    }

    [Theory]
    [InlineData(CommunityRole.Admin, true)]
    [InlineData(CommunityRole.Member, true)]
    [InlineData(CommunityRole.Banned, true)]
    [InlineData(CommunityRole.Creator, false)]
    [Trait("Verifies", "CMOD-013")]
    public void TheCreatorMutesEveryoneBelowThemselves(CommunityRole? targetRole, bool expected)
    {
        Assert.Equal(expected, CommentModerationAuthority.MayMute(CommunityRole.Creator,
            CommunityPermission.None, targetRole));
    }

    [Theory]
    [InlineData(CommunityRole.Member, true)]
    [InlineData(CommunityRole.Admin, false)]
    [InlineData(CommunityRole.Creator, false)]
    [Trait("Verifies", "CMOD-013")]
    public void AnAdminWithTheFlagMutesMembersOnly(CommunityRole? targetRole, bool expected)
    {
        Assert.Equal(expected, CommentModerationAuthority.MayMute(CommunityRole.Admin, Kit, targetRole));
    }

    [Fact]
    [Trait("Verifies", "CMOD-013")]
    public void NobodyMutesSomeoneWithNoMembershipRow()
    {
        Assert.False(CommentModerationAuthority.MayMute(CommunityRole.Creator, CommunityPermission.All,
            null));
    }

    [Fact]
    [Trait("Verifies", "CMOD-013")]
    public void MuteAuthorityHasNoSiteAdminPath()
    {
        Assert.False(CommentModerationAuthority.MayMute(null, CommunityPermission.All,
            CommunityRole.Member));
    }

    [Theory]
    [InlineData(CommentReportReason.HateOrDiscrimination, true)]
    [InlineData(CommentReportReason.ThreatsOrHarassment, true)]
    [InlineData(CommentReportReason.SpamOrAdvertising, false)]
    [InlineData(CommentReportReason.OffTopic, false)]
    [InlineData(CommentReportReason.WrongInformation, false)]
    [InlineData(CommentReportReason.JustWantAttention, false)]
    [Trait("Verifies", "CMOD-002")]
    public void HateAndThreatsEscalateAndNothingElseDoes(CommentReportReason reason, bool escalates)
    {
        Assert.Equal(escalates, CommentReportRouting.EscalatesToSite(reason));
    }

    [Fact]
    [Trait("Verifies", "CMOD-002")]
    public void JustWantAttentionIsTheSiteAdminsAloneAndEveryOtherReasonReachesTheClub()
    {
        Assert.True(CommentReportRouting.IsSiteOnly(CommentReportReason.JustWantAttention));
        Assert.False(CommentReportRouting.ReachesCommunity(CommentReportReason.JustWantAttention));
        Assert.True(CommentReportRouting.ReachesSiteFromCommunity(CommentReportReason.JustWantAttention));

        foreach (var reason in Enum.GetValues<CommentReportReason>()
                     .Where(r => r != CommentReportReason.JustWantAttention))
        {
            Assert.False(CommentReportRouting.IsSiteOnly(reason));
            Assert.True(CommentReportRouting.ReachesCommunity(reason));
        }
    }
}
