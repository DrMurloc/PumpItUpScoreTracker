using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class ChartCatalogKeeper(Func<Task<ChartCatalog>> read, IDateTimeOffsetAccessor clock,
    ILogger<ChartCatalogKeeper> logger)
{
    private static readonly TimeSpan Life = TimeSpan.FromDays(1);

    private readonly Lock _gate = new();
    private ChartCatalog? _kept;
    private DateTimeOffset _keptSince;
    private Reading? _reading;

    public Task<ChartCatalog> Get(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            if (_kept is not { } kept) return (_reading ?? Start()).Copy.WaitAsync(cancellationToken);
            if (_reading == null && clock.Now - _keptSince >= Life) Start();
            return Task.FromResult(kept);
        }
    }

    public void Forget()
    {
        lock (_gate)
        {
            _kept = null;
            _reading = null;
        }
    }

    public void Learn(MixEnum mix, Guid chartId, int noteCount)
    {
        lock (_gate)
        {
            _reading?.Learned.Add((mix, chartId, noteCount));
            if (_kept != null) _kept = With(_kept, (mix, chartId, noteCount));
        }
    }

    private Reading Start()
    {
        var reading = _reading = new Reading(clock.Now);
        reading.Copy = Read(reading);
        return reading;
    }

    private async Task<ChartCatalog> Read(Reading reading)
    {
        try
        {
            var catalog = await read().ConfigureAwait(false);
            lock (_gate)
            {
                catalog = reading.Learned.Aggregate(catalog, With);
                if (_reading == reading) (_kept, _keptSince) = (catalog, reading.Since);
            }

            return catalog;
        }
        catch (Exception e)
        {
            logger.LogError(e, "The catalog of charts could not be read");
            throw;
        }
        finally
        {
            lock (_gate)
            {
                if (_reading == reading) _reading = null;
            }
        }
    }

    private static ChartCatalog With(ChartCatalog catalog, (MixEnum Mix, Guid ChartId, int NoteCount) learned)
    {
        return catalog.In(learned.Mix).TryGetValue(learned.ChartId, out var chart)
            ? catalog.With(chart with { NoteCount = learned.NoteCount })
            : catalog;
    }

    private sealed class Reading(DateTimeOffset since)
    {
        public DateTimeOffset Since { get; } = since;

        public List<(MixEnum Mix, Guid ChartId, int NoteCount)> Learned { get; } = [];

        public Task<ChartCatalog> Copy { get; set; } = null!;
    }
}
