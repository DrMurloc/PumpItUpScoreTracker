using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Core;
using Microsoft.Extensions.Logging;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class ApplicationInsights(IHttpClientFactory clients, TelemetrySource source, ILogger<ApplicationInsights> logger) : ITelemetryClient
{
    private const int CallsShown = 9;
    private const int PagesShown = 6;
    private const int EnoughCalls = 20;
    private const double Gigabyte = 1e9;
    private const string Processor = "% Processor Time Normalized";
    private const string Memory = "Private Bytes";
    private const string TheBus = "MassTransit";

    private static readonly IReadOnlyDictionary<string, RemoteServer> Hosts = new Dictionary<string, RemoteServer>
    {
        ["piugame.com"] = RemoteServer.PiuGame, ["phoenix.piugame.com"] = RemoteServer.PiuGamePhoenix, ["am-pass.net"] = RemoteServer.AmPass, ["discord.com"] = RemoteServer.Discord
    };

    private static readonly IReadOnlyDictionary<string, IssueCause> Refusals = new Dictionary<string, IssueCause>
    {
        ["oldfile"] = IssueCause.OldFile, ["steps"] = IssueCause.MissingSteps, ["doors"] = IssueCause.WrongDoor, ["mixset"] = IssueCause.BareMixLink
    };

    internal TimeSpan PatienceForWhatWasLogged { get; init; } = TimeSpan.FromSeconds(8);

    public async Task<TelemetryRecord> Read(CancellationToken cancellationToken)
    {
        var address = source.Address ?? throw new NoAnswerException("no address is set");
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patience.CancelAfter(PatienceForWhatWasLogged);
        var token = await source.Credential.GetTokenAsync(new TokenRequestContext([$"{address.GetLeftPart(UriPartial.Authority)}/.default"]), cancellationToken);
        using var client = clients.CreateClient(nameof(ApplicationInsights));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        var pages = Ask(Question.Pages, row => (row.Time, Slowest: row.Milliseconds("p95"), FailedShare: row.Number("failed") / row.Count("rows_"), Asked: row.Count("rows_")));
        var timeouts = Ask(Question.Timeouts, row => (row.Time, Count: row.Count("rows_")));
        var machine = Ask(Question.Machine, row => (row.Time, Name: row.Text("name"), Most: row.Number("m")));
        var memory = Ask(Question.OutOfMemory, row => (row.Time, Problem: row.Text("problemId")));
        var servers = Ask(Question.Servers, row => (Host: row.Text("target"), row.Time, Calls: row.Count("rows_"), Failed: row.Count("bad"), Slowest: row.Milliseconds("p95")));
        var slowest = Ask(Question.SlowestPages, row => new PageSpeedRecord(row.Text("page").Replace("GET ", ""), row.Milliseconds("p50"), row.Milliseconds("p95")));
        var api = Ask(Question.Api, row => (Call: row.Text("name").Split(" [")[0], Calls: row.Count("rows_"), Failed: row.Count("bad"), Usual: row.Milliseconds("p50"), Slowest: row.Milliseconds("p95")));
        var tools = Ask(Question.Tools, row => (Tool: row.Text("tool"), Calls: row.Count("rows_"), Failed: row.Count("bad"), Slowest: row.Milliseconds("p95")));
        var errors = Ask(Question.Errors, row => (Problem: row.Text("problemId"), Kind: row.Text("type"), Text: row.Text("msg"), Category: row.Text("cat")), patience.Token);
        var problems = new Dictionary<string, string>();
        var errorHours = Ask(Question.ErrorHours, row => (Of: TheSame(row.Text("problemId")), row.Time, Count: row.Count("kept")), patience.Token);
        var refused = Ask(Question.RefusedHours, row => (Of: row.Text("k"), row.Time, Count: row.Count("kept")), patience.Token);
        var countries = Ask(Question.RefusedFrom, row => (Of: row.Text("k"), Country: row.Text("country"), Count: row.Count("kept")), patience.Token);
        var callers = Ask(Question.RefusedCallers, row => (Of: row.Text("k"), Caller: row.Text("caller"), Count: row.Count("kept")), patience.Token);
        await Task.WhenAll(pages, timeouts, machine, memory, servers, slowest, api, tools);

        var calls = await api;
        return new TelemetryRecord(HoursOf(await pages, await timeouts, await machine),
            (await servers).Where(row => Hosts.ContainsKey(row.Host)).Select(row => new ServerHourRecord(Hosts[row.Host], row.Time, row.Calls, row.Failed, row.Slowest)).ToArray(),
            (await memory).Where(row => row.Problem.StartsWith(typeof(OutOfMemoryException).FullName!, StringComparison.Ordinal)).Select(row => row.Time).ToArray(),
            (await slowest).OrderByDescending(page => page.Slowest).Take(PagesShown).ToArray(),
            calls.Where(call => call.Failed < call.Calls).OrderByDescending(call => call.Calls).Take(CallsShown)
                .Select(call => new ApiCallRecord(call.Call, (double)call.Calls / calls.Sum(each => each.Calls), (double)call.Failed / call.Calls, call.Usual, call.Slowest)).ToArray(),
            (await tools).Where(row => Guid.TryParse(row.Tool, out _)).GroupBy(row => Guid.Parse(row.Tool))
                .Select(tool => new ToolCallsRecord(tool.Key, (double)tool.Sum(row => row.Failed) / tool.Sum(row => row.Calls), tool.Max(row => row.Slowest))).ToArray())
        {
            Logged = await WhatWasLoggedAsync()
        };

        string TheSame(string problem) => problems.TryAdd(problem, problem) ? problem : problems[problem];

        async Task<LoggedRecord?> WhatWasLoggedAsync()
        {
            try
            {
                await foreach (var answered in Task.WhenEach(errors, errorHours, refused, countries, callers)) await answered;
                var alwaysRefused = calls.GroupBy(call => call.Call).Where(call => call.Sum(each => each.Calls) >= EnoughCalls && call.All(each => each.Failed == each.Calls)).Select(call => call.Key).ToHashSet();
                var (most, leftOut) = ErrorsOf(await errors, await errorHours);
                return new LoggedRecord((await pages).ToDictionary(row => row.Time, row => row.Asked), most, RefusalsOf(alwaysRefused, await refused, await countries, await callers)) { LeftOut = leftOut };
            }
            catch (Exception e) when (!cancellationToken.IsCancellationRequested)
            {
                await patience.CancelAsync();
                logger.LogWarning("The telemetry did not say what was logged: {Why}", e is NoAnswerException ? e.Message : e.GetType().Name);
                return null;
            }
        }

        async Task<IReadOnlyList<T>> Ask<T>(Question question, Func<AnswerRow, T> read, CancellationToken? forLess = null)
        {
            var until = forLess ?? cancellationToken;
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{address.AbsoluteUri.TrimEnd('/')}/query");
            request.Content = JsonContent.Create(new { query = question.Query, timespan = $"P{question.Days}D" });
            request.Options.Set(Question.Asked, question.RecordedAs);
            try
            {
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, until);
                if (!response.IsSuccessStatusCode) throw new NoAnswerException($"{question.RecordedAs} got {(int)response.StatusCode}");
                using var answer = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(until), cancellationToken: until);
                return AnswerRow.ReadAll(answer.RootElement).Select(read).ToArray();
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new NoAnswerException($"{question.RecordedAs} took too long");
            }
            catch (Exception e) when (e is not OperationCanceledException and not NoAnswerException)
            {
                throw new NoAnswerException($"{question.RecordedAs} ended in {e.GetType().Name}");
            }
        }
    }

    private static (IReadOnlyList<LoggedErrorRecord> Most, IReadOnlyList<LeftOutRecord> LeftOut) ErrorsOf(IReadOnlyList<(string Problem, string Kind, string Text, string Category)> errors,
        IReadOnlyList<(string Of, DateTimeOffset Time, int Count)> hours)
    {
        var seen = hours.ToLookup(hour => hour.Of, hour => new HourCountRecord(hour.Time, hour.Count));
        var twoWeeksAgo = hours.Select(hour => hour.Time).DefaultIfEmpty().Max().AddDays(-IssueRules.TwoWeeks);
        var causes = errors.Where(error => !error.Category.StartsWith(TheBus, StringComparison.Ordinal) && seen.Contains(error.Problem))
            .Select(error => new LoggedErrorRecord(error.Kind, error.Problem.Split('\n')[0].Split(" at ", 2) is [_, var place] ? place : "", error.Text.Trim() is { Length: > 0 } words ? words : error.Kind, seen[error.Problem].ToArray()))
            .GroupBy(KnownCause.Of)
            .Select(alike => (Cause: alike.Key, Most: alike.Key == null ? Question.MostNobodyKnows : Question.MostOfACause, Errors: alike.OrderByDescending(error => error.Hours.Where(hour => hour.Hour > twoWeeksAgo).Sum(hour => hour.Count)).ToArray()))
            .ToArray();
        return (causes.SelectMany(each => each.Errors.Take(each.Most)).ToArray(),
            causes.Select(each => new LeftOutRecord(each.Cause, [.. each.Errors.Skip(each.Most).SelectMany(error => error.Hours), .. seen[each.Cause?.ToString() ?? ""]])).Where(each => each.Hours.Count > 0).ToArray());
    }

    private static IReadOnlyList<RefusedRequestsRecord> RefusalsOf(IReadOnlySet<string> calls, IReadOnlyList<(string Of, DateTimeOffset Time, int Count)> hours,
        IReadOnlyList<(string Of, string Country, int Count)> countries, IReadOnlyList<(string Of, string Caller, int Count)> callers)
    {
        return hours.Where(hour => Refusals.ContainsKey(hour.Of) || calls.Contains(hour.Of)).GroupBy(hour => hour.Of).Select(what => new RefusedRequestsRecord(
            Refusals.TryGetValue(what.Key, out var cause) ? cause : IssueCause.RefusedCall, calls.Contains(what.Key) ? what.Key : null, what.Select(hour => new HourCountRecord(hour.Time, hour.Count)).ToArray(),
            countries.Where(row => row.Of == what.Key).ToDictionary(row => row.Country, row => row.Count), callers.Where(row => row.Of == what.Key).OrderByDescending(row => row.Count).Select(row => row.Caller).ToArray())).ToArray();
    }

    private static IReadOnlyList<SiteHourRecord> HoursOf(IReadOnlyList<(DateTimeOffset Time, TimeSpan Slowest, double FailedShare, int Asked)> pages, IReadOnlyList<(DateTimeOffset Time, int Count)> timeouts,
        IReadOnlyList<(DateTimeOffset Time, string Name, double Most)> machine)
    {
        var (speed, late) = (pages.ToDictionary(row => row.Time), timeouts.ToDictionary(row => row.Time, row => row.Count));
        var (processor, memory) = (Of(Processor), Of(Memory));
        return speed.Keys.Union(late.Keys).Union(processor.Keys).Union(memory.Keys).Order().Select(hour => new SiteHourRecord(hour, late.GetValueOrDefault(hour),
            speed.TryGetValue(hour, out var page) ? page.Slowest : null, page.FailedShare, processor.TryGetValue(hour, out var percent) ? percent : null, memory.TryGetValue(hour, out var bytes) ? bytes / Gigabyte : null)).ToArray();

        Dictionary<DateTimeOffset, double> Of(string name) => machine.Where(row => row.Name == name).ToDictionary(row => row.Time, row => row.Most);
    }
}
