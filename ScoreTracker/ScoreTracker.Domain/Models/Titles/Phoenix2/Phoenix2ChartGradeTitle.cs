using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public sealed class Phoenix2ChartGradeTitle : PhoenixTitle, ISpecificChartTitle
{
    private readonly ChartType _chartType;
    private readonly DifficultyLevel _level;
    private readonly PhoenixLetterGrade _minimumGrade;

    public Phoenix2ChartGradeTitle(Name name, Name category, Name songName, ChartType chartType,
        DifficultyLevel level, PhoenixLetterGrade minimumGrade) : base(name,
        $"{songName} {chartType.GetShortHand()}{(int)level} — {minimumGrade.GetName()} or better", category, 1)
    {
        SongName = songName;
        _chartType = chartType;
        _level = level;
        _minimumGrade = minimumGrade;
    }

    public Name SongName { get; }

    public PhoenixLetterGrade? MinimumGrade => _minimumGrade;

    public override bool PopulatesFromDatabase => false;

    public override double CompletionProgress(Chart chart, RecordedPhoenixScore attempt)
    {
        return AppliesToChart(chart) && !attempt.IsBroken && attempt.Score != null &&
               attempt.Score.Value.LetterGradeFor(MixEnum.Phoenix2) >= _minimumGrade
            ? 1
            : 0;
    }

    public bool AppliesToChart(Chart chart)
    {
        return chart.Song.Name == SongName && _chartType == chart.Type && _level == chart.Level;
    }
}
