using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Services;

public enum GoalWay
{
    Up,
    Room
}

public sealed record OtherWayThere(Judgment Judgment, int Needed, int Had);

public sealed record ChartGoal(PhoenixScore Score, PhoenixLetterGrade? Grade, PlayerAhead? Player, int Points, int? Greats,
    double Gain, PeerStanding? Standing, OtherWayThere? Or)
{
    public bool IsPerfectGame => Grade == null && Player == null;
}

public sealed record ChartGoals(GoalWay Way, IReadOnlyList<ChartGoal> All, ChartGoal Picked, MiddleScore? HalfHave = null,
    PhoenixLetterGrade? Usual = null)
{
    private const int GradesOffered = 3;
    private const int FewestPeers = 5;
    private const int FewestInTheFolder = 3;
    private static readonly Judgment[] OtherWays = [Judgment.Miss, Judgment.Good];

    public static IReadOnlyList<PhoenixScore> ScoresToAskFor(MixEnum mix)
    {
        return mix.UsesLegacyScoring()
            ? Array.Empty<PhoenixScore>()
            : GradesAboveF(mix).Select(grade => grade.GetMinimumScoreFor(mix)).Append(PhoenixScore.Max).ToArray();
    }

    public static ChartGoals? For(MixEnum mix, int? notes, RecordedPhoenixScore? best, ScoreWorths worths,
        ScoresAmongPeers peers)
    {
        if (mix.UsesLegacyScoring()) return null;
        var inNotes = notes is > 0 and var known ? new PointsInNotes(known) : (PointsInNotes?)null;
        return best is { Score: { } own, IsBroken: false }
            ? AfterAPass(mix, inNotes, own, best.Judgements, worths, peers)
            : BeforeOne(mix, inNotes, worths, peers);
    }

    private static ChartGoals? AfterAPass(MixEnum mix, PointsInNotes? notes, PhoenixScore own, JudgementCounts? judgements,
        ScoreWorths worths, ScoresAmongPeers peers)
    {
        if (own == PhoenixScore.Max) return null;

        var above = GradesAboveF(mix).Where(grade => grade.GetMinimumScoreFor(mix) > own).ToArray();
        var goals = above.Take(GradesOffered).Select(grade => Goal(grade.GetMinimumScoreFor(mix), grade)).ToList();
        if (above.Length < GradesOffered) goals.Add(Goal(PhoenixScore.Max));
        var lowest = goals[0];
        if (peers.JustAhead is { } ahead && ahead.Score < goals[^1].Score) goals.Add(Goal(ahead.ScoreToPass, player: ahead));

        return new ChartGoals(GoalWay.Up, goals.OrderBy(goal => goal.Score).ToArray(), lowest);

        ChartGoal Goal(PhoenixScore score, PhoenixLetterGrade? grade = null, PlayerAhead? player = null)
        {
            var points = score - own;
            return new ChartGoal(score, grade, player, points, notes?.FewestToGain(points),
                worths.ByScore.GetValueOrDefault(score)?.Gain ?? 0, peers.Standings.GetValueOrDefault(score),
                grade == null && player == null ? null : OtherWay(points));
        }

        OtherWayThere? OtherWay(int points)
        {
            if (notes is not { } known || judgements == null) return null;
            return OtherWays
                .Select(judgment => new OtherWayThere(judgment, known.FewestToGain(points, judgment),
                    judgment == Judgment.Miss ? judgements.Misses : judgements.Goods))
                .FirstOrDefault(way => way.Needed <= way.Had);
        }
    }

    private static ChartGoals BeforeOne(MixEnum mix, PointsInNotes? notes, ScoreWorths worths, ScoresAmongPeers peers)
    {
        var half = peers.HalfHave is { Of: >= FewestPeers } ? peers.HalfHave : null;
        var usual = half == null && worths.UsualInFolder is { Of: >= FewestInTheFolder } inFolder
            ? inFolder.Score.LetterGradeFor(mix)
            : (PhoenixLetterGrade?)null;

        var ladder = GradesAboveF(mix);
        var from = Math.Max(0, Array.IndexOf(ladder, half?.Score.LetterGradeFor(mix) ?? usual ?? PhoenixLetterGrade.S));
        var first = Math.Max(0, from - 1);
        var goals = ladder[first..Math.Min(ladder.Length, from + 3)].Select(Goal).ToArray();

        return new ChartGoals(GoalWay.Room, goals, goals[from - first], half, usual);

        ChartGoal Goal(PhoenixLetterGrade grade)
        {
            var score = grade.GetMinimumScoreFor(mix);
            var points = PhoenixScore.Max - score;
            return new ChartGoal(score, grade, null, points, notes?.GreatsWithin(points),
                worths.ByScore.GetValueOrDefault(score)?.Gain ?? 0, peers.Standings.GetValueOrDefault(score), null);
        }
    }

    private static PhoenixLetterGrade[] GradesAboveF(MixEnum mix)
    {
        return PhoenixLetterGradeHelperMethods.LadderFor(mix).Skip(1).ToArray();
    }
}
