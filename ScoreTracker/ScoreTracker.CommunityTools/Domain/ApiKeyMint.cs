using System.Security.Cryptography;
using System.Text;

namespace ScoreTracker.CommunityTools.Domain;

internal static class ApiKeyMint
{
    public const string Prefix = "piu_scores_live_";

    private const string LegacyPrefix = "pst_live_";

    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(182);

    public const int MaxActiveKeys = 2;

    public static (string Key, string Hash, string Last4) Mint()
    {
        var key = Prefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        return (key, HashOf(key), key[^4..]);
    }

    public static string HashOf(string key)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }

    public static bool LooksLikeAKey(string? candidate)
    {
        return HasShape(candidate, Prefix) || HasShape(candidate, LegacyPrefix);
    }

    private static bool HasShape(string? candidate, string prefix)
    {
        return candidate is not null
               && candidate.StartsWith(prefix, StringComparison.Ordinal)
               && candidate.Length == prefix.Length + 64;
    }
}
