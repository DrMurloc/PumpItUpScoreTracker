using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Core;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class ApplicationInsights(IHttpClientFactory clients, TelemetrySource source) : ITelemetryClient
{
    private const int CallsShown = 9;
    private const int PagesShown = 6;
    private const double Gigabyte = 1e9;
    private const string Processor = "% Processor Time Normalized";
    private const string Memory = "Private Bytes";

    private static readonly IReadOnlyDictionary<string, RemoteServer> Hosts = new Dictionary<string, RemoteServer>
    {
        ["piugame.com"] = RemoteServer.PiuGame, ["phoenix.piugame.com"] = RemoteServer.PiuGamePhoenix, ["am-pass.net"] = RemoteServer.AmPass, ["discord.com"] = RemoteServer.Discord
    };

    public async Task<TelemetryRecord> Read(CancellationToken cancellationToken)
    {
        var address = source.Address ?? throw new NoAnswerException("no address is set");
        var token = await source.Credential.GetTokenAsync(new TokenRequestContext([$"{address.GetLeftPart(UriPartial.Authority)}/.default"]), cancellationToken);
        using var client = clients.CreateClient(nameof(ApplicationInsights));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        var pages = Ask(Question.Pages, row => (row.Time, Slowest: row.Milliseconds("p95"), FailedShare: row.Number("failed") / row.Count("rows_")));
        var timeouts = Ask(Question.Timeouts, row => (row.Time, Count: row.Count("rows_")));
        var machine = Ask(Question.Machine, row => (row.Time, Name: row.Text("name"), Most: row.Number("m")));
        var memory = Ask(Question.OutOfMemory, row => (row.Time, Problem: row.Text("problemId")));
        var servers = Ask(Question.Servers, row => (Host: row.Text("target"), row.Time, Calls: row.Count("rows_"), Failed: row.Count("bad"), Slowest: row.Milliseconds("p95")));
        var slowest = Ask(Question.SlowestPages, row => new PageSpeedRecord(row.Text("page").Replace("GET ", ""), row.Milliseconds("p50"), row.Milliseconds("p95")));
        var api = Ask(Question.Api, row => (Call: row.Text("name").Split(" [")[0], Calls: row.Count("rows_"), Failed: row.Count("bad"), Usual: row.Milliseconds("p50"), Slowest: row.Milliseconds("p95")));
        var tools = Ask(Question.Tools, row => (Tool: row.Text("tool"), Calls: row.Count("rows_"), Failed: row.Count("bad"), Slowest: row.Milliseconds("p95")));
        await Task.WhenAll(pages, timeouts, machine, memory, servers, slowest, api, tools);

        var calls = await api;
        return new TelemetryRecord(HoursOf(await pages, await timeouts, await machine),
            (await servers).Where(row => Hosts.ContainsKey(row.Host)).Select(row => new ServerHourRecord(Hosts[row.Host], row.Time, row.Calls, row.Failed, row.Slowest)).ToArray(),
            (await memory).Where(row => row.Problem.Contains(nameof(OutOfMemoryException), StringComparison.Ordinal)).Select(row => row.Time).ToArray(),
            (await slowest).OrderByDescending(page => page.Slowest).Take(PagesShown).ToArray(),
            calls.Where(call => call.Failed < call.Calls).OrderByDescending(call => call.Calls).Take(CallsShown)
                .Select(call => new ApiCallRecord(call.Call, (double)call.Calls / calls.Sum(each => each.Calls), (double)call.Failed / call.Calls, call.Usual, call.Slowest)).ToArray(),
            (await tools).Where(row => Guid.TryParse(row.Tool, out _)).GroupBy(row => Guid.Parse(row.Tool))
                .Select(tool => new ToolCallsRecord(tool.Key, (double)tool.Sum(row => row.Failed) / tool.Sum(row => row.Calls), tool.Max(row => row.Slowest))).ToArray());

        async Task<IReadOnlyList<T>> Ask<T>(Question question, Func<AnswerRow, T> read)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{address.AbsoluteUri.TrimEnd('/')}/query");
            request.Content = JsonContent.Create(new { query = question.Query, timespan = $"P{question.Days}D" });
            request.Options.Set(Question.Asked, question.RecordedAs);
            try
            {
                using var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode) throw new NoAnswerException($"{question.RecordedAs} got {(int)response.StatusCode}");
                using var answer = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
                return AnswerRow.ReadAll(answer.RootElement).Select(read).ToArray();
            }
            catch (Exception e) when (e is not OperationCanceledException and not NoAnswerException)
            {
                throw new NoAnswerException($"{question.RecordedAs} ended in {e.GetType().Name}");
            }
        }
    }

    private static IReadOnlyList<SiteHourRecord> HoursOf(IReadOnlyList<(DateTimeOffset Time, TimeSpan Slowest, double FailedShare)> pages, IReadOnlyList<(DateTimeOffset Time, int Count)> timeouts,
        IReadOnlyList<(DateTimeOffset Time, string Name, double Most)> machine)
    {
        var (speed, late) = (pages.ToDictionary(row => row.Time), timeouts.ToDictionary(row => row.Time, row => row.Count));
        var (processor, memory) = (Of(Processor), Of(Memory));
        return speed.Keys.Union(late.Keys).Union(processor.Keys).Union(memory.Keys).Order().Select(hour => new SiteHourRecord(hour, late.GetValueOrDefault(hour),
            speed.TryGetValue(hour, out var page) ? page.Slowest : null, page.FailedShare, processor.TryGetValue(hour, out var percent) ? percent : null, memory.TryGetValue(hour, out var bytes) ? bytes / Gigabyte : null)).ToArray();

        Dictionary<DateTimeOffset, double> Of(string name) => machine.Where(row => row.Name == name).ToDictionary(row => row.Time, row => row.Most);
    }
}
