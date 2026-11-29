using ScoreTracker.SharedKernel.Models;
﻿using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix;

public sealed class PhoenixDifficultyTitle : PhoenixTitle
{
    public PhoenixDifficultyTitle(Name name, DifficultyLevel level, int ratingRequired, Name? tier = null) : base(name,
        $"Get {ratingRequired} Rating on {level}s ({level.BaseRating} per AA)", "Difficulty", ratingRequired)
    {
        Level = level;
        RequiredRating = ratingRequired;
        Tier = tier;
    }

    public DifficultyLevel Level { get; }
    public int RequiredRating { get; }

    public Name? Tier { get; }
    public override bool PopulatesFromDatabase => false;

    public override double CompletionProgress(Chart chart, RecordedPhoenixScore attempt)
    {
        if (chart.Level != Level || attempt.IsBroken || attempt.Score == null) return 0;
        return chart.Level.BaseRating * attempt.Score.Value.LetterGradeFor(chart.Mix).GetModifier();
    }
}