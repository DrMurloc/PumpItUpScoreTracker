using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class ChartWords
{
    public static string After(ChartItem item, ChartState state, bool saysItIsPicked, IStringLocalizer l) =>
        string.Concat(Of(item, state, saysItIsPicked, l).Select(words => $", {words}"));

    public static IEnumerable<string> Of(ChartItem item, ChartState state, bool saysItIsPicked, IStringLocalizer l)
    {
        yield return Bubble.Of(item.Chart, item.Mix).Aloud(l);
        if (state != ChartState.None) yield return state.Words(l);
        if (item.Picked && !saysItIsPicked) yield return l["Library: Picked"];
        if (item.Off) yield return l["Library: Off"];
        if (item.List?.Also is { } also) yield return also;
    }
}
