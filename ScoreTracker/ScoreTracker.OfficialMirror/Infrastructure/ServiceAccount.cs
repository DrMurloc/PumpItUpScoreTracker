using Microsoft.Extensions.Logging;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal static class ServiceAccount
{
    public const string English = "en";
    public const string Korean = "ko";

    public static async Task<HttpClient> SignInAsTheService(this IPiuGameApi piuGame, MixEnum mix, PiuGameConfiguration configuration, ILogger logger, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configuration.ServiceUsername) || string.IsNullOrWhiteSpace(configuration.ServicePassword))
            throw new InvalidOperationException(
                "The Phoenix 2 leaderboards are login-gated: configure PiuGame:ServiceUsername and " +
                "PiuGame:ServicePassword (a dedicated service account) to read them.");

        var (client, _) = await piuGame.GetSessionId(mix, configuration.ServiceUsername, configuration.ServicePassword, cancellationToken);
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limited.CancelAfter(configuration.LanguageLimitMilliseconds);
        try
        {
            await piuGame.SetLanguage(mix, client, English, limited.Token);
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(e, "PIUGAME's language could not be set to English for the service account; reading on in the one it has");
        }

        return client;
    }
}
