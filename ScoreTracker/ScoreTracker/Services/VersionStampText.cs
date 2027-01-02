using System.Globalization;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Services.Localization;

namespace ScoreTracker.Web.Services;

public static class VersionStampText
{
    private const string ShortMonth = "MMM";

    public static string? Patch(VersionStamp stamp)
    {
        return stamp.Version.Length > 0 && char.IsDigit(stamp.Version[0]) ? $"v{stamp.Version}" : null;
    }

    public static string Day(DateOnly shipped)
    {
        var reader = CultureInfo.CurrentCulture;
        if (reader.TwoLetterISOLanguageName == "en") return shipped.ToString("MMM d, yyyy");
        return reader.DateTimeFormat.GetAllDateTimePatterns('d').FirstOrDefault(pattern => pattern.Contains(ShortMonth)) is { } inShort
            ? shipped.ToString(inShort)
            : LongDate.Of(shipped);
    }

    public static string Short(VersionStamp stamp)
    {
        var patch = Patch(stamp);
        return (patch, stamp.ReleaseDate) switch
        {
            ({ } p, { } shipped) => $"{p} · {Day(shipped)}",
            ({ } p, null) => p,
            (null, { } shipped) => Day(shipped),
            _ => stamp.Version
        };
    }
}
