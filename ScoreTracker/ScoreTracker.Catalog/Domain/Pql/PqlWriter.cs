using System.Text;

namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlEdit(int From, int To, string By, bool IsLate = false);

internal static class PqlWriter
{
    public static string Write(PqlCondition condition)
    {
        var values = condition.Values.Select(value => Write(condition.Field, value));
        return condition.Op.TakesAList()
            ? $"{condition.Field.Name} {PqlOps.Written[condition.Op]} ({string.Join(", ", values)})"
            : $"{condition.Field.Name} {PqlOps.Written[condition.Op]} {values.First()}";
    }

    public static string Write(PqlField field, PqlValue value)
    {
        if (value.AsTyped != null) return value.AsTyped;
        if (value.IsNone) return "none";
        return value.Last is { } last ? $"{Write(field, value.First)}-{Write(field, last)}" : Write(field, value.First);
    }

    public static string Write(PqlNode? node)
    {
        if (node == null) return "";
        switch (PqlTree.Bare(node))
        {
            case PqlCondition condition:
                return Write(condition);
            case PqlNot not:
                var of = PqlTree.Bare(not.Of);
                return of is PqlGroup ? $"not ({Write(of)})" : $"not {Write(of)}";
            case PqlGroup group:
                return Write(group);
            default:
                return "";
        }
    }

    private static string Write(PqlGroup group)
    {
        var written = "";
        for (var i = 0; i < group.Items.Count; i++)
        {
            var item = PqlTree.Bare(group.Items[i]);
            var needsBrackets = item is PqlGroup || (item is PqlNot && i < group.Items.Count - 1);
            var part = needsBrackets ? $"({Write(item)})" : Write(item);
            if (i == 0)
            {
                written = part;
                continue;
            }

            if (i > 1 && group.Joins[i - 1].IsAnd != group.Joins[i - 2].IsAnd) written = $"({written})";
            written += $" {group.Joins[i - 1].Written} {part}";
        }

        return written;
    }

    public static string Write(PqlField field, PqlAtom atom)
    {
        if (atom.Name is PqlFields.Yes or PqlFields.No && field.Kind == PqlKind.YesNo) return atom.Name;
        if (atom.Name != null) return PqlText.Quote(atom.Spelled ?? atom.Name);
        return field.Kind switch
        {
            PqlKind.Level => atom.Level.ToString()!,
            PqlKind.Length => PqlText.Clock(atom.Number),
            _ => PqlText.Number(atom.Number)
        };
    }

    public static string Apply(string text, IEnumerable<PqlEdit> edits)
    {
        var written = new StringBuilder();
        var from = 0;
        foreach (var edit in edits.OrderBy(edit => edit.From).ThenBy(PlaceAmongNeighbors))
        {
            if (edit.From < from) continue;
            written.Append(text, from, edit.From - from).Append(edit.By);
            from = edit.To;
        }

        return written.Append(text, from, text.Length - from).ToString();
    }

    private static int PlaceAmongNeighbors(PqlEdit edit)
    {
        if (edit.By.Length > 0 && edit.By.All(letter => letter == ')')) return 0;
        if (edit.From < edit.To) return 3;
        return edit.By == "(" ? 2 : 1;
    }

    public static IEnumerable<PqlEdit> BracketsOf(PqlNode? node)
    {
        switch (node)
        {
            case PqlNot not:
                return not.Of is PqlGroup { HasItsBrackets: false, Items.Count: > 1 }
                    ? Around(not.Of.Place.From, not.Of.Place.To).Concat(BracketsOf(not.Of))
                    : BracketsOf(not.Of);
            case PqlGroup { IsRewritten: false } group:
                var turns = !group.Mixes
                    ? []
                    : Enumerable.Range(1, group.Joins.Count - 1)
                        .Where(i => group.Joins[i].IsAnd != group.Joins[i - 1].IsAnd)
                        .SelectMany(i => Around(group.Items[0].Place.From, group.Items[i].Place.To));
                return turns.Concat(group.Items.SelectMany(BracketsOf));
            default:
                return [];
        }
    }

    public static bool MixesAndWithOr(PqlNode? node)
    {
        return node switch
        {
            PqlNot not => MixesAndWithOr(not.Of),
            PqlGroup { IsRewritten: false } group => group.Mixes || group.Items.Any(MixesAndWithOr),
            _ => false
        };
    }

    public static IEnumerable<PqlEdit> BracketsAround(PqlNode? node, bool andsComeFirst)
    {
        switch (node)
        {
            case PqlNot not:
                return not.Of is PqlGroup { HasItsBrackets: false, Items.Count: > 1 }
                    ? Around(not.Of.Place.From, not.Of.Place.To).Concat(BracketsAround(not.Of, andsComeFirst))
                    : BracketsAround(not.Of, andsComeFirst);
            case PqlGroup { IsRewritten: false } group:
                var inside = group.Items.SelectMany(item => BracketsAround(item, andsComeFirst));
                return group.Mixes ? RunsOf(group, andsComeFirst).Concat(inside) : inside;
            default:
                return [];
        }
    }

    private static IEnumerable<PqlEdit> RunsOf(PqlGroup group, bool isAnd)
    {
        for (var first = 0; first < group.Items.Count;)
        {
            var last = first;
            while (last < group.Joins.Count && group.Joins[last].IsAnd == isAnd) last++;
            if (last > first)
                foreach (var edit in Around(group.Items[first].Place.From, group.Items[last].Place.To))
                    yield return edit;
            first = last + 1;
        }
    }

    private static IEnumerable<PqlEdit> Around(int from, int to)
    {
        return [new PqlEdit(from, from, "("), new PqlEdit(to, to, ")")];
    }

    public static string Tidy(PqlSource source)
    {
        var written = new StringBuilder();
        var from = 0;
        foreach (var piece in source.Pieces)
        {
            var gap = source.Written(from, piece.From);
            written.Append(gap.Contains('\n') ? OneSpaceBesideLines(gap) : gap.Length > 1 ? " " : gap)
                .Append(source.Written(piece.From, piece.To));
            from = piece.To;
        }

        return written.ToString().Trim();
    }

    private static string OneSpaceBesideLines(string gap)
    {
        var written = new StringBuilder();
        foreach (var letter in gap)
            if (letter == '\n') written.Append(letter);
            else if (written.Length == 0 || written[^1] != ' ') written.Append(' ');
        return written.ToString();
    }

    public static int DepthOf(IEnumerable<PqlPiece> pieces)
    {
        int depth = 0, deepest = 0;
        foreach (var piece in pieces)
        {
            if (piece.Kind == PqlPieceKind.Open) deepest = Math.Max(deepest, ++depth);
            if (piece.Kind == PqlPieceKind.Close) depth--;
        }

        return deepest;
    }
}
