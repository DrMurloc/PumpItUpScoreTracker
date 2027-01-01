using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.CommunityMap;

public static class TopCharts
{
    private const int Most = 50;

    public static async Task<IReadOnlyList<ChartItem>> ReadAsync(RankedPlayer player, BoardKind kind, IMediator mediator)
    {
        var (mix, id) = (player.Mix, player.Here.User.Id);
        if (kind == BoardKind.NetScore)
        {
            var bests = (await mediator.Send(new GetXXBestChartAttemptsQuery(id, mix))).Where(best => best.BestAttempt != null)
                .OrderByDescending(best => best.BestAttempt!.Score == null ? -1 : (int)best.BestAttempt.Score.Value)
                .ThenByDescending(best => best.BestAttempt!.LetterGrade).Take(Most).ToArray();
            var onTheMix = await ChartsOf(bests.Select(best => best.Chart.Id).ToArray());
            return bests.Select(best => new ChartItem(onTheMix.GetValueOrDefault(best.Chart.Id, best.Chart), mix)
            {
                Score = new ScoreEntry(best.BestAttempt!.LetterGrade, best.BestAttempt.Score, best.BestAttempt.IsBroken), ScoreOf = player.Player
            }).ToArray();
        }

        ChartType? type = kind switch
        {
            BoardKind.Singles => ChartType.Single,
            BoardKind.Doubles => ChartType.Double,
            _ => null
        };
        var top = (await mediator.Send(new GetTop50ForPlayerQuery(id, type, Mix: mix))).ToArray();
        var charts = await ChartsOf(top.Select(best => best.ChartId).ToArray());
        var worth = ScoringConfiguration.PumbilityScoring(mix, true);
        return top.Where(best => best.Score != null && charts.ContainsKey(best.ChartId)).Select(best => new ChartItem(charts[best.ChartId], mix)
        {
            Score = new ScoreEntry(best.Score!.Value, best.Plate), ScoreOf = player.Player,
            Value = worth.GetScore(charts[best.ChartId], best.Score.Value, best.Plate ?? PhoenixPlate.ExtremeGame, false).ToString("N0")
        }).ToArray();

        async Task<Dictionary<Guid, Chart>> ChartsOf(Guid[] ids)
        {
            return ids.Length == 0 ? [] : (await mediator.Send(new GetChartsQuery(mix, ChartIds: ids))).ToDictionary(chart => chart.Id);
        }
    }
}
