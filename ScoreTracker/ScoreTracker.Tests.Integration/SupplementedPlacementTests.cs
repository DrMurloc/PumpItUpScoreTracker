using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class SupplementedPlacementTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Week1 = new(2026, 8, 2, 16, 30, 0, TimeSpan.Zero);
    private readonly SqlServerFixture _fixture;

    public SupplementedPlacementTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFOfficialSnapshotRepository Snapshots() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
    private EFOfficialRecordRepository Records() => new(_fixture.DbContextFactory);
    private EFAccountPurgeRepository Purge() => new(_fixture.DbContextFactory);

    private sealed record Seeded(int SnapshotId, BoardDimension Board, PlayerDimension Official,
        PlayerDimension Ours);

    private async Task<Seeded> SeedBothReadings(Guid? ourUserId = null)
    {
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        var snapshotId = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week1, ct);
        var board = await snapshots.EnsureBoard(MixEnum.Phoenix2, LeaderboardTypes.Chart, "Bee S17",
            Guid.NewGuid(), "Single", 17, ct);
        var players = await snapshots.EnsurePlayers(MixEnum.Phoenix2,
            new[] { ("OFFICIAL#1", (Uri?)null), ("OURS#2", (Uri?)null) }, Week1, ct);

        await snapshots.WritePlacements(snapshotId, new[]
        {
            new PlacementRow(board.Id, players[0].Id, 1, 990_000),
            new PlacementRow(board.Id, players[1].Id, 2, 970_000, true)
        }, ct);
        await snapshots.Seal(snapshotId, Week1.AddMinutes(40), ct);

        if (ourUserId != null)
            await new EFOfficialPlayerIdentityRepository(_fixture.DbContextFactory)
                .LinkPlayer(MixEnum.Phoenix2, "OURS#2", ourUserId.Value, Week1, ct);

        return new Seeded(snapshotId, board, players[0], players[1]);
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-005")]
    [Trait("Verifies", "SUPPL-011")]
    public async Task EveryOfficialReadPathIgnoresSupplementedRows()
    {
        var s = await SeedBothReadings();
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        const PlacementScope official = PlacementScope.OfficialOnly;

        Assert.Single(await snapshots.GetPlacements(s.SnapshotId, official, ct));
        Assert.Single(await snapshots.GetBoardPlacements(s.SnapshotId, s.Board.Id, official, ct));
        Assert.Single(await snapshots.GetBoardPlacements(s.SnapshotId, new[] { s.Board.Id }, official, ct));
        Assert.Single(await snapshots.GetPlacementDetails(s.SnapshotId, official, ct));
        Assert.Single(await snapshots.GetPlayerTimeline(s.Official.Id, official, ct));
        Assert.Empty(await snapshots.GetPlayerTimeline(s.Ours.Id, official, ct));

        var seen = await snapshots.GetSeenPlayerIds(MixEnum.Phoenix2, s.SnapshotId + 1, official,
            new[] { s.Official.Id, s.Ours.Id }, ct);
        Assert.Contains(s.Official.Id, seen);
        Assert.DoesNotContain(s.Ours.Id, seen);

        Assert.Single(await snapshots.GetPlayerNames(MixEnum.Phoenix2, official, ct));
    }

    [Fact]
    [Trait("Verifies", "OPLAYER-005")]
    public async Task TheSupplementedReadingSeesBoth()
    {
        var s = await SeedBothReadings();
        var snapshots = Snapshots();
        var ct = CancellationToken.None;
        const PlacementScope both = PlacementScope.IncludingSupplemented;

        Assert.Equal(2, (await snapshots.GetPlacements(s.SnapshotId, both, ct)).Count);
        Assert.Equal(2, (await snapshots.GetBoardPlacements(s.SnapshotId, s.Board.Id, both, ct)).Count);
        Assert.Equal(2, (await snapshots.GetPlacementDetails(s.SnapshotId, both, ct)).Count);
        Assert.Equal(2, (await snapshots.GetPlayerNames(MixEnum.Phoenix2, both, ct)).Count);
        Assert.Single(await snapshots.GetPlayerTimeline(s.Ours.Id, both, ct));
    }

    [Fact]
    public async Task TheReadingFlagSurvivesTheRoundTrip()
    {
        var s = await SeedBothReadings();

        var rows = await Snapshots().GetPlacements(s.SnapshotId, PlacementScope.IncludingSupplemented,
            CancellationToken.None);

        Assert.True(rows.Single(r => r.PlayerId == s.Ours.Id).IsSupplemented);
        Assert.False(rows.Single(r => r.PlayerId == s.Official.Id).IsSupplemented);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-009")]
    public async Task ARollUpReplacesItsOwnRowsRatherThanDoublingThem()
    {
        var s = await SeedBothReadings();
        var snapshots = Snapshots();
        var ct = CancellationToken.None;

        await snapshots.ReplaceSupplemented(s.SnapshotId,
            await snapshots.GetPlacements(s.SnapshotId, PlacementScope.IncludingSupplemented, ct),
            new[] { new PlacementRow(s.Board.Id, s.Ours.Id, 2, 975_000, true) }, ct);

        var rows = await snapshots.GetPlacements(s.SnapshotId, PlacementScope.IncludingSupplemented, ct);
        Assert.Equal(2, rows.Count);
        Assert.Equal(975_000, rows.Single(r => r.IsSupplemented).Score);
        Assert.Equal(990_000, rows.Single(r => !r.IsSupplemented).Score);
    }

    [Fact]
    public async Task AWriteLargerThanOneBatchLandsInFull()
    {
        var s = await SeedBothReadings();
        var ct = CancellationToken.None;
        var players = await Snapshots().EnsurePlayers(MixEnum.Phoenix2,
            Enumerable.Range(1, 2_500).Select(i => ($"BULK{i}#0", (Uri?)null)).ToArray(), Week1, ct);

        await Snapshots().WritePlacements(s.SnapshotId, players
            .Select((p, i) => new PlacementRow(s.Board.Id, p.Id, 100 + i, 900_000 - i, true))
            .ToArray(), ct);

        var rows = await Snapshots().GetPlacements(s.SnapshotId, PlacementScope.IncludingSupplemented, ct);
        Assert.Equal(2_501, rows.Count(r => r.IsSupplemented));
    }

    [Fact]
    [Trait("Verifies", "PURGE-005")]
    public async Task DeletingAnAccountTakesItsSupplementedRowsAndLeavesTheOfficialOnes()
    {
        var userId = Guid.NewGuid();
        var s = await SeedBothReadings(userId);
        var ct = CancellationToken.None;

        await Purge().UnlinkUser(userId, ct);

        var rows = await Snapshots().GetPlacements(s.SnapshotId, PlacementScope.IncludingSupplemented, ct);
        Assert.Equal(s.Official.Id, Assert.Single(rows).PlayerId);
    }

    [Fact]
    [Trait("Verifies", "PURGE-004")]
    public async Task DeletingAnAccountLeavesAStrangersSupplementedRowsAlone()
    {
        var s = await SeedBothReadings(Guid.NewGuid());
        var ct = CancellationToken.None;

        await Purge().UnlinkUser(Guid.NewGuid(), ct);

        Assert.Equal(2, (await Snapshots().GetPlacements(s.SnapshotId, PlacementScope.IncludingSupplemented, ct))
            .Count);
    }

    [Fact]
    [Trait("Verifies", "SUPPL-010")]
    public async Task HighlightsAreStoredAndReadPerReading()
    {
        var s = await SeedBothReadings();
        var records = Records();
        var ct = CancellationToken.None;

        await records.WriteHighlights(s.SnapshotId, MixEnum.Phoenix2, new[]
        {
            new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null, 0, null, 1, 2, 3)
        }, false, ct);
        await records.WriteHighlights(s.SnapshotId, MixEnum.Phoenix2, new[]
        {
            new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null, 0, null, 9, 8, 7)
        }, true, ct);

        Assert.Equal(1, (await records.GetHighlights(s.SnapshotId, false, ct)).Single().Score);
        Assert.Equal(9, (await records.GetHighlights(s.SnapshotId, true, ct)).Single().Score);

        await records.DeleteHighlights(s.SnapshotId, true, ct);
        Assert.Single(await records.GetHighlights(s.SnapshotId, false, ct));
        Assert.Empty(await records.GetHighlights(s.SnapshotId, true, ct));

        await records.WriteHighlights(s.SnapshotId, MixEnum.Phoenix2, new[]
        {
            new HighlightRow(HighlightKinds.WeeklyPulse, 1, null, null, null, null, null, 0, null, 9, 8, 7)
        }, true, ct);
        await records.DeleteHighlights(s.SnapshotId, false, ct);
        Assert.Empty(await records.GetHighlights(s.SnapshotId, false, ct));
        Assert.Single(await records.GetHighlights(s.SnapshotId, true, ct));
    }

    [Fact]
    [Trait("Verifies", "SUPPL-010")]
    public async Task OnlyAnotherSealedWeekOfTheMixAnswersTheBaselineQuestion()
    {
        var ct = CancellationToken.None;
        var snapshots = Snapshots();
        var s = await SeedBothReadings();
        var next = await snapshots.CreateRun(MixEnum.Phoenix2, false, Week1.AddDays(7), ct);

        Assert.False(await snapshots.AnySupplementedBefore(MixEnum.Phoenix2, s.SnapshotId, ct));
        Assert.True(await snapshots.AnySupplementedBefore(MixEnum.Phoenix2, next, ct));
        Assert.False(await snapshots.AnySupplementedBefore(MixEnum.Phoenix, next, ct));

        var (players, rows) = await snapshots.CountSupplemented(s.SnapshotId, ct);
        Assert.Equal(1, players);
        Assert.Equal(1, rows);
    }
}
