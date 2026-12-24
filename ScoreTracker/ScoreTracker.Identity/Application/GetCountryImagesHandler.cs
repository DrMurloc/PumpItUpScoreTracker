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
        var images = await Task.WhenAll(request.Countries.Distinct().Select(async country =>
            (Country: country, Image: await _users.GetCountryImage(country, cancellationToken))));
        return images.Where(i => i.Image != null).ToDictionary(i => i.Country, i => i.Image!);
    }
}
