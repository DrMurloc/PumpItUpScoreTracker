using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Domain;

internal static class FolderLevelCalculator
{
    public static IReadOnlyList<FolderLevelRecord> Compute(MixEnum mix, IEnumerable<Chart> charts,
        IReadOnlyDictionary<Guid, int> scoresByChart)
    {
        return charts
            .GroupBy(c => (c.Type, Level: (int)c.Level))
            .Select(folder => FolderLevelRecord.For(mix, folder.Key.Type,
                DifficultyLevel.From(folder.Key.Level), folder.ToArray(), scoresByChart))
            .ToArray();
    }

    public static FolderLevelRecord? ComputeOne(MixEnum mix, ChartType type, DifficultyLevel level,
        IEnumerable<Chart> charts, IReadOnlyDictionary<Guid, int> scoresByChart)
    {
        var folder = charts.Where(c => c.Type == type && (int)c.Level == (int)level).ToArray();
        if (folder.Length == 0) return null;
        return Compute(mix, folder, scoresByChart).SingleOrDefault();
    }

    public static PlayerMilestoneWrite? Diff(FolderLevelRecord? previous, FolderLevelRecord current,
        Guid? sessionId, DateTimeOffset occurredAt)
    {
        if (previous == null) return null;

        var tierMoved = current.Tier > previous.Tier;
        var gradeMoved = current.Grade != null && (previous.Grade == null || current.Grade > previous.Grade);
        if (!tierMoved && !gradeMoved) return null;

        var detail = new FolderProgressDetail(current.Folder, current.Tier, current.Grade,
            tierMoved ? previous.Tier : null,
            gradeMoved ? previous.Grade : null);
        return new PlayerMilestoneWrite(MilestoneKind.FolderProgress, sessionId, occurredAt,
            Detail: detail.Format());
    }

    public static IReadOnlyDictionary<Guid, int> PassedScores(IEnumerable<RecordedPhoenixScore> bests) =>
        FolderLevelRecord.PassedScores(bests);
}
