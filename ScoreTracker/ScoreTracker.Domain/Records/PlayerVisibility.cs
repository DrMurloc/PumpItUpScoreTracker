using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record PlayerVisibility(
    bool CanView,
    bool IsYou,
    bool IsPublic,
    bool IsYourRival,
    IReadOnlyList<Name> SharedCommunities)
{
    public static PlayerVisibility Hidden { get; } = new(false, false, false, false, Array.Empty<Name>());

    public static PlayerVisibility PublicOnly { get; } = new(true, false, true, false, Array.Empty<Name>());
}
