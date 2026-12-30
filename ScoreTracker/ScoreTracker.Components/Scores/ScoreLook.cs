using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Components;

internal sealed record ScoreLook(MixEnum Mix, ScoreEntry? Before, ScoreKeep Keep, bool KeepsThePass, bool IsBroken, string? Error, bool IsAsked, double? GreatCosts = null)
{
    private const double AsGoodAsWhole = 1e-9;

    public int? Best => Before is { Number: { } number } && (Keep != ScoreKeep.Typed || !Before.Result.IsBroken) ? number : null;

    public bool ReplacesAPass => !KeepsThePass && Before is { Result.IsBroken: false };

    public PhoenixLetterGrade? GradeOf(TypedScore typed) => typed.Nearest is { } number ? PhoenixScore.From(number).LetterGradeFor(Mix) : null;

    public ScoreLine LineOf(TypedScore typed, ScoreWords words)
    {
        if (typed.IsTooHigh) return new ScoreLine(string.Format(words.TooHigh, typed.Limit.ToString("N0")), IsWrong: true);
        if ((IsAsked && typed.Digits.Length == 0 ? words.First : Error) is { } wrong) return new ScoreLine(wrong, IsWrong: true);
        if (typed.Offer is { } offer) return new ScoreLine(IsBroken && ReplacesAPass ? words.OverAPassBesideAnOffer ?? "" : "", Offer: offer, Only: typed.Number);
        if (typed.Value is { } number) return LineOf(number, typed.IsFree, words);
        if (typed.Digits.Length == 0) return new ScoreLine(typed.IsFree && IsBroken && ReplacesAPass ? words.OverAPass : "");
        return new ScoreLine(typed.Left == 1 ? words.OneShort : string.Format(words.Short, typed.Left), Only: typed.Number);
    }

    private ScoreLine LineOf(int number, bool isFree, ScoreWords words)
    {
        var isBetter = Keep == ScoreKeep.Lower ? number < Best : number > Best;
        if (Keep != ScoreKeep.Typed && Best is { } kept && number != kept && !isBetter) return new ScoreLine(Keep == ScoreKeep.Higher ? words.Stays : words.Above, Math.Abs(kept - number));
        if (IsBroken && (Keep == ScoreKeep.Typed || Best == null || isBetter)) return new ScoreLine(ReplacesAPass ? words.OverAPass : "");
        if (number < Best) return new ScoreLine(words.Under, Best - number);
        if (number == Best) return new ScoreLine(words.Same);
        if (isFree || Keep == ScoreKeep.Lower) return new ScoreLine();
        if (number == TypedScore.Highest) return new ScoreLine(words.Top ?? "");
        var progress = GradeProgress.Of(PhoenixScore.From(number), Mix);
        if (GreatCosts is { } cost)
        {
            var greats = (int)Math.Floor((progress.PointsToNext - 1) / cost + AsGoodAsWhole) + 1;
            return new ScoreLine(words.GreatsTo(greats, progress.NextGrade?.GetName())) { Bold = words.InGreats(greats) };
        }

        return new ScoreLine(progress.NextGrade is { } next ? words.More.Replace("{1}", next.GetName()) : words.Perfect, progress.PointsToNext);
    }
}
