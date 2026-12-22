using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Domain;

internal sealed record DailyStepPlacing(Guid UserId, Guid ChartId, DateTimeOffset ForDate, bool IsLimbo, int Place,
    PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken, double CompetitiveLevel, ChallengeEntrySource Source);
