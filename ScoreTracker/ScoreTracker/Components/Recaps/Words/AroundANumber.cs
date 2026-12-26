namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed record AroundANumber(IReadOnlyList<SaidPiece> PiecesBefore, string Number, string Counter,
    IReadOnlyList<SaidPiece> PiecesAfter)
{
    public string Before => Of(PiecesBefore);

    public string After => Of(PiecesAfter);

    public static AroundANumber In(Said said, string kind = SaidValue.DrawnBig)
    {
        var pieces = said.Stretches.SelectMany(stretch => stretch.Pieces).ToArray();
        var at = Array.FindIndex(pieces, piece => piece.Kind == kind);
        return new AroundANumber(pieces[..at], pieces[at].Text, pieces[at].Counter, pieces[(at + 1)..]);
    }

    private static string Of(IEnumerable<SaidPiece> pieces)
    {
        return string.Concat(pieces.Select(piece => piece.Whole)).Trim(' ', '\u00a0', RecapWords.LineMayEnd);
    }
}
