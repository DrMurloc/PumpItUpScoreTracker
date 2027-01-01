using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

public static class OldLevel
{
    public static string InWords(Chart chart, IStringLocalizer l) => TrailWords.ThenOf(chart, new TrailStop(chart.Mix, chart.Level) { Slot = chart.Slot }, l);
}
