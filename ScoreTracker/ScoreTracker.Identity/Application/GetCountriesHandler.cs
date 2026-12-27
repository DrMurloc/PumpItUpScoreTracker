using MediatR;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;

namespace ScoreTracker.Identity.Application;

internal sealed class GetCountriesHandler(IUserRepository users) : IRequestHandler<GetCountriesQuery, IReadOnlyList<CountryRecord>>
{
    public async Task<IReadOnlyList<CountryRecord>> Handle(GetCountriesQuery request, CancellationToken cancellationToken)
    {
        return (await users.GetCountries(cancellationToken)).OrderBy(country => country.Name).ToArray();
    }
}
