using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IScoreAttemptReader
    {
        Task<IReadOnlyDictionary<Guid, int>> GetSessionAttemptCounts(Guid userId, Guid sessionId,
            IReadOnlyList<Guid> chartIds, CancellationToken cancellationToken);
    }

    public interface IOfficialPlacementReader
    {
        Task<IReadOnlyDictionary<Guid, OfficialPlacementReading>> EstimatePlacements(MixEnum mix, Guid userId,
            IReadOnlyList<(Guid ChartId, int Score)> scores, CancellationToken cancellationToken);

        Task<OfficialBoardReading?> GetPumbilityBoard(MixEnum mix, string boardName,
            CancellationToken cancellationToken);

        Task<BoardPeerGroupReading?> GetBoardPeers(MixEnum mix, ChartType chartType, double minimumPool,
            double maximumPool, Guid? viewerAccountId, CancellationToken cancellationToken);

        Task<BoardPeerGroupReading?> GetBoardBand(MixEnum mix, PumbilityPool pool, double floor, double? ceiling,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<BoardScoreReading>> GetBoardScores(MixEnum mix, ChartType chartType,
            IReadOnlyCollection<int> boardPlayerIds, int minimumLevel, int maximumLevel,
            CancellationToken cancellationToken);

        Task<BoardScoreReadings> GetBoardScoresOn(MixEnum mix,
            IReadOnlyCollection<int> boardPlayerIds, IReadOnlyCollection<Guid> chartIds,
            CancellationToken cancellationToken);

        Task<IReadOnlySet<Guid>> GetChartsWithBoards(MixEnum mix, CancellationToken cancellationToken);

        Task<IReadOnlyDictionary<Guid, OfficialChartRanking>> GetChartRankings(MixEnum mix,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<AccountPlacement>> GetAccountPlacements(MixEnum mix, DateTimeOffset from,
            DateTimeOffset until, int minimumNames, Guid userId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<NameOnABoard>> GetNamesInFirstWith(MixEnum mix, Guid chartId, DateTimeOffset from,
            DateTimeOffset until, int minimumNames, Guid userId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AccountOnBoard>> GetAccountsOnChartBoards(MixEnum mix, DateTimeOffset from,
            DateTimeOffset until, Guid userId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<WeekOnBoards>> GetWeeksOnBoards(MixEnum mix, IReadOnlyCollection<Guid> userIds,
            DateTimeOffset until, CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<Guid, double>> GetAveragePopularity(MixEnum mix,
            CancellationToken cancellationToken = default);
    }

    [ExcludeFromCodeCoverage]
    public sealed record AccountPlacement(Guid UserId, Guid ChartId, int Place, int Names, int NamesInFirst)
    {
        public IReadOnlyList<DateTimeOffset> WeeksInFirst { get; init; } = Array.Empty<DateTimeOffset>();
    }

    [ExcludeFromCodeCoverage]
    public sealed record NameOnABoard(string Tag, Uri? Picture, Guid? AccountId);

    [ExcludeFromCodeCoverage]
    public sealed record AccountOnBoard(Guid UserId, Guid ChartId, bool IsStillThere);

    [ExcludeFromCodeCoverage]
    public sealed record WeekOnBoards(Guid UserId, DateTimeOffset CompletedAt, int Boards, int BestPlace);

    [ExcludeFromCodeCoverage]
    public sealed record OfficialChartRanking(int Places, int LowestScore);

    [ExcludeFromCodeCoverage]
    public sealed record BoardPeerGroupReading(DateTimeOffset AsOf, IReadOnlyList<BoardPeerReading> Peers);

    [ExcludeFromCodeCoverage]
    public sealed record BoardPeerReading(IReadOnlyList<int> BoardPlayerIds, string Tag, double Pool,
        Guid? AccountId);

    [ExcludeFromCodeCoverage]
    public sealed record BoardScoreReading(int BoardPlayerId, Guid ChartId, int Level, int Score);

    [ExcludeFromCodeCoverage]
    public sealed record BoardScoreReadings(DateTimeOffset? AsOf, IReadOnlyList<BoardScoreReading> Scores)
    {
        public static readonly BoardScoreReadings None = new(null, Array.Empty<BoardScoreReading>());
    }

    [ExcludeFromCodeCoverage]
    public sealed record OfficialPlacementReading(int Place, int BoardDepth, DateTimeOffset AsOf);

    [ExcludeFromCodeCoverage]
    public sealed record OfficialBoardReading(DateTimeOffset AsOf, IReadOnlyList<decimal> DescendingValues)
    {
        public int PlaceFor(decimal pool)
        {
            var above = 0;
            while (above < DescendingValues.Count && DescendingValues[above] > pool) above++;
            return above + 1;
        }

        public bool IsRanked(decimal pool)
        {
            return PlaceFor(pool) <= DescendingValues.Count;
        }
    }

    [ExcludeFromCodeCoverage]
    public static class OfficialPumbilityBoardNames
    {
        public const string Combined = "PUMBILITY";
        public const string Singles = "PUMBILITY Singles";
        public const string Doubles = "PUMBILITY Doubles";
    }
}
