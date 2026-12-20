using ScoreTracker.Domain.Models.Titles.Phoenix2;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFPlayerStatsRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public EFPlayerStatsRepositoryTests(SqlServerFixture fixture) => _fixture = fixture;

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFPlayerStatsRepository BuildRepository() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));

    private static PlayerStatsRecord Pools(Guid userId, double singles, double doubles) =>
        new(userId, 0, 1, 0, 0, 0, singles + doubles, 0, 0, singles, 0, 0, doubles, 0, 0, 0, 0, 0);

    [Fact]
    public async Task GetPlayersByPoolOfTypeIsInclusiveOnTheTypesOwnPoolAndScopedToTheMix()
    {
        var onTheFloor = Guid.NewGuid();
        var inside = Guid.NewGuid();
        var onTheCeiling = Guid.NewGuid();
        var justAbove = Guid.NewGuid();
        var below = Guid.NewGuid();
        var doublesOnly = Guid.NewGuid();
        var otherMix = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.SaveStats(MixEnum.Phoenix2, onTheFloor, Pools(onTheFloor, 17_000.00, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, inside, Pools(inside, 17_500.00, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, onTheCeiling, Pools(onTheCeiling, 17_750.00, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, justAbove, Pools(justAbove, 17_750.01, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, below, Pools(below, 16_999.99, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, doublesOnly, Pools(doublesOnly, 9_000, 17_500), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix, otherMix, Pools(otherMix, 17_500, 0), CancellationToken.None);

        var singles = (await repo.GetPlayersByPoolOfType(MixEnum.Phoenix2, ChartType.Single, 17_000, 17_750,
            CancellationToken.None)).ToHashSet();
        var doubles = (await repo.GetPlayersByPoolOfType(MixEnum.Phoenix2, ChartType.Double, 17_000, 17_750,
            CancellationToken.None)).ToHashSet();

        Assert.Equal(new HashSet<Guid> { onTheFloor, inside, onTheCeiling }, singles);
        Assert.Equal(new HashSet<Guid> { doublesOnly }, doubles);
    }

    [Fact]
    public async Task GetPlayersInPoolBandIsHalfOpenAndReadsTheLaddersOwnPool()
    {
        var onTheFloor = Guid.NewGuid();
        var inside = Guid.NewGuid();
        var onTheNextRung = Guid.NewGuid();
        var below = Guid.NewGuid();
        var doublesOnly = Guid.NewGuid();
        var otherMix = Guid.NewGuid();
        var repo = BuildRepository();
        await repo.SaveStats(MixEnum.Phoenix2, onTheFloor, Pools(onTheFloor, 17_000.00, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, inside, Pools(inside, 17_249.99, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, onTheNextRung, Pools(onTheNextRung, 17_250.00, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, below, Pools(below, 16_999.99, 0), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix2, doublesOnly, Pools(doublesOnly, 0, 17_100.00), CancellationToken.None);
        await repo.SaveStats(MixEnum.Phoenix, otherMix, Pools(otherMix, 17_100.00, 0), CancellationToken.None);

        var singles = (await repo.GetPlayersInPoolBand(MixEnum.Phoenix2, PumbilityPool.Singles, 17_000, 17_250,
            CancellationToken.None)).ToHashSet();
        Assert.Equal(new[] { onTheFloor, inside }.ToHashSet(), singles);

        var merged = (await repo.GetPlayersInPoolBand(MixEnum.Phoenix2, PumbilityPool.Total, 17_000, 17_250,
            CancellationToken.None)).ToHashSet();
        Assert.Contains(doublesOnly, merged);
        Assert.DoesNotContain(below, merged);

        var roof = (await repo.GetPlayersInPoolBand(MixEnum.Phoenix2, PumbilityPool.Singles, 17_000, null,
            CancellationToken.None)).ToHashSet();
        Assert.Contains(onTheNextRung, roof);
    }
}
