using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Identity.Application;

internal sealed class GetCountryImagesHandler : IRequestHandler<GetCountryImagesQuery, IReadOnlyDictionary<Name, Uri>>
{
    private readonly IUserRepository _users;

    public GetCountryImagesHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<IReadOnlyDictionary<Name, Uri>> Handle(GetCountryImagesQuery request,
        CancellationToken cancellationToken)
    {
        var images = await _users.GetCountryImages(cancellationToken);
        return request.Countries.Distinct().Where(images.ContainsKey).ToDictionary(country => country, country => images[country]);
    }
}
