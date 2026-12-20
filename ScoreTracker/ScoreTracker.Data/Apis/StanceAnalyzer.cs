using ScoreTracker.Domain.Records;

namespace ScoreTracker.Data.Apis;

public static class StanceAnalyzer
{
    private static readonly (double X, double Y)[] SinglesPad =
    {
        (-1, -1), (-1, 1), (0, 0), (1, 1), (1, -1)
    };

    private static readonly (double X, double Y)[] DoublesPad =
    {
        (-2.5, -1), (-2.5, 1), (-1.5, 0), (-0.5, 1), (-0.5, -1),
        (0.5, -1), (0.5, 1), (1.5, 0), (2.5, 1), (2.5, -1)
    };

    private static readonly IReadOnlySet<int> Mid4 = new HashSet<int> { 3, 4, 5, 6 };
    private static readonly IReadOnlySet<int> Mid6 = new HashSet<int> { 2, 3, 4, 5, 6, 7 };

    private const double DiagonalDegrees = 44;

    private const double SideOnDegrees = 89;

    private const double CrossedDegrees = 91;

    public static StanceProfile? Analyze(IReadOnlyList<StepArrow> arrows)
    {
        if (arrows.Count == 0) return null;

        var isDoubles = arrows.Any(a => a.Panel > 4);
        var pad = isDoubles ? DoublesPad : SinglesPad;

        var notes = 0;
        var mid4 = 0;
        var mid6 = 0;
        var rows = 0;
        var bracketRows = 0;
        var repeatedRows = 0;
        IReadOnlyList<int>? previousRow = null;
        var stances = 0;
        var diagonal = 0;
        var sideOn = 0;
        var crossed = 0;

        (double X, double Y)? left = null;
        (double X, double Y)? right = null;

        foreach (var row in arrows.GroupBy(a => a.Time).OrderBy(g => g.Key))
        {
            rows++;
            var bracketed = false;
            foreach (var limb in row.GroupBy(a => a.Limb))
            {
                var panels = limb.Select(a => a.Panel).Where(p => p >= 0 && p < pad.Length).ToArray();
                if (panels.Length == 0) continue;

                notes += panels.Length;
                mid4 += panels.Count(Mid4.Contains);
                mid6 += panels.Count(Mid6.Contains);
                if (panels.Length >= 2) bracketed = true;

                var spot = (X: panels.Average(p => pad[p].X), Y: panels.Average(p => pad[p].Y));
                if (IsLeft(limb.Key)) left = spot;
                else right = spot;
            }

            var panelsThisRow = row.Select(a => a.Panel).Distinct().OrderBy(p => p).ToArray();
            if (previousRow is { Count: 1 } && panelsThisRow.Length == 1 && previousRow[0] == panelsThisRow[0])
                repeatedRows++;
            previousRow = panelsThisRow;

            if (bracketed) bracketRows++;
            if (left is not { } l || right is not { } r) continue;
            if (Math.Abs(l.X - r.X) < 1e-9 && Math.Abs(l.Y - r.Y) < 1e-9) continue;

            stances++;
            var tau = Math.Abs(Math.Atan2(r.Y - l.Y, r.X - l.X) * 180 / Math.PI);
            if (tau >= DiagonalDegrees) diagonal++;
            if (tau >= SideOnDegrees) sideOn++;
            if (tau > CrossedDegrees) crossed++;
        }

        if (stances == 0 || notes == 0 || rows == 0) return null;

        return new StanceProfile(
            isDoubles,
            Share(mid4, notes),
            Share(mid6, notes),
            Share(diagonal, stances),
            Share(sideOn, stances),
            Share(crossed, stances),
            Share(bracketRows, rows),
            Share(repeatedRows, rows));
    }

    private static bool IsLeft(string limb)
    {
        return limb.StartsWith("l", StringComparison.OrdinalIgnoreCase);
    }

    private static decimal Share(int part, int whole)
    {
        return Math.Round((decimal)part / whole, 4);
    }
}
