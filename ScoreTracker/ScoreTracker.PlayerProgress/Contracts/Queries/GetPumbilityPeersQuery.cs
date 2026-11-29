using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetPumbilityPeersQuery(ChartType ChartType, MixEnum Mix = MixEnum.Phoenix)
        : IQuery<IReadOnlyCollection<PeerVoice>>;
}
