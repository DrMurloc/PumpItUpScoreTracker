using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Application;

internal sealed class PatchSaga(PatchDesk desk, IOfficialUpdateReader piuGame, IOfficialChannelClient youTube, ICatalogSongRepository songs, IPatchRepository patches, PatchJudge judge, PatchSongWriter writer, IChartRepository charts, IDateTimeOffsetAccessor clock, IMediator mediator, ILogger<PatchSaga> logger)
    : IConsumer<LookForPatchCommand>, IConsumer<BringInPatchCommand>
{
    private const MixEnum Mix = MixEnum.Phoenix2;

    private static readonly TimeSpan Korea = TimeSpan.FromHours(9);

    public async Task Consume(ConsumeContext<LookForPatchCommand> context)
    {
        using var hold = desk.TryBegin(clock.Now);
        if (hold != null) await Saying(() => Look(context.CancellationToken));
    }

    public async Task Consume(ConsumeContext<BringInPatchCommand> context)
    {
        using var hold = desk.TryBegin(clock.Now, context.Message.Version);
        if (hold != null) await Saying(() => BringIn(context.Message.Version, context.CancellationToken));
    }

    private async Task Saying(Func<Task> work)
    {
        try
        {
            await Changed();
            await work();
        }
        catch (Exception e)
        {
            await Say(gathering => gathering with { StoppedBy = e.GetBaseException().Message });
            throw;
        }
    }

    private async Task Look(CancellationToken cancellationToken)
    {
        var catalog = await charts.GetCatalog(cancellationToken);
        var newest = (await patches.GetAll(cancellationToken)).Select(patch => patch.Version).Append(LastVersionIn(catalog).Version).MaxBy(PatchNumber.Of)!;
        var withoutSongs = new List<string>();
        foreach (var title in (await piuGame.GetNotices(Mix, cancellationToken)).Where(title => PatchNumber.Of(title.Version) > PatchNumber.Of(newest)).OrderBy(title => PatchNumber.Of(title.Version)))
        {
            var notice = await piuGame.GetNotice(Mix, title.Id, cancellationToken);
            if (notice.Songs.Count + notice.SongsPromised + notice.RiseMix.Count + notice.Unread.Count > 0)
            {
                desk.Find(new PatchFoundRecord(title.Version, notice.Day, Math.Max(notice.Songs.Count, notice.SongsPromised)));
                await Changed();
                return;
            }

            withoutSongs.Add(title.Version);
        }

        await Say(gathering => gathering with { Nothing = new NothingNewer(newest.TrimStart('v'), withoutSongs) });
    }

    private async Task BringIn(string version, CancellationToken cancellationToken)
    {
        if (!youTube.HasKey) throw new InvalidOperationException("The site has no key for YouTube (YouTube:ApiKey).");
        using var withoutTheImport = piuGame.TryKeepTheImportOut() ?? throw new InvalidOperationException("The weekly import is reading PIUGAME’s boards. Press again once it has finished.");
        var before = (await patches.GetAll(cancellationToken)).FirstOrDefault();
        var inTheCatalog = await charts.GetCatalog(cancellationToken);
        if (before?.Version != version && PatchNumber.Of(version) <= PatchNumber.Of(new[] { LastVersionIn(inTheCatalog).Version, before?.Version ?? "" }.MaxBy(PatchNumber.Of)!)) throw new InvalidOperationException($"{version} isn’t newer than what’s in.");

        var plan = await Gather(version, inTheCatalog, before?.Version == version ? before : null, cancellationToken);
        await patches.Keep(Kept(plan), cancellationToken);
        desk.IsGathered();
        plan = await Settle(plan, cancellationToken);
        await patches.Keep(Kept(plan), cancellationToken);
        await Add(plan, cancellationToken);
    }

    private async Task<PatchPlanRecord> Gather(string version, ChartCatalog inTheCatalog, KeptPatch? before, CancellationToken cancellationToken)
    {
        var earlier = inTheCatalog.VersionsOf(Mix).Where(each => PatchNumber.Of(each.Version) < PatchNumber.Of(version)).ToArray();
        var since = earlier.Max(each => each.ReleaseDate) ?? throw new InvalidOperationException("The catalog has no day for any earlier version of Phoenix 2, so nothing says which videos are new.");
        var title = (await piuGame.GetNotices(Mix, cancellationToken)).FirstOrDefault(each => PatchNumber.Of(each.Version) == PatchNumber.Of(version)) ?? throw new InvalidOperationException($"PIUGAME’s list has no notice of {version} any more.");
        var notice = await piuGame.GetNotice(Mix, title.Id, cancellationToken);
        notice = notice with { Songs = notice.Songs.DistinctBy(song => SongKey.Of(song.Name)).ToArray(), RiseMix = notice.RiseMix.DistinctBy(song => SongKey.Of(song.Name)).ToArray() };

        await Say(gathering => gathering with
        {
            Step = PatchStep.Videos, Notice = new NoticeInNumbers(version, notice.Songs.Count, notice.Songs.Count(song => song.Charts.Count > 0), notice.Songs.Sum(song => song.Charts.Count)) { RiseMix = notice.RiseMix.Count }
        });
        var catalog = await songs.GetAll(cancellationToken);
        var videos = new UpdateVideos(await youTube.GetVideos(new DateTimeOffset(since.ToDateTime(TimeOnly.MinValue), Korea), cancellationToken), notice.Songs, catalog.NamesOn(Mix));

        await Say(gathering => gathering with { Step = PatchStep.Boards, Videos = new VideosInNumbers(videos.Count, videos.Charts, videos.WithOneVideo) });
        var boards = new UpdateBoards(await piuGame.GetBoards(Mix, cancellationToken), notice.Songs);
        boards = boards.With(await piuGame.GetKoreanNames(Mix, boards.ToReadInKorean, cancellationToken));

        var plan = new PatchPlanner(notice, videos, boards, await songs.GetAll(cancellationToken)).Plan(version, before);
        await Say(gathering => gathering with { Step = PatchStep.Catalog, Boards = new BoardsInNumbers(notice.Songs.Count(song => boards.OnlyOne(song)?.Jacket != null), notice.Songs.Count(song => boards.KoreanNameOf(boards.OnlyOne(song)) != null)) });
        await Say(gathering => gathering with { Step = PatchStep.Agreement, Catalog = new CatalogInNumbers(Are(PatchStanding.New), Are(PatchStanding.Joins), Are(PatchStanding.IsIn), Are(PatchStanding.Doubtful)) { PartlyIn = Are(PatchStanding.IsPartlyIn) } });
        return plan;

        int Are(PatchStanding standing) => plan.Songs.Count(song => !song.IsOfRiseMix && song.Standing == standing);
    }

    private async Task<PatchPlanRecord> Settle(PatchPlanRecord plan, CancellationToken cancellationToken)
    {
        var chosen = await judge.Settle(plan, cancellationToken);
        plan = PlaceInTheCatalog.For(plan.With(chosen), await songs.GetAll(cancellationToken));
        await Say(gathering => gathering with { Step = PatchStep.Adding, Settled = new SettledInNumbers(plan.ToBringIn.Sum(song => song.Settled.Count), plan.Disagreements) });
        return plan;
    }

    private async Task Add(PatchPlanRecord plan, CancellationToken cancellationToken)
    {
        var (added, kept) = (new List<PatchSongRecord>(), Kept(plan));
        try
        {
            foreach (var song in kept.Songs.Where(song => song.State == KeptState.Ready))
            {
                var tried = song;
                try
                {
                    tried = song with { Song = await writer.Write(plan.Version, plan.Day, song.Song, cancellationToken), IsIn = true };
                    added.Add(song.Song);
                }
                catch (Exception e) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogError(e, "{Song} of {Version} wasn't added", song.Song.Name, plan.Version);
                    tried = song with { Song = song.Song with { Disagreements = [new NotWritten(e.GetBaseException().Message)] } };
                }

                await patches.Keep(plan.Version, tried, cancellationToken);
            }
        }
        finally
        {
            if (added.Count > 0) charts.ClearCache();
        }

        var waiting = plan.ToBringIn.Count() - added.Count;
        await Say(gathering => gathering with { Added = new AddedInNumbers(added.Count(song => !song.IsOfRiseMix), Missing(false), Missing(true), waiting) });

        int Missing(bool ofRiseMix) => added.Where(song => song.IsOfRiseMix == ofRiseMix).Sum(song => song.Charts.Count(chart => !chart.IsThere));
    }

    private static KeptPatch Kept(PatchPlanRecord plan) => new(plan.Version, plan.Day, plan.Loose, plan.Songs.Select((song, at) => new KeptSong(at + 1, song, song.Standing == PatchStanding.IsIn)).ToArray());

    private static VersionStamp LastVersionIn(ChartCatalog catalog) => NewPatchHandler.LastVersionIn(catalog) ?? throw new InvalidOperationException("The catalog has no version of Phoenix 2, so nothing says which update is new.");

    private Task Say(Func<PatchGatheringRecord, PatchGatheringRecord> further)
    {
        desk.Write(further);
        return Changed();
    }

    private Task Changed() => mediator.Publish(new PatchGatheringChangedEvent());
}
