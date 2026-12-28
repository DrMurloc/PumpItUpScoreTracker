using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Wiring;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class WebhookConnections
{
    private static readonly TimeSpan LongestToConnect = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan AnAddressHolds = TimeSpan.FromMinutes(2);

    private readonly IOptions<CommunityToolsConfiguration> _configuration;

    private WebhookConnections(IOptions<CommunityToolsConfiguration> configuration)
    {
        _configuration = configuration;
    }

    public static HttpClient Client(IOptions<CommunityToolsConfiguration> configuration)
    {
        return new HttpClient(new SocketsHttpHandler
        {
            ConnectCallback = new WebhookConnections(configuration).Connect,
            ConnectTimeout = LongestToConnect,
            PooledConnectionLifetime = AnAddressHolds,
            UseCookies = false,
            UseProxy = false
        });
    }

    private async ValueTask<Stream> Connect(SocketsHttpConnectionContext context, CancellationToken cancellationToken)
    {
        var server = context.DnsEndPoint;
        var addresses = IPAddress.TryParse(server.Host, out var address)
            ? [address]
            : await Dns.GetHostAddressesAsync(server.Host, cancellationToken);
        if (!_configuration.Value.AllowPrivateWebhookTargets && addresses.Any(WebhookTarget.IsPrivate))
            throw new PrivateWebhookAddressException("That address is on a private network.");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, server.Port, cancellationToken);
            return new NetworkStream(socket, true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
