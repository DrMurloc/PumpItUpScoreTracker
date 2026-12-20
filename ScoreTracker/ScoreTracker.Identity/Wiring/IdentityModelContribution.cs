using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Identity.Infrastructure.Entities;

namespace ScoreTracker.Identity.Wiring;

public sealed class IdentityModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        var merge = modelBuilder.Entity<MergeRequestEntity>();
        merge.ToTable("MergeRequest");
        merge.HasKey(m => m.Id);
        merge.Property(m => m.State).HasMaxLength(16);
        merge.HasIndex(m => m.SurvivorUserId);
        merge.HasIndex(m => m.RetiredUserId);
        merge.HasIndex(m => new { m.State, m.PurgeAfter });

        var credentialKey = modelBuilder.Entity<UserImportCredentialKeyEntity>();
        credentialKey.ToTable("UserImportCredentialKey");

        modelBuilder.Entity<AccountDeletionRequestEntity>().ToTable("AccountDeletionRequest");
        credentialKey.HasKey(k => k.KeyId);
        credentialKey.HasIndex(k => k.UserId);
    }
}
