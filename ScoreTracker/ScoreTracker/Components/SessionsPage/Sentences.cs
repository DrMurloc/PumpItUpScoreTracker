using System.Globalization;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Components.SessionsPage;

internal static class Sentences
{
    private const char FullStop = '.';

    public static string Joined(params IEnumerable<string> sentences) => string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "" : " ", sentences);

    public static string Ended(string words, IStringLocalizer L) => words.EndsWith(FullStop) ? words : L["{0}.", words];
}
