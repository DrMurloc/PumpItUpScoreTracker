using ScoreTracker.Domain.Models;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record FeatureStateSetEvent(FeatureToggle Toggle);
