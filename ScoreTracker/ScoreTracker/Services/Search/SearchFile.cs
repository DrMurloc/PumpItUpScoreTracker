using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ScoreTracker.Web.Services.Search;

public sealed record SearchFile(byte[] Content, string Hash)
{
    private static readonly JsonSerializerOptions Compact = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static SearchFile Holding<T>(T what)
    {
        var content = JsonSerializer.SerializeToUtf8Bytes(what, Compact);
        return new SearchFile(content, Convert.ToHexStringLower(SHA256.HashData(content))[..16]);
    }
}
