using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain;

[ExcludeFromCodeCoverage]
internal sealed record MixVersion(Guid Id, MixEnum Mix, string Name, DateOnly? ReleaseDate, int SortOrder);

internal interface IMixVersionRepository
{
    Task<IReadOnlyList<MixVersion>> GetVersions(MixEnum mix, CancellationToken cancellationToken = default);

    Task<Guid> Create(MixEnum mix, string name, DateOnly? releaseDate, CancellationToken cancellationToken = default);
}
