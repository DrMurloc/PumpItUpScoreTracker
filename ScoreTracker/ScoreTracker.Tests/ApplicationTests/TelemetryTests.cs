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
