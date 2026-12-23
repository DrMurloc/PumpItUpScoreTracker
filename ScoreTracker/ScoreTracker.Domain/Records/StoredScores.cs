using ScoreTracker.Domain.Models;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record StoredScores(
    IReadOnlyList<RecordedPhoenixScore> Records,
    IReadOnlyList<ScoreJournalEntry> Plays,
    IReadOnlyList<ScoreJournalEntry> EarlierJudgedPlays,
    IReadOnlyList<PassOutsidePlays> PassesOutsidePlays,
    bool AreRecordsPublic = false)
{
    public IReadOnlySet<Guid> ChartsPassedOutsidePlays { get; } =
        PassesOutsidePlays.Select(pass => pass.ChartId).ToHashSet();
}
