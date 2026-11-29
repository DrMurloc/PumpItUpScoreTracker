using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public sealed record DeliveryPayload(
    string DeliveryId,
    int SchemaVersion,
    DateTimeOffset SentAt,
    bool Test,
    DeliveryPayload.PlayerBlock Player,
    Guid? SessionId,
    IReadOnlyList<DeliveryPayload.Change> Changes,
    string? Next)
{
    public const int CurrentSchemaVersion = 1;

    [ExcludeFromCodeCoverage]
    public sealed record PlayerBlock(string Mix, string ScoringModel, Guid UserId, string Username,
        string? GameTag);

    [ExcludeFromCodeCoverage]
    public sealed record Change(
        Guid ChartId,
        bool IsNewPass,
        int? OldScore,
        int? NewScore,
        string? OldLetterGrade,
        string? NewLetterGrade,
        string? Plate,
        bool IsBroken);

    public static string ScoringModelOf(MixEnum mix)
    {
        return mix.UsesLegacyScoring() ? "legacy" : "phoenix";
    }
}
