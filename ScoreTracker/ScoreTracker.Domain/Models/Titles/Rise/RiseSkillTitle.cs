using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Rise;

public sealed class RiseSkillTitle : PhoenixTitle, ISpecificChartTitle
{
    public RiseSkillTitle(Name name, Name track, Name songName, ChartType chartType, DifficultyLevel level)
        : base(name, $"Clear {songName} {chartType.GetShortHand()}{(int)level}", track, 1)
    {
        SongName = songName;
        Type = chartType;
        Level = level;
    }

    public Name SongName { get; }

    public ChartType Type { get; }

    public DifficultyLevel Level { get; }

    public PhoenixLetterGrade? MinimumGrade => null;

    public override bool PopulatesFromDatabase => false;

    public override double CompletionProgress(Chart chart, RecordedPhoenixScore attempt)
    {
        return AppliesToChart(chart) && !attempt.IsBroken ? 1 : 0;
    }

    public bool AppliesToChart(Chart chart)
    {
        return chart.IsGhost && chart.Song.Name == SongName && chart.Type == Type && chart.Level == Level;
    }
}
