using System.Text.RegularExpressions;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private int _brackets;

    public static PqlCaret CaretIn(PqlSource source, int caret, PqlWords words, bool isSignedIn)
    {
        var text = source.Text;
        var head = new PqlReader(new PqlSource(text[..caret], words), words, isSignedIn);
        var found = head.WalkToTheEnd() with { Caret = caret, To = caret };

        var around = source.Pieces.FirstOrDefault(piece => piece.From < caret && piece.To > caret);
        var next = source.Pieces.FirstOrDefault(piece => piece.From >= caret);
        if (around?.Kind == PqlPieceKind.Text &&
            (around.IsStillOpen || TakesTheNextConditionAlong().IsMatch(source.View[caret..around.To])))
            found = found with
            {
                To = caret + text.Skip(caret).TakeWhile(PqlText.IsLetterOrNumber).Count(), IsCut = true
            };
        else if (around != null && !(around.Kind == PqlPieceKind.Text && found.At == PqlCaretAt.Next))
            found = found with
            {
                To = around.Kind == PqlPieceKind.Word && !char.IsWhiteSpace(text[caret - 1]) &&
                     !IsAWholeWord(source.Written(around.From, around.To), words) &&
                     IsAWholeWord(source.Written(caret, around.To), words)
                    ? caret
                    : around.To
            };

        if (found.Typed.Length > 0 || found.To != caret || next == null ||
            !string.IsNullOrWhiteSpace(text[caret..next.From])) return found;
        if (found is { At: PqlCaretAt.AList, Open: null } && next.Kind == PqlPieceKind.Open)
            return found with { From = next.From, To = next.To };
        if (found.At is not (PqlCaretAt.ASign or PqlCaretAt.AValue) || next.IsAJoiner) return found;
        return new PqlReader(source, words, isSignedIn).WhatStandsBehind(found, next) is { } behind
            ? found with { From = next.From, To = behind }
            : found;
    }

    private int? WhatStandsBehind(PqlCaret caret, PqlPiece next)
    {
        _at = _pieces.IndexOf(next);
        var field = caret.Field!;
        if (caret.At == PqlCaretAt.ASign) return PqlSigns.At(_source.View, next.From, field)?.Place.To;
        if (FieldAt(_at) != null || (next.Kind != PqlPieceKind.Text && field.Kind == PqlKind.Text)) return null;
        return Try(() => ReadValue(field, caret.Op, isInAList: false)) == null ? null : LastEnd;
    }

    private static bool IsAWholeWord(string word, PqlWords words)
    {
        return PqlFields.ByName.ContainsKey(word) ||
               word.ToLowerInvariant() is "and" or "or" or "not" or PqlFields.Yes or PqlFields.No or "none" ||
               PqlOps.Written.Values.Contains(word.ToLowerInvariant()) || AWrittenLevel().IsMatch(word) ||
               PqlFields.All.Where(words.Offers).Any(field => words.ValuesOf(field)?.IsExact(word) == true);
    }

    private int End => _source.Text.Length;

    private PqlCaret Here(PqlCaretAt at)
    {
        return new PqlCaret(at, End);
    }

    private PqlCaret Typing(PqlCaretAt at, int index)
    {
        var from = _pieces[index].From;
        return new PqlCaret(at, from) { Typed = _source.Text[from..] };
    }

    private int NextEnd(int from)
    {
        while (PieceAt(from) is { } piece && !Ends(piece)) from++;
        return from;
    }

    private bool IsPast(int index)
    {
        return PieceAt(index) is { IsAJoiner: true } joiner && joiner.To < End;
    }

    private PqlCaret WalkToTheEnd()
    {
        while (true)
            if (WalkOverAPart() is { } here) return here with { Depth = _brackets };
    }

    private PqlCaret? WalkOverAPart()
    {
        PqlLead? lead = null;
        for (; Peek() is { } passed; _at++)
        {
            var isFinished = passed.To < End;
            if (passed.Kind == PqlPieceKind.Open) _brackets++;
            else if (isFinished && (passed.Word == "not" || IsNo(passed)))
                lead = new PqlLead(passed.Word == "not", lead?.From ?? passed.From, passed.To);
            else if (!isFinished || !passed.IsAJoiner) break;
        }

        if (Peek() is not { } piece) return Here(PqlCaretAt.AField) with { Start = lead?.From ?? End, Lead = lead };
        var start = lead?.From ?? piece.From;
        var named = FieldAt(_at);
        return named is { Side: PqlSide.Either } field && field.Place.To < End
            ? WalkOverACondition(field, start, lead)
            : WalkOverWords(piece, named != null, start, lead);
    }

    private PqlCaret? WalkOverWords(PqlPiece piece, bool isAField, int start, PqlLead? lead)
    {
        var first = _at;
        var stop = NextEnd(first + 1);
        if (IsPast(stop))
        {
            _at = stop + 1;
            return null;
        }

        if (PieceAt(stop)?.Kind == PqlPieceKind.Close)
        {
            _at = stop;
            return WalkBehind(Here(PqlCaretAt.Next) with { Start = start }, isClosed: false);
        }

        var sign = Enumerable.Range(first + 1, Math.Max(0, stop - first - 1))
            .FirstOrDefault(index => _pieces[index] is { Kind: PqlPieceKind.Sign, Written: not (":" or "!") });
        return sign > 0 && (isAField || ALevelAt(piece.From) == null)
            ? Here(PqlCaretAt.BehindAnUnknownName) with
            {
                Start = start, Name = new PqlPlace(piece.From, _pieces[sign - 1].To)
            }
            : Typing(PqlCaretAt.AWord, first) with { Start = start, Lead = lead };
    }

    private PqlCaret? WalkOverACondition(NamedField named, int start, PqlLead? lead)
    {
        var field = named.Field;
        PqlCaret In(PqlCaret caret) => caret with
        {
            Field = field, Start = start, Lead = lead, Own = named.Place.From
        };

        _at = named.Next;
        if (Peek() is not { } next) return In(Here(PqlCaretAt.ASign));
        if (IsPast(_at))
        {
            _at++;
            return null;
        }

        if (next.Kind == PqlPieceKind.Close) return WalkBehind(In(Here(PqlCaretAt.Next)), isClosed: false);
        var sign = PqlSigns.At(_source.View, next.From, field);
        var text = _source.Text;
        if (sign == null || (sign.Value.Place.To == End &&
                             (char.IsAsciiLetter(text[^1]) || text[sign.Value.Place.From..] is "<" or ">" or "!")))
        {
            var stop = NextEnd(_at);
            if (sign != null || !IsPast(stop)) return In(Typing(PqlCaretAt.BehindAFieldInLetters, _at));
            _at = stop + 1;
            return null;
        }

        var (op, place) = (sign.Value.Op, sign.Value.Place);
        PqlCaret Signed(PqlCaret caret) => In(caret) with { Op = op, SignPlace = place };
        SeekTo(place.To);
        if (!field.TakesInSomeWay(op))
        {
            var stop = NextEnd(_at);
            if (Peek() is not { } value) return Signed(Here(PqlCaretAt.ASign)) with { From = place.From };
            if (PieceAt(stop) == null)
                return Signed(new PqlCaret(PqlCaretAt.BehindAFieldInLetters, place.From) { Typed = text[value.From..] });
        }

        return op.TakesAList() ? WalkOverAList(field, Signed) : WalkOverAValue(field, op, Signed);
    }

    private readonly record struct PassedValue(PqlCaret? Caret = null, PqlValue? Value = null, bool IsPast = false);

    private PqlCaret? WalkOverAValue(PqlField field, PqlOp op, Func<PqlCaret, PqlCaret> signed)
    {
        var behind = signed(Here(PqlCaretAt.Next));
        var first = WalkOverOne(field, op, null,
            caret => signed(caret) with { IsAtTheFirstEnd = op == PqlOp.Between });
        if (first.Caret != null) return first.Caret;
        if (first.IsPast) return null;
        if (first.Value == null || op != PqlOp.Between) return WalkBehind(behind, isClosed: false);
        if (!ReadADash(field, isBetween: true))
            return signed(Here(PqlCaretAt.AValue)) with { IsAtTheFirstEnd = true };

        var last = WalkOverOne(field, op, first.Value.First.Level,
            caret => signed(caret) with { First = first.Value, IsAtTheSecondEnd = true });
        if (last.Caret != null) return last.Caret;
        return last.IsPast ? null : WalkBehind(behind, isClosed: false);
    }

    private PassedValue WalkOverOne(PqlField field, PqlOp op, PqlLevel? otherEnd, Func<PqlCaret, PqlCaret> signed)
    {
        var start = _at;
        if (Peek() is not { } piece) return new PassedValue(signed(Here(PqlCaretAt.AValue)));
        if (IsPast(start))
        {
            _at++;
            return new PassedValue(IsPast: true);
        }

        var value = Try(() => ReadValue(field, op, isInAList: false, otherEnd));
        var (last, after) = (LastEnd, _at);
        var isShut = piece is { Kind: PqlPieceKind.Text, IsStillOpen: false };
        var isLoose = field.Kind == PqlKind.Text && piece.Kind != PqlPieceKind.Text;
        var stop = NextEnd(start);
        if (value == null && isShut && op is PqlOp.Like or PqlOp.NotLike)
        {
            value = new PqlValue(PqlAtom.Of(piece.Text)) { Place = new PqlPlace(piece.From, piece.To) };
            (last, after) = (piece.To, start + 1);
        }

        var mayBeLonger = isLoose && _words.NamesOf(field)!.GoesOnFrom(_source.Text[piece.From..]);
        if (value != null && !mayBeLonger && (last < End || isShut) && (!isLoose || IsPast(stop)))
        {
            _at = after;
            return new PassedValue(Value: value);
        }

        if (IsPast(stop) && !mayBeLonger)
        {
            _at = stop + 1;
            return new PassedValue(IsPast: true);
        }

        if (PieceAt(stop)?.Kind == PqlPieceKind.Close && !isLoose)
        {
            _at = stop;
            return new PassedValue();
        }

        var isWhole = value != null && !mayBeLonger && !(value.IsAWholeSide && !op.AsksForTheWhole()) &&
                      !(piece is { Kind: PqlPieceKind.Text, IsStillOpen: true } && !IsSomeName(field, piece.Text));
        return new PassedValue(signed(Typing(PqlCaretAt.AValue, start)) with { IsWhole = isWhole });
    }

    private bool IsSomeName(PqlField field, string said)
    {
        return _words.ValuesOf(field)?.IsExact(said) ?? _words.NamesOf(field)?.Knows(said) ?? false;
    }

    private PqlCaret? WalkOverAList(PqlField field, Func<PqlCaret, PqlCaret> signed)
    {
        var open = Peek();
        PqlCaret InIt(PqlCaret caret) => signed(caret) with { Open = open?.From };
        if (open == null) return InIt(Here(PqlCaretAt.AList));
        if (open.Kind == PqlPieceKind.Open) _at++;

        PqlLevel? before = null;
        while (Peek() is { } piece)
        {
            if (piece.Kind == PqlPieceKind.Close)
            {
                _at++;
                return WalkBehind(InIt(Here(PqlCaretAt.Next)) with { IsClosed = true }, isClosed: true);
            }

            if (piece.Kind is PqlPieceKind.Comma or PqlPieceKind.Dash)
            {
                _at++;
                continue;
            }

            if (IsPast(_at))
            {
                _at++;
                if (Peek() is not { } next || FieldAt(_at) != null || LeavesTheList(field, piece, next)) return null;
                continue;
            }

            var start = _at;
            var value = Try(() => ReadValue(field, PqlOp.In, isInAList: true, before));
            if (value != null && (LastEnd < End || piece is { Kind: PqlPieceKind.Text, IsStillOpen: false }))
            {
                before = value.First.Level;
                continue;
            }

            _at = start;
            var comma = _pieces.FindIndex(start + 1, other => other.Kind == PqlPieceKind.Comma);
            if (value == null && comma > 0)
            {
                _at = comma;
                continue;
            }

            return InIt(Typing(PqlCaretAt.AList, start)) with
            {
                IsWhole = value != null && piece.Kind != PqlPieceKind.Text
            };
        }

        return InIt(Here(PqlCaretAt.AList));
    }

    private bool LeavesTheList(PqlField field, PqlPiece joiner, PqlPiece next)
    {
        if (next.Kind != PqlPieceKind.Word || next.To != End || _words.NamesOf(field) != null ||
            !PqlFields.All.Where(_words.Offers)
                .Any(other => other.Name.StartsWith(next.Word, StringComparison.OrdinalIgnoreCase)))
            return false;
        if (field.Kind == PqlKind.Level)
            return joiner.JoinsWithAnd == true || !PqlLevelText.IsASide(next.Word) ||
                   !PqlSides.Named(next.Word).IsAFolder();
        return _words.ValuesOf(field) is not { } values ||
               !values.Said.Any(said => said.StartsWith(next.Word, StringComparison.Ordinal));
    }

    private PqlCaret? WalkBehind(PqlCaret finished, bool isClosed)
    {
        while (true)
        {
            if (Peek() is not { } piece) return finished with { IsClosed = isClosed };
            if (piece.Kind == PqlPieceKind.Close)
            {
                _brackets = Math.Max(0, _brackets - 1);
                _at++;
                isClosed = true;
                continue;
            }

            if (piece.Kind == PqlPieceKind.Dot || (piece.Kind == PqlPieceKind.Comma && Peek(1) != null))
            {
                _at++;
                continue;
            }

            if (IsPast(_at))
            {
                _at++;
                return null;
            }

            if (piece.Kind == PqlPieceKind.Comma) return finished with { IsClosed = isClosed };
            var here = finished with { At = PqlCaretAt.NextInLetters, IsClosed = isClosed, From = piece.From };
            if (piece.IsAJoiner) return here with { Typed = _source.Text[piece.From..], Lead = null };

            var stop = NextEnd(_at);
            if (IsPast(stop))
            {
                _at = stop + 1;
                return null;
            }

            var isALead = piece.To < End && (piece.Word == "not" || IsNo(piece));
            var typed = isALead ? Peek(1) : piece;
            return here with
            {
                Typed = typed == null ? "" : _source.Text[typed.From..],
                Lead = isALead ? new PqlLead(piece.Word == "not", piece.From, piece.To) : null
            };
        }
    }

    [GeneratedRegex(@"[=<>(]|['""].*\s(?:and|or)\s", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex TakesTheNextConditionAlong();

    [GeneratedRegex(@"^(?:s|d|hd|sp|dp|coop)[0-9]{1,2}\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex AWrittenLevel();
}
