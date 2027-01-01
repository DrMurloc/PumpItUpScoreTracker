using MassTransit;
using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class PatchSaga(PatchDesk desk, IOfficialUpdateReader piuGame, IOfficialChannelClient youTube, ICatalogSongRepository songs, IChartRepository charts, IDateTimeOffsetAccessor clock, IMediator mediator)
    : IConsumer<GatherPatchCommand>, IRequestHandler<GetNewPatchQuery, NewPatchRecord>
{
    private const MixEnum Mix = MixEnum.Phoenix2;

    private static readonly TimeSpan Korea = TimeSpan.FromHours(9);

    public async Task<NewPatchRecord> Handle(GetNewPatchQuery request, CancellationToken cancellationToken)
    {
        var ((gathering, plan), lastIn) = (desk.Now, LastIn(await charts.GetCatalog(cancellationToken)));
        return new NewPatchRecord(lastIn, youTube.HasKey, gathering != null && IsPast(gathering) ? null : gathering, plan != null && IsIn(plan.Version) ? null : plan);

        bool IsIn(string version) => lastIn != null && PatchNumber.Of(version) <= PatchNumber.Of(lastIn.Version);

        bool IsPast(PatchGatheringRecord it) => it.IsOver && (it.Nothing is { } nothing ? nothing.Than != lastIn?.Version : it.Notice is { } notice && IsIn(notice.Version));
    }

    public async Task Consume(ConsumeContext<GatherPatchCommand> context)
    {
        if (!desk.TryBegin(clock.Now)) return;
        try
        {
            await mediator.Publish(new PatchGatheringChangedEvent(), context.CancellationToken);
            await Gather(context.CancellationToken);
        }
        catch (Exception e)
        {
            await Say(gathering => gathering with { StoppedBy = e.Message });
            throw;
        }
    }

    private async Task Gather(CancellationToken cancellationToken)
    {
        if (!youTube.HasKey) throw new InvalidOperationException("The site has no key for YouTube (YouTube:ApiKey).");
        using var withoutTheImport = piuGame.TryKeepTheImportOut() ?? throw new InvalidOperationException("The weekly import is reading PIUGAME’s boards. Look again once it has finished.");
        var inTheCatalog = await charts.GetCatalog(cancellationToken);
        var lastIn = LastIn(inTheCatalog) ?? throw new InvalidOperationException("The catalog has no version of Phoenix 2, so nothing says which update is new.");
        var lastDay = inTheCatalog.VersionsOf(Mix).Max(version => version.ReleaseDate) ?? throw new InvalidOperationException("The catalog has no day for any version of Phoenix 2, so nothing says which videos are new.");

        var (version, notice, withoutSongs) = await FindTheNext(lastIn.Version, cancellationToken);
        if (notice == null)
        {
            await Say(gathering => gathering with { Nothing = new NothingNewer(lastIn.Version, withoutSongs) });
            return;
        }

        await Say(gathering => gathering with
        {
            Step = PatchStep.Videos, Notice = new NoticeInNumbers(version!, notice.Songs.Count, notice.Songs.Count(song => song.Charts.Count > 0), notice.Songs.Sum(song => song.Charts.Count))
        });
        var catalog = await songs.GetAll(cancellationToken);
        var videos = new UpdateVideos(await youTube.GetVideos(new DateTimeOffset(lastDay.ToDateTime(TimeOnly.MinValue), Korea), cancellationToken), notice.Songs, catalog.NamesOn(Mix));

        await Say(gathering => gathering with { Step = PatchStep.Boards, Videos = new VideosInNumbers(videos.Count, videos.Charts, videos.WithOneVideo) });
        var boards = new UpdateBoards(await piuGame.GetBoards(Mix, cancellationToken), notice.Songs);
        boards = boards.With(await piuGame.GetKoreanNames(Mix, boards.ToReadInKorean, cancellationToken));
        var plan = new PatchPlanner(notice, videos, boards, catalog).Plan(version!);

        await Say(gathering => gathering with { Step = PatchStep.Catalog, Boards = new BoardsInNumbers(plan.Songs.Count(song => song.Jacket != null), plan.Songs.Count(song => song.KoreanName != null)) });
        await Say(gathering => gathering with { Step = PatchStep.Agreement, Catalog = new CatalogInNumbers(Are(PatchStanding.New), Are(PatchStanding.Joins), Are(PatchStanding.IsIn), Are(PatchStanding.Doubtful)) });
        await Say(gathering => gathering with { Disagreements = plan.Disagreements }, plan);

        int Are(PatchStanding standing) => plan.Songs.Count(song => song.Standing == standing);
    }

    private async Task<(string? Version, UpdateNotice? Notice, IReadOnlyList<string> WithoutSongs)> FindTheNext(string lastIn, CancellationToken cancellationToken)
    {
        var withoutSongs = new List<string>();
        foreach (var title in (await piuGame.GetNotices(Mix, cancellationToken)).Where(title => PatchNumber.Of(title.Version) > PatchNumber.Of(lastIn)).OrderBy(title => PatchNumber.Of(title.Version)))
        {
            var notice = await piuGame.GetNotice(Mix, title.Id, cancellationToken);
            if (notice.Songs.Count + notice.SongsPromised + notice.Unread.Count > 0) return (title.Version, notice with { Songs = notice.Songs.DistinctBy(song => SongKey.Of(song.Name)).ToArray() }, withoutSongs);
            withoutSongs.Add(title.Version);
        }

        return (null, null, withoutSongs);
    }

    private static PatchInBrief? LastIn(ChartCatalog catalog)
    {
        if (catalog.VersionsOf(Mix).Where(version => PatchNumber.Of(version.Version) != null).MaxBy(version => PatchNumber.Of(version.Version)) is not { } last) return null;
        var added = catalog.In(Mix).Values.Where(chart => chart is { IsGhost: false, AddedIn: { } version } && PatchNumber.Of(version.Version) == PatchNumber.Of(last.Version)).ToArray();
        return new PatchInBrief(last.Version.TrimStart('v'), last.ReleaseDate, added.Select(chart => chart.Song.Name).Distinct().Count(), added.Length);
    }

    private Task Say(Func<PatchGatheringRecord, PatchGatheringRecord> further, PatchPlanRecord? plan = null)
    {
        desk.Write(further, plan);
        return mediator.Publish(new PatchGatheringChangedEvent());
    }
}
