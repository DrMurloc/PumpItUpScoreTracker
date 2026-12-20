using ScoreTracker.Translations.Contracts;

namespace ScoreTracker.ExplorationTests.Translations.Evaluation;

internal sealed record EntityFinding(string Comment, string Locale, string Token, bool Survived);

internal static class EntityPreservationCheck
{
    private static readonly IReadOnlyDictionary<string, string[]> Aliases =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Fefemz"] = ["Fefemz", "피펨즈"],
            ["fefemz"] = ["Fefemz", "피펨즈"],
            ["Big One"] = ["Big One", "B1G", "빅원"],
            ["B1G"] = ["B1G", "Big One", "빅원"],
            ["Andamiro"] = ["Andamiro", "안다미로"],
            ["AM"] = ["AM", "Andamiro", "안다미로"],
            ["Phoenix 2"] = ["Phoenix 2", "피닉스 2", "PHX 2"],
            ["PHX"] = ["PHX", "Phoenix", "피닉스"]
        };

    public static IReadOnlyList<EntityFinding> Check(CorpusComment comment, TranslationOutcome outcome)
    {
        var findings = new List<EntityFinding>();

        foreach (var (locale, text) in outcome.Translations)
        {
            foreach (var token in comment.MustSurviveEverywhere)
                findings.Add(new EntityFinding(comment.Id, locale, token, Contains(text, token)));

            if (locale == "ko-KR") continue;

            foreach (var token in comment.NamesInLatinScript)
                findings.Add(new EntityFinding(comment.Id, locale, token, Contains(text, token)));
        }

        return findings;
    }

    private static bool Contains(string text, string token)
    {
        var accepted = Aliases.TryGetValue(token, out var forms) ? forms : [token];

        return accepted.Any(form => text.Contains(form, StringComparison.OrdinalIgnoreCase));
    }
}
