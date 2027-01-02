using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Domain.Search;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Application;

internal sealed class GetMixNumbersHandler(PqlFactReader filters, ChartNameReader names)
    : IRequestHandler<GetMixNumbersQuery, MixNumbers>
{
    public async Task<MixNumbers> Handle(GetMixNumbersQuery request, CancellationToken cancellationToken)
    {
        var mixes = await filters.GetMixes(Enum.GetValues<MixEnum>(), cancellationToken);
        var typed = await names.Find(request.Text, mixes.EachAlone, request.Of, cancellationToken);
        var player = await Player(request, mixes, cancellationToken);
        var each = PqlContext.OfEveryMix(mixes.EachAlone, player, request.UserId, cancellationToken);
        var filter = new FilterOnItsWay(Nobody(mixes.LookingAt(request.Mixes)), request.Filter ?? "");
        var among = typed.Charts ?? each.All;

        var found = mixes.Each.Where(mixes.HasCharts).ToDictionary(mix => mix, mix =>
        {
            var there = Nobody(mixes.Alone(mix));
            return FinishedFilter.In(there, filter.To(there)).Find(each).And(mixes.On(mix)).And(among);
        });
        var numbers = new MixNumbers(found.ToDictionary(mix => mix.Key, mix => mixes.Count(request.Of, mix.Value, typed.People)), null);
        if (request.UserId == null) return numbers;

        var played = each.All.Where(chart => new PqlRow(mixes.Charts[chart], player).Best != null);
        var passed = played.Where(chart => new PqlRow(mixes.Charts[chart], player).Pass != null);
        return numbers with
        {
            Passed = found.Where(mix => mix.Value.CountWith(played) > 0)
                .ToDictionary(mix => mix.Key, mix => mixes.Count(request.Of, mix.Value.And(passed), typed.People))
        };

        PqlContext Nobody(PqlMixes there) => PqlContext.OfEveryMix(there, PqlPlayer.Nobody, request.UserId, cancellationToken);
    }

    private async Task<PqlPlayer> Player(GetMixNumbersQuery request, PqlMixes mixes, CancellationToken cancellationToken)
    {
        if (request.UserId is not { } userId) return PqlPlayer.Nobody;
        var asked = PqlQuestion.Of(new FindChartsQuery(request.Mixes, request.Filter ?? "", userId), mixes).Fields;
        return await filters.GetPlayer(mixes, userId, [PqlFields.Passed, ..asked], cancellationToken);
    }
}
