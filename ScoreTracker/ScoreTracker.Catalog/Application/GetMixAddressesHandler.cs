using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMixAddressesHandler(MixReader mixes) : IRequestHandler<GetMixAddressesQuery, IReadOnlyList<string>>
{
    public async Task<IReadOnlyList<string>> Handle(GetMixAddressesQuery request, CancellationToken cancellationToken)
    {
        var onFile = await mixes.Read(cancellationToken);
        return onFile.Known.WithSongs.OrderBy(mix => mix.DisplayOrder())
            .SelectMany(mix => onFile.On(mix).Updates.Skip(1).Select(update => update.Name.PagePath()).Prepend(mix.PagePath())).ToArray();
    }
}
