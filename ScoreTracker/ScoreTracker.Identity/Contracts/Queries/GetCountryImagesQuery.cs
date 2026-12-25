using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCountryImagesQuery(IReadOnlyCollection<Name> Countries) : IQuery<IReadOnlyDictionary<Name, Uri>>;
