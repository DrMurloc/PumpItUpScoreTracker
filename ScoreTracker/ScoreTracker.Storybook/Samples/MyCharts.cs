using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook;

public abstract class MyCharts : InTheReadersMix
{
    private readonly Dictionary<string, bool> _toDo = [];

    protected ChartItem Mine(string chart, bool toDo = false)
    {
        var item = SampleScores.On(chart, Mix);
        return _toDo.GetValueOrDefault(chart, toDo) ? item with { Yours = [ChartState.ToDo, .. item.Yours] } : item;
    }

    protected ChartItem WithoutItsBorder(string chart, bool toDo = false)
    {
        var item = Mine(chart, toDo);
        return item with { Yours = item.Yours.Where(state => state == ChartState.ToDo).ToArray() };
    }

    protected EventCallback<bool> Save(string chart) => EventCallback.Factory.Create<bool>(this, on => _toDo[chart] = on);

    protected void SaveToDo(ChartItem item) => _toDo[$"{item.Chart.Song.Name} {item.Chart.DifficultyString}"] = !item.Yours.Contains(ChartState.ToDo);
}
