using System.Text.RegularExpressions;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public static partial class YouTubeVideo
{
    public static Uri? In(string typed)
    {
        return AnAddressOrAnId().Match(typed.Trim()) is { Success: true } found ? new Uri($"https://www.youtube.com/embed/{found.Groups["id"].Value}") : null;
    }

    [GeneratedRegex(@"^(?:(?:https?://)?(?:(?:www\.|m\.|music\.)?youtube(?:-nocookie)?\.com/(?:embed/|shorts/|live/|watch\?(?:[^#]*&)?v=)|youtu\.be/))?(?<id>[A-Za-z0-9_-]{11})(?:[?&#/].*)?$", RegexOptions.IgnoreCase)]
    private static partial Regex AnAddressOrAnId();
}
