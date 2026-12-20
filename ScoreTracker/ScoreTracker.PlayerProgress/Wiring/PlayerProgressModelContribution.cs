using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.PlayerProgress.Infrastructure.Entities;

namespace ScoreTracker.PlayerProgress.Wiring;

public sealed class PlayerProgressModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerStatsEntity>().ToTable("PlayerStats");
        modelBuilder.Entity<PlayerHistoryEntity>().ToTable("PlayerHistory");
        modelBuilder.Entity<UserTitleEntity>().ToTable("UserTitle");
        modelBuilder.Entity<UserHighestTitleEntity>().ToTable("UserHighestTitle");
        modelBuilder.Entity<SuggestionFeedbackEntity>().ToTable("SuggestionFeedback");
        modelBuilder.Entity<ScoreHighlightEntity>().ToTable("ScoreHighlight");
        modelBuilder.Entity<PlayerMilestoneEntity>().ToTable("PlayerMilestone");
        modelBuilder.Entity<PlayerSeasonRecapEntity>().ToTable("PlayerSeasonRecap");
        modelBuilder.Entity<PlayerSeasonRecapEntity>().HasKey(e => new { e.UserId, e.MixId });
        modelBuilder.Entity<PlayerFolderLevelEntity>().ToTable("PlayerFolderLevel");
        modelBuilder.Entity<PlayerHighlightEntity>().ToTable("PlayerHighlight");

        modelBuilder.Entity<PlayerFolderLevelEntity>()
            .HasKey(e => new { e.SeasonId, e.UserId, e.MixId, e.ChartType, e.Level });

        modelBuilder.Entity<PlayerStatsEntity>().HasQueryFilter(QueryFilters.AllTime, e => e.SeasonId == 0);
        modelBuilder.Entity<PlayerFolderLevelEntity>().HasQueryFilter(QueryFilters.AllTime, e => e.SeasonId == 0);

        modelBuilder.Entity<ScoreHighlightEntity>().HasIndex(e => e.SessionId)
            .HasFilter("[SessionId] IS NOT NULL");

        modelBuilder.Entity<UserTitleEntity>().Property(e => e.ParagonLevel)
            .HasDefaultValue(ParagonLevel.None.ToString());
    }
}
