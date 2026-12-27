using ScoreTracker.Domain.Records;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetCountriesQuery : IQuery<IReadOnlyList<CountryRecord>>;
