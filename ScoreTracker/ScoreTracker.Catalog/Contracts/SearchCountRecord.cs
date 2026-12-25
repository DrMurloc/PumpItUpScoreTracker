namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SearchCountRecord(bool IsPhone, int Searches, int FoundNothing, int QuestionsThatFoundNothing);
