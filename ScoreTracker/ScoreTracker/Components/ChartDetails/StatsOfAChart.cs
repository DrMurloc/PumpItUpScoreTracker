using ScoreTracker.Catalog.Contracts;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Services;

using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed class StatsOfAChart
{
    public Answer<ChartFindings> Findings { get; } = new();

    public Answer<IReadOnlyList<Skill>> Skills { get; } = new();

    public Answer<ChartPumbilityPresenceRecord> Presence { get; } = new();

    public Answer<ChartStepAnalysisRecord> Analysis { get; } = new();

    public Answer<IReadOnlyList<AlikeChart>> Alike { get; } = new();

    public Answer<OfficialPlaces> Places { get; } = new();

    public bool AreOnTheirWay => Findings.IsOnItsWay || Skills.IsOnItsWay || Presence.IsOnItsWay || Analysis.IsOnItsWay;

    public void PutIn(Guid chart, RecordedPhoenixScore? best, PeerStanding? standing)
    {
        if (Alike.Value?.Any(alike => alike.Chart.Id == chart) != true) return;
        Alike.Put(Alike.Value.Select(alike => alike.Chart.Id == chart ? alike with { Best = best, Standing = standing } : alike).ToArray());
    }

    public bool HaveFailed => Findings.HasFailed || Skills.HasFailed || Presence.HasFailed || Analysis.HasFailed || Alike.HasFailed;
}
