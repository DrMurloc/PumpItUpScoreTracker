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

    private PqlValue? ReadTheOtherEnd(PqlField field, PqlValue one, bool isInAList, PqlOp op = PqlOp.In,
        int? start = null)
    {
        var dash = _dash;
        var from = one.Place.From;
        var next = Peek();
        var ends = new EndsOfASpan(field, one, isInAList, op is PqlOp.IsNot or PqlOp.NotIn, from, start ?? from);
        if (next == null || Ends(next) || next.Kind == PqlPieceKind.Comma)
        {
            if (one.IsAWholeSide) AWholeSideIsNoEnd(ends, dash.To, PqlWriter.Write(field, one));
            else
                StopsTooEarly(FilterMistakeKind.StillToCome, from, dash.To,
                    PqlHelpLine.Of(PqlSays.PickWhatComesAfter, _source.Written(ends.Start, dash.To)),
                    WithoutTheOtherEnd(ends, dash.To));
            return null;
        }

        if (Nothing.Contains(next.Word))
        {
            _at++;
            Wrong(FilterMistakeKind.NoneHasNoOrder, next.From, next.To,
                PqlHelpLine.Of(PqlSays.NoneGoesWithIsAndIsNot), WithoutTheOtherEnd(ends, next.To));
            return null;
        }

        if (one.IsAWholeSide)
        {
            var end = Try(() => ReadValue(field, PqlOp.In, isInAList: true));
            if (end == null)
            {
                if (!isInAList) SkipToTheNextJoiner();
                else
                    while (Peek() is { } passed && !Ends(passed) && passed.Kind != PqlPieceKind.Comma) _at++;
            }

            AWholeSideStartsNoSpan(ends, end);
            return null;
        }

        _startOfTheSpan = from;
        if (ReadValue(field, PqlOp.Between, isInAList: false, one.First.Level) is not { } other) return null;
        if (_source.Written(dash.From, dash.To) != "-")
            _edits.Add(new PqlEdit(BeforeSpaces(dash.From), AfterSpaces(dash.To), "-"));

        var place = new PqlPlace(from, LastEnd);
        if (one.First.Level is { } first && other.First.Level is { } second)
        {
            if (first.Side == PqlSide.Either && second.Side != PqlSide.Either &&
                On(second.Side, first) is { } onThatSide)
                return SpanOf(field, onThatSide with { Place = one.Place }, other) with
                {
                    Place = place, WasRewritten = true
                };
            if (first.Side != second.Side)
            {
                Wrong(FilterMistakeKind.TwoSides, from, place.To,
                    PqlHelpLine.Of(PqlSays.OnTwoSides, PqlWriter.Write(field, one), PqlWriter.Write(field, other)),
                    OnEitherSide(ends, first, second, place.To));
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
            ? new PqlValue(one.First, other.First) { Ends = (one.Place, other.Place) }
            : new PqlValue(other.First, one.First) { Ends = (other.Place, one.Place), WasRewritten = true };
    }

    private readonly record struct EndsOfASpan(PqlField Field, PqlValue One, bool IsInAList, bool LeavesOut, int From,
        int Start);

    private PqlFix Mended(EndsOfASpan ends, int to, string inAList, string? alone = null)
    {
        return ends.IsInAList
            ? Fix(ends.From, to, inAList)
            : Fix(ends.Start, to, alone ?? $"{ends.Field.Name} {PqlOps.Written[ends.LeavesOut ? PqlOp.NotIn : PqlOp.In]} ({inAList})");
    }

    private PqlFix[] WithoutTheOtherEnd(EndsOfASpan ends, int to)
    {
        var (field, one) = (ends.Field, ends.One);
        var written = PqlWriter.Write(field, one);
        if (!ends.IsInAList)
            return (ends.LeavesOut ? new[] { PqlOp.IsNot } : [PqlOp.AtLeast, PqlOp.AtMost])
                .Select(op => Fix(ends.Start, to, Written(field, op, one))).ToArray();
        if (one.First.Level is not { IsWholeSide: false } level) return [Fix(ends.From, to, written)];
        return
        [
            Fix(ends.From, to, $"{written}-{LastOf(level.Side)}"),
            Fix(ends.From, to, $"{FirstOf(level.Side)}-{written}")
        ];
    }

    private static PqlLevel FirstOf(PqlSide side)
    {
        return new PqlLevel(side, side == PqlSide.CoOp ? PqlLevel.FewestPlayers : PqlLevel.Lowest);
    }

    private void AWholeSideIsNoEnd(EndsOfASpan ends, int to, string side)
    {
        Wrong(FilterMistakeKind.WholeSide, ends.From, to, PqlHelpLine.Of(PqlSays.WholeSideInASpan, side),
            Mended(ends, to, side, $"{ends.Field.Name} {IsOrIsNot(ends)} {side}"));
    }

    private static string IsOrIsNot(EndsOfASpan ends)
    {
        return PqlOps.Written[ends.LeavesOut ? PqlOp.IsNot : PqlOp.Is];
    }

    private void AWholeSideStartsNoSpan(EndsOfASpan ends, PqlValue? other)
    {
        var to = LastEnd;
        var side = PqlWriter.Write(ends.Field, ends.One);
        if (other == null)
        {
            AWholeSideIsNoEnd(ends, to, side);
            return;
        }

        var (first, last) = (ends.One.First.Level!.Value, other.First.Level!.Value);
        var isOnThatSide = !last.IsWholeSide && (last.Side == PqlSide.Either || last.Side == first.Side);
        var level = last with { Side = first.Side };
        var fix = isOnThatSide switch
        {
            true when last.Side == PqlSide.Either => Mended(ends, to, level.ToString(), $"{ends.Field.Name} {IsOrIsNot(ends)} {level}"),
            true => Mended(ends, to, $"{FirstOf(first.Side)}-{level}", ends.LeavesOut ? null : $"{ends.Field.Name} <= {level}"),
            false => Mended(ends, to, first == last ? side : $"{side}, {PqlWriter.Write(ends.Field, other)}")
        };
        Wrong(FilterMistakeKind.WholeSide, ends.From, to, PqlHelpLine.Of(PqlSays.WholeSideInASpan, side), fix);
    }

    private PqlFix[] OnEitherSide(EndsOfASpan ends, PqlLevel one, PqlLevel other, int to)
    {
        if (one.Side == PqlSide.CoOp || other.Side == PqlSide.CoOp) return [Mended(ends, to, $"{one}, {other}")];
        var (low, high) = (Math.Min(one.Number!.Value, other.Number!.Value),
            Math.Max(one.Number.Value, other.Number.Value));
        string On(PqlSide side) => $"{new PqlLevel(side, low)}-{new PqlLevel(side, high)}";
        return
        [
            Mended(ends, to, $"{On(one.Side)}, {On(other.Side)}"),
            ..new[] { one.Side, other.Side }.Select(side => Mended(ends, to, On(side),
                ends.LeavesOut ? null : $"{ends.Field.Name} {PqlOps.Written[PqlOp.Between]} {On(side)}"))
        ];
    }

    private decimal RankOf(PqlField field, PqlAtom atom)
    {
        if (atom.Level is { } level) return level.Number ?? 0;
        return atom.Name == null ? atom.Number : _words.ValuesOf(field)!.RankOf(atom.Name);
    }

    private ReadList? ReadAList(NamedField named, PqlOp op)
    {
        _isInAList = true;
        var list = ReadTheValues(named, op);
        _isInAList = false;
        return list;
    }

    private ReadList? ReadTheValues(NamedField named, PqlOp op)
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
                if (hasNoBrackets) break;
                _edits.Add(new PqlEdit(LastEnd, LastEnd, ")", IsLate: true));
                _ahead += ")";
                break;
            }

            if (piece.Kind == PqlPieceKind.Close && !hasNoBrackets)
            {
                _at++;
                if (values.Count == 0 && isFine)
                {
                    Wrong(FilterMistakeKind.EmptyBrackets, open.From, piece.To,
                        PqlHelpLine.Of(PqlSays.NothingBetweenBrackets), PqlFix.TakeOut(named.Place.From, piece.To));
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
                    _edits.Add(new PqlEdit(LastEnd, LastEnd, ")", IsLate: true));
                    break;
                }

                var by = values.Count == 0 ? "" : CommaBefore(piece.To);
                _edits.Add(new PqlEdit(LastEnd, piece.To,
                    before?.Kind == PqlPieceKind.Comma ? by.TrimStart(',') : by));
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
                var gapFrom = before?.Kind == PqlPieceKind.Comma ? before.From : LastEnd;
                var end = _pieces.Skip(_at).FirstOrDefault(Ends)?.From ?? _source.Text.Length;
                var rest = _source.Written(another.Place.From, end).Trim();
                Wrong(FilterMistakeKind.AndOrOr, another.Place.From, another.Place.To,
                    PqlHelpLine.Of(PqlSays.BothOrOne), new[] { PqlJoin.And, PqlJoin.Or }.Select(joiner =>
                        new PqlFix($"{joiner} {rest}",
                            [new PqlEdit(gapFrom, another.Place.From, $") {joiner} ")])).ToArray());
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
                var from = piece.From;
                while (Peek() is { } passed && passed.Kind is not (PqlPieceKind.Comma or PqlPieceKind.Close) &&
                       !(passed.IsAJoiner && FieldAt(_at + 1) != null)) _at++;
                if (Peek(-1) is { } last && last.To > from)
                    values.Add(PqlValue.Unknown with
                    {
                        AsTyped = _source.Written(from, last.To), Place = new PqlPlace(from, last.To)
                    });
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
                if (ReadTheOtherEnd(field, value, isInAList: true, op, named.Place.From) is not { } span)
                {
                    isFine = false;
                    continue;
                }

                if (span.WasRewritten) Rewrite(span.Place, PqlWriter.Write(field, span));
                value = span;
            }

            values.Add(value);
        }

        _trace.ListPlace = new PqlPlace(open.From, LastEnd);
        _trace.Values = values;
        if (values.Count > 0 || !isFine) return isFine ? new ReadList(values, hasNoBrackets) : null;
        StopsTooEarly(FilterMistakeKind.StillToCome, named.Place.From, open.To,
            PqlHelpLine.Of(PqlSays.PickWhatGoesBetweenBrackets), PqlFix.TakeOut(named.Place.From, open.To));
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
               PqlLevelText.SideAt(_source.View, next.From, withOldNames: false) != null &&
               ALevelAt(next.From) == null;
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

            if (isAPiece || (condition.Field.HoldsSeveral && joinsWithAnd == true && !leavesOut))
            {
                var join = new PqlJoin(leavesOut || joinsWithAnd == true, new PqlPlace(piece.From, piece.To));
                var next = new PqlCondition(condition.Field, isAPiece ? condition.Op : PqlOp.Is, [more])
                    { Place = new PqlPlace(more.Place.From, LastEnd) };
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
                KeepTrackOf(condition);
                var side = condition.Values.Select(value => value.First.Level!.Value.Side)
                    .Last(side => side != PqlSide.Either);
                var onThatSide = new PqlCondition(condition.Field, condition.Op,
                    [..condition.Values.SkipLast(1), OnTheSide(more, side)]);
                PqlLevels.Shorten(onThatSide);
                Wrong(FilterMistakeKind.WhichSide, more.Place.From, LastEnd, PqlHelpLine.Of(PqlSays.WhichSide),
                    Fix(condition.Place.From, LastEnd, PqlWriter.Write(onThatSide)),
                    Fix(condition.Place.From, LastEnd, PqlWriter.Write(condition)));
                return;
            }

            PqlLevels.Shorten(condition);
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
        return ALevelAt(piece.From) is { Level.Side: not PqlSide.Either };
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
}
