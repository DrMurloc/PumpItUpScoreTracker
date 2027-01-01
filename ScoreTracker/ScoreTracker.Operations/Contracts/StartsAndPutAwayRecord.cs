namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record StartsAndPutAwayRecord(IReadOnlyList<SiteStartRecord> Starts, IReadOnlyList<PutAwayRecord> PutAway);
