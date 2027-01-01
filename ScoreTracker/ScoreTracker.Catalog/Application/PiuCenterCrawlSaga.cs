using System.Globalization;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Data.Apis;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class PiuCenterCrawlSaga : IConsumer<CrawlPiuCenterCommand>,
    IConsumer<ImportPiuCenterSnapshotCommand>, IConsumer<LoadStepChartReleaseCommand>
{
    private const long LargestRelease = 128L << 20;
    private const int LongestKey = 200;
    private const int LongestMetricName = 64;
    private const decimal LargestMetric = 100_000;

    private const MixEnum MatchCatalog = MixEnum.Phoenix2;

    private readonly IExternalChartAliasRepository _aliases;
    private readonly IChartFolderBaselineRepository _baselines;
    private readonly IChartRepository _charts;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly StepChartDesk _desk;
    private readonly IGitHubClient _gitHub;
    private readonly ILogger<PiuCenterCrawlSaga> _logger;
    private readonly IMediator _mediator;
    private readonly IChartSkillMetricRepository _metrics;
    private readonly IPiuCenterClient _piuCenter;
    private readonly IStepChartReleaseRepository _releases;
    private readonly StepChartIngest _stepCharts;
    private readonly StepChartReleases _stepReleases;

    public PiuCenterCrawlSaga(IPiuCenterClient piuCenter, IExternalChartAliasRepository aliases,
        IChartSkillMetricRepository metrics, IChartRepository charts, IDateTimeOffsetAccessor clock,
        IChartFolderBaselineRepository baselines, StepChartIngest stepCharts, StepChartDesk desk, IGitHubClient gitHub,
        IStepChartReleaseRepository releases, StepChartReleases stepReleases, IMediator mediator, ILogger<PiuCenterCrawlSaga> logger)
    {
        _piuCenter = piuCenter;
        _aliases = aliases;
        _metrics = metrics;
        _charts = charts;
        _clock = clock;
        _baselines = baselines;
        _stepCharts = stepCharts;
        _desk = desk;
        _gitHub = gitHub;
        _releases = releases;
        _stepReleases = stepReleases;
        _mediator = mediator;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<CrawlPiuCenterCommand> context)
    {
        var cancellationToken = context.CancellationToken;
        var now = _clock.Now;
        var version = decimal.Parse(await _piuCenter.GetDataVersion(cancellationToken));
        var table = await _piuCenter.GetChartTable(cancellationToken);
        var catalogCharts = (await _charts.GetCharts(MatchCatalog, cancellationToken: cancellationToken))
            .ToArray();

        var aliases = await ReconcileAliases(table, catalogCharts, now, cancellationToken);
        var resolved = ResolvedIn(aliases, table);

        await FillMetricGaps(resolved, table, version, cancellationToken);
        await RebuildFolderBaselines(catalogCharts, context, cancellationToken);
    }

    public async Task Consume(ConsumeContext<ImportPiuCenterSnapshotCommand> context)
    {
        var (uploadedAt, cancellationToken) = (_clock.Now, context.CancellationToken);
        using var turn = await _desk.TakeTurn(cancellationToken);
        using var file = new SnapshotFile(new MemoryStream(context.Message.SnapshotZip), _logger);
        var snapshot = await Read(file, cancellationToken);
        await _releases.TryBegin(uploadedAt, file.Number, uploadedAt, cancellationToken);
        await Bank(snapshot, file.Number, context);
        await _releases.Finish(uploadedAt, file.Number, _clock.Now, snapshot.Keys, cancellationToken);
    }

    public async Task Consume(ConsumeContext<LoadStepChartReleaseCommand> context)
    {
        var (release, cancellationToken) = (context.Message.Release, context.CancellationToken);
        try
        {
            using var turn = await _desk.TakeTurn(cancellationToken);
            if (await _stepReleases.NextOf([release], cancellationToken) != null)
            {
                if (await _releases.TryBegin(release.PublishedAt, release.Number, _clock.Now, cancellationToken)) await Load(release, context);
                else _logger.LogWarning("Release {Number} was begun a moment ago by another copy of the site, so this one leaves it alone", release.Number);
            }

            _desk.IsLoaded();
        }
        catch (Exception e)
        {
            _desk.Write(work => work.Step == StepChartStep.Loading ? work with { StoppedBy = e.GetBaseException().Message.Split('\n')[0] } : work);
            throw;
        }
        finally
        {
            await _mediator.Publish(new StepChartsChangedEvent());
        }
    }

    private async Task Load(StepChartRelease release, ConsumeContext context)
    {
        try
        {
            if (release.File == null) throw new InvalidOperationException($"Release {release.Number:000000} has no file called piucenter-snapshot-{release.Number:000000}.zip yet. It’s looked for again with the next hour’s run.");
            if (release.Size > LargestRelease) throw new UnfitSnapshotException($"Its file is {release.Size >> 20:N0} MB, and a release has about 35.");
            await using var zip = await _gitHub.Download(release, context.CancellationToken);
            using var file = new SnapshotFile(zip, _logger);
            if (file.Number != release.Number) throw new UnfitSnapshotException($"It’s called {release.Number:000000}, and its version.txt says {file.Number:000000}.");
            var snapshot = await Read(file, context.CancellationToken);
            var lost = await _stepReleases.LostBy(release.Number, snapshot.Keys, context.CancellationToken);
            if (lost.Count > 0) throw new UnfitSnapshotException($"{lost.Count:N0} {(lost.Count == 1 ? "chart" : "charts")} of the release before {(lost.Count == 1 ? "is" : "are")} missing.", $"{string.Join(", ", lost.Take(10))}{(lost.Count > 10 ? " and others" : "")}");
            await Bank(snapshot, release.Number, context);
            await _releases.Finish(release.PublishedAt, release.Number, _clock.Now, snapshot.Keys, context.CancellationToken);
        }
        catch (UnfitSnapshotException e)
        {
            await _releases.Refuse(release.PublishedAt, e.InFull, context.CancellationToken);
            throw new InvalidOperationException(e.AsACrash($"Release {release.Number:000000} wasn’t loaded."));
        }
        catch (Exception)
        {
            await _releases.LetGo(release.PublishedAt, CancellationToken.None);
            throw;
        }
    }

    private async Task<SnapshotInMemory> Read(SnapshotFile file, CancellationToken cancellationToken)
    {
        _logger.LogInformation("piucenter snapshot import: release {Number}, {Count} listed charts", file.Number, file.Table.Count);
        var catalogCharts = (await _charts.GetCharts(MatchCatalog, cancellationToken: cancellationToken)).ToArray();
        var stepCharts = new StepChartsOfASnapshot(file.Archive, await _charts.GetCatalog(cancellationToken), _logger);
        var (aliases, newAliases) = Reconcile(await _aliases.GetAliases(PiuCenterMetrics.Source, cancellationToken), file.Table, catalogCharts, _clock.Now);
        var resolved = ResolvedIn(aliases, file.Table).ToDictionary(alias => alias.ExternalKey, StringComparer.OrdinalIgnoreCase);

        var (keys, metrics) = (new List<string>(), new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        foreach (var listing in file.Table.OrderBy(listing => listing.ExternalKey, StringComparer.Ordinal))
        {
            if (file.PageOf(listing.ExternalKey) is not var (page, steps)) continue;
            if (listing.ExternalKey.Length > LongestKey) throw new UnfitSnapshotException($"The name {listing.ExternalKey} is too long to keep.");
            keys.Add(listing.ExternalKey);
            if (!resolved.TryGetValue(listing.ExternalKey, out var alias) || alias.ExternalKey != listing.ExternalKey && metrics.ContainsKey(alias.ChartId!.Value)) continue;
            var chartId = alias.ChartId!.Value;
            metrics[chartId] = BuildMetrics(chartId, file.Number, page, listing, file.PracticeOf(listing.ExternalKey), file.PredictionOf(listing.ExternalKey));
            if (metrics[chartId].FirstOrDefault(IsTooLong) is { } tooLong) throw new UnfitSnapshotException($"{listing.ExternalKey} has a number that’s too long to keep: {tooLong.MetricName}, {tooLong.Value}.");
            if (steps.Taps.Count > 0 || steps.Holds.Count > 0) SnapshotFile.Readable($"The step chart of {listing.ExternalKey}", () => stepCharts.Read(chartId, steps));
        }

        stepCharts.AddPaces();
        return new SnapshotInMemory(keys, newAliases, catalogCharts, metrics, stepCharts);
    }

    private static bool IsTooLong(ChartSkillMetric metric) => metric.MetricName.Length > LongestMetricName || metric.MetricName != PiuCenterMetrics.DataVersion && Math.Abs(metric.Value) >= LargestMetric;

    private async Task Bank(SnapshotInMemory snapshot, int number, ConsumeContext context)
    {
        if (snapshot.NewAliases.Count > 0) await _aliases.SaveAliases(PiuCenterMetrics.Source, snapshot.NewAliases, context.CancellationToken);
        await _metrics.ReplaceChartMetrics(PiuCenterMetrics.Source, snapshot.Metrics, context.CancellationToken);
        _logger.LogInformation("piucenter snapshot import: banked metrics for {Banked} of {Total} charts", snapshot.Metrics.Count, snapshot.Keys.Count);
        await _stepCharts.Bank(snapshot.StepCharts, number.ToString(CultureInfo.InvariantCulture), context.CancellationToken);
        await RebuildFolderBaselines(snapshot.CatalogCharts, context, context.CancellationToken);
    }

    private sealed record SnapshotInMemory(IReadOnlyList<string> Keys, IReadOnlyList<ExternalChartAlias> NewAliases, IReadOnlyList<Chart> CatalogCharts, IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>> Metrics, StepChartsOfASnapshot StepCharts);

    private static ExternalChartAlias[] ResolvedIn(IReadOnlyList<ExternalChartAlias> aliases,
        IReadOnlyList<PiuCenterChartListing> table)
    {
        var listedKeys = table.Select(t => t.ExternalKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return aliases
            .Where(a => !PiuCenterKeyParser.IsRejected(a.ExternalKey))
            .Where(a => a.ChartId != null && a.Status != ExternalAliasStatus.NotFound)
            .Where(a => listedKeys.Contains(a.ExternalKey))
            .GroupBy(a => a.ExternalKey, StringComparer.OrdinalIgnoreCase).Select(g => g.First())
            .ToArray();
    }

    private async Task<IReadOnlyList<ExternalChartAlias>> ReconcileAliases(
        IReadOnlyList<PiuCenterChartListing> table, IReadOnlyList<Chart> catalogCharts, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var (aliases, updates) = Reconcile(await _aliases.GetAliases(PiuCenterMetrics.Source, cancellationToken), table, catalogCharts, now);
        if (updates.Count > 0) await _aliases.SaveAliases(PiuCenterMetrics.Source, updates, cancellationToken);
        return aliases;
    }

    private (IReadOnlyList<ExternalChartAlias> Aliases, IReadOnlyList<ExternalChartAlias> Updates) Reconcile(IReadOnlyList<ExternalChartAlias> before,
        IReadOnlyList<PiuCenterChartListing> table, IReadOnlyList<Chart> catalogCharts, DateTimeOffset now)
    {
        var known = before.ToDictionary(a => a.ExternalKey, StringComparer.OrdinalIgnoreCase);
        var matchIndex = BuildMatchIndex(catalogCharts);
        var alreadyResolved = known.Values
            .Where(a => a.ChartId != null && a.Status != ExternalAliasStatus.NotFound)
            .Where(a => !PiuCenterKeyParser.IsRejected(a.ExternalKey))
            .Select(a => a.ChartId!.Value)
            .ToHashSet();

        var updates = new Dictionary<string, ExternalChartAlias>(StringComparer.OrdinalIgnoreCase);
        foreach (var listing in table)
        {
            if (PiuCenterKeyParser.IsRejected(listing.ExternalKey) || updates.ContainsKey(listing.ExternalKey)) continue;

            if (known.TryGetValue(listing.ExternalKey, out var existing))
            {
                if (existing.Status == ExternalAliasStatus.NotFound)
                    updates.Add(existing.ExternalKey, existing with { Status = ExternalAliasStatus.Auto, LastCheckedAt = now });
                else if (existing.ChartId == null && existing.Status == ExternalAliasStatus.Auto
                                                  && TryMatch(matchIndex, listing) is { } rematched
                                                  && alreadyResolved.Add(rematched))
                    updates.Add(existing.ExternalKey, existing with { ChartId = rematched, LastCheckedAt = now });
            }
            else
            {
                var chartId = TryMatch(matchIndex, listing);
                if (chartId != null && !alreadyResolved.Add(chartId.Value)) chartId = null;
                updates.Add(listing.ExternalKey, new ExternalChartAlias(listing.ExternalKey, chartId, ExternalAliasStatus.Auto, now));
                if (chartId == null)
                    _logger.LogInformation("piucenter key {Key} has no auto-match — parked for admin resolution",
                        listing.ExternalKey);
            }
        }

        foreach (var (key, update) in updates) known[key] = update;
        return (known.Values.ToArray(), updates.Values.ToArray());
    }

    private async Task FillMetricGaps(IReadOnlyList<ExternalChartAlias> resolved,
        IReadOnlyList<PiuCenterChartListing> table, decimal version, CancellationToken cancellationToken)
    {
        var listingByKey = table.ToDictionary(t => t.ExternalKey);
        var versionByChart =
            (await _metrics.GetMetrics(resolved.Select(a => a.ChartId!.Value), PiuCenterMetrics.Source,
                cancellationToken))
            .Where(m => m.MetricName == PiuCenterMetrics.DataVersion)
            .ToDictionary(m => m.ChartId, m => m.Value);
        var gaps = resolved
            .Where(a => !versionByChart.TryGetValue(a.ChartId!.Value, out var have) || have != version)
            .ToArray();
        if (gaps.Length == 0) return;

        _logger.LogInformation("piucenter crawl: fetching {Count} chart pages for data release {Version}",
            gaps.Length, version);
        var practiceByKey = (await _piuCenter.GetPracticeLists(cancellationToken))
            .GroupBy(e => e.ExternalKey)
            .ToDictionary(g => g.Key, g => g.ToArray());
        var predictions = await _piuCenter.GetDifficultyPredictions(cancellationToken);

        var fetched = new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>();
        foreach (var alias in gaps)
        {
            var page = await _piuCenter.GetChartPage(alias.ExternalKey, cancellationToken);
            if (page == null)
            {
                _logger.LogWarning("piucenter chart page {Key} is listed but missing — skipped", alias.ExternalKey);
                continue;
            }

            fetched[alias.ChartId!.Value] = BuildMetrics(alias.ChartId.Value, version, page,
                listingByKey.GetValueOrDefault(alias.ExternalKey),
                practiceByKey.GetValueOrDefault(alias.ExternalKey),
                predictions.TryGetValue(alias.ExternalKey, out var prediction) ? prediction : null);
        }

        await _metrics.ReplaceChartMetrics(PiuCenterMetrics.Source, fetched, cancellationToken);
        _logger.LogInformation("piucenter crawl: banked metrics for {Fetched}/{Total} gap charts", fetched.Count,
            gaps.Length);
    }

    private async Task RebuildFolderBaselines(IReadOnlyList<Chart> catalogCharts,
        IPublishEndpoint publisher, CancellationToken cancellationToken)
    {
        var metricsByChart = await _metrics.GetMetricsByChart(PiuCenterMetrics.Source, cancellationToken);
        if (metricsByChart.Count == 0)
        {
            _logger.LogInformation("piucenter: no banked metrics, folder baselines left alone");
            return;
        }

        var profiles = metricsByChart.ToDictionary(kv => kv.Key, kv => ChartBadgeProfile.From(kv.Key, kv.Value));
        var typeById = catalogCharts.ToDictionary(c => c.Id, c => c.Type);

        var catalog = await _charts.GetCatalog(cancellationToken);
        var onPhoenix = catalog.In(MixEnum.Phoenix);

        var folders = new Dictionary<(MixEnum Mix, ChartType Type, int Level), List<ChartBadgeProfile>>();
        foreach (var chart in catalog.Charts.SelectMany(lineage => lineage.On))
        {
            if (!profiles.TryGetValue(chart.Id, out var profile)) continue;
            if (!typeById.TryGetValue(chart.Id, out var type)) continue;
            var key = (chart.Mix, type, (int)chart.Level);
            if (!folders.TryGetValue(key, out var members)) folders[key] = members = new List<ChartBadgeProfile>();
            members.Add(profile.WithNoteCount(chart.NoteCount ??
                (chart.Mix == MixEnum.Phoenix2 ? onPhoenix.GetValueOrDefault(chart.Id)?.NoteCount : null)));
        }

        var byMix = folders
            .GroupBy(kv => kv.Key.Mix)
            .ToDictionary(g => g.Key, g => g
                .SelectMany(kv => FolderBaselineBuilder.Build(kv.Key.Mix, kv.Key.Type, kv.Key.Level,
                    PeersOf(folders, kv.Key)))
                .ToArray());

        foreach (var (mix, baselines) in byMix)
            await _baselines.ReplaceBaselines(mix, baselines, cancellationToken);

        _logger.LogInformation(
            "piucenter: rebuilt folder baselines — {Rows} rows across {Folders} folders in {Mixes} mixes",
            byMix.Values.Sum(b => b.Length), folders.Count, byMix.Count);

        await publisher.Publish(new PiuCenterDataIngestedEvent(byMix.Keys.ToArray()), cancellationToken);
    }

    private static IReadOnlyCollection<ChartBadgeProfile> PeersOf(
        IReadOnlyDictionary<(MixEnum Mix, ChartType Type, int Level), List<ChartBadgeProfile>> folders,
        (MixEnum Mix, ChartType Type, int Level) key)
    {
        var peers = new List<ChartBadgeProfile>();
        for (var level = key.Level - 1; level <= key.Level + 1; level++)
            if (folders.TryGetValue((key.Mix, key.Type, level), out var members))
                peers.AddRange(members);
        return peers;
    }

    private static List<ChartSkillMetric> BuildMetrics(Guid chartId, decimal version, PiuCenterChartPage page,
        PiuCenterChartListing? listing, IReadOnlyList<PiuCenterPracticeEntry>? practice, decimal? prediction)
    {
        var rows = new List<ChartSkillMetric>
        {
            new(chartId, PiuCenterMetrics.DataVersion, version, null)
        };
        var nps = page.Nps ?? listing?.Nps;
        if (nps != null) rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.Nps, nps.Value, null));
        if (listing != null)
        {
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.SustainTime, listing.SustainTime, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.TimeUnderTension, listing.TimeUnderTension,
                null));
        }

        if (prediction != null)
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.DifficultyPrediction, prediction.Value, null));

        if (page.TapRows > 0 || page.HoldRows > 0)
        {
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.TapRows, page.TapRows, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.HoldRows, page.HoldRows, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.HoldTicks, page.HoldTickSum, null));
        }

        for (var i = 0; i < page.SkillSummary.Count; i++)
            rows.Add(new ChartSkillMetric(chartId, $"{PiuCenterMetrics.Top3Prefix}{page.SkillSummary[i]}", i + 1,
                null));

        if (page.SegmentCount > 0)
            foreach (var (skill, count) in page.SegmentSkillCounts)
                rows.Add(new ChartSkillMetric(chartId, $"{PiuCenterMetrics.BadgeFractionPrefix}{skill}",
                    Math.Round((decimal)count / page.SegmentCount, 4), null));

        foreach (var skill in page.LastSegmentSkills)
            rows.Add(new ChartSkillMetric(chartId, $"{PiuCenterMetrics.LastSegmentPrefix}{skill}", 1, null));
        rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.LastSegmentIsPeak,
            page.LastSegmentIsPeak ? 1 : 0, null));

        if (page.Crux is { } crux)
        {
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.CruxLevel, crux.Level, null));
            if (crux.Peakiness != null)
                rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.CruxPeakiness, crux.Peakiness.Value, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.CruxPosition, crux.Position, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.CruxDuration, crux.Duration, null));
            if (crux.Enps != null)
                rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.CruxEnps, crux.Enps.Value, null));
            for (var i = 0; i < crux.Badges.Count; i++)
                rows.Add(new ChartSkillMetric(chartId,
                    Truncate($"{PiuCenterMetrics.CruxBadgePrefix}{crux.Badges[i]}", 64), i + 1, null));
        }

        if (page.Stance is { } stance)
        {
            if (stance.IsDoubles)
            {
                rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.PadShareMid4, stance.PadShareMid4, null));
                rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.PadShareMid6, stance.PadShareMid6, null));
            }

            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.StanceDiagonal, stance.Diagonal, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.StanceSideOn, stance.SideOn, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.StanceCrossed, stance.Crossed, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.BracketRowShare, stance.BracketRowShare, null));
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.RepeatedPanelShare,
                stance.RepeatedPanelShare, null));
        }

        if (page.ChartSpanSeconds > 0)
        {
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.ChartSpan, page.ChartSpanSeconds, null));
        }

        if (page.Pack != null)
            rows.Add(new ChartSkillMetric(chartId, PiuCenterMetrics.PackIsPhoenix,
                page.Pack.Equals("PHOENIX", StringComparison.OrdinalIgnoreCase) ? 1 : 0, null));

        foreach (var (label, count) in page.RareSkillCounts)
            rows.Add(new ChartSkillMetric(chartId, Truncate($"{PiuCenterMetrics.RarePrefix}{label}", 64), count,
                null));

        if (practice != null)
            foreach (var entry in practice)
                rows.Add(new ChartSkillMetric(chartId,
                    Truncate($"{PiuCenterMetrics.PracticeRankPrefix}{entry.Skill}", 64), entry.Rank, null));

        return rows
            .GroupBy(r => r.MetricName, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }

    private static Dictionary<string, Guid?> BuildMatchIndex(IReadOnlyList<Chart> catalogCharts)
    {
        var index = new Dictionary<string, Guid?>();
        var relaxed = new Dictionary<string, Guid?>();
        foreach (var chart in catalogCharts)
        {
            var sord = chart.Type switch
            {
                ChartType.Single => "singles",
                ChartType.Double => "doubles",
                _ => null
            };
            if (sord == null) continue;
            var variant = chart.Song.Type switch
            {
                SongType.Remix => "REMIX",
                SongType.ShortCut => "SHORTCUT",
                SongType.FullSong => "FULLSONG",
                _ => "ARCADE"
            };
            var song = PiuCenterKeyParser.Normalize(chart.Song.Name);
            var artist = chart.Song.Artist.ToString();
            var key = $"{song}|{PiuCenterKeyParser.Normalize(artist)}|{sord}|{(int)chart.Level}|{variant}";
            index[key] = index.ContainsKey(key) ? null : chart.Id;

            var bare = PiuCenterKeyParser.StripTrailingParenthetical(artist);
            if (bare.Length == 0 || bare.Length == artist.Length) continue;
            var relaxedKey = $"{song}|{PiuCenterKeyParser.Normalize(bare)}|{sord}|{(int)chart.Level}|{variant}";
            relaxed[relaxedKey] = relaxed.ContainsKey(relaxedKey) ? null : chart.Id;
        }

        foreach (var (key, id) in relaxed)
            if (!index.ContainsKey(key))
                index[key] = id;

        return index;
    }

    private static Guid? TryMatch(IReadOnlyDictionary<string, Guid?> matchIndex, PiuCenterChartListing listing)
    {
        if (!PiuCenterKeyParser.TryParse(listing.ExternalKey, out var parts)) return null;
        var sord = listing.Type == ChartType.Single ? "singles" : "doubles";
        var variant = listing.Variant.StartsWith("HALFDOUBLE_", StringComparison.Ordinal)
            ? listing.Variant["HALFDOUBLE_".Length..]
            : listing.Variant;
        var key =
            $"{PiuCenterKeyParser.Normalize(parts.SongPart)}|{PiuCenterKeyParser.Normalize(parts.ArtistPart)}|{sord}|{listing.Level}|{variant}";
        return matchIndex.GetValueOrDefault(key);
    }
}
