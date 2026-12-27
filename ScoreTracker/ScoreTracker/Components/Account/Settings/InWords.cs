using System.Globalization;

namespace ScoreTracker.Web.Components.Account.Settings;

public static class InWords
{
    public static string ListOf(params string[] words)
    {
        return string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "、" : ", ", words);
    }
}
