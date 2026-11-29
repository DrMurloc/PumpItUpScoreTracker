using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.ScoreLedger.Domain;

internal static class ScoreChangeAssembler
{
    public static PlayerScoresUpdatedEvent.ScoreChange[] Build(PendingScoreBatch batch,
        IReadOnlyDictionary<Guid, RecordedPhoenixScore> bests)
    {
        return batch.NewChartIds.Concat(batch.UpscoredChartIds.Keys).ToHashSet()
            .Select(chartId =>
            {
                var best = bests.GetValueOrDefault(chartId);
                return new PlayerScoresUpdatedEvent.ScoreChange(
                    chartId,
                    IsNewPass: !batch.UpscoredChartIds.ContainsKey(chartId),
                    OldScore: batch.UpscoredChartIds.TryGetValue(chartId, out var old) ? old : null,
                    NewScore: best?.Score,
                    Plate: best?.Plate?.ToString(),
                    IsBroken: best?.IsBroken ?? false);
            })
            .ToArray();
    }
}
