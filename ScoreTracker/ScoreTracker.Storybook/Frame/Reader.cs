using System.Globalization;

namespace ScoreTracker.Storybook.Frame;

internal static class Reader
{
    public static string Language => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
}
