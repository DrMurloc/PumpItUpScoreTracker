using Microsoft.EntityFrameworkCore;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Communities.Wiring;

public sealed class CommunitiesModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CommunityEntity>().ToTable("Community");
        modelBuilder.Entity<CommunityChannelEntity>().ToTable("CommunityChannel");
        modelBuilder.Entity<CommunityInviteCodeEntity>().ToTable("CommunityInviteCode");
        modelBuilder.Entity<CommunityMembershipEntity>().ToTable("CommunityMembership");
        modelBuilder.Entity<CommunityHighlightEntity>().ToTable("CommunityHighlight");
        modelBuilder.Entity<DiscordFeedSubscriptionEntity>().ToTable("DiscordFeedSubscription");
        modelBuilder.Entity<CommunityDiscordServerEntity>().ToTable("CommunityDiscordServer");
        modelBuilder.Entity<CommunityTitleRoleEntity>().ToTable("CommunityTitleRole");
        modelBuilder.Entity<CommunityDiscordGrantEntity>().ToTable("CommunityDiscordGrant");
        modelBuilder.Entity<CommunityDiscordOptOutEntity>().ToTable("CommunityDiscordOptOut");
    }
}
