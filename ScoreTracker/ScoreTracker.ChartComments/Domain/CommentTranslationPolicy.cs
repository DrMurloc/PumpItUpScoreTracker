namespace ScoreTracker.ChartComments.Domain;

internal static class CommentTranslationPolicy
{
    public static readonly TimeSpan QueuedPromiseHorizon = TimeSpan.FromDays(3);

    public static bool PromiseStands(DateTimeOffset? translationQueuedAt, DateTimeOffset now)
    {
        return translationQueuedAt != null && now - translationQueuedAt.Value < QueuedPromiseHorizon;
    }
}
