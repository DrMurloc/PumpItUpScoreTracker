using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record DrawRandomChartsQuery(RandomSettings Settings, MixEnum Mix = MixEnum.Phoenix)
        : IQuery<IEnumerable<Chart>>;
}
