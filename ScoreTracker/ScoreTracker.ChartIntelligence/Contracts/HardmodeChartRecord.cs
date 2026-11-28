using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Contracts;

[ExcludeFromCodeCoverage]
public sealed record HardmodeChartRecord(Guid ChartId, ChartType ChartType, int Level, double Points,
    int Holders, int FolderSize, int FolderCut);
