using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IPiuCenterClient
    {
        Task<string> GetDataVersion(CancellationToken cancellationToken = default);

        Task<IReadOnlyList<PiuCenterChartListing>> GetChartTable(CancellationToken cancellationToken = default);

        Task<PiuCenterChartPage?> GetChartPage(string externalKey, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<PiuCenterPracticeEntry>> GetPracticeLists(CancellationToken cancellationToken = default);

        Task<IReadOnlyDictionary<string, decimal>> GetDifficultyPredictions(
            CancellationToken cancellationToken = default);
    }
}
