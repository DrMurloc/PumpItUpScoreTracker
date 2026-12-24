using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

public static class RecapEditions
{
    public static readonly RecapEdition Year2026 = new("2026",
        new DateTimeOffset(2026, 1, 1, 5, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 1, 1, 5, 0, 0, TimeSpan.Zero),
        new[] { MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise, MixEnum.RiseArcade },
        new DateTimeOffset(2027, 2, 1, 12, 0, 0, TimeSpan.Zero),
        FeatureToggle.Recap2026);

    public static readonly IReadOnlyList<RecapEdition> All = new[] { Year2026 };
}
