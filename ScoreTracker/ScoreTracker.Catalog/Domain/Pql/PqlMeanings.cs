using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed record PqlMeant(PqlField Field, PqlCondition? Condition, string Written)
{
    public const int ALetterOrTwoOff = 5;

    public bool IsSure { get; init; }

    public bool IsAValue { get; init; }

    public bool IsOneLetter { get; init; }

    public bool Starts { get; init; }

    public int Near { get; init; }

    public string? By { get; init; }

    public bool IsClose => Near is < 3 or ALetterOrTwoOff;

    public double Rank => Condition == null ? Near : IsSure ? 0.5 : IsOneLetter ? 1.5 : 4;
}

internal sealed partial class PqlMeanings(PqlContext context)
{
    private const int MostNear = 3;
    private const int MostWordsForOneThing = 3;
    private const int MostWords = 10;
    private const int MostOfOneField = 2;
    private const int AfterTheFirstOnes = 20;

    private static readonly (PqlSide Side, string Said)[] Sides =
        [(PqlSide.Single, "singles"), (PqlSide.Double, "doubles"), (PqlSide.CoOp, "co-ops")];

    public IReadOnlyList<PqlMeant> Of(string words, bool leavesOut = false, bool isTyping = false)
    {
        var bare = Only().Replace(words, "");
        var said = PqlText.Same(bare);
        if (said.Length == 0) return [];

        var letters = PqlText.Squeeze(bare);
        var isLong = letters.Length > 2 || (letters.Length > 0 && said.Any(letter => letter > 127));
        var all = new List<PqlMeant>();
        var written = new HashSet<string>(StringComparer.Ordinal);
        void Add(PqlCondition condition, Func<PqlMeant, PqlMeant>? how = null)
        {
            var meant = leavesOut ? TurnedRound(condition) : condition;
            var filter = PqlWriter.Write(meant);
            if (!written.Add(filter)) return;
            var one = new PqlMeant(condition.Field, meant, filter);
            all.Add(how?.Invoke(one) ?? one);
        }

        AddTheSlang(said, leavesOut, isTyping, Add, all, written);
        if (letters.Length > 1) AddTheValuesCalled(said, Add);
        if (isLong && Has(PqlFields.Song) && context.Words.Songs.Written(said) is { } song)
            Add(Is(PqlFields.Song, song), one => one with { IsSure = true });
        if (!leavesOut) all.AddRange(context.Fields.Select(field => TheField(field, said, letters)).OfType<PqlMeant>());
        if (isLong) AddWhatHolds(said, bare.Trim(), Add, all);

        var isBetter = all.Any(one => one.Condition != null || one.Near != PqlMeant.ALetterOrTwoOff);
        return all.Where(one => !isBetter || one.Condition != null || one.Near != PqlMeant.ALetterOrTwoOff)
            .Select((one, place) => (one, place))
            .OrderBy(each => each.one.Rank)
            .ThenBy(each => each.one.Condition != null ? each.place : PlaceOf(each.one.Field))
            .Select(each => each.one)
            .ToArray();
    }

    public IReadOnlyList<PqlField> FieldsNear(string word, bool onlyYesOrNo)
    {
        var near = PqlNearness.Nearest(word, context.Fields, field => [field.Name, ..LabelsOf(field)], MostNear);
        return Of(word).Where(one => one.Condition == null).Select(one => one.Field).Concat(near).Distinct()
            .Where(field => !onlyYesOrNo || field.Kind == PqlKind.YesNo).Take(MostNear).ToArray();
    }

    public (PqlField? Owner, IReadOnlyList<string> Filters) CouldBe(string words, bool mayBeSeveral)
    {
        var all = Of(words);
        var sure = all.Where(one => one.IsSure).ToArray();
        var rest = all.Where(one => one is { IsSure: false, Condition: not null }).ToArray();
        var fields = sure.Length > 0
            ? []
            : all.Where(one => one is { Condition: null, IsClose: true }).Take(MostOfOneField)
                .SelectMany(one => one.Field.Kind == PqlKind.YesNo
                    ? new[] { $"{one.Field.Name} = {PqlFields.Yes}", $"{one.Field.Name} = {PqlFields.No}" }
                    : [one.Field.Name]);
        var filters = sure.Select(one => one.Written).Concat(fields)
            .Concat(rest.Where(one => one.Field.Kind == PqlKind.Text).Select(one => one.Written))
            .Concat(rest.Where(one => one.Field.Kind != PqlKind.Text).Select(one => one.Written))
            .ToArray();
        if (filters.Length == 0 && mayBeSeveral && InParts(words) is { } parts) filters = [parts];
        return (sure.FirstOrDefault() is { IsAValue: true } owner ? owner.Field : null, filters.Take(MostNear).ToArray());
    }

    public IReadOnlyList<PqlCondition> ConditionsNamed(string said, PqlField except)
    {
        return Of(said).Where(one => one is { IsSure: true, Condition: not null } && one.Field != except &&
                                     context.Words.ValuesOf(one.Field) != null)
            .Select(one => one.Condition!).Take(MostOfOneField).ToArray();
    }

    public IReadOnlyList<string> ValuesNear(PqlField field, string said)
    {
        var all = context.Mixes.Listed(field);
        if (field == PqlFields.Version && AVersion().Match(said) is { Success: true } version)
        {
            var near = all.Select(name => (Name: name, Match: AVersion().Match(name)))
                .Where(each => each.Match.Success && NumberIn(each.Match, 1) == NumberIn(version, 1))
                .OrderBy(each => Math.Abs(NumberIn(each.Match, 2) - NumberIn(version, 2)))
                .Select(each => each.Name).Take(MostOfOneField).ToArray();
            if (near.Length > 0) return near;
        }

        var letters = PqlText.Same(said);
        var nearest = PqlNearness.Nearest(said, all, name => [name], MostNear);
        return nearest.Concat(all.Where(name =>
                letters.Length > 1 && PqlText.Fold(name).Contains(letters, StringComparison.Ordinal)))
            .Distinct().Take(MostNear).ToArray();
    }

    public IReadOnlyList<string> ValuesClosest(PqlField field, string said)
    {
        var all = context.Mixes.Listed(field);
        if (all.Count <= MostNear) return all;
        var letters = PqlText.Squeeze(said);
        return all.OrderBy(name => PqlNearness.Between(letters, PqlText.Squeeze(name))).Take(MostNear).ToArray();
    }

    public IReadOnlyList<string> OfANumber(string written, string? upTo)
    {
        if (written.Contains(':'))
            return upTo != null
                ? [$"duration between {written}-{upTo}"]
                : [$"duration <= {written}", $"duration >= {written}", $"duration = {written}"];

        var filters = new List<string>();
        if (upTo == null && Has(PqlFields.Song) && context.Words.Songs.Written(written) is { } song)
            filters.Add(PqlWriter.Write(Is(PqlFields.Song, song)));
        var parts = written.Split('.');
        if (parts.Length is 2 or 3 && Has(PqlFields.Version) &&
            context.Words.ValuesOf(PqlFields.Version)!.Find(written) is { } version)
            filters.AddRange([$"version = {PqlText.Quote(version)}", $"version >= {PqlText.Quote(version)}"]);
        if (parts.Length > 2 || !decimal.TryParse(written, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var number)) return filters;

        decimal? last = null;
        if (upTo != null)
        {
            if (!decimal.TryParse(upTo, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var high))
                return filters;
            last = high;
        }

        void Offer(PqlField field, decimal low, decimal most)
        {
            if (!context.Fields.Contains(field) || number < low || number > most ||
                (parts.Length > 1 && parts[1].Length > field.Decimals)) return;
            if (last is { } other)
            {
                if (other >= low && other <= most)
                    filters.Add(
                        $"{field.Name} between {PqlText.Number(Math.Min(number, other))}-{PqlText.Number(Math.Max(number, other))}");
                return;
            }

            filters.Add($"{field.Name} >= {written}");
            if (field.Decimals != 1) filters.Add($"{field.Name} <= {written}");
        }

        if (parts.Length == 1 && IsALevel(number) && (last == null || IsALevel(last.Value)))
            filters.AddRange(new[] { PqlSide.Either, PqlSide.Single, PqlSide.Double }.Select(side => PqlWriter.Write(
                last is { } to
                    ? new PqlCondition(PqlFields.Level, PqlOp.Between,
                    [
                        new PqlValue(PqlAtom.Of(new PqlLevel(side, (int)Math.Min(number, to))),
                            PqlAtom.Of(new PqlLevel(side, (int)Math.Max(number, to))))
                    ])
                    : new PqlCondition(PqlFields.Level, PqlOp.Is,
                        [new PqlValue(PqlAtom.Of(new PqlLevel(side, (int)number)))]))));
        Offer(PqlFields.ScoringLevel, 1, 28);
        Offer(PqlFields.Bpm, 40, 440);
        Offer(PqlFields.Nps, 1, 17);
        Offer(PqlFields.NoteCount, 100, 9999);
        Offer(PqlFields.Score, 500_000, 1_000_000);
        return filters;
    }

    private static bool IsALevel(decimal number)
    {
        return number is >= PqlLevel.Lowest and <= PqlLevel.Highest && number == Math.Floor(number);
    }

    public static PqlCondition TurnedRound(PqlCondition condition)
    {
        if (condition.Field.Kind == PqlKind.YesNo)
            return new PqlCondition(condition.Field, condition.Op,
                [new PqlValue(PqlAtom.Of(condition.Values[0].First.Name == PqlFields.Yes ? PqlFields.No : PqlFields.Yes))]);
        return new PqlCondition(condition.Field,
            condition.Op == PqlOp.Between ? PqlOp.NotIn : condition.Op.Opposite() ?? condition.Op, condition.Values);
    }

    private static PqlCondition Is(PqlField field, string name)
    {
        return new PqlCondition(field, PqlOp.Is, [new PqlValue(PqlAtom.Of(name))]);
    }

    private static int NumberIn(Match match, int group)
    {
        return int.TryParse(match.Groups[group].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : int.MaxValue / 2;
    }

    private bool Has(PqlField field)
    {
        return context.Fields.Contains(field);
    }

    private int PlaceOf(PqlField field)
    {
        return PqlFieldHelp.PlaceOf(field, context.IsSignedIn, context.OffersEveryMix) ?? AfterTheFirstOnes + PqlFields.PlaceOf(field);
    }

    private IEnumerable<string> LabelsOf(PqlField field)
    {
        var label = context.OffersEveryMix ? field.LabelWithEveryMix ?? field.Label : field.Label;
        return context.ReadersWords.TryGetValue(field, out var word) ? [label, word.Name] : [label];
    }

    private void AddTheSlang(string said, bool leavesOut, bool isTyping,
        Action<PqlCondition, Func<PqlMeant, PqlMeant>?> add, List<PqlMeant> all, HashSet<string> written)
    {
        if (PqlSlang.Of(said, context.Words) is not { } slang) return;
        var conditions = PqlTree.ConditionsOf(PqlReader.Read(slang.Filter, context.Words, isSignedIn: true).Tree)
            .ToArray();
        if (!conditions.All(condition => Has(condition.Field))) return;
        if (conditions.Length == 1)
        {
            add(conditions[0], one => isTyping && said.Length < 2
                ? one with { IsOneLetter = true }
                : one with { IsSure = true });
            return;
        }

        var filter = leavesOut ? slang.Opposite : slang.Filter;
        written.Add(filter);
        all.Add(new PqlMeant(conditions[0].Field, conditions[0], filter) { IsSure = true });
    }

    private IEnumerable<PqlField> WithValues()
    {
        return context.Fields.Where(field => context.Words.ValuesOf(field) != null);
    }

    private void AddTheValuesCalled(string said, Action<PqlCondition, Func<PqlMeant, PqlMeant>?> add)
    {
        foreach (var field in WithValues().OrderBy(field => field.Kind == PqlKind.Scale))
        {
            var values = context.Words.ValuesOf(field)!;
            var value = values.Find(said) ?? values.FindExact($"{said}s") ?? values.FindExact(OneOfThem().Replace(said, ""));
            if (value != null && context.Mixes.Listed(field).Contains(value))
                add(new PqlCondition(field, PqlOp.Is, [context.ValueOf(field, value)]),
                    one => one with { IsSure = true, IsAValue = true });
        }
    }

    private PqlMeant? TheField(PqlField field, string said, string letters)
    {
        if (letters.Length == 0) return null;
        var name = field.Name.ToLowerInvariant();
        var labels = LabelsOf(field).Select(label => (Label: label, Said: PqlText.Same(label))).ToArray();
        var called = labels.FirstOrDefault(label => label.Said == said);
        if (name == said || called.Label != null)
            return new PqlMeant(field, null, field.Name) { Near = 0, By = name == said ? null : called.Label };
        if (name.StartsWith(letters, StringComparison.Ordinal)) return new PqlMeant(field, null, field.Name) { Near = 1 };
        if (Capital().Split(field.Name).Skip(1)
            .Any(part => PqlText.Same(part).StartsWith(letters, StringComparison.Ordinal)))
            return new PqlMeant(field, null, field.Name) { Near = 2 };

        var by = labels.FirstOrDefault(label => label.Said.StartsWith(said, StringComparison.Ordinal) ||
                                                label.Said.Split(' ').Any(word =>
                                                    word.StartsWith(said, StringComparison.Ordinal))).Label ??
                 PqlFieldHelp.Of(field).OtherWords
                     .FirstOrDefault(word => word.StartsWith(said, StringComparison.Ordinal));
        if (by != null) return new PqlMeant(field, null, field.Name) { Near = 3, By = by };
        return letters.Length > 3 && labels.Select(label => PqlText.Squeeze(label.Label)).Prepend(name)
            .Any(word => IsALetterOrTwoOff(letters, word))
            ? new PqlMeant(field, null, field.Name) { Near = PqlMeant.ALetterOrTwoOff }
            : null;
    }

    private static bool IsALetterOrTwoOff(string letters, string word)
    {
        var most = letters.Length > 7 ? 2 : 1;
        if (Math.Abs(letters.Length - word.Length) <= most && PqlNearness.Between(letters, word) <= most) return true;
        return word.Length > letters.Length && PqlNearness.Between(letters, word[..letters.Length]) <= 1;
    }

    private void AddWhatHolds(string said, string typed, Action<PqlCondition, Func<PqlMeant, PqlMeant>?> add,
        List<PqlMeant> all)
    {
        if (Has(PqlFields.Level) && !all.Any(one => one.Condition != null && one.Field == PqlFields.Level))
            foreach (var (side, name) in Sides.Concat(context.OldNamesOf(PqlFields.Level)
                         .Select(name => (PqlSides.Of(name), name.GetName().ToLowerInvariant()))))
                if (name.StartsWith(said, StringComparison.Ordinal))
                    add(new PqlCondition(PqlFields.Level, PqlOp.Is, [new PqlValue(PqlAtom.Of(new PqlLevel(side, null)))]),
                        one => one with { Starts = true });

        foreach (var field in WithValues())
        foreach (var value in context.Mixes.Listed(field).Where(value => Holds(PqlText.Same(value), said))
                     .OrderByDescending(value => PqlText.Fold(value).StartsWith(said, StringComparison.Ordinal))
                     .Take(MostOfOneField))
            add(new PqlCondition(field, PqlOp.Is, [context.ValueOf(field, value)]), null);

        foreach (var (condition, charts) in new[] { PqlFields.Song, PqlFields.Artist, PqlFields.StepArtist }.Where(Has)
                     .Select(field => new PqlCondition(field, PqlOp.Contains, [new PqlValue(PqlAtom.Of(typed))]))
                     .Select(condition => (condition, context.Find(condition).Count))
                     .OrderByDescending(each => each.Count))
            if (charts > 0) add(condition, null);
    }

    private static bool Holds(string value, string said)
    {
        return value.Contains(said, StringComparison.Ordinal) &&
               (said.Length > 3 || value.StartsWith(said, StringComparison.Ordinal) ||
                value.Split(' ', '-').Any(word => word.StartsWith(said, StringComparison.Ordinal)));
    }

    private string? InParts(string words)
    {
        var all = words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (all.Length > MostWords) return null;
        var filters = new List<string>();
        for (var at = 0; at < all.Length;)
        {
            var found = Enumerable.Range(1, Math.Min(MostWordsForOneThing, all.Length - at)).Reverse()
                .Select(count => (Count: count,
                    Sure: Of(string.Join(' ', all.Skip(at).Take(count))).Where(one => one.IsSure).ToArray()))
                .FirstOrDefault(each => each.Sure.Length == 1);
            if (found.Sure == null) return null;
            filters.Add(found.Sure[0].Written);
            at += found.Count;
        }

        return filters.Count > 1 ? string.Join(" and ", filters) : null;
    }

    [GeneratedRegex(@"^\s*only\s+|\s+only\s*\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex Only();

    [GeneratedRegex(@"e?s\z", RegexOptions.CultureInvariant)]
    private static partial Regex OneOfThem();

    [GeneratedRegex("(?=[A-Z])", RegexOptions.CultureInvariant)]
    private static partial Regex Capital();

    [GeneratedRegex(@"^\s*v?([0-9]+)\.([0-9]+)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex AVersion();
}
