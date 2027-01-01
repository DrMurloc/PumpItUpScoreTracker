using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Catalog.Wiring;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GitHubClientTests
{
    private const string TheToken = "github_pat_ExampleThatIsNoToken";

    private static readonly byte[] TheFile = Enumerable.Range(0, 200_000).Select(each => (byte)each).ToArray();
    private static readonly StepChartRelease TheRelease = new(122526, new DateTimeOffset(2027, 1, 1, 0, 5, 9, TimeSpan.Zero), new Uri("https://github.com/example/122526.zip"), TheFile.Length) { Sha256 = Convert.ToHexString(SHA256.HashData(TheFile)) };

    private readonly List<(string Question, string? Token, string? Body)> _asked = [];

    private Func<string, bool, HttpResponseMessage> Answers { get; set; } = (_, _) => Says("[]");

    private Func<HttpResponseMessage> File { get; set; } = () => new HttpResponseMessage { Content = new ByteArrayContent(TheFile) };

    private static HttpResponseMessage Says(string body, HttpStatusCode status = HttpStatusCode.OK) => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static HttpResponseMessage IsUsedUp()
    {
        var answer = Says("""{"message":"API rate limit exceeded"}""", HttpStatusCode.Forbidden);
        answer.Headers.Add("x-ratelimit-remaining", "0");
        answer.Headers.Add("x-ratelimit-reset", new DateTimeOffset(2027, 1, 1, 15, 32, 0, TimeSpan.Zero).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        return answer;
    }

    private GitHubClient Client(string? token = TheToken) => new(new HttpClient(new Answering(async request =>
    {
        var question = Uri.UnescapeDataString(request.RequestUri!.PathAndQuery);
        _asked.Add(($"{request.Method} {question}", request.Headers.Authorization?.Parameter, request.Content == null ? null : await request.Content.ReadAsStringAsync()));
        return Answers(question, request.Headers.Authorization != null);
    })), new HttpClient(new Answering(request =>
    {
        _asked.Add(($"FILE {request.RequestUri}", request.Headers.Authorization?.Parameter, null));
        return Task.FromResult(File());
    })), Options.Create(new StepFilesConfiguration { GitHubToken = token }));

    private static string Release(string tag, string publishedAt, string assets = "", string more = "\"draft\":false,\"prerelease\":false") => $$"""{"tag_name":"{{tag}}","created_at":"2026-12-25T01:00:00Z","published_at":"{{publishedAt}}",{{more}},"assets":[{{assets}}]}""";

    private static string Asset(string name, string more = "\"digest\":\"sha256:abcd\"") => $$"""{"name":"{{name}}","state":"uploaded","size":35000000,"browser_download_url":"https://github.com/example/{{name}}",{{more}}}""";

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task AReleaseIsReadWithItsNumberItsDayAndWhereItsFileLies()
    {
        Answers = (_, _) => Says($"""
            [{Release("snapshot-122526", "2027-01-01T00:05:09Z", $"{Asset("summary.json")},{Asset("piucenter-snapshot-122526.zip")}")}, {Release("snapshot-010927", "2027-01-09T14:05:00Z", Asset("piucenter-snapshot-010927.zip", "\"digest\":null"))},
             {Release("snapshot-011027", "2027-01-10T14:05:00Z", Asset("another.zip"))}, {Release("v2", "2027-01-11T14:05:00Z")}, {Release("snapshot-011227", "2027-01-12T14:05:00Z", more: "\"draft\":false,\"prerelease\":true")}]
            """);

        var releases = await Client().GetReleases(CancellationToken.None);

        Assert.Equal(
        [
            new StepChartRelease(122526, new DateTimeOffset(2027, 1, 1, 0, 5, 9, TimeSpan.Zero), new Uri("https://github.com/example/piucenter-snapshot-122526.zip"), 35000000) { Sha256 = "abcd", Summary = new Uri("https://github.com/example/summary.json") },
            new StepChartRelease(10927, new DateTimeOffset(2027, 1, 9, 14, 5, 0, TimeSpan.Zero), new Uri("https://github.com/example/piucenter-snapshot-010927.zip"), 35000000),
            new StepChartRelease(11027, new DateTimeOffset(2027, 1, 10, 14, 5, 0, TimeSpan.Zero), null, 0)
        ], releases);
        Assert.Equal(("GET /repos/DrMurloc/PiuScoresStepfiles/releases?per_page=30", null, null), Assert.Single(_asked));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public async Task TheTwoListsOfFilesAreAskedForWithoutTheToken()
    {
        Answers = (question, _) => Says(question.Contains("/commits") ? """[{"commit":{"committer":{"date":"2026-12-15T21:14:03Z"}}}]""" : $$"""{"truncated":false,"tree":[{"path":"{{(question.Contains("rayden") ? "a.ssc" : "simfiles/a.ssc")}}"}]}""");

        var (collection, repository) = (await Client().GetCollection(CancellationToken.None), await Client().GetRepositoryFiles(CancellationToken.None));

        Assert.Equal((new DateOnly(2026, 12, 15), "a.ssc", "simfiles/a.ssc"), (collection.Day, Assert.Single(collection.Files), Assert.Single(repository)));
        Assert.Equal(
        [
            "GET /repos/rayden-61/PIU-Simfiles/commits?sha=stepp1-phoenix&path=17 - PHOENIX 2&per_page=1", "GET /repos/rayden-61/PIU-Simfiles/git/trees/stepp1-phoenix?recursive=1", "GET /repos/DrMurloc/PiuScoresStepfiles/git/trees/main?recursive=1"
        ], _asked.Select(each => each.Question));
        Assert.All(_asked, each => Assert.Null(each.Token));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public async Task AListThatCameBackCutShortIsNoList()
    {
        Answers = (_, _) => Says("""{"truncated":true,"tree":[]}""");

        Assert.Equal("GitHub’s list of the step files came back cut short.", (await Assert.ThrowsAsync<HttpRequestException>(() => Client().GetRepositoryFiles(CancellationToken.None))).Message);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task TheWorkflowStartsWithItsInputsAndGitHubSaysWhichRunItIs()
    {
        Answers = (_, _) => Says("""{"workflow_run_id":77,"run_url":"https://api.github.com/x/77","html_url":"https://github.com/x/actions/runs/77"}""");

        var run = await Client().StartRun(CancellationToken.None);

        Assert.Equal((77, "https://github.com/x/actions/runs/77"), (run.Id, run.Page.ToString()));
        var (question, token, body) = Assert.Single(_asked);
        Assert.Equal(("POST /repos/DrMurloc/PiuScoresStepfiles/actions/workflows/step-chart-release.yml/dispatches", TheToken), (question, token));
        Assert.Equal("""{"ref":"main","inputs":{"anyway":"false","publish":"true"}}""", body);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task ARunIsReadWithItsStepsAndHowTheyEnded()
    {
        Answers = (question, _) => Says(question.EndsWith("/jobs")
            ? """{"total_count":1,"jobs":[{"id":1,"name":"release","status":"in_progress","conclusion":null,"steps":[{"name":"Take the new step files","status":"completed","conclusion":"success","number":5},{"name":"Get the pipeline ready","status":"completed","conclusion":"failure","number":6},{"name":"Publish the release","status":"completed","conclusion":"skipped","number":10},{"name":"Complete job","status":"pending","conclusion":null,"number":11}]}]}"""
            : """{"id":77,"status":"completed","conclusion":"failure","created_at":"2027-01-09T12:50:00Z","html_url":"https://github.com/x/actions/runs/77"}""");

        var run = await Client().GetRun(77, CancellationToken.None);

        Assert.Equal((true, false, new DateTimeOffset(2027, 1, 9, 12, 50, 0, TimeSpan.Zero)), (run.IsOver, run.Worked, run.CreatedAt));
        Assert.Equal([("Take the new step files", true, false), ("Get the pipeline ready", false, true), ("Publish the release", false, false), ("Complete job", false, false)], run.Steps.Select(step => (step.Name, step.IsDone, step.IsBroken)));
        Assert.All(_asked, each => Assert.Equal(TheToken, each.Token));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task ARunThatIsStillGoingIsFoundAmongTheLastOnes()
    {
        Answers = (_, _) => Says("""{"total_count":2,"workflow_runs":[{"id":79,"status":"completed","conclusion":"cancelled","created_at":"2027-01-09T13:00:00Z","html_url":"https://github.com/x/79"},{"id":78,"status":"in_progress","conclusion":null,"created_at":"2027-01-09T12:50:00Z","html_url":"https://github.com/x/78"}]}""");

        Assert.Equal(78, (await Client().GetOpenRun(CancellationToken.None))!.Id);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task WhenTheQuestionsOfTheHourAreUsedUpTheTokenAsks()
    {
        Answers = (_, withToken) => withToken ? Says($"[{Release("snapshot-122526", "2027-01-01T00:05:09Z")}]") : IsUsedUp();

        Assert.Single(await Client().GetReleases(CancellationToken.None));
        Assert.Equal([null, TheToken], _asked.Select(each => each.Token));
    }

    [Theory]
    [Trait("Verifies", "STEPREL-004")]
    [InlineData(null)]
    [InlineData(TheToken)]
    public async Task WithoutATokenThatWorksItSaysFromWhenOnGitHubAnswersAgain(string? token)
    {
        Answers = (_, withToken) => withToken ? Says("{}", HttpStatusCode.Unauthorized) : IsUsedUp();

        var busy = await Assert.ThrowsAsync<GitHubIsBusyException>(() => Client(token).GetReleases(CancellationToken.None));

        Assert.EndsWith("Try again after 15:32 UTC.", busy.Message);
    }

    [Theory]
    [Trait("Verifies", "STEPREL-003")]
    [InlineData(HttpStatusCode.Unauthorized, "GitHub answered 401: it doesn’t take the site’s token (StepFiles:GitHubToken). It may have run out.")]
    [InlineData(HttpStatusCode.Forbidden, "GitHub answered 403: the site’s token (StepFiles:GitHubToken) may not do this.")]
    [InlineData(HttpStatusCode.BadGateway, "GitHub answered 502.")]
    public async Task ARefusalSaysWhatToLookAtAndNeverTheToken(HttpStatusCode status, string says)
    {
        Answers = (_, _) => Says($$"""{"message":"Bad credentials {{TheToken}}"}""", status);

        var refused = await Assert.ThrowsAsync<HttpRequestException>(() => Client().StartRun(CancellationToken.None));

        Assert.Equal(says, refused.Message);
        Assert.DoesNotContain(TheToken, refused.ToString());
    }

    [Theory]
    [Trait("Verifies", "STEPREL-003")]
    [InlineData("github_pat_with\na line in it")]
    [InlineData("github_pat_wíth an accent")]
    public async Task ATokenThatWasPastedWrongIsInNoErrorEither(string token)
    {
        using var server = new HttpListenerOfATest(_ => "HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n{}");
        var client = new GitHubClient(Options.Create(new StepFilesConfiguration { GitHubToken = token, GitHubAddress = server.Address }));

        var failed = await Assert.ThrowsAnyAsync<Exception>(() => client.StartRun(CancellationToken.None));

        Assert.DoesNotContain("github_pat", failed.ToString());
    }

    [Theory]
    [Trait("Verifies", "STEPREL-003")]
    [InlineData(null)]
    [InlineData("  ")]
    public void AnEmptyTokenIsNone(string? token)
    {
        Assert.False(Client(token).HasToken);
        Assert.True(Client().HasToken);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task TheTokenIsNeverSentOnToWhereAnAnswerPoints()
    {
        using var elsewhere = new HttpListenerOfATest(_ => "HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\n[]");
        using var gitHub = new HttpListenerOfATest(_ => $"HTTP/1.1 302 Found\r\nLocation: {elsewhere.Address}/there\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        var client = new GitHubClient(Options.Create(new StepFilesConfiguration { GitHubToken = TheToken, GitHubAddress = gitHub.Address }));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.StartRun(CancellationToken.None));
        await using (await client.Download(TheRelease with { File = new Uri($"{gitHub.Address}/file"), Size = 2, Sha256 = null }, CancellationToken.None)) ;

        Assert.Contains($"Bearer {TheToken}", gitHub.Heard[0]);
        Assert.DoesNotContain(TheToken, gitHub.Heard[1]);
        Assert.DoesNotContain(TheToken, Assert.Single(elsewhere.Heard));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task AFileIsKeptOnTheDiskOnlyWhileItIsRead()
    {
        string path;
        await using (var file = Assert.IsType<FileStream>(await Client().Download(TheRelease, CancellationToken.None)))
        {
            path = file.Name;
            Assert.True(System.IO.File.Exists(path));
            using var read = new MemoryStream();
            await file.CopyToAsync(read);
            Assert.Equal(TheFile, read.ToArray());
        }

        Assert.False(System.IO.File.Exists(path));
        Assert.Null(Assert.Single(_asked).Token);
    }

    [Theory]
    [Trait("Verifies", "STEPREL-005")]
    [InlineData("cut off")]
    [InlineData("longer than it says")]
    [InlineData("another file")]
    [InlineData("gone")]
    public async Task AFileThatDidntArriveWholeIsThrownAwayAndMayBeAskedForAgain(string what)
    {
        var release = TheRelease with { PublishedAt = TheRelease.PublishedAt.AddDays(what.Length) };
        File = () => what switch
        {
            "cut off" => new HttpResponseMessage { Content = new ByteArrayContent(TheFile[..1000]) },
            "longer than it says" => new HttpResponseMessage { Content = new StreamContent(new Endless()) },
            "another file" => new HttpResponseMessage { Content = new ByteArrayContent(TheFile.Reverse().ToArray()) },
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        };

        await Assert.ThrowsAsync<HttpRequestException>(() => Client().Download(release, CancellationToken.None));

        Assert.Empty(Directory.GetFiles(Path.GetTempPath(), $"step-charts-{release.PublishedAt.UtcDateTime:yyyyMMddHHmmss}*"));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task TheNumbersOfAReleaseAreReadAndAReleaseMayHaveNone()
    {
        var release = TheRelease with { Summary = new Uri("https://github.com/example/summary.json") };
        File = () => Says("""{"version":"122526","before":"112526","charts":4751,"new":60,"missing":[],"unchanged":4691,"songs":["Storm Chaser","ELEVATE"],"taken":60,"day":"2026-12-15"}""");
        Assert.Equal(new ReleaseInNumbers(2, 60, 4751, 60, 4691), await Client().GetNumbers(release, CancellationToken.None));

        File = () => Says("<html>", HttpStatusCode.OK);
        Assert.Null(await Client().GetNumbers(release, CancellationToken.None));
        Assert.Null(await Client().GetNumbers(TheRelease, CancellationToken.None));
    }

    private sealed class Answering(Func<HttpRequestMessage, Task<HttpResponseMessage>> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => answer(request);
    }

    private sealed class Endless : Stream
    {
        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count) => count;

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private sealed class HttpListenerOfATest : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

        public HttpListenerOfATest(Func<string, string> answer)
        {
            _listener.Start();
            _ = Task.Run(async () =>
            {
                while (true)
                {
                    using var caller = await _listener.AcceptTcpClientAsync();
                    await using var line = caller.GetStream();
                    var (heard, piece) = (new StringBuilder(), new byte[4096]);
                    while (!heard.ToString().Contains("\r\n\r\n")) heard.Append(Encoding.ASCII.GetString(piece, 0, await line.ReadAsync(piece)));
                    Heard.Add(heard.ToString());
                    await line.WriteAsync(Encoding.ASCII.GetBytes(answer(heard.ToString())));
                }
            });
        }

        public string Address => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}";

        public List<string> Heard { get; } = [];

        public void Dispose() => _listener.Dispose();
    }
}
