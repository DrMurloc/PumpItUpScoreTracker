namespace ScoreTracker.Catalog.Contracts;

public static class MixVersionRange
{
    public static bool TryResolve(IReadOnlyList<MixVersionRecord> versions,
        IReadOnlyCollection<string>? inVersions, string? byVersion, string? afterVersion, DateOnly? addedAfter,
        out IReadOnlySet<string>? names, out string? unknownName)
    {
        names = null;
        unknownName = null;
        var asked = inVersions is { Count: > 0 } || byVersion != null || afterVersion != null || addedAfter != null;
        if (!asked) return true;

        var byName = versions.ToDictionary(v => v.Name, v => v, StringComparer.Ordinal);
        var matching = versions.Select(v => v.Name).ToHashSet(StringComparer.Ordinal);

        unknownName = inVersions is { Count: > 0 } ? KeepNamed(inVersions, byName, matching) : null;
        unknownName ??= byVersion is null ? null : KeepThrough(byVersion, byName, versions, matching);
        unknownName ??= afterVersion is null ? null : KeepAfter(afterVersion, byName, versions, matching);
        if (unknownName != null) return false;

        if (addedAfter != null)
            matching.IntersectWith(versions
                .Where(v => v.ReleaseDate != null && v.ReleaseDate.Value > addedAfter.Value)
                .Select(v => v.Name));

        names = matching;
        return true;
    }

    private static string? KeepNamed(IEnumerable<string> inVersions, IReadOnlyDictionary<string, MixVersionRecord> byName,
        HashSet<string> matching)
    {
        var wanted = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in inVersions)
        {
            var name = raw.Trim();
            if (!byName.ContainsKey(name)) return name;
            wanted.Add(name);
        }

        matching.IntersectWith(wanted);
        return null;
    }

    private static string? KeepThrough(string byVersion, IReadOnlyDictionary<string, MixVersionRecord> byName,
        IReadOnlyList<MixVersionRecord> versions, HashSet<string> matching)
    {
        var name = byVersion.Trim();
        if (!byName.TryGetValue(name, out var by)) return name;
        matching.IntersectWith(versions.Where(v => v.SortOrder <= by.SortOrder).Select(v => v.Name));
        return null;
    }

    private static string? KeepAfter(string afterVersion, IReadOnlyDictionary<string, MixVersionRecord> byName,
        IReadOnlyList<MixVersionRecord> versions, HashSet<string> matching)
    {
        var name = afterVersion.Trim();
        if (!byName.TryGetValue(name, out var after)) return name;
        matching.IntersectWith(versions.Where(v => v.SortOrder > after.SortOrder).Select(v => v.Name));
        return null;
    }

    public static IReadOnlyList<string> Through(IReadOnlyList<MixVersionRecord> versions, string name)
    {
        var bound = versions.FirstOrDefault(v => string.Equals(v.Name, name.Trim(), StringComparison.Ordinal));
        if (bound == null) return Array.Empty<string>();
        return versions.Where(v => v.SortOrder <= bound.SortOrder).OrderBy(v => v.SortOrder).Select(v => v.Name).ToArray();
    }

    public static string? ThroughName(IReadOnlyList<MixVersionRecord> versions, IReadOnlyCollection<string> picked)
    {
        if (picked.Count < 2) return null;
        var ordered = versions.OrderBy(v => v.SortOrder).Select(v => v.Name).ToArray();
        var prefix = ordered.Take(picked.Count).ToArray();
        return prefix.Length == picked.Count && prefix.All(name => picked.Contains(name)) ? prefix[^1] : null;
    }
}
