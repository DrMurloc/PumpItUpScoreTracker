namespace ScoreTracker.Catalog.Domain.StepReleases;

internal static class StepFolder
{
    private const string Phoenix2 = "17 - PHOENIX 2/";
    private const string InTheRepository = "simfiles/";
    private const string StepFile = ".ssc";
    private const string AfterTheNumber = " - ";

    public static IReadOnlyList<string> SongsIn(IEnumerable<string> collection) => collection.Where(IsOfPhoenix2).Select(SongOf).Distinct().ToArray();

    public static IReadOnlyList<string> NewSongs(IEnumerable<string> collection, IReadOnlySet<string> repository) =>
        SongsIn(collection.Where(file => !repository.Contains(InTheRepository + file)));

    private static bool IsOfPhoenix2(string file) => file.StartsWith(Phoenix2, StringComparison.Ordinal) && file.EndsWith(StepFile, StringComparison.Ordinal) && file.Split('/').Length > 2;

    private static string SongOf(string file)
    {
        var folder = file.Split('/')[1];
        var end = folder.IndexOf(AfterTheNumber, StringComparison.Ordinal);
        return end < 0 ? folder : folder[(end + AfterTheNumber.Length)..];
    }
}
