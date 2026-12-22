using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartIntelligence.Infrastructure;
using ScoreTracker.Data.Migrations;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFChartScoringLevelRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public EFChartScoringLevelRepositoryTests(SqlServerFixture fixture) => _fixture = fixture;

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFChartScoringLevelRepository Repository() => new(_fixture.DbContextFactory);

    [Fact]
    [Trait("Verifies", "SCLVL-006")]
    public async Task ClearingAChartsScoringLevelDeletesItsRowOnThatMixAlone()
    {
        var chartId = Guid.NewGuid();
        await Repository().SaveScoringLevel(MixEnum.Phoenix, chartId, 17.4, CancellationToken.None);
        await Repository().SaveScoringLevel(MixEnum.Phoenix2, chartId, 17.9, CancellationToken.None);

        await Repository().SaveScoringLevel(MixEnum.Phoenix, chartId, null, CancellationToken.None);

        Assert.Empty(await Repository().GetScoringLevels(MixEnum.Phoenix, CancellationToken.None));
        Assert.Equal(17.9,
            Assert.Single(await Repository().GetScoringLevels(MixEnum.Phoenix2, CancellationToken.None)).Value);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-006")]
    public async Task ClearingAChartWithNoScoringLevelChangesNothing()
    {
        var measured = Guid.NewGuid();
        await Repository().SaveScoringLevel(MixEnum.Phoenix, measured, 17.4, CancellationToken.None);

        await Repository().SaveScoringLevel(MixEnum.Phoenix, Guid.NewGuid(), null, CancellationToken.None);

        Assert.Equal(measured,
            Assert.Single(await Repository().GetScoringLevels(MixEnum.Phoenix, CancellationToken.None)).Key);
    }

    [Fact]
    [Trait("Verifies", "SCLVL-006")]
    public async Task TheMigrationDeletesEveryStoredZeroAndNoOtherLevel()
    {
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
        foreach (var level in new[] { 0, 17.4, 0, 0.6, -5.66 })
            await Repository().SaveScoringLevel(mix, Guid.NewGuid(), level, CancellationToken.None);

        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Database.ExecuteSqlRawAsync(ClearZeroScoringLevels.Sql);
        }

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2 })
            Assert.Equal(new[] { -5.66, 0.6, 17.4 },
                (await Repository().GetScoringLevels(mix, CancellationToken.None)).Values.OrderBy(level => level));
    }
}
