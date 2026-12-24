using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;

namespace ScoreTracker.ScoreLedger.Wiring;

public sealed class ScoreLedgerModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PhoenixRecordEntity>().ToTable("PhoenixRecord")
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(ba => ba.ChartId);

        modelBuilder.Entity<PhoenixRecordEntity>()
            .HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(ba => ba.UserId);

        modelBuilder.Entity<PhoenixRecordEntity>()
            .HasIndex(e => new { e.UserId, e.SeasonId, e.ChartId, e.MixId },
                "IX_PhoenixRecord_UserId_SeasonId_ChartId_MixId")
            .IsUnique()
            .IsCreatedOnline();
        modelBuilder.Entity<PhoenixRecordEntity>()
            .HasIndex(e => new { e.SeasonId, e.MixId, e.ChartId }, "IX_PhoenixRecord_SeasonId_MixId_ChartId")
            .IncludeProperties(e => new { e.UserId, e.Score, e.Plate, e.IsBroken })
            .IsCreatedOnline();
        modelBuilder.Entity<PhoenixRecordEntity>().HasIndex(e => e.ChartId);
        modelBuilder.Entity<PhoenixRecordEntity>().HasQueryFilter(QueryFilters.AllTime, e => e.SeasonId == 0);

        modelBuilder.Entity<ScoreSessionEntity>().ToTable("ScoreSession");
        modelBuilder.Entity<ScoreSessionEntity>().HasIndex(e => e.ProcessedAt)
            .HasFilter("[ProcessedAt] IS NULL");

        modelBuilder.Entity<ScoreEventJournalEntity>().ToTable("ScoreEventJournal");
        modelBuilder.Entity<ScoreEventJournalEntity>().Property(e => e.LetterGrade).HasMaxLength(4);
        modelBuilder.Entity<ScoreEventJournalEntity>().HasIndex(e => e.SessionId)
            .HasFilter("[SessionId] IS NOT NULL");
        modelBuilder.Entity<ScoreEventJournalEntity>()
            .HasIndex(e => new { e.ChartId, e.MixId }, "IX_ScoreEventJournal_ChartId_MixId")
            .IncludeProperties(e => new { e.UserId, e.Score, e.IsBroken, e.OccurredAt })
            .IsCreatedOnline();
        modelBuilder.Entity<ScoreEventJournalEntity>()
            .HasIndex(e => new { e.ChartId, e.MixId }, "IX_ScoreEventJournal_ChartId_MixId_StageBreaks")
            .HasFilter("[IsStageBroken] = 1")
            .IncludeProperties(e => new
                { e.UserId, e.Perfects, e.Greats, e.Goods, e.Bads, e.Misses, e.IsNonLifebarBreak })
            .IsCreatedOnline();

        modelBuilder.Entity<LimboChartEntity>().ToTable("LimboChart")
            .HasKey(e => new { e.MixId, e.ChartId });
        modelBuilder.Entity<PhoenixRecordStatsEntity>().ToTable("PhoenixRecordStats");
        modelBuilder.Entity<LedgerCountEntity>().ToTable("LedgerCount");
        modelBuilder.Entity<CalculatorScoresEntity>().ToTable("CalculatorScores");

        modelBuilder.Entity<BestAttemptEntity>().ToTable("BestAttempt")
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(ba => ba.ChartId);

        modelBuilder.Entity<BestAttemptEntity>()
            .HasOne<UserEntity>()
            .WithMany()
            .HasForeignKey(ba => ba.UserId);

        modelBuilder.Entity<BestAttemptEntity>()
            .Property(ba => ba.MixId)
            .HasDefaultValue(MixIds.XX);
    }
}
