using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Web.Components.SessionsPage;

internal static partial class Sentences
{
    private const char FullStop = '.';

    public static string Joined(params IEnumerable<string> sentences) => TwoFullStops().Replace(string.Join(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? "" : " ", sentences), $"{FullStop}");

    public static string Ended(string words, IStringLocalizer L) => words.EndsWith(FullStop) ? words : L["{0}.", words];

    [GeneratedRegex(@"(?<!\.)\.\.(?!\.)", RegexOptions.None, 1000)]
    private static partial Regex TwoFullStops();
}
