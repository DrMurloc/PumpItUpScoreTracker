using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TitleRarityRecord(IReadOnlyDictionary<Name, int> Holders, int TrackedPlayers)
{
    public double ShareOf(Name title)
    {
        if (TrackedPlayers <= 0) return 0;
        return Holders.TryGetValue(title, out var count) ? count / (double)TrackedPlayers : 0;
    }
}
