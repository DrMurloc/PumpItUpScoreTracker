using ScoreTracker.Components;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.SessionsPage;

internal static class StageEnds
{
    public static StageEnd Of(RecentSessionsPage.ScoreEventRecord play, Chart chart)
    {
        var cause = new StageBreakCause(play.IsNonLifebarBreak, PhoenixPlateHelperMethods.TryParse(play.PassPlate), PhoenixLetterGradeHelperMethods.TryParse(play.PassGrade), play.IsWalkOff);
        var judged = play.IsWalkOff && play.JudgedNotes is { } notes ? Math.Max(1, notes - StageBreakCauseSolver.WalkOffMissFloor) : play.JudgedNotes;
        return new StageEnd(StageBreakProgress.PercentIn(judged, chart.NoteCount), cause) { MaybeTheOtherPad = chart.Type.Category() == ChartTypeCategory.Single };
    }
}
