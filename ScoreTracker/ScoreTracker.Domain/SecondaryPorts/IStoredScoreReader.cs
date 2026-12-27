using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IStoredScoreReader
{
    Task<StoredScores> GetStoredScores(MixEnum mix, Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChartFirsts>> GetChartFirsts(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChartPlacement>> GetBestPlacements(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> GetPublicPasses(MixEnum mix, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, DateTimeOffset?>> GetLastSaves(IReadOnlyCollection<MixEnum> mixes,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<ScoreJournalEntry> GetPlaysAndTheLastDatedOnesBefore(IReadOnlyCollection<Guid> userIds,
        IReadOnlyCollection<MixEnum> mixes, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken = default);

    IAsyncEnumerable<KeptRecord> GetRecords(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    IAsyncEnumerable<EarlierPass> GetPassesBefore(IReadOnlyCollection<Guid> userIds, MixEnum mix, DateTimeOffset moment,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> CountPlays(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OfficialImportRun>> GetOfficialImports(IReadOnlyCollection<Guid> userIds, MixEnum mix,
        CancellationToken cancellationToken = default);
}
