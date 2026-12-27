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
    [Trait("Verifies", "WEEKPAGE-008")]
    public async Task YourHistoryIsYourLastDaysNewestFirstEachWithHowManyPlacedOnIt()
    {
        var (me, other, firstDay) = (Guid.NewGuid(), Guid.NewGuid(), new DateTimeOffset(2026, 11, 2, 5, 0, 7, TimeSpan.Zero));
        var repository = new EFDailyStepRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        DailyStepPlacing Placed(Guid player, int day, int place) => new(player, Guid.NewGuid(), firstDay.AddDays(day), IsLimbo: day == 3, place, PhoenixScore.From(900_000 + day),
            day == 2 ? null : PhoenixPlate.FairGame, IsBroken: day == 2, CompetitiveLevel: 20.0, Source: ChallengeEntrySource.Official);
        await repository.WriteHistories(MixEnum.Phoenix2, [Placed(me, 0, 1), Placed(me, 1, 2), Placed(other, 1, 1), Placed(me, 2, 1), Placed(me, 3, 3), Placed(other, 3, 1), Placed(Guid.NewGuid(), 3, 2), Placed(other, 4, 1)], CancellationToken.None);
        await repository.WriteHistories(MixEnum.Phoenix, [Placed(me, 5, 1), Placed(other, 3, 2)], CancellationToken.None);

        var mine = (await repository.GetUserHistory(MixEnum.Phoenix2, me, 3, CancellationToken.None)).ToArray();

        Assert.Equal(new[] { (firstDay.AddDays(3), 3, 3, 900_003), (firstDay.AddDays(2), 1, 1, 900_002), (firstDay.AddDays(1), 2, 2, 900_001) }, mine.Select(day => (day.ForDate, day.Place, day.TotalPlayers, (int)day.Score)));
        Assert.Equal(new[] { true, false, false }, mine.Select(day => day.IsLimbo));
        Assert.Equal(new[] { (PhoenixPlate.FairGame, false), ((PhoenixPlate?)null, true), (PhoenixPlate.FairGame, false) }, mine.Select(day => (day.Plate, day.IsBroken)));
        Assert.Empty(await repository.GetUserHistory(MixEnum.Phoenix2, Guid.NewGuid(), 14, CancellationToken.None));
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
