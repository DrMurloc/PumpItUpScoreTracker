using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Domain.Patches;

internal sealed class PatchPlanner(UpdateNotice notice, UpdateVideos videos, UpdateBoards boards, SongCatalog catalog)
{
    private const int HasABoard = 20;

    private static readonly MixEnum[] OfRise = [MixEnum.Rise, MixEnum.RiseArcade];

    public PatchPlanRecord Plan(string version)
    {
        return new PatchPlanRecord(version, notice.Day, notice.Songs.Select(PlanOf).ToArray(),
        [
            .. notice.SongsPromised == 0 || notice.SongsPromised == notice.Songs.Count ? Array.Empty<PatchDisagreement>() : [new SongsMissing(notice.SongsPromised, notice.Songs.Count)],
            .. notice.Unread.Select(line => new NoticeUnread(line)),
            .. videos.OfNoSong.GroupBy(video => video.Song.Trim()).Select(song => new VideosOfNoSong(song.Key, song.Select(video => video.Brief).ToArray(), InOrder(song.SelectMany(video => video.Charts).Distinct())))
        ]);
    }

    private PatchSongRecord PlanOf(NoticeSong song)
    {
        var (board, charts, filmed) = (boards.OnlyOne(song), videos.ChartsOf(song), videos.ChartVideosOf(song));
        var (name, korean, background) = (board?.Song ?? song.Name, boards.KoreanNameOf(board), videos.BackgroundsOf(song));
        var artist = filmed.Concat(background).Select(video => video.Artist).OfType<string>().GroupBy(written => written).MaxBy(same => same.Count())?.Key ?? song.Artist;
        var (bpm, speeds) = SpeedOf(song, [.. filmed, .. background]);
        var (standing, known, pairs, inTheCatalog) = LookFor(song, name, korean, [artist, song.Artist], charts);
        var planned = charts.Select(chart => (Chart: chart, Videos: videos.Of(song, chart))).Select(each => (each.Chart, each.Videos, StepArtist: each.Videos.Count == 1 ? each.Videos[0].StepArtistOf(each.Chart) : null)).ToArray();
        var plan = new PatchSongRecord(name, standing, planned.Select(each => new PatchChartRecord(each.Chart, each.Videos.Count == 1 ? each.Videos[0].Id : null, each.StepArtist, pairs.TryGetValue(each.Chart, out var joins) ? joins : null)).ToArray(), [])
        {
            KoreanName = korean, Artist = artist, Category = song.Category, Channel = ChannelOf(song.Category), Bpm = bpm, Type = board == null ? null : TypeOf(name), Jacket = board?.Jacket, SongId = known,
            Length = background.Count > 0 ? background[0].Length : filmed.Count > 0 ? filmed.Min(video => video.Length) : null
        };
        if (standing == PatchStanding.IsIn) return plan;
        return plan with
        {
            Disagreements =
            [
                .. song.Unread.Select(written => new NoticeUnread(written)),
                .. planned.Where(each => each.Videos.Count != 1).Select(each => new NotOneVideo(each.Chart, each.Videos.Select(video => video.Brief).ToArray())),
                .. filmed.Where(video => video.Charts.Count == 0).Select(video => new VideoOfNoChart(video.Brief, null)),
                .. filmed.SelectMany(video => video.Charts.Except(charts).Select(chart => new VideoOfNoChart(video.Brief, chart))),
                .. OnTheBoards(song, charts), .. speeds, .. Missing(plan, planned.Where(each => each.Videos.Count == 1 && each.StepArtist == null).Select(each => each.Chart).ToArray(), board != null), .. inTheCatalog
            ]
        };
    }

    private IEnumerable<PatchDisagreement> OnTheBoards(NoticeSong song, IReadOnlyList<UpdateChart> charts)
    {
        if (boards.OnlyOne(song) == null) return [new NotOneBoardSong(boards.NamesOf(song))];
        var (there, here) = (InOrder(boards.Of(song).Select(board => board.Chart).Where(HasOne)), InOrder(charts.Where(HasOne)));
        return there.SequenceEqual(here) ? [] : [new OtherChartsOnTheBoards(there.Except(here).ToArray(), here.Except(there).ToArray())];

        static bool HasOne(UpdateChart chart) => chart.Type != ChartType.CoOp && chart.Level >= HasABoard;
    }

    private static (Bpm?, IReadOnlyList<PatchDisagreement>) SpeedOf(NoticeSong song, IReadOnlyList<ChannelVideo> itsVideos)
    {
        var inVideos = itsVideos.Select(video => ChannelVideo.BpmIn(video.BpmAsWritten)).OfType<Bpm>().GroupBy(bpm => bpm).OrderByDescending(same => same.Count()).ToArray();
        var inNotice = ChannelVideo.BpmIn(song.Bpm);
        var (bpm, says) = (inNotice ?? inVideos.FirstOrDefault()?.Key, inVideos.Select(same => (same.Key.ToString(), same.Count())).ToArray());
        return (bpm, song.Bpm != null && inNotice == null ? [new NoticeUnread($"BPM : {song.Bpm}")] : inVideos.Any(same => same.Key != bpm) ? [new TwoSpeeds(inNotice?.ToString(), says)] : []);
    }

    private static IEnumerable<PatchDisagreement> Missing(PatchSongRecord plan, IReadOnlyList<UpdateChart> withoutStepArtist, bool isOnTheBoards)
    {
        if (isOnTheBoards && plan.KoreanName == null) yield return new NothingSays(PatchDetail.KoreanName, []);
        if (isOnTheBoards && plan.Jacket == null) yield return new NothingSays(PatchDetail.Jacket, []);
        if (plan.Artist == null) yield return new NothingSays(PatchDetail.Artist, []);
        if (plan.Bpm == null) yield return new NothingSays(PatchDetail.Bpm, []);
        if (plan.Length == null) yield return new NothingSays(PatchDetail.Length, []);
        if (plan.Charts.Count == 0) yield return new NothingSays(PatchDetail.Charts, []);
        if (withoutStepArtist.Count > 0) yield return new NothingSays(PatchDetail.StepArtist, withoutStepArtist);
    }

    private (PatchStanding, Guid?, IReadOnlyDictionary<UpdateChart, Guid>, IReadOnlyList<PatchDisagreement>) LookFor(NoticeSong song, string name, string? korean, IReadOnlyList<string?> artists, IReadOnlyList<UpdateChart> charts)
    {
        var (key, none, said) = (SongKey.Of(name), new Dictionary<UpdateChart, Guid>(), new List<PatchDisagreement>());
        var inTheCatalog = korean == null ? [] : catalog.KoreanNames.Where(each => SongKey.Of(each.Korean) == SongKey.Of(korean) && SongKey.Of(each.Song) != key).Select(each => each.Song).ToArray();
        var inTheUpdate = korean == null ? [] : notice.Songs.Where(other => other != song && boards.KoreanNameOf(boards.OnlyOne(other)) == korean).Select(other => other.Name).ToArray();
        if (inTheCatalog.Length + inTheUpdate.Length > 0) said.Add(new KoreanNameTaken(korean!, [.. inTheCatalog, .. inTheUpdate]));

        var by = artists.OfType<string>().Select(ArtistKey).ToHashSet();
        var same = catalog.Songs.Where(each => SongKey.Of(each.Name) == key).ToArray();
        if (same.Length > 1) return Doubtful(new SeveralInTheCatalog(same.Select(each => each.Name).ToArray()));
        if (same is not [var known])
        {
            if (inTheCatalog.Length > 0) return Doubtful();
            var alike = catalog.Songs.Where(each => each.Artist != null && by.Contains(ArtistKey(each.Artist)) && SongKey.IsAlike(SongKey.Of(each.Name), key)).Select(each => each.Name).ToArray();
            return alike.Length > 0 ? Doubtful(new SomethingLikeIt(alike)) : (PatchStanding.New, null, none, said);
        }

        var there = known.On(MixEnum.Phoenix2).Select(chart => chart.Chart).ToArray();
        if (there.Length > 0)
            return charts.Except(there).Any() ? Doubtful(new OtherChartsOnPhoenix2(InOrder(there.Except(charts)), InOrder(charts.Except(there)))) : (PatchStanding.IsIn, known.Id, none, []);
        var others = known.Charts.Select(chart => chart.Mix).Distinct().Where(mix => mix != MixEnum.Phoenix2 && !OfRise.Contains(mix)).ToArray();
        var singles = known.On(MixEnum.Rise).Where(chart => chart.Chart.Type == ChartType.Single).ToLookup(chart => chart.Chart.Level, chart => chart.Id);
        if (others.Length > 0 || known.On(MixEnum.Rise).Count == 0) return Doubtful(new OnOtherMixes(others));
        if (known.Artist is { } onRise && !by.Contains(ArtistKey(onRise))) return Doubtful(new SameNameByAnother(known.Name, onRise));

        var pairs = RisePairs.Of(charts.Where(chart => chart.Type == ChartType.Single).Select(chart => chart.Level), singles.Select(level => level.Key));
        said.AddRange(pairs.Open.Select(open => new PairLeftOpen(new UpdateChart(ChartType.Single, open.Arcade), open.Rise)));
        if (pairs.Left.Count > 0) said.Add(new RiseSinglesLeft(pairs.Left));
        return (PatchStanding.Joins, known.Id, pairs.RiseOf.ToDictionary(pair => new UpdateChart(ChartType.Single, pair.Key), pair => singles[pair.Value].First()), said);

        (PatchStanding, Guid?, IReadOnlyDictionary<UpdateChart, Guid>, IReadOnlyList<PatchDisagreement>) Doubtful(PatchDisagreement? why = null)
        {
            if (why != null) said.Add(why);
            return (PatchStanding.Doubtful, null, none, said);
        }
    }

    private static UpdateChart[] InOrder(IEnumerable<UpdateChart> charts) => charts.OrderBy(chart => chart.Type).ThenBy(chart => chart.Level).ToArray();

    private static string ArtistKey(string artist) => SongKey.WithoutKorean(artist) is { Length: > 0 } key ? key : SongKey.Of(artist);

    private static Channel? ChannelOf(string? category)
    {
        return category == null ? null : Enum.GetValues<Channel>().Cast<Channel?>().FirstOrDefault(channel => SongKey.Of(category) == SongKey.Of(channel!.Value.GetName()) || SongKey.Of(category) == SongKey.Of(channel.Value.ToString()));
    }

    private static SongType TypeOf(string name)
    {
        return Has("SHORT CUT") ? SongType.ShortCut : Has("FULL SONG") ? SongType.FullSong : Has("Remix") ? SongType.Remix : SongType.Arcade;

        bool Has(string words) => name.Contains(words, StringComparison.OrdinalIgnoreCase);
    }
}
