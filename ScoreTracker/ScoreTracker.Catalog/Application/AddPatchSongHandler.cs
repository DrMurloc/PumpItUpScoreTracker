using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class AddPatchSongHandler(PatchDesk desk, IOfficialChannelClient youTube, ICatalogSongRepository songs, IPatchRepository patches, PatchSongWriter writer, IChartRepository charts, IMediator mediator, ILogger<AddPatchSongHandler> logger) : IRequestHandler<AddPatchSongCommand, PatchSongAnswer>
{
    private const string ItChanged = "Something about it has changed since you opened this page. Look at it again before you add it.";

    public async Task<PatchSongAnswer> Handle(AddPatchSongCommand request, CancellationToken cancellationToken)
    {
        using var hold = desk.TryTake();
        if (hold == null) return StillWaits("An update is coming in right now. Press again once it’s done.");
        if ((await patches.GetAll(cancellationToken)).FirstOrDefault(patch => patch.Version == request.Version) is not { } patch || patch.Find(request.AsShown) is not { IsIn: false } kept) return StillWaits(ItChanged);
        if (!PatchJson.AreTheSame(kept.Song, request.AsShown with { IsAdded = false })) return StillWaits(ItChanged);

        var place = new PlaceInTheCatalog(await songs.GetAll(cancellationToken), patch.Version, patch.Songs.Where(song => !song.IsIn).Select(song => song.Song).ToArray());
        var now = place.Of(kept.Song);
        if (now.Standing == PatchStanding.IsIn) return await Keep(kept with { IsIn = true }, new PatchSongAnswer(true));
        if (!PatchJson.AreTheSame(now, kept.Song)) return await Keep(kept with { Song = now }, StillWaits(ItChanged));

        try
        {
            var (settled, wrong) = now.Answered(request.Answers, await VideosIn(now, request.Answers, cancellationToken));
            if (wrong.Count > 0) return new PatchSongAnswer(false) { Wrong = wrong };
            settled = place.Of(settled);
            wrong = PatchQuestions.Of(now).Where(question => settled.Disagreements.Any(about => PatchJson.AreTheSame(about, question.About))).Select(question => question.Key).ToArray();
            if (wrong.Count > 0) return new PatchSongAnswer(false) { Wrong = wrong };
            if (!settled.IsReady) return await Keep(kept with { Song = settled, IsIn = settled.Standing == PatchStanding.IsIn }, new PatchSongAnswer(settled.Standing == PatchStanding.IsIn));
            return await Keep(kept with { Song = await writer.Write(patch.Version, patch.Day, settled, cancellationToken), IsIn = true }, new PatchSongAnswer(true));
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(e, "{Song} of {Version} wasn't added", kept.Song.Name, patch.Version);
            return StillWaits(e.GetBaseException().Message);
        }

        async Task<PatchSongAnswer> Keep(KeptSong song, PatchSongAnswer answer)
        {
            if (answer.IsIn) charts.ClearCache();
            await patches.Keep(patch.Version, song, cancellationToken);
            await mediator.Publish(new PatchGatheringChangedEvent(), cancellationToken);
            return answer;
        }
    }

    private async Task<IReadOnlyDictionary<string, PatchVideoRecord>> VideosIn(PatchSongRecord song, IReadOnlyDictionary<string, string> answers, CancellationToken cancellationToken)
    {
        var videos = new Dictionary<string, PatchVideoRecord>();
        foreach (var question in PatchQuestions.Of(song).Where(question => question.Choices == null))
            if (question.About is NotOneVideo none && answers.GetValueOrDefault(question.Key)?.Trim() is { Length: > 0 } id && await youTube.GetVideo(id, cancellationToken) is { } video) videos[question.Key] = video.BriefFor(none.Chart);
        return videos;
    }

    private static PatchSongAnswer StillWaits(string why) => new(false) { Why = why };
}
