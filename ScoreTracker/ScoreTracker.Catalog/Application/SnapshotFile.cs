using System.Globalization;
using System.IO.Compression;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Data.Apis;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Catalog.Application;

internal sealed class SnapshotFile : IDisposable
{
    private const long LargestFile = 64L << 20;
    private const long LargestWhole = 4L << 30;
    private const int MostTicks = 1_000_000;
    private const string VersionFile = "version.txt";
    private const string TableFile = "page-content/chart-table.json";
    private const string PracticeFile = "page-content/stepchart-skills.json";
    private const string TierListsFile = "page-content/tierlists.json";

    private readonly IReadOnlyDictionary<string, PiuCenterPracticeEntry[]> _practice;
    private readonly IReadOnlyDictionary<string, decimal> _predictions;

    public SnapshotFile(Stream zip)
    {
        Archive = Readable("The zip", () => new ZipArchive(zip, ZipArchiveMode.Read, true));
        var files = Readable("The zip", () => Archive.Entries);
        if (files.FirstOrDefault(file => PointsOutside(file.FullName)) is { } stray) throw new UnfitSnapshotException($"It holds a file with a name that leads out of it: {stray.FullName}.");
        if (files.FirstOrDefault(file => file.Length > LargestFile) is { } swollen) throw new UnfitSnapshotException($"{swollen.FullName} in it would take {swollen.Length >> 20:N0} MB.");
        if (files.Sum(file => file.Length) > LargestWhole) throw new UnfitSnapshotException("Unpacked, it’s larger than 4 GB.");

        Number = Readable(VersionFile, () => int.Parse(Needed(VersionFile).Trim(), NumberStyles.None, CultureInfo.InvariantCulture));
        Table = Readable(TableFile, () => PiuCenterDataParser.ParseChartTable(Needed(TableFile)));
        if (Table.GroupBy(chart => chart.ExternalKey).FirstOrDefault(same => same.Count() > 1) is { } twice) throw new UnfitSnapshotException($"{TableFile} lists {twice.Key} twice.");
        _practice = Readable(PracticeFile, () => PiuCenterDataParser.ParsePracticeLists(Needed(PracticeFile)).GroupBy(entry => entry.ExternalKey).ToDictionary(chart => chart.Key, chart => chart.ToArray()));
        _predictions = Readable(TierListsFile, () => PiuCenterDataParser.ParseDifficultyPredictions(Text(TierListsFile) ?? "{}"));
    }

    public ZipArchive Archive { get; }

    public int Number { get; }

    public IReadOnlyList<PiuCenterChartListing> Table { get; }

    public IReadOnlyList<PiuCenterPracticeEntry>? PracticeOf(string key) => _practice.GetValueOrDefault(key);

    public decimal? PredictionOf(string key) => _predictions.TryGetValue(key, out var prediction) ? prediction : null;

    public (PiuCenterChartPage Page, PiuCenterChartSteps Steps)? PageOf(string key)
    {
        var name = $"{key}.json";
        var read = Readable(name, () => Text(name) is { } body && PiuCenterDataParser.ParseChartPage(key, body) is { } page ? (page, PiuCenterDataParser.ParseChartPageSteps(body)!) : ((PiuCenterChartPage, PiuCenterChartSteps Steps)?)null);
        return read?.Steps.TickSpans.Sum(span => (long)span.Count) > MostTicks ? throw new UnfitSnapshotException($"{name} has more than {MostTicks:N0} hold ticks.") : read;
    }

    public void Dispose() => Archive.Dispose();

    public static string TextOf(ZipArchiveEntry file)
    {
        using var reader = new StreamReader(file.Open());
        return reader.ReadToEnd();
    }

    public static void Readable(string what, Action read) => Readable(what, () =>
    {
        read();
        return true;
    });

    private static T Readable<T>(string what, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is not (UnfitSnapshotException or OutOfMemoryException) && (e is not IOException || e is EndOfStreamException))
        {
            throw new UnfitSnapshotException($"{what} can’t be read: {e.Message}");
        }
    }

    private static bool PointsOutside(string name) => name.StartsWith('/') || name.StartsWith('\\') || name.Length > 1 && name[1] == ':' || name.Split('/', '\\').Contains("..");

    private string Needed(string name) => Text(name) ?? throw new UnfitSnapshotException($"It has no {name}.");

    private string? Text(string name) => Archive.GetEntry(name) is { } file ? TextOf(file) : null;
}
