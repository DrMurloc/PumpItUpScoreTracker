using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record SeasonRecord(SeasonId Id, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt,
    DateTimeOffset? SealedAt, bool IsBalanced)
{
    public bool IsSealed => SealedAt != null;

    public bool Holds(DateTimeOffset at)
    {
        return at >= StartsAt && at <= EndsAt;
    }
}
