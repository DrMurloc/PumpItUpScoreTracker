using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Events;

[ExcludeFromCodeCoverage]
public sealed record JudgedPlaysRecordedEvent(
    Guid UserId,
    MixEnum Mix,
    IReadOnlyList<JudgedPlaysRecordedEvent.JudgedPlay> Plays)
{
    [ExcludeFromCodeCoverage]
    public sealed record JudgedPlay(
        Guid ChartId,
        PhoenixScore Score,
        PhoenixPlate? Plate,
        bool IsBroken,
        DateTimeOffset PlayedAt);
}
