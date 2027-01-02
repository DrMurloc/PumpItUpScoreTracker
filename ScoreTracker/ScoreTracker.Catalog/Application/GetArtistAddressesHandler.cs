using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetArtistAddressesHandler(SongReader songs) : IRequestHandler<GetArtistAddressesQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> Handle(GetArtistAddressesQuery request, CancellationToken cancellationToken)
    {
        var (_, index) = await songs.Read(cancellationToken);
        return new[] { Listed.SongArtists, Listed.StepArtists }
            .SelectMany(people => index.Of(people).All.Select(person => person.Page).OfType<string>().Order(StringComparer.Ordinal)).ToArray();
    }
}
