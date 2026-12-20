using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RecordDailyStepScoreCommand(PhoenixScore Score, PhoenixPlate? Plate,
    MixEnum Mix = MixEnum.Phoenix, bool IsBroken = false) : IRequest;
