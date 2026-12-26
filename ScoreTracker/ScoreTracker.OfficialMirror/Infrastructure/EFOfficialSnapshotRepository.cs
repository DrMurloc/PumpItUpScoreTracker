using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class EFOfficialSnapshotRepository : IOfficialSnapshotRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFOfficialSnapshotRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<int> CreateRun(MixEnum mix, bool isBaseline, DateTimeOffset startedAt, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var entity = new OfficialLeaderboardSnapshotEntity
        {
            MixId = MixIds.For(mix),
            StartedAt = startedAt,
            LastProgressAt = startedAt,
            IsBaseline = isBaseline,
            Stage = "Created"
        };
        await database.Set<OfficialLeaderboardSnapshotEntity>().AddAsync(entity, ct);
        await database.SaveChangesAsync(ct);
        return entity.Id;
    }

    public async Task UpdateProgress(int snapshotId, string stage, int boardsExpected, int boardsWritten,
        int boardsSkipped, DateTimeOffset at, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.Id == snapshotId)
            .ExecuteUpdateAsync(u => u
                .SetProperty(s => s.Stage, stage)
                .SetProperty(s => s.BoardsExpected, boardsExpected)
                .SetProperty(s => s.BoardsWritten, boardsWritten)
                .SetProperty(s => s.BoardsSkipped, boardsSkipped)
                .SetProperty(s => s.LastProgressAt, at), ct);
    }

    public async Task MarkFailed(int snapshotId, string error, CancellationToken ct)
    {
        var stored = error.Length > 2000 ? error[..2000] : error;
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.Id == snapshotId)
            .ExecuteUpdateAsync(u => u.SetProperty(s => s.Error, stored), ct);
    }

    public async Task Seal(int snapshotId, DateTimeOffset completedAt, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.Id == snapshotId)
            .ExecuteUpdateAsync(u => u
                .SetProperty(s => s.CompletedAt, completedAt)
                .SetProperty(s => s.Stage, "Sealed"), ct);
    }

    public async Task<bool> HasLiveRun(MixEnum mix, DateTimeOffset heartbeatCutoff, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await database.Set<OfficialLeaderboardSnapshotEntity>()
            .AnyAsync(s => s.MixId == mixId && s.CompletedAt == null && s.LastProgressAt >= heartbeatCutoff, ct);
    }

    public async Task<SnapshotRun?> GetLatestSealed(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var entity = await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.MixId == mixId && s.CompletedAt != null)
            .OrderByDescending(s => s.CompletedAt)
            .FirstOrDefaultAsync(ct);
        return entity == null ? null : ToRun(entity);
    }

    public async Task<SnapshotRun?> GetSealedBefore(MixEnum mix, int snapshotId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var completedAt = await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.Id == snapshotId)
            .Select(s => s.CompletedAt)
            .FirstOrDefaultAsync(ct);
        var entity = await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.MixId == mixId && s.CompletedAt != null && s.Id != snapshotId &&
                        (completedAt == null || s.CompletedAt < completedAt))
            .OrderByDescending(s => s.CompletedAt)
            .FirstOrDefaultAsync(ct);
        return entity == null ? null : ToRun(entity);
    }

    public async Task<IReadOnlyList<SnapshotRun>> GetSealedAscending(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return (await database.Set<OfficialLeaderboardSnapshotEntity>()
                .Where(s => s.MixId == mixId && s.CompletedAt != null)
                .OrderBy(s => s.CompletedAt)
                .ToArrayAsync(ct))
            .Select(ToRun).ToArray();
    }

    public async Task<IReadOnlyList<SnapshotRun>> GetRecentRuns(MixEnum mix, int count, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return (await database.Set<OfficialLeaderboardSnapshotEntity>()
                .Where(s => s.MixId == mixId)
                .OrderByDescending(s => s.StartedAt)
                .Take(count)
                .ToArrayAsync(ct))
            .Select(ToRun).ToArray();
    }

    public async Task<IReadOnlyList<SnapshotRun>> GetUnfinishedRuns(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return (await database.Set<OfficialLeaderboardSnapshotEntity>()
                .Where(s => s.MixId == mixId && s.CompletedAt == null)
                .OrderBy(s => s.StartedAt)
                .ToArrayAsync(ct))
            .Select(ToRun).ToArray();
    }

    public async Task<bool> AnySealed(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await database.Set<OfficialLeaderboardSnapshotEntity>()
            .AnyAsync(s => s.MixId == mixId && s.CompletedAt != null, ct);
    }

    public async Task<IReadOnlyList<BoardDimension>> GetBoards(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await database.Set<OfficialLeaderboardEntity>()
            .Where(b => b.MixId == mixId)
            .Select(b => new BoardDimension(b.Id, b.LeaderboardType, b.Name, b.ChartId, b.ChartType, b.Level))
            .ToArrayAsync(ct);
    }

    public async Task<BoardDimension> EnsureBoard(MixEnum mix, string leaderboardType, string name, Guid? chartId,
        string? chartType, int? level, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var entity = await database.Set<OfficialLeaderboardEntity>()
            .FirstOrDefaultAsync(b => b.MixId == mixId && b.LeaderboardType == leaderboardType && b.Name == name,
                ct);
        if (entity == null)
        {
            entity = new OfficialLeaderboardEntity
            {
                MixId = mixId,
                LeaderboardType = leaderboardType,
                Name = name,
                ChartId = chartId,
                ChartType = chartType,
                Level = level
            };
            await database.Set<OfficialLeaderboardEntity>().AddAsync(entity, ct);
            await database.SaveChangesAsync(ct);
        }
        else if (entity.ChartId != chartId || entity.ChartType != chartType || entity.Level != level)
        {
            entity.ChartId = chartId;
            entity.ChartType = chartType;
            entity.Level = level;
            await database.SaveChangesAsync(ct);
        }

        return new BoardDimension(entity.Id, entity.LeaderboardType, entity.Name, entity.ChartId, entity.ChartType,
            entity.Level);
    }

    public async Task<IReadOnlyList<PlayerDimension>> EnsurePlayers(MixEnum mix,
        IReadOnlyCollection<(string Username, Uri? Avatar)> players, DateTimeOffset seenAt, CancellationToken ct)
    {
        if (players.Count == 0) return Array.Empty<PlayerDimension>();

        var normalized = players
            .Select(p => (Username: OfficialPlayerTag.Normalize(p.Username), p.Avatar))
            .GroupBy(p => p.Username, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(p => p.Avatar != null).First())
            .ToArray();

        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var result = new List<PlayerDimension>(normalized.Length);

        foreach (var chunk in normalized.Chunk(500))
        {
            var names = chunk.Select(p => p.Username).ToArray();
            var existing = await database.Set<OfficialPlayerEntity>()
                .Where(p => p.MixId == mixId && names.Contains(p.Username))
                .ToDictionaryAsync(p => p.Username, StringComparer.OrdinalIgnoreCase, ct);

            foreach (var (username, avatar) in chunk)
            {
                if (existing.TryGetValue(username, out var entity))
                {
                    entity.LastSeenAt = seenAt;
                    var incoming = avatar?.ToString();
                    if (incoming != null && entity.AvatarUrl != incoming) entity.AvatarUrl = incoming;
                }
                else
                {
                    entity = new OfficialPlayerEntity
                    {
                        MixId = mixId,
                        Username = username,
                        AvatarUrl = avatar?.ToString(),
                        LastSeenAt = seenAt
                    };
                    await database.Set<OfficialPlayerEntity>().AddAsync(entity, ct);
                    existing[username] = entity;
                }
            }

            await database.SaveChangesAsync(ct);
            result.AddRange(chunk.Select(p => ToPlayer(existing[p.Username])));
        }

        return result;
    }

    private const int SeenChunk = 50;

    public async Task<IReadOnlySet<int>> GetSeenPlayerIds(MixEnum mix, int beforeSnapshotId, PlacementScope scope,
        IReadOnlyCollection<int> playerIds, CancellationToken ct)
    {
        var seen = new HashSet<int>();
        if (playerIds.Count == 0) return seen;

        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        foreach (var chunk in playerIds.Chunk(SeenChunk))
            seen.UnionWith(await SmallPieces.ThenRest(() =>
                Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
                    .Where(p => chunk.Contains(p.PlayerId) && p.SnapshotId < beforeSnapshotId &&
                                database.Set<OfficialLeaderboardSnapshotEntity>()
                                    .Any(s => s.Id == p.SnapshotId && s.MixId == mixId && s.CompletedAt != null) &&
                                database.Set<OfficialLeaderboardEntity>()
                                    .Any(b => b.Id == p.LeaderboardId && b.LeaderboardType == LeaderboardTypes.Chart))
                    .Select(p => p.PlayerId)
                    .Distinct()
                    .ToArrayAsync(ct), ct));
        return seen;
    }

    public async Task<IReadOnlyList<PlayerDimension>> GetPlayers(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return (await database.Set<OfficialPlayerEntity>()
                .Where(p => p.MixId == mixId)
                .ToArrayAsync(ct))
            .Select(ToPlayer).ToArray();
    }

    private const int WriteBatch = 2000;

    public async Task WritePlacements(int snapshotId, IReadOnlyCollection<PlacementRow> rows, CancellationToken ct)
    {
        if (rows.Count == 0) return;

        foreach (var batch in rows.Chunk(WriteBatch))
        {
            await using var database = await _factory.CreateDbContextAsync(ct);
            await AddPlacements(database, snapshotId, batch, ct);
        }
    }

    private static async Task AddPlacements(ChartAttemptDbContext database, int snapshotId,
        IEnumerable<PlacementRow> rows, CancellationToken ct)
    {
        await database.Set<OfficialLeaderboardPlacementEntity>()
            .AddRangeAsync(rows.Select(r => ToEntity(snapshotId, r)), ct);
        await database.SaveChangesAsync(ct);
    }

    private static OfficialLeaderboardPlacementEntity ToEntity(int snapshotId, PlacementRow row) =>
        new()
        {
            SnapshotId = snapshotId,
            LeaderboardId = row.LeaderboardId,
            PlayerId = row.PlayerId,
            Place = row.Place,
            Score = row.Score,
            IsSupplemented = row.IsSupplemented
        };

    private static IQueryable<OfficialLeaderboardPlacementEntity> Scoped(
        IQueryable<OfficialLeaderboardPlacementEntity> placements, PlacementScope scope) =>
        scope == PlacementScope.OfficialOnly ? placements.Where(p => !p.IsSupplemented) : placements;

    public async Task<IReadOnlyList<PlacementRow>> GetPlacements(int snapshotId, PlacementScope scope,
        CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        return await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId)
            .Select(p => new PlacementRow(p.LeaderboardId, p.PlayerId, p.Place, p.Score, p.IsSupplemented))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ChartBoardScore>> GetChartBoardScoresIn(MixEnum mix, int snapshotId,
        PlacementScope scope, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await (
                from placement in Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
                join board in database.Set<OfficialLeaderboardEntity>()
                    on placement.LeaderboardId equals board.Id
                join chart in database.Set<ChartEntity>() on board.ChartId equals chart.Id
                join chartMix in database.Set<ChartMixEntity>() on chart.Id equals chartMix.ChartId
                where placement.SnapshotId == snapshotId
                      && board.MixId == mixId && board.LeaderboardType == "Chart" && board.ChartId != null
                      && chartMix.MixId == mixId
                group new { placement.Score, chart.Type, chartMix.Level } by
                    new { placement.PlayerId, ChartId = chart.Id }
                into scores
                select new ChartBoardScore(scores.Key.PlayerId, scores.Key.ChartId, scores.Min(h => h.Type),
                    scores.Min(h => h.Level), scores.Max(h => h.Score)))
            .ToArrayAsync(ct);
    }

    private const int BoardsReadAtOnce = 25;

    public async Task<IReadOnlyList<PlacementRow>> GetPlacementsInPieces(int snapshotId,
        IReadOnlyCollection<int> leaderboardIds, PlacementScope scope, CancellationToken ct)
    {
        var rows = new List<PlacementRow>();
        foreach (var few in leaderboardIds.Order().Chunk(BoardsReadAtOnce))
            rows.AddRange(await SmallPieces.ThenRest(() => GetBoardPlacements(snapshotId, few, scope, ct), ct));
        return rows;
    }

    private const int RowsSwappedAtOnce = 50;

    public async Task<int> ReplaceSupplemented(int snapshotId, IReadOnlyCollection<PlacementRow> stored,
        IReadOnlyCollection<PlacementRow> wanted, CancellationToken ct)
    {
        var before = stored.Where(r => r.IsSupplemented).ToHashSet();
        var after = wanted.Select(AsStored).ToHashSet();
        var swaps = before.Except(after).Concat(after.Except(before))
            .GroupBy(r => (r.LeaderboardId, r.PlayerId))
            .OrderBy(r => r.Key)
            .ToArray();
        var next = 0;
        while (next < swaps.Length)
        {
            var piece = new List<PlacementRow>();
            do
            {
                piece.AddRange(swaps[next]);
                next++;
            } while (next < swaps.Length && piece.Count + swaps[next].Count() <= RowsSwappedAtOnce);

            await SmallPieces.ThenRest(() => Swap(snapshotId, piece.Where(before.Contains).ToArray(),
                piece.Where(after.Contains).ToArray(), ct), ct);
        }

        return swaps.Length;
    }

    private static PlacementRow AsStored(PlacementRow row) =>
        row with { Score = decimal.Round(row.Score, 2, MidpointRounding.AwayFromZero) };

    private async Task<int> Swap(int snapshotId, IReadOnlyCollection<PlacementRow> old,
        IReadOnlyCollection<PlacementRow> added, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await using var transaction = await database.Database.BeginTransactionAsync(ct);
        database.RemoveRange(old.Select(r => ToEntity(snapshotId, r)));
        await database.SaveChangesAsync(ct);
        database.ChangeTracker.Clear();
        await AddPlacements(database, snapshotId, added, ct);
        await transaction.CommitAsync(ct);
        return old.Count + added.Count;
    }

    public async Task<(int Players, int Rows)> CountSupplemented(int snapshotId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var rows = database.Set<OfficialLeaderboardPlacementEntity>()
            .Where(p => p.SnapshotId == snapshotId && p.IsSupplemented);
        return (await rows.Select(p => p.PlayerId).Distinct().CountAsync(ct), await rows.CountAsync(ct));
    }

    public async Task<bool> AnySupplementedBefore(MixEnum mix, int snapshotId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.MixId == mixId && s.CompletedAt != null && s.Id != snapshotId &&
                        database.Set<OfficialLeaderboardPlacementEntity>()
                            .Any(p => p.SnapshotId == s.Id && p.IsSupplemented))
            .OrderByDescending(s => s.CompletedAt)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(ct) != null;
    }

    public async Task WritePopularity(int snapshotId, IReadOnlyCollection<(Guid ChartId, int Place)> rows,
        CancellationToken ct)
    {
        if (rows.Count == 0) return;
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialChartPopularityEntity>().AddRangeAsync(rows.Select(r =>
            new OfficialChartPopularityEntity
            {
                SnapshotId = snapshotId,
                ChartId = r.ChartId,
                Place = r.Place
            }), ct);
        await database.SaveChangesAsync(ct);
    }

    public async Task DeletePopularity(int snapshotId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialChartPopularityEntity>()
            .Where(p => p.SnapshotId == snapshotId)
            .ExecuteDeleteAsync(ct);
    }


    public async Task<IReadOnlyList<(Guid ChartId, int Place)>> GetPopularity(int snapshotId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        return (await database.Set<OfficialChartPopularityEntity>()
                .Where(p => p.SnapshotId == snapshotId)
                .Select(p => new { p.ChartId, p.Place })
                .ToArrayAsync(ct))
            .Select(p => (p.ChartId, p.Place)).ToArray();
    }

    public async Task<IReadOnlyList<PlayerDimension>> GetPlayersByIds(IReadOnlyCollection<int> playerIds,
        CancellationToken ct)
    {
        if (playerIds.Count == 0) return Array.Empty<PlayerDimension>();
        await using var database = await _factory.CreateDbContextAsync(ct);
        var results = new List<PlayerDimension>(playerIds.Count);
        foreach (var chunk in playerIds.Chunk(1000))
        {
            var ids = chunk;
            results.AddRange((await database.Set<OfficialPlayerEntity>()
                    .Where(p => ids.Contains(p.Id))
                    .ToArrayAsync(ct))
                .Select(ToPlayer));
        }

        return results;
    }

    public async Task<PlayerDimension?> GetPlayerByUsername(MixEnum mix, string username, CancellationToken ct)
    {
        var tag = OfficialPlayerTag.Normalize(username);
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var entity = await database.Set<OfficialPlayerEntity>()
            .FirstOrDefaultAsync(p => p.MixId == mixId && p.Username == tag, ct);
        return entity == null ? null : ToPlayer(entity);
    }

    public async Task<PlayerDimension?> GetPlayerByUserId(MixEnum mix, Guid userId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var entity = await database.Set<OfficialPlayerEntity>()
            .Where(p => p.MixId == mixId && p.UserId == userId)
            .OrderByDescending(p => p.LastSeenAt)
            .FirstOrDefaultAsync(ct);
        return entity == null ? null : ToPlayer(entity);
    }

    public async Task<IReadOnlyList<PlayerDimension>> GetPlayersByUserIds(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, CancellationToken ct)
    {
        if (userIds.Count == 0) return Array.Empty<PlayerDimension>();
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var results = new List<PlayerDimension>(userIds.Count);
        foreach (var chunk in userIds.Chunk(1000))
        {
            var ids = chunk;
            results.AddRange((await database.Set<OfficialPlayerEntity>()
                    .Where(p => p.MixId == mixId && p.UserId != null && ids.Contains(p.UserId.Value))
                    .ToArrayAsync(ct))
                .Select(ToPlayer));
        }

        return results;
    }

    public async Task<IReadOnlyList<string>> GetPlayerNames(MixEnum mix, PlacementScope scope,
        CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var latest = await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.MixId == mixId && s.CompletedAt != null)
            .OrderByDescending(s => s.CompletedAt)
            .Select(s => (int?)s.Id)
            .FirstOrDefaultAsync(ct);
        if (latest == null) return Array.Empty<string>();

        var placed = Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == latest.Value)
            .Select(p => p.PlayerId);

        return await database.Set<OfficialPlayerEntity>()
            .Where(p => p.MixId == mixId && placed.Contains(p.Id))
            .OrderBy(p => p.Username)
            .Select(p => p.Username)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<OfficialPlayerRecord>> SearchPlayersInSnapshot(int snapshotId, string term,
        int take, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(term) || take <= 0) return Array.Empty<OfficialPlayerRecord>();

        await using var database = await _factory.CreateDbContextAsync(ct);
        var rows = await database.Set<OfficialPlayerEntity>()
            .Where(x => x.Username.Contains(term))
            .Where(x => database.Set<OfficialLeaderboardPlacementEntity>()
                .Any(p => p.SnapshotId == snapshotId && p.PlayerId == x.Id))
            .OrderBy(x => x.Username == term ? 0 : x.Username.StartsWith(term) ? 1 : 2)
            .ThenBy(x => x.Username)
            .Select(x => new { x.Id, x.Username, x.AvatarUrl, x.UserId })
            .Take(take)
            .ToArrayAsync(ct);
        return rows
            .Select(x => new OfficialPlayerRecord(x.Id, x.Username,
                x.AvatarUrl == null ? null : new Uri(x.AvatarUrl), x.UserId))
            .ToArray();
    }

    public async Task<IReadOnlyList<string>> FilterNamesInSnapshot(int snapshotId,
        IReadOnlyCollection<string> names, CancellationToken ct)
    {
        if (names.Count == 0) return Array.Empty<string>();

        await using var database = await _factory.CreateDbContextAsync(ct);
        return await database.Set<OfficialPlayerEntity>()
            .Where(x => names.Contains(x.Username))
            .Where(x => database.Set<OfficialLeaderboardPlacementEntity>()
                .Any(p => p.SnapshotId == snapshotId && p.PlayerId == x.Id))
            .Select(x => x.Username)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PlayerDimension>> GetPlayersByUsernames(MixEnum mix,
        IReadOnlyCollection<string> usernames, CancellationToken ct)
    {
        if (usernames.Count == 0) return Array.Empty<PlayerDimension>();
        var tags = usernames.Select(OfficialPlayerTag.Normalize).Distinct().ToArray();
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var entities = await database.Set<OfficialPlayerEntity>()
            .Where(p => p.MixId == mixId && tags.Contains(p.Username))
            .ToArrayAsync(ct);
        return entities.Select(ToPlayer).ToArray();
    }

    public async Task<IReadOnlyList<PlayerChartPlacement>> GetChartPlacementsFor(int snapshotId,
        IReadOnlyCollection<int> playerIds, IReadOnlyCollection<Guid> chartIds, PlacementScope scope,
        CancellationToken ct)
    {
        if (playerIds.Count == 0 || chartIds.Count == 0) return Array.Empty<PlayerChartPlacement>();
        await using var database = await _factory.CreateDbContextAsync(ct);
        return await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId && playerIds.Contains(p.PlayerId))
            .Join(database.Set<OfficialLeaderboardEntity>()
                    .Where(b => b.LeaderboardType == LeaderboardTypes.Chart
                                && b.ChartId != null && chartIds.Contains(b.ChartId.Value)),
                p => p.LeaderboardId, b => b.Id,
                (p, b) => new PlayerChartPlacement(p.PlayerId, b.ChartId!.Value, p.Place, p.Score))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<BoardChartScoreRow>> GetChartScoresIn(int snapshotId,
        PlacementScope scope, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var rows = await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId)
            .Join(database.Set<OfficialLeaderboardEntity>()
                    .Where(b => b.LeaderboardType == LeaderboardTypes.Chart
                                && b.ChartId != null && b.Level != null),
                p => p.LeaderboardId, b => b.Id,
                (p, b) => new
                {
                    p.PlayerId, ChartId = b.ChartId!.Value, Level = b.Level!.Value, b.ChartType, p.Score
                })
            .GroupBy(x => new { x.PlayerId, x.ChartId, x.Level, x.ChartType })
            .Select(g => new
            {
                g.Key.PlayerId, g.Key.ChartId, g.Key.Level, g.Key.ChartType, Score = (int)g.Max(x => x.Score)
            })
            .ToArrayAsync(ct);

        return rows
            .Where(r => Enum.TryParse<ChartType>(r.ChartType, out _))
            .Select(r => new BoardChartScoreRow(r.PlayerId, r.ChartId, r.Level, r.Score,
                Enum.Parse<ChartType>(r.ChartType!)))
            .ToArray();
    }

    public async Task<IReadOnlyList<PlacementRow>> GetBoardPlacements(int snapshotId, int leaderboardId,
        PlacementScope scope, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        return await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId && p.LeaderboardId == leaderboardId)
            .OrderBy(p => p.Place)
            .Select(p => new PlacementRow(p.LeaderboardId, p.PlayerId, p.Place, p.Score, p.IsSupplemented))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PlacementRow>> GetBoardPlacements(int snapshotId,
        IReadOnlyCollection<int> leaderboardIds, PlacementScope scope, CancellationToken ct)
    {
        if (leaderboardIds.Count == 0) return Array.Empty<PlacementRow>();
        await using var database = await _factory.CreateDbContextAsync(ct);
        return await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId && leaderboardIds.Contains(p.LeaderboardId))
            .OrderBy(p => p.LeaderboardId).ThenBy(p => p.Place)
            .Select(p => new PlacementRow(p.LeaderboardId, p.PlayerId, p.Place, p.Score, p.IsSupplemented))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PlacementDetail>> GetPlacementDetails(int snapshotId, PlacementScope scope,
        CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        return await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId)
            .Join(database.Set<OfficialLeaderboardEntity>(), p => p.LeaderboardId, b => b.Id,
                (p, b) => new PlacementDetail(p.PlayerId, p.LeaderboardId, b.LeaderboardType, b.Name, b.ChartId,
                    b.ChartType, b.Level, p.Place, p.Score, p.IsSupplemented))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<PlayerTimelineRow>> GetPlayerTimeline(int playerId, PlacementScope scope,
        CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        return (await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
                .Where(p => p.PlayerId == playerId)
                .Join(database.Set<OfficialLeaderboardSnapshotEntity>().Where(s => s.CompletedAt != null),
                    p => p.SnapshotId, s => s.Id, (p, s) => new { p, s })
                .Join(database.Set<OfficialLeaderboardEntity>(), ps => ps.p.LeaderboardId, b => b.Id,
                    (ps, b) => new
                    {
                        ps.p.SnapshotId,
                        CompletedAt = ps.s.CompletedAt!.Value,
                        b.LeaderboardType,
                        b.Name,
                        b.ChartId,
                        ps.p.Place,
                        ps.p.Score,
                        ps.p.IsSupplemented
                    })
                .OrderBy(r => r.CompletedAt)
                .ToArrayAsync(ct))
            .Select(r => new PlayerTimelineRow(r.SnapshotId, r.CompletedAt, r.LeaderboardType, r.Name, r.ChartId,
                r.Place, r.Score, r.IsSupplemented))
            .ToArray();
    }

    public async Task<IReadOnlyList<AccountPlacement>> GetAccountPlacements(MixEnum mix, DateTimeOffset from,
        DateTimeOffset until, int minimumNames, Guid? userId, PlacementScope scope, CancellationToken ct)
    {
        var mixId = MixIds.For(mix);
        var best = new Dictionary<(Guid, Guid), HeldPlace>();
        var first = new List<HeldPlace>();
        await foreach (var held in PlacesByWeek(mixId, from, until, minimumNames, userId, scope, ct))
        {
            if (held.Place == 1) first.Add(held);
            if (!best.TryGetValue((held.UserId, held.ChartId), out var kept) || held.Place < kept.Place
                || (held.Place == kept.Place && held.CompletedAt >= kept.CompletedAt))
                best[(held.UserId, held.ChartId)] = held;
        }

        var weeksInFirst = first.ToLookup(h => (h.UserId, h.ChartId), h => h.CompletedAt);
        return best.Values.Select(h => new AccountPlacement(h.UserId, h.ChartId, h.Place, h.Names, h.NamesInFirst)
            { WeeksInFirst = weeksInFirst[(h.UserId, h.ChartId)].ToArray() }).ToArray();
    }

    private async IAsyncEnumerable<HeldPlace> PlacesByWeek(Guid mixId, DateTimeOffset from, DateTimeOffset until,
        int minimumNames, Guid? userId, PlacementScope scope, [EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var (week, boards) in await WeekByWeek(mixId, from, until, userId, ct))
        {
            var places = await SmallPieces.ThenRest(async () =>
            {
                await using var database = await _factory.CreateDbContextAsync(ct);
                return await HeldPlaces(database,
                        database.Set<OfficialLeaderboardSnapshotEntity>().Where(w => w.Id == week),
                        PlacementsOn(database, week, boards, scope), TagsOf(database, mixId, userId), minimumNames)
                    .ToArrayAsync(ct);
            }, ct);
            foreach (var held in places) yield return held;
        }
    }

    private async Task<IReadOnlyList<(int Week, (int First, int Last) Boards)>> WeekByWeek(Guid mixId,
        DateTimeOffset from, DateTimeOffset until, Guid? userId, CancellationToken ct)
    {
        int[] weeks;
        await using (var database = await _factory.CreateDbContextAsync(ct))
        {
            weeks = userId != null && !await TagsOf(database, mixId, userId).AnyAsync(ct)
                ? Array.Empty<int>()
                : await FinishedWeeks(database, mixId, from, until).OrderBy(w => w.CompletedAt).Select(w => w.Id).ToArrayAsync(ct);
        }

        var pieces = userId == null ? await ChartBoardsInPieces(mixId, ct) : AllBoards;
        return weeks.SelectMany(week => pieces.Select(boards => (week, boards))).ToArray();
    }

    private static IQueryable<HeldPlace> HeldPlaces(ChartAttemptDbContext database,
        IQueryable<OfficialLeaderboardSnapshotEntity> weeks, IQueryable<OfficialLeaderboardPlacementEntity> placements,
        IQueryable<OfficialPlayerEntity> tags, int minimumNames)
    {
        var bigEnough = from p in placements
            join week in weeks on p.SnapshotId equals week.Id
            group p by new { p.SnapshotId, p.LeaderboardId }
            into board
            where board.Count() >= minimumNames
            select new
            {
                board.Key.SnapshotId, board.Key.LeaderboardId, Names = board.Count(),
                NamesInFirst = board.Count(p => p.Place == 1)
            };
        return from p in placements
            join tag in tags on p.PlayerId equals tag.Id
            join week in weeks on p.SnapshotId equals week.Id
            join board in ChartBoards(database) on p.LeaderboardId equals board.Id
            join names in bigEnough on new { p.SnapshotId, p.LeaderboardId }
                equals new { names.SnapshotId, names.LeaderboardId }
            select new HeldPlace
            {
                UserId = tag.UserId!.Value, ChartId = board.ChartId!.Value, Place = p.Place, Names = names.Names,
                NamesInFirst = names.NamesInFirst, CompletedAt = week.CompletedAt!.Value
            };
    }

    private sealed class HeldPlace
    {
        public Guid UserId { get; init; }
        public Guid ChartId { get; init; }
        public int Place { get; init; }
        public int Names { get; init; }
        public int NamesInFirst { get; init; }
        public DateTimeOffset CompletedAt { get; init; }
    }

    private static IQueryable<OfficialLeaderboardSnapshotEntity> FinishedWeeks(ChartAttemptDbContext database,
        Guid mixId, DateTimeOffset from, DateTimeOffset until) =>
        database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.MixId == mixId && s.CompletedAt >= from && s.CompletedAt < until);

    private static IQueryable<OfficialLeaderboardEntity> ChartBoards(ChartAttemptDbContext database) =>
        database.Set<OfficialLeaderboardEntity>()
            .Where(b => b.LeaderboardType == LeaderboardTypes.Chart && b.ChartId != null);

    private static IQueryable<OfficialPlayerEntity> TagsOf(ChartAttemptDbContext database, Guid mixId,
        Guid? userId = null)
    {
        var tags = database.Set<OfficialPlayerEntity>().Where(p => p.MixId == mixId && p.UserId != null);
        return userId == null ? tags : tags.Where(p => p.UserId == userId);
    }

    internal const int BoardsCountedAtOnce = 200;

    private static readonly IReadOnlyList<(int First, int Last)> AllBoards = new[] { (0, int.MaxValue) };

    private async Task<IReadOnlyList<(int First, int Last)>> ChartBoardsInPieces(Guid mixId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var boards = await ChartBoards(database).Where(b => b.MixId == mixId).Select(b => b.Id).Order()
            .ToArrayAsync(ct);
        return boards.Chunk(BoardsCountedAtOnce).Select(few => (few[0], few[^1])).ToArray();
    }

    private static IQueryable<OfficialLeaderboardPlacementEntity> PlacementsOn(ChartAttemptDbContext database,
        int snapshotId, (int First, int Last) boards, PlacementScope scope)
    {
        var (first, last) = boards;
        return Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
            .Where(p => p.SnapshotId == snapshotId && p.LeaderboardId >= first && p.LeaderboardId <= last);
    }

    public async Task<IReadOnlyList<AccountOnBoard>> GetAccountsOnChartBoards(MixEnum mix, DateTimeOffset from,
        DateTimeOffset until, Guid? userId, PlacementScope scope, CancellationToken ct)
    {
        var mixId = MixIds.For(mix);
        var lastWeekOn = new Dictionary<(Guid UserId, Guid ChartId), int>();
        var pieces = await WeekByWeek(mixId, from, until, userId, ct);
        foreach (var (week, boards) in pieces)
        {
            var names = await SmallPieces.ThenRest(async () =>
            {
                await using var database = await _factory.CreateDbContextAsync(ct);
                return await (from p in PlacementsOn(database, week, boards, scope)
                        join tag in TagsOf(database, mixId, userId) on p.PlayerId equals tag.Id
                        join board in ChartBoards(database) on p.LeaderboardId equals board.Id
                        select new { UserId = tag.UserId!.Value, ChartId = board.ChartId!.Value })
                    .ToArrayAsync(ct);
            }, ct);
            foreach (var name in names) lastWeekOn[(name.UserId, name.ChartId)] = week;
        }

        return lastWeekOn.Select(on => new AccountOnBoard(on.Key.UserId, on.Key.ChartId, on.Value == pieces[^1].Week)).ToArray();
    }

    private const int PlayersReadAtOnce = 25;

    public async Task<IReadOnlyList<WeekOnBoards>> GetWeeksOnBoards(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, DateTimeOffset until, PlacementScope scope, CancellationToken ct)
    {
        var mixId = MixIds.For(mix);
        var weeks = new List<WeekOnBoards>();
        foreach (var few in userIds.Chunk(PlayersReadAtOnce))
            weeks.AddRange(await SmallPieces.ThenRest(async () =>
            {
                await using var database = await _factory.CreateDbContextAsync(ct);
                return await (from tag in TagsOf(database, mixId).Where(tag => few.Contains(tag.UserId!.Value))
                        join p in Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope) on tag.Id equals p.PlayerId
                        join week in FinishedWeeks(database, mixId, DateTimeOffset.MinValue, until) on p.SnapshotId equals week.Id
                        group p by new { UserId = tag.UserId!.Value, CompletedAt = week.CompletedAt!.Value }
                        into names
                        select new WeekOnBoards(names.Key.UserId, names.Key.CompletedAt,
                            names.Select(p => p.LeaderboardId).Distinct().Count(), names.Min(p => p.Place)))
                    .ToArrayAsync(ct);
            }, ct));

        return weeks;
    }

    public async Task<IReadOnlyDictionary<Guid, double>> GetAveragePopularity(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await (from p in database.Set<OfficialChartPopularityEntity>()
                join week in database.Set<OfficialLeaderboardSnapshotEntity>()
                        .Where(s => s.MixId == mixId && s.CompletedAt != null)
                    on p.SnapshotId equals week.Id
                group p by p.ChartId
                into chart
                select new { ChartId = chart.Key, Place = chart.Average(p => p.Place) })
            .ToDictionaryAsync(chart => chart.ChartId, chart => chart.Place, ct);
    }

    public async Task<IReadOnlyList<(int SnapshotId, Guid ChartId, int Place)>> GetPopularityHistory(MixEnum mix,
        int snapshots, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var snapshotIds = await database.Set<OfficialLeaderboardSnapshotEntity>()
            .Where(s => s.MixId == mixId && s.CompletedAt != null)
            .OrderByDescending(s => s.CompletedAt)
            .Take(snapshots)
            .Select(s => s.Id)
            .ToArrayAsync(ct);
        var ordering = snapshotIds.Select((id, index) => (id, index))
            .ToDictionary(x => x.id, x => x.index);
        return (await database.Set<OfficialChartPopularityEntity>()
                .Where(p => snapshotIds.Contains(p.SnapshotId))
                .Select(p => new { p.SnapshotId, p.ChartId, p.Place })
                .ToArrayAsync(ct))
            .OrderBy(p => ordering[p.SnapshotId])
            .Select(p => (p.SnapshotId, p.ChartId, p.Place))
            .ToArray();
    }

    public async Task<IReadOnlyList<(int SnapshotId, DateTimeOffset CompletedAt, decimal MinScore, int Count)>>
        GetBoardFloorHistory(MixEnum mix, string boardName, int depth, PlacementScope scope, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return (await Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
                .Where(p => p.Place <= depth)
                .Join(database.Set<OfficialLeaderboardEntity>()
                        .Where(b => b.MixId == mixId && b.LeaderboardType == LeaderboardTypes.Rating &&
                                    b.Name == boardName),
                    p => p.LeaderboardId, b => b.Id, (p, _) => p)
                .Join(database.Set<OfficialLeaderboardSnapshotEntity>().Where(s => s.CompletedAt != null),
                    p => p.SnapshotId, s => s.Id, (p, s) => new { p, CompletedAt = s.CompletedAt!.Value })
                .GroupBy(ps => new { ps.p.SnapshotId, ps.CompletedAt })
                .Select(g => new
                {
                    g.Key.SnapshotId,
                    g.Key.CompletedAt,
                    MinScore = g.Min(ps => ps.p.Score),
                    Count = g.Count()
                })
                .OrderBy(g => g.CompletedAt)
                .ToArrayAsync(ct))
            .Select(g => (g.SnapshotId, g.CompletedAt, g.MinScore, g.Count))
            .ToArray();
    }

    public async Task<IReadOnlyList<ChartBoardDepth>> GetChartBoardDepths(int snapshotId, PlacementScope scope,
        CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        return await (
                from placement in Scoped(database.Set<OfficialLeaderboardPlacementEntity>(), scope)
                join board in database.Set<OfficialLeaderboardEntity>() on placement.LeaderboardId equals board.Id
                where placement.SnapshotId == snapshotId && board.LeaderboardType == LeaderboardTypes.Chart &&
                      board.ChartId != null
                group placement.Score by new { board.Id, ChartId = board.ChartId!.Value }
                into rows
                select new ChartBoardDepth(rows.Key.Id, rows.Key.ChartId, rows.Count(), rows.Min()))
            .ToArrayAsync(ct);
    }

    public async Task UpsertMissingCharts(MixEnum mix, IReadOnlyCollection<MissingChartSighting> sightings,
        DateTimeOffset seenAt, CancellationToken ct)
    {
        if (sightings.Count == 0) return;
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var existing = await database.Set<OfficialMissingChartEntity>()
            .Where(m => m.MixId == mixId)
            .ToArrayAsync(ct);
        var known = existing.ToDictionary(
            m => (m.SongName, m.ChartType, m.Level),
            m => m);
        foreach (var sighting in sightings
                     .GroupBy(s => (s.SongName, s.ChartType, s.Level))
                     .Select(g => g.First()))
            if (known.TryGetValue((sighting.SongName, sighting.ChartType, sighting.Level), out var entity))
            {
                entity.LastIdentified = seenAt;
            }
            else
            {
                await database.Set<OfficialMissingChartEntity>().AddAsync(new OfficialMissingChartEntity
                {
                    MixId = mixId,
                    SongName = sighting.SongName,
                    ChartType = sighting.ChartType,
                    Level = sighting.Level,
                    FirstIdentified = seenAt,
                    LastIdentified = seenAt
                }, ct);
            }

        await database.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<MissingChartRow>> GetMissingCharts(MixEnum mix, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        return await database.Set<OfficialMissingChartEntity>()
            .Where(m => m.MixId == mixId)
            .OrderByDescending(m => m.LastIdentified).ThenBy(m => m.SongName)
            .Select(m => new MissingChartRow(m.Id, m.SongName, m.ChartType, m.Level, m.FirstIdentified,
                m.LastIdentified))
            .ToArrayAsync(ct);
    }

    public async Task DeleteMissingChart(int id, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialMissingChartEntity>().Where(m => m.Id == id).ExecuteDeleteAsync(ct);
    }

    private static SnapshotRun ToRun(OfficialLeaderboardSnapshotEntity entity)
    {
        return new SnapshotRun(entity.Id, entity.StartedAt, entity.CompletedAt, entity.IsBaseline, entity.Stage,
            entity.BoardsExpected, entity.BoardsWritten, entity.BoardsSkipped, entity.Error, entity.LastProgressAt);
    }

    private static PlayerDimension ToPlayer(OfficialPlayerEntity entity)
    {
        return new PlayerDimension(entity.Id, entity.Username,
            entity.AvatarUrl == null ? null : new Uri(entity.AvatarUrl, UriKind.Absolute), entity.UserId,
            entity.LastSeenAt);
    }
}
