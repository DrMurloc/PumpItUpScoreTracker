namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HardmodeBoardRecord(IReadOnlyList<HardmodeBoardRow> Rows)
{
    public static HardmodeBoardRecord Empty { get; } = new(Array.Empty<HardmodeBoardRow>());
}

[ExcludeFromCodeCoverage]
public sealed record HardmodeBoardRow(int Place, Guid UserId, double Hardmode, int Held);
