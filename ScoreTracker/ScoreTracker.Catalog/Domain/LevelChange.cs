using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain;

internal static class LevelChange
{
    public static int? Between(Chart was, Chart now)
    {
        return now.Type == ChartType.CoOp || was.Slot != now.Slot || !AreOnOneScale(was.Mix, now.Mix) ? null : now.Level - was.Level;
    }

    public static bool AreOnOneScale(MixEnum one, MixEnum other)
    {
        return one.HasTheOldScale() == other.HasTheOldScale();
    }
}
