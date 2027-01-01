using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Infrastructure;

internal static class VideoRegistration
{
    private static readonly Guid[] LevelsComeFrom = [MixIds.Phoenix2, MixIds.Phoenix, MixIds.XX];

    public static async Task Register(ChartAttemptDbContext database, Guid songId, IReadOnlyCollection<ChartVideoEntity> set, CancellationToken cancellationToken)
    {
        var addresses = set.Select(video => video.VideoUrl).Distinct().ToArray();
        var held = (await (from video in database.Set<ChartVideoEntity>()
            join chart in database.Chart on video.ChartId equals chart.Id
            where addresses.Contains(video.VideoUrl)
            select new { Video = video, chart.SongId, chart.Type, chart.Level }).ToArrayAsync(cancellationToken)).ToLookup(row => row.Video.VideoUrl, StringComparer.Ordinal);
        foreach (var video in set) video.Side = null;

        var pairs = held.Select(rows => (All: rows.Count(), OfTheSong: rows.Where(row => row.SongId == songId).ToArray())).Where(rows => rows.OfTheSong.Length == 2).ToArray();
        var charts = pairs.SelectMany(pair => pair.OfTheSong).Select(row => row.Video.ChartId).ToArray();
        var levels = charts.Length == 0 ? [] : await database.ChartMix.Where(row => charts.Contains(row.ChartId) && LevelsComeFrom.Contains(row.MixId)).Select(row => new { row.ChartId, row.MixId, row.Level }).ToArrayAsync(cancellationToken);
        foreach (var (all, pair) in pairs)
        {
            var onOneMix = LevelsComeFrom.Select(mix => levels.Where(level => level.MixId == mix && pair.Any(row => row.Video.ChartId == level.ChartId)).DistinctBy(level => level.ChartId).ToDictionary(level => level.ChartId, level => level.Level)).FirstOrDefault(mix => mix.Count == 2);
            var sides = VideoSideAssigner.DecideSides(pair.Select(row => new VideoChart(row.Video.ChartId, Enum.Parse<ChartType>(row.Type), onOneMix?[row.Video.ChartId] ?? row.Level)).ToArray(), all);
            foreach (var row in pair.Where(row => sides.ContainsKey(row.Video.ChartId))) row.Video.Side = sides[row.Video.ChartId].ToString();
        }

        await database.SaveChangesAsync(cancellationToken);
    }
}
