using System.Security.Cryptography;
using System.Text;

namespace ScoreTracker.CommunityTools.Domain;

internal static class WebhookSecrets
{
    public const string VerificationType = "url_verification";

    public static string HashOf(string secret)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret.Trim())));
    }

    public static bool Answers(string? responseBody, string expectedHash)
    {
        if (string.IsNullOrWhiteSpace(responseBody)) return false;

        foreach (var candidate in Candidates(responseBody.Trim()))
            if (CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(HashOf(candidate)),
                    Encoding.UTF8.GetBytes(expectedHash)))
                return true;

        return false;
    }

    private static IEnumerable<string> Candidates(string body)
    {
        yield return body;

        if (body.Length > 1 && body[0] == '"' && body[^1] == '"')
            yield return body[1..^1];

        var start = -1;
        for (var i = 0; i < body.Length; i++)
        {
            if (body[i] != '"' || (i > 0 && body[i - 1] == '\\')) continue;

            if (start < 0) start = i + 1;
            else
            {
                yield return body[start..i];
                start = -1;
            }
        }
    }
}
