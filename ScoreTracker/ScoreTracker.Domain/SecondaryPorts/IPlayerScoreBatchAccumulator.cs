using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPlayerScoreBatchAccumulator
{
    (Guid Id, bool IsNew) GetOrExtendSession(MixEnum mix, Guid userId, string source, DateTimeOffset now,
        Guid? explicitSessionId = null);

    void ForgetSession(Guid userId, MixEnum mix, Guid sessionId, IReadOnlyCollection<Guid> chartIds);

    bool AddToBatch(MixEnum mix, Guid userId, DateTime fireAt, Guid chartId, bool isNewClear,
        PhoenixScore? upscoredFrom, Guid sessionId);

    DateTime? GetFireAt(MixEnum mix, Guid userId);

    bool MakeDue(MixEnum mix, Guid userId, DateTime dueAt);

    PendingScoreBatch? TakeBatch(MixEnum mix, Guid userId);

    IReadOnlyCollection<DueScoreBatch> TakeDueBatches(DateTime dueBefore);

    IReadOnlyCollection<BatchAccumulatorSnapshotEntry> Dump();
}
