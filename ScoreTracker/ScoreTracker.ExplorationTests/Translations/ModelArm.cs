using ScoreTracker.Domain.Records;

namespace ScoreTracker.ExplorationTests.Translations;

internal sealed record ModelArm(
    string Name,
    string ModelId,
    decimal InputPerMillion,
    decimal OutputPerMillion,
    bool SupportsEffort,
    bool ThinksByDefault)
{
    public static readonly ModelArm Opus =
        new("Opus 5", "claude-opus-5", 5.00m, 25.00m, SupportsEffort: true, ThinksByDefault: true);

    public static readonly ModelArm Sonnet =
        new("Sonnet 5", "claude-sonnet-5", 3.00m, 15.00m, SupportsEffort: true, ThinksByDefault: true);

    public static readonly ModelArm Haiku =
        new("Haiku 4.5", "claude-haiku-4-5", 1.00m, 5.00m, SupportsEffort: false, ThinksByDefault: false);

    public static readonly IReadOnlyList<ModelArm> All = new[] { Opus, Sonnet, Haiku };

    public static ModelArm For(string modelId)
    {
        return All.FirstOrDefault(a => a.ModelId == modelId)
               ?? throw new InvalidOperationException($"No pricing on file for '{modelId}'.");
    }

    public decimal Cost(LanguageModelUsage usage)
    {
        return (usage.InputTokens * InputPerMillion
                + usage.CacheReadInputTokens * InputPerMillion * 0.1m
                + usage.CacheCreationInputTokens * InputPerMillion * 1.25m
                + usage.OutputTokens * OutputPerMillion) / 1_000_000m;
    }
}
