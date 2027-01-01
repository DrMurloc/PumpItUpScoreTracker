namespace ScoreTracker.Catalog.Domain.Patches;

internal interface IOfficialChannelClient
{
    bool HasKey { get; }

    Task<IReadOnlyList<ChannelVideo>> GetVideos(DateTimeOffset since, CancellationToken cancellationToken);

    Task<ChannelVideo?> GetVideo(string id, CancellationToken cancellationToken);
}
