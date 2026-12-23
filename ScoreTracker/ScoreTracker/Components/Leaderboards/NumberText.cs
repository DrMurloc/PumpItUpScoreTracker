using Microsoft.Extensions.Localization;
using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Web.Components.Leaderboards;

public static class NumberText
{
    private const int Thousand = 1000;

    public static string Of(LeaderboardKind board, double value, IStringLocalizer<App> l)
    {
        return Signed(WithoutItsSign(board, value, l), board.HowSure());
    }

    public static string WithoutItsSign(LeaderboardKind board, double value, IStringLocalizer<App> l)
    {
        return board switch
        {
            LeaderboardKind.CoOp => Percent(value),
            LeaderboardKind.TimePlayed => Time(TimeSpan.FromSeconds(value), l),
            _ => value.ToString("N0")
        };
    }

    public static string Percent(double share)
    {
        return $"{share:0.0}%";
    }

    public static string Steps(double estimate)
    {
        return Signed(ToTheThousand(estimate).ToString("N0"), Certainty.About);
    }

    public static string Time(TimeSpan time, IStringLocalizer<App> l)
    {
        return time.TotalHours < 1
            ? l["{0}m", time.Minutes]
            : l["{0}h {1}m", Math.Floor(time.TotalHours).ToString("N0"), time.Minutes];
    }

    public static string Hours(TimeSpan time, IStringLocalizer<App> l)
    {
        return Signed(l["{0}h", Math.Floor(time.TotalHours).ToString("N0")], LeaderboardKind.TimePlayed.HowSure());
    }

    public static double ToTheThousand(double value)
    {
        return Math.Round(value / Thousand, MidpointRounding.AwayFromZero) * Thousand;
    }

    private static string Signed(string written, Certainty sure)
    {
        return sure switch
        {
            Certainty.AtLeast => $"{written}+",
            Certainty.About => $"≈ {written}",
            _ => written
        };
    }
}
