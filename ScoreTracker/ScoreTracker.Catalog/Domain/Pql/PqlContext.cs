using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlContext
{
    private readonly CancellationToken _cancellation;
    private readonly PqlEngine _engine;
    private readonly Dictionary<string, PqlChartSet> _found = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PqlReading> _read = new(StringComparer.Ordinal);

    public PqlContext(PqlMix mix, PqlPlayer player, bool isSignedIn, bool offersEveryMix,
        IReadOnlyList<PqlReadersWord> readersWords, CancellationToken cancellation)
    {
        Mix = mix;
        Words = offersEveryMix ? mix.Words : mix.WordsBeforeEveryMix;
        IsSignedIn = isSignedIn;
        ReadersWords = readersWords.Where(word => PqlFields.ByName.ContainsKey(word.Field))
            .ToDictionary(word => PqlFields.ByName[word.Field]);
        Fields = mix.Fields.Where(field => (isSignedIn || !field.AboutThePlayer) && Words.Offers(field) &&
                                           (offersEveryMix || field != PqlFields.ScoringLevel || !mix.Mix.UsesLegacyScoring()))
            .ToArray();
        OldNames = offersEveryMix ? mix.OldLevels.Select(level => level.Name).Distinct().ToArray() : [];
        _cancellation = cancellation;
        _engine = new PqlEngine(mix, player);
        Meanings = new PqlMeanings(this);
    }

    public PqlMix Mix { get; }

    public PqlWords Words { get; }

    public bool OffersEveryMix => Words.OffersEveryMix;

    public bool IsSignedIn { get; }

    public IReadOnlyList<PqlField> Fields { get; }

    public IReadOnlyList<LegacySlot> OldNames { get; }

    public IReadOnlyDictionary<PqlField, PqlReadersWord> ReadersWords { get; }

    public PqlMeanings Meanings { get; }

    public PqlChartSet All => _engine.All;

    public PqlReading Read(string text)
    {
        _cancellation.ThrowIfCancellationRequested();
        return _read.TryGetValue(text, out var read)
            ? read
            : _read[text] = PqlReader.Read(text, Words, IsSignedIn);
    }

    public PqlChartSet Find(PqlCondition condition)
    {
        var key = PqlWriter.Write(condition);
        return _found.TryGetValue(key, out var charts) ? charts : _found[key] = _engine.Find(condition);
    }

    public PqlChartSet Find(PqlNode? node, Func<PqlCondition, PqlChartSet>? each = null)
    {
        return _engine.Find(node, each ?? Find);
    }

    public PqlChartSet FindTheFinishedPart(string text)
    {
        return Find(PqlTree.WithoutTheUnread(Read(text).Tree));
    }

    public int? CountOf(string text)
    {
        var read = Read(text);
        return read.IsFine ? Find(read.Tree).Count : null;
    }

    public PqlChartSet Known(PqlField field)
    {
        return field.Kind == PqlKind.Level ? All : _engine.Column(field).Known;
    }

    public PqlColumn Column(PqlField field)
    {
        return _engine.Column(field);
    }

    public int LackingOf(PqlField field)
    {
        return All.Count - Known(field).Count;
    }

    public PqlValue ValueOf(PqlField field, string name)
    {
        return new PqlValue(Words.Called(field, name));
    }

    public PqlHelpMend Mend(PqlMendWords words, string pql, string text)
    {
        var tidy = PqlWriter.Tidy(new PqlSource(text, Words));
        return new PqlHelpMend(words, pql, tidy, CountOf(tidy));
    }
}
