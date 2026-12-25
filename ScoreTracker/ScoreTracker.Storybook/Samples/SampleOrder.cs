using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public static class SampleOrder
{
    public static ChartItem[] By(this IEnumerable<ChartItem> charts, SortBy sort, IReadOnlyList<Column<ChartItem>> columns)
    {
        Func<ChartItem, object?> number = sort.Name switch
        {
            "Chart" => item => item.Chart.Song.Name, "Score" => item => item.Score?.Number, "PUMBILITY" => item => SampleScores.Of(item.Chart).Worth, _ => columns.First(column => column.Title == sort.Name).SortKey!
        };
        return (sort.Down ? charts.OrderByDescending(number) : charts.OrderBy(number)).ToArray();
    }
}
