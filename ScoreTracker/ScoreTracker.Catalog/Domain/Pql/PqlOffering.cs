using System.Globalization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlListed(PqlHelpOffers Offers, IReadOnlyList<PqlHelpOffer>? Closers = null);

internal static class PqlOffering
{
    private const string Quotes = "'\"‘’“”";

    private static readonly IReadOnlyList<PqlOp> OrderedSigns =
        [PqlOp.Is, PqlOp.IsNot, PqlOp.Between, PqlOp.AtLeast, PqlOp.Above, PqlOp.In, PqlOp.AtMost, PqlOp.Below, PqlOp.NotIn];

    private static readonly IReadOnlyList<PqlOp> NameSigns =
        [PqlOp.Is, PqlOp.IsNot, PqlOp.In, PqlOp.NotIn, PqlOp.Contains, PqlOp.NotContains, PqlOp.Like, PqlOp.NotLike];

    private static readonly IReadOnlyDictionary<PqlOp, string[]> SignWords = new Dictionary<PqlOp, string[]>
    {
        [PqlOp.Is] = ["is", "equals", "exactly", "=="],
        [PqlOp.IsNot] = ["not", "isn't", "!=", "except", "no"],
        [PqlOp.In] = ["any", "one of", "either"],
        [PqlOp.NotIn] = ["not in", "none of", "no", "without"],
        [PqlOp.Between] = ["from", "range"],
        [PqlOp.AtLeast] = ["at least", "min", "from", "=>"],
        [PqlOp.AtMost] = ["at most", "up to", "max", "until", "=<"],
        [PqlOp.Above] = ["over", "more than", "above", "after"],
        [PqlOp.Below] = ["under", "less than", "below", "before"],
        [PqlOp.Contains] = ["has", "with", "includes"],
        [PqlOp.NotContains] = ["without", "not contains", "no"],
        [PqlOp.Like] = [],
        [PqlOp.NotLike] = ["not like"]
    };

    public static IReadOnlyList<PqlOp> SignsOf(PqlField field)
    {
        if (field.HasAnOrder) return OrderedSigns;
        return field.Kind switch
        {
            PqlKind.YesNo => [PqlOp.Is, PqlOp.IsNot],
            PqlKind.Text => NameSigns,
            _ => [PqlOp.Is, PqlOp.IsNot, PqlOp.In, PqlOp.NotIn]
        };
    }

    public static (int Column, int Row)? PlaceOf(PqlField field, PqlOp op)
    {
        var place = SignsOf(field).ToList().IndexOf(op);
        var columns = field.HasAnOrder ? 3 : 2;
        return place < 0 ? null : (place % columns, place / columns);
    }

    public static bool FitsASign(PqlOp op, string typed)
    {
        return PqlOps.Written[op].StartsWith(typed, StringComparison.Ordinal) ||
               (typed.Length > 1 && SignWords[op].Any(word => word.StartsWith(typed, StringComparison.Ordinal)));
    }

    public static PqlHelpLine SignMeans(PqlField field, PqlOp op)
    {
        return PqlHelpLine.Of(PqlSays.WhatTheSignMeans, field.Name, PqlOps.Written[op]);
    }

    public static PqlHelpLine TheField(PqlField field)
    {
        return PqlHelpLine.Of(PqlSays.TheField, field.Name);
    }

    public static PqlHelpLine TheAnswer(PqlField field, bool isYes)
    {
        return PqlHelpLine.Of(PqlSays.TheAnswer, field.Name, isYes ? PqlFields.Yes : PqlFields.No);
    }

    public static PqlHelpLine? ValueMeans(PqlContext context, PqlField field, PqlValue value)
    {
        if (value.IsNone)
            return PqlHelpLine.Of(field == PqlFields.SavedIn ? PqlSays.OnNeitherList
                : field == PqlFields.CountsIn ? PqlSays.DoesNotCount
                : field == PqlFields.PassedOn ? PqlSays.Nowhere
                : field == PqlFields.Change ? PqlSays.NothingChanged
                : field.AboutThePlayer ? PqlSays.YouHaveNoneYet : PqlSays.NotKnownYet);
        if (field == PqlFields.Skill) return PqlHelpLine.Of(PqlSays.TheBadge, value.First.Name!);
        if (field == PqlFields.Change) return PqlHelpLine.Of(PqlSays.TheChange, value.First.Name!);
        if (field.HoldsMixes)
            return context.Mixes.Years.TryGetValue(value.First.Name!, out var year)
                ? PqlHelpLine.Of(PqlSays.TheYear, year.ToString(CultureInfo.InvariantCulture))
                : null;
        if (field.Kind != PqlKind.Scale) return null;
        var all = context.Mixes.Listed(field);
        if (value.First.Name == all[^1]) return PqlHelpLine.Of(PqlSays.EndOfTheScale, field.Name);
        return value.First.Name == all[0] ? PqlHelpLine.Of(PqlSays.StartOfTheScale, field.Name) : null;
    }

    public static PqlHelpOffer Counted(this PqlHelpOffer offer, int charts)
    {
        return offer with { Count = charts, LeadsNowhere = charts == 0 };
    }

    public static PqlHelpOffer Taking(this PqlHelpOffer offer, PqlTake take, PqlThen then = PqlThen.GoesOn)
    {
        return offer with { Text = take.Text, Caret = take.Caret, Then = then };
    }

    public static IReadOnlyList<PqlHelpOffer> Joiners(string text, int from, int to)
    {
        return new[] { (PqlJoin.And, PqlSays.BothHaveToFit), (PqlJoin.Or, PqlSays.OneIsEnough) }
            .Select(joiner => new PqlHelpOffer($"join:{joiner.Item1}", PqlOfferKind.Joiner, joiner.Item1)
            {
                Says = PqlHelpLine.Of(joiner.Item2)
            }.Taking(PqlPhrases.Put(text, from, to, joiner.Item1))).ToArray();
    }

    public static string WithoutQuotes(string typed)
    {
        return typed.Trim().TrimStart(Quotes.ToCharArray());
    }

    public static string BetweenItsQuotes(string typed)
    {
        return typed.Trim().Trim(Quotes.ToCharArray());
    }

    public static string Flat(string text)
    {
        return new string(text.Select(letter => letter <= 127 ? char.ToLowerInvariant(letter)
            : PqlText.Fold(letter.ToString()) is { Length: > 0 } folded ? folded[0] : letter).ToArray());
    }

    public static (PqlHelpPlace? Place, bool StartsAWord) TypedIn(string main, string typed, int from = 0)
    {
        var wanted = PqlText.Fold(Flat(WithoutQuotes(typed)));
        if (wanted.Length == 0) return (null, false);
        var letters = Flat(main);
        int? first = null;
        for (var at = letters.IndexOf(wanted, from, StringComparison.Ordinal); at >= 0;
             at = letters.IndexOf(wanted, at + 1, StringComparison.Ordinal))
        {
            first ??= at;
            var startsAWord = at == from || !PqlText.IsLetterOrNumber(letters[at - 1]) ||
                              (char.IsAsciiLetterUpper(main[at]) && char.IsAsciiLetterLower(main[at - 1]));
            if (startsAWord) return (new PqlHelpPlace(at, at + wanted.Length), true);
        }

        return (first is { } place ? new PqlHelpPlace(place, place + wanted.Length) : null, false);
    }

    public static IReadOnlyList<PqlHelpGroup> BySide(IReadOnlyList<PqlHelpOffer> levels)
    {
        return levels.GroupBy(level => level.Side switch
            {
                ChartTypeCategory.Single => PqlSays.Singles,
                ChartTypeCategory.Double => PqlSays.Doubles,
                ChartTypeCategory.CoOp => PqlSays.CoOps,
                _ => level.IsWholeSide ? PqlSays.BeforeExceed : PqlSays.EitherSide
            }).Select(side => new PqlHelpGroup(PqlHelpLine.Of(side.Key), side.ToArray()))
            .Where(group => group.Offers.Count > 0).ToArray();
    }

    public static IReadOnlyList<PqlLevel> OldNames(PqlContext context, PqlField field)
    {
        return context.OldNamesOf(field).Select(name => new PqlLevel(PqlSides.Of(name), null)).ToArray();
    }

    public static IReadOnlyList<PqlLevel> WholeSides(PqlMixes mixes, PqlField field)
    {
        return mixes.FoldersOf(field).Select(folder => folder.Side).Distinct()
            .Select(side => new PqlLevel(PqlSides.Of(side), null)).ToArray();
    }

    public static IReadOnlyList<PqlLevel> EachLevel(PqlMixes mixes, PqlField field)
    {
        var folders = mixes.FoldersOf(field);
        return folders.Select(folder => new PqlLevel(PqlSides.Of(folder.Side), folder.Number))
            .Concat(folders.Where(folder => folder.Side != ChartTypeCategory.CoOp).Select(folder => folder.Number)
                .Distinct().Order().Select(number => new PqlLevel(PqlSide.Either, number))).ToArray();
    }

    public static PqlHelpOffer AField(PqlContext context, PqlField field, string lead = "")
    {
        return new PqlHelpOffer($"field:{field.Name}", PqlOfferKind.Field, lead + field.Name)
        {
            Field = field.Name, Sample = SampleOf(context, field)
        };
    }

    public static string SampleOf(PqlContext context, PqlField field)
    {
        var sample = PqlFieldHelp.Of(field).Sample;
        var listed = context.Mixes.Listed(field);
        return listed.Count == 0 || listed.Contains(sample.Trim('\''))
            ? sample
            : PqlWriter.Write(field, context.ValueOf(field, listed[^1]));
    }

    public static PqlHelpOffer ALevel(PqlLevel level)
    {
        var written = level.ToString();
        return new PqlHelpOffer($"value:{written}", PqlOfferKind.Value, written)
        {
            Field = PqlFields.Level.Name, Side = level.Side.OfTheMap(), IsWholeSide = level.IsWholeSide,
            Says = !level.IsWholeSide
                ? null
                : PqlHelpLine.Of(level.Side switch
                {
                    PqlSide.Single => PqlSays.AnySingle,
                    PqlSide.Double => PqlSays.AnyDouble,
                    PqlSide.CoOp => PqlSays.AnyCoOp,
                    _ => PqlSays.AnyOfAnOldName
                }, level.Side.OldName() is { } name ? [name.GetName()] : [])
        };
    }

    public static bool Holds(PqlField field, IReadOnlyList<PqlValue> values, PqlValue value)
    {
        var written = PqlWriter.Write(field, value);
        return values.Any(other =>
        {
            if (value.IsNone || other.IsNone || value.First.Level is not { IsWholeSide: false } level ||
                other.First.Level is not { } first) return PqlWriter.Write(field, other) == written;
            return first.Side == level.Side && (first.IsWholeSide ||
                                                (first.Number <= level.Number &&
                                                 level.Number <= (other.Last ?? other.First).Level!.Value.Number));
        });
    }

    public static IReadOnlyList<PqlValue> TakeOut(PqlMixes mixes, PqlField field, IReadOnlyList<PqlValue> values,
        PqlLevel level)
    {
        var numbers = mixes.FoldersOf(field).Where(folder => folder.Side == level.Side.OfTheMap()).Select(folder => folder.Number)
            .DefaultIfEmpty(PqlLevel.Lowest).ToArray();
        return values.SelectMany(value =>
        {
            if (value.IsNone || value.First.Level is not { } first || first.Side != level.Side) return [value];
            if (level.IsWholeSide) return (PqlValue[])[];
            var low = first.Number ?? numbers.Min();
            var high = first.IsWholeSide ? numbers.Max() : (value.Last ?? value.First).Level!.Value.Number!.Value;
            var taken = level.Number!.Value;
            if (taken < low || taken > high) return [value];
            return new[] { (From: low, To: taken - 1), (From: taken + 1, To: high) }.Where(rest => rest.From <= rest.To)
                .Select(rest => new PqlValue(PqlAtom.Of(level with { Number = rest.From }),
                    rest.From == rest.To ? null : PqlAtom.Of(level with { Number = rest.To }))).ToArray();
        }).ToArray();
    }

    public static IReadOnlyList<PqlValue> Together(IReadOnlyList<PqlValue> levels)
    {
        return PqlLevels.Together(levels.Where(value => !value.IsNone && value.AsTyped == null).ToArray())
            .Concat(levels.Where(value => value.AsTyped != null)).ToArray();
    }

    public static PqlHelpLine Reach(PqlContext context, PqlField field)
    {
        var column = context.Column(field);
        var charts = Enumerable.Range(0, column.Size).Where(context.Known(field).Holds).ToArray();
        if (charts.Length == 0) return context.OffersEveryMix ? PqlHelpLine.Of(PqlSays.NotKnownHere) : TheField(field);
        var (low, high) = ((decimal)charts.Min(column.Low), (decimal)charts.Max(column.High));
        return field.Kind == PqlKind.Length
            ? PqlHelpLine.Of(PqlSays.ReachesFromTo, PqlText.Clock(low), PqlText.Clock(high))
            : new PqlHelpLine(PqlSays.ReachesFromTo) { Numbers = [low, high] };
    }

    public static Song? JacketOf(PqlContext context, int[] charts)
    {
        return charts.Length == 0 ? null : context.Mixes.Charts[charts[0]].Chart.Song;
    }
}
