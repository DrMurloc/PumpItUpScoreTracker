using MediatR;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.Account.Settings;

public sealed record RiseFolder(ChartTypeCategory Side, int Level, IReadOnlyList<Chart> Others, IReadOnlyList<Chart> RiseSongs, IReadOnlyDictionary<Guid, RecordedPhoenixScore> Scores)
{
    public const MixEnum Mix = MixEnum.Phoenix2;

    private const int OthersShown = 4;
    private const int LevelOfTheExample = 20;

    public bool IsExample => Scores.Count == 0;

    public int LeftOut => RiseSongs.Count(chart => RiseLink.LeavesOut(chart, Scores.ContainsKey(chart.Id)));

    public static async Task<RiseFolder?> NearestAsync(Guid player, IMediator mediator)
    {
        var chartsRead = mediator.Send(new GetChartsQuery(Mix));
        var scoresRead = mediator.Send(new GetPhoenixRecordsQuery(player, Mix));
        var stats = await mediator.Send(new GetPlayerStatsQuery(player, Mix));
        var scores = (await scoresRead).ToDictionary(score => score.ChartId);
        var (singles, doubles) = (stats.SinglesCompetitiveLevel, stats.DoublesCompetitiveLevel);
        var side = singles > doubles ? ChartTypeCategory.Single : ChartTypeCategory.Double;
        var level = Math.Max(singles, doubles) is var mine and > 1 ? mine : LevelOfTheExample;

        var folder = (await chartsRead).Where(chart => chart.Type == side.TypeOn(Mix))
            .ToLookup(chart => (int)chart.Level)
            .Where(folder => folder.Any(chart => chart.Song.Channel.NeedsRiseLink()))
            .OrderByDescending(folder => folder.Any(IsLeftOut))
            .ThenBy(folder => Math.Abs(folder.Key - level))
            .FirstOrDefault();
        if (folder == null) return null;

        var byName = folder.OrderBy(chart => chart.Song.Name.ToString()).ToLookup(chart => chart.Song.Channel.NeedsRiseLink());
        return new RiseFolder(side, folder.Key,
            byName[false].OrderByDescending(chart => scores.ContainsKey(chart.Id)).Take(OthersShown).ToArray(),
            folder.Any(IsLeftOut) ? byName[true].Where(IsLeftOut).ToArray() : byName[true].ToArray(),
            scores);

        bool IsLeftOut(Chart chart) => RiseLink.LeavesOut(chart, scores.ContainsKey(chart.Id));
    }
}
