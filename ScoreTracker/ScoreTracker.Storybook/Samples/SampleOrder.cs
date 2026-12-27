using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleOrder
{
    public static readonly IReadOnlyList<Choice<string>> All =
    [
        new("PUMBILITY", "PUMBILITY"), new("Score", "Score"), new("Level", "Level") { Down = "hardest first", Up = "easiest first" }, new("Length", "Length") { Down = "longest first", Up = "shortest first" },
        new("Popularity", "Popularity") { Up = "most played first", Down = "least played first", StartsUp = true }, new("Chart", "Song") { Up = "A to Z", Down = "Z to A", StartsUp = true }
    ];

    public static Choice<string>[] Of(params string[] names) => names.Select(name => All.Single(order => order.Value == name)).ToArray();

    public static ChartItem[] By(this IEnumerable<ChartItem> charts, SortBy sort, IReadOnlyList<Column<ChartItem>> columns)
    {
        Func<ChartItem, object?> number = sort.Name switch
        {
            "Chart" => item => $"{item.Chart.Song.Name}", "Score" => item => item.Score?.Number, "PUMBILITY" => item => SampleScores.Of(item.Chart).Worth, "Level" => item => (int)item.Chart.Level, _ => columns.First(column => column.Title == sort.Name).SortKey!
        };
        return (sort.Down ? charts.OrderByDescending(number) : charts.OrderBy(number)).ToArray();
    }
}
