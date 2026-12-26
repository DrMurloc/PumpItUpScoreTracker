using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record PostedPlaysRecordedEvent(
    Guid UserId,
    MixEnum Mix,
    IReadOnlyList<PostedPlaysRecordedEvent.PostedPlay> Plays)
{
    [ExcludeFromCodeCoverage]
    public sealed record PostedPlay(
        Guid ChartId,
        PhoenixScore Score,
        PhoenixPlate? Plate,
        bool IsBroken,
        DateTimeOffset PlayedAt);
}
