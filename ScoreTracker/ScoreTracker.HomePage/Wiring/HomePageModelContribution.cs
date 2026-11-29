using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.HomePage.Infrastructure.Entities;

namespace ScoreTracker.HomePage.Wiring;

public sealed class HomePageModelContribution : IDbModelContribution
{
    public void Contribute(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HomePageEntity>().ToTable("HomePage");
        modelBuilder.Entity<HomePageWidgetEntity>().ToTable("HomePageWidget");
    }
}
