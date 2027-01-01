using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Operations.Domain;

internal sealed class Step(Run run, string name, DateTimeOffset beganAt, IDateTimeOffsetAccessor clock)
{
    private const int LongestError = 8000;

    private readonly Lock _gate = new();
    private (Exception? Exception, RunErrorRecord Error)? _logged;

    public Run Run => run;

    public string Name => name;

    public void Log(Exception? exception, string text, string where)
    {
        lock (_gate)
        {
            if (exception != null && ReferenceEquals(_logged?.Exception, exception)) return;
            if (_logged is { } before) run.Keep(before.Error);
            _logged = (exception, exception == null ? Error("", text, where, clock.Now, true) : Error(exception, clock.Now, true));
        }
    }

    public RunErrorRecord? End(Exception? crash, DateTimeOffset now)
    {
        lock (_gate)
        {
            if (_logged is { } logged && !IsPartOf(logged.Exception, crash)) run.Keep(logged.Error);
            _logged = null;
        }

        return crash == null ? null : Error(crash, now, false);
    }

    private static bool IsPartOf(Exception? logged, Exception? crash)
    {
        for (var e = crash; e != null; e = e.InnerException)
            if (ReferenceEquals(e, logged))
                return true;
        return false;
    }

    private RunErrorRecord Error(Exception exception, DateTimeOffset now, bool wentOn)
    {
        var kind = exception.GetType().ToString();
        var (whole, start) = (exception.ToString(), $"{kind}: {exception.Message}");
        return Error(kind, exception.Message, whole.StartsWith(start, StringComparison.Ordinal) ? whole[start.Length..].Trim() : whole, now, wentOn);
    }

    private RunErrorRecord Error(string kind, string message, string where, DateTimeOffset now, bool wentOn)
    {
        message = Cut(message, LongestError - kind.Length);
        return new RunErrorRecord(now, name, now - beganAt, kind, message, Cut(where, LongestError - kind.Length - message.Length), wentOn);
    }

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..length];
}
