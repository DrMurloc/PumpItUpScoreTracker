using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Services;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record SavedScore(ScoreEntry Now)
{
    public double? Worth { get; private init; }

    public double? Gain { get; private init; }

    public PeerStanding? Standing { get; private init; }

    public GradeGoal? Reached { get; private init; }

    public GradeGoal? Next { get; private init; }

    public static SavedScore Of(ScoreEntry typed, OpenedChart opened, BestAmongOthers? before)
    {
        var (now, after) = (ScoreEntries.Of(opened.Best.Value) ?? typed, opened.AmongOthers.Value);
        var aim = ShownGoals.Named(before?.Goals, opened.Aim);
        var next = after?.Goals is { Way: GoalWay.Up } goals ? ShownGoals.Named(goals, opened.Aim) ?? goals.Picked : null;
        return new SavedScore(now)
        {
            Worth = after?.Worth?.Pumbility,
            Gain = before == null || after == null ? null : before.LeftToGain - after.LeftToGain,
            Standing = after?.Standing,
            Reached = aim != null && !now.Result.IsBroken && now.Number >= aim.Score ? ShownGoals.Of(aim) : null,
            Next = next == null ? null : ShownGoals.Of(next)
        };
    }
}
