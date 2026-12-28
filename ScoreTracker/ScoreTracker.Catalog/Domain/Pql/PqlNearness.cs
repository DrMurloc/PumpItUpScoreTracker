namespace ScoreTracker.Catalog.Domain.Pql;

internal static class PqlNearness
{
    private const double TooFar = 9;
    private const int MostApart = 3;
    private const int FromHereOnALongWord = 9;
    private const int UpToHereAShortWord = 5;

    public static int Between(string one, string other)
    {
        var lengths = new int[one.Length + 1, other.Length + 1];
        for (var i = 0; i <= one.Length; i++) lengths[i, 0] = i;
        for (var j = 0; j <= other.Length; j++) lengths[0, j] = j;
        for (var i = 1; i <= one.Length; i++)
        for (var j = 1; j <= other.Length; j++)
        {
            var cost = one[i - 1] == other[j - 1] ? 0 : 1;
            var least = Math.Min(Math.Min(lengths[i - 1, j] + 1, lengths[i, j - 1] + 1), lengths[i - 1, j - 1] + cost);
            if (i > 1 && j > 1 && one[i - 1] == other[j - 2] && one[i - 2] == other[j - 1])
                least = Math.Min(least, lengths[i - 2, j - 2] + 1);
            lengths[i, j] = least;
        }

        return lengths[one.Length, other.Length];
    }

    public static IReadOnlyList<T> Nearest<T>(string word, IEnumerable<T> all, Func<T, IEnumerable<string>> saidAs,
        int most)
    {
        var typed = PqlText.Squeeze(word);
        if (typed.Length < 2) return [];
        return all.Select(each => (Each: each, Far: saidAs(each).Select(said => Far(typed, PqlText.Squeeze(said))).Min()))
            .Where(each => each.Far < TooFar)
            .OrderBy(each => each.Far)
            .Take(most)
            .Select(each => each.Each)
            .ToArray();
    }

    private static double Far(string typed, string said)
    {
        if (said.StartsWith(typed, StringComparison.Ordinal)) return 0.2 + (said.Length - typed.Length) / 100.0;
        if (typed.StartsWith(said, StringComparison.Ordinal) && said.Length > 2) return 0.9;
        var longest = Math.Max(typed.Length, said.Length);
        var most = longest < UpToHereAShortWord ? 1 : longest < FromHereOnALongWord ? 2 : MostApart;
        if (Math.Abs(typed.Length - said.Length) <= most)
        {
            var letters = Between(typed, said);
            if (letters <= most && letters < Math.Max(2, said.Length / 2.0)) return letters;
        }

        return typed.Length > 3 && said.Contains(typed, StringComparison.Ordinal) ? 2.5 : TooFar;
    }
}
