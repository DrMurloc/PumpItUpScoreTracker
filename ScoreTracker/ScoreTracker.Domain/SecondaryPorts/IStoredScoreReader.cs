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

    IAsyncEnumerable<ScoreJournalEntry> GetPlays(IReadOnlyCollection<MixEnum> mixes, DateTimeOffset from,
        DateTimeOffset until, Guid? userId = null, CancellationToken cancellationToken = default);

    IAsyncEnumerable<KeptRecord> GetRecords(Guid? userId = null, CancellationToken cancellationToken = default);

    IAsyncEnumerable<EarlierPass> GetPassesBefore(MixEnum mix, DateTimeOffset moment, Guid? userId = null,
        CancellationToken cancellationToken = default);

    Task<int> CountPlays(Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScoreJournalEntry>> GetLastDatedPlaysBefore(MixEnum mix, DateTimeOffset moment,
        Guid? userId = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OfficialImportRun>> GetOfficialImports(MixEnum mix, Guid? userId = null,
        CancellationToken cancellationToken = default);
}
