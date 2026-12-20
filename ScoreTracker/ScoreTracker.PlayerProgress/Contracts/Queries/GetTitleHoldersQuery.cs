using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetTitleHoldersQuery(MixEnum Mix, Name Title, IReadOnlyList<Name> Ladder)
    : IQuery<TitleHoldersRecord>
{
    public GetTitleHoldersQuery(MixEnum mix, Name title) : this(mix, title, Array.Empty<Name>())
    {
    }
}
