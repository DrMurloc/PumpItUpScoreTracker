using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Recaps.Infrastructure.Entities;

namespace ScoreTracker.Recaps.Wiring;

public sealed class RecapsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RecapEntity>().ToTable("Recap");
        modelBuilder.Entity<RecapPartEntity>().ToTable("RecapPart");
        modelBuilder.Entity<RecapEditionEntity>().ToTable("RecapEdition");
    }
}
