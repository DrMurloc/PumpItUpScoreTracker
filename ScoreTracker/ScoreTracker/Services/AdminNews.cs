using System.Collections.Concurrent;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Pages.Admin.Parts;

namespace ScoreTracker.Web.Services;

public sealed class AdminNews
{
    private readonly ConcurrentDictionary<string, RunRecord> _ended = new();
    private readonly ConcurrentDictionary<string, int> _waiting = new();
    private volatile bool _isRead;

    public void Hear(RunRecord run)
    {
        if (run.EndedAt == null || AdminParts.WhereItRuns(run.Name) == null) return;
        _ended.AddOrUpdate(run.Name, run, (_, known) => run.EndedAt >= known.EndedAt ? run : known);
    }

    public void Know(IEnumerable<LastRunRecord> last)
    {
        foreach (var each in last) Hear(each.Run);
        _isRead = true;
    }

    public void Know(AdminPart part, int waiting) => _waiting[part.Id] = waiting;

    public AdminAtAGlance AtAGlance()
    {
        var broken = _ended.Values.Where(run => run.Broke).OrderByDescending(run => run.EndedAt).Select(run => (Run: run, Where: AdminParts.WhereItRuns(run.Name)!)).ToArray();
        var waiting = AdminParts.All.Sum(part => _waiting.GetValueOrDefault(part.Id));
        return new AdminAtAGlance(InOneLine(broken, waiting), broken.Length > 0,
            AdminParts.All.Select(part => new PartAtAGlance(part.Name, part.Href, part.Icon, broken.Any(each => each.Where.Part == part), _waiting.GetValueOrDefault(part.Id))).ToArray());
    }

    private string? InOneLine(IReadOnlyList<(RunRecord Run, RunsIn Where)> broken, int waiting)
    {
        return broken.Count switch
        {
            0 when !_isRead => null,
            0 when waiting == 0 => "All fine",
            0 => $"All fine, {waiting} waiting",
            1 => broken[0].Where.Broke(broken[0].Run.Outcome),
            _ => $"{broken[0].Where.Broke(broken[0].Run.Outcome)}, and {broken.Count - 1} more"
        };
    }
}

public sealed record AdminAtAGlance(string? InOneLine, bool IsBroken, IReadOnlyList<PartAtAGlance> Parts);

public sealed record PartAtAGlance(string Name, string Href, ScoreTracker.Components.IconName Icon, bool IsBroken, int Waiting);
