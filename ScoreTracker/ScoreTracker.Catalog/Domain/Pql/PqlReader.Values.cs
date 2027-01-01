using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlReader
{
    private const decimal HigherThanAnything = 1_000_000_000_000_000m;
    private const decimal LongestLength = 999 * 60 + 59;
    private const decimal TooMuchForACount = 100_000;
    private const int Thousands = 3;
    private const int AnExampleLevel = 20;
    private const int MostMinutes = 59;
    private const int MostMinutesMeant = 10;

    private PqlValue? ReadValue(PqlField field, PqlOp op, bool isInAList, PqlLevel? otherEnd = null)
    {
        var piece = Peek();
        if (piece == null || Ends(piece))
        {
            var (start, stop) = (StartOfTheCondition(LastEnd - 1, field), piece?.From ?? LastEnd);
            StopsTooEarly(FilterMistakeKind.StillToCome, start, stop,
                PqlHelpLine.Of(PqlSays.PickWhatComesAfter, _source.Written(start, stop).Trim()),
                PqlFix.TakeOut(start, stop));
            return null;
        }

        if (piece.Kind is PqlPieceKind.Open or PqlPieceKind.Comma ||
            (piece.Kind == PqlPieceKind.Sign && field.Kind != PqlKind.Text))
        {
            _at++;
            Wrong(FilterMistakeKind.DoesNotBelongHere, piece.From, piece.To,
                PqlHelpLine.Of(PqlSays.DoesNotBelongHere, _source.Written(piece.From, piece.To)),
                PqlFix.Cut(piece.From, piece.To));
            return null;
        }

        if (Nothing.Contains(piece.Word) && !op.AsksForAPiece() && (field.Kind != PqlKind.Text || piece.Word == "none"))
            return ReadNone(field, op, piece);

        var read = field.Kind switch
        {
            PqlKind.Level => ReadALevel(field, piece, op, otherEnd),
            PqlKind.Number => ReadANumber(field, piece, op, isInAList),
            PqlKind.Length => ReadALength(piece),
            PqlKind.YesNo => ReadAnAnswer(piece),
            PqlKind.Text => ReadAName(field, piece, op, isInAList),
            _ => op.AsksForAPiece() ? ReadAName(field, piece, op, isInAList) : ReadOneOfTheSet(field, piece, op)
        };
        if (read == null) return null;

        var value = read with { Place = new PqlPlace(piece.From, LastEnd) };
        if (!value.IsNeat) Replace(value.Place, PqlWriter.Write(field, value));
        return value;
    }

    private PqlValue? ReadNone(PqlField field, PqlOp op, PqlPiece none)
    {
        _at++;
        var start = StartOfTheCondition(none.From, field);
        if (field.EveryChartHasOne)
            Wrong(FilterMistakeKind.EveryChartHasOne, none.From, none.To,
                PqlHelpLine.Of(field == PqlFields.Level ? PqlSays.EveryChartHasALevel : PqlSays.EveryChartHasOne),
                WithoutTheValue(none.From, none.To, field));
        else if (field.Kind == PqlKind.YesNo)
            Wrong(FilterMistakeKind.TrueOrFalse, none.From, none.To, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                Answers.Select(answer => Fix(none.From, none.To, answer)).ToArray());
        else if (!op.AsksForTheWhole())
            Wrong(FilterMistakeKind.NoneHasNoOrder, start, none.To, PqlHelpLine.Of(PqlSays.NoneGoesWithIsAndIsNot),
                Fix(start, none.To, Written(field, PqlOp.Is, PqlValue.Unknown)),
                Fix(start, none.To, Written(field, PqlOp.IsNot, PqlValue.Unknown)));
        else
        {
            if (none.Word != "none") _edits.Add(new PqlEdit(none.From, none.To, "none"));
            return PqlValue.Unknown with { Place = new PqlPlace(none.From, none.To), IsNeat = true };
        }

        return null;
    }

    private PqlFix WithoutTheValue(int from, int to, PqlField field)
    {
        return PqlFix.TakeOut(_isInAList ? from : StartOfTheCondition(from, field), to);
    }

    private int StartOfTheCondition(int place, PqlField field)
    {
        for (var index = _pieces.FindIndex(piece => piece.To > place); index >= 0; index--)
            if (PqlFields.ByName.GetValueOrDefault(_pieces[index].Word) == field) return _pieces[index].From;
        return place;
    }

    private PqlValue? ReadALevel(PqlField field, PqlPiece piece, PqlOp op, PqlLevel? otherEnd)
    {
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        var quoted = PqlText.Plain(piece.Text.Trim());
        var view = isQuoted ? quoted : _source.View;
        var at = isQuoted ? 0 : piece.From;

        if (PqlLevelText.At(view, at, withOldNames: true) is { } level && _words.SomeMixHas(level.Level.Side) &&
            (!isQuoted || level.Place.To == view.Length))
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
            var nearest = read.Number < FirstOf(side).Number ? FirstOf(side) : LastOf(side);
            Wrong(FilterMistakeKind.LevelOutOfRange, piece.From, LastEnd, HowFarLevelsGo(side),
                Fix(piece.From, LastEnd, nearest.ToString()));
            return null;
        }

        if (PqlLevelText.SideAt(view, at, withOldNames: true) is { } whole && whole.Side.CanStandAlone() &&
            _words.SomeMixHas(whole.Side) &&
            (!isQuoted || whole.End == view.Length))
        {
            if (isQuoted) _at++;
            else SeekTo(whole.End);
            if (op.AsksForTheWhole() || (op == PqlOp.Between && otherEnd == null))
                return new PqlValue(PqlAtom.Of(new PqlLevel(whole.Side, null)))
                    { IsNeat = whole.IsNeat && (!isQuoted || piece.IsNeat) };
            var start = StartOfTheCondition(piece.From, field);
            if (otherEnd is { } first) AWholeSideEndsNoSpan(field, piece.From, start, whole.Side, first);
            else
                AWholeSideHasNoOrder(field, start, new PqlValue(PqlAtom.Of(new PqlLevel(whole.Side, null))),
                    PqlOps.Written[op]);
            return null;
        }

        var stop = isQuoted ? piece.To : EndOfThePhrase() is var phrase && phrase > piece.From ? phrase : piece.To;
        SeekTo(stop);
        ThatIsNoLevel(field, piece.From, stop, isQuoted ? piece.Text.Trim() : _source.Written(piece.From, stop), op);
        return null;
    }

    private void AWholeSideEndsNoSpan(PqlField field, int from, int start, PqlSide side, PqlLevel first)
    {
        var low = first with { Side = first.Side == PqlSide.Either ? side : first.Side };
        var letters = PqlSides.Letters(side);
        var isOnThatSide = low.Side == side;
        Wrong(FilterMistakeKind.WholeSide, from, LastEnd, PqlHelpLine.Of(PqlSays.WholeSideInASpan, letters),
            _isInAList
                ? Fix(_startOfTheSpan, LastEnd, isOnThatSide ? $"{low}-{LastOf(side)}" : $"{low}, {letters}")
                : Fix(start, LastEnd, isOnThatSide ? $"{field.Name} >= {low}" : $"{field.Name} in ({low}, {letters})"));
    }

    private void ThatIsNoLevel(PqlField field, int from, int to, string said, PqlOp op)
    {
        var start = StartOfTheCondition(from, field);
        if (PqlLevelText.IsASide(said))
        {
            var side = PqlSides.Named(said);
            var type = Written(PqlFields.Type, op == PqlOp.IsNot ? PqlOp.IsNot : PqlOp.Is,
                new PqlValue(PqlAtom.Of(PqlFields.TypeOf(side))));
            Wrong(FilterMistakeKind.NotALevel, from, to,
                PqlHelpLine.Of(PqlSays.NeedsANumber, said, new PqlLevel(side, AnExampleLevel).ToString()),
                _isInAList ? PqlFix.TakeOut(from, to) : Fix(start, to, type));
            return;
        }

        if (ALevelWithADecimal().Match(said) is { Success: true } decimals)
        {
            var asked = op.NeedsAnOrder() && op != PqlOp.Between ? op : PqlOp.AtLeast;
            var level = Fix(from, to, $"{decimals.Groups[1].Value.ToUpperInvariant()}{decimals.Groups[2].Value}");
            var scoring = Fix(start, to,
                $"{PqlFields.ScoringLevel.Name} {PqlOps.Written[asked]} {decimals.Groups[2].Value}.{decimals.Groups[3].Value[0]}");
            Wrong(FilterMistakeKind.NotALevel, from, to, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                _isInAList ? [level] : [scoring, level]);
            return;
        }

        var example = new PqlLevel(PqlSide.Single, AnExampleLevel).ToString();
        Wrong(FilterMistakeKind.NotALevel, from, to,
            PqlHelpLine.Of(PqlSays.NeedsALevel, field.Name, example), Fix(from, to, example));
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
            if (isADay)
                Wrong(FilterMistakeKind.CannotBeUsedYet, from, end, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                    Fix(StartOfTheCondition(from, field), end, AnExampleOfDays));
            else NeedsANumber(field, from, end, PqlFieldHelp.Of(field).Sample);
            return null;
        }

        if (HasAnUnclearComma(field, number, isInAList))
        {
            var last = 2;
            while (IsAttached(last + 1, PqlPieceKind.Comma) && IsAttached(last + 2, PqlPieceKind.Number)) last += 2;
            var end = Peek(last)!.To;
            var parts = Enumerable.Range(0, last / 2 + 1).Select(i => Peek(i * 2)!.Written).ToArray();
            _at += last + 1;
            Wrong(FilterMistakeKind.OneNumberOrTwo, from, end, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                OneNumberOrTwo(field, op, isInAList, from, end, parts));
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
            Wrong(FilterMistakeKind.TooManyDecimals, from, LastEnd, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                WithFewerDecimals(field, number.Written, from, LastEnd));
            return null;
        }

        if (next != null && next.From == LastEnd && PqlText.IsLetterAt(_source.View, LastEnd))
        {
            var end = Math.Max(next.To, Math.Max(EndOfThePhrase(), EndOfTheBlob(from)));
            SeekTo(end);
            NeedsANumber(field, from, end, PqlText.Number(isNegative ? -value : value));
            return null;
        }

        return new PqlValue(PqlAtom.Of(isNegative ? -value : value)) { IsNeat = isNeat };
    }

    private void NeedsANumber(PqlField field, int from, int to, string instead)
    {
        Wrong(FilterMistakeKind.NotANumber, from, to,
            PqlHelpLine.Of(PqlSays.NeedsANumber, field.Name, PqlFieldHelp.Of(field).Sample), Fix(from, to, instead));
    }

    private PqlFix[] OneNumberOrTwo(PqlField field, PqlOp op, bool isInAList, int from, int to, string[] parts)
    {
        var fixes = new List<PqlFix>();
        var isAScore = field == PqlFields.Score;
        var (isWhole, second, together) = (field.Decimals == 0, parts[1], string.Concat(parts));
        var isAThousand = isWhole && second.Length == Thousands;
        if (isAThousand && (isAScore || Parsed(together) < TooMuchForACount)) fixes.Add(Fix(from, to, together));
        if (!isWhole && second.Length <= field.Decimals) fixes.Add(Fix(from, to, $"{parts[0]}.{second}"));
        var two = $"{parts[0]}, {second}";
        if (isInAList) fixes.Insert(0, Fix(from, to, two));
        else if (op.AsksForTheWhole() && parts.Length == 2 && !(isAThousand && isAScore))
            fixes.Add(Fix(StartOfTheCondition(from, field), to,
                $"{field.Name} {PqlOps.Written[op == PqlOp.Is ? PqlOp.In : PqlOp.NotIn]} ({two})"));
        if (fixes.Count == 0)
            fixes.Add(Fix(from, to, second.Length == Thousands ? together : $"{parts[0]}.{second}"));
        return fixes.ToArray();
    }

    private PqlFix[] WithFewerDecimals(PqlField field, string written, int from, int to)
    {
        var parts = written.Split('.');
        var together = parts.Skip(1).All(part => part.Length == Thousands) ? string.Concat(parts) : null;
        var isAThousand = together != null && field.Decimals == 0 && Parsed(together) >= 1000;
        var rounded = PqlText.Number(Math.Round(Parsed(string.Join('.', parts.Take(2))), field.Decimals,
            MidpointRounding.AwayFromZero));
        return new[] { together, isAThousand ? null : rounded }.OfType<string>()
            .Select(number => Fix(from, to, number)).ToArray();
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
        Wrong(FilterMistakeKind.NotALength, piece.From, end,
            PqlHelpLine.Of(PqlSays.IsWrittenLike, PqlFields.Duration.Name, PqlFieldHelp.Of(PqlFields.Duration).Sample),
            LengthsNear(piece, _source.Written(piece.From, end)).Select(length => Fix(piece.From, end, length))
                .ToArray());
        return null;
    }

    private static IEnumerable<string> LengthsNear(PqlPiece piece, string written)
    {
        if (piece.Kind != PqlPieceKind.Number) return [PqlFieldHelp.Of(PqlFields.Duration).Sample];
        if (HalfATime().Match(PqlText.Plain(written)) is { Success: true } half)
        {
            var minutes = Math.Min(MostMinutes, Parsed(half.Groups[1].Value));
            var digit = half.Groups[2].Value;
            return (digit == "" ? [$"{minutes}:00"] : new[] { $"{minutes}:0{digit}", $"{minutes}:{digit}0" })
                .Where(length => ATime().IsMatch(length));
        }

        var number = Parsed(string.Join('.', piece.Written.Split('.').Take(2)));
        return new[]
        {
            number <= MostMinutesMeant ? PqlText.Clock(number * 60) : null,
            number >= MostMinutesMeant ? PqlText.Clock(number) : null
        }.OfType<string>();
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
        Wrong(FilterMistakeKind.TrueOrFalse, piece.From, end, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
            Answers.Select(one => Fix(piece.From, end, one)).ToArray());
        return null;
    }

    private PqlValue? ReadOneOfTheSet(PqlField field, PqlPiece piece, PqlOp op)
    {
        var values = _words.ValuesOf(field)!;
        var isQuoted = piece.Kind == PqlPieceKind.Text;
        var said = isQuoted ? piece.Text : _source.Written(piece.From, piece.To);
        if (field == PqlFields.Type && !piece.IsStillOpen && PqlText.Same(said) is "s" or "d")
        {
            _at++;
            ASideIsNoType(PqlSides.Named(PqlText.Same(said)), piece.From, piece.To, op);
            return null;
        }

        if (isQuoted)
        {
            _at++;
            if (values.Find(piece.Text) is { } known)
                return new PqlValue(_words.Called(field, known))
                {
                    IsNeat = piece.IsNeat && piece.Text.Trim() == piece.Text &&
                             (field != PqlFields.Version || values.IsExact(piece.Text))
                };
            var isNothing = Nothing.Contains(PqlText.Same(piece.Text)) || string.IsNullOrWhiteSpace(piece.Text);
            if (isNothing && !piece.IsStillOpen)
                Wrong(FilterMistakeKind.NoSuchValue, piece.From, piece.To, PqlHelpLine.Of(PqlSays.DidYouMeanThis),
                    Fix(piece.From, piece.To, "none"));
            else NoSuchValue(field, piece.Text, piece.From, piece.To, op);
            return null;
        }

        if (OneOfTheSetAt(field, values, piece.From) is { } here)
        {
            SeekTo(here.End);
            return new PqlValue(_words.Called(field, here.Value));
        }

        if (field == PqlFields.Version && piece.Kind == PqlPieceKind.Number && values.Find(said) is { } version)
        {
            _at++;
            return new PqlValue(PqlAtom.Of(version));
        }

        var end = Math.Max(piece.To, EndOfThePhrase());
        SeekTo(end);
        NoSuchValue(field, _source.Written(piece.From, end), piece.From, end, op);
        return null;
    }

    private void ASideIsNoType(PqlSide side, int from, int to, PqlOp op)
    {
        var start = StartOfTheCondition(from, PqlFields.Type);
        var fixes = new List<PqlFix>();
        if (!op.TakesAList())
        {
            fixes.Add(Fix(start, to, $"level {PqlOps.Written[op]} {PqlSides.Letters(side)}"));
        }
        else if (SidesOfTheListAround(from) is { } sides)
        {
            var all = string.Join(", ", sides.Sides.Distinct().Select(PqlSides.Letters));
            fixes.Add(Fix(start, sides.End, $"level {PqlOps.Written[op]} ({all})"));
        }

        fixes.Add(Fix(from, to, PqlText.Quote(PqlFields.TypeOf(side))));
        Wrong(FilterMistakeKind.WholeSide, from, to, PqlHelpLine.Of(PqlSays.DidYouMeanThis), fixes.ToArray());
    }

    private (IReadOnlyList<PqlSide> Sides, int End)? SidesOfTheListAround(int place)
    {
        var at = _pieces.FindIndex(piece => piece.From == place);
        var (first, last) = (at, at);
        while (first > 0 && _pieces[first - 1].Kind is PqlPieceKind.Text or PqlPieceKind.Comma or PqlPieceKind.Word &&
               _pieces[first - 1].Word != PqlOps.Written[PqlOp.In] && _pieces[first - 1].Word != PqlOps.Written[PqlOp.NotIn])
            first--;
        while (PieceAt(last) is { } piece && !Ends(piece)) last++;
        var sides = _pieces.Skip(first).Take(last - first).Where(piece => piece.Kind != PqlPieceKind.Comma)
            .Select(piece => piece.Kind == PqlPieceKind.Text ? piece.Text.Trim() : _source.Written(piece.From, piece.To))
            .ToArray();
        if (!sides.All(said => PqlLevelText.IsASide(said) && PqlSides.Named(said).IsAFolder())) return null;
        var close = PieceAt(last);
        return (sides.Select(PqlSides.Named).ToArray(),
            close?.Kind == PqlPieceKind.Close ? close.To : PieceAt(last - 1)!.To);
    }

    private void NoSuchValue(PqlField field, string said, int from, int to, PqlOp op)
    {
        var (start, isInAList) = (StartOfTheCondition(from, field), _isInAList);
        var written = _source.Written(from, to).Trim();
        _problems.Add(new PqlProblem(new FilterMistake(FilterMistakeKind.NoSuchValue, from, to), meanings =>
        {
            var near = meanings.ValuesNear(field, said);
            var others = near.Count > 0 ? [] : meanings.ConditionsNamed(said, field);
            var says = others.Count > 0
                ? PqlHelpLine.Of(PqlSays.BelongsTo, written, others[0].Field.Name)
                : PqlHelpLine.Of(PqlSays.HasNo, field.Name, written);
            var values = (near.Count > 0 ? near : meanings.ValuesClosest(field, said))
                .Select(value => Fix(from, to, PqlText.Quote(value)));
            if (isInAList)
                return new PqlProposal(says, near.Count > 0
                    ? values.ToArray()
                    : [..others.Count > 0 ? [] : values, PqlFix.TakeOut(from, to)]);
            return new PqlProposal(says, others.Count == 0
                ? values.ToArray()
                : others.Select(other => Fix(start, to, PqlWriter.Write(op.LeavesOut()
                    ? new PqlCondition(other.Field, other.Op.Opposite()!.Value, other.Values)
                    : other))).ToArray());
        }) { StopsTooEarly = from + 1 >= to });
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
            var fix = WithoutTheValue(piece.From, piece.To, field);
            _problems.Add(new PqlProblem(new FilterMistake(FilterMistakeKind.EmptyName, piece.From, piece.To),
                _ => new PqlProposal(PqlHelpLine.Of(PqlSays.TypeAPieceOfTheName), [fix]))
            {
                StopsTooEarly = piece.IsStillOpen
            });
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
            Wrong(FilterMistakeKind.DoesNotBelongHere, piece.From, piece.To,
                PqlHelpLine.Of(PqlSays.DoesNotBelongHere, _source.Written(piece.From, piece.To)),
                PqlFix.Cut(piece.From, piece.To));
            return null;
        }

        SeekTo(end);
        var words = _source.Written(piece.From, end).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return new PqlValue(PqlAtom.Of(string.Join(' ', words)));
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

    [GeneratedRegex(@"^([a-z]*)\s*([0-9]{1,2})[.,]([0-9]+)\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex ALevelWithADecimal();

    [GeneratedRegex(@"^([0-9]+):([0-9]?)", RegexOptions.CultureInvariant)]
    private static partial Regex HalfATime();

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
