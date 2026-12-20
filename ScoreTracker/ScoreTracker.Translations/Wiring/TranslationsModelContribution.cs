using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Translations.Infrastructure.Entities;

namespace ScoreTracker.Translations.Wiring;

public sealed class TranslationsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TranslationRequestEntity>().ToTable("TranslationRequest");
        modelBuilder.Entity<TranslationBatchEntity>().ToTable("TranslationBatch");
    }
}
