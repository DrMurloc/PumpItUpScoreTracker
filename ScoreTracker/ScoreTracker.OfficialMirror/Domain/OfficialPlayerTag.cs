using System.Text.RegularExpressions;

namespace ScoreTracker.OfficialMirror.Domain;

internal static class OfficialPlayerTag
{
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.Compiled);

    public static string Normalize(string raw)
    {
        return Whitespace.Replace(raw, "");
    }
}
