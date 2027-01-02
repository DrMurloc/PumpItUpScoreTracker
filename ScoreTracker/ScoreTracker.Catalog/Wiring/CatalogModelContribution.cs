using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;

namespace ScoreTracker.Catalog.Wiring;

public sealed class CatalogModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AvatarEntity>().ToTable("Avatar");
        modelBuilder.Entity<SongNameLanguageEntity>().ToTable("SongNameLanguage");
        modelBuilder.Entity<ExternalChartAliasEntity>().ToTable("ExternalChartAlias");
        modelBuilder.Entity<ChartSkillArchiveEntity>().ToTable("ChartSkillArchive");
        modelBuilder.Entity<ChartSkillMetricEntity>()
            .ToTable("ChartSkillMetric", table => table.HasCheckConstraint("CK_ChartSkillMetric_ReleaseNumber",
                $"[MetricName] <> '{PiuCenterMetrics.DataVersion}' OR [Value] >= 0"))
            .HasKey(e => new { e.ChartId, e.Source, e.MetricName });
        modelBuilder.Entity<ChartMixLetterDifficultyEntity>().ToTable("ChartMixLetterDifficulty")
            .HasKey(e => new { e.ChartId, e.MixId, e.LetterGrade });
        modelBuilder.Entity<ChartStepChartEntity>().ToTable("ChartStepChart");
        modelBuilder.Entity<ChartFolderBaselineEntity>().ToTable("ChartFolderBaseline")
            .HasKey(e => new { e.MixId, e.ChartType, e.Level, e.Badge });

        modelBuilder.Entity<SearchTallyEntity>().ToTable("SearchTally");
        modelBuilder.Entity<PatchSongEntity>().ToTable("PatchSong").HasKey(e => new { e.Version, e.Place });
        modelBuilder.Entity<StepChartReleaseEntity>().ToTable("StepChartRelease").HasKey(e => e.PublishedAt);

        modelBuilder.Entity<ChartVideoEntity>().ToTable("ChartVideo")
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);

        modelBuilder.Entity<MixVersionEntity>().ToTable("MixVersion")
            .HasIndex(e => new { e.MixId, e.Name })
            .IsUnique();
        modelBuilder.Entity<MixVersionEntity>()
            .HasOne<MixEntity>()
            .WithMany()
            .HasForeignKey(e => e.MixId);
        modelBuilder.Entity<ChartMixEntity>()
            .HasOne<MixVersionEntity>()
            .WithMany()
            .HasForeignKey(e => e.AddedInVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SongMixEntity>().ToTable("SongMix")
            .HasKey(e => new { e.SongId, e.MixId });
        modelBuilder.Entity<SongMixEntity>()
            .HasIndex(e => new { e.MixId, e.Channel });
        modelBuilder.Entity<SongMixEntity>()
            .HasOne<SongEntity>()
            .WithMany()
            .HasForeignKey(e => e.SongId);
        modelBuilder.Entity<SongMixEntity>()
            .HasOne<MixEntity>()
            .WithMany()
            .HasForeignKey(e => e.MixId);

        modelBuilder.Entity<ChartSeasonEntity>().ToTable("ChartSeason")
            .HasKey(e => new { e.SeasonId, e.MixId, e.ChartId });
        modelBuilder.Entity<ChartSeasonEntity>()
            .HasOne<ChartEntity>()
            .WithMany()
            .HasForeignKey(e => e.ChartId);
    }
}
