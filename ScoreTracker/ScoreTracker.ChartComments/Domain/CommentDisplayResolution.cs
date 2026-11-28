using ScoreTracker.Translations.Contracts;

namespace ScoreTracker.ChartComments.Domain;

internal static class CommentDisplayResolution
{
    internal sealed record Resolution(string? RenderingLocale, bool Pending);

    public static Resolution Resolve(string? readerLocale, string? preferredLocale, string? sourceLanguage,
        IReadOnlyList<string> availableLocales, bool queued)
    {
        var effective = string.IsNullOrWhiteSpace(preferredLocale) ? readerLocale : preferredLocale;

        if (string.IsNullOrWhiteSpace(effective)) return new Resolution(null, false);

        if (sourceLanguage != null && TranslationTarget.SharesLanguage(effective, sourceLanguage))
            return new Resolution(null, false);

        var match = availableLocales.FirstOrDefault(locale =>
            TranslationTarget.SharesLanguage(locale, effective));
        if (match != null) return new Resolution(match, false);

        var oneIsComing = queued && availableLocales.Count == 0 && RendersFor(effective);

        return new Resolution(null, oneIsComing);
    }

    private static bool RendersFor(string locale)
    {
        return TranslationTarget.SharesLanguage(TranslationTarget.Pivot, locale)
               || TranslationTarget.All.Any(target => TranslationTarget.SharesLanguage(target, locale));
    }
}
