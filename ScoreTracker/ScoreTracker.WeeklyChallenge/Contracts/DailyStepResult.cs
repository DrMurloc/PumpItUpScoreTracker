using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts
{
    [ExcludeFromCodeCoverage]
    public sealed record DailyStepResult(int Place, Guid UserId, PhoenixScore Score, PhoenixPlate? Plate,
        bool IsBroken);
}
