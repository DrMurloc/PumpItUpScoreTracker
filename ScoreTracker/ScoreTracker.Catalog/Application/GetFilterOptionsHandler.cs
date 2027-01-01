using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetFilterOptionsHandler(PqlFactReader facts, ChartNameReader names)
    : IRequestHandler<GetFilterOptionsQuery, FilterAsOptions>
{
    private static readonly IReadOnlyDictionary<FilterPart, PqlField[]> AboutThePlayer =
        new Dictionary<FilterPart, PqlField[]>
        {
            [FilterPart.YourScores] = [PqlFields.Passed, PqlFields.Played],
            [FilterPart.OtherMixes] = [PqlFields.PassedOn],
            [FilterPart.GradePlateAndLists] =
                [PqlFields.Grade, PqlFields.Score, PqlFields.Plate, PqlFields.SavedIn, PqlFields.CountsIn, PqlFields.RecordedDays]
        };

    public async Task<FilterAsOptions> Handle(GetFilterOptionsQuery request, CancellationToken cancellationToken)
    {
        var mixes = await facts.GetMixes(request.Mixes, cancellationToken);
        var typed = await names.Find(request.PlainSearch, mixes, request.Of, cancellationToken);
        var player = request.UserId is { } userId
            ? await facts.GetPlayer(mixes, userId, WhatItAsksAboutThePlayer(request, mixes), cancellationToken)
            : PqlPlayer.Nobody;
        cancellationToken.ThrowIfCancellationRequested();
        var context = new PqlContext(mixes, player, new GetPqlHelpQuery(request.Mixes, request.UserId, request.Filter)
            { OffersEveryMix = true, Of = request.Of }, cancellationToken, typed.Charts, typed.People);
        return PqlOptions.Answer(context, request);
    }

    private static IReadOnlyCollection<PqlField> WhatItAsksAboutThePlayer(GetFilterOptionsQuery request, PqlMixes mixes)
    {
        string?[] texts = [request.Filter, request.Press?.Choice];
        return texts.OfType<string>().SelectMany(text =>
                PqlQuestion.Of(new FindChartsQuery(request.Mixes, text, request.UserId), mixes).Fields)
            .Concat(request.Open.SelectMany(part => AboutThePlayer.GetValueOrDefault(part, []))).ToHashSet();
    }
}
