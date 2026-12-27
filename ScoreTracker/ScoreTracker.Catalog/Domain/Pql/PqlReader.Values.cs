using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private const decimal HigherThanAnything = 1_000_000_000_000_000m;
    private const decimal LongestLength = 999 * 60 + 59;

    private PqlValue? ReadValue(PqlField field, PqlOp op, bool isInAList, PqlLevel? otherEnd = null)
    {
        var piece = Peek();
        if (piece == null || Ends(piece))
        {
            Wrong(FilterMistakeKind.StillToCome, StartOfTheCondition(LastEnd - 1, field), piece?.From ?? LastEnd);
            return null;
        }

        if (piece.Kind is PqlPieceKind.Open or PqlPieceKind.Comma ||
            (piece.Kind == PqlPieceKind.Sign && field.Kind != PqlKind.Text))
        {
            _at++;
            Wrong(FilterMistakeKind.DoesNotBelongHere, piece.From, piece.To);
            return null;
        }

        if (Nothing.Contains(piece.Word) && !op.AsksForAPiece() && (field.Kind != PqlKind.Text || piece.Word == "none"))
            return ReadNone(field, op, piece);

        var read = field.Kind switch
        {
            PqlKind.Level => ReadALevel(piece, op, otherEnd),
            PqlKind.Number => ReadANumber(field, piece, op, isInAList),
            PqlKind.Length => ReadALength(piece),
            PqlKind.YesNo => ReadAnAnswer(piece),
            PqlKind.Text => ReadAName(field, piece, op, isInAList),
            _ => op.AsksForAPiece() ? ReadAName(field, piece, op, isInAList) : ReadOneOfTheSet(field, piece)
        };
        if (read == null) return null;

        var value = read with { Place = new PqlPlace(piece.From, LastEnd) };
        if (!value.IsNeat) _edits.Add(new PqlEdit(value.Place.From, value.Place.To, PqlWriter.Write(field, value)));
        return value;
    }

    private PqlValue? ReadNone(PqlField field, PqlOp op, PqlPiece none)
    {
        _at++;
        if (field.Kind == PqlKind.Level) Wrong(FilterMistakeKind.EveryChartHasALevel, none.From, none.To);
        else if (field.Kind == PqlKind.YesNo) Wrong(FilterMistakeKind.TrueOrFalse, none.From, none.To);
        else if (!op.AsksForTheWhole())
            Wrong(FilterMistakeKind.NoneHasNoOrder, StartOfTheCondition(none.From, field), none.To);
        else
        {
            if (none.Word != "none") _edits.Add(new PqlEdit(none.From, none.To, "none"));
            return PqlValue.Unknown with { Place = new PqlPlace(none.From, none.To), IsNeat = true };
        }

        return null;
    }

    private int StartOfTheCondition(int place, PqlField field)
    {
        for (var index = _pieces.FindIndex(piece => piece.To > place); index >= 0; index--)
            if (PqlFields.ByName.GetValueOrDefault(_pieces[index].Word) == field) return _pieces[index].From;
        return place;
    }

    private PqlValue? ReadALevel(PqlPiece piece, PqlOp op, PqlLevel? otherEnd)
    {
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        var quoted = PqlText.Plain(piece.Text.Trim());
        var view = isQuoted ? quoted : _source.View;
        var at = isQuoted ? 0 : piece.From;

        if (PqlLevelText.At(view, at) is { } level && (!isQuoted || level.Place.To == view.Length))
        {
            if (isQuoted) _at++;
            else SeekTo(level.Place.To);
            var hasASide = level.Level.Side != PqlSide.Either;
            var side = hasASide ? level.Level.Side : otherEnd is { Side: not PqlSide.Either } end ? end.Side : _side;
            var read = level.Level with { Side = side };
            if (read.Exists)
                return new PqlValue(PqlAtom.Of(read))
                {
                    IsNeat = level.IsNeat && (isQuoted
                        ? piece.IsNeat
                        : hasASide || otherEnd is null or { Side: PqlSide.Either }),
                    HasNoSide = !hasASide
                };
            Wrong(FilterMistakeKind.LevelOutOfRange, piece.From, LastEnd);
            return null;
        }

        if (PqlLevelText.SideAt(view, at) is { } whole && whole.Side.IsAFolder() &&
            (!isQuoted || whole.End == view.Length))
        {
            if (isQuoted) _at++;
            else SeekTo(whole.End);
            if (op.AsksForTheWhole() || (op == PqlOp.Between && otherEnd == null))
                return new PqlValue(PqlAtom.Of(new PqlLevel(whole.Side, null)))
                    { IsNeat = whole.IsNeat && (!isQuoted || piece.IsNeat) };
            Wrong(FilterMistakeKind.WholeSide,
                otherEnd == null ? StartOfTheCondition(piece.From, PqlFields.Level) : piece.From, LastEnd);
            return null;
        }

        var phrase = isQuoted ? piece.To : EndOfThePhrase();
        SeekTo(phrase > piece.From ? phrase : piece.To);
        Wrong(FilterMistakeKind.NotALevel, piece.From, phrase > piece.From ? phrase : piece.To);
        return null;
    }

    private PqlValue? ReadANumber(PqlField field, PqlPiece piece, PqlOp op, bool isInAList)
    {
        var from = piece.From;
        if (piece.Kind == PqlPieceKind.Text && ANumber().Match(PqlText.Plain(piece.Text.Trim())) is { Success: true } quoted &&
            quoted.Groups[1].Length <= field.Decimals)
        {
            _at++;
            return new PqlValue(PqlAtom.Of(Parsed(quoted.Value))) { IsNeat = piece.IsNeat };
        }

        var isNegative = piece.Kind == PqlPieceKind.Dash && Peek(1) is { Kind: PqlPieceKind.Number } behind &&
                         behind.From == piece.To;
        if (isNegative) _at++;
        if (Peek() is not { Kind: PqlPieceKind.Number } number)
        {
            var isADay = piece.Kind == PqlPieceKind.Day && field == PqlFields.RecordedDays;
            var end = piece.Kind == PqlPieceKind.Text || isADay
                ? piece.To
                : Math.Max(piece.To, Math.Max(EndOfThePhrase(), EndOfTheBlob(from)));
            SeekTo(end);
            Wrong(isADay ? FilterMistakeKind.CannotBeUsedYet : FilterMistakeKind.NotANumber, from, end);
            return null;
        }

        if (HasAnUnclearComma(field, number, isInAList))
        {
            var last = 2;
            while (IsAttached(last + 1, PqlPieceKind.Comma) && IsAttached(last + 2, PqlPieceKind.Number)) last += 2;
            var end = Peek(last)!.To;
            _at += last + 1;
            Wrong(FilterMistakeKind.OneNumberOrTwo, from, end);
            return null;
        }

        _at++;
        var isNeat = true;
        var value = Parsed(number.Written);
        var decimals = number.Written.Length - number.Written.IndexOf('.') - 1;
        var next = Peek();
        if (next?.From == number.To && next.Word is "k" or "m")
        {
            value *= next.Word == "k" ? 1_000 : 1_000_000;
            isNeat = false;
            _at++;
        }
        else if (next?.Kind == PqlPieceKind.Dot && next.From == number.To && Peek(1)?.From != next.To)
        {
            _edits.Add(new PqlEdit(next.From, next.To, ""));
            _at++;
        }

        var fits = isNeat
            ? !number.Written.Contains('.') || decimals <= field.Decimals
            : value == Math.Round(value, field.Decimals);
        if (!fits || number.Written.Count(letter => letter == '.') > 1)
        {
            Wrong(FilterMistakeKind.TooManyDecimals, from, LastEnd);
            return null;
        }

        if (next != null && next.From == LastEnd && PqlText.IsLetterAt(_source.View, LastEnd))
        {
            var end = Math.Max(next.To, Math.Max(EndOfThePhrase(), EndOfTheBlob(from)));
            SeekTo(end);
            Wrong(FilterMistakeKind.NotANumber, from, end);
            return null;
        }

        return new PqlValue(PqlAtom.Of(isNegative ? -value : value)) { IsNeat = isNeat };
    }

    private bool HasAnUnclearComma(PqlField field, PqlPiece number, bool isInAList)
    {
        if (!IsAttached(1, PqlPieceKind.Comma) || !IsAttached(2, PqlPieceKind.Number) || number.Written.Contains('.'))
            return false;
        if (!isInAList) return true;
        var digits = Peek(2)!.Written.Length;
        return field.Decimals == 0
            ? digits == 3 && Parsed(number.Written) < 1000 && field == PqlFields.Score
            : digits <= field.Decimals;
    }

    private bool IsAttached(int ahead, PqlPieceKind kind)
    {
        return Peek(ahead) is { } piece && piece.Kind == kind && piece.From == Peek(ahead - 1)?.To;
    }

    private PqlValue? ReadALength(PqlPiece piece)
    {
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        if (ATime().Match(isQuoted ? PqlText.Plain(piece.Text.Trim()) : piece.Kind == PqlPieceKind.Time ? piece.Written : "")
            is { Success: true } time)
        {
            _at++;
            return new PqlValue(PqlAtom.Of(Parsed(time.Groups[1].Value) * 60 + Parsed(time.Groups[2].Value)))
                { IsNeat = isQuoted ? piece.IsNeat : time.Groups[1].Length < 3 };
        }

        var end = Math.Max(piece.To, EndOfTheBlob(piece.From));
        if (piece.Kind != PqlPieceKind.Number) end = Math.Max(end, EndOfThePhrase());
        else if (!IsAt(_source.View, piece.To, ":"))
        {
            _at++;
            var unit = Peek()?.Word ?? "";
            var inMinutes = AMinute().IsMatch(unit);
            if (inMinutes || ASecond().IsMatch(unit))
            {
                _at++;
                var parts = piece.Written.Split('.');
                var number = Parsed(string.Join('.', parts.Take(2)));
                var seconds = Math.Round(inMinutes ? number * 60 : number, MidpointRounding.AwayFromZero);
                return new PqlValue(PqlAtom.Of(Math.Min(seconds, LongestLength)));
            }

            end = piece.To;
        }

        SeekTo(end);
        Wrong(FilterMistakeKind.NotALength, piece.From, end);
        return null;
    }

    private PqlValue? ReadAnAnswer(PqlPiece piece)
    {
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        var said = isQuoted ? PqlText.Same(piece.Text) : _source.View[piece.From..piece.To].ToLowerInvariant();
        var answer = said switch
        {
            "true" or "yes" or "y" or "1" => PqlFields.Yes,
            "false" or "no" or "n" or "0" => PqlFields.No,
            _ => null
        };
        var end = answer == null && !isQuoted ? Math.Max(piece.To, EndOfThePhrase()) : piece.To;
        SeekTo(end);
        if (answer != null)
            return new PqlValue(PqlAtom.Of(answer))
                { IsNeat = said is PqlFields.Yes or PqlFields.No && (!isQuoted || piece.IsNeat) };
        Wrong(FilterMistakeKind.TrueOrFalse, piece.From, end);
        return null;
    }

    private PqlValue? ReadOneOfTheSet(PqlField field, PqlPiece piece)
    {
        var values = _words.ValuesOf(field)!;
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        var said = isQuoted ? piece.Text : _source.Written(piece.From, piece.To);
        if (field == PqlFields.Type && !piece.IsStillOpen && PqlText.Same(said) is "s" or "d")
        {
            _at++;
            Wrong(FilterMistakeKind.WholeSide, piece.From, piece.To);
            return null;
        }

        if (isQuoted)
        {
            _at++;
            if (values.Find(piece.Text) is { } known)
                return new PqlValue(PqlAtom.Of(known))
                {
                    IsNeat = piece.IsNeat && piece.Text.Trim() == piece.Text &&
                             (field != PqlFields.Version || values.IsExact(piece.Text))
                };
            Wrong(FilterMistakeKind.NoSuchValue, piece.From, piece.To);
            return null;
        }

        if (OneOfTheSetAt(field, values, piece.From) is { } here)
        {
            SeekTo(here.End);
            return new PqlValue(PqlAtom.Of(here.Value));
        }

        if (field == PqlFields.Version && piece.Kind == PqlPieceKind.Number && values.Find(said) is { } version)
        {
            _at++;
            return new PqlValue(PqlAtom.Of(version));
        }

        var end = Math.Max(piece.To, EndOfThePhrase());
        SeekTo(end);
        Wrong(FilterMistakeKind.NoSuchValue, piece.From, end);
        return null;
    }

    private (string Value, int End)? OneOfTheSetAt(PqlField field, PqlValues values, int at)
    {
        foreach (var said in values.Said)
        {
            var end = at + said.Length;
            if (end > _source.Text.Length || PqlText.Fold(_source.Written(at, end)) != said ||
                PqlText.IsLetterAt(_source.View, end) || IsAt(_source.View, end, "'") ||
                (field == PqlFields.Grade && IsAt(_source.View, end, "+"))) continue;
            return (values.Find(said)!, end);
        }

        return null;
    }

    private PqlValue? ReadAName(PqlField field, PqlPiece piece, PqlOp op, bool isInAList)
    {
        if (piece.Kind == PqlPieceKind.Text)
        {
            _at++;
            var isASpace = piece.Text.Length > 0 && op is PqlOp.Contains or PqlOp.NotContains;
            if (!string.IsNullOrWhiteSpace(piece.Text) || isASpace)
                return new PqlValue(PqlAtom.Of(piece.Text)) { IsNeat = piece.IsNeat };
            Wrong(FilterMistakeKind.EmptyName, piece.From, piece.To);
            return null;
        }

        if (ARealNameAt(field, piece.From, isInAList) is { } name)
        {
            SeekTo(name.End);
            return new PqlValue(PqlAtom.Of(name.Written));
        }

        var end = EndOfThePhrase(anyWords: true);
        if (end <= piece.From)
        {
            _at++;
            Wrong(FilterMistakeKind.DoesNotBelongHere, piece.From, piece.To);
            return null;
        }

        SeekTo(end);
        return new PqlValue(PqlAtom.Of(_source.Written(piece.From, end)));
    }

    private (string Written, int End)? ARealNameAt(PqlField field, int at, bool isInAList)
    {
        foreach (var name in _words.NamesOf(field)?.StartingWith(_source.View[at]) ?? [])
        {
            var end = at + name.Written.Length;
            if (PqlText.Fold(_source.Written(at, end)) == name.Folded && end <= _source.View.Length &&
                (isInAList ? ANameEndsInAList() : ANameEnds()).IsMatch(_source.View, end)) return (name.Written, end);
        }

        return null;
    }

    private int EndOfTheBlob(int from)
    {
        var end = from;
        while (end < _source.View.Length && !char.IsWhiteSpace(_source.View[end]) &&
               _source.View[end] is not (',' or ')')) end++;
        return end;
    }

    private static decimal Parsed(string digits)
    {
        var number = decimal.TryParse(digits, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : HigherThanAnything;
        return Math.Clamp(number, -HigherThanAnything, HigherThanAnything);
    }

    [GeneratedRegex(@"^-?[0-9]+(?:\.([0-9]+))?\z", RegexOptions.CultureInvariant)]
    private static partial Regex ANumber();

    [GeneratedRegex(@"^([0-9]{1,3}):([0-5][0-9])\z", RegexOptions.CultureInvariant)]
    private static partial Regex ATime();

    [GeneratedRegex(@"^(?:m|mins?|minutes?)\z", RegexOptions.CultureInvariant)]
    private static partial Regex AMinute();

    [GeneratedRegex(@"^(?:s|secs?|seconds?)\z", RegexOptions.CultureInvariant)]
    private static partial Regex ASecond();

    [GeneratedRegex(@"\G\s*(?:\z|[),]|(?:and|or)(?![\p{L}\p{N}_])|\n)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ANameEnds();

    [GeneratedRegex(@"\G\s*(?:\z|[),]|(?:and|or)(?![\p{L}\p{N}_]))",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ANameEndsInAList();
}
