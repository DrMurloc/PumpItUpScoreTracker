using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record GradeJudgementSpread(
    PhoenixLetterGrade Grade,
    int Plays,
    double PerfectsPer1000,
    double GreatsPer1000,
    double GoodsPer1000,
    double BadsPer1000,
    double MissesPer1000,
    double ComboPer1000,
    int CombosMeasured);
