namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed record Said(IReadOnlyList<SaidStretch> Stretches, bool EndsLinesWhereMarked)
{
    public override string ToString()
    {
        return string.Concat(Stretches.SelectMany(s => s.Pieces).Select(p => p.Whole));
    }
}

public sealed record SaidStretch(bool IsGold, IList<SaidPiece> Pieces);

public sealed record SaidPiece(string Text, int? Place = null, string? Kind = null)
{
    public string Counter { get; init; } = string.Empty;

    public string Whole => Text + Counter;
}
