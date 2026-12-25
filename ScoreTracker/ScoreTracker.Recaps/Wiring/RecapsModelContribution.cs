using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Recaps.Infrastructure.Entities;

namespace ScoreTracker.Recaps.Wiring;

public sealed class RecapsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecapEntity>().ToTable("Recap");
        modelBuilder.Entity<RecapEditionEntity>().ToTable("RecapEdition");
        modelBuilder.Entity<RecapMorningEntity>().ToTable("RecapEdition")
            .HasOne<RecapEditionEntity>().WithOne().HasForeignKey<RecapMorningEntity>(morning => morning.Edition)
            .Metadata.IsRequiredDependent = true;
    }
}
