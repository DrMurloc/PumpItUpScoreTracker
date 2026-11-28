using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts.Commands;

namespace ScoreTracker.OfficialMirror.Domain;

internal sealed record ScrapedScores(
    IReadOnlyList<OfficialRecordedScore> Bests,
    IReadOnlyList<RecordObservedPlaysCommand.ObservedPlay> Plays);
