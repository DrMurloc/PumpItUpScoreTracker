using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class EFOfficialPlayerIdentityRepository : IOfficialPlayerIdentityRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFOfficialPlayerIdentityRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<string> LinkPlayer(MixEnum mix, string username, Guid userId, DateTimeOffset seenAt,
        CancellationToken ct)
    {
        username = OfficialPlayerTag.Normalize(username);
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var entity = await database.Set<OfficialPlayerEntity>()
            .FirstOrDefaultAsync(p => p.MixId == mixId && p.Username == username, ct);
        if (entity == null)
        {
            entity = new OfficialPlayerEntity
            {
                MixId = mixId,
                Username = username,
                LastSeenAt = seenAt
            };
            await database.Set<OfficialPlayerEntity>().AddAsync(entity, ct);
        }

        entity.UserId = userId;
        entity.UserIdSource = "Import";
        await database.SaveChangesAsync(ct);
        return username;
    }

    public async Task<IReadOnlyList<PlayerDimension>> EnsureGameTagLinks(MixEnum mix,
        IReadOnlyCollection<(string Username, Guid UserId)> pairs, DateTimeOffset seenAt, CancellationToken ct)
    {
        if (pairs.Count == 0) return Array.Empty<PlayerDimension>();

        var normalized = pairs
            .Select(p => (Username: OfficialPlayerTag.Normalize(p.Username), p.UserId))
            .Where(p => p.Username.Length > 0)
            .ToArray();
        var tags = normalized.Select(p => p.Username).Distinct().ToArray();

        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var existing = await database.Set<OfficialPlayerEntity>()
            .Where(p => p.MixId == mixId && tags.Contains(p.Username))
            .ToDictionaryAsync(p => p.Username, ct);

        foreach (var (username, userId) in normalized)
        {
            if (!existing.TryGetValue(username, out var entity))
            {
                entity = new OfficialPlayerEntity
                {
                    MixId = mixId, Username = username, LastSeenAt = seenAt,
                    UserId = userId, UserIdSource = "GameTag"
                };
                existing[username] = entity;
                await database.Set<OfficialPlayerEntity>().AddAsync(entity, ct);
                continue;
            }

            if (entity.UserId == null)
            {
                entity.UserId = userId;
                entity.UserIdSource = "GameTag";
            }
        }

        await database.SaveChangesAsync(ct);
        return normalized
            .Select(p => existing[p.Username])
            .DistinctBy(e => e.Id)
            .Select(e => new PlayerDimension(e.Id, e.Username,
                e.AvatarUrl == null ? null : new Uri(e.AvatarUrl, UriKind.Absolute), e.UserId, e.LastSeenAt))
            .ToArray();
    }

    public async Task RelinkUser(Guid fromUserId, Guid toUserId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialPlayerEntity>()
            .Where(p => p.UserId == fromUserId)
            .ExecuteUpdateAsync(u => u.SetProperty(p => p.UserId, toUserId), ct);
    }

    public async Task<IReadOnlyList<RenameProposal>> WriteFindings(MixEnum mix,
        IReadOnlyCollection<RenameProposal> findings, CancellationToken ct)
    {
        if (findings.Count == 0) return Array.Empty<RenameProposal>();
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var oldIds = findings.Select(p => p.OldPlayerId).ToArray();
        var existingPairs = (await database.Set<OfficialPlayerRenameProposalEntity>()
                .Where(p => p.MixId == mixId && oldIds.Contains(p.OldPlayerId))
                .Select(p => new { p.OldPlayerId, p.NewPlayerId })
                .ToArrayAsync(ct))
            .Select(p => (p.OldPlayerId, p.NewPlayerId))
            .ToHashSet();

        var written = new List<(OfficialPlayerRenameProposalEntity Entity, RenameProposal Finding)>();
        foreach (var finding in findings.Where(p =>
                     !existingPairs.Contains((p.OldPlayerId, p.NewPlayerId))))
        {
            var entity = new OfficialPlayerRenameProposalEntity
            {
                MixId = mixId,
                OldPlayerId = finding.OldPlayerId,
                NewPlayerId = finding.NewPlayerId,
                OldUsername = finding.OldUsername,
                NewUsername = finding.NewUsername,
                Verdict = finding.Verdict,
                OldPlacements = finding.Evidence.OldPlacements,
                BoardsPresent = finding.Evidence.BoardsPresent,
                ExactNonPgMatches = finding.Evidence.ExactNonPgMatches,
                ExactPerfectGames = finding.Evidence.ExactPerfectGames,
                RunnerUpExactMatches = finding.Evidence.RunnerUpExactMatches,
                SuspiciousAbsences = finding.Evidence.SuspiciousAbsences,
                AvatarMatched = finding.Evidence.AvatarMatched,
                Status = ProposalStatuses.Pending,
                CreatedSnapshotId = finding.CreatedSnapshotId
            };
            await database.Set<OfficialPlayerRenameProposalEntity>().AddAsync(entity, ct);
            written.Add((entity, finding));
        }

        await database.SaveChangesAsync(ct);
        return written.Select(w => w.Finding with { Id = w.Entity.Id, Mix = mix }).ToArray();
    }

    private const int ResolvedHistoryShown = 200;

    public async Task<IReadOnlyList<RenameProposal>> GetFindings(MixEnum mix, bool unresolvedOnly,
        CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var mixId = MixIds.For(mix);
        var unresolved = await database.Set<OfficialPlayerRenameProposalEntity>()
            .Where(p => p.MixId == mixId && p.Status == ProposalStatuses.Pending)
            .OrderByDescending(p => p.Id)
            .Select(p => Project(p, mix))
            .ToArrayAsync(ct);
        if (unresolvedOnly) return unresolved;

        var resolved = await database.Set<OfficialPlayerRenameProposalEntity>()
            .Where(p => p.MixId == mixId && p.Status != ProposalStatuses.Pending)
            .OrderByDescending(p => p.Id)
            .Take(ResolvedHistoryShown)
            .Select(p => Project(p, mix))
            .ToArrayAsync(ct);
        return unresolved.Concat(resolved).ToArray();
    }

    public async Task<RenameProposal?> GetProposal(int id, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var row = await database.Set<OfficialPlayerRenameProposalEntity>()
            .Where(p => p.Id == id)
            .Select(p => new { Entity = p, p.MixId })
            .FirstOrDefaultAsync(ct);
        return row == null ? null : Project(row.Entity, MixIds.ToEnum(row.MixId));
    }

    private static RenameProposal Project(OfficialPlayerRenameProposalEntity p, MixEnum mix) =>
        new(p.Id, p.OldPlayerId, p.NewPlayerId, p.OldUsername, p.NewUsername, p.Verdict,
            new RenameEvidence(p.OldPlacements, p.BoardsPresent, p.ExactNonPgMatches, p.ExactPerfectGames,
                p.RunnerUpExactMatches, p.SuspiciousAbsences, p.AvatarMatched),
            p.Status, p.CreatedSnapshotId, mix);

    public async Task SetProposalStatus(int id, string status, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        await database.Set<OfficialPlayerRenameProposalEntity>()
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, status), ct);
    }

    private const int RowsAtOnce = 100;

    public async Task<MergeOutcome> MergePlayers(int oldPlayerId, int newPlayerId, CancellationToken ct)
    {
        if (await Refusal(oldPlayerId, newPlayerId, ct) is { } refusal) return refusal;

        while (true)
        {
            var started = Stopwatch.GetTimestamp();
            if (await MoveNewestRows(oldPlayerId, newPlayerId, ct)) return MergeOutcome.Merged;

            await SmallPieces.RestSince(started, ct);
        }
    }

    private async Task<MergeOutcome?> Refusal(int oldPlayerId, int newPlayerId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var accounts = await database.Set<OfficialPlayerEntity>()
            .Where(p => p.Id == oldPlayerId || p.Id == newPlayerId)
            .Select(p => new { p.Id, p.UserId })
            .ToArrayAsync(ct);
        if (accounts.Length < 2) return MergeOutcome.PlayerGone;

        return accounts.Where(p => p.UserId != null).DistinctBy(p => p.UserId).Count() > 1
            ? MergeOutcome.DifferentAccounts
            : null;
    }

    private async Task<bool> MoveNewestRows(int oldPlayerId, int newPlayerId, CancellationToken ct)
    {
        await using var database = await _factory.CreateDbContextAsync(ct);
        var placements = database.Set<OfficialLeaderboardPlacementEntity>();
        var last = await placements
            .Where(p => p.PlayerId == oldPlayerId)
            .OrderByDescending(p => p.SnapshotId).ThenByDescending(p => p.LeaderboardId)
            .Select(p => new { p.SnapshotId, p.LeaderboardId })
            .Skip(RowsAtOnce - 1)
            .FirstOrDefaultAsync(ct);
        var piece = last == null
            ? placements
            : placements.Where(p => p.SnapshotId > last.SnapshotId ||
                                    (p.SnapshotId == last.SnapshotId && p.LeaderboardId >= last.LeaderboardId));

        await using var transaction = await database.Database.BeginTransactionAsync(ct);
        await piece
            .Where(p => p.PlayerId == newPlayerId && p.IsSupplemented &&
                        placements.Any(o =>
                            o.PlayerId == oldPlayerId && o.SnapshotId == p.SnapshotId &&
                            o.LeaderboardId == p.LeaderboardId && !o.IsSupplemented))
            .ExecuteDeleteAsync(ct);
        await piece
            .Where(p => p.PlayerId == oldPlayerId &&
                        placements.Any(n =>
                            n.PlayerId == newPlayerId && n.SnapshotId == p.SnapshotId &&
                            n.LeaderboardId == p.LeaderboardId))
            .ExecuteDeleteAsync(ct);
        await piece
            .Where(p => p.PlayerId == oldPlayerId)
            .ExecuteUpdateAsync(u => u.SetProperty(p => p.PlayerId, newPlayerId), ct);

        if (last != null)
        {
            await transaction.CommitAsync(ct);
            return false;
        }

        await database.Set<OfficialWeeklyHighlightEntity>()
            .Where(h => h.PlayerId == oldPlayerId)
            .ExecuteUpdateAsync(u => u.SetProperty(h => h.PlayerId, newPlayerId), ct);
        await database.Set<OfficialWeeklyHighlightEntity>()
            .Where(h => h.DethronedPlayerId == oldPlayerId)
            .ExecuteUpdateAsync(u => u.SetProperty(h => h.DethronedPlayerId, newPlayerId), ct);

        var old = await database.Set<OfficialPlayerEntity>().SingleAsync(p => p.Id == oldPlayerId, ct);
        var target = await database.Set<OfficialPlayerEntity>().SingleAsync(p => p.Id == newPlayerId, ct);
        if (old.UserId != null && target.UserId == null)
        {
            target.UserId = old.UserId;
            target.UserIdSource = old.UserIdSource;
        }

        database.Set<OfficialPlayerEntity>().Remove(old);
        await database.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }
}
