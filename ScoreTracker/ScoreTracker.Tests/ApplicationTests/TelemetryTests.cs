using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Azure.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Application;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Infrastructure;
using ScoreTracker.Operations.Wiring;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class TelemetryTests
{
    private const string TheToken = "a-token-nobody-may-see";
    private const string TheAnswer = "an answer nobody may see";

    private static readonly DateTimeOffset Now = new(2027, 1, 12, 15, 20, 0, TimeSpan.Zero);

    private readonly Mock<ITelemetryClient> _client = new();
    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly WhatIsSaid _said = new();
    private DateTimeOffset _now = Now;

    public TelemetryTests()
    {
        _clock.SetupGet(c => c.Now).Returns(() => _now);
    }

    private static TelemetryRecord Answer(DateTimeOffset at) => new([new SiteHourRecord(new DateTimeOffset(at.Year, at.Month, at.Day, at.Hour, 0, 0, TimeSpan.Zero), 0, TimeSpan.FromSeconds(1), 0, null, null)], [], [], [], [], []);

    private TelemetryReader Reader(ITelemetryClient? client = null, int patience = 10_000) => new(client ?? _client.Object, _clock.Object, _said) { Patience = TimeSpan.FromMilliseconds(patience) };

    private void Answers(Func<Task<TelemetryRecord>> answer) => _client.Setup(c => c.Read(It.IsAny<CancellationToken>())).Returns(answer);

    private void AssertAsked(int times) => _client.Verify(c => c.Read(It.IsAny<CancellationToken>()), Times.Exactly(times));

    [Fact]
    [Trait("Verifies", "HEALTH-001")]
    public async Task TwoPagesAtTheSameMomentAskOnceAndNobodyAsksAgainForFiveMinutes()
    {
        var answer = new TaskCompletionSource<TelemetryRecord>();
        Answers(() => answer.Task);
        var reader = Reader();

        var (one, other) = (reader.Read(false), reader.Read(true));
        answer.SetResult(Answer(Now));
        Assert.Same(await one, await other);
        _now = Now.AddMinutes(5);
        Assert.Same(await one, await reader.Read(false));
        Assert.Same(await one, await reader.Read(true));
        AssertAsked(1);

        Answers(() => Task.FromResult(Answer(_now)));
        _now = Now.AddMinutes(5).AddSeconds(1);
        Assert.NotSame(await one, await reader.Read(false));
        AssertAsked(2);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task ARefusalIsHeldTooUntilSomebodyAsksAgain()
    {
        Answers(() => Task.FromException<TelemetryRecord>(new NoAnswerException("h14 got 403")));
        var reader = Reader();

        Assert.Null(await reader.Read(false));
        Assert.Null(await reader.Read(false));
        AssertAsked(1);

        Answers(() => Task.FromResult(Answer(Now)));
        Assert.NotNull(await reader.Read(true));
        AssertAsked(2);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task OneThatNeverAnswersAndHearsNoCancellationIsGivenUp()
    {
        Answers(() => new TaskCompletionSource<TelemetryRecord>().Task);

        Assert.Equal(TimeSpan.FromSeconds(10), new TelemetryReader(_client.Object, _clock.Object, _said).Patience);
        Assert.Null(await Reader(patience: 20).Read(false).WaitAsync(TimeSpan.FromSeconds(30)));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task AnAnswerWithoutTheLastHourIsNone()
    {
        Answers(() => Task.FromResult(Answer(Now.AddHours(-2))));

        Assert.Null(await Reader().Read(false));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-001")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OnlyTheMaintainerCausesAQuestion(bool isTheMaintainer)
    {
        Answers(() => Task.FromResult(Answer(Now)));
        var user = new Mock<ICurrentUserAccessor>();
        user.SetupGet(u => u.IsLoggedInAsAdmin).Returns(isTheMaintainer);

        var answer = await new TelemetryQueryHandler(Reader(), user.Object).Handle(new GetTelemetryQuery(true), CancellationToken.None);

        Assert.Equal(isTheMaintainer, answer != null);
        AssertAsked(isTheMaintainer ? 1 : 0);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-001")]
    public async Task ItSignsInForTheAddressItAsksAndAsksEverythingInOneGo()
    {
        var (azure, everything) = (new FakeAzure(), new TaskCompletionSource());
        azure.Before = () => azure.Asked.Count == 13 ? everything.TrySetResult() : false;
        azure.Until = everything.Task;

        await Assert.ThrowsAsync<NoAnswerException>(() => azure.Client().Read(CancellationToken.None)).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal("https://telemetry.example/.default", Assert.Single(azure.Scopes));
        Assert.All(azure.Asked, asked => Assert.Equal(("https://telemetry.example/v1/apps/example/query", $"Bearer {TheToken}"), asked));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-002")]
    [InlineData(HttpStatusCode.Forbidden, "", "got 403")]
    [InlineData(HttpStatusCode.OK, "", "JsonException", "JsonReaderException")]
    [InlineData(HttpStatusCode.OK, "<html>" + TheAnswer, "JsonException", "JsonReaderException")]
    [InlineData(HttpStatusCode.OK, """{"tables":[{"columns":[{"name":"timestamp"}],"rows":[["2027-01-12T15:00:00Z"]]}]}""", "KeyNotFoundException")]
    [InlineData(HttpStatusCode.OK, """{"tables":[{"columns":[],"rows":[]}],"error":{"code":"PartialError","message":"an answer nobody may see"}}""", "JsonException")]
    public async Task WhatIsNoAnswerIsToldToTheLogWithoutTheTokenOrTheAnswer(HttpStatusCode status, string body, params string[] why)
    {
        Assert.Null(await Reader(new FakeAzure(status, body).Client()).Read(false));

        var line = Assert.Single(_said.Lines);
        Assert.Contains(why, line.Contains);
        Assert.DoesNotContain(TheToken, line);
        Assert.DoesNotContain(TheAnswer, line);
    }

    public static TheoryData<string, HttpStatusCode?> EachThatCanFailAlone()
    {
        var cases = new TheoryData<string, HttpStatusCode?>();
        foreach (var question in WhatWasLogged)
            foreach (HttpStatusCode? how in new HttpStatusCode?[] { HttpStatusCode.BadRequest, HttpStatusCode.TooManyRequests, null })
                cases.Add(question, how);
        return cases;
    }

    [Theory]
    [MemberData(nameof(EachThatCanFailAlone))]
    [Trait("Verifies", "HEALTH-002")]
    [Trait("Verifies", "ISSUES-001")]
    public async Task AQuestionAboutWhatWasLoggedThatIsRefusedOrTooSlowLeavesTheHealthAlone(string question, HttpStatusCode? refusal)
    {
        _now = new DateTimeOffset(2026, 12, 31, 12, 44, 0, TimeSpan.Zero);
        var azure = new AzureWithOneThatFails(Of(question), refusal);
        var source = new TelemetrySource(new Uri("https://telemetry.example/v1/apps/example"), new FakeAzure().Credential);

        var answer = await Reader(new ApplicationInsights(azure, source, _said) { PatienceForWhatWasLogged = TimeSpan.FromSeconds(refusal == null ? .3 : 30) }).Read(false).WaitAsync(TimeSpan.FromSeconds(30));

        Assert.NotEmpty(answer!.Hours);
        Assert.Null(answer.Logged);
        Assert.Contains(refusal == null ? "took too long" : $"{Of(question).RecordedAs} got {(int)refusal}", Assert.Single(_said.Lines));
        Assert.DoesNotContain(azure.Asked.Take(8), WhatWasLogged.Select(each => Of(each).Query).Contains);
    }

    private static readonly string[] WhatWasLogged = [nameof(Question.Errors), nameof(Question.ErrorHours), nameof(Question.RefusedHours), nameof(Question.RefusedFrom), nameof(Question.RefusedCallers)];

    private static Question Of(string name) => (Question)typeof(Question).GetField(name)!.GetValue(null)!;

    private sealed class AzureWithOneThatFails(Question failing, HttpStatusCode? refusal) : HttpMessageHandler, IHttpClientFactory
    {
        private readonly HttpMessageInvoker _recorded = new(new RecordedAnswers(Path.Combine(AppContext.BaseDirectory, "ApprovalTests", "Telemetry", "Fixtures", "Month")));

        public List<string> Asked { get; } = [];

        public HttpClient CreateClient(string name) => new(this, false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var asked = JsonDocument.Parse(request.Content!.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult()).RootElement.GetProperty("query").GetString()!;
            lock (Asked) Asked.Add(asked);
            if (asked != failing.Query) return await _recorded.SendAsync(request, cancellationToken);
            if (refusal == null) await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(refusal!.Value);
        }
    }

    private static readonly DateTimeOffset TheHour = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);

    private static async Task<LoggedRecord> LoggedOfAsync(IEnumerable<(string Problem, string Kind, string Text)> errors, IEnumerable<(string Of, int HoursAgo, int Count)> hours)
    {
        string AnAnswer(string[] columns, IEnumerable<object[]> rows) => JsonSerializer.Serialize(new { tables = new[] { new { columns = columns.Select(name => new { name }), rows } } });
        var azure = new AzureThatSays(new Dictionary<string, string>
        {
            [Question.Errors.Query] = AnAnswer(["problemId", "type", "msg", "cat"], errors.Select(error => new object[] { error.Problem, error.Kind, error.Text, "" })),
            [Question.ErrorHours.Query] = AnAnswer(["problemId", "timestamp", "kept"], hours.Select(hour => new object[] { hour.Of, TheHour.AddHours(-hour.HoursAgo), hour.Count }))
        });
        var source = new TelemetrySource(new Uri("https://telemetry.example/v1/apps/example"), new FakeAzure().Credential);
        return (await new ApplicationInsights(azure, source, NullLogger<ApplicationInsights>.Instance).Read(CancellationToken.None)).Logged!;
    }

    private sealed class AzureThatSays(IReadOnlyDictionary<string, string> answers) : HttpMessageHandler, IHttpClientFactory
    {
        private readonly HttpMessageInvoker _recorded = new(new RecordedAnswers(Path.Combine(AppContext.BaseDirectory, "ApprovalTests", "Telemetry", "Fixtures", "Month")));

        public HttpClient CreateClient(string name) => new(this, false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var asked = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken)).RootElement.GetProperty("query").GetString()!;
            return answers.TryGetValue(asked, out var answer) ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(answer) } : await _recorded.SendAsync(request, cancellationToken);
        }
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public async Task OfTheErrorsNobodyKnowsThe200MostFrequentAreKeptAndOfACauseTenWithTheHoursOfAll()
    {
        const string AScript = "Microsoft.JSInterop.JSException";
        var unknown = Enumerable.Range(0, 250).Select(i => (Problem: $"System.Exception at Example.Draw\n{i}", Kind: "System.Exception", Text: $"Unknown {i}")).ToArray();
        var known = Enumerable.Range(0, 15).Select(i => (Problem: $"{AScript} at Example.Load\n{i}", Kind: AScript, Text: $"Script {i}")).ToArray();

        var logged = await LoggedOfAsync([.. unknown, .. known],
            [.. unknown.Select((error, i) => (error.Problem, 1, 1 + i)), .. unknown.Take(9).Select(error => (error.Problem, 24 * 20, 999)), .. known.Select((error, i) => (error.Problem, 2, 1 + i)), (nameof(IssueCause.BrokenScript), 3, 7), ("", 4, 5)]);

        Assert.Equal(200, logged.Errors.Count(error => error.Kind != AScript));
        Assert.DoesNotContain(logged.Errors, error => error.Text is "Unknown 0" or "Unknown 49");
        Assert.Equal(Enumerable.Range(5, 10).Reverse().Select(i => $"Script {i}"), logged.Errors.Where(error => error.Kind == AScript).Select(error => error.Text));
        Assert.Equal([(null, 9 * 999 + 50 * 51 / 2 + 5), ((IssueCause?)IssueCause.BrokenScript, 1 + 2 + 3 + 4 + 5 + 7)], logged.LeftOut.Select(left => (left.Cause, left.Hours.Sum(hour => hour.Count))));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public void BothQuestionsAboutErrorsAskForTheSameOnesAndForNoMoreThanAreKept()
    {
        var (errors, hours) = (Question.Errors.Query, Question.ErrorHours.Query);
        var same = errors[..errors.IndexOf("logged | where problemId in (most)", StringComparison.Ordinal)];

        Assert.StartsWith(same, hours);
        Assert.Contains($"iff(cause=='',{Question.MostNobodyKnows},{Question.MostOfACause})", same);
        Assert.All(Enum.GetValues<IssueCause>().Where(cause => cause <= IssueCause.DiscordRefusal), cause => Assert.Contains($"'{cause}'", same));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-003")]
    [Trait("Verifies", "HEALTH-010")]
    [InlineData(nameof(Question.SlowestPages), "take 40")]
    [InlineData(nameof(Question.Api), "name !contains ' /'")]
    [InlineData(nameof(Question.Api), "top 500 by rows_")]
    [InlineData(nameof(Question.Tools), "top 500 by rows_")]
    [InlineData(nameof(Question.RefusedHours), "top 100000 by kept")]
    [InlineData(nameof(Question.RefusedFrom), "top 5000 by kept")]
    [InlineData(nameof(Question.RefusedCallers), "k !contains ' /'")]
    [InlineData(nameof(Question.RefusedCallers), "top 5000 by kept")]
    public void AQuestionWhoseAnswerCouldGrowSaysHowManyRowsItTakes(string question, string limit) => Assert.Contains(limit, Of(question).Query);

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void ATimeoutIsAnErrorOfTheDatabasesThatBeginsWithItsWords()
    {
        Assert.Contains("client_Type!='Browser'", Question.Timeouts.Query);
        Assert.Contains("type in ('System.ComponentModel.Win32Exception','Microsoft.Data.SqlClient.SqlException')", Question.Timeouts.Query);
        Assert.Contains("outerMessage startswith 'Execution Timeout Expired'", Question.Timeouts.Query);
    }

    [Theory]
    [Trait("Verifies", "HEALTH-002")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("an application's id")]
    [InlineData("http://telemetry.example/v1/apps/example")]
    public async Task WithoutAnAddressNobodySignsIn(string? resource)
    {
        var (source, azure) = (TelemetrySource.Of(new TelemetryConfiguration { Resource = resource }, false), new FakeAzure());

        Assert.Null(source.Address);
        Assert.Null(await Reader(new ApplicationInsights(azure, source with { Credential = azure.Credential }, NullLogger<ApplicationInsights>.Instance)).Read(false));
        Assert.Empty(azure.Scopes);
        Assert.Empty(azure.Asked);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task AnErrorThatHoldsATokenIsToldByItsKindAlone()
    {
        Answers(() => Task.FromException<TelemetryRecord>(new InvalidOperationException(TheToken)));

        Assert.Null(await Reader().Read(false));
        Assert.Contains(nameof(InvalidOperationException), Assert.Single(_said.Lines));
        Assert.DoesNotContain(TheToken, _said.Lines[0]);
    }

    private sealed class WhatIsSaid : ILogger<TelemetryReader>, ILogger<ApplicationInsights>
    {
        public List<string> Lines { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => Lines.Add($"{formatter(state, exception)} {exception}");
    }

    private sealed class FakeAzure(HttpStatusCode status = HttpStatusCode.Forbidden, string body = "") : HttpMessageHandler, IHttpClientFactory
    {
        private readonly Lock _gate = new();

        public List<(string, string)> Asked { get; } = [];

        public List<string> Scopes { get; } = [];

        public Func<bool>? Before { get; set; }

        public Task Until { get; set; } = Task.CompletedTask;

        public TokenCredential Credential => DelegatedTokenCredential.Create((context, _) =>
        {
            Scopes.AddRange(context.Scopes);
            return new AccessToken(TheToken, DateTimeOffset.MaxValue);
        });

        public ApplicationInsights Client() => new(this, new TelemetrySource(new Uri("https://telemetry.example/v1/apps/example"), Credential), NullLogger<ApplicationInsights>.Instance);

        public HttpClient CreateClient(string name) => new(this, false);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (_gate)
            {
                Asked.Add((request.RequestUri!.ToString(), request.Headers.Authorization!.ToString()));
                Before?.Invoke();
            }

            await Until;
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }
}
