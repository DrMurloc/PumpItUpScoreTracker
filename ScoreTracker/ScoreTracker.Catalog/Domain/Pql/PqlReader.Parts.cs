using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private static readonly IReadOnlySet<string> LeavesOut = new HashSet<string>(StringComparer.Ordinal)
        { "no", "without", "except", "excluding", "minus" };

    private static readonly IReadOnlySet<string> Nothing = new HashSet<string>(StringComparer.Ordinal)
        { "none", "null", "empty", "nothing", "unknown" };

    private static readonly IReadOnlyList<(PqlField Field, string[] Words)> Labels = PqlFields.All
        .Select(field => (Field: field, Label: PqlText.Same(field.Label)))
        .Where(field => field.Label != field.Field.Name.ToLowerInvariant())
        .Select(field => (field.Field, Words: field.Label.Split(' ')))
        .OrderByDescending(field => field.Words.Length)
        .ToArray();

    private readonly record struct NamedField(PqlField Field, PqlPlace Place, int Next, bool ByItsLabel = false,
        PqlSide Side = PqlSide.Either);

    private PqlNode ReadPart(PqlNode? before, PqlJoin? join)
    {
        if (_depth == DeepestPart)
        {
            Wrong(FilterMistakeKind.TooLong, 0, _source.Text.Length);
            _at = _pieces.Count;
            return Unread(0);
        }

        _depth++;
        var part = ReadOnePart(before, join);
        _depth--;
        return part;
    }

    private PqlNode ReadOnePart(PqlNode? before, PqlJoin? join)
    {
        var piece = Peek()!;
        var next = Peek(1);
        if (piece.Kind == PqlPieceKind.Open) return ReadBrackets(piece);
        if (piece.IsAJoiner)
        {
            _at++;
            if (next is { Kind: not PqlPieceKind.Close })
            {
                _edits.Add(new PqlEdit(piece.From, next.From, ""));
                return ReadPart(before, join);
            }

            Wrong(FilterMistakeKind.StillToCome, piece.From, piece.To);
            return Unread(piece.From);
        }

        if (piece.Word == "not") return ReadNot(piece, join);
        if (piece is { Kind: PqlPieceKind.Sign, Written: "!" } &&
            FieldAt(_at + 1) is { Field.Kind: PqlKind.YesNo } answer && Ends(Peek(2)))
        {
            _at += 2;
            return OnlyWithAPlayer(Finished(Answered(answer.Field, PqlFields.No), piece.From));
        }

        if (LeavesOut.Contains(piece.Word) && next != null && !PqlSigns.StartsAt(_source.View, next.From))
            return ReadWhatIsLeftOut(piece);
        if (piece.Word is "with" or "only" && next != null && !Ends(next) && next.Kind != PqlPieceKind.Sign)
        {
            _at++;
            _edits.Add(new PqlEdit(piece.From, next.From, ""));
            var part = ReadPart(null, null);
            part.Place = part.Place with { From = piece.From };
            return part;
        }

        if (FieldAt(_at) is { } field) return ReadCondition(field);
        var level = PqlLevelText.At(_source.View, piece.From);
        if (level is { } alone && !PqlSigns.StartsAt(_source.View, AfterSpaces(alone.Place.To)))
            return ReadLevels(alone, null);
        if ((piece.Kind is PqlPieceKind.Number or PqlPieceKind.Time || level != null) && ReadTurnedRound() is { } turned)
            return turned;

        var sign = piece.Kind is PqlPieceKind.Text or PqlPieceKind.Number or PqlPieceKind.Time
            ? null
            : PqlSigns.At(_source.View, piece.From);
        if (sign is { } again && (piece.Kind == PqlPieceKind.Sign || again.Op.NeedsAnOrder()) &&
            join is { IsMissing: false } && before is PqlCondition { Field.HasAnOrder: true } same)
        {
            _edits.Add(new PqlEdit(piece.From, piece.From,
                PqlText.IsLetterAt(_source.View, piece.From - 1) ? $" {same.Field.Name} " : $"{same.Field.Name} "));
            return ReadCondition(new NamedField(same.Field, new PqlPlace(piece.From, piece.From), _at));
        }

        return ReadWithoutAField(piece, sign);
    }

    private PqlNode ReadBrackets(PqlPiece open)
    {
        _at++;
        if (Peek() is not { } first)
        {
            Wrong(FilterMistakeKind.StillToCome, open.From, open.To);
            return Unread(open.From);
        }

        if (first.Kind == PqlPieceKind.Close)
        {
            _at++;
            Wrong(FilterMistakeKind.EmptyBrackets, open.From, first.To);
            return Unread(open.From);
        }

        var inside = (PqlGroup)ReadGroup(isInBrackets: true);
        var close = Peek();
        if (close?.Kind == PqlPieceKind.Close) _at++;
        else _edits.Add(new PqlEdit(LastEnd, LastEnd, ")"));
        return new PqlGroup(inside.Items, inside.Joins)
        {
            HasItsBrackets = true,
            Place = new PqlPlace(open.From, close?.Kind == PqlPieceKind.Close ? close.To : inside.Place.To)
        };
    }

    private PqlNode ReadNot(PqlPiece not, PqlJoin? join)
    {
        _at++;
        var next = Peek();
        if (next is { JoinsWithAnd: { } isAnd })
        {
            if (join != null && join.IsAnd != isAnd) Wrong(FilterMistakeKind.AndOrOr, not.From, next.To);
            _edits.Add(new PqlEdit(not.From, not.To, ""));
            return ReadPart(null, null);
        }

        if (next == null || Ends(next))
        {
            Wrong(FilterMistakeKind.StillToCome, not.From, not.To);
            return Unread(not.From);
        }

        var field = FieldAt(_at);
        if (field is { Field.Kind: PqlKind.YesNo } answer && Ends(PieceAt(answer.Next)))
        {
            _at = answer.Next;
            return OnlyWithAPlayer(Finished(Answered(answer.Field, PqlFields.No), not.From));
        }

        if (field == null && next.Kind != PqlPieceKind.Open && next.Word != "not")
        {
            if (PqlLevelText.At(_source.View, next.From) is { Level.Side: not PqlSide.Either } level &&
                !PqlSigns.StartsAt(_source.View, AfterSpaces(level.Place.To)))
                return ReadLevels(level, not.From);
            if (next.Kind == PqlPieceKind.Word && !PqlSigns.StartsAt(_source.View, AfterSpaces(EndOfThePhrase())) &&
                !PqlSigns.StartsAt(_source.View, next.From))
                return LeaveOutAPhrase(not);
        }

        var group = (PqlGroup)ReadGroup(isInBrackets: true);
        PqlNode covered = group.Items is [not PqlGroup { HasItsBrackets: true }] ? group.Items[0] : group;
        return new PqlNot(covered) { Place = new PqlPlace(not.From, group.Place.To) };
    }

    private PqlNode ReadWhatIsLeftOut(PqlPiece no)
    {
        _at++;
        var next = Peek()!;
        if (FieldAt(_at) is { } field)
        {
            if (field.Field.Kind == PqlKind.YesNo && Ends(PieceAt(field.Next)))
            {
                _at = field.Next;
                return OnlyWithAPlayer(Finished(Answered(field.Field, PqlFields.No), no.From));
            }

            if (!Ends(PieceAt(field.Next))) return TurnedRound(ReadCondition(field), no, next);
        }

        if (PqlLevelText.At(_source.View, next.From) is { } level &&
            !PqlSigns.StartsAt(_source.View, AfterSpaces(level.Place.To)))
            return ReadLevels(level, no.From);
        return LeaveOutAPhrase(no);
    }

    private PqlNode TurnedRound(PqlNode read, PqlPiece no, PqlPiece next)
    {
        if (read is PqlUnread) return read;
        if (read is PqlCondition condition && LeftOut(condition.Op) is { } op)
        {
            _conditions--;
            condition.Op = op;
            return Finished(condition, no.From);
        }

        _edits.Add(new PqlEdit(no.From, next.From, "(not "));
        _edits.Add(new PqlEdit(LastEnd, LastEnd, ")"));
        var place = new PqlPlace(no.From, LastEnd);
        return new PqlGroup([new PqlNot(read) { Place = place }], []) { HasItsBrackets = true, Place = place };
    }

    private static PqlOp? LeftOut(PqlOp op)
    {
        return op == PqlOp.Between ? PqlOp.NotIn : op.Opposite();
    }

    private PqlUnread LeaveOutAPhrase(PqlPiece no)
    {
        var next = Peek()!;
        var end = next.Kind == PqlPieceKind.Text ? next.To : EndOfThePhrase();
        SeekTo(end);
        Wrong(FilterMistakeKind.LeaveOutWhat, no.From, end);
        return Unread(no.From);
    }

    private PqlNode ReadLevels(PqlLevelText level, int? no)
    {
        var from = no ?? level.Place.From;
        _at = _pieces.FindIndex(piece => piece.To > level.Place.From);
        SeekTo(level.Place.To);
        if (!level.Level.Exists)
        {
            if (level.Level.Side == PqlSide.Either) return ReadANumberAlone(level.Place.From);
            Wrong(FilterMistakeKind.LevelOutOfRange, level.Place.From, level.Place.To);
            return Unread(from);
        }

        var value = new PqlValue(PqlAtom.Of(level.Level)) { Place = level.Place };
        var op = no == null ? PqlOp.Is : PqlOp.IsNot;
        var up = PqlSigns.EndOfAndUp(_source.View, level.Place.To);
        var down = up == null ? PqlSigns.EndOfAndDown(_source.View, level.Place.To) : null;
        if ((up ?? down) is { } end && no == null)
        {
            SeekTo(end);
            op = up != null ? PqlOp.AtLeast : PqlOp.AtMost;
        }
        else if (ReadADash(PqlFields.Level, false))
        {
            var span = ReadTheOtherEnd(PqlFields.Level, value, isInAList: false);
            if (span == null) return Unread(from);
            value = span;
            op = no == null ? PqlOp.Between : PqlOp.NotIn;
        }

        if (value.First.Level!.Value.Side != PqlSide.Either)
            return Finished(new PqlCondition(PqlFields.Level, op, [value]), from);
        Wrong(FilterMistakeKind.WhichSide, from, LastEnd);
        return Unread(from);
    }

    private PqlUnread ReadANumberAlone(int from)
    {
        var index = _pieces.FindIndex(piece => piece.To > from);
        var number = _pieces[index];
        _at = index + 1;
        var end = number.To;
        if (Peek()?.Kind == PqlPieceKind.Dash && Peek(1) is { } other && other.Kind == number.Kind)
        {
            end = other.To;
            _at += 2;
        }

        SkipToTheNextJoiner();
        Wrong(FilterMistakeKind.NoFieldBeforeIt, from, end);
        return Unread(from);
    }

    private PqlNode? ReadTurnedRound()
    {
        var start = _at;
        var piece = Peek()!;
        var firstEnd = PqlLevelText.At(_source.View, piece.From)?.Place.To ?? piece.To;
        if (PqlSigns.At(_source.View, AfterSpaces(firstEnd)) is not { } sign ||
            Mirrored(sign.Op) is not { } mirrored) return null;

        SeekTo(sign.Place.To);
        var field = FieldAt(_at);
        _at = start;
        if (field is not { Field.HasAnOrder: true } named) return null;
        var low = Try(() => ReadValue(named.Field, PqlOp.Is, isInAList: false));
        if (low == null || (mirrored != PqlOp.Is && low.IsAWholeSide))
        {
            _at = start;
            return null;
        }

        _at = named.Next;
        var condition = new PqlCondition(named.Field, mirrored, [low]);
        if (Peek() is { } follows && PqlSigns.At(_source.View, follows.From) is { } second &&
            second.Op.NeedsAnOrder() && second.Op != PqlOp.Between)
        {
            SeekTo(second.Place.To);
            if (ReadValue(named.Field, second.Op, isInAList: false) is { } high)
                return BothEnds(condition, new PqlCondition(named.Field, second.Op, [high]), piece.From);
            SkipToTheNextJoiner();
            return Unread(piece.From);
        }

        return OnlyWithAPlayer(Finished(condition, piece.From));
    }

    private static PqlOp? Mirrored(PqlOp op)
    {
        return op switch
        {
            PqlOp.Below => PqlOp.Above,
            PqlOp.AtMost => PqlOp.AtLeast,
            PqlOp.Above => PqlOp.Below,
            PqlOp.AtLeast => PqlOp.AtMost,
            PqlOp.Is => PqlOp.Is,
            _ => null
        };
    }

    private PqlNode BothEnds(PqlCondition one, PqlCondition other, int from)
    {
        var both = new[] { one, other };
        var low = both.FirstOrDefault(end => end.Op == PqlOp.AtLeast);
        var high = both.FirstOrDefault(end => end.Op == PqlOp.AtMost);
        if (low != null && high != null && OnOneSide(low.Values[0], high.Values[0]) is { } ends)
            return OnlyWithAPlayer(Finished(new PqlCondition(one.Field, PqlOp.Between,
                [SpanOf(one.Field, ends.Low, ends.High)]), from));

        _conditions += 2;
        var place = new PqlPlace(from, LastEnd);
        one.Place = other.Place = place;
        Rewrite(place, $"({PqlWriter.Write(one)} and {PqlWriter.Write(other)})");
        if (one.Field.AboutThePlayer && !_isSignedIn) return OnlyWithAPlayer(one);
        return new PqlGroup(both, [new PqlJoin(true, new PqlPlace(from, from))])
            { HasItsBrackets = true, IsRewritten = true, Place = place };
    }

    private static (PqlValue Low, PqlValue High)? OnOneSide(PqlValue low, PqlValue high)
    {
        if (low.First.Level is not { } one || high.First.Level is not { } other || one.Side == other.Side)
            return (low, high);
        if (one.Side == PqlSide.Either && On(other.Side, one) is { } lowThere) return (lowThere, high);
        return other.Side == PqlSide.Either && On(one.Side, other) is { } highThere ? (low, highThere) : null;
    }

    private static PqlValue? On(PqlSide side, PqlLevel level)
    {
        var there = level with { Side = side };
        return there.Exists ? new PqlValue(PqlAtom.Of(there)) : null;
    }

    private NamedField? FieldAt(int index)
    {
        if (PieceAt(index) is not { Kind: PqlPieceKind.Word } piece) return null;
        foreach (var (field, words) in Labels)
        {
            if (Enumerable.Range(0, words.Length).Any(i => PieceAt(index + i)?.Word != words[i])) continue;
            var next = PieceAt(index + words.Length);
            if (words.Length > 1 || (next != null && PqlSigns.At(_source.View, next.From, field) != null))
                return new NamedField(field, new PqlPlace(piece.From, _pieces[index + words.Length - 1].To),
                    index + words.Length, ByItsLabel: true);
        }

        var place = new PqlPlace(piece.From, piece.To);
        if (PqlFields.ByName.TryGetValue(piece.Word, out var named)) return new NamedField(named, place, index + 1);

        var sign = PieceAt(index + 1);
        return PqlLevelText.IsASide(piece.Word) &&
               (sign?.Kind == PqlPieceKind.Sign || sign?.Word is "between" or "in" or "notin") &&
               PieceAt(index + 2)?.Kind is PqlPieceKind.Number or PqlPieceKind.Open
            ? new NamedField(PqlFields.Level, place, index + 1, Side: PqlSides.Named(piece.Word))
            : null;
    }

    private static PqlCondition Answered(PqlField field, string answer)
    {
        return new PqlCondition(field, PqlOp.Is, [new PqlValue(PqlAtom.Of(answer))]);
    }

    private PqlCondition Finished(PqlCondition condition, int from)
    {
        _conditions++;
        condition.Place = new PqlPlace(from, LastEnd);
        Rewrite(condition.Place, PqlWriter.Write(condition));
        return condition;
    }

    private void Rewrite(PqlPlace place, string by)
    {
        ForgetEditsIn(place);
        Replace(place, by);
    }

    private void Replace(PqlPlace place, string by)
    {
        var before = PqlText.IsLetterAt(by, 0) && PqlText.IsLetterAt(_source.View, place.From - 1) ? " " : "";
        var after = PqlText.IsLetterAt(by, by.Length - 1) && PqlText.IsLetterAt(_source.View, place.To) ? " " : "";
        _edits.Add(new PqlEdit(place.From, place.To, before + by + after));
    }

    private void ForgetEditsIn(PqlPlace place)
    {
        _edits.RemoveAll(edit => edit.From >= place.From && edit.To <= place.To);
    }

    private PqlNode OnlyWithAPlayer(PqlCondition condition)
    {
        if (!condition.Field.AboutThePlayer || _isSignedIn) return condition;
        Wrong(FilterMistakeKind.AsksAboutAPlayer, condition.Place.From, condition.Place.To);
        return new PqlUnread { Place = condition.Place };
    }

    private int EndOfThePhrase(bool anyWords = false)
    {
        var index = _at;
        var end = Peek()?.From ?? _source.Text.Length;
        for (; PieceAt(index) is { } piece; index++)
        {
            if (Ends(piece) || piece.Kind is PqlPieceKind.Open or PqlPieceKind.Comma or PqlPieceKind.Semicolon
                    or PqlPieceKind.Hash ||
                (piece.Kind == PqlPieceKind.Sign && piece.Written is not (":" or "!")) ||
                (piece.Kind == PqlPieceKind.Text && index > _at)) break;
            if (!anyWords && index > _at && StartsSomethingNew(piece)) break;
            if (!anyWords && piece.Kind == PqlPieceKind.Dash &&
                !(PieceAt(index + 1)?.From == piece.To && piece.From == end)) break;
            end = piece.To;
        }

        return end;
    }

    private bool StartsSomethingNew(PqlPiece piece)
    {
        return piece.Kind switch
        {
            PqlPieceKind.Word => PqlFields.ByName.ContainsKey(piece.Word) || piece.Word == "not" ||
                                 LeavesOut.Contains(piece.Word) ||
                                 PqlLevelText.At(_source.View, piece.From)?.Place.To == piece.To,
            PqlPieceKind.Number => PqlLevelText.IsALevelInThePlural(_source.View, piece.From),
            _ => false
        };
    }
}
