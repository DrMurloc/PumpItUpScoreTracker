using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Wiring;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed partial class GitHubClient(HttpClient questions, HttpClient files, IOptions<StepFilesConfiguration> configuration) : IGitHubClient
{
    private const string Collection = "repos/rayden-61/PIU-Simfiles";
    private const string CollectionsBranch = "stepp1-phoenix";
    private const string CollectionsFolder = "17 - PHOENIX 2";
    private const string Repository = "repos/DrMurloc/PiuScoresStepfiles";
    private const string Branch = "main";
    private const string Workflow = $"{Repository}/actions/workflows/step-chart-release.yml";
    private const string Over = "completed";
    private const string Us = "PIU-Scores";
    private const int Megabyte = 1 << 20;

    private static readonly TimeSpan LongestDownload = TimeSpan.FromMinutes(10);

    private static readonly HttpClient Questions = new(new SocketsHttpHandler { AllowAutoRedirect = false, PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 32 * Megabyte };
    private static readonly HttpClient Files = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }) { Timeout = TimeSpan.FromMinutes(1), MaxResponseContentBufferSize = Megabyte, DefaultRequestHeaders = { { "User-Agent", Us } } };

    private readonly string? _token = configuration.Value.GitHubToken?.Trim();

    public GitHubClient(IOptions<StepFilesConfiguration> configuration) : this(Questions, Files, configuration)
    {
    }

    public bool HasToken => !string.IsNullOrEmpty(_token);

    public async Task<PublicCollection> GetCollection(CancellationToken cancellationToken)
    {
        var day = await Ask($"{Collection}/commits?sha={CollectionsBranch}&path={Uri.EscapeDataString(CollectionsFolder)}&per_page=1", commits => commits[0].GetProperty("commit").GetProperty("committer").GetProperty("date").GetDateTimeOffset(), cancellationToken);
        return new PublicCollection(DateOnly.FromDateTime(day.UtcDateTime), await FilesOf(Collection, CollectionsBranch, cancellationToken));
    }

    public async Task<IReadOnlySet<string>> GetRepositoryFiles(CancellationToken cancellationToken) => (await FilesOf(Repository, Branch, cancellationToken)).ToHashSet(StringComparer.Ordinal);

    public Task<IReadOnlyList<StepChartRelease>> GetReleases(CancellationToken cancellationToken) => Ask($"{Repository}/releases?per_page=30", ReleasesIn, cancellationToken);

    public async Task<ReleaseInNumbers?> GetNumbers(StepChartRelease release, CancellationToken cancellationToken)
    {
        if (release.Summary == null) return null;
        try
        {
            using var summary = JsonDocument.Parse(await files.GetStringAsync(release.Summary, cancellationToken));
            return new ReleaseInNumbers(summary.RootElement.GetProperty("songs").GetArrayLength(), Number("taken"), Number("charts"), Number("new"), Number("unchanged"));

            int Number(string name) => summary.RootElement.GetProperty(name).GetInt32();
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException || e is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    public async Task<Stream> Download(StepChartRelease release, CancellationToken cancellationToken)
    {
        using var inTime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        inTime.CancelAfter(LongestDownload);
        var file = new FileStream(Path.Combine(Path.GetTempPath(), $"step-charts-{release.PublishedAt.UtcDateTime:yyyyMMddHHmmss}.zip"),
            new FileStreamOptions { Mode = FileMode.Create, Access = FileAccess.ReadWrite, Share = FileShare.None, Options = FileOptions.Asynchronous | FileOptions.DeleteOnClose });
        try
        {
            using var answer = await files.GetAsync(release.File, HttpCompletionOption.ResponseHeadersRead, inTime.Token);
            if (!answer.IsSuccessStatusCode) throw new HttpRequestException($"GitHub answered {(int)answer.StatusCode} for the release’s file.", null, answer.StatusCode);
            await using var content = await answer.Content.ReadAsStreamAsync(inTime.Token);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var piece = new byte[81920];
            for (int count; file.Length <= release.Size && (count = await content.ReadAsync(piece, inTime.Token)) > 0;)
            {
                hash.AppendData(piece, 0, count);
                await file.WriteAsync(piece.AsMemory(0, count), inTime.Token);
            }

            if (file.Length != release.Size || release.Sha256 != null && !release.Sha256.Equals(Convert.ToHexString(hash.GetHashAndReset()), StringComparison.OrdinalIgnoreCase))
                throw new HttpRequestException("The release’s file didn’t arrive whole.");
            file.Position = 0;
            return file;
        }
        catch (Exception e)
        {
            await file.DisposeAsync();
            if (e is OperationCanceledException && !cancellationToken.IsCancellationRequested) throw new HttpRequestException("The release’s file took too long to arrive.", e);
            throw;
        }
    }

    public Task<GitHubRun?> GetOpenRun(CancellationToken cancellationToken) =>
        Send(HttpMethod.Get, $"{Workflow}/runs?per_page=10", true, null, runs => runs.GetProperty("workflow_runs").EnumerateArray().Select(RunIn).FirstOrDefault(run => !run.IsOver), cancellationToken);

    public async Task<GitHubRun> StartRun(CancellationToken cancellationToken)
    {
        var start = new { @ref = Branch, inputs = new { anyway = "false", publish = "true" } };
        return await Send(HttpMethod.Post, $"{Workflow}/dispatches", true, start, run => new GitHubRun(run.GetProperty("workflow_run_id").GetInt64(), new Uri(run.GetProperty("html_url").GetString()!)), cancellationToken);
    }

    public async Task<GitHubRun> GetRun(long id, CancellationToken cancellationToken)
    {
        var run = await Send(HttpMethod.Get, $"{Repository}/actions/runs/{id}", true, null, RunIn, cancellationToken);
        return run with { Steps = await Send(HttpMethod.Get, $"{Repository}/actions/runs/{id}/jobs", true, null, StepsIn, cancellationToken) };
    }

    private static GitHubRun RunIn(JsonElement run) => new(run.GetProperty("id").GetInt64(), new Uri(run.GetProperty("html_url").GetString()!))
    {
        CreatedAt = run.GetProperty("created_at").GetDateTimeOffset(), IsOver = run.GetProperty("status").GetString() == Over, Conclusion = run.GetProperty("conclusion").GetString()
    };

    private static IReadOnlyList<GitHubStep> StepsIn(JsonElement jobs) =>
        jobs.GetProperty("jobs").EnumerateArray().Where(job => job.TryGetProperty("steps", out _)).SelectMany(job => job.GetProperty("steps").EnumerateArray()).Select(step => new GitHubStep(step.GetProperty("name").GetString()!, step.GetProperty("conclusion").GetString())).ToArray();

    private static IReadOnlyList<StepChartRelease> ReleasesIn(JsonElement releases)
    {
        return releases.EnumerateArray().Where(release => !release.GetProperty("draft").GetBoolean() && !release.GetProperty("prerelease").GetBoolean())
            .Select(release => (Release: release, Name: SnapshotTag().Match(release.GetProperty("tag_name").GetString()!))).Where(each => each.Name.Success).Select(each =>
            {
                var number = each.Name.Groups[1].Value;
                var assets = each.Release.GetProperty("assets").EnumerateArray().Where(asset => asset.GetProperty("state").GetString() == "uploaded").ToLookup(asset => asset.GetProperty("name").GetString()!);
                var file = assets[$"piucenter-snapshot-{number}.zip"].Select(asset => (JsonElement?)asset).FirstOrDefault();
                return new StepChartRelease(int.Parse(number, CultureInfo.InvariantCulture), each.Release.GetProperty("published_at").GetDateTimeOffset(), AddressOf(file), file?.GetProperty("size").GetInt64() ?? 0)
                    { Sha256 = HashOf(file), Summary = AddressOf(assets["summary.json"].Select(asset => (JsonElement?)asset).FirstOrDefault()) };
            }).ToArray();
    }

    private static Uri? AddressOf(JsonElement? asset) => asset?.GetProperty("browser_download_url").GetString() is { } address ? new Uri(address) : null;

    private static string? HashOf(JsonElement? asset) => asset?.TryGetProperty("digest", out var digest) == true && digest.GetString() is { } hash && hash.StartsWith("sha256:", StringComparison.Ordinal) ? hash["sha256:".Length..] : null;

    private async Task<IReadOnlyList<string>> FilesOf(string repository, string branch, CancellationToken cancellationToken)
    {
        return await Ask($"{repository}/git/trees/{branch}?recursive=1", tree => !tree.GetProperty("truncated").GetBoolean()
            ? tree.GetProperty("tree").EnumerateArray().Select(file => file.GetProperty("path").GetString()!).ToArray()
            : throw new HttpRequestException("GitHub’s list of the step files came back cut short."), cancellationToken);
    }

    private async Task<T> Ask<T>(string question, Func<JsonElement, T> read, CancellationToken cancellationToken)
    {
        try
        {
            return await Send(HttpMethod.Get, question, false, null, read, cancellationToken);
        }
        catch (GitHubIsBusyException busy) when (HasToken)
        {
            try
            {
                return await Send(HttpMethod.Get, question, true, null, read, cancellationToken);
            }
            catch (HttpRequestException refused) when (refused.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
            {
                throw busy;
            }
        }
    }

    private async Task<T> Send<T>(HttpMethod method, string question, bool withToken, object? body, Func<JsonElement, T> read, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, $"{configuration.Value.GitHubAddress}/{question}");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2026-03-10");
        request.Headers.UserAgent.ParseAdd(Us);
        if (withToken) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        if (body != null) request.Content = JsonContent.Create(body);
        try
        {
            using var answer = await questions.SendAsync(request, cancellationToken);
            if (!answer.IsSuccessStatusCode) throw Refusal(answer, withToken);
            using var said = JsonDocument.Parse(await answer.Content.ReadAsByteArrayAsync(cancellationToken));
            return read(said.RootElement);
        }
        catch (OperationCanceledException e) when (!cancellationToken.IsCancellationRequested)
        {
            throw new HttpRequestException("GitHub didn’t answer in time.", e);
        }
        catch (JsonException e)
        {
            throw new HttpRequestException("GitHub’s answer can’t be read.", e);
        }
    }

    private static Exception Refusal(HttpResponseMessage answer, bool withToken)
    {
        if (answer.StatusCode == HttpStatusCode.TooManyRequests || answer.StatusCode == HttpStatusCode.Forbidden && (Header("x-ratelimit-remaining") == 0 || Header("retry-after") != null))
            return new GitHubIsBusyException(Header("x-ratelimit-reset") is { } reset ? DateTimeOffset.FromUnixTimeSeconds(reset) : null);
        var why = !withToken ? "" : answer.StatusCode switch
        {
            HttpStatusCode.Unauthorized => ": it doesn’t take the site’s token (StepFiles:GitHubToken). It may have run out",
            HttpStatusCode.Forbidden or HttpStatusCode.NotFound => ": the site’s token (StepFiles:GitHubToken) may not do this",
            _ => ""
        };
        return new HttpRequestException($"GitHub answered {(int)answer.StatusCode}{why}.", null, answer.StatusCode);

        long? Header(string name) => answer.Headers.TryGetValues(name, out var values) && long.TryParse(values.First(), out var value) ? value : null;
    }

    [GeneratedRegex(@"^snapshot-(\d{6})$")]
    private static partial Regex SnapshotTag();
}
