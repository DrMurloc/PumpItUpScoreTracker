using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Rivals.Infrastructure.Entities;

namespace ScoreTracker.Rivals.Wiring;

public sealed class RivalsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RivalEntity>().ToTable("Rival");
        modelBuilder.Entity<RivalBlockEntity>().ToTable("RivalBlock");
        modelBuilder.Entity<RivalInviteCodeEntity>().ToTable("RivalInviteCode");

        modelBuilder.Entity<RivalEntity>()
            .HasIndex(e => new { e.OwnerUserId, e.TargetUserId })
            .IsUnique()
            .HasFilter("[TargetUserId] IS NOT NULL");
        modelBuilder.Entity<RivalEntity>()
            .HasIndex(e => new { e.OwnerUserId, e.TargetTag })
            .IsUnique()
            .HasFilter("[TargetTag] IS NOT NULL");

        modelBuilder.Entity<RivalEntity>().HasIndex(e => e.TargetUserId);
        modelBuilder.Entity<RivalEntity>().HasIndex(e => e.TargetTag);

        modelBuilder.Entity<RivalBlockEntity>().HasKey(e => new { e.UserId, e.BlockedUserId });
        modelBuilder.Entity<RivalBlockEntity>().HasIndex(e => e.BlockedUserId);

        modelBuilder.Entity<RivalInviteCodeEntity>().HasIndex(e => e.Code).IsUnique();
    }
}
