using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

internal static class MadeUpMixPages
{
    private static readonly SongWithCharts[] Songs = Enumerable.Range(1, 30).Select(at => A($"Song {at}", ChartType.Single, 9)).Select(chart => new SongWithCharts(chart.Song, [chart])).ToArray();

    public static MixPage Answer(GetMixPageQuery asked)
    {
        var (from, shown) = (asked.ComparedWith ?? MixEnum.Phoenix, asked.Show ?? MixChange.Uprated);
        return new MixPage(asked.Mix, new DateOnly(2026, 7, 9))
        {
            Songs = Songs.Length, Charts = Songs.Length, NewSongs = 30, Others = [MixEnum.Phoenix, MixEnum.XX],
            Levels = new Dictionary<(ChartType, int), int> { [(ChartType.Single, 9)] = 30 }, EverySong = [new SongsOfALetter("S", Songs)],
            Changed = new WhatChanged(from, asked.Mix, new Dictionary<MixChange, int> { [MixChange.Uprated] = 45, [MixChange.NewSongs] = 30, [MixChange.Left] = 0 })
            {
                AreOnOneScale = true, Shown = shown, Songs = shown == MixChange.NewSongs ? Songs : [],
                Charts = shown == MixChange.Uprated ? [.. Moved(40, 20, from == MixEnum.XX ? "Since XX" : "Uprated"), .. Moved(5, 12, "Lower")] : []
            }
        };
    }

    private static IEnumerable<ChangedChart> Moved(int many, int level, string name)
    {
        return Enumerable.Range(1, many).Select(at => A($"{name} {at}", ChartType.Double, level)).Select(chart => new ChangedChart(chart, chart with { Mix = MixEnum.Phoenix, Level = level - 1 }));
    }

    private static Chart A(string song, ChartType type, int level)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix, new Song(song, SongType.Arcade, new Uri("https://piuimages.arroweclip.se/songs/made-up.png"), TimeSpan.FromMinutes(2), "BanYa", null), type, level, MixEnum.Phoenix2, "EXC", 500);
    }
}
