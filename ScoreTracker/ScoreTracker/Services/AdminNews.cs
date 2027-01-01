using System.Collections.Concurrent;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Pages.Admin.Parts;

namespace ScoreTracker.Web.Services;

public sealed class AdminNews(IDateTimeOffsetAccessor clock)
{
    private readonly ConcurrentDictionary<string, RunRecord> _ended = new();
    private readonly ConcurrentDictionary<string, int> _waiting = new();
    private volatile AzureAnswer _azure = AzureAnswer.IsAsked;
    private volatile IReadOnlyList<ToolHealthRecord> _tools = [];
    private volatile IReadOnlyList<PutAwayRecord> _putAway = [];

    public void Hear(RunRecord run)
    {
        if (run.EndedAt == null || AdminParts.WhereItRuns(run.Name) == null) return;
        _ended.AddOrUpdate(run.Name, run, (_, known) => run.EndedAt >= known.EndedAt ? run : known);
    }

    public void Know(IEnumerable<LastRunRecord> last)
    {
        foreach (var each in last) Hear(each.Run);
    }

    public void Know(AzureAnswer azure) => _azure = azure;

    public void Know(IReadOnlyList<ToolHealthRecord> tools, IReadOnlyList<PutAwayRecord> putAway) => (_tools, _putAway) = (tools, putAway);

    public void Know(AdminPart part, int waiting) => _waiting[part.Id] = waiting;

    public AdminAtAGlance AtAGlance()
    {
        var broken = _ended.Values.Where(run => AdminRuns.StillMatters(run, _ended.GetValueOrDefault(AdminParts.LoadsStepCharts))).Select(run => new LastRunRecord(run, 1, run.EndedAt, false)).ToArray();
        var health = new AdminHealth(clock.Now, _azure.At(clock.Now), broken, _tools, _putAway);
        return new AdminAtAGlance(InOneLine(health, AdminParts.All.Sum(part => _waiting.GetValueOrDefault(part.Id))), AdminHealth.ConditionOf(health.Troubles),
            AdminParts.All.Select(part => new PartAtAGlance(part.Name, part.Href, part.Icon, AdminHealth.ConditionOf(health.ThatReach(part)), _waiting.GetValueOrDefault(part.Id))).ToArray());
    }

    private string? InOneLine(AdminHealth health, int waiting)
    {
        if ((health.FirstRed ?? health.Troubles.FirstOrDefault()) is { } first) return $"{first.Title()}{(health.Troubles.Count > 1 ? $", and {health.Troubles.Count - 1} more" : "")}";
        if (_azure.IsSilent) return "Azure isn’t answering";
        if (health.Azure.Telemetry == null || !AdminParts.All.All(part => _waiting.ContainsKey(part.Id))) return null;
        return waiting == 0 ? "All fine" : $"All fine, {waiting} waiting";
    }
}

public sealed record AdminAtAGlance(string? InOneLine, Condition Condition, IReadOnlyList<PartAtAGlance> Parts);

public sealed record PartAtAGlance(string Name, string Href, IconName Icon, Condition Condition, int Waiting);
