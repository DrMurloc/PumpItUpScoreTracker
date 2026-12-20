using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.CompositionRoot;

internal sealed class DesignTimeChartContextFactory : IDesignTimeDbContextFactory<ChartAttemptDbContext>
{
    public ChartAttemptDbContext CreateDbContext(string[] args)
    {
        return new ChartAttemptDbContext(new DbContextOptionsBuilder<ChartAttemptDbContext>()
                .UseSqlServer(
                    "Server=localhost;Database=DesignTimeOnly;Integrated Security=true;TrustServerCertificate=true",
                    o => o.CommandTimeout(3600))
                .Options,
            VerticalModelContributions.All());
    }
}
