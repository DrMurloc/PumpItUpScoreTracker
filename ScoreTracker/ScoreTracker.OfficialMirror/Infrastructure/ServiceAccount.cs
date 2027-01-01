using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal static class ServiceAccount
{
    public const string English = "en";

    public static async Task<HttpClient> SignInAsTheService(this IPiuGameApi piuGame, MixEnum mix, PiuGameConfiguration configuration, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configuration.ServiceUsername) || string.IsNullOrWhiteSpace(configuration.ServicePassword))
            throw new InvalidOperationException(
                "The Phoenix 2 leaderboards are login-gated: configure PiuGame:ServiceUsername and " +
                "PiuGame:ServicePassword (a dedicated service account) to read them.");

        var (client, _) = await piuGame.GetSessionId(mix, configuration.ServiceUsername, configuration.ServicePassword, cancellationToken);
        await piuGame.SetLanguage(mix, client, English, cancellationToken);
        return client;
    }
}
