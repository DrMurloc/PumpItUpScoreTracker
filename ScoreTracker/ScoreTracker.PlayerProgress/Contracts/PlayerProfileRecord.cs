using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerProfileRecord(
    Guid UserId,
    Name PlayerName,
    Uri ProfileImage,
    Name? Country,
    PlayerVisibility Visibility,
    double Pumbility,
    int TotalRating,
    double SinglesRating,
    double DoublesRating,
    double SinglesCompetitiveLevel,
    double DoublesCompetitiveLevel,
    int HighestLevel,
    int ClearCount,
    IReadOnlyList<PlayerFolderCompletionRecord> FolderCompletion);

[ExcludeFromCodeCoverage]
public sealed record PlayerFolderCompletionRecord(
    ChartType Type,
    int Level,
    int Passed,
    int Total,
    IReadOnlyDictionary<PhoenixLetterGrade, int> GradeCounts);
