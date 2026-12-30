using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartDetails;

public static class ShownGoals
{
    private const string PerfectGame = "PG";

    public static IReadOnlyList<GradeGoal> Of(ChartGoals goals)
    {
        return (goals.Way == GoalWay.Room ? goals.All.Reverse() : goals.All).Select(Of).ToArray();
    }

    public static string IdOf(ChartGoal goal)
    {
        return goal.Player is { } player ? $"@{player.Name}" : goal.Grade?.GetName() ?? PerfectGame;
    }

    public static ChartGoal? Named(ChartGoals? goals, string? id)
    {
        return id == null ? null : goals?.All.FirstOrDefault(goal => IdOf(goal) == id);
    }

    public static GradeGoal Of(ChartGoal goal)
    {
        return new GradeGoal(IdOf(goal), goal.Score)
        {
            Grade = goal.Grade,
            Player = goal.Player is { } player ? new PlayerCard(player.Name) { Picture = player.Avatar?.ToString() } : null,
            Mark = goal.Player switch { null => PlayerMark.None, { IsRival: true } => PlayerMark.Rival, _ => PlayerMark.Community },
            Greats = goal.Greats,
            Instead = goal.Or is { } other ? new GreatsInstead(other.Judgment, other.Needed, other.Had) : null,
            Gain = Gains.WithoutNoise(goal.Gain),
            Place = goal.Standing is { HasCohort: true } standing ? new Standing(standing.Place, standing.Cohort) : null
        };
    }
}
