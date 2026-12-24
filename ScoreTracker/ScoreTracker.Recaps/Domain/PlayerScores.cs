using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain;

internal sealed record PlayerScores(
    IReadOnlyDictionary<MixEnum, PlayerOnMix> Mixes,
    IReadOnlyList<KeptRecord> OlderMixes,
    IReadOnlyDictionary<Guid, int?> PassedOnPhoenixBefore,
    bool HasAScoreInTheTime)
{
    public bool HasARecap => HasAScoreInTheTime && HasPassedAChart;

    private bool HasPassedAChart => Mixes.Values.Any(mix => mix.PassedCharts.Count > 0)
                                    || OlderMixes.Any(record => !record.IsBroken)
                                    || PassedOnPhoenixBefore.Count > 0;
}
