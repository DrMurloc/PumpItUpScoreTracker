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
            return (await mediator.Send(new GetXXBestChartAttemptsQuery(id, mix))).Where(best => best.BestAttempt != null)
                .OrderByDescending(best => best.BestAttempt!.Score == null ? -1 : (int)best.BestAttempt.Score.Value)
                .ThenByDescending(best => best.BestAttempt!.LetterGrade).Take(Most)
                .Select(best => new ChartItem(best.Chart, mix)
                {
                    Score = new ScoreEntry(best.BestAttempt!.LetterGrade, best.BestAttempt.Score, best.BestAttempt.IsBroken), ScoreOf = player.Player
                }).ToArray();

        ChartType? type = kind switch
        {
            BoardKind.Singles => ChartType.Single,
            BoardKind.Doubles => ChartType.Double,
            _ => null
        };
        var top = (await mediator.Send(new GetTop50ForPlayerQuery(id, type, Mix: mix))).ToArray();
        var charts = top.Length == 0
            ? new Dictionary<Guid, Chart>()
            : (await mediator.Send(new GetChartsQuery(mix, ChartIds: top.Select(best => best.ChartId).ToArray()))).ToDictionary(chart => chart.Id);
        var worth = ScoringConfiguration.PumbilityScoring(mix, true);
        return top.Where(best => best.Score != null && charts.ContainsKey(best.ChartId)).Select(best => new ChartItem(charts[best.ChartId], mix)
        {
            Score = new ScoreEntry(best.Score!.Value, best.Plate), ScoreOf = player.Player,
            Value = worth.GetScore(charts[best.ChartId], best.Score.Value, best.Plate ?? PhoenixPlate.ExtremeGame, false).ToString("N0")
        }).ToArray();
    }
}
