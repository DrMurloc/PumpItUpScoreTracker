using MediatR;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Application.Handlers;

public sealed class RenderShareCardHandler : IRequestHandler<GetTierListShareCardQuery, byte[]>,
    IRequestHandler<GetRecapShareCardQuery, byte[]>,
    IRequestHandler<PrefetchShareCardArtCommand>
{
    private readonly IShareCardRenderer _renderer;

    public RenderShareCardHandler(IShareCardRenderer renderer)
    {
        _renderer = renderer;
    }

    public Task<byte[]> Handle(GetTierListShareCardQuery request, CancellationToken cancellationToken)
    {
        return _renderer.RenderTierListCard(request.Card, cancellationToken);
    }

    public Task<byte[]> Handle(GetRecapShareCardQuery request, CancellationToken cancellationToken)
    {
        return _renderer.RenderRecapCard(request.Card, cancellationToken);
    }

    public Task Handle(PrefetchShareCardArtCommand request, CancellationToken cancellationToken)
    {
        return _renderer.PrefetchImages(request.Urls, cancellationToken);
    }
}
