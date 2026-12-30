using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class GetScoreWorthsHandler(IMediator mediator, IChartRepository charts, IScoreReader scores)
    : IRequestHandler<GetScoreWorthsQuery, ScoreWorths>
{
    private const int PoolSize = 50;

    public async Task<ScoreWorths> Handle(GetScoreWorthsQuery request, CancellationToken cancellationToken)
    {
        var (userId, chartId, mix, asked) = request;
        if (!mix.HasPumbility()) return ScoreWorths.None;

        var onMix = (await charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        if (!onMix.TryGetValue(chartId, out var chart)) return ScoreWorths.None;

        var mine = (await scores.GetBestScores(mix, userId, cancellationToken)).ToDictionary(best => best.ChartId);
        var held = mine.GetValueOrDefault(chartId);
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var ranked = (await mediator.Send(new GetTop50ForPlayerQuery(userId, null, PoolSize + 1, mix), cancellationToken))
            .Select(best => (best.ChartId, Value: scoring.GetScore(onMix[best.ChartId], best.Score!.Value,
                best.Plate ?? PhoenixPlate.RoughGame, best.IsBroken)))
            .ToArray();

        var standsAt = Array.FindIndex(ranked, best => best.ChartId == chartId);
        var others = ranked.Where(best => best.ChartId != chartId).ToArray();
        var before = standsAt < 0 ? others.Length : standsAt;
        var bar = others.Length >= PoolSize ? others[PoolSize - 1].Value : 0;
        var now = held is { Score: { } best, IsBroken: false } ? PriceOf(best) : 0;

        var folder = mine.Values
            .Where(each => each is { Score: not null, IsBroken: false } && each.ChartId != chartId
                           && onMix.TryGetValue(each.ChartId, out var other)
                           && other.Type == chart.Type && other.Level == chart.Level)
            .Select(each => each.Score!.Value);

        return new ScoreWorths(asked.Distinct().ToDictionary(score => score, WorthOf), MiddleScore.Among(folder));

        double PriceOf(PhoenixScore score)
        {
            return ProjectedBest.Value(scoring, chart, score, ProjectedBest.PeerPlate(score, held), held);
        }

        ScoreWorth WorthOf(PhoenixScore score)
        {
            var value = PriceOf(score);
            var place = 1 + others.Where((other, at) => other.Value > value || (other.Value == value && at < before)).Count();
            return new ScoreWorth(value, Math.Max(value, bar) - Math.Max(now, bar),
                value > 0 && place <= PoolSize ? place : null);
        }
    }
}
