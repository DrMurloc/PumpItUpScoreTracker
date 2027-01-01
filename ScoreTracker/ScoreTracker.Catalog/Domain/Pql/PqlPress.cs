using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;

namespace ScoreTracker.Catalog.Domain.Pql;

internal enum PqlPart
{
    Field,
    Sign,
    Value,
    First,
    Last,
    List,
    Joiner,
    Brackets,
    Not
}

internal sealed class PqlPress
{
    private const int MostNames = 7;
    private const int MostInRows = 8;
    private const int StepsAround = 3;
    private const double Elsewhere = 9;

    private readonly PqlContext _context;
    private readonly HashSet<string> _ids = [];
    private readonly bool _isFinger;
    private readonly bool _isWrittenShort;
    private readonly PqlReading _read;
    private readonly List<PqlHelpOffer> _rows = [];
    private readonly Spot _spot;
    private readonly string _text;
    private readonly PqlChartSet _ifItFits;
    private readonly PqlChartSet _ifItDoesNot;

    private readonly record struct Spot(PqlPart Part, PqlPlace Place, PqlNode Node, PqlJoin? Join = null);

    private PqlPress(PqlContext context, string text, PqlReading read, Spot spot, bool isFinger)
    {
        _context = context;
        _text = text;
        _read = read;
        _spot = spot;
        _isFinger = isFinger;
        _isWrittenShort = !read.IsFine || read.Kept != PqlWriter.Tidy(read.Source!);
        var tree = PqlTree.WithoutTheUnread(read.Tree);
        var none = context.All.Without(context.All);
        _ifItFits = context.Find(tree, condition => condition == spot.Node ? context.All : context.Find(condition));
        _ifItDoesNot = context.Find(tree, condition => condition == spot.Node ? none : context.Find(condition));
    }

    private PqlCondition Condition => (PqlCondition)_spot.Node;

    private PqlField Field => Condition.Field;

    public static PqlListed? On(PqlContext context, string text, PqlPlace pressed, GetPqlHelpQuery question)
    {
        var read = context.Read(text);
        var isAWord = pressed.From < pressed.To;
        double Away(PqlPlace place)
        {
            if (isAWord)
                return place.From < pressed.To && pressed.From < place.To
                    ? (place.To - place.From) / 10_000.0
                    : Elsewhere + Math.Max(place.From - pressed.To, pressed.From - place.To);
            var at = pressed.From;
            if (place.From < at && at <= place.To) return 0;
            return place.From == at ? 0.5 : 1 + Math.Max(place.From - at, at - place.To);
        }

        var spots = SpotsOf(read.Tree).Select(spot => (Spot: spot, Away: Away(spot.Place))).OrderBy(spot => spot.Away)
            .ToArray();
        if (spots.Length == 0 || spots[0].Away >= Elsewhere ||
            (spots[0].Away > 1 && read.Mistakes.Any(mistake =>
                mistake.From <= pressed.From && pressed.From <= mistake.To))) return null;
        return new PqlListed(new PqlPress(context, text, read, spots[0].Spot, question.IsFinger).List());
    }

    private static IEnumerable<Spot> SpotsOf(PqlNode? node)
    {
        switch (node)
        {
            case PqlCondition condition:
                return SpotsOf(condition);
            case PqlNot not:
                return SpotsOf(not.Of).Prepend(new Spot(PqlPart.Not, not.WordPlace, not));
            case PqlGroup { IsRewritten: false } group:
                var brackets = !group.HasItsBrackets
                    ? []
                    : new[]
                    {
                        new Spot(PqlPart.Brackets, new PqlPlace(group.Place.From, group.Place.From + 1), group),
                        new Spot(PqlPart.Brackets, new PqlPlace(group.Place.To - 1, group.Place.To), group)
                    };
                return group.Joins.Where(join => !join.IsMissing)
                    .Select(join => new Spot(PqlPart.Joiner, join.Place, group, join)).Concat(brackets)
                    .Concat(group.Items.SelectMany(SpotsOf));
            default:
                return [];
        }
    }

    private static IEnumerable<Spot> SpotsOf(PqlCondition condition)
    {
        var first = condition.Values[0];
        var part = condition.Op.TakesAList() ? PqlPart.List : first.IsASpan ? PqlPart.First : PqlPart.Value;
        if (condition.Trace is not { FieldPlace: { } field, SignPlace: { } sign } trace)
            return [new Spot(part, condition.Place, condition)];
        var spots = new List<Spot> { new(PqlPart.Field, field, condition), new(PqlPart.Sign, sign, condition) };
        if (part == PqlPart.First && first.Ends is { } ends)
        {
            var isTurned = ends.Last.From < ends.First.From;
            var (one, other) = isTurned ? (ends.Last, ends.First) : (ends.First, ends.Last);
            spots.Add(new Spot(isTurned ? PqlPart.Last : PqlPart.First, one, condition));
            spots.Add(new Spot(isTurned ? PqlPart.First : PqlPart.Last, new PqlPlace(one.To, other.To), condition));
        }
        else
        {
            var place = trace.ListPlace ?? new PqlPlace(sign.To, condition.Place.To);
            spots.Add(new Spot(part, place.To > place.From ? place : condition.Place, condition));
        }

        return spots;
    }

    private void Add(string id, PqlOfferKind kind, string main, PqlTake take, Func<PqlHelpOffer, PqlHelpOffer>? with = null,
        PqlThen then = PqlThen.IsDone, PqlCondition? instead = null)
    {
        if (_isWrittenShort) instead = null;
        if (_ids.Contains(id) ||
            (instead == null && _context.Read(take.Text).Problems.Count > _read.Problems.Count)) return;
        _ids.Add(id);
        var offer = new PqlHelpOffer(id, kind, main).Counted(instead == null
            ? _context.FindTheFinishedPart(take.Text).Count
            : _context.Find(instead).CountBetween(_ifItFits, _ifItDoesNot));
        _rows.Add((with?.Invoke(offer) ?? offer).Taking(take, then));
    }

    private PqlHelpOffers Offers(PqlShape shape, PqlHelpLine? head, IReadOnlyList<PqlHelpGroup>? groups = null)
    {
        groups ??= _rows.Count == 0 ? [] : [new PqlHelpGroup(null, _rows)];
        return new PqlHelpOffers(shape, groups) { Head = head };
    }

    private PqlHelpMend Without(PqlPlace place)
    {
        return _context.Mend(PqlMendWords.Without, _text[place.From..place.To],
            PqlPhrases.Drop(_read.Source!, place)) is var mend && mend.Count == null
            ? mend with { Count = _context.FindTheFinishedPart(mend.Text).Count }
            : mend;
    }

    private PqlHelpOffers List()
    {
        return _spot.Part switch
        {
            PqlPart.Joiner => AndOrOr(),
            PqlPart.Brackets or PqlPart.Not => WhatHoldsSeveral(),
            _ => InACondition()
        };
    }

    private PqlHelpOffers AndOrOr()
    {
        foreach (var (joiner, says) in new[] { (PqlJoin.And, PqlSays.BothHaveToFit), (PqlJoin.Or, PqlSays.OneIsEnough) })
            Add($"join:{joiner}", PqlOfferKind.Joiner, joiner,
                new PqlTake(_text[.._spot.Place.From] + joiner + _text[_spot.Place.To..], _spot.Place.From + joiner.Length),
                offer => offer with
                {
                    Says = PqlHelpLine.Of(says), IsTicked = _spot.Join!.Written == joiner ? true : null
                });
        return Offers(PqlShape.Rows, null);
    }

    private PqlHelpOffers WhatHoldsSeveral()
    {
        var place = _spot.Node.Place;
        var isANot = _spot.Part == PqlPart.Not;
        var name = isANot ? "not" : "( )";
        Add("same", PqlOfferKind.Joiner, name, new PqlTake(_text, _spot.Place.To), offer => offer with
        {
            IsTicked = true,
            Says = PqlHelpLine.Of(isANot ? PqlSays.AllButWhatComesNext : PqlSays.TheseBelongTogether)
        });
        if (_spot.Node is PqlNot not)
        {
            var bare = PqlTree.Bare(not.Of);
            var turned = bare is PqlCondition condition &&
                         (condition.Field.Kind == PqlKind.YesNo || condition.Op.Opposite() != null)
                ? PqlWriter.Write(PqlMeanings.TurnedRound(condition))
                : null;
            if (turned != null)
                Add("turned", PqlOfferKind.Condition, turned,
                    new PqlTake(_text[..place.From] + turned + _text[place.To..], place.From + turned.Length),
                    offer => offer with { Says = PqlHelpLine.Of(PqlSays.SaysTheSame) });
            Add("without", PqlOfferKind.Condition, PqlWriter.Write(bare),
                new PqlTake(_text[..not.WordPlace.From] + _text[not.Of.Place.From..], place.From),
                offer => offer with { Says = PqlHelpLine.Of(PqlSays.Without, name) });
        }
        else
        {
            var inside = _text[(place.From + 1)..(place.To - 1)];
            Add("without", PqlOfferKind.Condition, inside.Trim(),
                new PqlTake(_text[..place.From] + inside + _text[place.To..], place.From),
                offer => offer with { Says = PqlHelpLine.Of(PqlSays.Without, name) });
        }

        return Offers(PqlShape.Rows, PqlHelpLine.Of(PqlSays.ThePiece, name)) with
        {
            Parts = [At(place)], Part = At(place), Without = Without(place)
        };
    }

    private static PqlHelpPlace At(PqlPlace place)
    {
        return new PqlHelpPlace(place.From, place.To);
    }

    private PqlHelpOffers InACondition()
    {
        var parts = Condition.Trace is { FieldPlace: not null, SignPlace: not null }
            ? SpotsOf(Condition).Select(spot => (spot.Part, At(Trimmed(spot.Place)))).ToArray()
            : [(_spot.Part, At(Condition.Place))];
        var offers = _spot.Part switch
        {
            _ when !_context.Words.Offers(Field) => Offers(PqlShape.Rows, PqlOffering.TheField(Field)),
            PqlPart.Field => Fields(),
            PqlPart.Sign => Signs(),
            _ => Values()
        };
        return offers with
        {
            Parts = parts.Select(part => part.Item2).ToArray(),
            Part = parts.First(part => part.Item1 == _spot.Part).Item2, Without = Without(Condition.Place)
        };
    }

    private PqlPlace Trimmed(PqlPlace place)
    {
        var from = place.From;
        while (from < place.To && (char.IsWhiteSpace(_text[from]) || (from > 0 && _text[from] == '-'))) from++;
        return place with { From = from };
    }

    private (PqlTake Take, PqlCondition Instead) With(PqlCondition condition, PqlPart part)
    {
        var written = PqlWriter.Write(condition);
        var sign = condition.Field.Name.Length + 1 + PqlOps.Written[condition.Op].Length;
        var first = condition.Values[0];
        var end = part switch
        {
            PqlPart.Field => condition.Field.Name.Length,
            PqlPart.Sign => sign,
            PqlPart.List => written.Length - 1,
            PqlPart.First when first.IsASpan =>
                sign + 1 + PqlWriter.Write(condition.Field, first with { Last = null }).Length,
            _ => written.Length
        };
        var place = Condition.Place;
        return (new PqlTake(_text[..place.From] + written + _text[place.To..], place.From + end), condition);
    }

    private PqlHelpOffers Fields()
    {
        foreach (var field in _context.Fields.Where(field => field.Takes(Condition.Op)))
        {
            var values = Condition.Values.Select(value => On(field, value)).ToArray();
            if (values.Any(value => value == null)) continue;
            var (take, _) = With(new PqlCondition(field, Condition.Op, values!), PqlPart.Field);
            var look = PqlOffering.AField(_context, field);
            Add(look.Id, PqlOfferKind.Field, field.Name, take, offer => offer with
            {
                Field = look.Field, Sample = look.Sample, IsTicked = field == Field ? true : null
            });
        }

        return Offers(PqlShape.Rows, PqlOffering.TheField(Field));
    }

    private PqlValue? On(PqlField other, PqlValue value)
    {
        if (other == Field) return value;
        if (value.IsNone) return _context.LackingOf(other) > 0 && other.Kind != PqlKind.YesNo ? value : null;
        if (value.Last is { } last)
            return On(other, value with { Last = null }) is { } from && On(other, new PqlValue(last)) is { } to
                ? new PqlValue(from.First, to.First)
                : null;
        if (Condition.Op.AsksForAPiece())
            return value.First.Name == "%" || other.Kind == Field.Kind ? value : null;
        if (value.First.Level is { } level)
        {
            if (other.Kind == PqlKind.Level) return value;
            if (level.IsWholeSide)
                return other == PqlFields.Type && level.Side.OldName() == null ? new PqlValue(PqlAtom.Of(PqlFields.TypeOf(level.Side))) : null;
            return other.Kind == PqlKind.Number && level.Side == PqlSide.Either
                ? new PqlValue(PqlAtom.Of(level.Number!.Value))
                : null;
        }

        if (other.Kind == PqlKind.Level) return AsALevel(value.First);
        if (_context.Words.ValuesOf(other) != null)
            return value.First.Name is { } name && _context.Mixes.Listed(other).Contains(name)
                ? _context.ValueOf(other, name)
                : null;
        if (other.Kind != Field.Kind) return null;
        return other.Kind != PqlKind.Number || Math.Round(value.First.Number, other.Decimals) == value.First.Number
            ? value
            : null;
    }

    private PqlValue? AsALevel(PqlAtom atom)
    {
        if (Field == PqlFields.Type)
            return new[] { PqlSide.Single, PqlSide.Double, PqlSide.CoOp }
                .Where(side => PqlFields.TypeOf(side) == atom.Name)
                .Select(side => new PqlValue(PqlAtom.Of(new PqlLevel(side, null)))).FirstOrDefault();
        return Field.Kind == PqlKind.Number && atom.Number is >= PqlLevel.Lowest and <= PqlLevel.Highest &&
               atom.Number == Math.Floor(atom.Number)
            ? new PqlValue(PqlAtom.Of(new PqlLevel(PqlSide.Either, (int)atom.Number)))
            : null;
    }

    private PqlHelpOffers Signs()
    {
        var signs = PqlOffering.SignsOf(Field);
        foreach (var op in signs.Contains(Condition.Op) ? signs : signs.Append(Condition.Op))
        {
            var values = op == Condition.Op ? Condition.Values : As(op);
            if (values == null || values[0].First.Name == "") continue;
            var asksForTheOtherEnd = op == PqlOp.Between && op != Condition.Op && !Condition.Values[0].IsASpan &&
                                     !Condition.Op.TakesAList();
            var asksForMore = op.TakesAList() && !Condition.Op.TakesAList();
            var (take, _) = With(new PqlCondition(Field, op, values),
                asksForTheOtherEnd ? PqlPart.Last : op.TakesAList() ? PqlPart.List : PqlPart.Sign);
            var written = PqlOps.Written[op];
            Add($"sign:{written}", PqlOfferKind.Sign, written, take, offer => offer with
            {
                Says = PqlOffering.SignMeans(Field, op), Place = PqlOffering.PlaceOf(Field, op),
                IsTicked = op == Condition.Op ? true : null
            }, asksForTheOtherEnd || asksForMore ? PqlThen.Stays : PqlThen.IsDone);
        }

        return Offers(PqlShape.Signs, PqlOffering.TheField(Field));
    }

    private IReadOnlyList<PqlValue>? As(PqlOp op)
    {
        var values = Condition.Values;
        var first = values[0];
        var last = values.LastOrDefault(value => !value.IsNone) ?? first;
        var low = first with { Last = null };
        var high = last.Last is { } end ? new PqlValue(end) : last;
        var wasAPiece = Condition.Op.AsksForAPiece();
        PqlValue Bare(PqlValue value) => wasAPiece
            ? new PqlValue(PqlAtom.Of(value.First.Name!.Replace("%", "")))
            : value;

        if (wasAPiece && first.First.Name == "%") return op is PqlOp.Like or PqlOp.NotLike ? [first] : null;
        if (wasAPiece && !op.AsksForAPiece() && _context.Words.ValuesOf(Field) is { } known)
        {
            if (known.Find(Bare(first).First.Name!) is not { } name) return null;
            return op == PqlOp.Between
                ? [InOrder(PqlAtom.Of(name), PqlAtom.Of(name))]
                : [_context.ValueOf(Field, name)];
        }

        if (op.TakesAList()) return values.Select(Bare).ToArray();
        if (values.Any(value => value.IsAWholeSide) && Field.HasAnOrder && !op.AsksForTheWhole()) return null;
        if (op == PqlOp.Between)
        {
            if (first.IsNone || high.IsNone) return null;
            if (low.First.Level is { } level && level.Side != high.First.Level!.Value.Side)
                return [new PqlValue(low.First, low.First)];
            return [InOrder(low.First, high.First)];
        }

        var value = op is PqlOp.Below or PqlOp.AtMost ? high : low;
        if (value.IsNone) return op is PqlOp.Is or PqlOp.IsNot ? [value] : null;
        if (!op.AsksForAPiece()) return [Bare(value)];
        if (op is PqlOp.Contains or PqlOp.NotContains) return [Bare(value)];
        return Condition.Op is PqlOp.Like or PqlOp.NotLike
            ? [value]
            : [new PqlValue(PqlAtom.Of($"%{value.First.Name}%"))];
    }

    private PqlValue InOrder(PqlAtom one, PqlAtom other)
    {
        decimal Rank(PqlAtom atom) => atom.Level is { } level ? level.Number ?? 0
            : atom.Name == null ? atom.Number : _context.Words.ValuesOf(Field)!.RankOf(atom.Name);
        return Rank(one) <= Rank(other) ? new PqlValue(one, other) : new PqlValue(other, one);
    }

    private void AddValue(PqlValue value, Func<PqlHelpOffer, PqlHelpOffer>? with = null)
    {
        var main = PqlWriter.Write(Field, value);
        var first = Condition.Values[0];
        PqlCondition instead;
        bool? isTicked;
        if (_spot.Part == PqlPart.List)
        {
            var isIn = PqlOffering.Holds(Field, Condition.Values, value);
            isTicked = isIn;
            var values = !isIn ? [..Condition.Values, value]
                : value.First.Level is { } level && !value.IsNone
                    ? PqlOffering.TakeOut(_context.Mixes, Field, Condition.Values, level)
                    : Condition.Values.Where(own => PqlWriter.Write(Field, own) != main).ToArray();
            if (values.Count == 0)
            {
                var without = Without(Condition.Place).Text;
                Add($"value:{main}", PqlOfferKind.Value, main,
                    new PqlTake(without, Math.Min(without.Length, Condition.Place.From)),
                    offer => (with?.Invoke(offer) ?? offer) with { IsTicked = true });
                return;
            }

            instead = new PqlCondition(Field, Condition.Op,
                Field.Kind == PqlKind.Level ? PqlOffering.Together(values) : values);
        }
        else if (_spot.Part == PqlPart.Value)
        {
            isTicked = main == PqlWriter.Write(Field, first) ? true : null;
            instead = new PqlCondition(Field, Condition.Op, [value]);
        }
        else
        {
            var (own, other) = _spot.Part == PqlPart.First ? (first.First, first.Last!.Value) : (first.Last!.Value, first.First);
            isTicked = main == PqlWriter.Write(Field, new PqlValue(own)) ? true : null;
            if (value.First.Level is { } level)
            {
                var there = level with { Number = other.Level!.Value.Number };
                other = PqlAtom.Of(PqlOffering.EachLevel(_context.Mixes, Field).Contains(there) ? there : level);
            }

            instead = new PqlCondition(Field, Condition.Op, [InOrder(value.First, other)]);
        }

        var (take, _) = With(instead, _spot.Part);
        Add($"value:{main}", PqlOfferKind.Value, main, take, offer => (with?.Invoke(offer) ?? offer) with
        {
            IsTicked = isTicked
        }, _spot.Part == PqlPart.List ? PqlThen.Stays : PqlThen.IsDone, instead);
    }

    private PqlHelpOffers Values()
    {
        var head = PqlOffering.TheField(Field);
        if (Condition.Op.AsksForAPiece() || Field.Kind == PqlKind.Text) return Names(head);
        switch (Field.Kind)
        {
            case PqlKind.Level:
                return Levels(head);
            case PqlKind.YesNo:
                foreach (var answer in new[] { PqlFields.Yes, PqlFields.No })
                    AddValue(new PqlValue(PqlAtom.Of(answer)), offer => offer with
                    {
                        Says = PqlOffering.TheAnswer(Field, (Condition.Op == PqlOp.Is) == (answer == PqlFields.Yes))
                    });
                return Offers(PqlShape.Rows, head);
            case PqlKind.Number or PqlKind.Length:
                return Numbers(head);
        }

        var left = _ifItFits.Without(_ifItDoesNot) is { Count: > 0 } some ? some : _context.All;
        var column = _context.Column(Field);
        var all = _context.Mixes.Listed(Field);
        foreach (var name in Field.Kind == PqlKind.Scale
                     ? all.Reverse()
                     : all.OrderByDescending(name => column.ChartsCalled(PqlText.Same(name)).Count(left.Holds)))
        {
            var value = _context.ValueOf(Field, name);
            AddValue(value, offer => offer with { Says = PqlOffering.ValueMeans(_context, Field, value) });
        }

        AddNone();
        return Offers(all.Count > MostInRows ? PqlShape.Chips : PqlShape.Rows, head);
    }

    private void AddNone()
    {
        var fitsHere = _context.LackingOf(Field) > 0 && _spot.Part is not (PqlPart.First or PqlPart.Last) &&
                       Field.Kind != PqlKind.YesNo && Condition.Op.AsksForTheWhole();
        if (fitsHere || Condition.Values.Any(value => value.IsNone))
            AddValue(PqlValue.Unknown,
                offer => offer with { Says = PqlOffering.ValueMeans(_context, Field, PqlValue.Unknown) });
    }

    private PqlHelpOffers Levels(PqlHelpLine head)
    {
        foreach (var side in PqlOffering.WholeSides(_context.Mixes, Field))
        {
            var look = PqlOffering.ALevel(side);
            var value = new PqlValue(PqlAtom.Of(side));
            if (Condition.Op.AsksForTheWhole())
            {
                AddValue(value, offer => look with { Count = offer.Count, LeadsNowhere = offer.LeadsNowhere });
                continue;
            }

            var (take, _) = With(new PqlCondition(Field, PqlOp.Is, [value]), PqlPart.Value);
            Add(look.Id, PqlOfferKind.Value, look.Main, take, _ => look with { LeadsNowhere = true });
        }

        foreach (var level in PqlOffering.EachLevel(_context.Mixes, Field))
        {
            var look = PqlOffering.ALevel(level);
            AddValue(new PqlValue(PqlAtom.Of(level)),
                offer => look with { Count = offer.Count, LeadsNowhere = offer.LeadsNowhere });
        }

        if (Condition.Op.AsksForTheWhole())
            foreach (var name in PqlOffering.OldNames(_context, Field))
            {
                var look = PqlOffering.ALevel(name);
                AddValue(new PqlValue(PqlAtom.Of(name)),
                    offer => look with { Count = offer.Count, LeadsNowhere = offer.LeadsNowhere });
            }

        return Offers(PqlShape.Levels, head, PqlOffering.BySide(_rows));
    }

    private PqlHelpOffers Names(PqlHelpLine head)
    {
        foreach (var value in Condition.Values.Where(value => !value.IsNone)) AddValue(value);
        var names = _context.Words.NamesOf(Field);
        var typed = PqlText.Same(Condition.Values.LastOrDefault(value => !value.IsNone)?.First.Name ?? "");
        if (names != null && typed.Length > 0 && Condition.Op is not (PqlOp.Like or PqlOp.NotLike))
        {
            var column = _context.Column(Field);
            var start = typed.Length > 3 ? typed[..3] : null;
            foreach (var name in names.All
                         .Select(name => (Name: name, Holds: name.Folded.Contains(typed, StringComparison.Ordinal)))
                         .Where(each => each.Holds ||
                                        (start != null && each.Name.Folded.StartsWith(start, StringComparison.Ordinal)))
                         .OrderByDescending(each => each.Holds)
                         .ThenByDescending(each => _context.CountCalled(Field, each.Name.Folded))
                         .Take(MostNames).Select(each => each.Name))
                AddValue(new PqlValue(PqlAtom.Of(name.Written)), offer => Field != PqlFields.Song
                    ? offer
                    : offer with { Song = PqlOffering.JacketOf(_context, column.ChartsCalled(name.Folded)) });
        }

        if (!Condition.Op.AsksForAPiece()) AddNone();
        return Offers(PqlShape.Rows, head) with
        {
            Hint = Field == PqlFields.Song ? PqlHelpLine.Of(PqlSays.TypeAPieceOfTheSong)
                : Field == PqlFields.Artist || Field == PqlFields.StepArtist ? PqlHelpLine.Of(PqlSays.TypeAPieceOfTheArtist) : null
        };
    }

    private PqlHelpOffers Numbers(PqlHelpLine head)
    {
        var own = Condition.Values.Where(value => !value.IsNone).Select(value =>
            value.IsASpan && _spot.Part != PqlPart.List
                ? new PqlValue(_spot.Part == PqlPart.Last ? value.Last!.Value : value.First)
                : value).ToArray();
        foreach (var value in own) AddValue(value);
        var help = PqlFieldHelp.Of(Field);
        var start = Math.Floor((own.FirstOrDefault()?.First.Number ?? 0) / help.Step + 0.5m);
        foreach (var number in help.RoundOnes ?? Enumerable.Range(-StepsAround, 2 * StepsAround + 1)
                     .Select(step => (start + step) * help.Step))
            if (number > 0) AddValue(new PqlValue(PqlAtom.Of(number)));
        AddNone();
        if (_isFinger)
        {
            var isALength = Field.Kind == PqlKind.Length;
            _rows.Add(new PqlHelpOffer("keys", isALength ? PqlOfferKind.AnotherLength : PqlOfferKind.AnotherNumber, "")
                .Taking(new PqlTake(_text, _spot.Place.To)));
        }

        return Offers(PqlShape.Rows, head) with { Hint = PqlOffering.Reach(_context, Field) };
    }
}
