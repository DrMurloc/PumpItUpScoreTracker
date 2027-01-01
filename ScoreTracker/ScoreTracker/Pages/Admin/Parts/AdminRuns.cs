using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.Pages.Admin.Parts;

public sealed class AdminRuns
{
    private readonly ILookup<string, LastRunRecord> _last;

    public AdminRuns(IEnumerable<LastRunRecord> last)
    {
        _last = last.ToLookup(each => each.Run.Name);
    }

    public IReadOnlyList<LastRunRecord> Broken => AdminParts.All.SelectMany(part => part.RunNames).Select(LastOf).OfType<LastRunRecord>().Where(each => StillMatters(each.Run))
        .OrderByDescending(each => each.Run.EndedAt).ToArray();

    public DateTimeOffset? LastCrashOfAJob => AdminParts.All.SelectMany(part => part.Jobs).Select(job => LastOf(job.Id)?.LastBrokeAt).Max();

    public static bool StillMatters(RunRecord run, Func<string, RunRecord?> lastOf)
    {
        if (!run.Broke) return false;
        if (run is { Name: AdminParts.WorksStepChartsOut, Outcome: RunOutcome.CutShort }) return !HasRunWellSince(AdminParts.LoadsStepCharts);
        return AdminParts.WhereItRuns(run.Name) is not { Mix: null, Button: { Mixes.Count: > 0 } button } || !button.Mixes.Select(button.NameOfItsRun).All(HasRunWellSince);

        bool HasRunWellSince(string name) => lastOf(name) is { Broke: false } last && last.BeganAt >= run.EndedAt;
    }

    public bool StillMatters(RunRecord run) => StillMatters(run, name => LastOf(name)?.Run);

    public bool HasRunSince(string name) => LastOf(name) is { } last && !StillMatters(last.Run);

    public LastRunRecord? LastOf(string name) => _last[name].Where(each => each.Run.EndedAt != null).MaxBy(each => each.Run.EndedAt);

    public RunRecord? RunningOf(string name) => _last[name].Select(each => each.Run).Where(run => run.EndedAt == null).MaxBy(run => run.BeganAt);

    public RunRecord? PressOf(string name)
    {
        if (RunningOf(name) is { } running) return running;
        return _last[name].Where(each => each.Run is { Kind: RunKind.Press, EndedAt: not null } && !each.IsHidden).Select(each => each.Run).MaxBy(run => run.EndedAt) is { } press &&
               (!press.Broke || LastOf(name)?.Run.Id == press.Id && StillMatters(press))
            ? press
            : null;
    }

    public IEnumerable<(RunsIn Where, RunRecord Run)> Presses => AdminParts.All.SelectMany(part => part.RunNames)
        .Select(name => (Where: AdminParts.WhereItRuns(name)!, Run: PressOf(name))).Where(each => each.Run is { Kind: RunKind.Press, Broke: false })
        .OrderByDescending(each => each.Run!.EndedAt ?? DateTimeOffset.MaxValue).Select(each => (each.Where, each.Run!));

    public bool HasFinished(AdminButton button) => button.RunNames.All(name => LastOf(name)?.Run.Outcome == RunOutcome.Finished);
}
