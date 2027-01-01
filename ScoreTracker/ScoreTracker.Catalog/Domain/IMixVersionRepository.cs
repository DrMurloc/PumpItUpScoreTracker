using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Domain;

internal interface IMixVersionRepository
{
    Task<IReadOnlyList<VersionStamp>> GetVersions(MixEnum mix, CancellationToken cancellationToken = default);

    Task<Guid> Create(MixEnum mix, string name, DateOnly? releaseDate, CancellationToken cancellationToken = default);
}
