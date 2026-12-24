namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record SupportedCulture(string Code, string NativeName);

[ExcludeFromCodeCoverage]
public static class SupportedCultures
{
    public const string Default = "en-US";

    public const string Automatic = "__automatic";

    public static readonly IReadOnlyList<SupportedCulture> All = new SupportedCulture[]
    {
        new("en-US", "English"),
        new("es-MX", "Español (México)"),
        new("es-ES", "Español (España)"),
        new("pt-BR", "Português"),
        new("ko-KR", "한국어"),
        new("ja-JP", "日本語"),
        new("fr-FR", "Français"),
        new("it-IT", "Italiano"),
        new("en-ZW", "Murloc")
    };

    private static readonly IReadOnlyDictionary<string, string> PrimaryLanguageDefaults =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = "en-US",
            ["es"] = "es-ES",
            ["pt"] = "pt-BR",
            ["ko"] = "ko-KR",
            ["ja"] = "ja-JP",
            ["fr"] = "fr-FR",
            ["it"] = "it-IT"
        };

    private static readonly IReadOnlySet<string> RegionsReadingMexicosSpanish =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "419", "AR", "BO", "BR", "BZ", "CL", "CO", "CR", "CU", "DO", "EC", "GT", "HN", "MX", "NI", "PA", "PE",
            "PR", "PY", "SV", "US", "UY", "VE"
        };

    public static string[] Codes()
    {
        return All.Select(c => c.Code).ToArray();
    }

    public static string? ResolveClosest(string? languageTag)
    {
        if (string.IsNullOrWhiteSpace(languageTag)) return null;

        var tag = languageTag.Trim();

        var exact = NormalizeOrNull(tag);
        if (exact != null) return exact;

        var subtags = tag.Split('-');
        if (string.Equals(subtags[0], "es", StringComparison.OrdinalIgnoreCase)
            && subtags.Skip(1).Any(RegionsReadingMexicosSpanish.Contains))
            return "es-MX";

        return PrimaryLanguageDefaults.TryGetValue(subtags[0], out var code) ? code : null;
    }

    public static bool IsSupported(string? code)
    {
        return code != null && All.Any(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase));
    }

    public static string Normalize(string? code)
    {
        return All.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))?.Code
               ?? Default;
    }

    public static string? NormalizeOrNull(string? code)
    {
        return All.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))?.Code;
    }

    public static string NativeNameFor(string? code)
    {
        return All.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))
            ?.NativeName ?? All[0].NativeName;
    }
}
