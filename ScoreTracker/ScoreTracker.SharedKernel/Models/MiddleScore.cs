using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public sealed record MiddleScore(PhoenixScore Score, int Of)
{
    public static MiddleScore? Among(IEnumerable<PhoenixScore> scores)
    {
        var bestFirst = scores.OrderByDescending(score => score).ToArray();
        return bestFirst.Length == 0 ? null : new MiddleScore(bestFirst[bestFirst.Length / 2], bestFirst.Length);
    }
}
