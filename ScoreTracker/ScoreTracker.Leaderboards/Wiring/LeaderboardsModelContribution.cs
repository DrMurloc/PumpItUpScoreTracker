using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Infrastructure.Entities;

namespace ScoreTracker.Leaderboards.Wiring;

public sealed class LeaderboardsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlayerNumberEntity>().ToTable("PlayerNumber");
        modelBuilder.Entity<LeaderboardMondayEntity>().ToTable("LeaderboardMonday");
    }
}
