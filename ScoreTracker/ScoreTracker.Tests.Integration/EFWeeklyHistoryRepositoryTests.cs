using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Infrastructure;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFWeeklyHistoryRepositoryTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Rotated = new(2026, 12, 21, 5, 0, 13, TimeSpan.Zero);
    private static readonly Guid Player = Guid.NewGuid();
    private static readonly Guid D22 = Guid.NewGuid();
    private static readonly Guid S18 = Guid.NewGuid();

    public Task InitializeAsync() => fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task GivenAFinishedWeek(DateTimeOffset rotated, Guid chart, MixEnum mix,
        params (Guid Player, int KeptPlace, int Score)[] entries)
    {
        return new EFWeeklyTourneyRepository(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()))
            .WriteHistories(mix, entries.Select(entry => new UserTourneyHistory(entry.Player, chart, rotated,
                entry.KeptPlace, 20, entry.Score, null, false, true, ChallengeEntrySource.Official)),
                CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-009")]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task AFinishedWeekSaysThePlaceTheScoresGiveAndHowManyEntered()
    {
        await GivenAFinishedWeek(Rotated, D22, MixEnum.Phoenix2, (Guid.NewGuid(), 2, 980_000), (Player, 3, 960_000),
            (Guid.NewGuid(), 3, 960_000), (Guid.NewGuid(), 5, 940_000));
        await GivenAFinishedWeek(Rotated.AddDays(-7), D22, MixEnum.Phoenix2, (Player, 1, 930_000));
        await GivenAFinishedWeek(Rotated, S18, MixEnum.Phoenix2, (Guid.NewGuid(), 1, 990_000));
        await GivenAFinishedWeek(Rotated, D22, MixEnum.Phoenix, (Guid.NewGuid(), 1, 990_000), (Player, 2, 910_000));

        var weeks = await new EFWeeklyHistoryRepository(fixture.DbContextFactory)
            .GetFinishedWeeks(MixEnum.Phoenix2, Player, CancellationToken.None);

        Assert.Equal(new[]
        {
            new PlayerBoards.WeeklyChart(new DateOnly(2026, 12, 7), D22, 930_000, 1, 1, false),
            new PlayerBoards.WeeklyChart(new DateOnly(2026, 12, 14), D22, 960_000, 2, 4, false)
        }, weeks.OrderBy(week => week.Week));
    }
}
