using System.Text.RegularExpressions;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public static partial class SmallCopies
{
    public static string? Of(Uri picture)
    {
        var found = OnTheImageSite().Match(picture.ToString());
        return found.Success
            ? $"{found.Groups["site"].Value}/small/{found.Groups["folder"].Value}/{found.Groups["name"].Value}.webp"
            : null;
    }

    [GeneratedRegex(
        @"^(?<site>https://piuimages\.arroweclip\.se)/(?<folder>songs|avatars)(?:/|%2f)(?:.*(?:/|%2f))?(?<name>[^/]+)\.(?:png|jpg)$",
        RegexOptions.IgnoreCase, 10_000)]
    private static partial Regex OnTheImageSite();
}
