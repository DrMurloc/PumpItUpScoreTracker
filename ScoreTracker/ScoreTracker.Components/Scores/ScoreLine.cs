namespace ScoreTracker.Components;

internal sealed record ScoreLine(string Words = "", int? Number = null, bool IsWrong = false, int? Offer = null, int? Only = null)
{
    public string? Bold { get; init; }
}
