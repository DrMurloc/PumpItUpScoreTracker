namespace ScoreTracker.PlayerProgress.Contracts;

public static class FolderCompletionTier
{
    public const int Lamp = 100;

    public static readonly IReadOnlyList<int> All = new[] { 20, 40, 60, 80, Lamp };

    public static int For(int completionPercent)
    {
        var reached = 0;
        foreach (var tier in All)
            if (completionPercent >= tier)
                reached = tier;
        return reached;
    }
}
