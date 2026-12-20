using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record DailyStepEntry(Guid UserId, Guid ChartId, PhoenixScore Score, PhoenixPlate? Plate,
    bool IsBroken, double CompetitiveLevel, ChallengeEntrySource Source);
