using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RecordObservedPlaysCommand(
    Guid UserId,
    MixEnum Mix,
    string Source,
    Guid? SessionId,
    IReadOnlyList<RecordObservedPlaysCommand.ObservedPlay> Plays,
    bool IncludeBroken = true) : IRequest
{
    [ExcludeFromCodeCoverage]
    public sealed record ObservedPlay(
        Guid ChartId,
        PhoenixScore? Score,
        PhoenixPlate? Plate,
        bool IsBroken,
        DateTimeOffset PlayedAt,
        JudgementCounts? Judgements,
        bool IsStageBroken = false);
}
