using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private PqlNode ReadCondition(NamedField named)
    {
        var field = named.Field;
        _at = named.Next;
        _conditions++;
        _side = named.Side;
        var rewrite = named.ByItsLabel || named.Side != PqlSide.Either;

        if (Peek() is not { } first || Ends(first) || PqlSigns.At(_source.View, first.From, field) is not { } sign)
            return ReadWithoutASign(named);

        SeekTo(sign.Place.To);
        var edits = _edits.Count;
        if (!sign.IsNeat) _edits.Add(new PqlEdit(sign.Place.From, sign.Place.To, Spaced(sign)));

        var value = Peek();
        if (sign.Op is PqlOp.Like or PqlOp.NotLike && value?.Kind == PqlPieceKind.Text && value.Text.Trim() == "%")
        {
            _at++;
            if (!value.IsNeat) _edits.Add(new PqlEdit(value.From, value.To, "'%'"));
            return Done(named, sign.Op, [PqlValue.Anything], edits, rewrite);
        }

        if (!field.Takes(sign.Op)) return ReadTheWrongSign(named, sign);
        if (value == null || Ends(value))
        {
            Wrong(FilterMistakeKind.StillToCome, named.Place.From, sign.Place.To);
            return GaveUp(named);
        }

        if (sign.Op.TakesAList())
            return ReadAList(named, sign.Op) is { } list
                ? Done(named, sign.Op, list.Values, edits, rewrite || list.HadNoBrackets)
                : GaveUp(named);

        if (ReadValue(field, sign.Op, isInAList: false) is not { } one) return GaveUp(named);
        if (sign.Op == PqlOp.Is && !one.IsNone && field.HasAnOrder)
        {
            var up = PqlSigns.EndOfAndUp(_source.View, LastEnd);
            if ((up ?? PqlSigns.EndOfAndDown(_source.View, LastEnd)) is { } end)
            {
                SeekTo(end);
                if (!one.IsAWholeSide)
                    return Done(named, up != null ? PqlOp.AtLeast : PqlOp.AtMost, [one], edits, true);
                Wrong(FilterMistakeKind.WholeSide, named.Place.From, LastEnd);
                return GaveUp(named);
            }
        }

        if (field.HasAnOrder && !one.IsNone && ReadADash(field, sign.Op == PqlOp.Between))
        {
            if (ReadTheOtherEnd(field, one, isInAList: false) is not { } span) return GaveUp(named);
            switch (sign.Op)
            {
                case PqlOp.Between:
                    return Done(named, sign.Op, [span], edits, rewrite || span.WasRewritten);
                case PqlOp.Is or PqlOp.IsNot:
                    return Done(named, sign.Op == PqlOp.Is ? PqlOp.Between : PqlOp.NotIn, [span], edits, true);
                default:
                    Wrong(FilterMistakeKind.SpanWithTheWrongSign, sign.Place.From, span.Place.To);
                    return GaveUp(named);
            }
        }

        if (sign.Op == PqlOp.Between)
        {
            Wrong(one.IsAWholeSide ? FilterMistakeKind.WholeSide : FilterMistakeKind.StillToCome, named.Place.From,
                LastEnd);
            return GaveUp(named);
        }

        if (sign.Op.NeedsAnOrder() && Peek() is { Kind: PqlPieceKind.Sign } again &&
            PqlSigns.At(_source.View, again.From) is { } second && second.Op.NeedsAnOrder())
        {
            SeekTo(second.Place.To);
            if (ReadValue(field, second.Op, isInAList: false) is not { } other) return GaveUp(named);
            _conditions--;
            return BothEnds(new PqlCondition(field, sign.Op, [one]), new PqlCondition(field, second.Op, [other]),
                named.Place.From);
        }

        return Done(named, sign.Op, [one], edits, rewrite);
    }

    private string Spaced(PqlSign sign)
    {
        var view = _source.View;
        var before = PqlText.IsLetterAt(view, sign.Place.From - 1) || IsAt(view, sign.Place.From - 1, "_") ? " " : "";
        var after = PqlText.IsLetterAt(view, sign.Place.To) || IsAt(view, sign.Place.To, "_('\"") ? " " : "";
        return $"{before}{PqlOps.Written[sign.Op]}{after}";
    }

    private static bool IsAt(string view, int at, string anyOf)
    {
        return at >= 0 && at < view.Length && anyOf.Contains(view[at]);
    }

    private PqlNode Done(NamedField named, PqlOp op, IReadOnlyList<PqlValue> values, int edits, bool rewrite)
    {
        _side = PqlSide.Either;
        var condition = new PqlCondition(named.Field, op, values)
            { Place = new PqlPlace(named.Place.From, LastEnd) };
        if (!rewrite) return OnlyWithAPlayer(condition);

        if (edits < _edits.Count) _edits.RemoveRange(edits, _edits.Count - edits);
        _conditions--;
        return OnlyWithAPlayer(Finished(condition, named.Place.From));
    }

    private PqlUnread GaveUp(NamedField named)
    {
        _side = PqlSide.Either;
        SkipToTheNextJoiner();
        return Unread(named.Place.From);
    }

    private PqlNode ReadWithoutASign(NamedField named)
    {
        var (field, place) = (named.Field, named.Place);
        var first = Peek();
        if (first == null || Ends(first))
        {
            Wrong(field.Kind == PqlKind.YesNo ? FilterMistakeKind.TrueOrFalse : FilterMistakeKind.StillToCome,
                place.From, LastEnd);
            return GaveUp(named);
        }

        if (first.Kind == PqlPieceKind.Open && first.From == place.To)
        {
            _at++;
            SkipToTheNextJoiner();
            if (Peek()?.Kind == PqlPieceKind.Close) _at++;
            Wrong(FilterMistakeKind.CannotBeUsedYet, place.From, LastEnd);
            return GaveUp(named);
        }

        if (field.Kind == PqlKind.Text)
            return ReadValue(field, PqlOp.Contains, isInAList: false) is { } piece
                ? Done(named, PqlOp.Contains, [piece], _edits.Count, true)
                : GaveUp(named);

        var value = Try(() => ReadValue(field, PqlOp.Is, isInAList: false));
        if (value == null)
        {
            if (field.HoldsNames) ReadValue(field, PqlOp.Is, isInAList: false);
            else
            {
                var phrase = EndOfThePhrase();
                Wrong(FilterMistakeKind.StillToCome, first.From, phrase > first.From ? phrase : first.To);
            }

            return GaveUp(named);
        }

        if (field.HasAnOrder && !value.IsNone && ReadADash(field, false))
            return ReadTheOtherEnd(field, value, isInAList: false) is { } span
                ? Done(named, PqlOp.Between, [span], _edits.Count, true)
                : GaveUp(named);

        if (field.HasAnOrder && !value.IsNone)
        {
            var up = PqlSigns.EndOfAndUp(_source.View, LastEnd);
            if ((up ?? PqlSigns.EndOfAndDown(_source.View, LastEnd)) is { } end)
            {
                SeekTo(end);
                if (!value.IsAWholeSide)
                    return Done(named, up != null ? PqlOp.AtLeast : PqlOp.AtMost, [value], _edits.Count, true);
                Wrong(FilterMistakeKind.WholeSide, place.From, LastEnd);
                return GaveUp(named);
            }
        }

        if (!field.HasAnOrder || value.IsNone || value.First.Level is { Side: not PqlSide.Either })
            return Done(named, PqlOp.Is, [value], _edits.Count, true);
        Wrong(FilterMistakeKind.WhichSign, place.From, LastEnd);
        return GaveUp(named);
    }

    private PqlUnread ReadTheWrongSign(NamedField named, PqlSign sign)
    {
        if (Peek() is { Kind: PqlPieceKind.Text } && !named.Field.HoldsNames) _at++;
        else Try(() => ReadValue(named.Field, PqlOp.Is, isInAList: false));
        Wrong(FilterMistakeKind.SignDoesNotFit, sign.Place.From, sign.Place.To);
        return GaveUp(named);
    }

    private PqlNode ReadWithoutAField(PqlPiece piece, PqlSign? sign)
    {
        var next = Peek(1);
        switch (piece.Kind)
        {
            case PqlPieceKind.Hash:
                ReadNote(piece);
                return Peek() is { } behind && !Ends(behind) ? ReadPart(null, null) : Unread(piece.From);
            case PqlPieceKind.Day:
                _at++;
                SkipToTheNextJoiner();
                Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, piece.To);
                return Unread(piece.From);
            case PqlPieceKind.Number or PqlPieceKind.Time:
                return ReadANumberAlone(piece.From);
            case PqlPieceKind.Text:
                _at++;
                return ReadAnUnknownWord(piece, LastEnd);
        }

        if (piece.Word == "in" && next?.Kind == PqlPieceKind.Open && FieldAt(_at + 2) is { } inside)
        {
            var close = inside.Next;
            while (PieceAt(close) is { } passed && passed.Kind != PqlPieceKind.Close) close++;
            _at = Math.Min(_pieces.Count, close + 1);
            Wrong(FilterMistakeKind.NothingInFront, piece.From, PieceAt(close)?.To ?? _source.Text.Length);
            return Unread(piece.From);
        }

        if (piece.Word is "from" or "select")
        {
            var where = _pieces.Skip(_at).FirstOrDefault(word => word.Word == "where");
            var end = where?.To ?? (next != null && FieldAt(_at + 1) == null ? next.To : piece.To);
            Wrong(FilterMistakeKind.StartsWithAField, piece.From, end);
            SeekTo(end);
            var from = piece.From;
            return Ends(Peek())
                ? Unread(from)
                : new PqlUnread { Place = new PqlPlace(from, ReadPart(null, null).Place.To) };
        }

        if (sign is { } alone && (piece.Kind == PqlPieceKind.Sign || PqlOps.Written.Values.Contains(piece.Word)))
        {
            _at++;
            if (!Ends(Peek()))
                Try(() =>
                {
                    SeekTo(alone.Place.To);
                    return ReadValue(PqlFields.Level, PqlOp.Is, isInAList: false);
                });
            SkipToTheNextJoiner();
            Wrong(FilterMistakeKind.NothingInFront, piece.From, alone.Place.To);
            return Unread(piece.From);
        }

        if (piece.Kind == PqlPieceKind.Word)
        {
            if (next?.Kind != PqlPieceKind.Open || next.From != piece.To)
                return ReadAnUnknownWord(piece, EndOfThePhrase());
            _at++;
            var depth = 0;
            do
            {
                if (Peek()!.Kind == PqlPieceKind.Open) depth++;
                if (Peek()!.Kind == PqlPieceKind.Close) depth--;
                _at++;
            } while (depth > 0 && Peek() != null);

            Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, LastEnd);
            return Unread(piece.From);
        }

        _at++;
        Wrong(FilterMistakeKind.DoesNotBelongHere, piece.From, piece.To);
        return Ends(Peek()) ? Unread(piece.From) : ReadPart(null, null);
    }

    private PqlUnread ReadAnUnknownWord(PqlPiece piece, int end)
    {
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        SeekTo(end);
        var next = Peek();
        if (!isQuoted && next != null && !Ends(next) && PqlSigns.StartsAt(_source.View, next.From) &&
            PqlSigns.At(_source.View, next.From) is { } sign)
        {
            SeekTo(sign.Place.To);
            if (Peek() is { } value && !Ends(value))
            {
                _at++;
                SkipToTheNextJoiner();
            }

            if (ForLater.Contains(piece.Word)) Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, LastEnd);
            else Wrong(FilterMistakeKind.NoSuchField, piece.From, end);
            return Unread(piece.From);
        }

        if (!isQuoted && ForLater.Contains(piece.Word))
        {
            _at = _pieces.Count;
            Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, LastEnd);
            return Unread(piece.From);
        }

        var words = isQuoted ? piece.Text : _source.Written(piece.From, end);
        if ((PqlSigns.EndOfAndUp(_source.View, LastEnd) ?? PqlSigns.EndOfAndDown(_source.View, LastEnd)) is { } more &&
            IsOnAScale(words))
        {
            SeekTo(more);
            Wrong(FilterMistakeKind.NoFieldBeforeIt, piece.From, more);
            return Unread(piece.From);
        }

        if (next?.Kind is PqlPieceKind.Text or PqlPieceKind.Dash or PqlPieceKind.Sign or PqlPieceKind.Other
            or PqlPieceKind.Open) SkipToTheNextJoiner();
        Wrong(FilterMistakeKind.NoFieldBeforeIt, piece.From, Math.Max(end, LastEnd));
        return Unread(piece.From);
    }

    private bool IsOnAScale(string words)
    {
        return PqlFields.All.Any(field => field.Kind == PqlKind.Scale && (_isSignedIn || !field.AboutThePlayer) &&
                                          _words.ValuesOf(field)!.Find(words) != null);
    }
}
