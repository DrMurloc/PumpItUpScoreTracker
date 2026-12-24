namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed record Said(IReadOnlyList<SaidStretch> Stretches, bool EndsLinesWhereMarked)
{
    public override string ToString()
    {
        return string.Concat(Stretches.SelectMany(s => s.Pieces).Select(p => p.Text));
    }
}

public sealed record SaidStretch(bool IsGold, IList<SaidPiece> Pieces);

public sealed record SaidPiece(string Text, int? Place = null, string? Kind = null);
