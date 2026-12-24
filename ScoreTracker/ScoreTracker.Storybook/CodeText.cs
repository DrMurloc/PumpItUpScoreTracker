using System.Text.RegularExpressions;

namespace ScoreTracker.Storybook;

internal static class CodeText
{
    private static readonly Regex Colored = new(
        """(?<=</?)(?<tag>[A-Za-z][\w.-]*)|(?<=\s)(?<name>@?[A-Za-z][\w:.-]*)=(?<value>"(?:@\("[^"]*"\)|[^"]*)")""",
        RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(1));

    public static IEnumerable<(string Text, string? Look)> Of(string code)
    {
        var from = 0;
        foreach (Match match in Colored.Matches(code))
        {
            if (match.Index > from) yield return (code[from..match.Index], null);
            from = match.Index + match.Length;
            if (match.Groups["tag"].Success)
            {
                yield return (match.Value, "c-t");
                continue;
            }

            yield return (match.Groups["name"].Value, "c-a");
            yield return ("=", null);
            yield return (match.Groups["value"].Value, "c-s");
        }

        if (from < code.Length) yield return (code[from..], null);
    }
}
