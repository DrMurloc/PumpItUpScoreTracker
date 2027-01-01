using System.Globalization;
using System.IO.Compression;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Data.Apis;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Catalog.Application;

internal sealed class SnapshotFile : IDisposable
{
    private const long LargestFile = 64L << 20;
    private const long LargestWhole = 4L << 30;
    private const string VersionFile = "version.txt";
    private const string TableFile = "page-content/chart-table.json";
    private const string PracticeFile = "page-content/stepchart-skills.json";
    private const string TierListsFile = "page-content/tierlists.json";

    private readonly ILogger _logger;
    private readonly IReadOnlyDictionary<string, PiuCenterPracticeEntry[]> _practice;
    private readonly IReadOnlyDictionary<string, decimal> _predictions;

    public SnapshotFile(Stream zip, ILogger logger)
    {
        _logger = logger;
        Archive = Readable("The zip", () => new ZipArchive(zip, ZipArchiveMode.Read, true));
        var files = Readable("The zip", () => Archive.Entries);
        if (files.FirstOrDefault(file => PointsOutside(file.FullName)) is { } stray) throw new UnfitSnapshotException($"It holds a file with a name that leads out of it: {stray.FullName}.");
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
        if (Archive.GetEntry(name) is not { } file) return null;
        try
        {
            OneStepFile.AllowSize(file.Length);
            return Readable(name, () =>
            {
                var body = TextOf(file);
                return StepsIn(body) is { } steps && PiuCenterDataParser.ParseChartPage(key, body) is { } page ? (page, steps) : ((PiuCenterChartPage, PiuCenterChartSteps)?)null;
            });
        }
        catch (TooMuchInOneFileException e)
        {
            _logger.LogWarning("step charts: {File} was left out, as if it weren't there, because {Why}", name, e.Message);
            return null;
        }
    }

    private static PiuCenterChartSteps? StepsIn(string body)
    {
        try
        {
            if (PiuCenterDataParser.ParseChartPageSteps(body) is not { } steps) return null;
            OneStepFile.Allow(steps.Taps.Count + steps.Holds.Count, "steps");
            OneStepFile.Allow(steps.TickSpans.Sum(span => Math.Abs((long)span.Count)), "hold ticks");
            OneStepFile.Allow(steps.Segments.Count, "sections", OneStepFile.MostSections);
            return steps;
        }
        catch (OverflowException)
        {
            throw new TooMuchInOneFileException("a number in it is too large");
        }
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
        catch (Exception e) when (e is not (UnfitSnapshotException or TooMuchInOneFileException or OutOfMemoryException) && (e is not IOException || e is EndOfStreamException))
        {
            throw new UnfitSnapshotException($"{what} can’t be read: {e.Message}");
        }
    }

    private static bool PointsOutside(string name) => name.StartsWith('/') || name.StartsWith('\\') || name.Length > 1 && name[1] == ':' || name.Split('/', '\\').Contains("..");

    private string Needed(string name) => Text(name) ?? throw new UnfitSnapshotException($"It has no {name}.");

    private string? Text(string name)
    {
        if (Archive.GetEntry(name) is not { } file) return null;
        return file.Length > LargestFile ? throw new UnfitSnapshotException($"{name} in it would take {file.Length >> 20:N0} MB.") : TextOf(file);
    }
}
