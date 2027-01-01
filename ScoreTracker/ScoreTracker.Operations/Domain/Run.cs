using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Operations.Domain;

internal sealed class Run(string name, RunKind kind, DateTimeOffset beganAt, bool keepsOneLineADay = false)
{
    private const int MostErrors = 20;

    private readonly Lock _gate = new();
    private readonly List<RunErrorRecord> _errors = [];
    private int _open = 1;
    private int _moreCrashes;
    private int _moreWentOn;
    private DateTimeOffset? _endedAt;

    public Guid Id { get; } = Guid.NewGuid();

    public string Name => name;

    public RunKind Kind => kind;

    public DateTimeOffset BeganAt => beganAt;

    public bool KeepsOneLineADay => keepsOneLineADay;

    public static bool IsScheduledAllTheTime(string cron) => cron.Split(' ')[0].Any(c => !char.IsDigit(c));

    public static RunRecord AddToItsDay(RunRecord day, RunRecord run)
    {
        var errors = day.Errors.ToList();
        foreach (var error in run.Errors.Where(error => HasRoomFor(error, errors))) errors.Add(error);
        return day with
        {
            EndedAt = run.EndedAt > day.EndedAt ? run.EndedAt : day.EndedAt, Longest = run.Longest > day.Longest ? run.Longest : day.Longest,
            Times = day.Times + run.Times, Errors = errors, MoreWentOn = day.MoreWentOn + run.MoreWentOn + day.Errors.Count + run.Errors.Count - errors.Count
        };
    }

    public bool Expect(int steps)
    {
        lock (_gate)
        {
            if (_endedAt != null) return false;
            _open += steps;
            return true;
        }
    }

    public bool Keep(RunErrorRecord error)
    {
        lock (_gate)
        {
            if (HasRoomFor(error, _errors))
            {
                _errors.Add(error);
                return true;
            }

            if (error.WentOn) _moreWentOn++;
            else _moreCrashes++;
            return false;
        }
    }

    public bool EndStep(DateTimeOffset now)
    {
        lock (_gate)
        {
            if (--_open > 0) return false;
            _endedAt = now;
            return true;
        }
    }

    private static bool HasRoomFor(RunErrorRecord error, IReadOnlyList<RunErrorRecord> errors)
    {
        return errors.Count(kept => kept.WentOn == error.WentOn) < MostErrors;
    }

    public RunRecord ToRecord()
    {
        lock (_gate)
        {
            RunOutcome? outcome = _endedAt == null ? null : _errors.Any(error => !error.WentOn) ? RunOutcome.Crashed : RunOutcome.Finished;
            return new RunRecord(Id, name, kind, beganAt, _endedAt, outcome, 1, _endedAt - beganAt, _errors.ToArray(), _moreCrashes, _moreWentOn);
        }
    }
}
