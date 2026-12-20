using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class DeepScanAllowanceTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public DeepScanAllowanceTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync()
    {
        return _fixture.ResetAsync();
    }

    public Task DisposeAsync()
    {
        return Task.CompletedTask;
    }

    private EFUserRepository Users()
    {
        return new EFUserRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
    }

    [Fact]
    [Trait("Verifies", "CHECK-005")]
    public async Task ANewAccountStartsWithTheAllowanceTheMigrationDefaults()
    {
        var userId = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();

        Assert.Equal(3, await Users().GetDeepScansRemaining(userId, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CHECK-005")]
    public async Task SpendingDrawsTheBalanceDownAndStopsAtZero()
    {
        var users = Users();
        var userId = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();

        Assert.True(await users.TrySpendDeepScan(userId, CancellationToken.None));
        Assert.True(await users.TrySpendDeepScan(userId, CancellationToken.None));
        Assert.True(await users.TrySpendDeepScan(userId, CancellationToken.None));
        Assert.False(await users.TrySpendDeepScan(userId, CancellationToken.None));

        Assert.Equal(0, await users.GetDeepScansRemaining(userId, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CHECK-005")]
    public async Task ConcurrentSpendsNeverOversellTheBalance()
    {
        var users = Users();
        var userId = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();

        var attempts = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => Users().TrySpendDeepScan(userId, CancellationToken.None)));

        Assert.Equal(3, attempts.Count(granted => granted));
        Assert.Equal(0, await users.GetDeepScansRemaining(userId, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "CHECK-006")]
    public async Task TheResetRefillsEveryAccountAndDoesNotRollOver()
    {
        var users = Users();
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var spender = await seeder.SeedUserAsync();
        var untouched = await seeder.SeedUserAsync();
        await users.TrySpendDeepScan(spender, CancellationToken.None);
        await users.TrySpendDeepScan(spender, CancellationToken.None);

        await users.ResetDeepScans(3, CancellationToken.None);

        Assert.Equal(3, await users.GetDeepScansRemaining(spender, CancellationToken.None));
        Assert.Equal(3, await users.GetDeepScansRemaining(untouched, CancellationToken.None));
    }

    [Fact]
    public async Task AHandGrantedBalanceSurvivesUntilTheNextReset()
    {
        var users = Users();
        var userId = await new TestDataSeeder(_fixture.DbContextFactory).SeedUserAsync();

        await users.ResetDeepScans(3, CancellationToken.None);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            var row = database.User.Single(u => u.Id == userId);
            row.DeepScansRemaining = 10;
            await database.SaveChangesAsync();
        }

        for (var i = 0; i < 10; i++)
            Assert.True(await users.TrySpendDeepScan(userId, CancellationToken.None));
        Assert.False(await users.TrySpendDeepScan(userId, CancellationToken.None));
    }
}
