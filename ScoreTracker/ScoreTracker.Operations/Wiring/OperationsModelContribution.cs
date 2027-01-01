using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Operations.Infrastructure.Entities;

namespace ScoreTracker.Operations.Wiring;

public sealed class OperationsModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        var run = modelBuilder.Entity<RunEntity>().ToTable("Run");
        run.HasKey(e => e.Id);
        run.Property(e => e.Id).ValueGeneratedNever();
        run.Property(e => e.Name).HasMaxLength(200);
        run.Property(e => e.Kind).HasMaxLength(20);
        run.Property(e => e.Outcome).HasMaxLength(20);
        run.HasIndex(e => new { e.Name, e.EndedAt });
        run.HasIndex(e => e.EndedAt);

        var start = modelBuilder.Entity<SiteStartEntity>().ToTable("SiteStart");
        start.HasKey(e => e.Id);
        start.Property(e => e.Commit).HasMaxLength(100);

        var away = modelBuilder.Entity<PutAwayIssueEntity>().ToTable("PutAwayIssue");
        away.HasKey(e => e.Key);
        away.Property(e => e.Key).HasMaxLength(200);
    }
}
