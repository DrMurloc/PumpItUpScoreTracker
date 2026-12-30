using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Models;

public readonly record struct PointsInNotes(int Notes)
{
    public double CostOf(Judgment judgment)
    {
        return OverTheNotes(judgment) / (double)Notes;
    }

    public int FewestToGain(int points, Judgment judgment = Judgment.Great)
    {
        return points <= 0 ? 0 : (int)((points - 1L) * Notes / OverTheNotes(judgment)) + 1;
    }

    public int GreatsWithin(int points)
    {
        return (int)((long)points * Notes / OverTheNotes(Judgment.Great));
    }

    public PhoenixScore ScoreWith(int greats)
    {
        return (int)(((long)PhoenixScore.Max * Notes - (long)greats * OverTheNotes(Judgment.Great)) / Notes);
    }

    private static int OverTheNotes(Judgment judgment)
    {
        return judgment switch
        {
            Judgment.Great => 398_000,
            Judgment.Good => 801_000,
            Judgment.Bad => 900_500,
            Judgment.Miss => 1_000_000,
            _ => throw new ArgumentOutOfRangeException(nameof(judgment), judgment, "Only what isn't a Perfect costs points")
        };
    }
}
