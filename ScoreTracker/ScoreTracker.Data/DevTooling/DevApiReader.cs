using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Data.DevTooling;

internal sealed class DevApiReader
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web);

    private static readonly string[] TierLists = { "score-difficulty", "pass-difficulty", "pg-difficulty" };

    internal static IReadOnlyList<string> RouteTemplates { get; } = new[]
    {
        "api/v2/mixes",
        "api/v2/versions",
        "api/v2/songs",
        "api/v2/charts",
        "api/v2/players/{playerId}/scores"
    }.Concat(TierLists.Select(t => $"api/v2/tier-lists/{t}")).ToArray();

    private readonly IMemoryCache _cache;
    private readonly IDevCatalogWriter _writer;
    private readonly string _baseUrl;

    public DevApiReader(IDevCatalogWriter writer, string baseUrl, IMemoryCache cache)
    {
        _writer = writer;
        _baseUrl = baseUrl;
        _cache = cache;
    }

    public async Task Populate(string apiToken, Guid localUserId, Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        using var client = new HttpClient();
        client.BaseAddress = new Uri(_baseUrl, UriKind.Absolute);
        client.Timeout = TimeSpan.FromMinutes(5);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"dev:{apiToken}")));

        reportProgress("Downloading mixes…");
        var mixes = await Page<MixWire>(client, "api/v2/mixes", reportProgress, cancellationToken);

        var songs = new Dictionary<string, DevSongRow>(StringComparer.Ordinal);
        var charts = new List<DevChartRow>();
        var versions = new List<DevMixVersionRow>();
        var tierLists = new List<DevTierListRow>();
        var scoringLevels = new List<DevScoringLevelRow>();

        foreach (var wire in mixes)
        {
            if (!Enum.TryParse<MixEnum>(wire.Name, out var mix)) continue;

            reportProgress($"Downloading {wire.DisplayName}…");

            foreach (var version in await Page<VersionWire>(client, $"api/v2/versions?mix={wire.Name}",
                         reportProgress, cancellationToken, skipMissing: true))
                versions.Add(new DevMixVersionRow(mix, version.Name, version.ReleaseDate, version.SortOrder));

            foreach (var song in await Page<SongWire>(client, $"api/v2/songs?mix={wire.Name}",
                         reportProgress, cancellationToken))
                songs.TryAdd(song.Name, new DevSongRow(song.Name, song.Type, song.Artist,
                    song.DurationSeconds, song.ImageUrl, song.Bpm?.Min, song.Bpm?.Max));

            foreach (var chart in await Page<ChartWire>(client, $"api/v2/charts?mix={wire.Name}",
                         reportProgress, cancellationToken))
            {
                if (!Enum.TryParse<MixEnum>(chart.OriginalMix, out var originalMix)) originalMix = mix;
                charts.Add(new DevChartRow(chart.Id, mix, originalMix, chart.SongName, chart.Type,
                    chart.Level, chart.NoteCount, chart.PlayerCount, chart.StepArtist, chart.LegacySlot,
                    chart.AddedInVersion, chart.Channel, chart.IsGhost));
                if (chart.ScoringLevel is not null)
                    scoringLevels.Add(new DevScoringLevelRow(mix, chart.Id, chart.ScoringLevel.Value));
            }

            foreach (var list in TierLists)
            foreach (var entry in await Page<TierListWire>(client,
                         $"api/v2/tier-lists/{list}?mix={wire.Name}", reportProgress,
                         cancellationToken, skipMissing: true))
                tierLists.Add(new DevTierListRow(StoredName(list, mix), mix, entry.ChartId,
                    entry.Category, entry.Order));

        }

        reportProgress($"Writing {charts.Count:N0} charts to the local database…");
        await _writer.ReplaceCatalog(new DevCatalogSnapshot(
            songs.Values.ToArray(), charts, tierLists, scoringLevels, versions), cancellationToken);

        var scores = new List<DevScoreRow>();
        foreach (var wire in mixes.Where(m => m.IsPrimary))
        {
            if (!Enum.TryParse<MixEnum>(wire.Name, out var mix)) continue;

            reportProgress($"Downloading your {wire.DisplayName} scores…");
            foreach (var score in await Page<ScoreWire>(client,
                         $"api/v2/players/me/scores?mix={wire.Name}", reportProgress, cancellationToken))
                scores.Add(new DevScoreRow(score.ChartId, mix, score.RecordedAt, score.Score,
                    score.LetterGrade, score.Plate, score.IsBroken, score.Source,
                    score.Judgments?.Perfects, score.Judgments?.Greats, score.Judgments?.Goods,
                    score.Judgments?.Bads, score.Judgments?.Misses, score.Judgments?.MaxCombo));
        }

        reportProgress($"Writing {scores.Count:N0} scores…");
        await _writer.ReplaceUserScores(localUserId, scores, cancellationToken);

        if (_cache is MemoryCache concrete) concrete.Clear();

        reportProgress("Done.");
    }

    private static string Route(string path)
    {
        return RouteTemplates.Contains(path)
            ? path
            : throw new InvalidOperationException($"{path} is not in RouteTemplates.");
    }

    private static string StoredName(string route, MixEnum mix)
    {
        return route switch
        {
            "score-difficulty" => "Scores",
            "pg-difficulty" => "PG",
            _ => mix.UsesLegacyScoring() ? "Difficulty" : "Pass Count"
        };
    }

    internal static async Task<IReadOnlyList<T>> Page<T>(HttpClient client, string path,
        Action<string> reportProgress, CancellationToken cancellationToken, bool skipMissing = false)
    {
        var all = new List<T>();
        var next = path;
        while (next is not null)
        {
            var url = next;
            var page = await WithRetries(async () =>
            {
                using var response = await Get(client, url, reportProgress, cancellationToken);
                if (skipMissing && response.StatusCode == HttpStatusCode.NotFound) return null;

                response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                return await JsonSerializer.DeserializeAsync<PageWire<T>>(stream, Wire, cancellationToken);
            }, cancellationToken);

            if (page is null) return all;
            if (page.Data is not null) all.AddRange(page.Data);
            next = page.Next;
        }

        return all;
    }

    private const int MaxRetries = 3;
    private static readonly TimeSpan RetryBaseDelay = TimeSpan.FromSeconds(1);

    private const int MaxRateLimitWaits = 3;
    private static readonly TimeSpan DefaultRateLimitWait = TimeSpan.FromSeconds(60);

    private static readonly TimeSpan RateLimitMargin = TimeSpan.FromSeconds(1);

    private static async Task<HttpResponseMessage> Get(HttpClient client, string url,
        Action<string> reportProgress, CancellationToken cancellationToken)
    {
        for (var waited = 0;; waited++)
        {
            var response = await client.GetAsync(url, cancellationToken);
            if (response.StatusCode != HttpStatusCode.TooManyRequests || waited >= MaxRateLimitWaits)
                return response;

            var wait = (response.Headers.RetryAfter?.Delta ?? DefaultRateLimitWait) + RateLimitMargin;
            response.Dispose();

            reportProgress($"Rate limited by the API — waiting {wait.TotalSeconds:N0}s…");
            await Task.Delay(wait, cancellationToken);
        }
    }

    private static async Task<T> WithRetries<T>(Func<Task<T>> attempt, CancellationToken cancellationToken)
    {
        for (var retry = 0;; retry++)
            try
            {
                return await attempt();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e) when (retry < MaxRetries && IsTransient(e))
            {
                await Task.Delay(RetryBaseDelay * (1 << retry), cancellationToken);
            }
    }

    private static bool IsTransient(Exception e)
    {
        return e switch
        {
            HttpRequestException { StatusCode: { } status } =>
                status >= HttpStatusCode.InternalServerError
                || status is HttpStatusCode.RequestTimeout,
            HttpRequestException => true,
            IOException => true,
            OperationCanceledException => true,
            _ => false
        };
    }

    private sealed record PageWire<T>(T[]? Data, string? Next);

    private sealed record MixWire(string Name, string DisplayName, bool IsPrimary);

    private sealed record BpmWire(decimal? Min, decimal? Max);

    private sealed record SongWire(string Name, string Type, string Artist, int DurationSeconds,
        string ImageUrl, BpmWire? Bpm);

    private sealed record ChartWire(Guid Id, string Mix, string OriginalMix, string SongName, string Type,
        int Level, int? NoteCount, int PlayerCount, string? StepArtist, string? LegacySlot,
        double? ScoringLevel, string? AddedInVersion = null, DateOnly? AddedOn = null, string? Channel = null,
        bool IsGhost = false);

    private sealed record VersionWire(string Name, DateOnly? ReleaseDate, int SortOrder, int ChartCount);

    private sealed record TierListWire(Guid ChartId, string Category, int Order);


    private sealed record JudgmentsWire(int? Perfects, int? Greats, int? Goods, int? Bads, int? Misses,
        int? MaxCombo = null);

    private sealed record ScoreWire(Guid ChartId, DateTimeOffset RecordedAt, string? Source, int? Score,
        string? LetterGrade, string? Plate, bool IsBroken, JudgmentsWire? Judgments);
}
