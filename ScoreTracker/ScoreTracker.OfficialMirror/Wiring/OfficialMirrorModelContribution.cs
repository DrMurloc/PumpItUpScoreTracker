using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;

namespace ScoreTracker.OfficialMirror.Wiring;

public sealed class OfficialMirrorModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {

        var leaderboard = modelBuilder.Entity<OfficialLeaderboardEntity>().ToTable("OfficialLeaderboard");
        leaderboard.HasIndex(e => new { e.MixId, e.LeaderboardType, e.Name }).IsUnique();
        leaderboard.HasIndex(e => e.ChartId);

        var player = modelBuilder.Entity<OfficialPlayerEntity>().ToTable("OfficialPlayer");
        player.HasIndex(e => new { e.MixId, e.Username }).IsUnique();
        player.HasIndex(e => e.UserId);


        var snapshot = modelBuilder.Entity<OfficialLeaderboardSnapshotEntity>()
            .ToTable("OfficialLeaderboardSnapshot");
        snapshot.HasIndex(e => new { e.MixId, e.CompletedAt });

        var placement = modelBuilder.Entity<OfficialLeaderboardPlacementEntity>()
            .ToTable("OfficialLeaderboardPlacement");
        placement.HasKey(e => new { e.SnapshotId, e.LeaderboardId, e.Place, e.PlayerId });
        placement.HasIndex(e => new { e.PlayerId, e.SnapshotId })
            .IncludeProperties(e => new { e.LeaderboardId, e.Place, e.Score, e.IsSupplemented });
        placement.Property(e => e.Score).HasPrecision(9, 2);

        modelBuilder.Entity<OfficialHardmodeRatingEntity>().ToTable("OfficialHardmodeRating");

        modelBuilder.Entity<OfficialChartPopularityEntity>().ToTable("OfficialChartPopularity")
            .HasKey(e => new { e.SnapshotId, e.ChartId });

        modelBuilder.Entity<OfficialBoardRecordEntity>().ToTable("OfficialBoardRecord");

        modelBuilder.Entity<OfficialFolderRecordEntity>().ToTable("OfficialFolderRecord")
            .HasKey(e => new { e.MixId, e.ChartType, e.Level });

        var highlight = modelBuilder.Entity<OfficialWeeklyHighlightEntity>().ToTable("OfficialWeeklyHighlight");
        highlight.HasIndex(e => new { e.SnapshotId, e.IsSupplemented });
        highlight.Property(e => e.Score).HasPrecision(9, 2);
        highlight.Property(e => e.PrevValue).HasPrecision(9, 2);
        highlight.Property(e => e.NewValue).HasPrecision(9, 2);

        modelBuilder.Entity<OfficialPlayerRenameProposalEntity>().ToTable("OfficialPlayerRenameProposal")
            .HasIndex(e => new { e.MixId, e.Status });

        modelBuilder.Entity<OfficialMissingChartEntity>().ToTable("OfficialMissingChart");

        modelBuilder.Entity<ImportResultEntity>().ToTable("ImportResult");
        modelBuilder.Entity<ImportResultEntity>().HasIndex(e => e.FinishedAt);
    }
}
