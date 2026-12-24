using System.Text.RegularExpressions;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class SmallCopies
{
    private static readonly Regex OnTheImageSite = new(
        @"^(?<site>https://piuimages\.arroweclip\.se)/(?<folder>songs|avatars)(?:/|%2f)(?:.*(?:/|%2f))?(?<name>[^/]+)\.png$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static string? Of(Uri picture)
    {
        var found = OnTheImageSite.Match(picture.ToString());
        return found.Success
            ? $"{found.Groups["site"].Value}/small/{found.Groups["folder"].Value}/{found.Groups["name"].Value}.webp"
            : null;
    }
}
