using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Seasons.Infrastructure.Entities;

namespace ScoreTracker.Seasons.Wiring;

public sealed class SeasonsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SeasonEntity>().ToTable("Season").HasKey(e => e.Id);
        modelBuilder.Entity<SeasonEntity>().Property(e => e.Id).ValueGeneratedNever();
        modelBuilder.Entity<SeasonEntity>().Property(e => e.Name).HasMaxLength(100);
    }
}
