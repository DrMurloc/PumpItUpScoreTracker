namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record InTheWorld(IReadOnlyList<PlaceOnAChart> Places)
{
    public int Boards { get; init; }

    public int BoardsStillThere { get; init; }

    public int? OthersInFirst { get; init; }

    public IReadOnlyList<Guid> InFirstToo { get; init; } = Array.Empty<Guid>();
}

[ExcludeFromCodeCoverage]
public sealed record PlaceOnAChart(int Place, Guid ChartId);
