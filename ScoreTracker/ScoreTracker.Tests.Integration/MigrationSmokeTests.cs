using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class MigrationSmokeTests
{
    private readonly SqlServerFixture _fixture;

    public MigrationSmokeTests(SqlServerFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Migrations_have_applied_and_no_pending_remain()
    {
        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();

        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();
        var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();

        Assert.NotEmpty(applied);
        Assert.Empty(pending);
    }

    [Fact]
    public void Migrations_seed_a_mix_row_for_every_mix()
    {
        var seeded = _fixture.MigratedMixes.Select(m => m.Id).ToHashSet();

        var unseeded = Enum.GetValues<MixEnum>().Where(mix => !seeded.Contains(MixIds.For(mix)));

        Assert.Empty(unseeded);
    }
}
