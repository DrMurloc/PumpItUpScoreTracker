using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private const string AnExampleOfDays = "recordedDays <= 30";

    private static readonly string[] Answers = [PqlFields.Yes, PqlFields.No];

    private PqlTrace _trace = new(PqlFields.Level, default);

    private PqlNode ReadCondition(NamedField named)
    {
        var field = named.Field;
        _trace = new PqlTrace(field, named.Place) { FieldPlace = named.Place };
        _traces.Add(_trace);
        _at = named.Next;
        _conditions++;
        _side = named.Side;
        var rewrite = named.ByItsLabel || named.Side != PqlSide.Either;

        if (Peek() is not { } first || Ends(first) || PqlSigns.At(_source.View, first.From, field) is not { } sign)
            return ReadWithoutASign(named);

        SeekTo(sign.Place.To);
        (_trace.Op, _trace.SignPlace) = (sign.Op, sign.Place);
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
            StopsTooEarly(FilterMistakeKind.StillToCome, named.Place.From, sign.Place.To,
                PqlHelpLine.Of(PqlSays.PickWhatComesAfter, $"{field.Name} {PqlOps.Written[sign.Op]}"),
                PqlFix.TakeOut(named.Place.From, sign.Place.To));
            return GaveUp(named);
        }

        if (sign.Op.TakesAList())
            return ReadAList(named, sign.Op) is { } list
                ? Done(named, sign.Op, list.Values, edits, rewrite || list.HadNoBrackets)
                : GaveUp(named);

        if (ReadValue(field, sign.Op, isInAList: false) is not { } one) return GaveUp(named);
        if (sign.Op == PqlOp.Is && !one.IsNone && field.HasAnOrder)
        {
            var before = LastEnd;
            var up = PqlSigns.EndOfAndUp(_source.View, LastEnd);
            if ((up ?? PqlSigns.EndOfAndDown(_source.View, LastEnd)) is { } end)
            {
                SeekTo(end);
                if (!one.IsAWholeSide)
                    return Done(named, up != null ? PqlOp.AtLeast : PqlOp.AtMost, [one], edits, true);
                AWholeSideHasNoOrder(field, named.Place.From, one, _source.Written(before, end).Trim());
                return GaveUp(named);
            }
        }

        if (field.HasAnOrder && !one.IsNone && ReadADash(field, sign.Op == PqlOp.Between))
        {
            if (ReadTheOtherEnd(field, one, isInAList: false, sign.Op, named.Place.From) is not { } span)
                return GaveUp(named);
            switch (sign.Op)
            {
                case PqlOp.Between:
                    return Done(named, sign.Op, [span], edits, rewrite || span.WasRewritten);
                case PqlOp.Is or PqlOp.IsNot:
                    return Done(named, sign.Op == PqlOp.Is ? PqlOp.Between : PqlOp.NotIn, [span], edits, true);
                default:
                    Wrong(FilterMistakeKind.SpanWithTheWrongSign, sign.Place.From, span.Place.To,
                        PqlHelpLine.Of(PqlSays.FromHereToThere, PqlWriter.Write(field, span.First),
                            PqlWriter.Write(field, span.Last!.Value)),
                        Fix(named.Place.From, span.Place.To, Written(field, PqlOp.Between, span)));
                    return GaveUp(named);
            }
        }

        if (sign.Op == PqlOp.Between)
        {
            if (one.IsAWholeSide) AWholeSideHasNoOrder(field, named.Place.From, one, PqlOps.Written[sign.Op]);
            else
                StopsTooEarly(FilterMistakeKind.StillToCome, named.Place.From, LastEnd,
                    PqlHelpLine.Of(PqlSays.PickWhatComesAfter, _source.Written(named.Place.From, LastEnd)),
                    Fix(named.Place.From, LastEnd, Written(field, PqlOp.AtLeast, one)),
                    Fix(named.Place.From, LastEnd, Written(field, PqlOp.AtMost, one)));
            return GaveUp(named);
        }

        if (sign.Op.NeedsAnOrder() && Peek() is { Kind: PqlPieceKind.Sign } again &&
            PqlSigns.At(_source.View, again.From) is { } second && second.Op.NeedsAnOrder())
        {
            SeekTo(second.Place.To);
            if (ReadValue(field, second.Op, isInAList: false) is not { } other) return GaveUp(named);
            _conditions--;
            return BothEnds(new PqlCondition(field, sign.Op, [one]) { Trace = _trace },
                new PqlCondition(field, second.Op, [other]), named.Place.From);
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
            { Place = new PqlPlace(named.Place.From, LastEnd), Trace = _trace };
        KeepTrackOf(condition);
        if (!rewrite) return OnlyWithAPlayer(condition);

        if (edits < _edits.Count) _edits.RemoveRange(edits, _edits.Count - edits);
        _conditions--;
        return OnlyWithAPlayer(Finished(condition, named.Place.From));
    }

    private PqlUnread GaveUp(NamedField named)
    {
        _side = PqlSide.Either;
        SkipToTheNextJoiner();
        _trace.HasFailed = true;
        _trace.Place = new PqlPlace(named.Place.From, Math.Max(named.Place.To, LastEnd));
        return Unread(named.Place.From);
    }

    private static string Written(PqlField field, PqlOp op, PqlValue value)
    {
        return PqlWriter.Write(new PqlCondition(field, op, [value]));
    }

    private PqlFix[] YesOrNo(PqlField field, int from, int to)
    {
        return Answers.Select(answer => Fix(from, to, $"{field.Name} = {answer}")).ToArray();
    }

    private void AWholeSideHasNoOrder(PqlField field, int from, PqlValue side, string sign)
    {
        var written = PqlWriter.Write(field, side);
        Wrong(FilterMistakeKind.WholeSide, from, LastEnd,
            PqlHelpLine.Of(PqlSays.WholeSideButNeedsOneLevel, written, sign),
            Fix(from, LastEnd, Written(field, PqlOp.Is, side)));
    }

    private PqlNode ReadWithoutASign(NamedField named)
    {
        var (field, place) = (named.Field, named.Place);
        var first = Peek();
        if (first == null || Ends(first))
        {
            if (field.Kind == PqlKind.YesNo)
                StopsTooEarly(FilterMistakeKind.TrueOrFalse, place.From, LastEnd,
                    PqlHelpLine.Of(PqlSays.DidYouMeanThis), YesOrNo(field, place.From, LastEnd));
            else
                StopsTooEarly(FilterMistakeKind.StillToCome, place.From, LastEnd,
                    PqlHelpLine.Of(PqlSays.PickWhatComesAfter, field.Name), PqlFix.TakeOut(place.From, LastEnd));
            return GaveUp(named);
        }

        if (first.Kind == PqlPieceKind.Open && first.From == place.To)
        {
            _at++;
            SkipToTheNextJoiner();
            if (Peek()?.Kind == PqlPieceKind.Close) _at++;
            Wrong(FilterMistakeKind.CannotBeUsedYet, place.From, LastEnd,
                PqlHelpLine.Of(PqlSays.DoesNotBelongHere, _source.Written(place.From, LastEnd)),
                PqlFix.TakeOut(place.From, LastEnd));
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
                var end = EndOfThePhrase() is var phrase && phrase > first.From ? phrase : first.To;
                Wrong(FilterMistakeKind.StillToCome, first.From, end,
                    PqlHelpLine.Of(PqlSays.PickWhatComesAfter, field.Name),
                    field.Kind == PqlKind.YesNo
                        ? YesOrNo(field, place.From, end)
                        : [PqlFix.TakeOut(place.From, end)]);
            }

            return GaveUp(named);
        }

        if (field.HasAnOrder && !value.IsNone && ReadADash(field, false))
            return ReadTheOtherEnd(field, value, isInAList: false, PqlOp.Is, place.From) is { } span
                ? Done(named, PqlOp.Between, [span], _edits.Count, true)
                : GaveUp(named);

        if (field.HasAnOrder && !value.IsNone)
        {
            var before = LastEnd;
            var up = PqlSigns.EndOfAndUp(_source.View, LastEnd);
            if ((up ?? PqlSigns.EndOfAndDown(_source.View, LastEnd)) is { } end)
            {
                SeekTo(end);
                if (!value.IsAWholeSide)
                    return Done(named, up != null ? PqlOp.AtLeast : PqlOp.AtMost, [value], _edits.Count, true);
                AWholeSideHasNoOrder(field, place.From, value, _source.Written(before, end).Trim());
                return GaveUp(named);
            }
        }

        if (!field.HasAnOrder || value.IsNone || value.First.Level is { Side: not PqlSide.Either })
            return Done(named, PqlOp.Is, [value], _edits.Count, true);
        Wrong(FilterMistakeKind.WhichSign, place.From, LastEnd,
            PqlHelpLine.Of(PqlSays.WhatGoesBetween, field.Name, _source.Written(value.Place.From, value.Place.To)),
            new[] { PqlOp.Is, PqlOp.AtLeast, PqlOp.AtMost }
                .Select(op => Fix(place.From, LastEnd, Written(field, op, value))).ToArray());
        return GaveUp(named);
    }

    private PqlUnread ReadTheWrongSign(NamedField named, PqlSign sign)
    {
        var field = named.Field;
        PqlValue? value;
        if (Peek() is { Kind: PqlPieceKind.Text } quoted && !field.HoldsNames)
        {
            _at++;
            value = new PqlReader(new PqlSource(quoted.Text, _words), _words, _isSignedIn).ReadOneValueOf(field);
        }
        else
        {
            value = Try(() => ReadValue(field, PqlOp.Is, isInAList: false));
        }

        SkipToTheNextJoiner();
        var (from, to) = (named.Place.From, LastEnd);
        var instead = !field.HasAnOrder || value is { IsAWholeSide: true }
            ? new[] { PqlOp.Is, PqlOp.IsNot }
            : [PqlOp.Is, PqlOp.AtLeast, PqlOp.AtMost];
        var fixes = field.Kind == PqlKind.YesNo ? YesOrNo(field, from, to)
            : value is { IsNone: false } ? instead.Select(op => Fix(from, to, Written(field, op, value))).ToArray()
            : [PqlFix.TakeOut(from, to)];
        var says = field.Kind == PqlKind.YesNo ? PqlSays.DidYouMeanThis
            : sign.Op.NeedsAnOrder() ? PqlSays.NeedsAnOrder : PqlSays.IsForNames;
        Wrong(FilterMistakeKind.SignDoesNotFit, sign.Place.From, sign.Place.To,
            PqlHelpLine.Of(says, PqlOps.Written[sign.Op], field.Name), fixes);
        return GaveUp(named);
    }

    private PqlValue? ReadOneValueOf(PqlField field)
    {
        return _pieces.Count == 0 || Ends(_pieces[0]) ? null : Try(() => ReadValue(field, PqlOp.Is, isInAList: false));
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
                Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, piece.To, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                    Fix(piece.From, LastEnd, AnExampleOfDays));
                return Unread(piece.From);
            case PqlPieceKind.Number or PqlPieceKind.Time:
                return ReadANumberAlone(piece.From);
            case PqlPieceKind.Text:
                _at++;
                return ReadAnUnknownWord(piece, LastEnd);
        }

        if (piece.Word == "in" && next?.Kind == PqlPieceKind.Open && FieldAt(_at + 2) is { } inside)
            return ReadAListWithItsFieldInside(piece, inside);
        if (piece.Word is "from" or "select") return ReadBehindAnotherLanguagesStart(piece, next);
        if (sign is { } alone && (piece.Kind == PqlPieceKind.Sign || PqlOps.Written.Values.Contains(piece.Word)))
            return ReadASignAlone(piece, alone);
        if (piece.Kind == PqlPieceKind.Word)
            return next?.Kind == PqlPieceKind.Open && next.From == piece.To
                ? ReadACall(piece)
                : ReadAnUnknownWord(piece, EndOfThePhrase());

        _at++;
        DoesNotBelongHere(piece);
        return Ends(Peek()) ? Unread(piece.From) : ReadPart(null, null);
    }

    private void DoesNotBelongHere(PqlPiece piece)
    {
        var written = _source.Written(piece.From, piece.To);
        Wrong(FilterMistakeKind.DoesNotBelongHere, piece.From, piece.To,
            PqlHelpLine.Of(PqlSays.DoesNotBelongHere, written), PqlFix.Cut(piece.From, piece.To));
    }

    private PqlUnread ReadAListWithItsFieldInside(PqlPiece piece, NamedField inside)
    {
        var close = inside.Next;
        while (PieceAt(close) is { } passed && passed.Kind != PqlPieceKind.Close) close++;
        var (after, end) = (PieceAt(inside.Next), PieceAt(close)?.To ?? _source.Text.Length);
        var (name, sign) = (inside.Field.Name, PqlOps.Written[PqlOp.In]);
        var fix = after?.Kind != PqlPieceKind.Comma
            ? PqlFix.TakeOut(piece.From, end)
            : Fix(piece.From, end,
                $"{name} {sign} ({_source.Written(after.To, PieceAt(close)?.From ?? _source.Text.Length).Trim()})");
        _at = Math.Min(_pieces.Count, close + 1);
        Wrong(FilterMistakeKind.NothingInFront, piece.From, end,
            PqlHelpLine.Of(PqlSays.NeedsSomethingInFront, sign, name), fix);
        return Unread(piece.From);
    }

    private PqlUnread ReadBehindAnotherLanguagesStart(PqlPiece piece, PqlPiece? next)
    {
        var where = _pieces.Skip(_at).FirstOrDefault(word => word.Word == "where");
        var end = where?.To ?? (next != null && FieldAt(_at + 1) == null ? next.To : piece.To);
        Wrong(FilterMistakeKind.StartsWithAField, piece.From, end, PqlHelpLine.Of(PqlSays.StartsWithAField),
            PqlFix.Cut(piece.From, AfterSpaces(end)));
        SeekTo(end);
        return Ends(Peek())
            ? Unread(piece.From)
            : new PqlUnread { Place = new PqlPlace(piece.From, ReadPart(null, null).Place.To) };
    }

    private PqlUnread ReadASignAlone(PqlPiece piece, PqlSign sign)
    {
        _at++;
        var value = Ends(Peek())
            ? null
            : Try(() =>
            {
                SeekTo(sign.Place.To);
                return ReadValue(PqlFields.Level, PqlOp.Is, isInAList: false);
            });
        SkipToTheNextJoiner();
        var fitsALevel = PqlFields.Level.Takes(sign.Op) && sign.Op != PqlOp.Between && !sign.Op.TakesAList();
        Wrong(FilterMistakeKind.NothingInFront, piece.From, sign.Place.To,
            PqlHelpLine.Of(PqlSays.NeedsSomethingInFront, PqlOps.Written[sign.Op], PqlFields.Level.Name),
            value != null && fitsALevel
                ? Fix(piece.From, LastEnd, Written(PqlFields.Level, sign.Op, value))
                : PqlFix.TakeOut(piece.From, LastEnd));
        return Unread(piece.From);
    }

    private PqlUnread ReadACall(PqlPiece piece)
    {
        _at++;
        var depth = 0;
        do
        {
            if (Peek()!.Kind == PqlPieceKind.Open) depth++;
            if (Peek()!.Kind == PqlPieceKind.Close) depth--;
            _at++;
        } while (depth > 0 && Peek() != null);

        Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, LastEnd,
            PqlHelpLine.Of(PqlSays.DoesNotBelongHere, _source.Written(piece.From, LastEnd)),
            PqlFix.TakeOut(piece.From, LastEnd));
        return Unread(piece.From);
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
            var value = Peek();
            var hasAValue = value != null && !Ends(value);
            if (hasAValue)
            {
                _at++;
                SkipToTheNextJoiner();
            }

            var name = _source.Written(piece.From, end);
            if (ForLater.Contains(piece.Word))
                Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, LastEnd,
                    PqlHelpLine.Of(PqlSays.DoesNotBelongHere, _source.Written(piece.From, piece.To)),
                    PqlFix.TakeOut(piece.From, LastEnd));
            else if (InsteadOfAName(name, sign.Op, value) is { } instead)
                Wrong(FilterMistakeKind.NoSuchField, piece.From, end, PqlHelpLine.Of(PqlSays.NoSuchThing, name),
                    Fix(piece.From, LastEnd, instead));
            else WrongName(name, piece, end, hasAValue, AnswerIn(value) != null);
            return Unread(piece.From);
        }

        if (!isQuoted && ForLater.Contains(piece.Word))
        {
            _at = _pieces.Count;
            Wrong(FilterMistakeKind.CannotBeUsedYet, piece.From, LastEnd,
                PqlHelpLine.Of(PqlSays.DoesNotBelongHere, piece.Word), PqlFix.TakeOut(piece.From, LastEnd));
            return Unread(piece.From);
        }

        var words = isQuoted ? piece.Text : _source.Written(piece.From, end);
        if ((PqlSigns.EndOfAndUp(_source.View, LastEnd) ?? PqlSigns.EndOfAndDown(_source.View, LastEnd)) is { } more &&
            ScaleOf(words) is { } scale)
        {
            var isUp = PqlSigns.EndOfAndUp(_source.View, LastEnd) != null;
            SeekTo(more);
            Wrong(FilterMistakeKind.NoFieldBeforeIt, piece.From, more,
                PqlHelpLine.Of(PqlSays.BelongsTo, words, scale.Name),
                Fix(piece.From, more, Written(scale, isUp ? PqlOp.AtLeast : PqlOp.AtMost,
                    new PqlValue(PqlAtom.Of(_words.ValuesOf(scale)!.Find(words)!)))));
            return Unread(piece.From);
        }

        if (next?.Kind is PqlPieceKind.Text or PqlPieceKind.Dash or PqlPieceKind.Sign or PqlPieceKind.Other
            or PqlPieceKind.Open) SkipToTheNextJoiner();
        var to = Math.Max(end, LastEnd);
        _problems.Add(new PqlProblem(new FilterMistake(FilterMistakeKind.NoFieldBeforeIt, piece.From, to), meanings =>
        {
            var (owner, meant) = meanings.CouldBe(words, mayBeSeveral: !isQuoted);
            return new PqlProposal(
                owner == null
                    ? PqlHelpLine.Of(PqlSays.NoSuchThing, words)
                    : PqlHelpLine.Of(PqlSays.BelongsTo, words, owner.Name),
                meant.Count == 0
                    ? [PqlFix.TakeOut(piece.From, to)]
                    : meant.Select(filter => Fix(piece.From, to, filter)).ToArray());
        }));
        return Unread(piece.From);
    }

    private void WrongName(string name, PqlPiece piece, int end, bool hasAValue, bool asksYesOrNo)
    {
        var (to, word) = (LastEnd, _source.Written(piece.From, piece.To));
        _problems.Add(new PqlProblem(new FilterMistake(FilterMistakeKind.NoSuchField, piece.From, end), meanings =>
            new PqlProposal(PqlHelpLine.Of(PqlSays.NoSuchThing, name),
                meanings.FieldsNear(word, asksYesOrNo).Select(field => Fix(piece.From, end, field.Name))
                    .Append(PqlFix.TakeOut(piece.From, to)).ToArray())) { HasAValueBehindIt = hasAValue });
    }

    private static bool? AnswerIn(PqlPiece? value)
    {
        return value?.Word switch
        {
            "true" or "yes" => true,
            "false" or "no" => false,
            _ => null
        };
    }

    private string? InsteadOfAName(string name, PqlOp op, PqlPiece? value)
    {
        if (AnswerIn(value) is { } answer && PqlSlang.Of(name, _words) is { } slang)
            return answer == (op != PqlOp.IsNot) ? slang.Filter : slang.Opposite;
        if (PqlText.Same(name) != PqlSlang.Players || value?.Kind != PqlPieceKind.Number ||
            !PqlFields.Level.Takes(op) || op.TakesAList() || op == PqlOp.Between ||
            Parsed(value.Written) is not (var players and <= PqlLevel.MostPlayers)) return null;
        return Written(PqlFields.Level, op, new PqlValue(PqlAtom.Of(new PqlLevel(PqlSide.CoOp,
            Math.Max(PqlLevel.FewestPlayers, (int)players)))));
    }

    private PqlField? ScaleOf(string words)
    {
        return PqlFields.All.Where(_words.Offers).FirstOrDefault(field => field.Kind == PqlKind.Scale &&
                                                     (_isSignedIn || !field.AboutThePlayer) &&
                                                     _words.ValuesOf(field)!.Find(words) != null);
    }
}
