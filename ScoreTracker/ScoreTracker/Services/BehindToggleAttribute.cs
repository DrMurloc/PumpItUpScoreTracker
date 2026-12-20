using ScoreTracker.Domain.Models;

namespace ScoreTracker.Web.Services;

[AttributeUsage(AttributeTargets.Class)]
public sealed class BehindToggleAttribute(FeatureToggle toggle) : Attribute
{
    public FeatureToggle Toggle { get; } = toggle;
}
