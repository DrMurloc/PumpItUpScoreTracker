using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetTranslatedSongNamesQuery(Name CultureCode) : IQuery<IReadOnlyDictionary<Name, Name>>;
