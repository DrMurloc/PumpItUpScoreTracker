using System.Globalization;
using System.Text;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.SharedKernel.Caching;

public static class CacheKeys
{
    private const string Separator = "__";

    public static string Mix(string owner, MixEnum mix, params object?[] parts)
    {
        return Build(owner, null, mix, null, parts);
    }

    public static string Viewer(string owner, MixEnum mix, SeasonId season, params object?[] parts)
    {
        return Build(owner, "viewer", mix, season, parts);
    }

    public static string Mix(string owner, Guid mixId, params object?[] parts)
    {
        return Build(owner, null, mixId, null, parts);
    }

    public static string Viewer(string owner, Guid mixId, SeasonId season, params object?[] parts)
    {
        return Build(owner, "viewer", mixId, season, parts);
    }

    private static string Build(string owner, string? kind, object mix, SeasonId? season, object?[] parts)
    {
        if (string.IsNullOrWhiteSpace(owner))
            throw new ArgumentException("A cache key names its owner.", nameof(owner));

        var key = new StringBuilder(owner);
        if (kind != null) key.Append(Separator).Append(kind);
        key.Append(Separator).Append(Format(mix));
        if (season != null) key.Append(Separator).Append(Format(season.Value));
        foreach (var part in parts) key.Append(Separator).Append(Format(part));
        return key.ToString();
    }

    private static string Format(object? part)
    {
        return part switch
        {
            null => "",
            string s => s,
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => part.ToString() ?? ""
        };
    }
}
