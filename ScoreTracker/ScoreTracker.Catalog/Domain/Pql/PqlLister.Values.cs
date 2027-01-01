using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed partial class PqlLister
{
    private const int MostNames = 6;
    private const int MostArtists = 10;
    private const int MostRoundOnes = 5;
    private const int MostInRows = 8;

    private static readonly double[] PartsOfAll = [.1, .3, .5, .7, .9];
    private static readonly double[] PartsAbove = [.05, .2, .4, .65, .95];

    private bool _isInAList;
    private bool _goesOnBehind;
    private PqlTrace? _list;
    private IReadOnlyList<PqlValue> _own = [];
    private PqlChartSet _ifItFits = null!;
    private PqlChartSet _ifItDoesNot = null!;
    private PqlChartSet _decidedHere = null!;

    private PqlField Field => _caret.Field!;

    private PqlValue? Low => _caret.IsAtTheSecondEnd ? _caret.First : null;

    private PqlListed WhatItCouldBe()
    {
        var field = Field;
        _isInAList = _caret.At == PqlCaretAt.AList;
        var read = _context.Read(_text);
        var now = read.Traces.FirstOrDefault(trace => trace.FieldPlace?.From == _caret.Own);
        _goesOnBehind = (now is { HasFailed: false } && now.Op != _caret.Op) ||
                        (read.IsFine && read.Kept != PqlWriter.Tidy(read.Source!));
        _list = !_isInAList || _caret.Open == null
            ? null
            : _context.Read(_caret.IsCut ? _text[.._caret.Caret] : _text).Traces
                .FirstOrDefault(trace => trace.ListPlace?.From == _caret.Open);
        _own = _list == null
            ? []
            : _list.Values.Where(value => _caret.Typed.Length == 0 || _caret.IsWhole || !IsUnderTheCaret(value)).ToArray();

        var to = Math.Max(now?.Place.To ?? 0, _caret.To);
        PqlChartSet As(string condition) => _context.FindTheFinishedPart(PqlWriter.Tidy(
            new PqlSource($"{_text[.._caret.Own]}{condition} {_text[to..]}", _context.Words)));
        _ifItFits = As("level like '%'");
        _ifItDoesNot = As("level notlike '%'");
        _decidedHere = _ifItFits.Without(_ifItDoesNot);
        if (_decidedHere.Count == 0) _decidedHere = _context.All;

        if (_caret.Op.AsksForAPiece()) return field.HoldsNames ? Names() : WhetherItsKnown();
        return field.Kind switch
        {
            PqlKind.Level => Levels(),
            PqlKind.YesNo => YesOrNo(),
            PqlKind.Text => Names(),
            PqlKind.Number or PqlKind.Length => Numbers(),
            _ => Values()
        };
    }

    private bool TakesNone => _context.LackingOf(Field) > 0 && Field.Kind is not (PqlKind.YesNo or PqlKind.Level) &&
                              _caret.Op.AsksForTheWhole() && !_caret.IsAtTheFirstEnd && Low == null;

    private bool IsUnderTheCaret(PqlValue value)
    {
        return value.Place.To > value.Place.From && value.Place.From < _caret.To && value.Place.To > _caret.From;
    }

    private bool IsThisWholeWord(PqlValue value)
    {
        return _caret is { Typed.Length: > 0, IsWhole: true } && IsUnderTheCaret(value);
    }

    private PqlListed ListedValues(PqlShape shape, IEnumerable<PqlHelpGroup> groups, PqlHelpLine? hint = null)
    {
        return Listed(shape, groups, PqlOffering.TheField(Field), hint,
            _isInAList && _own.Count > 0 ? WhatClosesTheList() : null);
    }

    private (PqlTake Take, IReadOnlyList<PqlValue> Values) WithTheList(IReadOnlyList<PqlValue> values)
    {
        if (Field.Kind == PqlKind.Level) values = PqlOffering.Together(values);
        var open = _caret.Open!.Value;
        var end = _list?.ListPlace?.To ?? 0;
        var isShut = end - 1 > open && _text[end - 1] == ')';
        if (!isShut) end = Math.Max(_caret.To, end);
        var tail = _text[end..];
        var goesOn = !string.IsNullOrWhiteSpace(tail);
        var mayBecomeAnother = values.LastOrDefault() is
        {
            IsASpan: false, IsNone: false, First.Level: { Number: null or < 3 }
        };
        var written = string.Join(", ", values.Select(value => PqlWriter.Write(Field, value)));
        var head = $"{_text[..open]}({written}{(mayBecomeAnother ? " " : "")}";
        var gap = !isShut && goesOn && !char.IsWhiteSpace(tail[0]) ? " " : "";
        return (new PqlTake($"{head}{(isShut || goesOn ? ")" : "")}{gap}{tail}", head.Length), values);
    }

    private IReadOnlyList<PqlHelpOffer> WhatClosesTheList()
    {
        var (text, caret) = WithTheList(_own).Take;
        var close = text.IndexOf(')', caret);
        if (close >= 0 && string.IsNullOrWhiteSpace(text[caret..close]))
            return PqlOffering.Joiners(text, close + 1, close + 1);
        var head = text[..caret].TrimEnd();
        return PqlOffering.Joiners($"{head}){text[caret..]}", head.Length + 1, head.Length + 1);
    }

    private void AddValue(PqlValue value, Func<PqlHelpOffer, PqlHelpOffer>? with = null, string? typed = null,
        bool startsRight = false, bool isTicked = false)
    {
        var main = PqlWriter.Write(Field, value);
        PqlTake take;
        IReadOnlyList<PqlValue>? values = null;
        var isOn = false;
        if (_isInAList && _list != null)
        {
            isOn = PqlOffering.Holds(Field, _own.Where(own => !(own.IsAWholeSide && IsThisWholeWord(own)) ||
                                                              PqlWriter.Write(Field, own) == main).ToArray(), value);
            (take, values) = WithTheList(AfterAPress(value, main, isOn));
        }
        else if (_isInAList)
        {
            take = PqlPhrases.OpenABracket(_text, _caret.From, _caret.To, $"({main}");
            values = [value];
        }
        else if (_caret.IsAtTheFirstEnd)
        {
            var dash = _text[_caret.To..].TrimStart().StartsWith('-') ? "" : "-";
            take = PqlPhrases.Put(_text, _caret.From, _caret.To, main + dash, withASpace: false);
        }
        else
        {
            take = PqlPhrases.Put(_text, _caret.From, _caret.To, main);
            values = [Low == null ? value : new PqlValue(Low.First, value.First)];
            isOn = _caret.IsWhole && PqlOffering.Flat(main) == PqlOffering.Flat(_caret.Typed.Trim());
        }

        var offer = new PqlHelpOffer($"value:{main}", PqlOfferKind.Value, main)
        {
            IsTicked = _isInAList ? isOn : isOn || isTicked ? true : null
        };
        if (values != null)
            offer = offer.Counted(values.Count > 0 && values.All(each => each.AsTyped == null) && !_goesOnBehind
                ? _context.Find(new PqlCondition(Field, _caret.Op, values)).CountBetween(_ifItFits, _ifItDoesNot)
                : CountOf(take.Text));
        Add(with?.Invoke(offer) ?? offer, take, values is { Count: > 0 } ? PqlThen.IsDone : PqlThen.GoesOn, typed,
            startsRight: startsRight);
    }

    private IReadOnlyList<PqlValue> AfterAPress(PqlValue value, string main, bool isOn)
    {
        var typed = PqlOffering.Flat(_caret.Typed.Trim());
        var held = _own.Where(own =>
                isOn || !(IsThisWholeWord(own) && PqlOffering.Flat(main).StartsWith(typed, StringComparison.Ordinal)))
            .ToArray();
        if (isOn)
            return Field.Kind == PqlKind.Level
                ? PqlOffering.TakeOut(_context.Mixes, Field, held, value.First.Level!.Value)
                : held.Where(own => PqlWriter.Write(Field, own) != main).ToArray();
        var place = _caret.Typed.Length > 0 && held.Length < _list!.Values.Count
            ? held.Count(own => own.Place.To <= _caret.From)
            : held.Length;
        return [..held[..place], value, ..held[place..]];
    }

    private void StartTheSpanAnew(PqlValue value, Func<PqlHelpOffer, PqlHelpOffer> with, string? typed = null)
    {
        var main = PqlWriter.Write(Field, value);
        Add(with(new PqlHelpOffer($"value:{main}", PqlOfferKind.Value, main) { LeadsNowhere = true }),
            PqlPhrases.Put(_text, Low!.Place.From, _caret.To, $"{main}-", withASpace: false), typed: typed);
    }

    private PqlHelpLine? WhichEndIsNext()
    {
        if (Low != null) return PqlHelpLine.Of(PqlSays.FromTo, PqlWriter.Write(Field, Low));
        return _caret.IsAtTheFirstEnd ? PqlHelpLine.Of(PqlSays.From) : null;
    }

    private PqlListed Levels()
    {
        var typed = string.Concat(_caret.Typed.Where(letter => !char.IsWhiteSpace(letter)));
        void AddAWholeSide(PqlLevel side)
        {
            var look = PqlOffering.ALevel(side);
            AddValue(new PqlValue(PqlAtom.Of(side)),
                offer => look with
                {
                    Count = offer.Count, LeadsNowhere = offer.LeadsNowhere, IsTicked = offer.IsTicked
                }, typed);
        }

        foreach (var side in PqlOffering.WholeSides(_context.Mixes, Field))
        {
            if (_caret.Op.AsksForTheWhole())
            {
                AddAWholeSide(side);
                continue;
            }

            var look = PqlOffering.ALevel(side);

            Add(look with { LeadsNowhere = true },
                PqlPhrases.Put(_text, _caret.SignPlace.From, _caret.To, $"{PqlOps.Written[PqlOp.Is]} {side}"),
                PqlThen.IsDone, typed);
        }

        foreach (var level in PqlOffering.EachLevel(_context.Mixes, Field))
        {
            var look = PqlOffering.ALevel(level);
            var value = new PqlValue(PqlAtom.Of(level));
            if (Low?.First.Level is { } low && !(low.Side == level.Side && level.Number >= low.Number))
                StartTheSpanAnew(value, offer => look with { LeadsNowhere = offer.LeadsNowhere }, typed);
            else
                AddValue(value,
                    offer => look with
                    {
                        Count = offer.Count, LeadsNowhere = offer.LeadsNowhere, IsTicked = offer.IsTicked
                    }, typed, isTicked: Low?.First.Level == level);
        }

        if (_caret.Op.AsksForTheWhole())
            foreach (var name in PqlOffering.OldNames(_context, Field)) AddAWholeSide(name);

        var rows = Group().Offers;
        var letters = PqlOffering.Flat(typed);
        var isShortOfTheEnd = Low != null && _caret.IsWhole && rows.Any(row =>
            row.LeadsNowhere && PqlOffering.Flat(row.Main) == letters);
        var lit = typed.Length == 0 || (_caret.IsWhole && !isShortOfTheEnd)
            ? null
            : rows.FirstOrDefault(row => _enterCanTake.Contains(row.Id) && !row.LeadsNowhere && row.IsTicked != true)?.Id;
        return Lit(ListedValues(PqlShape.Levels, PqlOffering.BySide(rows),
            WhichEndIsNext() ?? (_isInAList ? PqlHelpLine.Of(PqlSays.PressAsManyAsYouLike) : null)), lit);
    }

    private PqlListed WhetherItsKnown()
    {
        AddValue(PqlValue.Anything, offer => offer with
        {
            Says = PqlHelpLine.Of(_caret.Op == PqlOp.Like ? PqlSays.Known : PqlSays.NotKnown)
        }, typed: "");
        return Lit(ListedValues(PqlShape.Rows, [Group()]), _isFinger || _caret.IsWhole ? null : "value:'%'");
    }

    private PqlListed YesOrNo()
    {
        var typed = PqlText.Same(_caret.Typed);
        foreach (var answer in new[] { PqlFields.Yes, PqlFields.No })
            if (typed.Length == 0 || _caret.IsWhole || answer.StartsWith(typed, StringComparison.Ordinal))
                AddValue(new PqlValue(PqlAtom.Of(answer)), offer => offer with
                {
                    Says = PqlOffering.TheAnswer(Field, (_caret.Op == PqlOp.Is) == (answer == PqlFields.Yes))
                });
        var listed = ListedValues(PqlShape.Rows, [Group()]);
        return typed.Length > 0 ? listed : Lit(listed, _isFinger ? null : $"value:{PqlFields.Yes}");
    }

    private PqlListed Values()
    {
        var typed = PqlText.Same(PqlOffering.BetweenItsQuotes(_caret.Typed));
        var letters = PqlText.Squeeze(typed);
        var isAScale = Field.Kind == PqlKind.Scale;
        var all = _context.Mixes.Listed(Field);
        var column = _context.Column(Field);
        int Common(string value) => column.ChartsCalled(PqlText.Same(value)).Count(_decidedHere.Holds);
        foreach (var name in (isAScale ? all.Reverse() : all.OrderByDescending(Common)).Where(name =>
                     Fits(name, typed, letters)))
        {
            var value = _context.ValueOf(Field, name);
            var says = PqlOffering.ValueMeans(_context, Field, value);
            if (Low != null && RankOf(name) < RankOf(Low.First.Name!))
                StartTheSpanAnew(value, offer => offer with { Says = says }, typed);
            else
                AddValue(value, offer => offer with { Says = says }, typed, startsRight: typed.Length > 0,
                    isTicked: Low?.First.Name == name);
        }

        var rows = InTheirPlaces(Group().Offers, isAScale);
        AddNone(typed);
        var isLong = all.Count > MostInRows;
        var hint = WhichEndIsNext() ?? (typed.Length > 0 ? null
            : isLong ? PqlHelpLine.Of(PqlSays.TypeToMakeThisShorter)
            : _isInAList ? PqlHelpLine.Of(PqlSays.PressAsManyAsYouLike) : null);
        var listed = ListedValues(isLong ? PqlShape.Chips : PqlShape.Rows,
            [new PqlHelpGroup(null, [..rows, ..Group().Offers])], hint);
        if (!string.IsNullOrWhiteSpace(_caret.Typed)) return listed;
        return Lit(listed, _isFinger || (_isInAList && _own.Count > 0) ? null : rows.FirstOrDefault()?.Id);
    }

    private int RankOf(string name)
    {
        return _context.Words.ValuesOf(Field)!.RankOf(name);
    }

    private bool Fits(string name, string typed, string letters)
    {
        if (typed.Length == 0 || (_caret.IsWhole && _isInAList)) return true;
        var value = _context.ValueOf(Field, name);
        return new[] { name, value.First.Spelled ?? name }.Select(PqlText.Same).Any(said =>
                   said.StartsWith(typed, StringComparison.Ordinal) ||
                   said.Split(' ', '-').Any(word => word.StartsWith(typed, StringComparison.Ordinal)) ||
                   (letters.Length > 0 && PqlText.Squeeze(said).StartsWith(letters, StringComparison.Ordinal)) ||
                   (typed.Length > 2 && said.Contains(typed, StringComparison.Ordinal))) ||
               PqlValues.SpellingsOf(name).Any(said => PqlText.Same(said).StartsWith(typed, StringComparison.Ordinal));
    }

    private IReadOnlyList<PqlHelpOffer> InTheirPlaces(IReadOnlyList<PqlHelpOffer> rows, bool isAScale)
    {
        var places = _question.Open.Select((id, place) => (id, place)).DistinctBy(each => each.id)
            .ToDictionary(each => each.id, each => each.place);
        if (rows.Any(row => places.ContainsKey(row.Id)))
            return rows.OrderBy(row => places.GetValueOrDefault(row.Id, int.MaxValue)).ToArray();
        return isAScale ? rows : rows.OrderBy(row => row.Count == 0).ToArray();
    }

    private void AddNone(string typed)
    {
        if (!TakesNone || !"none".StartsWith(typed, StringComparison.Ordinal)) return;
        AddValue(PqlValue.Unknown,
            offer => offer with { Says = PqlOffering.ValueMeans(_context, Field, PqlValue.Unknown) }, typed);
    }

    private PqlListed Names()
    {
        var piece = PqlOffering.WithoutQuotes(_caret.Typed);
        var typed = PqlText.Same(piece);
        var names = _context.Words.NamesOf(Field);
        var isAboutArtists = Field == PqlFields.Artist || Field == PqlFields.StepArtist;
        var isAPattern = _caret.Op is PqlOp.Like or PqlOp.NotLike;
        var asksForAPiece = _caret.Op.AsksForAPiece();
        var column = _context.Column(Field);
        int Left(PqlName name) => column.ChartsCalled(name.Folded).Count(_decidedHere.Holds);
        if (typed.Length == 0)
        {
            if (isAboutArtists && !isAPattern)
                foreach (var name in names!.All.Select(name => (Name: name, Charts: Left(name)))
                             .Where(each => each.Charts > 0).OrderByDescending(each => each.Charts).Take(MostArtists))
                    AddValue(new PqlValue(PqlAtom.Of(name.Name.Written)));
            return Lit(ListedValues(PqlShape.Rows, [Group()], isAPattern ? PqlHelpLine.Of(PqlSays.LettersOfAPattern)
                : Field == PqlFields.Song ? PqlHelpLine.Of(PqlSays.TypeAPieceOfTheSong)
                : isAboutArtists ? PqlHelpLine.Of(PqlSays.TypeAPieceOfTheArtist) : null), null);
        }

        if (asksForAPiece)
            AddValue(new PqlValue(PqlAtom.Of(isAPattern && !piece.Contains('%') && !piece.Contains('_')
                ? $"%{piece}%"
                : piece)), typed: piece);
        else if (!_isInAList)
        {
            var sign = _caret.Op.LeavesOut() ? PqlOp.NotContains : PqlOp.Contains;
            var filter = $"{PqlOps.Written[sign]} {PqlText.Quote(piece)}";
            var take = PqlPhrases.Put(_text, _caret.SignPlace.From, _caret.To, filter);
            Add(new PqlHelpOffer($"is:{filter}", PqlOfferKind.Condition, filter).Counted(CountOf(take.Text)), take,
                PqlThen.IsDone, piece);
        }

        var hits = names == null || isAPattern
            ? []
            : names.All.Where(name => name.Folded.Contains(typed, StringComparison.Ordinal) &&
                                      !(asksForAPiece && name.Folded == typed))
                .Select(name => (Name: name, Near: HowNear(name.Folded, typed), Charts: Left(name)))
                .OrderBy(each => each.Near).ThenByDescending(each => each.Charts).Take(MostNames).ToArray();
        foreach (var (name, _, _) in hits)
            AddValue(new PqlValue(PqlAtom.Of(name.Written)), offer => Field != PqlFields.Song
                ? offer
                : offer with { Song = PqlOffering.JacketOf(_context, column.ChartsCalled(name.Folded)) }, piece);

        var isNobody = names != null && hits.Length == 0 && !names.Knows(typed);
        return ListedValues(PqlShape.Rows, [Group()], isAPattern ? PqlHelpLine.Of(PqlSays.LettersOfAPattern)
            : !isNobody ? null
            : isAboutArtists ? PqlHelpLine.Of(PqlSays.NoArtistHas, piece)
            : PqlHelpLine.Of(PqlSays.NothingHere, piece));
    }

    private static int HowNear(string name, string typed)
    {
        if (name == typed) return 0;
        if (name.StartsWith(typed, StringComparison.Ordinal)) return 1;
        return name.Split(' ', '(', '~', '-').Any(word => word.StartsWith(typed, StringComparison.Ordinal)) ? 2 : 3;
    }

    private PqlListed Numbers()
    {
        var isALength = Field.Kind == PqlKind.Length;
        var typed = PqlOffering.BetweenItsQuotes(_caret.Typed);
        var read = typed.Length == 0 ? null : _context.Read($"{Field.Name} = {typed}");
        var number = read is { IsFine: true, Tree: PqlCondition { Op: PqlOp.Is, Values: [{ IsNone: false } only] } } &&
                     typed.All(letter => char.IsAsciiDigit(letter) || letter is '.' or ':')
            ? only.First.Number
            : (decimal?)null;
        var above = Low?.First.Number;
        foreach (var value in _own.Where(value => value.AsTyped == null))
            if (value.IsASpan) AddASpanToTakeOut(value);
            else if (value.IsNone || value.First.Number != number) AddValue(value);
        if (number is { } said && (above == null || said >= above)) AddValue(new PqlValue(PqlAtom.Of(said)));

        var part = _isInAList && _caret.IsWhole ? "" : typed;
        foreach (var round in RoundOnes(above))
        {
            var value = new PqlValue(PqlAtom.Of(round));
            if (PqlWriter.Write(Field, value).StartsWith(part, StringComparison.Ordinal)) AddValue(value);
        }

        var some = Group();
        AddNone(part.ToLowerInvariant());
        var listed = ListedValues(PqlShape.Rows, [some, Group()], WhichEndIsNext() ?? PqlOffering.Reach(_context, Field));
        var isANumber = isALength ? number != null : typed.Length > 0 && typed.All(letter => char.IsAsciiDigit(letter) || letter == '.');
        return isANumber ? Lit(listed, null) : listed;
    }

    private void AddASpanToTakeOut(PqlValue span)
    {
        var (take, rest) = WithTheList(_own.Where(own => own != span).ToArray());
        var main = PqlWriter.Write(Field, span);
        var charts = rest.Count > 0 && rest.All(each => each.AsTyped == null)
            ? _context.Find(new PqlCondition(Field, _caret.Op, rest)).CountBetween(_ifItFits, _ifItDoesNot)
            : CountOf(take.Text);
        Add(new PqlHelpOffer($"value:{main}", PqlOfferKind.Value, main) { IsTicked = true }.Counted(charts), take);
    }

    private IEnumerable<decimal> RoundOnes(decimal? above)
    {
        var help = PqlFieldHelp.Of(Field);
        if (help.RoundOnes != null) return help.RoundOnes.Where(number => above == null || number > above);

        var column = _context.Column(Field);
        var fromBelow = _caret.Op is PqlOp.Below or PqlOp.AtMost or PqlOp.IsNot;
        var numbers = Enumerable.Range(0, column.Size)
            .Where(chart => _decidedHere.Holds(chart) && column.Known.Holds(chart))
            .Select(chart => (decimal)(fromBelow ? column.Low(chart) : column.High(chart)))
            .Where(number => above == null || number > above).Order().ToArray();
        if (numbers.Length == 0) return [];

        decimal Rounded(double part) => Math.Floor(
            numbers[Math.Min(numbers.Length - 1, (int)(part * numbers.Length))] / help.Step + 0.5m) * help.Step;
        bool IsOne(decimal number) => number > 0 && (above == null || number > above);
        var round = (above == null ? PartsOfAll : PartsAbove).Select(Rounded).Where(IsOne).Distinct().ToList();
        var middle = Rounded(0.5);
        for (var i = 1; round.Count < MostRoundOnes && i < 9; i++)
            foreach (var number in new[] { middle + i * help.Step, middle - i * help.Step })
                if (round.Count < MostRoundOnes && IsOne(number) && number <= numbers[^1] && number >= numbers[0] &&
                    !round.Contains(number)) round.Add(number);
        return round.Order();
    }
}
