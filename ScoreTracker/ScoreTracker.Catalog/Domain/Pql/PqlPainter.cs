using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlPainter
{
    public static IReadOnlyList<PqlHelpPiece> Paint(PqlSource source, IReadOnlyList<PqlTrace> traces)
    {
        var letters = new (PqlInk Ink, ChartTypeCategory? Side)[source.Text.Length];
        void Color(PqlPlace place, PqlInk ink, ChartTypeCategory? side = null)
        {
            for (var i = Math.Max(0, place.From); i < Math.Min(letters.Length, place.To); i++) letters[i] = (ink, side);
        }

        var startsACondition = true;
        foreach (var piece in source.Pieces)
        {
            var level = piece.Kind == PqlPieceKind.Word &&
                        PqlLevelText.At(source.View, piece.From, source.HasTheOldScale) is { } read && read.Place.To == piece.To
                ? read.Level
                : (PqlLevel?)null;
            Color(new PqlPlace(piece.From, piece.To), InkOf(piece, level != null, startsACondition), SideOf(level));
            startsACondition = piece.IsAJoiner || piece.Word == "not" ||
                               (piece.Kind == PqlPieceKind.Open && startsACondition);
        }

        foreach (var trace in traces) ColorTheTrace(source, trace, Color);
        return Together(source.Text, letters);
    }

    private static PqlInk InkOf(PqlPiece piece, bool isALevel, bool startsACondition)
    {
        if (piece.IsAJoiner || piece.Word == "not") return PqlInk.Joiner;
        if (piece.Kind is PqlPieceKind.Open or PqlPieceKind.Close or PqlPieceKind.Comma) return PqlInk.Bracket;
        if (piece.Kind is PqlPieceKind.Sign or PqlPieceKind.Dash || piece.Word == "is" ||
            PqlOps.Written.Values.Contains(piece.Word)) return PqlInk.Sign;
        if (PqlFields.ByName.ContainsKey(piece.Word)) return PqlInk.Field;
        if (isALevel) return PqlInk.Level;
        if (piece.Kind is PqlPieceKind.Other or PqlPieceKind.Hash) return PqlInk.Unknown;
        return piece.Kind == PqlPieceKind.Word && startsACondition &&
               piece.Word is not (PqlFields.Yes or PqlFields.No or "none")
            ? PqlInk.Unknown
            : PqlInk.Value;
    }

    private static ChartTypeCategory? SideOf(PqlLevel? level)
    {
        return level?.Side.IsAFolder() == true ? level.Value.Side.OfTheMap() : null;
    }

    private static void ColorTheTrace(PqlSource source, PqlTrace trace,
        Action<PqlPlace, PqlInk, ChartTypeCategory?> color)
    {
        var ink = trace.Field.Kind == PqlKind.Level ? PqlInk.Level : PqlInk.Value;
        if (trace.FieldPlace is { } field) color(field, PqlInk.Field, null);
        if (trace.SignPlace is { } sign) color(sign, PqlInk.Sign, null);
        if (ink == PqlInk.Level && trace is { FieldPlace: null, HasFailed: false })
            foreach (var piece in source.Pieces)
                if (piece.From >= trace.Place.From && piece.To <= trace.Place.To && !piece.IsAJoiner &&
                    piece.Kind is PqlPieceKind.Number or PqlPieceKind.Word && piece.Word != "to")
                    color(new PqlPlace(piece.From, piece.To), ink, SideOf(trace.Values[0].First.Level));

        foreach (var value in trace.Values)
        {
            if (value.IsNone && value.AsTyped == null) color(value.Place, PqlInk.Value, null);
            else if (value.Ends is { } ends)
            {
                color(value.Place, PqlInk.Sign, null);
                color(ends.First, ink, SideOf(value.First.Level));
                color(ends.Last, ink, SideOf(value.Last?.Level));
            }
            else color(value.Place, ink, SideOf(value.First.Level));
        }
    }

    private static IReadOnlyList<PqlHelpPiece> Together(string text, (PqlInk Ink, ChartTypeCategory? Side)[] letters)
    {
        for (var i = 0; i < letters.Length; i++)
            if (char.IsWhiteSpace(text[i]) && letters[i].Ink != PqlInk.Value) letters[i] = (PqlInk.Space, null);
            else if (!char.IsWhiteSpace(text[i]) && letters[i].Ink == PqlInk.Space) letters[i] = (PqlInk.Value, null);

        var pieces = new List<PqlHelpPiece>();
        for (var from = 0; from < text.Length;)
        {
            var to = from + 1;
            while (to < text.Length && letters[to] == letters[from] && letters[from].Ink != PqlInk.Bracket) to++;
            pieces.Add(new PqlHelpPiece(text[from..to], letters[from].Ink, letters[from].Side));
            from = to;
        }

        return pieces;
    }
}
