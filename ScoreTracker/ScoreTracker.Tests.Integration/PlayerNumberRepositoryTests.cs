using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure;
using ScoreTracker.Leaderboards.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class PlayerNumberRepositoryTests : IAsyncLifetime
{
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();
    private static readonly Guid ChartId = Guid.NewGuid();

    private readonly SqlServerFixture _fixture;

    public PlayerNumberRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task Save(MixEnum mix, Guid userId, params PlayerNumber[] numbers)
    {
        return new EFPlayerNumberRepository(_fixture.DbContextFactory).Save(mix, userId, numbers,
            CancellationToken.None);
    }

    private Task SaveForEveryone(MixEnum mix, params (Guid UserId, int Firsts)[] players)
    {
        return new EFPlayerNumberRepository(_fixture.DbContextFactory).SaveForEveryone(mix,
            players.Select(p => (p.UserId, new PlayerNumber(PlayerNumberKind.ChartFirsts, p.Firsts))).ToArray(),
            CancellationToken.None);
    }

    private async Task<IReadOnlyList<(string Number, double Value, int? Count, Guid? ChartId)>> Stored(MixEnum mix,
        Guid userId)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<PlayerNumberEntity>().AsNoTracking()
                .Where(n => n.MixId == mixId && n.UserId == userId).OrderBy(n => n.Number).ToListAsync())
            .Select(n => (n.Number, n.Value, n.Count, n.ChartId)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task SavingReplacesThePlayersNumbersOnThatMixAndNobodyElses()
    {
        await Save(MixEnum.Phoenix2, PlayerOne, new PlayerNumber(PlayerNumberKind.TimePlayed, 3_600.5, 31),
            new PlayerNumber(PlayerNumberKind.MostTries, 41, 41, ChartId),
            new PlayerNumber(PlayerNumberKind.StreakLowestLevel, 18, 7));
        await Save(MixEnum.Phoenix, PlayerOne, new PlayerNumber(PlayerNumberKind.Plays, 5, 5));
        await Save(MixEnum.Phoenix2, PlayerTwo, new PlayerNumber(PlayerNumberKind.Plays, 9, 9));

        await Save(MixEnum.Phoenix2, PlayerOne, new PlayerNumber(PlayerNumberKind.TimePlayed, 120.25, 1),
            new PlayerNumber(PlayerNumberKind.MostTries, 0, 0), new PlayerNumber(PlayerNumberKind.PerfectGames, 2));

        Assert.Equal(new (string, double, int?, Guid?)[]
        {
            ("MostTries", 0, 0, null), ("PerfectGames", 2, null, null), ("TimePlayed", 120.25, 1, null)
        }, await Stored(MixEnum.Phoenix2, PlayerOne));
        Assert.Equal(new (string, double, int?, Guid?)[] { ("Plays", 5, 5, null) },
            await Stored(MixEnum.Phoenix, PlayerOne));
        Assert.Equal(new (string, double, int?, Guid?)[] { ("Plays", 9, 9, null) },
            await Stored(MixEnum.Phoenix2, PlayerTwo));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    [Trait("Verifies", "NUMBERS-008")]
    public async Task WhatIsCountedForEveryoneAtOnceOutlivesACountOfOnePlayer()
    {
        await SaveForEveryone(MixEnum.Rise, (PlayerOne, 4), (PlayerTwo, 0));
        await SaveForEveryone(MixEnum.RiseArcade, (PlayerOne, 7));
        await Save(MixEnum.Rise, PlayerOne, new PlayerNumber(PlayerNumberKind.Plays, 5, 5),
            new PlayerNumber(PlayerNumberKind.DaysPlayed, 1, 5));

        await Save(MixEnum.Rise, PlayerOne, new PlayerNumber(PlayerNumberKind.Plays, 6, 6));

        Assert.Equal(new (string, double, int?, Guid?)[] { ("ChartFirsts", 4, null, null), ("Plays", 6, 6, null) },
            await Stored(MixEnum.Rise, PlayerOne));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    public async Task ACountOfEveryoneReplacesTheLastOneOnThatMixAndLeavesTheOtherNumbers()
    {
        var gone = Guid.NewGuid();
        await SaveForEveryone(MixEnum.Rise, (PlayerOne, 4), (gone, 2));
        await SaveForEveryone(MixEnum.RiseArcade, (gone, 7));
        await Save(MixEnum.Rise, PlayerOne, new PlayerNumber(PlayerNumberKind.Plays, 5, 5));

        await SaveForEveryone(MixEnum.Rise, (PlayerOne, 3), (PlayerTwo, 1));

        Assert.Equal(new (string, double, int?, Guid?)[] { ("ChartFirsts", 3, null, null), ("Plays", 5, 5, null) },
            await Stored(MixEnum.Rise, PlayerOne));
        Assert.Equal(1, Assert.Single(await Stored(MixEnum.Rise, PlayerTwo)).Value);
        Assert.Empty(await Stored(MixEnum.Rise, gone));
        Assert.Equal(7, Assert.Single(await Stored(MixEnum.RiseArcade, gone)).Value);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task APlayerLeftWithNoNumbersIsNoLongerListed()
    {
        await Save(MixEnum.Phoenix2, PlayerOne, new PlayerNumber(PlayerNumberKind.Plays, 5, 5),
            new PlayerNumber(PlayerNumberKind.DaysPlayed, 1, 5));
        await Save(MixEnum.Phoenix2, PlayerTwo, new PlayerNumber(PlayerNumberKind.Plays, 9, 9));
        await Save(MixEnum.Phoenix, PlayerOne, new PlayerNumber(PlayerNumberKind.Plays, 1, 1));

        await Save(MixEnum.Phoenix2, PlayerOne);

        Assert.Equal(new[] { PlayerTwo }, await new EFPlayerNumberRepository(_fixture.DbContextFactory)
            .GetPlayers(MixEnum.Phoenix2, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-002")]
    public async Task EveryNumbersNameFitsItsColumn()
    {
        await Save(MixEnum.Phoenix2, PlayerOne,
            Enum.GetValues<PlayerNumberKind>().Select(kind => new PlayerNumber(kind, 1)).ToArray());

        Assert.Equal(Enum.GetNames<PlayerNumberKind>().Order(StringComparer.OrdinalIgnoreCase),
            (await Stored(MixEnum.Phoenix2, PlayerOne)).Select(n => n.Number).Order(StringComparer.OrdinalIgnoreCase));
    }
}
