namespace ScoreTracker.OfficialMirror.Domain;

internal static class CensusDiff
{
    public static IReadOnlyList<CensusFinding> Compare(AccountCensus official, AccountCensus local)
    {
        var findings = new List<CensusFinding>();
        var buckets = official.Buckets.Keys.Concat(local.Buckets.Keys)
            .Where(b => !CensusBuckets.IsAggregate(b))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(b => b, StringComparer.Ordinal);

        foreach (var bucket in buckets)
        {
            var theirs = official.For(bucket);
            var ours = local.For(bucket);
            var delta = theirs.Passes - ours.Passes;

            if (delta > 0)
            {
                findings.Add(new CensusFinding(bucket, CensusFindingKind.Missing, delta));
                continue;
            }

            if (delta < 0)
            {
                findings.Add(new CensusFinding(bucket, CensusFindingKind.Extra, -delta));
                continue;
            }

            findings.AddRange(StaleBands(bucket, theirs, ours));
        }

        return findings;
    }

    private static IEnumerable<CensusFinding> StaleBands(string bucket, CensusBucket theirs, CensusBucket ours)
    {
        var useGrades = theirs.Grades.Count > 0;
        var theirBands = useGrades ? theirs.Grades : theirs.Plates;
        var ourBands = useGrades ? ours.Grades : ours.Plates;
        if (theirBands.Count == 0) yield break;

        foreach (var (band, count) in theirBands.OrderBy(b => b.Key, StringComparer.Ordinal))
        {
            var mine = ourBands.TryGetValue(band, out var held) ? held : 0;
            if (count > mine)
                yield return new CensusFinding(bucket, CensusFindingKind.OutOfDate, count - mine, band, useGrades);
        }
    }

    public static IReadOnlyList<string> BucketsToRepair(IEnumerable<CensusFinding> findings)
    {
        return findings
            .Where(f => f.Kind is CensusFindingKind.Missing or CensusFindingKind.OutOfDate)
            .Select(f => f.Bucket)
            .Where(b => b != CensusBuckets.SubTen)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
    }
}
