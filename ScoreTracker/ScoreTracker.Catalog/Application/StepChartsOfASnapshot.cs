using System.IO.Compression;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class StepChartsOfASnapshot
{
    public const string Folder = "stepfiles/";
    private const string CorpusRootMarker = "simfiles/";

    private readonly ChartCatalog _catalog;
    private readonly Dictionary<string, ZipArchiveEntry> _files;
    private readonly Dictionary<Guid, byte[]> _encoded = new();
    private readonly Dictionary<Guid, BurstsOfAChart> _bursts = new();
    private (string? Path, StepFileDocument? Document) _open;

    public StepChartsOfASnapshot(ZipArchive archive, ChartCatalog catalog)
    {
        _catalog = catalog;
        _files = archive.Entries.Select(file => (Path: file.FullName.Replace('\\', '/'), File: file)).Where(each => each.Path.StartsWith(Folder, StringComparison.OrdinalIgnoreCase))
            .GroupBy(each => each.Path, each => each.File, StringComparer.OrdinalIgnoreCase).ToDictionary(same => same.Key, same => same.First(), StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyCollection<ZipArchiveEntry> Files => _files.Values;

    public IReadOnlyDictionary<Guid, byte[]> Encoded => _encoded;

    public int WithSsc { get; private set; }

    public int Aligned { get; private set; }

    public void Read(Guid chartId, PiuCenterChartSteps steps)
    {
        var relative = RelativeSscPath(steps.SscFile);
        var ssc = relative == null ? null : SelectSscChart(relative, steps.StepsType, steps.Meter);
        if (ssc != null) WithSsc++;

        var enriched = StepChartEnricher.Enrich(ToSnapshot(steps, relative), ssc, NoteCountsOf(chartId));
        if (enriched.BeatsAligned) Aligned++;
        (_encoded[chartId], _bursts[chartId]) = (StepChartPayloadCodec.Encode(enriched), SegmentPaceClassifier.Bursts(enriched));
    }

    public void AddPaces()
    {
        foreach (var (chartId, paces) in SegmentPaceClassifier.Paces(_bursts).Where(chart => chart.Value.Any(pace => pace != null))) _encoded[chartId] = StepChartPayloadCodec.WithPaces(_encoded[chartId], paces);
    }

    internal static string? RelativeSscPath(string? sscFile)
    {
        if (string.IsNullOrWhiteSpace(sscFile)) return null;
        var normalized = sscFile.Replace('\\', '/');
        var marker = normalized.LastIndexOf(CorpusRootMarker, StringComparison.OrdinalIgnoreCase);
        if (marker < 0) return null;
        var relative = normalized[(marker + CorpusRootMarker.Length)..].Trim('/');
        return relative.Length == 0 ? null : relative;
    }

    private IReadOnlyDictionary<MixEnum, int?> NoteCountsOf(Guid chartId)
    {
        var chart = _catalog.Find(chartId);
        var onPhoenix = chart?.In(MixEnum.Phoenix)?.NoteCount;
        return new Dictionary<MixEnum, int?>
        {
            [MixEnum.Phoenix] = onPhoenix,
            [MixEnum.Phoenix2] = chart?.In(MixEnum.Phoenix2)?.NoteCount ?? onPhoenix
        };
    }

    private StepChartData? SelectSscChart(string relative, string? stepsType, int? meter)
    {
        if (stepsType == null || meter == null) return null;
        if (_open.Path != relative) _open = (relative, _files.TryGetValue(Folder + relative, out var file) ? StepFileParser.Parse(SnapshotFile.TextOf(file)) : null);
        if (_open.Document == null) return null;
        var chart = StepFileParser.SelectChart(_open.Document, stepsType, meter.Value);
        return chart == null ? null : StepChartTimeline.Build(_open.Document, chart);
    }

    private static SnapshotStepData ToSnapshot(PiuCenterChartSteps steps, string? relativeSsc)
    {
        return new SnapshotStepData(
            steps.Taps.Select(t => new SnapshotArrow(t.Panel, t.Time, t.Limb)).ToArray(),
            steps.Holds.Select(h => new SnapshotHold(h.Panel, h.Start, h.End, h.Limb)).ToArray(),
            steps.TickSpans.Select(t => new SnapshotTickSpan(t.Start, t.End, t.Count)).ToArray(),
            steps.Segments.Select(s => new SnapshotSegment(s.Start, s.End, s.Enps, s.Badges, s.Level)).ToArray(),
            steps.RangesOfInterest.Select(r => new SnapshotRange(r.Start, r.End)).ToArray(),
            relativeSsc, steps.StepsType, steps.Meter);
    }
}
