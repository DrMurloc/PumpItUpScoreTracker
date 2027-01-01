using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public sealed record ChartHome(MixEnum Mix, DifficultyLevel Level, LegacySlot? Slot = null)
{
    public const MixEnum DefaultMix = MixEnum.Phoenix;
}
