using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFDailyStepRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public EFDailyStepRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [Trait("Verifies", "DAILY-011")]
    [InlineData(ChallengeEntrySource.Official)]
    [InlineData(ChallengeEntrySource.Manual)]
    [InlineData(ChallengeEntrySource.Tool)]
    public async Task WriteHistoriesCarriesTheSourceIntoPlacings(ChallengeEntrySource source)
    {
        var placing = new DailyStepPlacing(Guid.NewGuid(), Guid.NewGuid(),
            new DateTimeOffset(2026, 12, 28, 5, 0, 0, TimeSpan.Zero), IsLimbo: false, Place: 1,
            Score: PhoenixScore.From(950000), Plate: PhoenixPlate.SuperbGame, IsBroken: false, CompetitiveLevel: 20.0,
            Source: source);
        var repository = new EFDailyStepRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

        await repository.WriteHistories(MixEnum.Phoenix2, new[] { placing }, CancellationToken.None);

        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(source, context.Set<UserDailyStepPlacingEntity>().Single(p => p.UserId == placing.UserId).Source);
    }
}
