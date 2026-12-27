using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private sealed record ReadList(IReadOnlyList<PqlValue> Values, bool HadNoBrackets);

    private bool ReadADash(PqlField field, bool isBetween)
    {
        if (Peek() is not { } piece) return false;
        var next = Peek(1);
        var isADash = piece.Kind == PqlPieceKind.Dash || piece.Word is "to" or "till" or "until" or "through" ||
                      (isBetween && (piece.JoinsWithAnd == true || piece.Kind == PqlPieceKind.Comma) && next != null &&
                       FieldAt(_at + 1) == null && next.Word != "not" && next.Kind != PqlPieceKind.Open);
        if (!isADash) return false;
        _dash = new PqlPlace(piece.From, piece.To);
        _at++;
        return true;
    }

    private PqlValue? ReadTheOtherEnd(PqlField field, PqlValue one, bool isInAList)
    {
        var dash = _dash;
        var from = one.Place.From;
        var next = Peek();
        if (next == null || Ends(next) || next.Kind == PqlPieceKind.Comma)
        {
            Wrong(one.IsAWholeSide ? FilterMistakeKind.WholeSide : FilterMistakeKind.StillToCome, from, dash.To);
            return null;
        }

        if (Nothing.Contains(next.Word))
        {
            _at++;
            Wrong(FilterMistakeKind.NoneHasNoOrder, next.From, next.To);
            return null;
        }

        if (one.IsAWholeSide)
        {
            if (Try(() => ReadValue(field, PqlOp.In, isInAList: true)) == null)
            {
                if (!isInAList) SkipToTheNextJoiner();
                else
                    while (Peek() is { } passed && !Ends(passed) && passed.Kind != PqlPieceKind.Comma) _at++;
            }

            Wrong(FilterMistakeKind.WholeSide, from, LastEnd);
            return null;
        }

        if (ReadValue(field, PqlOp.Between, isInAList: false, one.First.Level) is not { } other) return null;
        if (_source.Written(dash.From, dash.To) != "-")
            _edits.Add(new PqlEdit(BeforeSpaces(dash.From), AfterSpaces(dash.To), "-"));

        var place = new PqlPlace(from, LastEnd);
        if (one.First.Level is { } first && other.First.Level is { } second)
        {
            if (first.Side == PqlSide.Either && second.Side != PqlSide.Either)
                return SpanOf(field, new PqlValue(PqlAtom.Of(first with { Side = second.Side })), other) with
                {
                    Place = place, WasRewritten = true
                };
            if (first.Side != second.Side)
            {
                Wrong(FilterMistakeKind.TwoSides, from, place.To);
                return null;
            }
        }

        var span = SpanOf(field, one, other);
        return span with
        {
            Place = place,
            WasRewritten = span.WasRewritten ||
                           (other.HasNoSide && one.First.Level is { Side: not PqlSide.Either })
        };
    }

    private PqlValue SpanOf(PqlField field, PqlValue one, PqlValue other)
    {
        return RankOf(field, one.First) <= RankOf(field, other.First)
            ? new PqlValue(one.First, other.First)
            : new PqlValue(other.First, one.First) { WasRewritten = true };
    }

    private decimal RankOf(PqlField field, PqlAtom atom)
    {
        if (atom.Level is { } level) return level.Number ?? 0;
        return atom.Name == null ? atom.Number : _words.ValuesOf(field)!.RankOf(atom.Name);
    }

    private ReadList? ReadAList(NamedField named, PqlOp op)
    {
        var field = named.Field;
        var open = Peek()!;
        var hasNoBrackets = open.Kind != PqlPieceKind.Open;
        var values = new List<PqlValue>();
        var isFine = true;
        if (!hasNoBrackets) _at++;
        while (true)
        {
            var piece = Peek();
            if (piece == null)
            {
                if (!hasNoBrackets) _edits.Add(new PqlEdit(LastEnd, LastEnd, ")"));
                break;
            }

            if (piece.Kind == PqlPieceKind.Close && !hasNoBrackets)
            {
                _at++;
                if (values.Count == 0 && isFine)
                {
                    Wrong(FilterMistakeKind.EmptyBrackets, open.From, piece.To);
                    isFine = false;
                }

                break;
            }

            if (piece.Kind == PqlPieceKind.Comma)
            {
                var next = Peek(1);
                _at++;
                if (values.Count == 0 || next == null || next.Kind is PqlPieceKind.Close or PqlPieceKind.Comma)
                    _edits.Add(new PqlEdit(piece.From, piece.To, ""));
                continue;
            }

            var before = PieceAt(_at - 1);
            if (piece.EndsACondition)
            {
                var follows = piece.IsAJoiner ? FieldAt(_at + 1) : null;
                var goesOn = piece.IsAJoiner && Peek(1) is { } next && follows == null && next.Word != "not" &&
                             next.Kind != PqlPieceKind.Open && !IsOnItsWayToAField(field, piece, next);
                if (hasNoBrackets && !goesOn) break;
                if (!goesOn)
                {
                    if (before?.Kind == PqlPieceKind.Comma) _edits.Add(new PqlEdit(before.From, before.To, ""));
                    _edits.Add(new PqlEdit(LastEnd, LastEnd, ")"));
                    break;
                }

                var isNeeded = values.Count > 0 && before?.Kind != PqlPieceKind.Comma &&
                               Peek(1)!.Kind != PqlPieceKind.Close;
                _edits.Add(new PqlEdit(LastEnd, piece.To, isNeeded ? CommaBefore(piece.To) : ""));
                _at++;
            }
            else if ((values.Count > 0 || !isFine) &&
                     before is { Kind: not PqlPieceKind.Comma and not PqlPieceKind.Open })
            {
                if (hasNoBrackets && piece.Kind is not (PqlPieceKind.Text or PqlPieceKind.Number)) break;
                _edits.Add(new PqlEdit(LastEnd, LastEnd, CommaBefore(LastEnd)));
            }

            if (!hasNoBrackets && FieldAt(_at) is { } another && Peek(1) != null &&
                PqlSigns.StartsAt(_source.View, PieceAt(another.Next)?.From ?? _source.Text.Length))
            {
                Wrong(FilterMistakeKind.AndOrOr, another.Place.From, another.Place.To);
                _pieces =
                [
                    .._pieces[.._at],
                    new PqlPiece(PqlPieceKind.Word, another.Place.From, another.Place.From, PqlJoin.And),
                    .._pieces[_at..]
                ];
                isFine = false;
                break;
            }

            if (ReadValue(field, op, isInAList: true) is not { } value)
            {
                isFine = false;
                while (Peek() is { } passed && passed.Kind is not (PqlPieceKind.Comma or PqlPieceKind.Close) &&
                       !(passed.IsAJoiner && FieldAt(_at + 1) != null)) _at++;
                continue;
            }

            if (field.Kind == PqlKind.Level && !value.IsNone && !value.IsAWholeSide && EndOfAPlus() is { } plus)
            {
                SeekTo(plus);
                var last = _words.LastLevelOf(value.First.Level!.Value.Side);
                value = SpanOf(field, value,
                    new PqlValue(PqlAtom.Of(value.First.Level.Value with
                    {
                        Number = Math.Max(value.First.Level.Value.Number!.Value, last)
                    }))) with { Place = new PqlPlace(value.Place.From, plus) };
                Rewrite(value.Place, PqlWriter.Write(field, value));
            }
            else if (field.HasAnOrder && !value.IsNone && ReadADash(field, false))
            {
                if (ReadTheOtherEnd(field, value, isInAList: true) is not { } span)
                {
                    isFine = false;
                    continue;
                }

                if (span.WasRewritten) Rewrite(span.Place, PqlWriter.Write(field, span));
                value = span;
            }

            values.Add(value);
        }

        if (values.Count > 0 || !isFine) return isFine ? new ReadList(values, hasNoBrackets) : null;
        Wrong(FilterMistakeKind.StillToCome, named.Place.From, open.To);
        return null;
    }

    private string CommaBefore(int place)
    {
        return IsAt(_source.View, place, " ") ? "," : ", ";
    }

    private int? EndOfAPlus()
    {
        var at = AfterSpaces(LastEnd);
        return IsAt(_source.View, at, "+") ? at + 1 : null;
    }

    private bool IsOnItsWayToAField(PqlField field, PqlPiece joiner, PqlPiece next)
    {
        return joiner.JoinsWithAnd == true && field.Kind == PqlKind.Level &&
               PqlLevelText.SideAt(_source.View, next.From) != null &&
               PqlLevelText.At(_source.View, next.From) == null;
    }

    private void ReadWhatGoesOn(List<PqlNode> items, List<PqlJoin> joins)
    {
        while (items[^1] is PqlCondition condition && Peek() is { } piece && CanGoOn(condition))
        {
            var isAPiece = condition.Op.AsksForAPiece();
            var leavesOut = condition.Op.LeavesOut();
            var joinsWithAnd = piece.JoinsWithAnd;
            var isJoined = piece.IsAJoiner || piece.Kind == PqlPieceKind.Comma;
            if (!isJoined && (condition.Field.Kind != PqlKind.Level || !ALevelStartsAt(piece))) return;

            var start = _at;
            if (isJoined) _at++;
            if (Try(() => ReadOneMore(condition, joinsWithAnd)) is not { } more)
            {
                _at = start;
                return;
            }

            if (isAPiece || (condition.Field.Kind == PqlKind.List && joinsWithAnd == true && !leavesOut))
            {
                var join = new PqlJoin(leavesOut || joinsWithAnd == true, new PqlPlace(piece.From, piece.To));
                var next = new PqlCondition(condition.Field, isAPiece ? condition.Op : PqlOp.Is, [more])
                    { Place = new PqlPlace(more.Place.From, LastEnd), IsRewritten = true };
                _conditions++;
                joins.Add(join);
                var needsASpace = piece.From > 0 && !char.IsWhiteSpace(_source.View[piece.From - 1]);
                ForgetEditsIn(new PqlPlace(piece.From, LastEnd));
                _edits.Add(new PqlEdit(piece.From, more.Place.From, $"{(needsASpace ? " " : "")}{join.Written} "));
                _edits.Add(new PqlEdit(more.Place.From, LastEnd, PqlWriter.Write(next)));
                items.Add(OnlyWithAPlayer(next));
                continue;
            }

            var sideBefore = more is { IsASpan: false, HasNoSide: true } && condition.Field.Kind == PqlKind.Level &&
                             condition.Values.Select(value => value.First.Level!.Value)
                                 .Any(level => level.Side != PqlSide.Either && !level.IsWholeSide);
            condition.Values = [..condition.Values, more];
            condition.Op = leavesOut ? PqlOp.NotIn : PqlOp.In;
            _conditions--;
            if (sideBefore)
            {
                condition.Place = condition.Place with { To = LastEnd };
                Wrong(FilterMistakeKind.WhichSide, more.Place.From, LastEnd);
                return;
            }

            Shorten(condition);
            Finished(condition, condition.Place.From);
        }
    }

    private static bool CanGoOn(PqlCondition condition)
    {
        return condition.Field.Kind != PqlKind.YesNo && (condition.Op == PqlOp.Between || condition.Op.Opposite() != null) &&
               !condition.Values[0].IsNone && !condition.AsksWhetherKnown;
    }

    private bool ALevelStartsAt(PqlPiece piece)
    {
        return PqlLevelText.At(_source.View, piece.From) is { Level.Side: not PqlSide.Either };
    }

    private PqlValue? ReadOneMore(PqlCondition condition, bool? joinsWithAnd)
    {
        var field = condition.Field;
        var isAPiece = condition.Op.AsksForAPiece();
        if (Peek() is not { } piece || piece.Kind == PqlPieceKind.Open || piece.Word == "not" || FieldAt(_at) != null)
            return null;
        if ((field.Kind == PqlKind.Text || isAPiece) && piece.Kind != PqlPieceKind.Text &&
            ARealNameAt(field, piece.From, isInAList: true) == null) return null;

        var value = ReadValue(field, isAPiece ? condition.Op : PqlOp.In, isInAList: true);
        if (value == null || value.IsNone || (joinsWithAnd == true &&
                                              (value.IsAWholeSide || condition.Values.Any(one => one.IsAWholeSide))))
            return null;
        if (field.HasAnOrder && !value.IsAWholeSide && ReadADash(field, false))
        {
            if (ReadTheOtherEnd(field, value, isInAList: false) is not { } span) return null;
            value = span with { HasNoSide = false };
        }

        var next = Peek();
        return next == null || Ends(next) || next.Kind == PqlPieceKind.Comma ||
               (field.Kind == PqlKind.Level && ALevelStartsAt(next))
            ? value
            : null;
    }

    private static void Shorten(PqlCondition condition)
    {
        if (condition.Field.Kind != PqlKind.Level || condition.Values.Any(value => value.IsNone)) return;
        var values = PqlLevels.Together(condition.Values);
        condition.Values = values;
        if (condition.Op == PqlOp.In && values is [{ IsASpan: true }]) condition.Op = PqlOp.Between;
    }
}
