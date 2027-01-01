using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.HostedServices;

public sealed class RunLogWriter(IRunLog runs) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return runs.KeepWriting(SiteHealth.Commit, stoppingToken);
    }
}
