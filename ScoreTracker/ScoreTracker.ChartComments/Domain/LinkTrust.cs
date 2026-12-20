namespace ScoreTracker.ChartComments.Domain;

internal sealed class LinkTrust
{
    internal static readonly IReadOnlyList<string> KnownDomains = new[]
    {
        "piuscores.arroweclip.se",
        "youtube.com",
        "youtu.be",
        "reddit.com",
        "redd.it",
        "pumpout2020.anyhowstep.com",
        "piugame.com",
        "piucenter.com"
    };

    private readonly HashSet<string> _toolHosts;

    public LinkTrust(IEnumerable<string>? toolHosts = null)
    {
        _toolHosts = (toolHosts ?? Array.Empty<string>())
            .Select(Normalize)
            .Where(host => host.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public static Uri? TryParse(string candidate)
    {
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)) return null;

        return uri.Scheme is "http" or "https" ? uri : null;
    }

    public bool IsTrusted(Uri uri)
    {
        var host = Normalize(uri.Host);
        if (host.Length == 0) return false;
        if (_toolHosts.Contains(host)) return true;

        return KnownDomains.Any(domain => MatchesOnDotBoundary(host, domain));
    }

    private static bool MatchesOnDotBoundary(string host, string domain)
    {
        if (host.Equals(domain, StringComparison.OrdinalIgnoreCase)) return true;

        return host.Length > domain.Length + 1
               && host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
    }

    private static string Normalize(string host)
    {
        return host.Trim().TrimEnd('.').ToLowerInvariant();
    }
}
