using System.Text;

namespace ScoreTracker.Web.Security;

public enum ApiCredentialKind
{
    Bearer,

    Basic
}

public sealed class ApiCredential
{
    private ApiCredential(ApiCredentialKind kind, string secret, string? failure)
    {
        Kind = kind;
        Secret = secret;
        Failure = failure;
    }

    public ApiCredentialKind Kind { get; }

    public string Secret { get; }

    public string? Failure { get; }

    public static ApiCredential Parse(string? header)
    {
        if (string.IsNullOrWhiteSpace(header)) return Failed("Authorization header is empty");

        if (header.StartsWith("Bearer ", StringComparison.Ordinal))
            return new ApiCredential(ApiCredentialKind.Bearer, header["Bearer ".Length..].Trim(), null);

        if (!header.StartsWith("Basic ", StringComparison.Ordinal))
            return Failed("Authorization must be Bearer (tool key) or Basic (personal token)");

        string decoded;
        try
        {
            decoded = Encoding.GetEncoding("iso-8859-1")
                .GetString(Convert.FromBase64String(header["Basic ".Length..].Trim()));
        }
        catch (Exception)
        {
            return Failed("Could not decode credentials");
        }

        var split = decoded.Split(":");
        if (split.Length != 2) return Failed("Basic credentials must be username:password");

        return new ApiCredential(ApiCredentialKind.Basic, split[1], null);
    }

    private static ApiCredential Failed(string reason)
    {
        return new ApiCredential(ApiCredentialKind.Basic, string.Empty, reason);
    }
}
