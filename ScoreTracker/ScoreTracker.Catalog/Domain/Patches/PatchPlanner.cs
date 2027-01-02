using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed class PatchPlanner(UpdateNotice notice, UpdateVideos videos, UpdateBoards boards, SongCatalog catalog)
{
    private const int HasABoard = 20;

    public PatchPlanRecord Plan(string version, KeptPatch? before = null)
    {
        var songs = notice.Songs.Select(PlanOf).Concat(notice.RiseMix.Select(song => new PatchSongRecord(song.Name, PatchStanding.OfRiseMix, [], []) { HalfDoubles = song.Charts.Select(chart => chart.Level).ToArray() })).ToArray();
        var plan = PlaceInTheCatalog.For(new PatchPlanRecord(version, notice.Day, songs.Select(song => before?.Find(song) is { } kept ? song.AsSettledBefore(kept.IsIn ? kept.Song.Settled : kept.Song.Settled.Where(each => !each.WasTyped()).ToArray()) : song).ToArray(),
        [
            .. notice.SongsPromised == 0 || notice.SongsPromised == notice.Songs.Count ? Array.Empty<PatchDisagreement>() : [new SongsMissing(notice.SongsPromised, notice.Songs.Count)],
            .. notice.Unread.Select(line => new NoticeUnread(line)),
            .. videos.OfNoSong.GroupBy(video => video.Song.Trim()).Select(song => new VideosOfNoSong(song.Key, song.Select(video => video.Brief).ToArray(), InOrder(song.SelectMany(video => video.Charts).Distinct())))
        ]), catalog);
        return before == null ? plan : plan with { Songs = plan.Songs.Select(song => before.Find(song) is { } kept ? Since(kept, song) : song).ToArray() };
    }

    private static PatchSongRecord Since(KeptSong kept, PatchSongRecord song)
    {
        if (song.Standing == PatchStanding.IsIn) return kept.IsIn ? kept.Song with { Standing = PatchStanding.IsIn, Disagreements = song.Disagreements } : song;
        return kept.IsIn ? song : song.ComparedWith(kept.Song);
    }

    private PatchSongRecord PlanOf(NoticeSong song)
    {
        var (board, charts, filmed) = (boards.OnlyOne(song), videos.ChartsOf(song), videos.ChartVideosOf(song));
        var (name, background) = (board?.Song ?? song.Name, videos.BackgroundsOf(song));
        var artist = filmed.Concat(background).Select(video => video.Artist).OfType<string>().GroupBy(written => written).MaxBy(same => same.Count())?.Key ?? song.Artist;
        var (bpm, speeds) = SpeedOf(song, [.. filmed, .. background]);
        var planned = charts.Select(chart => (Chart: chart, Videos: videos.Of(song, chart))).Select(each => (each.Chart, each.Videos, StepArtist: each.Videos.Count == 1 ? each.Videos[0].StepArtistOf(each.Chart) : null)).ToArray();
        var plan = new PatchSongRecord(name, PatchStanding.New, planned.Select(each => new PatchChartRecord(each.Chart, each.Videos.Count == 1 ? each.Videos[0].Id : null, each.StepArtist, null)).ToArray(), [])
        {
            KoreanName = boards.KoreanNameOf(board), Artist = artist, ArtistInTheNotice = song.Artist, Category = song.Category, Channel = ChannelOf(song.Category), Bpm = bpm, Type = board == null ? null : TypeOf(name), Jacket = board?.Jacket,
            Length = background.Count > 0 ? background[0].Length : filmed.Count > 0 ? filmed.Min(video => video.Length) : null
        };
        return plan with
        {
            Disagreements =
            [
                .. song.Charts.Count + song.Unread.Count > 0 || charts.Count == 0 ? Array.Empty<PatchDisagreement>() : [new ChartsFromVideosAlone()],
                .. song.Unread.Select(written => new NoticeUnread(written)),
                .. planned.Where(each => each.Videos.Count != 1).Select(each => new NotOneVideo(each.Chart, each.Videos.Select(video => video.BriefFor(each.Chart)).ToArray())),
                .. filmed.Where(video => video.Charts.Count == 0).Select(video => new VideoOfNoChart(video.Brief, null)),
                .. filmed.SelectMany(video => video.Charts.Except(charts).Select(chart => new VideoOfNoChart(video.BriefFor(chart), chart))),
                .. OnTheBoards(song, charts), .. speeds, .. Missing(plan, planned.Where(each => each.Videos.Count == 1 && each.StepArtist == null).Select(each => each.Chart).ToArray(), board != null, OnItsBoards(song))
            ]
        };
    }

    private IEnumerable<PatchDisagreement> OnTheBoards(NoticeSong song, IReadOnlyList<UpdateChart> charts)
    {
        if (boards.OnlyOne(song) == null) return [new NotOneBoardSong(boards.NamesOf(song))];
        var (there, here) = (OnItsBoards(song), InOrder(charts.Where(HasOne).Distinct()));
        return charts.Count == 0 || there.SequenceEqual(here) ? [] : [new OtherChartsOnTheBoards(there.Except(here).ToArray(), here.Except(there).ToArray())];
    }

    private UpdateChart[] OnItsBoards(NoticeSong song) => InOrder(boards.Of(song).Select(board => board.Chart).Where(HasOne).Distinct());

    private static bool HasOne(UpdateChart chart) => chart.Type != ChartType.CoOp && chart.Level >= HasABoard;

    private static (Bpm?, IReadOnlyList<PatchDisagreement>) SpeedOf(NoticeSong song, IReadOnlyList<ChannelVideo> itsVideos)
    {
        var inVideos = itsVideos.Select(video => ChannelVideo.BpmIn(video.BpmAsWritten)).OfType<Bpm>().GroupBy(bpm => bpm).OrderByDescending(same => same.Count()).ToArray();
        var inNotice = ChannelVideo.BpmIn(song.Bpm);
        var (bpm, says) = (inNotice ?? inVideos.FirstOrDefault()?.Key, inVideos.Select(same => (same.Key.ToString(), same.Count())).ToArray());
        return (bpm, song.Bpm != null && inNotice == null && says.Length > 0 ? [new TwoSpeeds(song.Bpm, says)] : inVideos.Any(same => same.Key != bpm) ? [new TwoSpeeds(inNotice?.ToString(), says)] : []);
    }

    private static IEnumerable<PatchDisagreement> Missing(PatchSongRecord plan, IReadOnlyList<UpdateChart> withoutStepArtist, bool isOnTheBoards, IReadOnlyList<UpdateChart> onItsBoards)
    {
        if (isOnTheBoards && plan.KoreanName == null) yield return new NothingSays(PatchDetail.KoreanName, []);
        if (isOnTheBoards && plan.Jacket == null) yield return new NothingSays(PatchDetail.Jacket, []);
        if (plan.Artist == null) yield return new NothingSays(PatchDetail.Artist, []);
        if (plan.Bpm == null) yield return new NothingSays(PatchDetail.Bpm, []);
        if (plan.Length == null) yield return new NothingSays(PatchDetail.Length, []);
        if (plan.Charts.Count == 0) yield return new NothingSays(PatchDetail.Charts, onItsBoards);
        if (withoutStepArtist.Count > 0) yield return new NothingSays(PatchDetail.StepArtist, withoutStepArtist);
    }

    private static UpdateChart[] InOrder(IEnumerable<UpdateChart> charts) => charts.OrderBy(chart => chart.Type).ThenBy(chart => chart.Level).ToArray();

    private static Channel? ChannelOf(string? category)
    {
        return category == null ? null : Enum.GetValues<Channel>().Cast<Channel?>().FirstOrDefault(channel => SongKey.Of(category) == SongKey.Of(channel!.Value.GetName()) || SongKey.Of(category) == SongKey.Of(channel.Value.ToString()));
    }

    public static SongType TypeOf(string name)
    {
        return Has("SHORT CUT") ? SongType.ShortCut : Has("FULL SONG") ? SongType.FullSong : Has("Remix") ? SongType.Remix : SongType.Arcade;

        bool Has(string words) => name.Contains(words, StringComparison.OrdinalIgnoreCase);
    }
}
