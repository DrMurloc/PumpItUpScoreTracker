using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartComments.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.ChartComments.Wiring;

public sealed class ChartCommentsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CommentEntity>().ToTable("ChartComment");
        modelBuilder.Entity<CommentRevisionEntity>().ToTable("ChartCommentRevision");
        modelBuilder.Entity<CommentVoteEntity>().ToTable("ChartCommentVote");
        modelBuilder.Entity<CommentConsentEntity>().ToTable("ChartCommentConsent");
        modelBuilder.Entity<CommentReportEntity>().ToTable("ChartCommentReport");
        modelBuilder.Entity<CommentRestrictionEntity>().ToTable("ChartCommentRestriction");
        modelBuilder.Entity<CommentArchiveEntity>().ToTable("ChartCommentArchive");
        modelBuilder.Entity<CommentRenderingEntity>().ToTable("ChartCommentRendering");
        modelBuilder.Entity<CommentRestrictionEntity>()
            .HasIndex(restriction => new { restriction.UserId, restriction.CommunityId })
            .IsUnique()
            .HasFilter("[LiftedAt] IS NULL");
    }
}
