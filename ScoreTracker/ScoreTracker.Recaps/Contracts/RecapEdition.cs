using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

public sealed record RecapEdition(string Key, DateTimeOffset From, DateTimeOffset Until, IReadOnlyList<MixEnum> Mixes,
    DateTimeOffset FinalFrom, FeatureToggle Toggle)
{
    public bool Covers(DateTimeOffset moment)
    {
        return moment >= From && moment < Until;
    }

    public bool IsFinalAt(DateTimeOffset moment)
    {
        return moment >= FinalFrom;
    }
}
