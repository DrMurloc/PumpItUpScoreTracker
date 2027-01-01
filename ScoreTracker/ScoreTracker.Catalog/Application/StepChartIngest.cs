using System.IO.Compression;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class StepChartIngest
{
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ILogger<StepChartIngest> _logger;
    private readonly IChartStepChartRepository _steps;
    private readonly IStepFileStore _store;

    public StepChartIngest(IChartStepChartRepository steps, IStepFileStore store, IDateTimeOffsetAccessor clock,
        ILogger<StepChartIngest> logger)
    {
        _steps = steps;
        _store = store;
        _clock = clock;
        _logger = logger;
    }

    public async Task Bank(StepChartsOfASnapshot stepCharts, string vintage, CancellationToken cancellationToken)
    {
        var encoded = stepCharts.Encoded;
        if (encoded.Count == 0)
        {
            _logger.LogInformation("step charts: the snapshot carried no step content — nothing banked");
            return;
        }

        var now = _clock.Now;
        await _steps.Replace(encoded.ToDictionary(kv => kv.Key, kv => new BankedStepChart(vintage, now, kv.Value)), cancellationToken);
        _logger.LogInformation(
            "step charts: banked {Banked} timelines from release {Vintage} — {WithSsc} matched an .ssc, {Aligned} aligned to beats",
            encoded.Count, vintage, stepCharts.WithSsc, stepCharts.Aligned);

        await Archive(stepCharts.Files, vintage, cancellationToken);
    }

    private async Task Archive(IEnumerable<ZipArchiveEntry> entries, string vintage,
        CancellationToken cancellationToken)
    {
        if (!_store.IsConfigured)
        {
            _logger.LogInformation(
                "step charts: no step-file store configured — the raw corpus was not archived (design doc D7)");
            return;
        }

        var archived = 0;
        foreach (var entry in entries)
        {
            if (entry.Length == 0) continue;
            try
            {
                await using var stream = entry.Open();
                await _store.Put(vintage, entry.FullName.Replace('\\', '/')[StepChartsOfASnapshot.Folder.Length..], stream,
                    cancellationToken);
                archived++;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning(e, "step charts: archiving {Entry} failed — continuing", entry.FullName);
            }
        }

        _logger.LogInformation("step charts: archived {Count} step files under vintage {Vintage}", archived,
            vintage);
    }
}
