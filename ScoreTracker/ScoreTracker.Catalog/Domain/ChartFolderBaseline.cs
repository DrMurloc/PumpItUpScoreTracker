using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain;

internal sealed record ChartFolderBaseline(
    MixEnum Mix,
    ChartType Type,
    int Level,
    string Badge,
    decimal CoreCutoff,
    decimal DrenchedCutoff,
    decimal PresenceCutoff,
    int PresentCount,
    int AnalyzedCharts)
{
    public double Prevalence => AnalyzedCharts > 0 ? (double)PresentCount / AnalyzedCharts : 0;

    public bool IsUniqueInFolder => AnalyzedCharts > 0 &&
                                    Prevalence > 0 &&
                                    Prevalence <= ChartIdentityRules.UniquePrevalence;

    public bool IsPresent(decimal coverage)
    {
        return coverage > 0 && coverage >= PresenceCutoff;
    }

    public decimal ClaimCoverage =>
        Prevalence <= Math.Sqrt(ChartIdentityRules.PresenceBudget)
            ? PresenceCutoff
            : PresenceCutoff * ChartIdentityRules.ClaimMarginMultiple;

    public bool IsCore(decimal coverage)
    {
        return coverage >= ChartIdentityRules.CoreCoverageFloor && coverage > CoreCutoff;
    }

    public bool IsDrenched(decimal coverage)
    {
        return coverage >= ChartIdentityRules.CoreCoverageFloor
               && coverage >= DrenchedCutoff
               && coverage >= ClaimCoverage;
    }
}
