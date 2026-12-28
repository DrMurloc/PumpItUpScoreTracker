using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.Pql;

public static partial class PqlSentence
{
    public static IReadOnlyList<FilterPiece> Plain(string words)
    {
        return words.Length == 0 ? [] : [new FilterPiece(words)];
    }

    public static IReadOnlyList<FilterPiece> Code(string pql, PqlHelpPlace? typed = null)
    {
        return Marked(PqlPieces.Of(pql).Select(Of), typed);
    }

    public static IReadOnlyList<FilterPiece> Of(LocalizedString sentence, params IReadOnlyList<FilterPiece>[] pieces)
    {
        var line = new List<FilterPiece>();
        var from = 0;
        foreach (Match part in PlaceOrCode().Matches(sentence.Value))
        {
            line.AddRange(Plain(sentence.Value[from..part.Index]));
            from = part.Index + part.Length;
            if (part.Groups["code"].Success) line.AddRange(Code(part.Groups["code"].Value));
            else if (int.Parse(part.Groups["place"].Value) is var place && place < pieces.Length)
                line.AddRange(pieces[place]);
        }

        line.AddRange(Plain(sentence.Value[from..]));
        return line;
    }

    public static FilterPiece Of(PqlHelpPiece piece)
    {
        return new FilterPiece(piece.Text, piece.Ink switch
        {
            PqlInk.Space => FilterInk.Space,
            PqlInk.Field => FilterInk.Field,
            PqlInk.Sign => FilterInk.Sign,
            PqlInk.Level => FilterInk.Level,
            PqlInk.Joiner => FilterInk.Joiner,
            PqlInk.Bracket => FilterInk.Bracket,
            PqlInk.Unknown => FilterInk.Unknown,
            _ => FilterInk.Value
        }) { Side = piece.Side };
    }

    public static IReadOnlyList<FilterPiece> Marked(IEnumerable<FilterPiece> pieces, PqlHelpPlace? typed)
    {
        if (typed == null) return pieces.ToArray();
        var marked = new List<FilterPiece>();
        var at = 0;
        foreach (var piece in pieces)
        {
            var cuts = new[] { typed.From - at, typed.To - at }.Where(cut => cut > 0 && cut < piece.Text.Length)
                .Prepend(0).Append(piece.Text.Length).ToArray();
            for (var i = 1; i < cuts.Length; i++)
                marked.Add(piece with
                {
                    Text = piece.Text[cuts[i - 1]..cuts[i]],
                    IsTyped = at + cuts[i - 1] >= typed.From && at + cuts[i] <= typed.To
                });
            at += piece.Text.Length;
        }

        return marked;
    }

    [GeneratedRegex(@"\{(?<place>\d)\}|`(?<code>[^`]*)`")]
    private static partial Regex PlaceOrCode();
}
