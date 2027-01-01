namespace ScoreTracker.Catalog.Domain.Patches;

internal interface IPatchRepository
{
    Task<IReadOnlyList<KeptPatch>> GetAll(CancellationToken cancellationToken);

    Task<(int NamesWithoutAChart, IReadOnlyList<(string Version, KeptSong Song)> Left)> GetUpkeep(string aliases, CancellationToken cancellationToken);

    Task Keep(KeptPatch patch, CancellationToken cancellationToken);

    Task Keep(string version, KeptSong song, CancellationToken cancellationToken);

    Task<bool> MayAsk(string version, DateTimeOffset now, CancellationToken cancellationToken);
}
