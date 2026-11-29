using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Domain;

internal sealed class ScoreChangeFold
{
    private readonly HashSet<Guid> _newPasses = new();
    private readonly Dictionary<Guid, int> _upscoredFrom = new();

    public IReadOnlyCollection<Guid> NewPasses => _newPasses;
    public IReadOnlyDictionary<Guid, int> UpscoredFrom => _upscoredFrom;

    public bool IsEmpty => _newPasses.Count == 0 && _upscoredFrom.Count == 0;

    public void Add(Guid chartId, ScoreSaveChange change, int? upscoredFrom)
    {
        switch (change)
        {
            case ScoreSaveChange.NewPass:
                _newPasses.Add(chartId);
                _upscoredFrom.Remove(chartId);
                break;
            case ScoreSaveChange.Upscore when upscoredFrom is { } from && !_newPasses.Contains(chartId):
                _upscoredFrom.TryAdd(chartId, from);
                break;
        }
    }

    public void Remove(Guid chartId)
    {
        _newPasses.Remove(chartId);
        _upscoredFrom.Remove(chartId);
    }

    public void Add(ScoreSaveResult save)
    {
        Add(save.ChartId, save.Change, save.UpscoredFrom);
    }

    public void Add(PendingScoreBatch batch)
    {
        foreach (var chartId in batch.NewChartIds) Add(chartId, ScoreSaveChange.NewPass, null);
        foreach (var (chartId, from) in batch.UpscoredChartIds) Add(chartId, ScoreSaveChange.Upscore, from);
    }

    public PendingScoreBatch ToBatch(MixEnum mix, Guid? sessionId)
    {
        return new PendingScoreBatch(mix, _newPasses.ToArray(), new Dictionary<Guid, int>(_upscoredFrom),
            sessionId);
    }
}
