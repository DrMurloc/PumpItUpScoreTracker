using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts
{
    public interface IHardmodeChartReader
    {
        Task<IReadOnlyList<HardmodeChartEntry>> GetQualifyingCharts(MixEnum mix,
            CancellationToken cancellationToken);

        Task<IReadOnlyList<HardmodeChartEntry>> GetMostHeldCharts(MixEnum mix,
            CancellationToken cancellationToken);
    }

    [ExcludeFromCodeCoverage]
    public sealed record HardmodeChartEntry(Guid ChartId, ChartType ChartType, int Level, double Points,
        int Holders, int FolderSize, int FolderCut);
}
