using System.Linq.Expressions;
using Hangfire;

namespace ScoreTracker.Web.HostedServices;

public static class OneCopyOnly
{
    private const string OnceAYear = "0 0 1 1 *";

    public static IServiceCollection AddWhatOnlyOneCopyDoes(this IServiceCollection services, IConfiguration configuration)
    {
        return IsOnStandby(configuration)
            ? services
            : services.AddHostedService<RunLogWriter>()
                .AddHangfireServer()
                .AddHostedService<BotHostedService>()
                .AddHostedService<StartupRecoveryPublisher>()
                .AddHostedService<RecapsUpToDatePublisher>();
    }

    public static void Schedule(this IRecurringJobManager jobs,
        IEnumerable<(string Id, Expression<Func<RecurringJobRunner, Task>> Job, string Cron)> recurringJobs, IConfiguration configuration)
    {
        if (IsOnStandby(configuration)) return;

        var areParked = configuration["PreventRecurringJobs"] == "true";
        foreach (var (id, job, cron) in recurringJobs) jobs.AddOrUpdate(id, job, areParked ? OnceAYear : cron);
    }

    private static bool IsOnStandby(IConfiguration configuration)
    {
        return configuration["Standby"] == "true";
    }
}
