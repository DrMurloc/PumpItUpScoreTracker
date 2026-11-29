using System.Net;
using System.Net.Sockets;

namespace ScoreTracker.CommunityTools.Domain;

internal static class WebhookTarget
{
    public static bool HasUsableScheme(Uri url)
    {
        return url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp;
    }

    public static bool IsPrivate(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;

        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal) return true;
            var v6 = address.GetAddressBytes();
            if ((v6[0] & 0xFE) == 0xFC) return true;
            if (address.IsIPv4MappedToIPv6) return IsPrivate(address.MapToIPv4());
            return false;
        }

        var b = address.GetAddressBytes();
        return b[0] switch
        {
            10 => true,
            127 => true,
            169 when b[1] == 254 => true,
            172 when b[1] >= 16 && b[1] <= 31 => true,
            192 when b[1] == 168 => true,
            0 => true,
            _ => false
        };
    }

    public static bool HasPrivateHostname(Uri url)
    {
        var host = url.Host;
        return host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
               || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
               || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
               || host.EndsWith(".internal", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsLocalTarget(Uri url)
    {
        if (HasPrivateHostname(url)) return true;
        return IPAddress.TryParse(url.IdnHost, out var address) && IsPrivate(address);
    }
}
