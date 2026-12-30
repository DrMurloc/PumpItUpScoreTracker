using ScoreTracker.Catalog.Contracts;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class StatsOfAChart
{
    public Answer<ChartFindings> Findings { get; } = new();

    public Answer<IReadOnlyList<Skill>> Skills { get; } = new();

    public Answer<ChartPumbilityPresenceRecord> Presence { get; } = new();

    public Answer<ChartStepAnalysisRecord> Analysis { get; } = new();

    public Answer<IReadOnlyList<AlikeChart>> Alike { get; } = new();

    public bool AreOnTheirWay => Findings.IsOnItsWay || Skills.IsOnItsWay || Presence.IsOnItsWay || Analysis.IsOnItsWay;

    public bool HaveFailed => Findings.HasFailed || Skills.HasFailed || Presence.HasFailed || Analysis.HasFailed || Alike.HasFailed;
}
