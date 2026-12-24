using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlainFacts(
    MixEnum Mix,
    int Plays,
    int ChartsPassed,
    int Sessions,
    int Days,
    double HoursInSessions,
    double HoursOfSongs,
    HardestPass? HardestPass,
    WorldPlace? WorldPlace,
    AheadOf? AheadOf);

[ExcludeFromCodeCoverage]
public sealed record HardestPass(Guid ChartId, int Level, int? Score);

[ExcludeFromCodeCoverage]
public sealed record WorldPlace(Guid ChartId, int Place, int Names, int NamesInFirst);

[ExcludeFromCodeCoverage]
public sealed record AheadOf(Guid ChartId, int Score, int People);
