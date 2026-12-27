using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class ChartStates
{
    public static string? Slug(this ChartState state) => state switch
    {
        ChartState.ToDo => "todo",
        ChartState.Top50 => "top",
        ChartState.Top50OfItsType => "pool",
        ChartState.Passed => "passed",
        ChartState.PassedElsewhere => "elsewhere",
        ChartState.Played => "played",
        _ => null
    };

    public static string? Picture(this ChartState state) => state switch
    {
        ChartState.ToDo => "bookmark",
        ChartState.Top50 => "star",
        ChartState.Top50OfItsType => "star-outline",
        ChartState.Passed => "check-circle",
        ChartState.PassedElsewhere => "check",
        _ => null
    };

    public static string Words(this ChartState state, IStringLocalizer l) => state switch
    {
        ChartState.ToDo => l["Library: To Do"],
        ChartState.Top50 => l["In your top 50"],
        ChartState.Top50OfItsType => l["In your top 50 of its type"],
        ChartState.Passed => l["Passed"],
        ChartState.PassedElsewhere => l["Passed on another mix"],
        _ => l["Played, not passed"]
    };

    public static string WordsForAll(this ChartState state, IStringLocalizer l) => state switch
    {
        ChartState.ToDo => l["All of these are on your To Do list"],
        ChartState.Top50 => l["All of these are in your top 50"],
        ChartState.Top50OfItsType => l["All of these are in your top 50 of their type"],
        ChartState.Passed => l["You’ve passed all of these"],
        ChartState.PassedElsewhere => l["You’ve passed all of these on another mix"],
        _ => l["You’ve played all of these and passed none"]
    };

    public static IEnumerable<ChartState> News(this ChartItem item)
    {
        var said = item.List?.Said ?? [];
        var isTheRestSaid = said.Any(state => state != ChartState.ToDo);
        return item.IsTheirs ? [] : item.Yours.Where(state => state != ChartState.None && !said.Contains(state) && (state == ChartState.ToDo || !isTheRestSaid)).Order();
    }
}
