using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.Songs;

public static class MixLinks
{
    public static string ToCharts(MixEnum mix, MixEnum inView, string? filter = null)
    {
        return (ChartListAddress.Empty with { Mixes = mix == inView ? null : [mix], Filter = filter }).Written;
    }

    public static string ToSongs(MixEnum mix, MixEnum inView)
    {
        return (ChartListAddress.Empty with { Of = Listed.Songs, Mixes = mix == inView ? null : [mix] }).Written;
    }
}
