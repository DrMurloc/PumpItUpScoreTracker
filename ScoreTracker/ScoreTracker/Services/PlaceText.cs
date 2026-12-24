using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Services;

public static class PlaceText
{
    public static string Ordinal(int place, IStringLocalizer<App> localizer)
    {
        return localizer[OrdinalKey(place), place];
    }

    public static string OrdinalSuffix(int place)
    {
        return OrdinalKey(place)[3..];
    }

    private static string OrdinalKey(int place)
    {
        var tens = place % 100;
        if (tens is >= 11 and <= 13) return "{0}th";
        return (place % 10) switch
        {
            1 => "{0}st",
            2 => "{0}nd",
            3 => "{0}rd",
            _ => "{0}th"
        };
    }
}
