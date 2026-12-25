using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFSearchTallyRepositoryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateOnly Day = new(2027, 1, 12);

    private EFSearchTallyRepository Repository => new(fixture.DbContextFactory);

    public Task InitializeAsync()
    {
        return fixture.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    private static IEnumerable<(SearchEnd Ended, bool IsQuestion, bool IsPhone)> TwelveWays()
    {
        return from ended in Enum.GetValues<SearchEnd>()
            from isQuestion in new[] { true, false }
            from isPhone in new[] { true, false }
            select (ended, isQuestion, isPhone);
    }

    private async Task<int> RowsAsync()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        return await database.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM scores.SearchTally").SingleAsync();
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task SearchesOfOneMomentOnADaysFirstAreAllCountedInOneRowEach()
    {
        const int each = 20;
        var ways = TwelveWays().ToArray();

        await Parallel.ForEachAsync(Enumerable.Range(0, each).SelectMany(_ => ways),
            new ParallelOptions { MaxDegreeOfParallelism = 40 },
            async (way, token) => await Repository.Increment(Day, way.Ended, way.IsQuestion, way.IsPhone, token));

        Assert.Equal(12, await RowsAsync());
        var totals = await Repository.GetTotalsSince(Day);
        Assert.Equal(ways.Select(way => new SearchTally(way.Ended, way.IsQuestion, way.IsPhone, each)).ToHashSet(),
            totals.ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "SEARCH-028")]
    public async Task TheDaysBeforeAreLeftOutAndTheOthersAddUp()
    {
        await Repository.Increment(Day.AddDays(-1), SearchEnd.Taken, false, true);
        await Repository.Increment(Day, SearchEnd.Taken, false, true);
        await Repository.Increment(Day.AddDays(1), SearchEnd.Taken, false, true);
        await Repository.Increment(Day.AddDays(1), SearchEnd.LeftWithNothing, true, false);

        Assert.Equal(4, await RowsAsync());
        Assert.Equal(new[]
        {
            new SearchTally(SearchEnd.Taken, false, true, 2), new SearchTally(SearchEnd.LeftWithNothing, true, false, 1)
        }.ToHashSet(), (await Repository.GetTotalsSince(Day)).ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    public async Task TheTableAndTheLogHoldNothingElse()
    {
        var logged = new List<string>();
        var options = new DbContextOptionsBuilder<ChartAttemptDbContext>().UseSqlServer(fixture.ConnectionString)
            .LogTo(logged.Add).Options;
        await new EFSearchTallyRepository(new Logged(options)).Increment(new DateOnly(2091, 3, 17), SearchEnd.LeftWithNothing, true, true);

        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var columns = await database.Database.SqlQuery<string>($"""
            SELECT COLUMN_NAME AS [Value] FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_SCHEMA = 'scores' AND TABLE_NAME = 'SearchTally'
            """).ToArrayAsync();

        Assert.Equal(new[] { "Count", "Day", "Ended", "IsPhone", "IsQuestion" }, columns.Order());
        Assert.Contains(logged, line => line.Contains("MERGE [scores].[SearchTally]"));
        Assert.All(new[] { nameof(SearchEnd.LeftWithNothing), "2091", "True" },
            kept => Assert.DoesNotContain(logged, line => line.Contains(kept, StringComparison.OrdinalIgnoreCase)));
    }

    private sealed class Logged(DbContextOptions<ChartAttemptDbContext> options) : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext()
        {
            return new ChartAttemptDbContext(options, VerticalModelContributions.All());
        }
    }
}
