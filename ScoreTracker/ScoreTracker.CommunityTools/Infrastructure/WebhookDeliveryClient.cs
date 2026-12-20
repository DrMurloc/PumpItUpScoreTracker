using System.Diagnostics;
using System.Text.Json;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Wiring;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class WebhookDeliveryClient : IWebhookDeliveryClient
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly HttpClient _client;
    private readonly IOptions<CommunityToolsConfiguration> _configuration;

    public WebhookDeliveryClient(HttpClient client, IOptions<CommunityToolsConfiguration> configuration)
    {
        _client = client;
        _configuration = configuration;
    }

    private bool MayTarget(Uri url)
    {
        return _configuration.Value.AllowPublicWebhookTargets || WebhookTarget.IsLocalTarget(url);
    }

    public async Task<WebhookDeliveryOutcome> Post(Uri url, string body, string deliveryId,
        string? headerName, string? headerValue, CancellationToken cancellationToken)
    {
        if (!MayTarget(url)) return WebhookDeliveryOutcome.Refused();

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation(WebhookHeaders.DeliveryId, deliveryId);
        if (!string.IsNullOrWhiteSpace(headerName) && headerValue is not null)
            request.Headers.TryAddWithoutValidation(headerName, headerValue);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            using var response = await _client.SendAsync(request, timeout.Token);
            stopwatch.Stop();

            var snippet = await ReadSnippet(response, cancellationToken);
            if (response.IsSuccessStatusCode)
                return WebhookDeliveryOutcome.Success((int)response.StatusCode, (int)stopwatch.ElapsedMilliseconds);

            var reason = (int)response.StatusCode >= 500
                ? WebhookFailureReason.ServerError
                : WebhookFailureReason.ClientError;
            return WebhookDeliveryOutcome.Failure(reason, (int)response.StatusCode, snippet,
                (int)stopwatch.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            stopwatch.Stop();
            return WebhookDeliveryOutcome.Failure(WebhookFailureReason.Timeout, null, null,
                (int)stopwatch.ElapsedMilliseconds);
        }
        catch (HttpRequestException e)
        {
            stopwatch.Stop();
            return WebhookDeliveryOutcome.Failure(Classify(e), null, null, (int)stopwatch.ElapsedMilliseconds);
        }
    }


    public async Task<WebhookVerificationOutcome> Verify(Uri url, string expectedSecretHash,
        string? headerName, string? headerValue, CancellationToken cancellationToken)
    {
        if (!MayTarget(url))
            return WebhookVerificationOutcome.Failed(WebhookFailureReason.RefusedTarget, null, null);

        var body = JsonSerializer.Serialize(new { type = WebhookSecrets.VerificationType });
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(headerName) && headerValue is not null)
            request.Headers.TryAddWithoutValidation(headerName, headerValue);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        try
        {
            using var response = await _client.SendAsync(request, timeout.Token);
            var snippet = await ReadSnippet(response, cancellationToken);

            if (!response.IsSuccessStatusCode)
                return WebhookVerificationOutcome.Failed(
                    (int)response.StatusCode >= 500
                        ? WebhookFailureReason.ServerError
                        : WebhookFailureReason.ClientError, (int)response.StatusCode, snippet);

            return WebhookSecrets.Answers(snippet, expectedSecretHash)
                ? WebhookVerificationOutcome.Verified()
                : WebhookVerificationOutcome.Failed(WebhookFailureReason.InvalidResponse,
                    (int)response.StatusCode, snippet);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return WebhookVerificationOutcome.Failed(WebhookFailureReason.Timeout, null, null);
        }
        catch (HttpRequestException e)
        {
            return WebhookVerificationOutcome.Failed(Classify(e), null, null);
        }
    }

    private static WebhookFailureReason Classify(HttpRequestException e)
    {
        for (Exception? inner = e; inner is not null; inner = inner.InnerException)
            switch (inner)
            {
                case SocketException { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData }:
                    return WebhookFailureReason.DnsFailure;
                case AuthenticationException:
                    return WebhookFailureReason.TlsFailure;
            }

        return WebhookFailureReason.InvalidResponse;
    }

    private static async Task<string?> ReadSnippet(HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            return string.IsNullOrWhiteSpace(text) ? null : text[..Math.Min(text.Length, 500)];
        }
        catch (Exception)
        {
            return null;
        }
    }
}

[ExcludeFromCodeCoverage]
internal sealed record WebhookDeliveryOutcome(
    bool Succeeded,
    WebhookFailureReason Reason,
    int? StatusCode,
    string? RemoteBodySnippet,
    int LatencyMs)
{
    public static WebhookDeliveryOutcome Success(int statusCode, int latencyMs)
    {
        return new WebhookDeliveryOutcome(true, WebhookFailureReason.None, statusCode, null, latencyMs);
    }

    public static WebhookDeliveryOutcome Failure(WebhookFailureReason reason, int? statusCode,
        string? snippet, int latencyMs)
    {
        return new WebhookDeliveryOutcome(false, reason, statusCode, snippet, latencyMs);
    }

    public static WebhookDeliveryOutcome Refused()
    {
        return new WebhookDeliveryOutcome(false, WebhookFailureReason.RefusedTarget, null, null, 0);
    }

    public bool Retryable => Reason != WebhookFailureReason.RefusedTarget;
}

internal interface IWebhookDeliveryClient
{
    Task<WebhookDeliveryOutcome> Post(Uri url, string body, string deliveryId,
        string? headerName, string? headerValue, CancellationToken cancellationToken);

    Task<WebhookVerificationOutcome> Verify(Uri url, string expectedSecretHash, string? headerName,
        string? headerValue, CancellationToken cancellationToken);
}

[ExcludeFromCodeCoverage]
internal sealed record WebhookVerificationOutcome(
    bool Succeeded,
    WebhookFailureReason Reason,
    int? StatusCode,
    string? RemoteBodySnippet)
{
    public static WebhookVerificationOutcome Verified()
    {
        return new WebhookVerificationOutcome(true, WebhookFailureReason.None, 200, null);
    }

    public static WebhookVerificationOutcome Failed(WebhookFailureReason reason, int? statusCode,
        string? snippet)
    {
        return new WebhookVerificationOutcome(false, reason, statusCode, snippet);
    }
}
