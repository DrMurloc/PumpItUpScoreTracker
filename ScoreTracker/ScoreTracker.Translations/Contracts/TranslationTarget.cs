namespace ScoreTracker.Translations.Contracts;

[ExcludeFromCodeCoverage]
public static class TranslationTarget
{
    public const string Pivot = "en-US";

    public static readonly IReadOnlyList<string> All = new[] { "es-ES", "fr-FR", "ko-KR", "pt-BR" };

    public static IReadOnlyList<string> ForSource(string? sourceLanguage)
    {
        if (string.IsNullOrWhiteSpace(sourceLanguage)) return All;

        return All.Where(locale => !SharesLanguage(locale, sourceLanguage)).ToArray();
    }

    public static bool SharesLanguage(string locale, string sourceLanguage)
    {
        return string.Equals(Primary(locale), Primary(sourceLanguage), StringComparison.OrdinalIgnoreCase);
    }

    private static string Primary(string tag)
    {
        var separator = tag.IndexOf('-');

        return separator < 0 ? tag.Trim() : tag[..separator].Trim();
    }
}
