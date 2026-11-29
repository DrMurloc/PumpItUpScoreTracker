using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;

namespace ScoreTracker.WeeklyChallenge.Wiring;

public sealed class WeeklyChallengeModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WeeklyTournamentChartEntity>().ToTable("WeeklyTournamentChart");
        modelBuilder.Entity<WeeklyUserEntry>().ToTable("WeeklyUserEntry");
        modelBuilder.Entity<UserWeeklyPlacingEntity>().ToTable("UserWeeklyPlacing");
        modelBuilder.Entity<PastTourneyChartsEntity>().ToTable("PastTourneyCharts");

        modelBuilder.Entity<DailyStepChartEntity>().ToTable("DailyStepChart");
        modelBuilder.Entity<DailyStepEntryEntity>().ToTable("DailyStepEntry");
        modelBuilder.Entity<UserDailyStepPlacingEntity>().ToTable("UserDailyStepPlacing");
    }
}
