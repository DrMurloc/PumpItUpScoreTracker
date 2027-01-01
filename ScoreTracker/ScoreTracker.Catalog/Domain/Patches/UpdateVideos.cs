using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed class UpdateVideos
{
    private readonly ILookup<string, ChannelVideo> _charts;
    private readonly ILookup<string, ChannelVideo> _backgrounds;

    public UpdateVideos(IEnumerable<ChannelVideo> videos, IReadOnlyCollection<NoticeSong> songs, IEnumerable<string> onPhoenix2)
    {
        var (names, known) = (songs.Select(song => KeyOf(song.Name)).Where(key => key.Length > 0).Distinct().OrderByDescending(key => key.Length).ToArray(), onPhoenix2.Select(KeyOf).ToHashSet());
        var (charts, backgrounds, ofNoSong) = (new List<(string Song, ChannelVideo Video)>(), new List<(string Song, ChannelVideo Video)>(), new List<ChannelVideo>());
        foreach (var video in videos.Where(video => video.IsOfAChart || video.IsBackground))
        {
            var named = SongKey.NamedBy(video.Song);
            var isKnown = named.Overlaps(known);
            if ((names.FirstOrDefault(named.Contains) ?? (isKnown ? null : names.FirstOrDefault(name => SongKey.Holds(video.Song, name)))) is { } song) (video.IsBackground ? backgrounds : charts).Add((song, video));
            else if (!isKnown && video.IsOfAChart) ofNoSong.Add(video);
        }

        _charts = charts.ToLookup(each => each.Song, each => each.Video);
        _backgrounds = backgrounds.ToLookup(each => each.Song, each => each.Video);
        OfNoSong = ofNoSong;
        var onEach = songs.SelectMany(song => ChartsOf(song).Select(chart => Of(song, chart).Count)).ToArray();
        (Count, Charts, WithOneVideo) = (charts.Count, onEach.Length, onEach.Count(videosOfIt => videosOfIt == 1));
    }

    public int Count { get; }

    public int Charts { get; }

    public int WithOneVideo { get; }

    public IReadOnlyList<ChannelVideo> OfNoSong { get; }

    public IReadOnlyList<UpdateChart> ChartsOf(NoticeSong song)
    {
        return song.Charts.Count > 0 ? song.Charts : ChartVideosOf(song).SelectMany(video => video.Charts).Distinct().OrderBy(chart => chart.Type).ThenBy(chart => chart.Level).ToArray();
    }

    public IReadOnlyList<ChannelVideo> Of(NoticeSong song, UpdateChart chart) => ChartVideosOf(song).Where(video => video.Charts.Contains(chart)).ToArray();

    public IReadOnlyList<ChannelVideo> ChartVideosOf(NoticeSong song) => _charts[KeyOf(song.Name)].ToArray();

    public IReadOnlyList<ChannelVideo> BackgroundsOf(NoticeSong song) => _backgrounds[KeyOf(song.Name)].ToArray();

    private static string KeyOf(string name) => SongKey.WithoutKorean(name);
}
