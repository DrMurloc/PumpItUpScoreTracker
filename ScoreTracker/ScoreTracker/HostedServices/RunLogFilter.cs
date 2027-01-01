using Hangfire.Common;
using Hangfire.Server;
using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Web.HostedServices;

public sealed class RunLogFilter(IRunLog runs, IReadOnlyDictionary<string, string> crons) : IServerFilter
{
    private const string EndOfTheRun = "EndOfTheRun";

    public void OnPerforming(PerformingContext context)
    {
        if (context.GetJobParameter<string>("RecurringJobId", true) is { } job)
            context.Items[EndOfTheRun] = runs.BeginJob(job, crons.GetValueOrDefault(job, ""));
    }

    public void OnPerformed(PerformedContext context)
    {
        if (context.Items.TryGetValue(EndOfTheRun, out var end))
            ((Action<Exception?>)end)(context.Exception is JobPerformanceException { InnerException: { } reason } ? reason : context.Exception);
    }
}
