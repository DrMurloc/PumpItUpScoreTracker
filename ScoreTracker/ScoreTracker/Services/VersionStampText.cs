using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public static class VersionStampText
{
    public static string? Patch(VersionStamp stamp)
    {
        return stamp.Version.Length > 0 && char.IsDigit(stamp.Version[0]) ? $"v{stamp.Version}" : null;
    }

    public static string Day(DateOnly shipped)
    {
        return shipped.ToString("MMM d, yyyy");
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
