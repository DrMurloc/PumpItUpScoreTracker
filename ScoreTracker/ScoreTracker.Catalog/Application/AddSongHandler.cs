using MediatR;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class AddSongHandler(ICatalogSongRepository songs, IFileUploadClient files) : IRequestHandler<AddSongCommand, SongAdded?>
{
    private const string OurImages = "piuimages.arroweclip.se";
    private const int LongestExtension = 5;

    public async Task<SongAdded?> Handle(AddSongCommand request, CancellationToken cancellationToken)
    {
        var song = request.Song;
        var jacket = song.Joins != null || song.Jacket.Host.Equals(OurImages, StringComparison.OrdinalIgnoreCase) ? song.Jacket : await CopyOf(song, cancellationToken);
        var id = await songs.Add(request.Mix, request.Version, request.Day, song with { Jacket = jacket ?? song.Jacket }, cancellationToken);
        return id is { } added ? new SongAdded(added, jacket != null) : null;
    }

    private async Task<Uri?> CopyOf(SongToAdd song, CancellationToken cancellationToken)
    {
        try
        {
            return await files.CopyFromSource(song.Jacket, await PathFor(song, cancellationToken), cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<string> PathFor(SongToAdd song, CancellationToken cancellationToken)
    {
        var (file, extension) = (Path.GetFileNameWithoutExtension(song.Jacket.AbsolutePath), Path.GetExtension(song.Jacket.AbsolutePath));
        if (extension.Length is 0 or > LongestExtension) extension = ".png";
        var name = new[] { string.Concat(song.Name.ToString().Where(char.IsAsciiLetterOrDigit)), file, "song" }.First(each => each.Length > 0);
        var path = $"songs/{name}{extension}";
        return await files.DoesFileExist(path, out _, cancellationToken) ? $"songs/{name}-p2{extension}" : path;
    }
}
