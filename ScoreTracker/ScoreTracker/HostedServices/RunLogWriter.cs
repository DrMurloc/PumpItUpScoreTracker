using ScoreTracker.Operations.Contracts;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;

namespace ScoreTracker.Web.HostedServices;

public sealed class RunLogWriter(IRunLog runs, AdminNews news, IUiNotificationHub hub) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return runs.KeepWriting(SiteHealth.Commit, Tell, stoppingToken);
    }

    private void Tell(RunRecord run)
    {
        news.Hear(run);
        _ = hub.PublishAsync(UiTopics.Runs, run);
    }
}
