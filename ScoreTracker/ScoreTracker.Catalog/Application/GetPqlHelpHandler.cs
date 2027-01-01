using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetPqlHelpHandler(PqlFactReader facts) : IRequestHandler<GetPqlHelpQuery, PqlHelp>
{
    private static readonly IReadOnlyCollection<PqlField> AboutThePlayer =
        PqlFields.All.Where(field => field.AboutThePlayer).ToArray();

    public async Task<PqlHelp> Handle(GetPqlHelpQuery request, CancellationToken cancellationToken)
    {
        var mix = await facts.GetMix(request.Mix, cancellationToken);
        var player = request.UserId is { } userId
            ? await facts.GetPlayer(request.Mix, userId, AboutThePlayer, cancellationToken)
            : PqlPlayer.Nobody;
        cancellationToken.ThrowIfCancellationRequested();
        var context = new PqlContext(mix, player, request.UserId != null, request.OffersEveryMix, request.Fields,
            cancellationToken);
        return new PqlHelper(context, request).Answer();
    }
}
