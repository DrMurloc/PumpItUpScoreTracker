using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;

namespace ScoreTracker.Catalog.Domain.Pql;

internal sealed class PqlQuestion
{
    private readonly string _kept;
    private readonly IReadOnlyList<PqlCondition> _leftOut;
    private readonly PqlMixes _mixes;
    private readonly PqlNode? _tree;

    private PqlQuestion(PqlMixes mixes, PqlReading read, bool isSignedIn)
    {
        _mixes = mixes;
        _kept = read.Kept;
        Mistake = read.Mistakes.FirstOrDefault();
        _leftOut = PqlTree.ConditionsOf(read.Tree).Where(condition => !isSignedIn && condition.Field.AboutThePlayer)
            .ToArray();
        _tree = PqlTree.Keep(read.Tree, condition => !_leftOut.Contains(condition));
    }

    public FilterMistake? Mistake { get; }

    public IReadOnlyCollection<PqlField> Fields =>
        PqlTree.ConditionsOf(_tree).Select(condition => condition.Field).ToHashSet();

    public static PqlQuestion Of(FindChartsQuery asked, PqlMixes mixes)
    {
        var isSignedIn = asked.UserId != null;
        return new PqlQuestion(mixes,
            PqlReader.Read(asked.Filter, mixes.Words, isSignedIn || !asked.NeedsThePlayer), isSignedIn);
    }

    public FoundCharts Answer(PqlPlayer player)
    {
        var found = new PqlEngine(_mixes, player).Find(_tree);
        return new FoundCharts(
            _mixes.Charts.Where((_, chart) => found.Holds(chart)).Select(chart => chart.Chart).ToArray(),
            PqlLevels.NamedBy(_tree, _mixes), _kept, null)
        {
            LeftOut = _leftOut.Select(condition => new LeftOutOfAFilter(condition.Field.Name, PqlWriter.Write(condition)))
                .ToArray()
        };
    }
}
