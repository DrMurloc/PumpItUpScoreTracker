using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlContext
{
    private readonly CancellationToken _cancellation;
    private readonly Listed _of;
    private readonly PqlChartSet? _people;
    private readonly PqlEngine _engine;
    private readonly Dictionary<string, PqlChartSet> _found = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PqlReading> _read = new(StringComparer.Ordinal);

    public PqlContext(PqlMixes mixes, PqlPlayer player, GetPqlHelpQuery question, CancellationToken cancellation,
        PqlChartSet? among = null, PqlChartSet? people = null)
    {
        (Mixes, Player) = (mixes, player);
        Words = question.OffersEveryMix ? mixes.Words : mixes.WordsBeforeEveryMix;
        IsSignedIn = question.UserId != null;
        LeavesOutThePlayer = !IsSignedIn && !question.NeedsThePlayer;
        ReadersWords = question.Fields.Where(word => PqlFields.ByName.ContainsKey(word.Field))
            .ToDictionary(word => PqlFields.ByName[word.Field]);
        Fields = mixes.Fields.Where(field => (IsSignedIn || !field.AboutThePlayer) && Words.Offers(field) &&
                                             (OffersEveryMix || field != PqlFields.ScoringLevel ||
                                              !mixes.Newest.UsesLegacyScoring())).ToArray();
        (_cancellation, _of, _people) = (cancellation, question.Of, people);
        _engine = new PqlEngine(mixes, player, among);
        Meanings = new PqlMeanings(this);
    }

    public static PqlContext OfEveryMix(PqlMixes mixes, PqlPlayer player, Guid? userId, CancellationToken cancellation,
        Listed of = Listed.Charts, PqlChartSet? people = null)
    {
        return new PqlContext(mixes, player, new GetPqlHelpQuery(mixes.Each, userId, "") { OffersEveryMix = true, Of = of }, cancellation, people: people);
    }

    public PqlMixes Mixes { get; }

    public PqlPlayer Player { get; }

    public PqlWords Words { get; }

    public bool OffersEveryMix => Words.OffersEveryMix;

    public bool IsSignedIn { get; }

    public bool LeavesOutThePlayer { get; }

    public bool ReadsThePlayer => IsSignedIn || LeavesOutThePlayer;

    public IReadOnlyList<PqlField> Fields { get; }

    public IReadOnlyDictionary<PqlField, PqlReadersWord> ReadersWords { get; }

    public PqlMeanings Meanings { get; }

    public PqlChartSet All => _engine.All;

    public int HowMany(PqlChartSet charts)
    {
        return Mixes.Count(_of, charts, _people);
    }

    public int HowManyWithoutTheSearch(PqlChartSet charts)
    {
        return Mixes.Count(_of, charts);
    }

    public PqlReading Read(string text)
    {
        _cancellation.ThrowIfCancellationRequested();
        return _read.TryGetValue(text, out var read)
            ? read
            : _read[text] = PqlReader.Read(text, Words, ReadsThePlayer);
    }

    public PqlChartSet Find(PqlCondition condition)
    {
        var key = PqlWriter.Write(condition);
        return _found.TryGetValue(key, out var charts) ? charts : _found[key] = _engine.Find(condition);
    }

    public PqlChartSet Find(PqlNode? node, Func<PqlCondition, PqlChartSet>? each = null)
    {
        return _engine.Find(WhatCounts(node), each ?? Find);
    }

    public PqlNode? WhatCounts(PqlNode? node)
    {
        return LeavesOutThePlayer ? PqlTree.Keep(node, condition => !condition.Field.AboutThePlayer) : node;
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
        return _engine.Known(field);
    }

    public PqlColumn Column(PqlField field)
    {
        return _engine.Column(field);
    }

    public int CountCalled(PqlField field, string folded)
    {
        return Column(field).ChartsCalled(folded).Count(All.Holds);
    }

    public IReadOnlyList<LegacySlot> OldNamesOf(PqlField field)
    {
        return OffersEveryMix
            ? Mixes.LevelsOf(field).Select(level => level.Side.OldName()).OfType<LegacySlot>().Distinct().ToArray()
            : [];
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
