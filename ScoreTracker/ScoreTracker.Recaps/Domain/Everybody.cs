using ScoreTracker.Domain.Records;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal sealed record Everybody(
    RecapEdition Edition,
    IReadOnlyList<RecapPlayer> Players,
    IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, Chart>> Charts,
    IReadOnlyDictionary<MixEnum, BestPasses> BestPasses,
    IReadOnlyList<PlayerMadeCommunity> Communities,
    IReadOnlyDictionary<Guid, double> Popularity,
    IReadOnlySet<Guid> HardmodeCharts,
    IReadOnlySet<WeeklyBoardChart> WeeklyCharts,
    IReadOnlyDictionary<Guid, decimal> BracketShares)
{
    public OnWorldBoards OnWorldBoards { get; init; } = OnWorldBoards.Nobody;
}
