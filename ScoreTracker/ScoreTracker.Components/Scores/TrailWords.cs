using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

internal static class TrailWords
{
    public static string Mixes(IEnumerable<MixEnum> mixes, IStringLocalizer l)
    {
        var names = mixes.Select(mix => mix.GetShortName()).ToArray();
        return names.Length < 2 ? string.Concat(names) : l["{0} and {1}", string.Join(", ", names[..^1]), names[^1]];
    }

    public static string OnlyOn(IEnumerable<TrailStop> stops, IStringLocalizer l) => l["Only on {0}", Mixes(stops.Select(stop => stop.Mix), l)];

    public static string On(MixEnum mix, IStringLocalizer l) => l["Charts: On {0}", mix.GetShortName()];

    public static string NotOn(MixEnum mix, IStringLocalizer l) => l["Not on {0}", mix.GetShortName()];

    public static string OldScale(IStringLocalizer l) => l["Old scale"];

    public static string Drawing(IStringLocalizer l) => l["Its charts through the mixes"];

    public static string Column(IStringLocalizer l) => l["Through the mixes"];

    public static string OfARow(Trail chart, TrailStop shown, IStringLocalizer l)
    {
        var name = shown.Mix.HasTheOldScale() ? ThenOf(chart.Chart, shown, l) : Bubble.AloudOf(chart.AsItWas(shown), shown.Mix, l);
        return Credits.Known(chart.Chart.StepArtist) is { } steps ? l["{0}, steps by {1}. {2}", name, steps, chart.InWords(l)] : $"{name}. {chart.InWords(l)}";
    }

    public static string ThenOf(Chart chart, TrailStop stop, IStringLocalizer l) => $"{stop.Slot?.GetName() ?? SideOf(chart.Type, l)} {stop.Level}";

    public static string SideOf(ChartType type, IStringLocalizer l) => type switch
    {
        ChartType.Double => l["Double"],
        ChartType.HalfDouble => l["Half-Double"],
        ChartType.SinglePerformance => l["Single Perf."],
        ChartType.DoublePerformance => l["Double Perf."],
        ChartType.CoOp => l["Library: Co-op"],
        _ => l["Single"]
    };

    public static string BestOf(TrailStop stop, IStringLocalizer l)
    {
        var best = new DrawnBest(stop);
        var words = best.Number?.ToString("N0") ?? best.Letter?.GetName();
        return words == null ? l["{0} on {1}", best.IsPassed ? l["Passed"] : l["Broken"], stop.Mix.GetShortName()]
            : best.IsPassed ? l["{0} on {1}", words, stop.Mix.GetShortName()]
            : l["{0}, broken, on {1}", words, stop.Mix.GetShortName()];
    }

    public static string From(MixEnum debut, MixEnum mix, IStringLocalizer l) => debut == mix ? l["Charts: New"] : l["Charts: From {0}", debut.GetShortName()];
}
