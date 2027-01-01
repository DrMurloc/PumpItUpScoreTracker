namespace ScoreTracker.Catalog.Domain;

internal static class OneStepFile
{
    public const long Largest = 8L << 20;
    public const int MostOfAKind = 100_000;
    public const int MostSections = 1_000;

    public static void AllowSize(long bytes)
    {
        if (bytes > Largest) throw new TooMuchInOneFileException($"it takes {(double)bytes / (1 << 20):N1} MB, and {Largest >> 20} is the most");
    }

    public static void Allow(long count, string what, int most = MostOfAKind)
    {
        if (count > most) throw new TooMuchInOneFileException($"it has more than {most:N0} {what}");
    }
}

internal sealed class TooMuchInOneFileException(string why) : Exception(why);
