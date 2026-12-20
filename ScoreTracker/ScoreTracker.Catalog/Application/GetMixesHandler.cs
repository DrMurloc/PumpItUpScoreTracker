using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMixesHandler : IRequestHandler<GetMixesQuery, IReadOnlyList<MixRecord>>
{
    public Task<IReadOnlyList<MixRecord>> Handle(GetMixesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<MixRecord> mixes = Enum.GetValues<MixEnum>()
            .OrderBy(m => m.DisplayOrder())
            .Select(m => new MixRecord(m, m.ToString(), m.GetName(), m.DisplayOrder(), m.IsPrimary(),
                m.UsesLegacyScoring()))
            .ToArray();
        return Task.FromResult(mixes);
    }
}
