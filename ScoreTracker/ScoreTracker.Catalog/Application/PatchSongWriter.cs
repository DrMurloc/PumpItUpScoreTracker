using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Application;

internal sealed class PatchSongWriter(ICatalogSongRepository songs, IChartRepository charts, IMediator mediator)
{
    private const MixEnum Mix = MixEnum.Phoenix2;
    private const string TheOfficialChannel = "PUMP IT UP Official";
    private const int LongestChannel = 30;

    public async Task<PatchSongRecord> Write(string version, DateOnly? day, PatchSongRecord song, CancellationToken cancellationToken)
    {
        if (!song.IsReady) throw new InvalidOperationException("It isn’t ready.");
        if (song.IsOfRiseMix)
        {
            await songs.AddGhosts(Mix, song.Charts.Select(chart => (chart.Joins!.Value, chart.Chart.Level)).ToArray(), cancellationToken);
            return song;
        }

        var known = (await charts.GetCatalog(cancellationToken)).VersionsOf(Mix).FirstOrDefault(each => PatchNumber.Of(each.Version) == PatchNumber.Of(version))?.Version;
        var added = await mediator.Send(new AddSongCommand(Mix, known ?? version, day, ToAdd(song)), cancellationToken);
        return song with { KeepsPiuGamesJacket = added is { HasItsJacketHere: false } };
    }

    private static SongToAdd ToAdd(PatchSongRecord song)
    {
        return new SongToAdd(song.Name, Known(song.KoreanName, "Korean name"), Known(song.Artist, "artist"), Known(song.Type, "type"), Known(song.Bpm, "BPM"), Known(song.Length, "length"), song.Jacket ?? throw Without("jacket"),
            song.Charts.Where(chart => !chart.IsThere).Select(ToAdd).ToArray()) { Channel = song.Channel, Joins = song.SongId, IsPartlyIn = song.Standing == PatchStanding.IsPartlyIn };
    }

    private static ChartToAdd ToAdd(PatchChartRecord chart)
    {
        return new ChartToAdd(chart.Chart.Type, chart.Chart.Level)
        {
            StepArtist = chart.StepArtist, Joins = chart.Joins, Video = chart.VideoId is { } id ? new VideoToAdd(new Uri($"https://www.youtube.com/embed/{id}"), (chart.VideoChannel ?? TheOfficialChannel) is var channel && channel.Length > LongestChannel ? channel[..LongestChannel] : channel) : null
        };
    }

    private static Name Known(string? value, string what) => value ?? throw Without(what);

    private static T Known<T>(T? value, string what) where T : struct => value ?? throw Without(what);

    private static InvalidOperationException Without(string what) => new($"Nothing says its {what}.");
}
