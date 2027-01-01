using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlFieldList(PqlContext context, string text, GetPqlHelpQuery question)
{
    private const int LettersToLookInside = 3;
    private const string AnExampleSong = "Bee";
    private const int AnExampleLevel = 17;

    public PqlHelpFields Fields()
    {
        var found = Search(question.Search ?? "").ToArray();
        return new PqlHelpFields(found.Length, context.Fields.Count, found.Select(each => Describe(each.Field, each.Why))
            .ToArray(), context.IsSignedIn ? 0 : context.Mixes.Fields.Count(field => field.AboutThePlayer && context.Words.Offers(field)));
    }

    private IEnumerable<(PqlField Field, string? Why)> Search(string words)
    {
        var said = PqlText.Same(words);
        if (said.Length == 0) return context.Fields.Select(field => (field, (string?)null));
        var found = new List<(PqlField Field, string? Why)>();
        void Add(PqlField field, string? why)
        {
            if (found.All(each => each.Field != field)) found.Add((field, why));
        }

        foreach (var meant in context.Meanings.Of(words))
            Add(meant.Field, meant.Condition == null ? meant.By
                : meant.Field.Kind is PqlKind.Text or PqlKind.YesNo ? null
                : meant.Condition.Values[0].First is var value ? value.Spelled ?? value.Name : null);
        if (said.Length < LettersToLookInside) return found;

        foreach (var field in context.Fields)
            if (context.Words.ValuesOf(field)?.All is { } values &&
                (values.FirstOrDefault(value => PqlText.Same(value).StartsWith(said, StringComparison.Ordinal)) ??
                 values.FirstOrDefault(value => PqlText.Same(value).Contains(said, StringComparison.Ordinal))) is { } hit)
                Add(field, hit);
        foreach (var (field, word) in context.ReadersWords)
            if (context.Fields.Contains(field) && PqlText.Same(word.Holds).Contains(said, StringComparison.Ordinal))
                Add(field, null);
        return found;
    }

    private PqlHelpField Describe(PqlField field, string? why)
    {
        return new PqlHelpField(field.Name, GroupOf(field), PqlOffering.SampleOf(context, field), context.LackingOf(field))
        {
            Why = why, Inside = field.Name == question.Opened ? LookInside(field) : null
        };
    }

    private PqlFieldGroup GroupOf(PqlField field)
    {
        return field == PqlFields.Debut && !context.OffersEveryMix ? PqlFieldGroup.Chart : PqlFieldHelp.Of(field).Group;
    }

    private string? WhatIsEnough(PqlField field)
    {
        if (field == PqlFields.Passed || field == PqlFields.Played) return $"not {field.Name}";
        if (field == PqlFields.Bpm) return "bpm 180-200";
        if (field != PqlFields.Version) return null;
        var values = context.Mixes.VersionsOf(context.Mixes.Newest);
        return values.All.Reverse().Select(name => (Name: name, Short: string.Join('.', name.Split('.').Take(2))))
            .FirstOrDefault(version => version.Short != version.Name && values.Find(version.Short) == version.Name).Short;
    }

    private PqlHelpInside LookInside(PqlField field)
    {
        var start = StartOf(field);
        var signs = Ask(start);
        var values = field.Kind == PqlKind.YesNo ? null : Ask(PqlPhrases.Put(start.Text, start.Caret, start.Caret,
            PqlOps.Written[PqlOp.Is]));
        return new PqlHelpInside(context.All.Count - context.LackingOf(field), context.All.Count, ExampleOf(field),
            PqlFieldHelp.Of(field).OtherWords, signs with { Lit = null },
            values is { Groups.Count: > 0 } ? values with { Lit = null } : null) { IsEnough = WhatIsEnough(field) };
    }

    private PqlHelpOffers Ask(PqlTake at)
    {
        return PqlLister.At(context, at.Text, at.Caret, question with { IsFinger = true, Open = [], Asked = PqlWish.WhatFits })
            .Offers;
    }

    private PqlTake StartOf(PqlField field)
    {
        var start = $"{field.Name} ";
        if (question.Caret is { } asked && context.Read(text) is { IsTooLong: false } read)
        {
            var caret = Math.Clamp(asked, 0, text.Length);
            var place = PqlReader.CaretIn(read.Source!, caret, context.Words, context.ReadsThePlayer);
            if (place.StartsACondition)
            {
                var from = caret - text[..caret].Reverse()
                    .TakeWhile(letter => PqlText.IsLetterOrNumber(letter) || letter == '_').Count();
                return PqlPhrases.Put(text, from, caret, field.Name);
            }
        }

        var joined = PqlPhrases.Join(context, text, start);
        return new PqlTake(joined, joined.Length);
    }

    private PqlHelpExample? ExampleOf(PqlField field)
    {
        var charts = context.Mixes.Charts;
        var known = context.Known(field);
        if (field.AboutThePlayer) known = known.And(context.Known(PqlFields.RecordedDays));
        var order = Enumerable.Range(0, charts.Count).Where(known.Holds)
            .OrderBy(chart => !IsTheExample(chart))
            .ThenBy(chart => charts[chart].Chart.Song.Name.ToString(), StringComparer.Ordinal)
            .ThenBy(FolderOf);
        if (order.Cast<int?>().FirstOrDefault() is not { } first) return null;
        var song = charts[first].Chart.Song.Name;
        if (field == PqlFields.Level)
            return new PqlHelpExample(song, Enumerable.Range(0, charts.Count)
                .Where(chart => context.All.Holds(chart) && charts[chart].Chart.Song.Name == song).OrderBy(FolderOf)
                .Select(LevelOf).Distinct().ToArray(), null);

        var values = field == PqlFields.EverLevel ? LevelsOfTheLifeOf(first)
            : field.SpanOf != null ? NumbersOf(field, first) : NamesOf(field, first);
        return new PqlHelpExample(song, [LevelOf(first)],
            new PqlAsks(field.Name, PqlOps.Written[PqlOp.In],
                values.Select(value => PqlInWords.Of(field, value)).ToArray()));

        bool IsTheExample(int chart)
        {
            return FolderOf(chart) == (PqlSide.Single, AnExampleLevel) &&
                   charts[chart].Chart.Song.Name.ToString() == AnExampleSong;
        }
    }

    private (PqlSide Side, int? Number) FolderOf(int chart)
    {
        var level = PqlLife.ByNumber(context.Mixes.Charts[chart].Chart);
        return (level.Side, level.Number);
    }

    private string LevelOf(int chart)
    {
        var known = context.Mixes.Charts[chart].Chart;
        return context.OffersEveryMix && known.Slot != null
            ? known.DifficultyDisplay
            : PqlLife.ByNumber(known).ToString();
    }

    private IReadOnlyList<PqlValue> LevelsOfTheLifeOf(int chart)
    {
        return context.Mixes.Charts[chart].Life.Select(PqlLife.LevelOf).OfType<PqlLevel>().Distinct()
            .Select(level => new PqlValue(PqlAtom.Of(level))).ToArray();
    }

    private IReadOnlyList<PqlValue> NumbersOf(PqlField field, int chart)
    {
        var column = context.Column(field);
        var (low, high) = (PqlAtom.Of((decimal)column.Low(chart)), PqlAtom.Of((decimal)column.High(chart)));
        return [new PqlValue(low, low == high ? null : high)];
    }

    private IReadOnlyList<PqlValue> NamesOf(PqlField field, int chart)
    {
        var row = new PqlRow(context.Mixes.Charts[chart], PqlPlayer.Nobody);
        if (!context.OffersEveryMix && field.CreditOf?.Invoke(row) is { } credit) return [context.ValueOf(field, credit)];
        var names = field.AboutThePlayer
            ? (field.Values?.All ?? [PqlFields.Yes, PqlFields.No])
            .Where(name => context.Column(field).ChartsCalled(PqlText.Same(name)).Contains(chart))
            : field.NamesOf!(row)!;
        var values = names.Select(name => context.ValueOf(field, name)).ToArray();
        return field.HoldsMixes && values.Length > 1 ? [new PqlValue(values[0].First, values[^1].First)] : values;
    }
}
