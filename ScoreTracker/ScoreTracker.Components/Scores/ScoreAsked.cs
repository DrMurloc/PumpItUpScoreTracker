using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed record ScoreAsked(ScoreEntry? Before, ScoreKeep Keep, bool KeepsThePass, bool IsBroken, bool IsBusy, Action<TypedScore> Hear, EventCallback Refill)
{
    public ScoreStands? Stands { get; init; }
}
