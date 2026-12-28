using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Contracts;

public static class PqlPieces
{
    public static IReadOnlyList<PqlHelpPiece> Of(string pql)
    {
        var source = new PqlSource(pql, PqlWords.OfNoMix);
        return PqlPainter.Paint(source,
            source.Pieces.Count > 1 ? PqlReader.Read(pql, PqlWords.OfNoMix, isSignedIn: true).Traces : []);
    }
}
