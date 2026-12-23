using ScoreTracker.Domain.Models;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record StoredScores(
    IReadOnlyList<RecordedPhoenixScore> Records,
    IReadOnlyList<ScoreJournalEntry> Plays,
    IReadOnlyList<ScoreJournalEntry> EarlierJudgedPlays,
    IReadOnlySet<Guid> ChartsPassedOutsidePlays);
