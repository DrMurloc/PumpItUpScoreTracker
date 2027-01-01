using System.Linq.Expressions;
using Hangfire;
using Hangfire.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using ScoreTracker.Web.HostedServices;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class OneCopyOnlyTests
{
    private static readonly (string, Expression<Func<RecurringJobRunner, Task>>, string)[] OneJob =
        [("count-scores", r => r.PublishCountScores(), "10 */6 * * *")];

    private readonly Mock<IRecurringJobManager> _schedule = new();

    private static IConfiguration Settings(string? standby = null, string? preventRecurringJobs = null)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection([new("Standby", standby), new("PreventRecurringJobs", preventRecurringJobs)]).Build();
    }

    private static ServiceDescriptor[] WhatStartsWithTheSite(IConfiguration settings)
    {
        return new ServiceCollection().AddWhatOnlyOneCopyDoes(settings)
            .Where(service => service.ServiceType == typeof(IHostedService)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-006")]
    public void TheLiveCopyRunsTheJobsTheBotTheUnfinishedImportsTheRecapsAndTheRunLog()
    {
        var started = WhatStartsWithTheSite(Settings());

        Assert.Equal([typeof(RunLogWriter), typeof(BotHostedService), typeof(StartupRecoveryPublisher), typeof(RecapsUpToDatePublisher)],
            started.Select(service => service.ImplementationType).OfType<Type>());
        Assert.Single(started, service => service.ImplementationFactory != null);
    }

    [Fact]
    [Trait("Verifies", "RUNLOG-006")]
    public void ACopyOnStandbyStartsNoneOfIt()
    {
        Assert.Empty(WhatStartsWithTheSite(Settings(standby: "true")));
    }

    [Theory]
    [InlineData(null, "10 */6 * * *")]
    [InlineData("true", "0 0 1 1 *")]
    public void TheLiveCopyWritesTheScheduleOrParksIt(string? preventRecurringJobs, string cron)
    {
        _schedule.Object.Schedule(OneJob, Settings(preventRecurringJobs: preventRecurringJobs));

        _schedule.Verify(s => s.AddOrUpdate("count-scores", It.IsAny<Job>(), cron, It.IsAny<RecurringJobOptions>()), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    public void ACopyOnStandbyLeavesTheScheduleBothShareAlone(string? preventRecurringJobs)
    {
        _schedule.Object.Schedule(OneJob, Settings("true", preventRecurringJobs));

        _schedule.VerifyNoOtherCalls();
    }
}
