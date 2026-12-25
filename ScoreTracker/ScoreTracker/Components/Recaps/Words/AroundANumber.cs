namespace ScoreTracker.Web.Components.Recaps.Words;

public sealed record AroundANumber(string Before, string Number, string Counter, string After)
{
    public static AroundANumber In(Said said)
    {
        var pieces = said.Stretches.SelectMany(stretch => stretch.Pieces).ToArray();
        var at = Array.FindIndex(pieces, piece => piece.Kind == SaidValue.DrawnBig);
        return new AroundANumber(Of(pieces[..at]), pieces[at].Text, pieces[at].Counter, Of(pieces[(at + 1)..]));
    }

    private static string Of(IEnumerable<SaidPiece> pieces)
    {
        return string.Concat(pieces.Select(piece => piece.Whole)).Trim(' ', '\u00a0', RecapWords.LineMayEnd);
    }
}
