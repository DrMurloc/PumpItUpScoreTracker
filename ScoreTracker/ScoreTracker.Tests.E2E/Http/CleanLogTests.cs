using System.Net;
using MediatR;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScoreTracker.Seasons.Contracts.Queries;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class CleanLogTests(E2EAppFixture fixture)
{
    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task APageWhoseReaderLeftIsCalledOff()
    {
        var visit = fixture.Site.CreateAsyncScope();
        var mediator = visit.ServiceProvider.GetRequiredService<IMediator>();
        foreach (var handler in visit.ServiceProvider.GetServices<CircuitHandler>().OrderBy(handler => handler.Order)) await handler.OnCircuitClosedAsync(null!, CancellationToken.None);
        await visit.DisposeAsync();

        await Assert.ThrowsAsync<ReaderLeftException>(() => mediator.Send(new GetSeasonsQuery()));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task ARefusedCallIsLoggedWithWhy()
    {
        var said = new WhatIsSaid();
        fixture.Site.GetRequiredService<ILoggerFactory>().AddProvider(said);
        using var caller = new HttpClient { BaseAddress = new Uri(fixture.BaseUrl) };
        caller.DefaultRequestHeaders.Add("Authorization", "Bearer piu_scores_live_nobodys");

        using var answer = await caller.GetAsync("/api/v2/mixes");

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
        var line = Assert.Single(said.Lines, line => line.StartsWith("ApiRequest ", StringComparison.Ordinal) && line.Contains("api/v2/mixes", StringComparison.Ordinal));
        Assert.Matches(@" API key is not valid 401 \d+$", line);
        Assert.DoesNotContain("nobodys", line);
    }

    private sealed class WhatIsSaid : ILoggerProvider, ILogger
    {
        private readonly List<string> _lines = [];

        public IReadOnlyList<string> Lines
        {
            get { lock (_lines) return _lines.ToArray(); }
        }

        public ILogger CreateLogger(string categoryName) => this;

        public void Dispose()
        {
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (_lines) _lines.Add(formatter(state, exception));
        }
    }
}
