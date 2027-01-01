using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Web.Middleware;
using ScoreTracker.Web.Security;

namespace ScoreTracker.Tests.Api;

[ExcludeFromCodeCoverage]
public sealed class ApiRequestLogMiddlewareTests
{
    private static readonly Guid AToolId = Guid.Parse("aaaaaaaa-0000-0000-0000-00000000000a");
    private static readonly Guid AUserId = Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000b");

    private sealed class CapturingLogger : ILogger<ApiRequestLogMiddleware>
    {
        public List<Dictionary<string, object?>> Lines { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var fields = ((IReadOnlyList<KeyValuePair<string, object?>>)state!)
                .ToDictionary(p => p.Key, p => p.Value);
            fields["{Level}"] = logLevel;
            fields["{Message}"] = formatter(state, exception);
            Lines.Add(fields);
        }
    }

    private static DefaultHttpContext Request(string path, string? template, ClaimsPrincipal? user = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = path;
        if (user is not null) context.User = user;
        if (template is not null)
            context.SetEndpoint(new RouteEndpoint(_ => Task.CompletedTask, RoutePatternFactory.Parse(template),
                0, EndpointMetadataCollection.Empty, template));
        return context;
    }

    private static ClaimsPrincipal Tool()
    {
        return new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ToolKeyAuthenticationScheme.ToolIdClaim, AToolId.ToString()),
            new Claim(ToolKeyAuthenticationScheme.KeyNameClaim, "production")
        }, "ApiV2"));
    }

    private static ClaimsPrincipal Person()
    {
        return new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, AUserId.ToString()),
            new Claim(ToolKeyAuthenticationScheme.PersonalTokenClaim, "true")
        }, "ApiToken"));
    }

    private static ClaimsPrincipal Browser()
    {
        return new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, AUserId.ToString())
        }, "External"));
    }

    private static async Task<Dictionary<string, object?>> Run(DefaultHttpContext context, int status = 200)
    {
        var logger = new CapturingLogger();
        var middleware = new ApiRequestLogMiddleware(ctx =>
        {
            ctx.Response.StatusCode = status;
            return Task.CompletedTask;
        }, logger);

        await middleware.InvokeAsync(context);

        return Assert.Single(logger.Lines);
    }

    [Fact]
    public async Task AToolsCallIsLoggedUnderItsToolAndKeyWithTheRouteTemplate()
    {
        var line = await Run(Request("/api/v2/players/" + AUserId + "/scores", "api/v2/players/{id}/scores", Tool()));

        Assert.Equal("tool", line["Tier"]);
        Assert.Equal(AToolId.ToString(), line["ToolId"]);
        Assert.Equal("production", line["KeyName"]);
        Assert.Equal(string.Empty, line["UserId"]);
        Assert.Equal("GET", line["Method"]);
        Assert.Equal("api/v2/players/{id}/scores", line["Route"]);
        Assert.Equal(200, line["Status"]);
        Assert.IsType<long>(line["DurationMs"]);
        Assert.Equal(LogLevel.Information, line["{Level}"]);
        Assert.StartsWith("ApiRequest ", (string)line["{Message}"]!);
    }

    [Fact]
    public async Task APersonalTokensCallIsLoggedUnderItsUser()
    {
        var line = await Run(Request("/api/v2/players/me", "api/v2/players/me", Person()));

        Assert.Equal("personal", line["Tier"]);
        Assert.Equal(string.Empty, line["ToolId"]);
        Assert.Equal(string.Empty, line["KeyName"]);
        Assert.Equal(AUserId.ToString(), line["UserId"]);
    }

    [Fact]
    public async Task ASignedInBrowserOnAnApiRouteIsASessionNotAPerson()
    {
        var line = await Run(Request("/api/admin/scoreBatches", "api/admin/scoreBatches", Browser()));

        Assert.Equal("session", line["Tier"]);
        Assert.Equal(string.Empty, line["UserId"]);
        Assert.Equal(string.Empty, line["ToolId"]);
    }

    [Fact]
    public async Task AnAnonymousCallIsLoggedWithItsStatus()
    {
        var line = await Run(Request("/api/v2/charts", "api/v2/charts"), 401);

        Assert.Equal("anonymous", line["Tier"]);
        Assert.Equal(string.Empty, line["ToolId"]);
        Assert.Equal(string.Empty, line["UserId"]);
        Assert.Equal(401, line["Status"]);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-006")]
    [InlineData(400, "Chart Type is Invalid", "Chart Type is Invalid")]
    [InlineData(400, "'PlayerOne' is not a valid bucket.\nIt isn't one of ours, and doesn't look like one.", "'…' is not a valid bucket. It isn't one of ours, and doesn't look like one.")]
    [InlineData(400, "'Player'One' hunter2' is not a valid bucket.", "'…' is not a valid bucket.")]
    [InlineData(404, null, "Not Found")]
    [InlineData(200, "Everything went in", "")]
    [InlineData(500, "Something broke", "")]
    public async Task ARefusedCallsLineSaysWhyInTheWordsTheCallerGotWithoutWhatTheySent(int status, string? words, string expected)
    {
        var context = Request("/api/v2/charts", "api/v2/charts", Tool());
        Answer(context, words == null ? new StatusCodeResult(status) : new ObjectResult(words));

        var line = await Run(context, status);

        Assert.Equal(expected, line["Why"]);
        Assert.EndsWith($" {status} {line["DurationMs"]}", (string)line["{Message}"]!);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task AProblemsTitleAndDetailAreWhyAndNoMoreThanThreeHundredLetters()
    {
        var context = Request("/api/v2/charts", "api/v2/charts", Tool());
        Answer(context, new ObjectResult(new ProblemDetails { Title = "The mix parameter is required.", Detail = $"Valid values: {new string('x', 300)}" }));

        var why = (string)(await Run(context, 400))["Why"]!;

        Assert.StartsWith("The mix parameter is required. Valid values: xxx", why);
        Assert.Equal(300, why.Length);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task WhatTheyTypedIsCutOutOfAProblemsTitleAndWhatItSaysStays()
    {
        var context = Request("/api/v2/charts/random", "api/v2/charts/random", Tool());
        Answer(context, new ObjectResult(new ProblemDetails { Title = "'O'Player hunter2' is not a valid bucket.", Detail = "Examples: 'Single:5', '22:3'" }));

        Assert.Equal("'…' is not a valid bucket. Examples: '…'", (await Run(context, 400))["Why"]);
    }

    private static void Answer(HttpContext context, IActionResult answer) =>
        new WhyRefused().OnResultExecuting(new ResultExecutingContext(new ActionContext(context, new RouteData(), new ActionDescriptor()), [], answer, null!));

    [Fact]
    public async Task ARequestThatMatchedNoEndpointNeverLogsTheUrl()
    {
        var line = await Run(Request("/api/v9/secret-player-name", null), 404);

        Assert.Equal("(unmatched)", line["Route"]);
    }

    [Fact]
    public async Task ARequestTheClientAbandonedIsLoggedAsClientClosedNotAsACrash()
    {
        var logger = new CapturingLogger();
        var context = Request("/api/v2/players/1/scores", "api/v2/players/{id}/scores", Tool());
        context.RequestAborted = new CancellationToken(canceled: true);
        var middleware = new ApiRequestLogMiddleware(_ => throw new OperationCanceledException(), logger);

        await Assert.ThrowsAsync<OperationCanceledException>(() => middleware.InvokeAsync(context));

        Assert.Equal(ApiRequestLogMiddleware.ClientClosedRequest, Assert.Single(logger.Lines)["Status"]);
    }

    [Fact]
    public async Task ACrashIsLoggedAsA500AndStillThrown()
    {
        var logger = new CapturingLogger();
        var middleware = new ApiRequestLogMiddleware(_ => throw new InvalidOperationException("boom"), logger);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            middleware.InvokeAsync(Request("/api/v2/charts", "api/v2/charts", Tool())));

        Assert.Equal(500, Assert.Single(logger.Lines)["Status"]);
    }

    [Fact]
    public async Task NothingOutsideTheApiIsLogged()
    {
        var logger = new CapturingLogger();
        var reached = false;
        var middleware = new ApiRequestLogMiddleware(_ =>
        {
            reached = true;
            return Task.CompletedTask;
        }, logger);

        await middleware.InvokeAsync(Request("/TierLists/Singles/20", "TierLists/{type}/{level}", Person()));

        Assert.True(reached);
        Assert.Empty(logger.Lines);
    }

    [Fact]
    public async Task ARejectionIsLoggedAsA429UnderTheKeyTheVerticalNamed()
    {
        var logger = new CapturingLogger();
        var context = Request("/api/v2/charts", "api/v2/charts");

        ApiRequestLogMiddleware.LogRejected(logger, context, ApiCredential.Parse("Bearer piu_scores_live_x"),
            new ToolKeyPrincipal(AToolId, "production"));
        ApiRequestLogMiddleware.LogRejected(logger, context,
            ApiCredential.Parse("Basic " + Convert.ToBase64String(System.Text.Encoding.ASCII.GetBytes("x:" + Guid.NewGuid()))),
            null);
        ApiRequestLogMiddleware.LogRejected(logger, context, ApiCredential.Parse("Digest nope"), null);

        Assert.Equal(3, logger.Lines.Count);
        Assert.All(logger.Lines, l => Assert.Equal(429, l["Status"]));
        Assert.Equal(new object?[] { "tool", "personal", "anonymous" }, logger.Lines.Select(l => l["Tier"]));
        Assert.Equal("production", logger.Lines[0]["KeyName"]);
        Assert.Equal(string.Empty, logger.Lines[1]["UserId"]);
        Assert.All(logger.Lines, l => Assert.DoesNotContain(l.Values, v => v is null));
    }
}
