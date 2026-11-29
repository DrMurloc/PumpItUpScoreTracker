using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Tests.Integration.TestData;

[ExcludeFromCodeCoverage]
internal sealed class FixedClock : IDateTimeOffsetAccessor
{
    private readonly DateTimeOffset _now;

    public FixedClock(DateTimeOffset now)
    {
        _now = now;
    }

    public DateTimeOffset Now => _now;
}
