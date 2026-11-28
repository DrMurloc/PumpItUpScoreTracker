using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public readonly record struct GradeProgress(
    PhoenixLetterGrade Grade,
    PhoenixLetterGrade? NextGrade,
    int PointsIntoGrade,
    int PointsToNext)
{
    public int GradeWidth => PointsIntoGrade + PointsToNext;

    public double ShareThrough => PointsIntoGrade / (double)GradeWidth;

    public bool IsPerfectGame => PointsToNext == 0;

    public static GradeProgress Of(PhoenixScore score, MixEnum mix)
    {
        var grade = score.LetterGradeFor(mix);
        var floor = (int)grade.GetMinimumScoreFor(mix);
        var reachesForPerfectGame = (int)grade.GetMaximumScoreFor(mix) == (int)PhoenixScore.Max;
        var line = reachesForPerfectGame ? (int)PhoenixScore.Max : (int)grade.GetMaximumScoreFor(mix) + 1;
        PhoenixLetterGrade? next = reachesForPerfectGame ? null : PhoenixScore.From(line).LetterGradeFor(mix);

        return new GradeProgress(grade, next, (int)score - floor, line - (int)score);
    }
}
