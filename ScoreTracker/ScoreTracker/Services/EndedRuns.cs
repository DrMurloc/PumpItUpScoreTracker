using ScoreTracker.Catalog.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public enum RunEnding
{
    Life,
    WalkOff,
    StagePass
}

public sealed record EndedRun(decimal Time, RunEnding Ending, bool IsViewer, DateTimeOffset? ViewerPlayedAt,
    string? PassPlate, string? PassGrade);

public sealed record EndedRuns(IReadOnlyList<EndedRun> All, int InHardestPart, bool HardestPartIsCrowded,
    decimal? OftenEndAt, decimal? YoursEndedAt)
{
    private const int FewestToSpeakOf = 5;
    private const int FewestInACrowd = 4;
    private const int PercentOfThemInACrowd = 34;
    private const decimal Stretch = 12m;

    public static EndedRuns None { get; } = On(null, Array.Empty<EndedRun>());

    public static IReadOnlyList<EndedRun> Place(ChartStepChartRecord steps, IReadOnlyList<ChartStageBreakRecord> breaks)
    {
        if (!steps.HasMarkers) return Array.Empty<EndedRun>();

        var moments = steps.Rows.Select(row => row.Time).Concat(steps.TickTimes).Order().ToArray();
        return breaks
            .Select(run => (Run: run, Time: BreakPositionSolver.Place(
                run.IsWalkOff ? Math.Max(1, run.Judged - StageBreakCauseSolver.WalkOffMissFloor) : run.Judged,
                moments, steps.NoteCount!.Value)))
            .Where(placed => placed.Time != null)
            .Select(placed => new EndedRun(placed.Time!.Value,
                placed.Run.IsNonLifebarBreak ? RunEnding.StagePass : placed.Run.IsWalkOff ? RunEnding.WalkOff : RunEnding.Life,
                placed.Run.IsViewer, placed.Run.ViewerPlayedAt, placed.Run.PassPlate, placed.Run.PassGrade))
            .ToArray();
    }

    public static EndedRuns On(HardestPart? hardest, IReadOnlyList<EndedRun> runs)
    {
        var inHardest = hardest == null ? 0 : runs.Count(run => run.Time >= hardest.Start && run.Time <= hardest.End);
        var busiest = runs.Select(from => (From: from.Time,
                Ended: runs.Count(run => run.Time >= from.Time && run.Time <= from.Time + Stretch)))
            .OrderByDescending(stretch => stretch.Ended).ThenBy(stretch => stretch.From)
            .FirstOrDefault();

        return new EndedRuns(runs, inHardest, IsCrowd(inHardest),
            !IsCrowd(inHardest) && IsCrowd(busiest.Ended) ? busiest.From : null,
            runs.Where(run => run.IsViewer).MaxBy(run => run.ViewerPlayedAt)?.Time);

        bool IsCrowd(int ended)
        {
            return runs.Count >= FewestToSpeakOf && ended >= FewestInACrowd
                                                 && ended * 100 >= runs.Count * PercentOfThemInACrowd;
        }
    }
}
