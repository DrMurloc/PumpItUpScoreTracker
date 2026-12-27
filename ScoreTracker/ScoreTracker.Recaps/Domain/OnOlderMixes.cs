using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal static class OnOlderMixes
{
    public static IReadOnlyList<PlayerOnMix> Of(IEnumerable<KeptRecord> records,
        IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> charts)
    {
        return records.Where(record => charts[record.Mix].ContainsKey(record.ChartId)).GroupBy(record => record.Mix)
            .Select(mix => new PlayerOnMix(mix.Key, mix.Select(record => new RecapPlay(charts[mix.Key][record.ChartId],
                record.RecordedAt, false, null, null, record.IsBroken, false, false, false, null)), new Dictionary<Guid, PassedChart>()))
            .ToArray();
    }
}
