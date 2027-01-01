using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class RunLog(CurrentStep current, IRunRepository runs, IDateTimeOffsetAccessor clock, ILogger<RunLog> logger) : IRunLog
{
    private static readonly TimeSpan LooksBack = TimeSpan.FromDays(90);

    private readonly ConcurrentDictionary<Guid, Run> _open = new();
    private readonly Channel<(RunRecord Run, bool KeepsOneLineADay)> _toWrite = Channel.CreateUnbounded<(RunRecord, bool)>();
    private DateOnly _clearedOn;

    internal TimeSpan BeforeTheNextTry { get; init; } = TimeSpan.FromSeconds(10);

    public Action<Exception?> BeginJob(string id, string cron)
    {
        var step = Begin(id, RunKind.Job, Run.IsScheduledAllTheTime(cron));
        current.Value = step;
        return crash =>
        {
            current.Value = null;
            End(step, crash);
        };
    }

    public Step Begin(string name, RunKind kind, bool keepsOneLineADay = false)
    {
        var run = new Run(name, kind, clock.Now, keepsOneLineADay);
        _open[run.Id] = run;
        AskToWrite(run);
        return new Step(run, name, run.BeganAt, clock);
    }

    public Step StepOf(Guid? runId, string name)
    {
        var now = clock.Now;
        var run = runId is { } id && _open.TryGetValue(id, out var open) ? open : new Run(name, RunKind.OnItsOwn, now);
        return new Step(run, name, now, clock);
    }

    public Guid? Expect(int steps)
    {
        return steps > 0 && current.Value?.Run is { Kind: not RunKind.OnItsOwn } run && run.Expect(steps) ? run.Id : null;
    }

    public async Task Do(Step step, Func<Task> work, CancellationToken siteStops = default)
    {
        current.Value = step;
        try
        {
            await work();
        }
        catch (Exception e)
        {
            if (!siteStops.IsCancellationRequested) End(step, e);
            throw;
        }

        End(step, null);
    }

    public async Task KeepWriting(string commit, Action<RunRecord> tell, CancellationToken siteStops)
    {
        var startedAt = clock.Now;
        await UntilItIsWritten("The start of the site", token => runs.Start(startedAt, commit, token), siteStops);
        await foreach (var (run, keepsOneLineADay) in _toWrite.Reader.ReadAllAsync(siteStops))
        {
            await WriteDown(run, keepsOneLineADay, siteStops);
            tell(run);
        }
    }

    private void End(Step step, Exception? crash)
    {
        var (run, now) = (step.Run, clock.Now);
        var hasNews = false;
        if (step.End(crash, now) is { } error)
        {
            hasNews = run.Keep(error);
            logger.LogError("{Run} crashed in {Step} after {Seconds:0} s: {Kind}: {Message}", run.Name, step.Name, error.After.TotalSeconds, error.Kind,
                error.Message.ReplaceLineEndings(" "));
        }

        if (run.EndStep(now))
        {
            _open.TryRemove(run.Id, out _);
            hasNews = crash != null || run.Kind != RunKind.OnItsOwn;
        }

        if (hasNews) AskToWrite(run);
    }

    private void AskToWrite(Run run)
    {
        lock (_toWrite) _toWrite.Writer.TryWrite((run.ToRecord(), run.KeepsOneLineADay));
    }

    private async Task WriteDown(RunRecord run, bool keepsOneLineADay, CancellationToken siteStops)
    {
        await UntilItIsWritten(run.Name, token => runs.Save(run, token), siteStops);
        if (run.EndedAt is not { } end) return;
        if (keepsOneLineADay && run.Outcome == RunOutcome.Finished)
            await UntilItIsWritten(run.Name, token => runs.AddToItsDay(run, token), siteStops);

        var today = DateOnly.FromDateTime(end.UtcDateTime);
        if (today == _clearedOn) return;
        await UntilItIsWritten("What the run log drops after 90 days", token => runs.DeleteBefore(end - LooksBack, token), siteStops);
        _clearedOn = today;
    }

    private async Task UntilItIsWritten(string what, Func<CancellationToken, Task> write, CancellationToken siteStops)
    {
        for (var isFirstTry = true;; isFirstTry = false)
            try
            {
                await write(siteStops);
                return;
            }
            catch (Exception e) when (!siteStops.IsCancellationRequested)
            {
                if (isFirstTry) logger.LogError(e, "{What} could not be written down in the run log; it is tried again every {Pause}", what, BeforeTheNextTry);
                await Task.Delay(BeforeTheNextTry, siteStops);
            }
    }
}
