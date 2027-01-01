namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlTake(string Text, int Caret);

internal static class PqlPhrases
{
    private const string EndsAWord = "_'\")%=<>,";

    public static PqlTake Put(string text, int from, int to, string by, bool withASpace = true)
    {
        var (head, tail) = (text[..from], text[to..]);
        var closes = by.Length > 0 && by[0] is ')' or ',';
        var before = head.Length > 0 && !closes &&
                     (PqlText.IsLetterOrNumber(head[^1]) || EndsAWord.Contains(head[^1]))
            ? " "
            : "";
        var needsNone = !withASpace || (tail.Length > 0 && tail[0] is ')' or ',');
        var isThere = tail.Length > 0 && char.IsWhiteSpace(tail[0]);
        var start = head + before + by;
        return new PqlTake(start + (needsNone || isThere ? "" : " ") + tail, start.Length + (needsNone ? 0 : 1));
    }

    public static PqlTake OpenABracket(string text, int from, int to, string by)
    {
        var put = Put(text, from, to, by, withASpace: false);
        var tail = put.Text[put.Caret..];
        return string.IsNullOrWhiteSpace(tail)
            ? put
            : put with { Text = $"{put.Text[..put.Caret]}){SpaceBefore(tail)}{tail}" };
    }

    public static string SpaceBefore(string tail)
    {
        return char.IsWhiteSpace(tail[0]) || tail[0] == ')' ? "" : " ";
    }

    public static string Drop(PqlSource source, PqlPlace place)
    {
        return Cut(source, place).Trim();
    }

    public static string CutAll(PqlContext context, string text, IEnumerable<PqlPlace> places)
    {
        return places.OrderByDescending(place => place.From)
            .Aggregate(text, (left, place) => Cut(new PqlSource(left, context.Words), place));
    }

    private static string Cut(PqlSource source, PqlPlace place)
    {
        var (text, pieces) = (source.Text, source.Pieces);
        var first = 0;
        while (first < pieces.Count && pieces[first].To <= place.From) first++;
        var last = pieces.Count - 1;
        while (last >= 0 && pieces[last].From >= place.To) last--;
        if (first == pieces.Count || last < first) return text[..place.From] + text[place.To..];

        PqlPiece? At(int index) => index >= 0 && index < pieces.Count ? pieces[index] : null;
        while (true)
        {
            if (At(first - 1) is { } before && (before.Word == "not" || PqlReader.IsNo(before)))
            {
                first--;
                continue;
            }

            if (At(first - 1)?.Kind != PqlPieceKind.Open || At(last + 1)?.Kind != PqlPieceKind.Close) break;
            last++;
            var isIn = At(first - 2)?.Word == PqlOps.Written[PqlOp.In];
            if (!isIn && At(first - 2)?.Word != PqlOps.Written[PqlOp.NotIn]) first--;
            else first = Math.Max(0, first - (isIn && At(first - 3)?.Word == "not" ? 4 : 3));
        }

        if (At(first - 1) is { } joiner && (joiner.IsAJoiner || joiner.Kind == PqlPieceKind.Comma)) first--;
        else if (At(last + 1) is { } next && (next.IsAJoiner || next.Kind == PqlPieceKind.Comma)) last++;

        var head = first > 0 ? text[..pieces[first - 1].To] : "";
        var tail = At(last + 1) is { } behind ? text[behind.From..] : "";
        var gap = head.Length > 0 && tail.Length > 0 && head[^1] != '(' && tail[0] != ')' ? " " : "";
        return $"{head}{gap}{tail}";
    }

    public static string Join(PqlContext context, string text, string more)
    {
        if (string.IsNullOrWhiteSpace(text)) return more;
        if (string.IsNullOrWhiteSpace(more)) return text;
        var read = context.Read(text);
        var added = context.Read(more);
        var by = NeedsBracketsBesideAnAnd(added.Tree) ? $"({more})" : more;
        return $"{(read.IsFine ? InFrontOfAnAnd(context, read.Kept) : text.Trim())} {PqlJoin.And} {by}";
    }

    public static string Add(PqlContext context, string text, string more)
    {
        var joined = Join(context, text, more);
        if (string.IsNullOrWhiteSpace(text)) return joined;
        var asTyped = $"{InFrontOfAnAnd(context, text.Trim())} {PqlJoin.And} {more}";
        return context.Read(asTyped) is { IsFine: true } read && read.Kept == context.Read(joined).Kept ? asTyped : joined;
    }

    public static string PutInPlaceOf(PqlContext context, string text, IReadOnlyList<PqlNode> parts, string by)
    {
        var left = CutAll(context, text, parts.Skip(1).Select(part => part.Place));
        var place = parts[0].Place;
        return by == ""
            ? Drop(new PqlSource(left, context.Words), place)
            : (left[..place.From] + by + left[place.To..]).Trim();
    }

    public static string InFrontOfAnAnd(PqlContext context, string kept)
    {
        var tree = context.Read(kept).Tree;
        if (NeedsBracketsBesideAnAnd(tree)) return $"({kept})";
        return LastNotIn(tree) is { Place: var place }
            ? $"{kept[..place.From]}({kept[place.From..place.To]}){kept[place.To..]}"
            : kept;
    }

    public static bool NeedsBracketsBesideAnAnd(PqlNode? tree)
    {
        return tree is PqlGroup { HasItsBrackets: false } group && group.Joins.Any(join => !join.IsAnd);
    }

    private static PqlNot? LastNotIn(PqlNode? tree)
    {
        return tree switch
        {
            PqlNot not => not,
            PqlGroup { HasItsBrackets: false } group => LastNotIn(group.Items[^1]),
            _ => null
        };
    }
}
