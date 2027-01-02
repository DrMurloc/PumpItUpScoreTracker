using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetPqlHelpHandler(PqlFactReader facts, ChartNameReader names) : IRequestHandler<GetPqlHelpQuery, PqlHelp>
{
    public async Task<PqlHelp> Handle(GetPqlHelpQuery request, CancellationToken cancellationToken)
    {
        var mixes = await facts.GetMixes(request.Mixes, cancellationToken);
        var player = request.UserId is { } userId
            ? await facts.GetPlayer(mixes, userId, WhatItMayAskAboutThePlayer(request), cancellationToken)
            : PqlPlayer.Nobody;
        var typed = await names.Find(request.PlainSearch, mixes, request.Of, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return new PqlHelper(new PqlContext(mixes, player, request, cancellationToken, typed.Charts, typed.People), request).Answer();
    }

    private static IReadOnlyCollection<PqlField> WhatItMayAskAboutThePlayer(GetPqlHelpQuery request)
    {
        string?[] texts = [request.Text, request.Before, request.Add, ..request.Recent];
        return PqlFields.All.Where(field => field.AboutThePlayer && (request.OffersEveryMix || !field.WaitsForEveryMix ||
            texts.Any(text => PqlText.Squeeze(text ?? "").Contains(PqlText.Squeeze(field.Name), StringComparison.Ordinal))))
            .ToArray();
    }
}
