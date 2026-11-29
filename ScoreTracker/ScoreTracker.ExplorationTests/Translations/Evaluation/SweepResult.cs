using ScoreTracker.Translations.Contracts;

namespace ScoreTracker.ExplorationTests.Translations.Evaluation;

internal sealed record SweepResult(
    ModelArm Arm,
    CorpusComment Comment,
    TranslationOutcome? Outcome,
    string? Failure)
{
    public decimal Cost => Outcome?.Calls.Sum(c => Arm.Cost(c.Usage)) ?? 0m;

    public bool DetectedLanguageCorrectly =>
        Outcome != null &&
        Outcome.Pivot.SourceLanguage.StartsWith(Comment.ExpectedLanguage, StringComparison.OrdinalIgnoreCase);

    public IReadOnlyList<EntityFinding> Entities =>
        Outcome == null ? [] : EntityPreservationCheck.Check(Comment, Outcome);
}
