using System.Text;
using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlSource
{
    private static readonly PqlPieceKind?[] KindOfGroup =
    [
        null, null, PqlPieceKind.Day, PqlPieceKind.Time, PqlPieceKind.Number, PqlPieceKind.Word, PqlPieceKind.Sign,
        PqlPieceKind.Ampersand, PqlPieceKind.Dash, null, PqlPieceKind.Other
    ];

    private static readonly IReadOnlyDictionary<char, PqlPieceKind> Marks = new Dictionary<char, PqlPieceKind>
    {
        ['('] = PqlPieceKind.Open,
        [')'] = PqlPieceKind.Close,
        [','] = PqlPieceKind.Comma,
        [';'] = PqlPieceKind.Semicolon,
        ['.'] = PqlPieceKind.Dot,
        ['+'] = PqlPieceKind.Plus,
        ['#'] = PqlPieceKind.Hash
    };

    private const int MarkGroup = 9;

    private readonly PqlWords _words;

    public PqlSource(string text, PqlWords words)
    {
        Text = text;
        View = PqlText.Plain(text);
        _words = words;
        Pieces = CutFrom(0);
    }

    public string Text { get; }

    public string View { get; }

    public IReadOnlyList<PqlPiece> Pieces { get; }

    public PqlLevelText? LevelAt(int place)
    {
        return PqlLevelText.At(View, place, _words.HasTheOldScale) is { } level && _words.SomeMixHas(level.Level.Side)
            ? level
            : null;
    }

    public string Written(int from, int to)
    {
        return PqlText.Slice(Text, from, to);
    }

    public int EndOfLine(int from)
    {
        var end = View.IndexOf('\n', from);
        return end < 0 ? View.Length : end;
    }

    public IReadOnlyList<PqlPiece> CutFrom(int from)
    {
        var pieces = new List<PqlPiece>();
        for (var at = from; at < Text.Length;)
        {
            var piece = View[at] is '\'' or '"' ? ReadQuoted(at) : ReadPiece(at);
            if (piece.Kind != PqlPieceKind.Other || !string.IsNullOrWhiteSpace(piece.Written)) pieces.Add(piece);
            at = piece.To;
        }

        return pieces;
    }

    private PqlPiece ReadPiece(int at)
    {
        var match = Cut().Match(View, at);
        var group = Enumerable.Range(1, match.Groups.Count - 1).First(g => match.Groups[g].Success);
        var written = Text.Substring(at, match.Length);
        var kind = group == MarkGroup ? Marks[match.Value[0]] : KindOfGroup[group] ?? PqlPieceKind.Other;
        return new PqlPiece(kind, at, at + match.Length,
            kind switch
            {
                PqlPieceKind.Word => match.Value.ToLowerInvariant(),
                PqlPieceKind.Other => written,
                _ => match.Value
            });
    }

    private PqlPiece ReadQuoted(int at)
    {
        var quote = View[at];
        var stop = EndOfLine(at);

        if (Text[at] == '\'')
        {
            var text = new StringBuilder();
            var end = at + 1;
            for (; end < stop; end++)
            {
                if (Text[end] == '\'')
                {
                    if (end + 1 >= Text.Length || Text[end + 1] != '\'') break;
                    end++;
                }

                text.Append(Text[end]);
            }

            if (end < stop && AValueCanEndAt(end + 1)) return Quoted(at, end + 1, text.ToString(), true);
        }

        var known = _words.WithAQuoteInside.FirstOrDefault(name =>
            at + 1 + name.Length < View.Length && View[at + 1 + name.Length] == quote &&
            PqlText.Fold(Written(at + 1, at + 1 + name.Length)) == name.Folded &&
            AValueCanEndAt(at + 2 + name.Length));
        if (known.Written != null) return Quoted(at, at + 2 + known.Length, known.Written, false);

        var first = -1;
        for (var end = at + 1; end < stop; end++)
        {
            if (View[end] != quote) continue;
            if (IsQuote(end + 1, quote))
            {
                if (!AValueCanEndAt(end + 2))
                {
                    end++;
                    continue;
                }

                if (end > at + 1) return Quoted(at, end + 2, Unescaped(at + 1, end) + Text[end], false);
            }

            if (first < 0) first = end;
            if (AValueCanEndAt(end + 1)) return Quoted(at, end + 1, Unescaped(at + 1, end), false);
            if (first == end && end > at + 1 && _words.Knows(Written(at + 1, end)))
                return Quoted(at, end + 1, Unescaped(at + 1, end), Text[at] == '\'');
            if (PqlText.IsLetterAt(View, end + 1)) continue;

            var next = View.IndexOf(quote, end + 1);
            if (next < 0 || next > stop || ClosesBefore().IsMatch(View[(end + 1)..next]))
                return Quoted(at, end + 1, Unescaped(at + 1, end), false);
        }

        if (quote == '"' && first > 0) return Quoted(at, first + 1, Unescaped(at + 1, first), false);
        return Quoted(at, stop, Unescaped(at + 1, stop), false) with { IsStillOpen = true };
    }

    private bool IsQuote(int at, char quote)
    {
        return at < View.Length && View[at] == quote;
    }

    private bool AValueCanEndAt(int at)
    {
        return at <= View.Length && ValueEnd().IsMatch(View, at);
    }

    private string Unescaped(int from, int to)
    {
        return Written(from, to).Replace("''", "'").Replace("’’", "’");
    }

    private PqlPiece Quoted(int from, int to, string text, bool isNeat)
    {
        return new PqlPiece(PqlPieceKind.Text, from, to, Written(from, to)) { Text = text, IsNeat = isNeat };
    }

    [GeneratedRegex(
        @"\G(?:(\s+)|([0-9]{4}-[0-9]{1,2}-[0-9]{1,2}(?![0-9]))|([0-9]{1,3}:[0-9]{2}(?![0-9]))|([0-9]+(?:\.[0-9]+)*)|([\p{L}_][\p{L}\p{M}\p{N}_]*(?:(?<=n)'t(?![\p{L}\p{N}_]))?)|(<>|>=|<=|!=+|==+|=>|=<|[=<>!:≥≤≠])|(&&?|\|\|?)|(\.{2,3}|…|[-~])|([(),+.#;])|([\uD800-\uDBFF][\uDC00-\uDFFF]|[\s\S]))",
        RegexOptions.CultureInvariant)]
    private static partial Regex Cut();

    [GeneratedRegex(
        @"\G\s*(?:\z|[),;&|]|(?:-|to(?![\p{L}\p{N}_]))\s*['""]|(?:and|or)(?![\p{L}\p{N}_]))",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ValueEnd();

    [GeneratedRegex(@"[=<>(]|^\s*(?:to|-|~|and|or|,|\.\.)?\s*\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ClosesBefore();
}
