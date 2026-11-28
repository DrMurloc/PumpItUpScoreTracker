
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IOfficialSiteClient
{
    IAsyncEnumerable<OfficialChartBoardResult> GetOfficialChartBoards(MixEnum mix,
        CancellationToken cancellationToken);

    Task<IEnumerable<RatingBoardEntry>> GetRatingBoards(MixEnum mix, CancellationToken cancellationToken);

    Task<string> SignIn(MixEnum mix, string username, string password, CancellationToken cancellationToken);

    Task<int> GetScorePageCount(MixEnum mix, string sid, CancellationToken cancellationToken);

    Task<AccountCensus> GetOfficialCensus(MixEnum mix, Guid userId, string sid,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OfficialRecordedScore>> GetBestScoresIn(MixEnum mix, Guid userId, string sid,
        IReadOnlyCollection<string> buckets, bool includeBroken, CancellationToken cancellationToken);

    Task<ScrapedScores> GetRecordedScores(MixEnum mix, Guid userId, string sid, string? id,
        bool includeBroken,
        int? maxPages,
        CancellationToken cancellationToken);

    Task<PiuGameAccountDataImport>
        GetAccountData(MixEnum mix, string sid, string? id, CancellationToken cancellationToken);

    Task<IEnumerable<GameCardRecord>> GetGameCards(MixEnum mix, string sid, CancellationToken cancellationToken);

    Task<Contracts.PiuGameAccountIdentity> GetAccountIdentity(MixEnum mix, string username, string password,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<ChartPopularityLeaderboardEntry> Entries, IReadOnlyList<MissingChartSighting> Missing)>
        GetOfficialChartLeaderboardEntries(MixEnum mix, CancellationToken cancellationToken);

    Task<PiuGameUcsEntry?> GetUcs(int id, CancellationToken cancellationToken);
}
