using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ScoreSessionRecord(
    Guid Id,
    Guid UserId,
    MixEnum Mix,
    string Source,
    string? AccountTag,
    string? CardId,
    DateTimeOffset StartedAt,
    DateTimeOffset LastActivityAt,
    int ScoreCount,
    int NewCount,
    int UpscoreCount,
    DateTimeOffset? ProcessedAt = null)
{
    public static readonly DateTimeOffset UndoFloor = new(2026, 8, 1, 5, 0, 0, TimeSpan.Zero);

    public bool CanUndo => StartedAt >= UndoFloor;

    public bool IsSitting => Source.StartsWith(ScoreJournalEntry.PlaysApiSourcePrefix, StringComparison.Ordinal);

    public bool IsAwaitingClose => IsSitting && ProcessedAt == null && NewCount == 0 && UpscoreCount == 0;
}
