using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts
{
    internal interface IPiuGameApi
    {
        Task<PiuGameGetSongsResult> Get20AboveSongs(MixEnum mix, int page, CancellationToken cancellationToken,
            HttpClient? client = null, string filter = "");

        Task<PiuGameGetPumbilityRankingResult> GetPumbilityRankings(MixEnum mix, ChartType? chartType, int page,
            HttpClient? client, CancellationToken cancellationToken);

        Task<PiuGameGetSongLeaderboardResult> GetSongLeaderboard(MixEnum mix, string songId, int page,
            CancellationToken cancellationToken, HttpClient? client = null);

        Task<PiuGameGetLeaderboardListResult> GetLeaderboards(MixEnum mix, CancellationToken cancellationToken);

        Task<PiuGameGetLeaderboardResult> GetLeaderboard(MixEnum mix, string leaderboardId,
            CancellationToken cancellationToken);

        Task<PiuGameGetChartPopularityLeaderboardResult> GetChartPopularityLeaderboard(MixEnum mix, int page,
            DateTimeOffset asOf, CancellationToken cancellationToken, HttpClient? client = null);

        Task<IEnumerable<PiuGameGetRecentScoresResult>> GetRecentScores(MixEnum mix, HttpClient client,
            CancellationToken cancellationToken);

        Task<(HttpClient client, string sid)> GetSessionId(MixEnum mix, string username, string password,
            CancellationToken cancellationToken);

        HttpClient ClientForSid(MixEnum mix, string sid);

        Task<PiuGameGetBestScoresResult> GetBestScores(MixEnum mix, HttpClient client, int page,
            CancellationToken cancellationToken, string? bucket = null);

        Task<PiuGameGetPlayDataResult> GetPlayData(MixEnum mix, HttpClient client, string bucket,
            CancellationToken cancellationToken);

        Task<PiuGameGetPumbilityResult> GetPumbility(MixEnum mix, HttpClient client,
            CancellationToken cancellationToken);

        Task<PiuGameGetPlayLogResult> GetPlayLog(MixEnum mix, HttpClient client, string bucket, string type,
            bool isGrade, int page, CancellationToken cancellationToken);

        Task<PiuGameGetAccountDataResult> GetAccountData(MixEnum mix, HttpClient client,
            CancellationToken cancellationToken);

        Task<PiuGameGetUcsResult?> GetUcs(int ucsId, CancellationToken cancellationToken);

        Task<IEnumerable<GameCardRecord>> GetCards(MixEnum mix, HttpClient client,
            CancellationToken cancellationToken);

        Task SetCard(MixEnum mix, HttpClient client, string id, CancellationToken cancellationToken);

        Task SetLanguage(MixEnum mix, HttpClient client, string language, CancellationToken cancellationToken);

        Task<PiuGameGetSongPageResult> GetSongPage(MixEnum mix, HttpClient client, string songId,
            CancellationToken cancellationToken);

        HttpClient ClientForAVisitor(MixEnum mix);

        Task<IReadOnlyList<(int Id, string Title)>> GetUpdateNotices(MixEnum mix, HttpClient client,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<string>> GetUpdateNotice(MixEnum mix, HttpClient client, int id,
            CancellationToken cancellationToken);
    }
}
