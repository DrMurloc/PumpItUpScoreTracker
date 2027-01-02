using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IScoreReader
{
    Task<IEnumerable<RecordedPhoenixScore>> GetBestScores(MixEnum mix, Guid userId,
        CancellationToken cancellationToken);

    Task<IEnumerable<RecordedPhoenixScore>> GetBestScoresWithGhosts(MixEnum mix, Guid userId,
        CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetScores(MixEnum mix, ChartType chartType,
        DifficultyLevel level, CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetChartScores(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken);

    Task<IEnumerable<RecordedPhoenixScore>> GetScores(MixEnum mix, IEnumerable<Guid> userIds, ChartType chartType,
        DifficultyLevel minimumLevel, DifficultyLevel maximumLevel, CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetPgUsers(MixEnum mix, ChartType chartType, DifficultyLevel level,
        CancellationToken cancellationToken);

    Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> GetPlayerScores(MixEnum mix,
        IEnumerable<Guid> userIds,
        ChartType chartType, DifficultyLevel difficulty, CancellationToken cancellationToken = default);

    Task<IEnumerable<UserPhoenixScore>> GetPlayerScores(MixEnum mix, IEnumerable<Guid> userIds,
        IEnumerable<Guid> chartIds, CancellationToken cancellationToken = default);

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetBrokenBests(MixEnum mix, IEnumerable<Guid> userIds,
        IEnumerable<Guid> chartIds, CancellationToken cancellationToken = default);

    Task<IEnumerable<UserPhoenixScore>> GetPlayerScoresInLevelRange(MixEnum mix, IEnumerable<Guid> userIds,
        ChartType chartType, DifficultyLevel minimumLevel, DifficultyLevel maximumLevel,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<UserPhoenixScore>> GetPhoenixScores(MixEnum mix, IEnumerable<Guid> userIds, Guid chartId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<UserPhoenixScore>> GetEveryonesScores(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken = default);

    Task<int> GetClearCount(MixEnum mix, Guid userId, ChartType chartType, DifficultyLevel level,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ScoreJournalEntry>> GetScoreHistory(MixEnum mix, Guid userId, Guid chartId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ScoreJournalEntry>> GetRecentPlays(MixEnum mix, Guid userId, DateTimeOffset since,
        DateTimeOffset? until, int limit, CancellationToken cancellationToken = default);

    Task<IReadOnlySet<Guid>> GetActiveUserIds(MixEnum mix, DateTimeOffset since,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetVerifiedBests(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<(Guid UserId, DateTimeOffset LastRecordedAt)>> GetVerifiedRecordActivity(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    Task<int> GetPlayDayCount(MixEnum mix, Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, int>> GetJournaledChartCounts(MixEnum mix, IEnumerable<Guid> userIds,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ChartScoreAggregate>> GetChartScoreAggregates(MixEnum mix,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ChartScoreAggregate>> GetChartScoreAggregates(MixEnum mix, IReadOnlyCollection<Guid> chartIds,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<BestXXChartAttempt>> GetBestXXAttempts(Guid userId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<BestXXChartAttempt>> GetBestXXAttempts(MixEnum mix, Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, XXChartAttempt>>> GetLegacyBests(
        IReadOnlyCollection<MixEnum> mixes, Guid userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<Guid, LegacyScoreTotals>> GetLegacyTotals(MixEnum mix,
        IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LegacyScoreTotals>> GetEveryonesLegacyTotals(MixEnum mix,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ChartScoreAggregate>> GetLegacyPlayerCounts(MixEnum mix,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<UserLegacyScore>> GetPlayerLegacyScores(MixEnum mix, IEnumerable<Guid> userIds,
        IEnumerable<Guid> chartIds, CancellationToken cancellationToken = default);

    Task<IEnumerable<RecordedPhoenixScore>> GetBestScores(MixEnum mix, Guid userId, SeasonId season,
        CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetScores(MixEnum mix, ChartType chartType,
        DifficultyLevel level, SeasonId season, CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetChartScores(MixEnum mix, Guid chartId,
        SeasonId season, CancellationToken cancellationToken);

    Task<IEnumerable<RecordedPhoenixScore>> GetScores(MixEnum mix, IEnumerable<Guid> userIds, ChartType chartType,
        DifficultyLevel minimumLevel, DifficultyLevel maximumLevel, SeasonId season,
        CancellationToken cancellationToken);

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetPgUsers(MixEnum mix, ChartType chartType, DifficultyLevel level,
        SeasonId season, CancellationToken cancellationToken);

    Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> GetPlayerScores(MixEnum mix,
        IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel difficulty, SeasonId season,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetBrokenBests(MixEnum mix, IEnumerable<Guid> userIds,
        IEnumerable<Guid> chartIds, SeasonId season, CancellationToken cancellationToken = default);

    Task<IEnumerable<UserPhoenixScore>> GetPhoenixScores(MixEnum mix, IEnumerable<Guid> userIds, Guid chartId,
        SeasonId season, CancellationToken cancellationToken = default);

    Task<int> GetClearCount(MixEnum mix, Guid userId, ChartType chartType, DifficultyLevel level, SeasonId season,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetVerifiedBests(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, SeasonId season, CancellationToken cancellationToken = default);

    Task<IEnumerable<ChartScoreAggregate>> GetChartScoreAggregates(MixEnum mix, SeasonId season,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetUsersWithRecords(MixEnum mix, SeasonId season,
        CancellationToken cancellationToken = default);
}
