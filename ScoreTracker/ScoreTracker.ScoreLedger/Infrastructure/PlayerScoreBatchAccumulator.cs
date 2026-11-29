using System.Collections.Concurrent;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class PlayerScoreBatchAccumulator : IPlayerScoreBatchAccumulator
{
    private sealed class BatchState
    {
        public readonly object Gate = new();
        public DateTime FireAt;
        public readonly ScoreChangeFold Changes = new();
        public Guid? SessionId;
    }

    private sealed class SessionState
    {
        public Guid Id;
        public DateTimeOffset LastActivity;
    }

    private static readonly TimeSpan SessionGap = SessionFold.QuietGap;

    private readonly ConcurrentDictionary<(Guid UserId, MixEnum Mix), BatchState> _batches = new();

    private readonly ConcurrentDictionary<(Guid UserId, MixEnum Mix, string Source), SessionState> _sessions = new();

    public (Guid Id, bool IsNew) GetOrExtendSession(MixEnum mix, Guid userId, string source, DateTimeOffset now,
        Guid? explicitSessionId = null)
    {
        var state = _sessions.GetOrAdd((userId, mix, source), _ => new SessionState());
        lock (state)
        {
            var isNew = false;
            if (explicitSessionId != null)
            {
                state.Id = explicitSessionId.Value;
            }
            else if (state.Id == Guid.Empty || now - state.LastActivity > SessionGap)
            {
                state.Id = Guid.NewGuid();
                isNew = true;
            }

            state.LastActivity = now;
            return (state.Id, isNew);
        }
    }

    public void ForgetSession(Guid userId, MixEnum mix, Guid sessionId, IReadOnlyCollection<Guid> chartIds)
    {
        foreach (var (key, state) in _sessions.ToArray())
        {
            if (key.UserId != userId || key.Mix != mix) continue;
            lock (state)
            {
                if (state.Id == sessionId) _sessions.TryRemove(key, out _);
            }
        }

        var batchKey = (userId, mix);
        if (!_batches.TryGetValue(batchKey, out var batch)) return;
        lock (batch.Gate)
        {
            if (!_batches.TryGetValue(batchKey, out var current) || !ReferenceEquals(current, batch) ||
                batch.SessionId != sessionId)
                return;
            foreach (var chartId in chartIds) batch.Changes.Remove(chartId);
            if (batch.Changes.IsEmpty)
                _batches.TryRemove(batchKey, out _);
            else
                batch.SessionId = null;
        }
    }

    public bool AddToBatch(MixEnum mix, Guid userId, DateTime fireAt, Guid chartId, bool isNewClear,
        PhoenixScore? upscoredFrom, Guid sessionId)
    {
        var key = (userId, mix);
        while (true)
        {
            var fresh = new BatchState();
            var state = _batches.GetOrAdd(key, fresh);
            var isNew = ReferenceEquals(state, fresh);
            lock (state.Gate)
            {
                if (!_batches.TryGetValue(key, out var current) || !ReferenceEquals(current, state))
                    continue;
                state.FireAt = fireAt;
                state.SessionId = sessionId;
                state.Changes.Add(chartId,
                    isNewClear ? ScoreSaveChange.NewPass
                    : upscoredFrom.HasValue ? ScoreSaveChange.Upscore
                    : ScoreSaveChange.None,
                    upscoredFrom.HasValue ? (int)upscoredFrom.Value : null);
                return isNew;
            }
        }
    }

    public DateTime? GetFireAt(MixEnum mix, Guid userId)
    {
        if (!_batches.TryGetValue((userId, mix), out var state)) return null;
        lock (state.Gate) return state.FireAt;
    }

    public bool MakeDue(MixEnum mix, Guid userId, DateTime dueAt)
    {
        var key = (userId, mix);
        if (!_batches.TryGetValue(key, out var state)) return false;
        lock (state.Gate)
        {
            if (!_batches.TryGetValue(key, out var current) || !ReferenceEquals(current, state))
                return false;
            if (state.FireAt > dueAt) state.FireAt = dueAt;
            return true;
        }
    }

    public PendingScoreBatch? TakeBatch(MixEnum mix, Guid userId)
    {
        var key = (userId, mix);
        if (!_batches.TryGetValue(key, out var state)) return null;
        lock (state.Gate)
        {
            if (!_batches.TryGetValue(key, out var current) || !ReferenceEquals(current, state))
                return null;
            _batches.TryRemove(key, out _);
            return state.Changes.ToBatch(mix, state.SessionId);
        }
    }

    public IReadOnlyCollection<DueScoreBatch> TakeDueBatches(DateTime dueBefore)
    {
        var taken = new List<DueScoreBatch>();
        foreach (var (key, state) in _batches.ToArray())
            lock (state.Gate)
            {
                if (!_batches.TryGetValue(key, out var current) || !ReferenceEquals(current, state))
                    continue;
                if (state.FireAt == default || state.FireAt > dueBefore) continue;
                _batches.TryRemove(key, out _);
                taken.Add(new DueScoreBatch(key.UserId, state.Changes.ToBatch(key.Mix, state.SessionId)));
            }

        return taken;
    }

    public IReadOnlyCollection<BatchAccumulatorSnapshotEntry> Dump()
    {
        return _batches.ToArray().Select(kv =>
        {
            lock (kv.Value.Gate)
            {
                return new BatchAccumulatorSnapshotEntry(kv.Key.UserId, kv.Key.Mix, kv.Value.FireAt,
                    kv.Value.Changes.NewPasses.ToArray(),
                    kv.Value.Changes.UpscoredFrom.ToDictionary(e => e.Key, e => e.Value));
            }
        }).ToArray();
    }
}
