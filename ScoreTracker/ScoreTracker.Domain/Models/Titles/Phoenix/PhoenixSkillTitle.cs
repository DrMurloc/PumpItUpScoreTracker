using ScoreTracker.SharedKernel.Models;
﻿using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models.Titles.Interface;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix;

public sealed class PhoenixSkillTitle : PhoenixTitle, ISpecificChartTitle
{
    private readonly ChartType _chartType;
    private readonly DifficultyLevel _level;

    public PhoenixSkillTitle(Name skill, int skillLevel, Name songName, ChartType chartType, DifficultyLevel level,
        PhoenixLetterGrade letterRequirement = PhoenixLetterGrade.SSS) : base(
        $"[{skill}] Lv.{skillLevel}",
        $"Get {letterRequirement.GetName()} on {songName} {chartType.GetShortHand()}{level}", "Skill",
        990000)
    {
        SongName = songName;
        MinimumGrade = letterRequirement;
        Skill = skill;
        SkillLevel = skillLevel;
        _chartType = chartType;
        _level = level;
        FloorAt(900_000);
        OnRail(skill, skillLevel);
    }

    public Name SongName { get; }

    public PhoenixLetterGrade? MinimumGrade { get; }

    public Name Skill { get; }

    public int SkillLevel { get; }

    public override bool PopulatesFromDatabase => false;


    public override double CompletionProgress(Chart chart, RecordedPhoenixScore attempt)
    {
        if (AppliesToChart(chart) &&
            attempt.Score != null) return attempt.Score.Value;

        return 0;
    }

    public bool AppliesToChart(Chart chart)
    {
        return chart.Song.Name == SongName && _chartType == chart.Type && _level == chart.Level;
    }
}