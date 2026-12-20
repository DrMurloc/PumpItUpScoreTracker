using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

public sealed record FolderLevelRecord(
    MixEnum Mix,
    ChartType Type,
    DifficultyLevel Level,
    int Size,
    int Played,
    int AverageScore,
    int TierScore = 0)
{
    public string Folder => $"{Type.GetShortHand()}{(int)Level}";

    public int CompletionPercent => Size == 0 ? 0 : (int)Math.Floor(100.0 * Played / Size);

    public int Tier => FolderCompletionTier.For(CompletionPercent);

    public bool IsLamped => Size > 0 && Played >= Size;

    public PhoenixLetterGrade? Grade =>
        Tier <= 0 || TierScore <= 0 ? null : PhoenixScore.From(TierScore).LetterGradeFor(Mix);

    public static FolderLevelRecord For(MixEnum mix, ChartType type, DifficultyLevel level,
        IEnumerable<Chart> folderCharts, IReadOnlyDictionary<Guid, int> passedScores)
    {
        var charts = folderCharts as IReadOnlyCollection<Chart> ?? folderCharts.ToArray();
        var scores = charts
            .Select(c => passedScores.TryGetValue(c.Id, out var score) ? score : (int?)null)
            .Where(s => s != null)
            .Select(s => s!.Value)
            .OrderByDescending(s => s)
            .ToArray();

        var average = scores.Length == 0
            ? 0
            : (int)Math.Round(scores.Sum(s => (long)s) / (double)scores.Length, MidpointRounding.AwayFromZero);
        return new FolderLevelRecord(mix, type, level, charts.Count, scores.Length, average,
            ScoreAtTier(charts.Count, scores));
    }

    private static int ScoreAtTier(int size, IReadOnlyList<int> scoresDescending)
    {
        if (size <= 0 || scoresDescending.Count == 0) return 0;
        var tier = FolderCompletionTier.For((int)Math.Floor(100.0 * scoresDescending.Count / size));
        if (tier <= 0) return 0;
        var position = (int)Math.Ceiling(tier / 100.0 * size);
        return scoresDescending[Math.Min(position, scoresDescending.Count) - 1];
    }

    public static IReadOnlyDictionary<Guid, int> PassedScores(IEnumerable<RecordedPhoenixScore> bests) =>
        bests
            .Where(b => b.Score != null && !b.IsBroken)
            .GroupBy(b => b.ChartId)
            .ToDictionary(g => g.Key, g => (int)g.Max(b => b.Score!.Value));
}
