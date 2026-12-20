using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ExplorationTests.LiveSite;

public sealed class PiuGameSessionFixture : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly HttpClient _publicClient;
    private HttpClient? _authenticatedClient;
    private HttpClient? _authenticatedPhoenix2Client;

    public PiuGameSessionFixture()
    {
        _publicClient = new HttpClient();
        _publicClient.DefaultRequestHeaders.Add("Origin", "https://phoenix.piugame.com");
        Api = new PiuGameApi(_publicClient, NullLogger<PiuGameApi>.Instance, Mock.Of<ICurrentUserAccessor>(),
            Options.Create(new PiuGameConfiguration()));
    }

    internal PiuGameApi Api { get; }

    public string? SessionId { get; private set; }

    private static readonly Lazy<IConfigurationRoot> Configuration = new(() =>
        new ConfigurationBuilder()
            .AddUserSecrets<PiuGameSessionFixture>(optional: true)
            .Build());

    public static string? Username =>
        Environment.GetEnvironmentVariable("PIU_TEST_USERNAME") ?? Configuration.Value["PiuTest:Username"];

    public static string? Password =>
        Environment.GetEnvironmentVariable("PIU_TEST_PASSWORD") ?? Configuration.Value["PiuTest:Password"];

    public static bool CredentialsConfigured =>
        !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(Password);

    public void Dispose()
    {
        _publicClient.Dispose();
        _authenticatedClient?.Dispose();
        _authenticatedPhoenix2Client?.Dispose();
        _gate.Dispose();
    }

    internal async Task<HttpClient> GetAuthenticatedClient(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_authenticatedClient is not null) return _authenticatedClient;

            var (client, sid) = await Api.GetSessionId(MixEnum.Phoenix, Username!, Password!, cancellationToken);
            Assert.False(string.IsNullOrWhiteSpace(sid),
                "Login against the live site produced no session id — the PIU login flow has changed shape.");
            SessionId = sid;
            _authenticatedClient = client;
            return client;
        }
        finally
        {
            _gate.Release();
        }
    }

    internal async Task<HttpClient> GetAuthenticatedPhoenix2Client(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_authenticatedPhoenix2Client is not null) return _authenticatedPhoenix2Client;

            var (client, sid) = await Api.GetSessionId(MixEnum.Phoenix2, Username!, Password!, cancellationToken);
            Assert.False(string.IsNullOrWhiteSpace(sid),
                "Login against the Phoenix 2 site produced no session id — the PIU login flow has changed shape.");
            _authenticatedPhoenix2Client = client;
            return client;
        }
        finally
        {
            _gate.Release();
        }
    }
}
