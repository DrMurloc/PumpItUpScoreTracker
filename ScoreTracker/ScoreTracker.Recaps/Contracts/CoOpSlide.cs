namespace ScoreTracker.Recaps.Contracts;

public sealed record CoOpSlide(IReadOnlyDictionary<int, int> PassedByPlayers)
{
    public int? Rung { get; init; }

    public double? Rating { get; init; }

    public int Passed()
    {
        return PassedByPlayers.Values.Sum();
    }
}
