using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlSign(PqlOp Op, PqlPlace Place, bool IsNeat);

internal static class PqlSigns
{
    private const string WordEnd = @"(?![\p{L}\p{N}_])";
    private const string Is = @"(?:(?:is|are|=|:)\s*)?";

    private const RegexOptions Options =
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase;

    private static readonly IReadOnlyList<(Regex Pattern, PqlOp? Op)> All =
    [
        Words($@"(?:{Is}not\s*|<>\s*|isn't\s+)in", PqlOp.NotIn),
        Words(@"(?:is\s+|are\s+)?none\s+of", PqlOp.NotIn),
        Words($@"{Is}(?:in|(?:one|any)\s+of)", PqlOp.In),
        Words($"{Is}between", PqlOp.Between),
        Words(@"doesn't\s+(?:contain|have)|does\s+not\s+(?:contain|have)|<>\s*contains", PqlOp.NotContains),
        Words($@"{Is}not\s*contains?", PqlOp.NotContains),
        Words("contains?", PqlOp.Contains),
        Words($@"{Is}not\s*like", PqlOp.NotLike),
        Words("like", PqlOp.Like),
        Words(@"is\s+not|isn't|are\s+not|aren't|=\s*not", PqlOp.IsNot),
        Signs(@">\s*=|=>|≥", PqlOp.AtLeast),
        Signs(@"<\s*=|=<|≤", PqlOp.AtMost),
        Signs(@"<\s*>|!\s*=+|≠", PqlOp.IsNot),
        Signs("=+|:", PqlOp.Is),
        Words("is|are|equals?", PqlOp.Is),
        Signs(">", PqlOp.Above),
        Signs("<", PqlOp.Below),
        Comparison(@"at\s+least|no\s+(?:less|lower|slower|shorter|easier|worse)\s+than|min(?:imum)?", PqlOp.AtLeast),
        Comparison(@"at\s+most|up\s+to|no\s+(?:more|higher|faster|longer|harder|better)\s+than|max(?:imum)?|until",
            PqlOp.AtMost),
        Comparison(@"(?:more|greater|higher|harder|better|longer|faster|later)\s+than|over|above|after", PqlOp.Above),
        Comparison(@"(?:less|lower|easier|worse|shorter|slower|earlier)\s+than|under|below|before", PqlOp.Below),
        Words("from", PqlOp.Between),
        Words("has|have", null),
        Words("not|!", PqlOp.IsNot)
    ];

    private static readonly Regex AndUp = new(
        $@"\G\s*(?:\+(?![\p{{L}}\p{{N}}])|(?:and|or|&)\s+(?:up|upwards?|above|over|higher|more|better|harder|later|newer|longer|faster){WordEnd})",
        Options);

    private static readonly Regex AndDown = new(
        $@"\G\s*(?:and|or|&)\s+(?:down|below|under|lower|less|worse|easier|earlier|older|shorter|slower){WordEnd}",
        Options);

    private static readonly Regex OfTheLanguage = new(
        $@"\G(?:[<>=:≥≤≠]|!\s*=|(?:(?:not\s*)?(?:in|like|contains)|between|is){WordEnd})", Options);

    public static PqlSign? At(string view, int at, PqlField? field = null)
    {
        foreach (var (pattern, op) in All)
        {
            var match = pattern.Match(view, at);
            if (!match.Success) continue;
            var meant = op ?? (field?.Kind == PqlKind.Text ? PqlOp.Contains : PqlOp.Is);
            var isNeat = match.Value.Equals(PqlOps.Written[meant], StringComparison.OrdinalIgnoreCase);
            if (!isNeat && field != null && char.IsAsciiLetter(match.Value[0]) && !field.Takes(meant)) continue;
            return new PqlSign(meant, new PqlPlace(at, at + match.Length), isNeat);
        }

        return null;
    }

    public static bool StartsAt(string view, int at)
    {
        return at <= view.Length && OfTheLanguage.IsMatch(view, at);
    }

    public static int? EndOfAndUp(string view, int at)
    {
        return EndOf(AndUp, view, at);
    }

    public static int? EndOfAndDown(string view, int at)
    {
        return EndOf(AndDown, view, at);
    }

    private static int? EndOf(Regex pattern, string view, int at)
    {
        var match = pattern.Match(view, at);
        return match.Success ? at + match.Length : null;
    }

    private static (Regex, PqlOp?) Words(string pattern, PqlOp? op)
    {
        return (new Regex($@"\G(?:{pattern}){WordEnd}", Options), op);
    }

    private static (Regex, PqlOp?) Comparison(string pattern, PqlOp? op)
    {
        return (new Regex($@"\G(?:{pattern})(?![\p{{L}}_])", Options), op);
    }

    private static (Regex, PqlOp?) Signs(string pattern, PqlOp? op)
    {
        return (new Regex($@"\G(?:{pattern})", Options), op);
    }
}
