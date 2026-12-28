using System.Globalization;

namespace ScoreTracker.Web.Components.CommunityTools.Wires;

public static class Singular
{
    private const string French = "fr";

    public static bool Takes(int number) => number == 1 || (number == 0 && CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == French);
}
