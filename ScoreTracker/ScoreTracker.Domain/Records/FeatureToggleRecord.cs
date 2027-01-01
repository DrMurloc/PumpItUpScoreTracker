using ScoreTracker.Domain.Models;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record FeatureToggleRecord(FeatureToggle Toggle, FeatureState State, DateTimeOffset? ChangedAt)
{
    public bool IsLive => State == FeatureState.Live;
}
