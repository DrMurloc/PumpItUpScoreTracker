using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public sealed class Phoenix2ChartClearTitle : PhoenixTitle, ISpecificChartTitle
{
    private readonly ChartType _chartType;
    private readonly DifficultyLevel _level;

    public Phoenix2ChartClearTitle(Name name, Name mix, Name songName, ChartType chartType, DifficultyLevel level)
        : base(name, $"Clear {songName} {chartType.GetShortHand()}{(int)level}", "Boss Breaker", 1)
    {
        SongName = songName;
        Mix = mix;
        _chartType = chartType;
        _level = level;
    }

    public Name SongName { get; }

    public PhoenixLetterGrade? MinimumGrade => null;

    public Name Mix { get; }

    public ChartType Type => _chartType;

    public override bool PopulatesFromDatabase => false;

    public override double CompletionProgress(Chart chart, RecordedPhoenixScore attempt)
    {
        return AppliesToChart(chart) && !attempt.IsBroken ? 1 : 0;
    }

    public bool AppliesToChart(Chart chart)
    {
        return chart.Song.Name == SongName && _chartType == chart.Type && _level == chart.Level;
    }
}
