using Azure.Core;
using Azure.Identity;
using ScoreTracker.Operations.Wiring;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed record TelemetrySource(Uri? Address, TokenCredential Credential, string? Recorded = null)
{
    private static readonly Uri Nowhere = new("https://recorded.invalid/");

    public static TelemetrySource Of(TelemetryConfiguration configuration, bool isADevelopmentMachine)
    {
        if (isADevelopmentMachine && configuration.Recorded is { Length: > 0 } folder)
            return new TelemetrySource(Nowhere, DelegatedTokenCredential.Create((_, _) => new AccessToken("recorded", DateTimeOffset.MaxValue)), folder);
        var isAnAddress = Uri.TryCreate(configuration.Resource, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps;
        return new TelemetrySource(isAnAddress ? address : null, new DefaultAzureCredential());
    }

    public HttpMessageHandler Connect() => Recorded != null ? new RecordedAnswers(Recorded) : new SocketsHttpHandler { AllowAutoRedirect = false };
}
