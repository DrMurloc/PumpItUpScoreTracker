using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartIntelligence.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;

namespace ScoreTracker.ChartIntelligence.Wiring;

public sealed class ChartIntelligenceModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HardmodeChartEntity>().ToTable("HardmodeChart")
            .HasKey(e => new { e.SeasonId, e.MixId, e.ChartId });
        modelBuilder.Entity<HardmodeChartEntity>().HasQueryFilter(QueryFilters.AllTime, e => e.SeasonId == 0);
        modelBuilder.Entity<HardmodeChartEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);

        modelBuilder.Entity<MostHeldChartEntity>().ToTable("MostHeldChart")
            .HasKey(e => new { e.SeasonId, e.MixId, e.ChartId });
        modelBuilder.Entity<MostHeldChartEntity>().HasQueryFilter(QueryFilters.AllTime, e => e.SeasonId == 0);
        modelBuilder.Entity<MostHeldChartEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);

        modelBuilder.Entity<ChartPumbilityPresenceColumnEntity>().ToTable("ChartPumbilityPresenceColumn")
            .HasKey(e => new { e.MixId, e.CountsBoardPlayers, e.ColumnOrder });
        modelBuilder.Entity<ChartPumbilityPresenceEntity>().ToTable("ChartPumbilityPresence")
            .HasKey(e => new { e.MixId, e.ChartId, e.ColumnOrder });
        modelBuilder.Entity<ChartPumbilityPresenceEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);

        modelBuilder.Entity<CoOpRatingEntity>().ToTable("CoOpRating")
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(c => c.ChartId);

        modelBuilder.Entity<UserCoOpRatingEntity>().ToTable("UserCoOpRating")
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(c => c.ChartId);

        modelBuilder.Entity<UserCoOpRatingEntity>()
            .HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(c => c.UserId);

        modelBuilder.Entity<UserChartDifficultyRatingEntity>().ToTable("UserChartDifficultyRating")
            .HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(ucdr => ucdr.UserId);

        modelBuilder.Entity<UserChartDifficultyRatingEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(ucdr => ucdr.ChartId);

        modelBuilder.Entity<ChartDifficultyRatingEntity>().ToTable("ChartDifficultyRating")
            .HasKey(cdr => new { cdr.ChartId, cdr.MixId });

        modelBuilder.Entity<TierListEntryEntity>().ToTable("TierListEntry");


        modelBuilder.Entity<ChartScoreStatsEntity>().ToTable("ChartScoreStats")
            .HasKey(e => new { e.MixId, e.ChartId });
        modelBuilder.Entity<ChartScoreStatsEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);

        modelBuilder.Entity<FolderCohortStatsEntity>().ToTable("FolderCohortStats")
            .HasKey(e => new { e.MixId, e.ChartType, e.Level, e.Bucket });

        modelBuilder.Entity<PumbilityTierListEntryEntity>().ToTable("PumbilityTierListEntry")
            .HasKey(e => new { e.MixId, e.ChartType, e.Level, e.PeerKey, e.ChartId });

        modelBuilder.Entity<PumbilityPoolCompositionEntity>().ToTable("PumbilityPoolComposition")
            .HasKey(e => new { e.MixId, e.BandKey });

        modelBuilder.Entity<ChartScoringLevelEntity>().ToTable("ChartScoringLevel");
        modelBuilder.Entity<UserPreferenceRatingEntity>().ToTable("UserPreferenceRating");
        modelBuilder.Entity<ChartPreferenceRatingEntity>().ToTable("ChartPreferenceRating");

        modelBuilder.Entity<ChartSimilarityEntity>().ToTable("ChartSimilarity")
            .HasKey(e => new { e.MixId, e.ChartId, e.SimilarChartId });
        modelBuilder.Entity<ChartSimilarityEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);
        modelBuilder.Entity<ChartSimilarityEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.SimilarChartId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
