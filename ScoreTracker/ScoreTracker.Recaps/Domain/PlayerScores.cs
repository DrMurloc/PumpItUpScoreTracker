using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal sealed record PlayerScores(
    IReadOnlyDictionary<MixEnum, PlayerOnMix> Mixes,
    IReadOnlyList<KeptRecord> OlderMixes,
    IReadOnlyDictionary<Guid, int?> PassedOnPhoenixBefore,
    bool HasAScoreInTheTime)
{
    public bool HasARecap => HasAScoreInTheTime && HasPassedAChart;

    public bool HasPassedAChart => Mixes.Values.Any(mix => mix.PassedCharts.Count > 0)
                                    || OlderMixes.Any(record => !record.IsBroken)
                                    || PassedOnPhoenixBefore.Count > 0;

    public IEnumerable<KeptRecord> OnOlderMixesIn(RecapEdition edition)
    {
        return OlderMixes.Where(record => edition.Covers(record.RecordedAt));
    }
}
