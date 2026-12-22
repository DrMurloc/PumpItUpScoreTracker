using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.WeeklyChallenge.Contracts;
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

    [Fact]
    [Trait("Verifies", "NUMBERS-005")]
    public async Task LimboDaysAreTheFinishedOnesWithTodaysAndEachNamesItsChart()
    {
        var finishedLimbo = Guid.NewGuid();
        var todaysLimbo = Guid.NewGuid();
        var finished = new DateTimeOffset(2026, 12, 16, 5, 0, 7, TimeSpan.Zero);
        var today = new DateTimeOffset(2026, 12, 22, 5, 0, 4, TimeSpan.Zero);
        var repository = new EFDailyStepRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

        DailyStepPlacing Placed(Guid chartId, DateTimeOffset day, bool isLimbo, int place) => new(Guid.NewGuid(),
            chartId, day, isLimbo, place, PhoenixScore.From(310000), PhoenixPlate.RoughGame, IsBroken: false,
            CompetitiveLevel: 20.0, Source: ChallengeEntrySource.Official);

        await repository.WriteHistories(MixEnum.Phoenix2, new[]
        {
            Placed(finishedLimbo, finished, isLimbo: true, 1), Placed(finishedLimbo, finished, isLimbo: true, 2),
            Placed(Guid.NewGuid(), finished.AddDays(1), isLimbo: false, 1)
        }, CancellationToken.None);
        await repository.WriteHistories(MixEnum.Phoenix,
            new[] { Placed(Guid.NewGuid(), finished, isLimbo: true, 1) }, CancellationToken.None);
        await repository.RegisterDailyChart(MixEnum.Phoenix2,
            new DailyStepBoard(todaysLimbo, today, IsLimbo: true, today.AddDays(1)), CancellationToken.None);

        var limboDays = await ((IDailyStepReader)repository).GetLimboDays(MixEnum.Phoenix2);

        Assert.Equal(new[] { new LimboDay(finishedLimbo, finished), new LimboDay(todaysLimbo, today) },
            limboDays.OrderBy(d => d.ForDate));
    }
}
