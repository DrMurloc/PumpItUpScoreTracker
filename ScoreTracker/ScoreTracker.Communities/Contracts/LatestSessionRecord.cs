using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record LatestSessionRecord(
    SessionPlayerRecord Player,
    DateTimeOffset At,
    DateOnly Day,
    bool IsFirst,
    int Upscores,
    IReadOnlyList<double> Sums,
    IReadOnlyList<SignificantWin> Wins)
{
    public double this[ActivityStat stat] => Sums[(int)stat];
}

[ExcludeFromCodeCoverage]
public sealed record SessionPlayerRecord(
    Guid UserId,
    Name Name,
    Uri ProfileImage,
    bool IsPublic,
    Name? Country,
    UsState? State,
    IReadOnlyList<Name> In);
