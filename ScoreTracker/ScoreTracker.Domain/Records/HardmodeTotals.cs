namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record HardmodeTotals(double All, double Singles, double Doubles, int AllHeld, int SinglesHeld,
    int DoublesHeld);
